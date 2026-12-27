using System;
using System.Collections.Generic;
using R3;
using UnityEngine;

// 전투 실행 상태(기획서 데이터 스키마 "실행 중 상태", 저장 안 함). 1/30초마다 바뀌는 값이라 R3로 감싸지 않고
// Presenter가 프레임마다 읽는다. 부활 수만 정비 화면이 다시 그리도록 R3로 노출한다. 쓰는 쪽: CombatService만.
public class CombatModel
{
    private readonly List<MemberCombatState> _memberStateList = new();
    private readonly List<ProjectileState> _projectileList = new();
    private readonly List<BurstState> _burstList = new();
    private readonly Dictionary<string, int> _fireCountDict = new();

    // 대원 번호 순(PartyModel.MemberList와 같은 순서)
    public IReadOnlyList<MemberCombatState> MemberStateList => _memberStateList;
    public IReadOnlyList<ProjectileState> ProjectileList => _projectileList;
    public IReadOnlyList<BurstState> BurstList => _burstList;
    private const int MaxSkillCues = 256;
    private readonly List<SkillCue> _skillCues = new();
    internal event Action<SkillCue> SkillCueAdded;
    public IReadOnlyList<SkillCue> SkillCues => _skillCues;

    public void Cue(SkillCueKind kind, string id, Vector2 from, Vector2 to, float radius = 0f,
        int index = 0, PartyMember member = null, Monster target = null, float duration = 0.42f, BattleItemSlot slot = null)
    {
        AddCue(new SkillCue { Kind = kind, Id = id, From = from, To = to, Radius = radius,
            Index = index, Member = member, Target = target, Slot = slot, Duration = duration });
    }

    internal void AddCue(SkillCue cue)
    {
        if (cue.Kind == SkillCueKind.Passive && (cue.Id == "markPrey" || cue.Id == "manaSurge"))
            _skillCues.RemoveAll(old => old.Kind == cue.Kind && old.Id == cue.Id &&
                (cue.Id == "markPrey" ? old.Target == cue.Target : old.Member == cue.Member));
        if (_skillCues.Count >= MaxSkillCues) _skillCues.RemoveAt(0);
        _skillCues.Add(cue);
        SkillCueAdded?.Invoke(cue);
    }

    internal void StepCues(float seconds)
    {
        foreach (var cue in _skillCues) cue.Age += seconds;
        _skillCues.RemoveAll(cue => cue.Age + 0.00001f >= cue.Duration ||
            ((cue.Kind == SkillCueKind.Cast || cue.Id == "manaSurge") && cue.Member != null && !cue.Member.IsAlive) ||
            (cue.Id == "markPrey" && cue.Target != null && !cue.Target.CanBeTargeted));
    }

    // 마지막으로 부활한 대원 번호, 없으면 −1
    public int CounterAttackCount { get; internal set; }
    public int NextVisualId { get; private set; }

    public void SetMemberStates(IEnumerable<MemberCombatState> memberStates)
    {
        _memberStateList.Clear();
        _memberStateList.AddRange(memberStates);
    }

    public void AddMemberState(MemberCombatState state) => _memberStateList.Add(state);

    public int GetFireCount(string itemId) => _fireCountDict.TryGetValue(itemId, out var count) ? count : 0;

    public void AddFireCount(string itemId) => _fireCountDict[itemId] = GetFireCount(itemId) + 1;

    public void ClearFireCounts() => _fireCountDict.Clear();


    // 투사체·고리 그림 번호(판이 바뀌어도 이어서 늘린다 — 지난 판 그림이 등록부에 남아 있을 수 있다)
    public int TakeVisualId() => ++NextVisualId;

    public void AddProjectile(ProjectileState projectile) => _projectileList.Add(projectile);

    public void RemoveDoneProjectiles() => _projectileList.RemoveAll(projectile => projectile.IsDone);

    public void AddBurst(BurstState burst) => _burstList.Add(burst);

    public void RemoveEndedBursts() => _burstList.RemoveAll(burst => burst.RemainingSeconds <= 0f);

    public void ClearProjectiles(bool betweenWaves = false)
    {
        _projectileList.Clear();
        _burstList.Clear();
        if (betweenWaves)
            _skillCues.RemoveAll(cue => cue.Id != "manaSurge" || cue.Duration < float.MaxValue);
        else
            _skillCues.Clear();
    }

}

// 대원 하나의 전투 상태
public class MemberCombatState
{
    private readonly List<BattleItemSlot> _slotList = new();
    private readonly List<string> _equippedItemIdList = new();

    // 대원 전체 능력치(B3, 발동 아이템 없음)
    public List<BattleItemSlot> SkillSlotList { get; } = new();
    public BasicAttackData BasicAttack { get; internal set; }
    public List<BattleItemSlot> AutoWeapons { get; } = new();

    // 표시 순서만 선두 무기부터 시작한다. 전투 발동 순서는 그대로 유지한다.
    internal int HeldWeaponIndex { get; set; }
    internal BattleItemSlot DisplayWeapon(int index) =>
        AutoWeapons[index == 0 ? HeldWeaponIndex : index <= HeldWeaponIndex ? index - 1 : index];
    private float _basicCooldown;

    // 기존 합류 판단은 마지막으로 발동한 공격의 대기 중에도 표적을 공유한다.
    public float BasicAttackCooldown
    {
        get
        {
            if (AutoWeapons.Count == 0)
            {
                return _basicCooldown;
            }
            float remaining = 0;
            foreach (var weapon in AutoWeapons)
            {
                remaining = UnityEngine.Mathf.Max(remaining, weapon.AttackCooldown);
            }
            return remaining;
        }
        set
        {
            _basicCooldown = value;
            foreach (var weapon in AutoWeapons)
            {
                weapon.AttackCooldown = value;
            }
        }
    }

    internal CombatStats AnchorStats;
    public float WeaponRange(float unit, bool shortest = false)
    {
        if (LabProfile.Free) return BasicAttack == null ? 0 : BasicAttackMath.Range(BasicAttack, AnchorStats, unit);
        if (AutoWeapons.Count == 0)
        {
            return BasicAttackMath.Range(BasicAttack, Stats, unit);
        }
        float range = shortest ? float.PositiveInfinity : 0f;
        foreach (var weapon in AutoWeapons)
        {
            float current = BasicAttackMath.Range(weapon.Basic, weapon.Stats, unit);
            range = shortest ? UnityEngine.Mathf.Min(range, current) : UnityEngine.Mathf.Max(range, current);
        }
        return range;
    }
    public MemberCommand LastBasicTarget { get; internal set; }
    public MemberCommand PendingAssistTarget { get; internal set; }
    public string LastSkillHitItem { get; set; }
    public long LastSkillHitStep { get; set; }
    public List<int> LastSkillHit { get; } = new();
    public List<(int Id, float Distance, bool WasLockedToSource)> LastSkillTaunt { get; } = new();
    public CombatStats Stats { get; set; }
    public MemberAttackMotion AttackMotion { get; } = new();
    public List<PendingCombatAction> PendingActionList { get; } = new();
    // 주기 보호막 채움 값(B6, 상한 Stats.Shield와 따로)
    public float ShieldRefill { get; set; }
    // 나눔 추가 효과가 켜져 있는가(B6)
    public bool HasShare { get; set; }
    public float HealClock { get; set; }
    public float ShieldClock { get; set; }
    public float ShareClock { get; set; }
    // 나눔 제공자 대원 번호, 없으면 −1
    public int ShareProvider { get; set; } = -1;
    public float SharePeriod { get; set; }
    // 장착 순서 = 아이템 칸 번호
    public IReadOnlyList<BattleItemSlot> SlotList => _slotList;
    // 칸을 만들 때의 장착 목록(웨이브를 열 때 바뀌었는지 비교)
    public IReadOnlyList<string> EquippedItemIdList => _equippedItemIdList;

    public void SetSlots(IReadOnlyList<string> equippedItemIdList, IEnumerable<BattleItemSlot> slots)
    {
        _equippedItemIdList.Clear();
        _equippedItemIdList.AddRange(equippedItemIdList);
        _slotList.Clear();
        _slotList.AddRange(slots);
    }

    internal void CancelPendingActions()
    {
        foreach (var action in PendingActionList)
        {
            if (action.Slot?.Basic != null)
            {
                action.Slot.SkillCooldown = 0f;
            }
        }
        PendingActionList.Clear();
        AttackMotion.Stop();
    }

    public void ResetClocks()
    {
        BasicAttackCooldown = 0;
        LastBasicTarget = default;
        PendingAssistTarget = default;
        CancelPendingActions();
        HealClock = 0f;
        ShieldClock = 0f;
        ShareClock = 0f;
        ShareProvider = -1;
        SharePeriod = 0f;
    }
}

// 아이템 칸 하나
public class BattleItemSlot
{
    public ItemData Item { get; }
    public BasicAttackData Basic { get; internal set; }
    public float AttackCooldown { get; internal set; }
    public int AttackCount { get; internal set; }
    // 발동 쿨(발동 아이템)
    public float SkillCooldown { get; set; }
    public bool IsSkillQueued { get; set; }
    public int SkillHitCount { get; set; }
    public bool IsSkillSlot { get; set; }
    public SkillRejectReason LastReject { get; set; }

    public void CancelQueue()
    {
        if (!IsSkillQueued) return;
        IsSkillQueued = false;
        LastReject = SkillRejectReason.Cancelled;
    }
    // 파동 쿨(추가 효과 pulse, B6). 발동 쿨과 따로 돈다
    public float PulseCooldown { get; set; }
    // 마지막 발동 주기(쿨타임 막대의 분모)
    public float LastPeriod { get; set; }
    // "발동!" 표시 남은 초
    public float FiredSeconds { get; set; }
    // 부유 무기 연출에 쓰는 타격 시점의 표적 상대 위치.
    public Vector2 ReleaseOffset { get; internal set; }
    // 이 발동 아이템을 위한 능력치(B3). 지속 아이템은 대원 전체 값
    public CombatStats Stats { get; set; }
    // 등급 배수(B2)
    public float GradeMultiplier { get; set; }
    // 추가 효과 파동이 적용되는 칸(B6, 쿨이 도는 지속 칸)
    public bool IsPulse { get; set; }
    // 하단 칸에 보일 남은 쿨: 지속 아이템은 파동 쿨, 발동 아이템은 발동 쿨
    public float DisplayCooldown => Item.Mode == ItemMode.Passive ? PulseCooldown : SkillCooldown;

    public BattleItemSlot(ItemData item)
    {
        Item = item;
    }

    public void ResetCooldown()
    {
        CancelQueue();
        AttackCooldown = 0f;
        SkillCooldown = 0f;
        PulseCooldown = 0f;
        LastPeriod = 0f;
        FiredSeconds = 0f;
        ReleaseOffset = default;
    }
}

// 발동 때 확정한 능력치·방향·대상. 타격 전 쓰러지거나 웨이브가 끝나면 취소한다.
public class PendingCombatAction
{
    public BattleItemSlot Weapon { get; internal set; }
    internal bool HasWeaponHit, Siphoned, Detonated, Slaughtered;
    internal HashSet<int> PassiveTargets;
    internal float UnmodifiedPower;
    public BattleItemSlot Slot { get; }
    public ItemMode Mode { get; }
    public string Effect { get; }
    public bool IsTaunt { get; }
    public int OwnerMember { get; }
    public float Range { get; }
    public float Power { get; }
    public UnityEngine.Vector2 Direction { get; }
    public Monster Target { get; internal set; }
    public List<PartyMember> HealTargetList { get; }

    public PendingCombatAction(int owner, ItemMode mode, string effect, bool isTaunt, BattleItemSlot slot, float range, float power, UnityEngine.Vector2 direction,
        Monster target, List<PartyMember> healTargetList)
    {
        OwnerMember = owner;
        Mode = mode;
        Effect = effect;
        IsTaunt = isTaunt;
        Slot = slot;
        Range = range;
        Power = power;
        Direction = direction;
        Target = target;
        HealTargetList = healTargetList;
    }
}
