using System.Collections.Generic;
using System.Linq;

// 대상만 고른다. 이동과 공격은 기존 명령 경로가 처리한다.
public static class AutoBattleRule
{
    public static UnityEngine.Rect DetectionBounds(UnityEngine.Rect zone, float anchor, float halfWidth) =>
        UnityEngine.Rect.MinMaxRect(UnityEngine.Mathf.Max(zone.xMin, anchor - halfWidth), zone.yMin,
            UnityEngine.Mathf.Min(zone.xMax, anchor + halfWidth), zone.yMax);

    public static IReadOnlyList<Monster> Candidates(IReadOnlyList<Monster> monsters, PartyModel party,
        UnityEngine.Rect zone, float anchor, float halfWidth)
    {
        var available = monsters.Where(m => m.CanBeTargeted).ToList();
        var area = DetectionBounds(zone, anchor, halfWidth);
        var inside = available.Where(m =>
        {
            float r = m.Data.Radius;
            return m.Position.x - r >= area.xMin && m.Position.x + r <= area.xMax
                && m.Position.y - r >= area.yMin && m.Position.y + r <= area.yMax;
        }).ToList();
        if (inside.Count > 0 || available.Any(m => m.Behavior != MonsterBehavior.Projectile)) return inside;
        // 구역 안에 들어와 사거리 유지 행동을 하는 적에게만 예외를 준다.
        return available.Where(m =>
        {
            var target = MonsterTargetRule.Pick(m, party);
            var shot = m.Data.Projectile;
            return target != null && m.Position.x >= zone.xMin && m.Position.x <= zone.xMax
                && m.Position.y >= zone.yMin && m.Position.y <= zone.yMax
                && (target.Position - m.Position).magnitude <= shot.Range * shot.ApproachRatio;
        }).ToList();
    }

    public static MemberCommand Choose(int index, MemberCommand current, PartyModel party,
        IReadOnlyList<Monster> monsters, IReadOnlyList<Monster> candidates, LabRules rules, float unitScale)
    {
        var member = party.MemberList[index];
        if (!member.IsAlive)
        {
            return default;
        }
        // 탐지 경계는 새 표적을 고를 때만 적용한다. 추적 중인 적은 전체 목록에서 확인한다.
        if (current.Kind == CommandKind.Attack && current.FindTarget(monsters) != null)
        {
            return current;
        }
        var enemies = candidates.Where(m => m.CanBeTargeted);
        if (!enemies.Any())
        {
            return default;
        }
        if (member.CharacterId == "bolt")
        {
            return ChooseAlly(index, party.MemberList, rules.autoHealRatio);
        }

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
