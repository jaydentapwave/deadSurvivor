#if UNITY_EDITOR
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

public static partial class PlayableProbe
{
    public static void UseMeasureProgress(string stageId)
    {
        if (!IsTempSave)
        {
            GameLogger.LogWarning("[PlayableProbe] 측정에는 판정용 임시 저장 폴더가 필요합니다");
            return;
        }

        if (Resolve<ProgressService>().ApplyMeasureProgress(stageId) != SaveResult.Saved)
            throw new InvalidOperationException("측정 진행 저장 실패");
        Resolve<StageMapService>().Refresh();
    }

    public static float PartyHpSum => Resolve<PartyModel>().MemberList.Where(m => m.IsAlive).Sum(m => m.Hp);
    public static float PartyMaxHpSum => Resolve<PartyModel>().MemberList.Sum(m => m.MaxHp);
}

// 입력 경로와 독립적인 측정 봇의 판단. Play는 장치를, EditMode는 같은 명령 서비스를 사용한다.
public sealed class BalanceBotPolicy
{
    private float _nextCommand;
    public BalanceBotPolicy(float start) => _nextCommand = start;

    public bool IsDue(float seconds, bool traveling)
    {
        if (traveling || seconds < _nextCommand) return false;
        _nextCommand = seconds + 1;
        return true;
    }

    public static IEnumerable<Monster> Enemies(PartyMember owner, IReadOnlyList<Monster> monsters) =>
        monsters.Where(m => m.CanBeTargeted).OrderBy(m => (m.Position - owner.Position).sqrMagnitude);

    public static void GiveCommands(PartyModel party, CommandModel commands, CommandRulesData rules,
        CharacterRepository characters, Func<int, int> nearest, Action<int, int, int> issue)
    {
        var members = party.MemberList;
        for (int i = 0; i < members.Count; i++)
        {
            if (!members[i].IsAlive || commands[i].Kind != CommandKind.None) continue;
            int ally = -1;
            if (rules.ForAlly(characters.Get(members[i].CharacterId).Role) == CommandKind.Heal)
                ally = Enumerable.Range(0, members.Count).Where(j => j != i && members[j].IsAlive && members[j].Hp < .7f * members[j].MaxHp)
                    .OrderBy(j => members[j].Hp / members[j].MaxHp).DefaultIfEmpty(-1).First();
            int enemy = ally < 0 ? nearest(i) : -1;
            if (ally >= 0 || enemy >= 0) issue(i, ally, enemy);
        }
    }

    public static int SkillMember(PartyModel party, CombatModel combat, EquipmentStatService stats,
        CommandModel commands, MonsterModel monsters)
    {
        for (int i = 0; i < party.MemberList.Count; i++)
        {
            var member = party.MemberList[i];
            var slot = combat.MemberStateList[i].SkillSlotList.FirstOrDefault();
            if (!member.IsAlive || slot is not { IsSkillQueued: false, SkillCooldown: <= 0 }) continue;
            if (HasSkillTarget(i, slot, party, stats, commands, monsters)) return i;
        }
        return -1;
    }

    public static bool HasSkillTarget(int i, BattleItemSlot slot, PartyModel party, EquipmentStatService stats,
        CommandModel commands, MonsterModel monsters)
    {
        if (slot == null) return false;
        float range = stats.GetRange(slot.Item, slot.Stats) * slot.Item.Skill.RangeScale;
        var member = party.MemberList[i];
        if (slot.Item.IsHealMode)
            return party.MemberList.Any(m => m.IsAlive && m.Hp < m.MaxHp && Vector2.Distance(m.Position, member.Position) <= range);
        return slot.Item.Skill.TauntRadius > 0 || CombatTargetRule.AttackTarget(member, commands[i], monsters.MonsterList, party, range, true) != null;
    }
}
#endif
