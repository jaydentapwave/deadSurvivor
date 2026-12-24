using System.Collections.Generic;
using UnityEngine;

// 원정대 편성(S8)과 피해. 대원 자리·원정대 중심은 ZoneTravelService가 정한다(F11).
public class PartyService
{
    private readonly LabPassiveCombatRules _passives;
    private readonly PartyModel _partyModel;
    private readonly CharacterRepository _characterRepository;
    private readonly CombatFeedbackModel _combatFeedbackModel;

    public int AliveCount
    {
        get
        {
            var count = 0;
            foreach (var member in _partyModel.MemberList)
            {
                if (member.IsAlive)
                {
                    count++;
                }
            }

            return count;
        }
    }

    private readonly ProgressModel _progress;

    public PartyService(PartyModel partyModel, CharacterRepository characterRepository, CombatFeedbackModel combatFeedbackModel, ProgressModel progress, LabPassiveCombatRules passives = null)
    {
        _passives = passives;
        _progress = progress;
        _partyModel = partyModel;
        _characterRepository = characterRepository;
        _combatFeedbackModel = combatFeedbackModel;
    }

    // 데이터 order 순서로 만들고 HP를 최대로, 장착 목록에 시작 아이템 하나. 좌표는 ZoneTravelService.ResetForStage이 정한다
    public void CreateParty(IReadOnlyList<string> characterIds = null)
    {
        _partyModel.Clear();
        if (characterIds != null)
        {
            foreach (var id in characterIds)
            {
                AddMember(id, Vector2.zero);
            }

            return;
        }

        foreach (var data in _characterRepository.CharacterDataList)
        {
            AddMember(data.Id, Vector2.zero);
        }
    }

    public void AddMember(string characterId, Vector2 position)
    {
        var data = _characterRepository.Get(characterId);
        var hero = _progress.Hero(characterId);
        var stats = HeroStatMath.Resolve(data, hero.level);
        var member = new PartyMember(data.Id, stats.hp, stats.def, position, hero.level);
        foreach (var item in hero.items) member.Equip(item.itemId);
        _partyModel.Add(member);
    }

    internal HeroSaveData SavedHero(string id) => _progress.Hero(id);
    public void ClearParty() => _partyModel.Clear();

    // 받는 피해 = 피해 × (1 − 유효 방어), 보호막이 먼저 흡수(기획서 B4). 끝에 피드백 기록 한 줄(F6 A절, 계산은 그대로)
    internal System.Func<PartyMember,float> BasicPower;

    public void ApplyDamage(PartyMember member, float damage, Monster source = null, IncomingHit kind = IncomingHit.Other)
    {
        if (_passives?.Active == true && _passives.Guard(member, damage) is PartyMember guard)
        {
            var share = damage * _passives.Fraction("intercept");
            Receive(guard, share, null, IncomingHit.Other);
            damage -= share;
        }
        Receive(member, damage, source, kind);
    }

    private void Receive(PartyMember member, float damage, Monster source, IncomingHit kind)
    {
        var hpBefore = member.Hp;
        var received = damage * (1f - member.Defense);
        if (_passives != null && (LabProfile.Free || _passives.Active)) received = _passives.Reduce(member, IndexOf(member), received);
        var shieldHit = Mathf.Min(member.SkillShield, received);
        member.SkillShield -= shieldHit;
        member.OverflowShield = Mathf.Max(0, member.OverflowShield - shieldHit);
        var absorbed = Mathf.Min(member.Shield, received - shieldHit);
        member.Shield -= absorbed;
        member.Hp = Mathf.Max(0f, member.Hp - (received - shieldHit - absorbed));
        _combatFeedbackModel.AddMemberHit(IndexOf(member), received, hpBefore, member.Hp);
        if (_passives?.Active == true && member.IsAlive && member.Hp < hpBefore)
        {
            _passives.LostHealth(member);
        }
        if (_passives?.Active == true) _passives.AfterHit(member, source, kind, source != null && member.CharacterId == "bruno" ? BasicPower(member) : 0);
    }

    // 쓰러지지 않은 대원만 최대 HP까지(기획서 B4)
    public void Heal(PartyMember member, float amount, PartyMember healer = null, HealSource source = HealSource.Bag)
    {
        if (!member.IsAlive)
        {
            return;
        }

        if (healer?.CharacterId == "bolt" && source != HealSource.Bag && _passives?.Active == true) amount = _passives.Heal(member, amount, source);
        float before = member.Hp;
        member.Hp = Mathf.Min(member.MaxHp, member.Hp + amount);
        if (LabProfile.Free && source == HealSource.Basic && healer != null && member.Hp > before) _passives?.GrantBlessing(healer, member);
        if (member.Hp > before) _combatFeedbackModel.AddHeal(IndexOf(member), member.Position, member.Hp - before);
    }

    // 쓰러진 대원은 정비에서 장비를 바꿀 수 없다(기획서 E절). 장착 목록을 바꾸는 쪽(F5)이 먼저 부른다
    public bool CanChangeEquipment(int memberIndex) => _partyModel.MemberList[memberIndex].IsAlive;

    // 산 대원 중 가장 가까운 대원. 없으면 null
    public PartyMember FindNearestAlive(Vector2 position) => FindNearestAlive(position, _partyModel);

    public static PartyMember FindNearestAlive(Vector2 position, PartyModel party)
    {
        PartyMember nearest = null;
        var nearestSqr = float.MaxValue;
        foreach (var member in party.MemberList)
        {
            if (!member.IsAlive)
            {
                continue;
            }

            var sqr = (member.Position - position).sqrMagnitude;
            if (sqr < nearestSqr)
            {
                nearestSqr = sqr;
                nearest = member;
            }
        }

        return nearest;
    }

    // 원정대 목록 안 위치(피드백 기록의 대원 번호)
    internal int IndexOf(PartyMember member)
    {
        var memberList = _partyModel.MemberList;
        for (var i = 0; i < memberList.Count; i++)
        {
            if (memberList[i] == member)
            {
                return i;
            }
        }

        GameLogger.LogError($"[PartyService] Member {member.CharacterId} is not in the party");
        return -1;
    }
}
