using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 자동 전투(기획서 B5~B7, 예전 DSGame.EquipmentCombat·Combat 투사체 부분). CombatModel을 쓰는 유일한 곳이고,
// 대원의 최대 HP·유효 방어·보호막과 판·웨이브 시작·부활의 HP도 여기서 쓴다(설계 브리핑 "필드별 작성 권한").
// 난수를 쓰지 않는다(B8). RunService.Step의 고정 간격 안에서만 돈다.
public class CombatService
{
    // 범위 발동 고리 표시 시간(기획서 F절)
    private const float BurstSeconds = 0.25f;
    // 점 고리(단일 회복 대상·연쇄 명중) 반경, 바닥 단위(예전 Burst 값)
    private const float PointBurstRadius = 25f;
    // 회복 시계 비교 여유(예전 1e-4)
    private const float ClockTolerance = 1e-4f;

    private readonly LabPassiveCombatRules _passives;
    private readonly ZoneTravelModel _travel;
    private readonly RunModel _run;
    private readonly float _unitScale;
    private readonly CommandModel _commands;
    private readonly CombatModel _combatModel;
    private readonly EventBus _eventBus;
    private long _visualStep;
    private readonly PartyModel _partyModel;
    private readonly ViewRulesData _viewRules;
    private readonly PartyService _partyService;
    private readonly MonsterModel _monsterModel;
    private readonly MonsterService _monsterService;
    private readonly ItemRepository _itemRepository;
    private readonly CharacterRepository _characterRepository;
    private readonly EquipmentStatService _equipmentStatService;
    private readonly CombatRulesData _rules;

    private readonly List<PartyMember> _healTargetList = new();
    private readonly HashSet<int> _chainHitIdSet = new();

    public CombatService(CombatModel combatModel, PartyModel partyModel, PartyService partyService, MonsterModel monsterModel,
        MonsterService monsterService, ItemRepository itemRepository, CharacterRepository characterRepository,
        EquipmentStatService equipmentStatService, CombatRulesRepository combatRulesRepository, ViewRulesData viewRules, CommandModel commands, ZoneTravelModel travel, RunModel run, RunRulesData runRules, EventBus eventBus = null, LabPassiveCombatRules passives = null)
    {
        _passives = passives;
        passives?.Connect(monsterService, partyService);
        _combatModel = combatModel;
        _commands = commands;
        _travel = travel;
        _run = run;
        _unitScale = runRules.UnitScale;
        _eventBus = eventBus;
        _partyModel = partyModel;
        _viewRules = viewRules;
        _partyService = partyService;
        _monsterModel = monsterModel;
        _monsterService = monsterService;
        _itemRepository = itemRepository;
        _characterRepository = characterRepository;
        _equipmentStatService = equipmentStatService;
        _rules = combatRulesRepository.Rules;
    }

    // 한 판 시작(B7): 칸을 장착 목록으로 새로(쿨 0), 발동 수·부활 기록 0, 최대 HP 계산 후 HP = 최대 HP
    public void BeginPassiveZone(ProgressService progress) => _passives?.Begin(progress);
    public void EndPassiveZone() => _passives?.Clear();

    public void ResetRun()
    {
        _eventBus?.Publish(new GameEvent.MemberVisualResetEvent { MemberIndex = -1, Reason = "run-start" });
        var memberList = _partyModel.MemberList;
        var stateList = new List<MemberCombatState>(memberList.Count);
        for (var i = 0; i < memberList.Count; i++)
        {
            var state = new MemberCombatState();
            RebuildSlots(state, memberList[i]);
            stateList.Add(state);
        }

        foreach (var old in _combatModel.MemberStateList)
            foreach (var slot in old.SkillSlotList) slot.CancelQueue();
        _combatModel.CounterAttackCount = 0;
        _combatModel.SetMemberStates(stateList);
        _combatModel.ClearFireCounts();
        _combatModel.ClearProjectiles();
        for (var i = 0; i < memberList.Count; i++)
        {
            RefreshStats(i);
            memberList[i].Hp = memberList[i].MaxHp;
        }
    }

    public void AddMemberState()
    {
        var index = _combatModel.MemberStateList.Count;
        var member = _partyModel.MemberList[index];
        var state = new MemberCombatState();
        RebuildSlots(state, member);
        _combatModel.AddMemberState(state);
        RefreshStats(index);
        member.Hp = member.MaxHp;
        member.Shield = state.Stats.StartShield;
    }

    // 웨이브를 열 때(B7): 장착 목록이 바뀐 대원만 칸을 새로, 능력치 다시 계산, 산 대원 보호막 = 시작 보호막, 시계 0
    public void PrepareWave(bool firstWave = false)
    {
        _eventBus?.Publish(new GameEvent.MemberVisualResetEvent { MemberIndex = -1, Reason = "wave-start" });
        var memberList = _partyModel.MemberList;
        for (var i = 0; i < memberList.Count; i++)
        {
            var member = memberList[i];
            var state = _combatModel.MemberStateList[i];
            state.LastSkillHit.Clear();
            state.LastSkillTaunt.Clear();
            state.LastSkillHitItem = null;
            foreach (var skill in state.SkillSlotList) skill.CancelQueue();
            if ((LabProfile.Free && firstWave) || !IsSameItems(state.EquippedItemIdList, member.EquippedItemIdList))
            {
                RebuildSlots(state, member);
            }
            else if (LabProfile.Free)
            {
                foreach (var slot in state.SlotList)
                {
                    slot.PulseCooldown = 0f;
                    slot.FiredSeconds = 0f;
                    slot.ReleaseOffset = default;
                }
            }

            RefreshStats(i);
            member.Hp = Mathf.Min(member.Hp, member.MaxHp);
            if (member.IsAlive)
            {
                member.Shield = state.Stats.StartShield;
            }

            state.ResetClocks();
        }

        _combatModel.ClearProjectiles(betweenWaves: true);
    }

    public void ClearProjectiles()
    {
        _combatModel.ClearProjectiles();
        foreach (var state in _combatModel.MemberStateList)
        {
            foreach (var skill in state.SkillSlotList) skill.CancelQueue();
            state.CancelPendingActions();
        }
    }


    // 한 걸음(RunService.Step ④): 나눔 제공자 → 대원 순서대로 지속 효과·발동 → 투사체 이동·명중 → 고리 시간
    public void Step(float deltaSeconds)
    {
        // 이 걸음에서 새로 발사한 탄에 발사 전의 경과 시간을 더하지 않는다.
        int inFlight = _combatModel.ProjectileList.Count;
        _visualStep++;
        _combatModel.StepCues(deltaSeconds);
        _passives?.Tick(deltaSeconds);
        RefreshShareProviders();
        var memberList = _partyModel.MemberList;
        for (var i = 0; i < memberList.Count; i++)
        {
            var member = memberList[i];
            var state = _combatModel.MemberStateList[i];
            if (!member.IsAlive)
            {
                foreach (var skill in state.SkillSlotList) skill.CancelQueue();
                state.CancelPendingActions();
                continue;
            }

            if (state.AttackMotion.Advance(deltaSeconds))
            {
                var hit = new DQHitRecord(state.AttackMotion.AttackId, _visualStep, state.AttackMotion.Facing, state.AttackMotion.SkillItemId);
                bool released = false;
                foreach (var action in state.PendingActionList)
                {
                    released |= ResolveAction(member, action);
                }

                state.PendingActionList.Clear();
                if (released)
                {
                    _eventBus?.Publish(new GameEvent.MemberAttackHitEvent { MemberIndex = i, Hit = hit });
                }
            }

            foreach (var slot in state.SlotList)
            {
                slot.FiredSeconds = Mathf.Max(0f, slot.FiredSeconds - deltaSeconds);
            }

            StepPassive(i, member, state, deltaSeconds);
            foreach (var skill in state.SkillSlotList)
            {
                skill.SkillCooldown -= deltaSeconds;
                if (_travel.IsTraveling) skill.CancelQueue();
                if (!skill.IsSkillQueued) continue;
                skill.IsSkillQueued = false;
                if (!Reserve(i, member, state, skill)) skill.LastReject = SkillRejectReason.NoTarget;
            }
            if (_itemRepository.UsesAutoWeapons)
            {
                for (int w = 0; w < state.AutoWeapons.Count; w++)
                {
                    var weapon = LabProfile.Free ? state.DisplayWeapon(w) : state.AutoWeapons[w];
                    float previous = weapon.AttackCooldown;
                    weapon.AttackCooldown = Mathf.Max(0f, previous - deltaSeconds);
                    if (weapon.AttackCooldown <= ClockTolerance && !_commands.HasMovedThisStep[i] && !_travel.IsTraveling
                        && Reserve(i, member, state, null, weapon) && previous > 0f)
                    {
                        // 고정 시간 간격의 나머지만 넘긴다. 표적이 없던 시간은 누적하지 않는다.
                        weapon.AttackCooldown -= Mathf.Min(weapon.AttackCooldown, Mathf.Max(0, deltaSeconds - previous));
                    }
                }
                if (LabProfile.Free && SkillInputBlock == SkillRejectReason.None)
                {
                    foreach (var weapon in state.AutoWeapons)
                    {
                        float previous = weapon.SkillCooldown;
                        weapon.SkillCooldown = Mathf.Max(0f, previous - deltaSeconds);
                        if (weapon.SkillCooldown <= ClockTolerance && !_commands.HasMovedThisStep[i] &&
                            Reserve(i, member, state, weapon) && previous > 0f)
                        {
                            weapon.SkillCooldown = Mathf.Max(0f, weapon.SkillCooldown - Mathf.Max(0f, deltaSeconds - previous));
                        }
                    }
                }
                continue;
            }
            state.BasicAttackCooldown -= deltaSeconds;
            if (state.BasicAttackCooldown <= 0 && !_commands.HasMovedThisStep[i] && !_travel.IsTraveling &&
                _characterRepository.Get(member.CharacterId).BasicAttack != null)
                Reserve(i, member, state, null);
        }

        StepProjectiles(deltaSeconds, inFlight);
        foreach (var burst in _combatModel.BurstList)
        {
            burst.RemainingSeconds -= deltaSeconds;
        }

        _combatModel.RemoveEndedBursts();
    }

    private void RebuildSlots(MemberCombatState state, PartyMember member)
    {
        var slotList = new List<BattleItemSlot>(member.EquippedItemIdList.Count);
        foreach (var itemId in member.EquippedItemIdList)
        {
            slotList.Add(new BattleItemSlot(_itemRepository.Get(itemId)));
        }

        state.SkillSlotList.Clear();
        state.AutoWeapons.Clear();
        var role = _characterRepository.Get(member.CharacterId).Role;
        foreach (var slot in slotList)
        {
            if (_itemRepository.UsesAutoWeapons && slot.Item.Mode != ItemMode.Passive)
            {
                slot.Basic = _itemRepository.BasicAttack(_characterRepository.Get(member.CharacterId), slot.Item);
                if (slot.Basic != null)
                {
                    state.AutoWeapons.Add(slot);
                }
                continue;
            }
            slot.IsSkillSlot = slot.Item.Mode != ItemMode.Passive && slot.Item.Role == role &&
                state.SkillSlotList.Count < _rules.MaxSkillSlots;
            if (slot.IsSkillSlot) state.SkillSlotList.Add(slot);
        }
        state.BasicAttack = _characterRepository.Get(member.CharacterId).BasicAttack;
        state.SetSlots(member.EquippedItemIdList, slotList);
    }

    // 대원 전체·칸별 능력치와 등급 배수, 파동 칸·나눔·보호막 채움 값을 다시 계산하고 최대 HP·유효 방어를 쓴다
    internal void ApplyLabLevel(int index, int level)
    {
        var member = _partyModel.MemberList[index];
        float oldMax = member.MaxHp;
        member.Level = level;
        RefreshStats(index);
        if (member.IsAlive) member.Hp += member.MaxHp - oldMax;
    }

    private void RefreshStats(int memberIndex)
    {
        var member = _partyModel.MemberList[memberIndex];
        var state = _combatModel.MemberStateList[memberIndex];
        var character = _characterRepository.Get(member.CharacterId);
        var equipped = state.EquippedItemIdList;
        state.Stats = _equipmentStatService.Calculate(memberIndex, character, equipped, -1, member.Level);
        state.ShieldRefill = 0f;
        state.HasShare = false;
        for (var slotIndex = 0; slotIndex < state.SlotList.Count; slotIndex++)
        {
            var slot = state.SlotList[slotIndex];
            var item = slot.Item;
            slot.GradeMultiplier = _equipmentStatService.GetGradeMultiplier(memberIndex, slotIndex);
            slot.Stats = item.Mode == ItemMode.Passive
                ? state.Stats
                : _equipmentStatService.Calculate(memberIndex, character, equipped, slotIndex, member.Level);
            var isBonusActive = _equipmentStatService.IsBonusActive(memberIndex, equipped, slotIndex);
            slot.IsPulse = isBonusActive && item.BonusEffect == ItemEffectKind.Pulse;
            if (isBonusActive && item.BonusEffect == ItemEffectKind.Shield)
            {
                state.ShieldRefill = Mathf.Max(state.ShieldRefill, item.BonusValue * slot.GradeMultiplier);
            }

            if (isBonusActive && item.BonusEffect == ItemEffectKind.Share)
            {
                state.HasShare = true;
            }
        }

        if (LabProfile.Free)
        {
            var anchor = member.AnchorSlot >= 0 ? state.SlotList[member.AnchorSlot] : null;
            state.BasicAttack = anchor?.Basic;
            state.HeldWeaponIndex = anchor == null ? 0 : state.AutoWeapons.IndexOf(anchor);
            state.AnchorStats = anchor?.Stats ?? default;
        }
        member.MaxHp = state.Stats.MaxHp;
        member.Defense = state.Stats.Defense;
    }

    private static bool IsSameItems(IReadOnlyList<string> a, IReadOnlyList<string> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        for (var i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i])
            {
                return false;
            }
        }

        return true;
    }

    // 받는 대원마다 나눔 제공자 = 나눔이 켜진 다른 산 대원 중 회복 ÷ 주기가 가장 큰 대원. 제공자나 주기가 바뀌면 나눔 시계 0
    private void RefreshShareProviders()
    {
        var memberList = _partyModel.MemberList;
        for (var receiver = 0; receiver < memberList.Count; receiver++)
        {
            var provider = -1;
            var bestRate = 0f;
            if (memberList[receiver].IsAlive)
            {
                for (var i = 0; i < memberList.Count; i++)
                {
                    var candidate = _combatModel.MemberStateList[i];
                    if (i == receiver || !memberList[i].IsAlive || !candidate.HasShare)
                    {
                        continue;
                    }

                    var rate = candidate.Stats.Heal / GetHealPeriod(candidate.Stats);
                    if (rate > bestRate)
                    {
                        bestRate = rate;
                        provider = i;
                    }
                }
            }

            var period = provider < 0 ? 0f : GetHealPeriod(_combatModel.MemberStateList[provider].Stats);
            var state = _combatModel.MemberStateList[receiver];
            if (state.ShareProvider != provider || !Mathf.Approximately(state.SharePeriod, period))
            {
                state.ShareProvider = provider;
                state.SharePeriod = period;
                state.ShareClock = 0f;
            }
        }
    }

    private float GetHealPeriod(CombatStats stats) => _rules.HealPeriod / (1f + stats.Haste);

    // 지속 효과(B6): 자기 회복, 나눔, 보호막, 파동
    private void StepPassive(int owner, PartyMember member, MemberCombatState state, float deltaSeconds)
    {
        if (state.Stats.Heal > 0f)
        {
            var healPeriod = GetHealPeriod(state.Stats);
            state.HealClock += deltaSeconds;
            while (state.HealClock + ClockTolerance >= healPeriod)
            {
                state.HealClock -= healPeriod;
                _partyService.Heal(member, state.Stats.Heal);
            }
        }

        if (state.ShareProvider >= 0)
        {
            var providerHeal = _combatModel.MemberStateList[state.ShareProvider].Stats.Heal;
            state.ShareClock += deltaSeconds;
            while (state.ShareClock + ClockTolerance >= state.SharePeriod)
            {
                state.ShareClock -= state.SharePeriod;
                _partyService.Heal(member, providerHeal);
            }
        }

        member.Shield = Mathf.Min(member.Shield, state.Stats.Shield);
        if (state.ShieldRefill > 0f)
        {
            state.ShieldClock += deltaSeconds;
            while (state.ShieldClock + ClockTolerance >= _rules.ShieldPeriod)
            {
                state.ShieldClock -= _rules.ShieldPeriod;
                member.Shield = Mathf.Max(member.Shield, state.ShieldRefill);
            }
        }
        else
        {
            state.ShieldClock = 0f;
        }

        foreach (var slot in state.SlotList)
        {
            if (!slot.IsPulse)
            {
                continue;
            }

            slot.PulseCooldown -= deltaSeconds;
            if (slot.PulseCooldown > 0f)
            {
                continue;
            }

            var item = slot.Item;
            slot.PulseCooldown = item.EffectInterval;
            // 발동 아이템 칸의 표시(마지막 주기·발동!)는 발동 쪽 것이다. 지속 아이템 칸만 파동으로 표시한다
            if (item.Mode == ItemMode.Passive)
            {
                slot.LastPeriod = item.EffectInterval;
                slot.FiredSeconds = _rules.FiredSeconds;
            }

            _combatModel.AddFireCount(item.Id);
            AddBurst(member.Position, item.EffectRadius, item.Id, BurstEffectKind.Pulse);
            var damage = item.BonusValue * slot.GradeMultiplier;
            foreach (var monster in _monsterModel.MonsterList)
            {
                if (monster.CanBeTargeted && Vector2.Distance(member.Position, monster.Position) <= item.EffectRadius)
                {
                    _monsterService.ApplyDamage(monster, damage, owner, false);
                }
            }
        }
    }

    public SkillRejectReason SkillInputBlock
    {
        get
        {
            if (_run.Phase.CurrentValue != RunPhase.Battle) return SkillRejectReason.NotBattle;
            if (_travel.IsTraveling) return SkillRejectReason.Traveling;
            if (_run.IsPaused.CurrentValue) return SkillRejectReason.Paused;
            return SkillRejectReason.None;
        }
    }

    public bool TryUseSkill(int member, int k, out SkillRejectReason reason)
    {
        reason = SkillInputBlock;
        if (reason != SkillRejectReason.None) return false;
        if (!_partyModel.MemberList[member].IsAlive) { reason = SkillRejectReason.MemberDown; return false; }
        var slots = _combatModel.MemberStateList[member].SkillSlotList;
        if (k < 0 || k >= slots.Count) { reason = SkillRejectReason.NoSlot; return false; }
        var slot = slots[k];
        if (slot.IsSkillQueued) reason = SkillRejectReason.Queued;
        else if (slot.SkillCooldown > 0) reason = SkillRejectReason.Cooling;
        slot.LastReject = reason;
        if (reason != SkillRejectReason.None) return false;
        slot.IsSkillQueued = true;
        return true;
    }

    // 입력은 기존대로 받되, 이번 걸음에서 쓸 수 있는 버튼만 밝게 표시한다.
    public bool HasSkillTarget(int index, BattleItemSlot slot)
    {
        if (slot.Item.Skill.TauntRadius > 0)
        {
            return true;
        }
        var member = _partyModel.MemberList[index];
        float range = AttackRange(member, _combatModel.MemberStateList[index], slot);
        if (!slot.Item.IsHealMode)
        {
            return CombatTargetRule.AttackTarget(member, _commands[index], _monsterModel.MonsterList,
                _partyModel, range, true) != null;
        }
        var allies = _partyModel.MemberList;
        for (int i = 0; i < allies.Count; i++)
        {
            if (CanHeal(allies[i], member.Position, range))
            {
                return true;
            }
        }
        return false;
    }

    private float AttackRange(PartyMember member, MemberCombatState state, BattleItemSlot slot, BattleItemSlot weapon = null)
    {
        if (LabProfile.Free && slot?.Basic != null)
        {
            return BasicAttackMath.Range(slot.Basic, slot.Stats, 1f / _unitScale) * slot.Item.Skill.RangeScale;
        }
        float range = slot == null ? BasicAttackMath.Range(weapon?.Basic ?? state.BasicAttack, weapon?.Stats ?? state.Stats, LabProfile.Free ? 1f / _unitScale : _rules.RangeUnit)
            : _equipmentStatService.GetRange(slot.Item, slot.Stats) * slot.Item.Skill.RangeScale;
        return range;
    }

    private static bool CanHeal(PartyMember member, Vector2 position, float range) =>
        member.IsAlive && member.Hp < member.MaxHp && Vector2.Distance(member.Position, position) <= range;

    private bool Reserve(int i, PartyMember member, MemberCombatState state, BattleItemSlot slot, BattleItemSlot weapon = null)
    {
        var character = _characterRepository.Get(member.CharacterId);
        bool autoSkill = LabProfile.Free && slot?.Basic != null;
        var basic = weapon?.Basic ?? slot?.Basic ?? state.BasicAttack;
        var item = slot?.Item;
        var skill = item?.Skill;
        var mode = item != null ? item.Mode : basic.Mode switch
        {
            "melee" => ItemMode.Melee, "projectile" => ItemMode.Projectile, "heal" => ItemMode.Heal,
            _ => throw new System.InvalidOperationException(basic.Mode)
        };
        var range = AttackRange(member, state, slot, weapon);
        var command = _commands[i];
        Monster nearest = null;
        List<PartyMember> healTargetList = null;
        Vector2 direction;
        if (mode == ItemMode.Heal || mode == ItemMode.HealArea)
        {
            FindHealTargets(member.Position, range);
            if (!LabProfile.Free && mode == ItemMode.Heal && command.Kind == CommandKind.Heal)
            {
                var ally = _partyModel.MemberList[command.TargetMember];
                if (_healTargetList.Contains(ally))
                {
                    _healTargetList.Remove(ally);
                    _healTargetList.Insert(0, ally);
                }
                else if (item == null) return false;
            }
            if (_healTargetList.Count == 0) return false;
            healTargetList = new List<PartyMember>(_healTargetList);
            direction = (healTargetList[0].Position - member.Position).normalized;
        }
        else
        {
            nearest = LabProfile.Free && (weapon != null || autoSkill)
                ? CombatTargetRule.WeaponTarget(member, command, _monsterModel.MonsterList, _partyModel, range, (weapon ?? slot).Item.Id)
                : CombatTargetRule.AttackTarget(member, command, _monsterModel.MonsterList, _partyModel,
                    range, item != null || (LabProfile.Free && command.Kind != CommandKind.Guard), canAttackNearby: LabProfile.Active == LabMode.Command);
            if (LabProfile.Free && !autoSkill && nearest == null) nearest = FindNearestMonster(member.Position, range, null);
            if (nearest == null && (autoSkill || skill == null || skill.TauntRadius <= 0)) return false;
            direction = nearest != null ? (nearest.Position - member.Position).normalized :
                (state.AttackMotion.Facing.IsFlipped ? Vector2.left : Vector2.right);
        }

        float power;
        if (item == null)
        {
            var stats = weapon?.Stats ?? state.Stats;
            power = BasicAttackMath.Power(basic, character, stats, member.Level) * (weapon?.GradeMultiplier ?? 1f);
            float period = BasicAttackMath.Period(basic, stats);
            if (LabProfile.Free && weapon != null)
            {
                power = FreeWeaponPower(member, character, weapon);
                period = basic.Interval / (1 + stats.Haste + (_passives?.Speed(member) ?? 0));
            }
            if (weapon == null)
            {
                state.BasicAttackCooldown = period;
            }
            else
            {
                weapon.LastPeriod = weapon.AttackCooldown = period;
            }
            if (weapon == null || (!LabProfile.Free && mode != ItemMode.Heal))
            {
                RecordBasicAttack(character.Id, weapon);
            }
            if (nearest != null && command.Kind != CommandKind.Attack) _combatModel.CounterAttackCount++;
        }
        else
        {
            power = (autoSkill ? FreeWeaponPower(member, character, slot) :
                _equipmentStatService.GetPower(item, slot.GradeMultiplier, character, slot.Stats, member.Level)) * skill.PowerScale;
            slot.SkillCooldown = skill.Cooldown / (1 + slot.Stats.Haste);
            if (!autoSkill)
            {
                slot.LastPeriod = slot.SkillCooldown;
                slot.FiredSeconds = _rules.FiredSeconds;
                _combatModel.AddFireCount("skill:" + item.Id);
            }
        }
        // 이동 명령이나 단순 추격은 합류 신호가 아니다. 공격이 실제로 시작된 표적만 공유한다.
        if (nearest != null && !autoSkill && LabProfile.Active != LabMode.Main)
        {
            state.PendingAssistTarget = new MemberCommand(CommandKind.Attack,
                monsterId: nearest.Id, version: nearest.PlacementVersion);
        }
        if (item == null)
        {
            state.LastBasicTarget = nearest != null ? state.PendingAssistTarget : default;
        }
        var effect = item == null ? basic.Effect : _itemRepository.SkillEffect(item);
        if (item == null && basic.Mode == "heal" && nearest != null) effect = "firestaff";
        var action = new PendingCombatAction(i, mode, effect, skill?.Taunt ?? (basic.Taunt && (!LabProfile.Free || state.BasicAttack?.Mode == "melee")),
            slot, range, power, direction, nearest, healTargetList) { Weapon = weapon };
        if (LabProfile.Free && weapon != null)
            action.UnmodifiedPower = basic.Power * weapon.GradeMultiplier * HeroStatMath.Resolve(character, member.Level).atk;
        // 그림 키가 없는 임시 도형은 종전처럼 즉시 실행한다.
        if (character.Motion == null)
        {
            ResolveAction(member, action);
            return true;
        }

        if (!state.AttackMotion.IsPreparing)
        {
            var shortestPeriod = basic != null ? BasicAttackMath.Period(basic, state.Stats) : float.MaxValue;
            foreach (var automatic in state.AutoWeapons)
            {
                shortestPeriod = Mathf.Min(shortestPeriod, BasicAttackMath.Period(automatic.Basic, automatic.Stats));
            }
            foreach (var equipped in state.SkillSlotList)
                shortestPeriod = Mathf.Min(shortestPeriod, equipped.Item.Skill.Cooldown / (1 + equipped.Stats.Haste));

            // 목표 쪽으로 공격. 자기 치유는 마지막 공격 방향(초기 앞)을 유지한다.
            var facing = SideFacingMath.Facing(state.AttackMotion.Facing, direction.x, .001f);
            state.AttackMotion.Start(character.Motion, facing, shortestPeriod);
        }

        if (slot != null)
        {
            state.AttackMotion.MarkSkill(slot.Item.Id);
            _combatModel.Cue(SkillCueKind.Cast, item.Id, member.Position, AimPoint(member, action),
                member: member, target: nearest, duration: state.AttackMotion.HitSeconds - state.AttackMotion.Elapsed, slot: slot);
        }
        state.PendingActionList.Add(action);
        return true;
    }

    private float FreeWeaponPower(PartyMember member, CharacterData character, BattleItemSlot slot) =>
        _itemRepository.FreePower(_partyService.SavedHero(member.CharacterId), slot.Basic, slot.Item.Id,
            slot.GradeMultiplier, slot.Stats.Attack, HeroStatMath.Resolve(character, member.Level).atk, member.EquippedItemIdList);

    private void RecordBasicAttack(string owner, BattleItemSlot weapon)
    {
        if (weapon != null)
        {
            weapon.AttackCount++;
            _combatModel.AddFireCount(weapon.Item.Id);
        }
        _combatModel.AddFireCount("basic:" + owner);
    }

    private static Vector2 AimPoint(PartyMember member, PendingCombatAction action)
    {
        if (action.Target != null && action.Target.CanBeTargeted) return action.Target.Position;
        if (action.HealTargetList != null && action.HealTargetList.Count > 0) return action.HealTargetList[0].Position;
        return member.Position + action.Direction * action.Range;
    }

    private bool ResolveAction(PartyMember member, PendingCombatAction action)
    {
        var slot = action.Slot;
        var skill = slot?.Item.Skill;
        var state = _combatModel.MemberStateList[action.OwnerMember];
        if (LabProfile.Free && action.Weapon != null)
        {
            if (_commands.HasMovedThisStep[action.OwnerMember] || _travel.IsTraveling)
            {
                action.Weapon.AttackCooldown = 0;
                return false;
            }
            if (action.Mode != ItemMode.Heal)
            {
                action.Target = CombatTargetRule.WeaponTarget(member, _commands[action.OwnerMember], _monsterModel.MonsterList,
                    _partyModel, action.Range, action.Weapon.Item.Id);
                if (action.Target == null) { action.Weapon.AttackCooldown = 0; return false; }
            }
        }
        if (LabProfile.Free && slot?.Basic != null)
        {
            if (SkillInputBlock != SkillRejectReason.None || _commands.HasMovedThisStep[action.OwnerMember])
            {
                slot.SkillCooldown = 0;
                return false;
            }
            if (action.HealTargetList != null)
            {
                FindHealTargets(member.Position, action.Range);
                if (_healTargetList.Count == 0)
                {
                    slot.SkillCooldown = 0;
                    return false;
                }
                action.HealTargetList.Clear();
                action.HealTargetList.AddRange(_healTargetList);
            }
            else
            {
                action.Target = CombatTargetRule.WeaponTarget(member, _commands[action.OwnerMember],
                    _monsterModel.MonsterList, _partyModel, action.Range, slot.Item.Id);
                if (action.Target == null)
                {
                    slot.SkillCooldown = 0;
                    return false;
                }
            }
            _combatModel.AddFireCount("skill:" + slot.Item.Id);
        }
        if (skill != null)
        {
            slot.SkillHitCount++;
            var halfAngle = skill.HalfAngle > 0 ? skill.HalfAngle :
                action.Mode == ItemMode.Sweep ? _rules.SweepHalfAngle : _rules.MeleeHalfAngle;
            var shotCount = action.Mode == ItemMode.Projectile ? 1 + slot.Stats.ExtraShots + skill.ExtraShots :
                action.Mode == ItemMode.Explosion ? 1 : 0;
            _combatModel.AddCue(new SkillCue { Kind = SkillCueKind.Release, Id = slot.Item.Id,
                From = member.Position, To = AimPoint(member, action), Radius = action.Range, HalfAngle = halfAngle,
                AreaTauntRadius = skill.TauntRadius / _unitScale, Index = shotCount, Target = action.Target,
                Member = member, Slot = slot, Duration = .52f });
            if (action.Mode == ItemMode.Melee || action.Mode == ItemMode.Sweep)
            {
                state.LastSkillHit.Clear();
                state.LastSkillTaunt.Clear();
                state.LastSkillHitItem = slot.Item.Id;
                state.LastSkillHitStep = _visualStep;
            }
            if (skill.TauntRadius > 0)
                foreach (var monster in _monsterModel.MonsterList)
                {
                    var distance = Vector2.Distance(monster.Position, member.Position) * _unitScale;
                    if (!monster.CanBeTargeted || distance > skill.TauntRadius) continue;
                    state.LastSkillTaunt.Add((monster.Id, distance, monster.AggroMember == action.OwnerMember && monster.TauntSeconds > 0));
                    _monsterService.Taunt(monster, action.OwnerMember, _rules.TauntSeconds);
                    _combatModel.Cue(SkillCueKind.Taunt, slot.Item.Id, member.Position, monster.Position,
                        member: member, target: monster, duration: .60f);
                }
        }
        if (action.Weapon != null)
        {
            action.Weapon.FiredSeconds = _rules.FiredSeconds;
            if (LabProfile.Free && action.Mode != ItemMode.Heal) RecordBasicAttack(member.CharacterId, action.Weapon);
        }
        var power = action.Power;
        var range = action.Range;
        if (action.Mode == ItemMode.Heal || action.Mode == ItemMode.HealArea)
        {
            if (action.Weapon != null)
            {
                FindHealTargets(member.Position, range);
                if (_healTargetList.Count == 0)
                {
                    // 앞선 무기가 마지막 부상자를 회복했다. 다음 대상이 생기는 즉시 사용한다.
                    action.Weapon.AttackCooldown = 0;
                    action.Weapon.FiredSeconds = 0;
                    return false;
                }
                action.Weapon.ReleaseOffset = default;
                RecordBasicAttack(member.CharacterId, action.Weapon);
                action.HealTargetList.Clear();
                action.HealTargetList.AddRange(_healTargetList);
                var command = _commands[action.OwnerMember];
                if (!LabProfile.Free && command.Kind == CommandKind.Heal)
                {
                    var chosen = _partyModel.MemberList[command.TargetMember];
                    if (action.HealTargetList.Remove(chosen))
                    {
                        action.HealTargetList.Insert(0, chosen);
                    }
                }
            }
            foreach (var target in action.HealTargetList)
            {
                if (target.IsAlive)
                {
                    var before = target.Hp;
                    _partyService.Heal(target, power, member, skill == null ? HealSource.Basic : HealSource.Skill);
                    if (action.Weapon != null && target.Hp > before)
                    {
                        _combatModel.AddCue(new SkillCue
                        {
                            Kind = SkillCueKind.Heal, Id = action.Weapon.Item.Id, IsBasicWeapon = true,
                            Member = target, From = member.Position, To = target.Position, Duration = .48f,
                            HealthBefore = before / target.MaxHp, HealthAfter = target.Hp / target.MaxHp
                        });
                    }
                    if (skill != null && target.Hp > before)
                        _combatModel.AddCue(new SkillCue { Kind = SkillCueKind.Heal, Id = slot.Item.Id, Member = target,
                            From = member.Position, To = target.Position, HealthBefore = before / target.MaxHp,
                            HealthAfter = target.Hp / target.MaxHp, Duration = .72f });
                    if (action.Mode == ItemMode.Heal)
                    {
                        AddBurst(target.Position, PointBurstRadius, action.Effect, BurstEffectKind.Heal, skillId: slot?.Item.Id);
                    }
                }

                if (action.Mode == ItemMode.Heal)
                {
                    break;
                }
            }

            if (action.Mode == ItemMode.HealArea)
            {
                AddBurst(member.Position, range, action.Effect, BurstEffectKind.HealArea, skillId: slot?.Item.Id);
            }

            return true;
        }

        var nearest = action.Target;
        // 방향은 시위를 당기기 시작할 때 정했다. 맞는 프레임까지 적이 움직였으면 지금 자리로 다시 겨눈다
        var direction = nearest != null && nearest.CanBeTargeted
            ? (nearest.Position - member.Position).normalized
            : action.Direction;
        if (direction == Vector2.zero)
        {
            direction = action.Direction;
        }
        if (action.Weapon != null)
        {
            // 판정과 별도로, 근접 무기의 끝이 가까운 표적을 지나가지 않게 실제 거리도 남긴다.
            action.Weapon.ReleaseOffset = nearest != null ? nearest.Position - member.Position : direction * range;
        }
        switch (action.Mode)
        {
            case ItemMode.Melee:
                if (LabProfile.Free && action.Weapon != null)
                {
                    if (action.Weapon.Item.Id == "axe")
                    {
                        HitCone(member.Position, direction, range, _rules.SweepHalfAngle, action);
                        break;
                    }
                    Hit(nearest, power, action.OwnerMember, action.IsTaunt, action, direction);
                    AddBurst(member.Position, range, action.Effect, BurstEffectKind.Melee, direction);
                    break;
                }
                HitCone(member.Position, direction, range, skill?.HalfAngle > 0 ? skill.HalfAngle : _rules.MeleeHalfAngle, action);
                break;
            case ItemMode.Sweep:
                HitCone(member.Position, direction, range, skill?.HalfAngle > 0 ? skill.HalfAngle : _rules.SweepHalfAngle, action);
                break;
            case ItemMode.Chain:
                if (nearest.CanBeTargeted)
                {
                    HitChain(member.Position, nearest, slot.Stats.Chain + skill.Chain, slot.Item.Id, action);
                }
                break;
            case ItemMode.Projectile:
                if (LabProfile.Free && action.Weapon?.Item.Id == "firestaff")
                {
                    _combatModel.AddProjectile(new ProjectileState(_combatModel.TakeVisualId(), member.Position, direction,
                        _rules.ProjectileSpeed, power, range, 0, true, _rules.ExplosionRadius, nearest.Position,
                        action.Effect, action.OwnerMember, action.IsTaunt, nearest) { Action = action });
                    break;
                }
                var stats = action.Weapon?.Stats ?? slot?.Stats ?? default;
                stats.ExtraShots += skill?.ExtraShots ?? 0;
                stats.Pierce += skill?.Pierce ?? 0;
                ShootProjectiles(member.Position, direction, stats, power, range, action.Effect, action.OwnerMember, action.IsTaunt, nearest, action);
                break;
            case ItemMode.Explosion:
                var radius = _rules.ExplosionRadius * (1f + slot.Stats.Radius) * skill.RadiusScale;
                _combatModel.AddProjectile(new ProjectileState(_combatModel.TakeVisualId(), member.Position, direction,
                    _rules.ProjectileSpeed, power, range, 0, true, radius, nearest.Position, action.Effect, action.OwnerMember, action.IsTaunt, nearest) { Action = action });
                break;
            default:
                GameLogger.LogError($"[CombatService] {action.Effect}: mode {action.Mode} has no action");
                return false;
        }
        return true;
    }

    // 사거리 안(자기 포함) 쓰러지지 않고 HP < 최대 HP인 동료, HP 비율 오름차순(같으면 편성 순서)
    private void FindHealTargets(Vector2 position, float range)
    {
        _healTargetList.Clear();
        foreach (var member in _partyModel.MemberList)
        {
            if (!CanHeal(member, position, range))
            {
                continue;
            }

            // 안정 삽입: 비율이 같으면 앞에 넣은 대원(편성 순서)이 앞
            var ratio = member.Hp / member.MaxHp;
            var index = _healTargetList.Count;
            while (index > 0 && _healTargetList[index - 1].Hp / _healTargetList[index - 1].MaxHp > ratio)
            {
                index--;
            }

            _healTargetList.Insert(index, member);
        }
    }

    // 사거리 안 산 적 중 가장 가까운 적(같으면 먼저 생긴 적 = 목록 앞). excludedIdSet에 든 적은 뺀다
    private Monster FindNearestMonster(Vector2 position, float range, HashSet<int> excludedIdSet)
    {
        Monster nearest = null;
        var nearestDistance = float.MaxValue;
        foreach (var monster in _monsterModel.MonsterList)
        {
            if (!monster.CanBeTargeted || (excludedIdSet != null && excludedIdSet.Contains(monster.Id)))
            {
                continue;
            }

            var distance = Vector2.Distance(monster.Position, position);
            if (distance <= range && (distance < nearestDistance || (LabProfile.Free && distance == nearestDistance && nearest != null && monster.Id < nearest.Id)))
            {
                nearestDistance = distance;
                nearest = monster;
            }
        }

        return nearest;
    }

    private void HitCone(Vector2 origin, Vector2 direction, float range, float halfAngle, PendingCombatAction action, float multiplier = 1)
    {
        foreach (var monster in _monsterModel.MonsterList)
        {
            var offset = monster.Position - origin;
            if (monster.CanBeTargeted && offset.magnitude <= range && Vector2.Angle(direction, offset) <= halfAngle)
            {
                if (action.Slot != null)
                {
                    var member = _partyModel.MemberList[action.OwnerMember];
                    _combatModel.Cue(SkillCueKind.Impact, action.Slot.Item.Id, origin, monster.Position, member: member, target: monster);
                    if (action.IsTaunt && (action.Slot.Item.Skill.TauntRadius <= 0 ||
                        offset.magnitude * _unitScale > action.Slot.Item.Skill.TauntRadius))
                        _combatModel.Cue(SkillCueKind.Taunt, action.Slot.Item.Id, origin, monster.Position, member: member, target: monster, duration: .60f);
                    var state = _combatModel.MemberStateList[action.OwnerMember];
                    state.LastSkillHit.Add(monster.Id);
                    if (action.IsTaunt) state.LastSkillTaunt.Add((monster.Id, offset.magnitude * _unitScale,
                        monster.AggroMember == action.OwnerMember && monster.TauntSeconds > 0));
                }
                Hit(monster, action.Power * multiplier, action.OwnerMember, action.IsTaunt, action,
                    offset == Vector2.zero ? direction : offset);
            }
        }

        AddBurst(origin, range, action.Effect, BurstEffectKind.Melee, direction, skillId: action.Slot?.Item.Id);
    }

    // 대상부터 chainBaseHits + 추가 연쇄 번, 마지막 맞은 적에서 chainHopRange 안 아직 안 맞은 가장 가까운 산 적으로
    private void HitChain(Vector2 origin, Monster first, int extraChain, string weaponId, PendingCombatAction action)
    {
        _chainHitIdSet.Clear();
        var next = first;
        var hitCount = _rules.ChainBaseHits + extraChain;
        for (var n = 0; n < hitCount && next != null; n++)
        {
            _chainHitIdSet.Add(next.Id);
            Hit(next, action.Power, action.OwnerMember, action.IsTaunt, action, next.Position - origin);
            _combatModel.Cue(SkillCueKind.Chain, weaponId, origin, next.Position, index: n,
                member: _partyModel.MemberList[action.OwnerMember], target: next, duration: .42f + .04f * n);
            AddBurst(origin, PointBurstRadius, action.Effect, BurstEffectKind.Chain, endPosition: next.Position, skillId: weaponId);
            origin = next.Position;
            next = FindNearestMonster(next.Position, _rules.ChainHopRange, _chainHitIdSet);
        }
    }

    // 1 + 갈래 발을 (n − 갈래 × 0.5) × projectileSpread 각도로
    // 갈래는 발사 각을 유지하고 첫 피해는 모두 발사 당시의 표적에 준다.
    private void ShootProjectiles(Vector2 origin, Vector2 direction, CombatStats stats, float power, float range, string itemId, int owner, bool taunt,
        Monster target, PendingCombatAction action)
    {
        for (var n = 0; n <= stats.ExtraShots; n++)
        {
            var angle = (n - stats.ExtraShots * 0.5f) * _rules.ProjectileSpread;
            var heading = Rotate(direction, angle);
            _combatModel.AddProjectile(new ProjectileState(_combatModel.TakeVisualId(), origin, heading,
                _rules.ProjectileSpeed, power, range, stats.Pierce, false, 0f, Vector2.zero, itemId, owner, taunt,
                target, angle) { Action = action });
        }
    }

    private void Hit(Monster target, float power, int owner, bool taunt, PendingCombatAction action, Vector2 direction)
    {
        var weaponId = action?.Slot?.Item.Id;
        var characterId = weaponId == null ? null : _partyModel.MemberList[owner].CharacterId;
        if (direction == Vector2.zero && action != null) direction = action.Direction;
        if (direction == Vector2.zero && weaponId != null)
            direction = _combatModel.MemberStateList[owner].AttackMotion.Facing.IsFlipped ? Vector2.left : Vector2.right;
        direction = direction.normalized;
        if (LabProfile.Free && action?.Weapon != null)
        {
            var source = _partyModel.MemberList[owner];
            float hpBefore = target?.Hp ?? 0;
            if (_passives != null) _passives.Hit(source, target, action, power, taunt, direction);
            else if (target?.CanBeTargeted == true)
                _monsterService.ApplyDamage(target, power, owner, taunt, action.Weapon.Item.Id, source.CharacterId, direction);
            if (target != null && target.Hp < hpBefore)
            {
                _combatModel.AddCue(new SkillCue
                {
                    Kind = SkillCueKind.Impact, Id = action.Weapon.Item.Id, IsBasicWeapon = true,
                    From = target.Position - direction, To = target.Position, Duration = .36f
                });
            }
            return;
        }
        _monsterService.ApplyDamage(target, power, owner, taunt, weaponId, characterId, direction);
    }

    private static Vector2 Rotate(Vector2 direction, float angle)
    {
        var cos = Mathf.Cos(angle);
        var sin = Mathf.Sin(angle);
        return new Vector2(direction.x * cos - direction.y * sin, direction.x * sin + direction.y * cos);
    }

    private void StepProjectiles(float deltaSeconds, int inFlight)
    {
        for (int i = 0; i < inFlight; i++)
        {
            var shot = _combatModel.ProjectileList[i];
            float travel = shot.Speed * deltaSeconds;
            if (shot.HitMonsterIdSet.Count == 0)
            {
                float remaining = shot.LaunchDistance - shot.Traveled;
                if (travel < remaining)
                {
                    shot.Position += shot.Direction * travel;
                    shot.Traveled += travel;
                    continue;
                }

                var from = shot.Position;
                shot.Position += shot.Direction * remaining;
                shot.Traveled = shot.LaunchDistance;
                travel -= remaining;
                ResolveProjectileArrival(shot, from);
            }
            if (!shot.IsDone)
            {
                StepPiercingShot(shot, travel);
            }
        }
        _combatModel.RemoveDoneProjectiles();
    }

    // 최초 타격은 발사 거리를 다 날았을 때 확정한다. 현재 좌표로 다시 조준하거나 충돌을 검사하지 않는다.
    private void ResolveProjectileArrival(ProjectileState shot, Vector2 from)
    {
        if (shot.IsExplosion)
        {
            shot.Position = shot.TargetPosition;
            Explode(shot);
        }
        else if (shot.Target == null || !shot.Target.CanBeTargeted)
        {
            shot.IsDone = true;
        }
        else if (LabProfile.Free && shot.Action?.Weapon?.Item.Id == "wand")
        {
            HitChain(from, shot.Target, 3 - _rules.ChainBaseHits, "wand", shot.Action);
            shot.IsDone = true;
        }
        else
        {
            HitProjectile(shot, shot.Target, from);
        }
    }

    private void HitProjectile(ProjectileState shot, Monster target, Vector2 from)
    {
        Hit(target, shot.Damage, shot.OwnerMember, shot.IsTaunt, shot.Action, shot.Direction);
        shot.HitMonsterIdSet.Add(target.Id);
        if (shot.SkillId != null)
        {
            _combatModel.Cue(SkillCueKind.Impact, shot.SkillId, from, target.Position,
                member: _partyModel.MemberList[shot.OwnerMember], target: target);
        }
        shot.IsDone = shot.HitMonsterIdSet.Count > shot.Pierce;
    }

    // 첫 표적 이후에는 남은 사거리 안에서만 직진한다.
    private void StepPiercingShot(ProjectileState shot, float travel)
    {
        float remaining = shot.Range - shot.Traveled;
        if (remaining <= 0)
        {
            shot.IsDone = true;
            return;
        }

        var from = shot.Position;
        float step = Mathf.Min(travel, remaining);
        shot.Position += shot.Direction * step;
        shot.Traveled += step;
        foreach (var monster in _monsterModel.MonsterList)
        {
            if (!monster.CanBeTargeted || shot.HitMonsterIdSet.Contains(monster.Id))
            {
                continue;
            }
            if (GetSegmentDistance(from, shot.Position, monster.Position) < _monsterService.GetRadius(monster))
            {
                HitProjectile(shot, monster, from);
                if (shot.IsDone)
                {
                    return;
                }
            }
        }
        shot.IsDone = step >= remaining;
    }

    private void Explode(ProjectileState projectile)
    {
        foreach (var monster in _monsterModel.MonsterList)
        {
            if (monster.CanBeTargeted && (monster == projectile.Target ||
                Vector2.Distance(projectile.Position, monster.Position) < projectile.ExplosionRadius))
            {
                var radial = monster.Position - projectile.Position;
                Hit(monster, projectile.Damage, projectile.OwnerMember, projectile.IsTaunt, projectile.Action,
                    radial == Vector2.zero ? projectile.Direction : radial);
            }
        }

        if (projectile.SkillId != null)
            _combatModel.Cue(SkillCueKind.Impact, projectile.SkillId, projectile.Position, projectile.Position,
                projectile.ExplosionRadius, member: _partyModel.MemberList[projectile.OwnerMember], duration: .76f);
        AddBurst(projectile.Position, projectile.ExplosionRadius, projectile.ItemId, BurstEffectKind.Explosion, skillId: projectile.SkillId);
        projectile.IsDone = true;
    }

    private void AddBurst(Vector2 position, float radius, string itemId, BurstEffectKind kind,
        Vector2 direction = default, Vector2 endPosition = default, string skillId = null)
    {
        _combatModel.AddBurst(new BurstState(_combatModel.TakeVisualId(), position, radius, BurstSeconds, itemId, kind, direction, endPosition) { SkillId = skillId });
    }

    private static float GetSegmentDistance(Vector2 from, Vector2 to, Vector2 point)
    {
        var segment = to - from;
        var lengthSqr = segment.sqrMagnitude;
        if (lengthSqr <= 0f)
        {
            return Vector2.Distance(from, point);
        }

        var t = Mathf.Clamp01(Vector2.Dot(point - from, segment) / lengthSqr);
        return Vector2.Distance(from + segment * t, point);
    }
}
