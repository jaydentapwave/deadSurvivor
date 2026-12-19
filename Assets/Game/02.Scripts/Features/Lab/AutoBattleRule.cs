using System.Collections.Generic;
using System.Linq;

// 대상만 고른다. 이동과 공격은 기존 명령 경로가 처리한다.
public static class AutoBattleRule
{
    public static MemberCommand Choose(int index, MemberCommand current, PartyModel party,
        IReadOnlyList<Monster> monsters, LabRules rules, float unitScale)
    {
        var member = party.MemberList[index];
        var enemies = monsters.Where(m => m.CanBeTargeted);
        if (!member.IsAlive || !enemies.Any()) return default;
        if (member.CharacterId == "bolt")
            return ChooseAlly(index, party.MemberList, rules.autoHealRatio);
        if (member.CharacterId != "bruno" && current.Kind == CommandKind.Attack &&
            current.FindTarget(monsters) != null) return current;

        float radius = rules.autoClusterMeters / unitScale;
        var ranked = member.CharacterId switch
        {
            "bruno" => enemies.OrderBy(m => MonsterTargetRule.Pick(m, party) == member),
            "lena" => enemies.OrderBy(m => m.Hp),
            "mira" => enemies.OrderByDescending(m => enemies.Count(other => other != m &&
                (other.Position - m.Position).sqrMagnitude <= radius * radius)).ThenByDescending(m => m.Hp),
            _ => throw new System.InvalidOperationException(member.CharacterId)
        };
        var target = ranked.ThenBy(m => (m.Position - member.Position).sqrMagnitude).ThenBy(m => m.Id).First();
        return new MemberCommand(CommandKind.Attack, monsterId: target.Id, version: target.PlacementVersion);
    }

    private static MemberCommand ChooseAlly(int owner, IReadOnlyList<PartyMember> members, float threshold)
    {
        var alive = Enumerable.Range(0, members.Count).Where(i => members[i].IsAlive);
        var injured = alive.Where(i => members[i].Hp / members[i].MaxHp < threshold)
            .OrderBy(i => members[i].Hp / members[i].MaxHp)
            .ThenBy(i => (members[i].Position - members[owner].Position).sqrMagnitude).ThenBy(i => i);
        foreach (int i in injured) return new MemberCommand(CommandKind.Heal, ally: i);
        int follow = alive.OrderBy(i => members[i].CharacterId != "bruno").First();
        return new MemberCommand(CommandKind.Guard, ally: follow);
    }
}
