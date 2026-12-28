using System.Collections.Generic;
using UnityEngine;

public static class CombatTargetRule
{
    // 이동 목표는 대원 단위지만, 자동 발사 시에는 각 무기의 사거리에서 다시 고른다.
    internal static Monster WeaponTarget(PartyMember member, MemberCommand command, IReadOnlyList<Monster> monsters,
        PartyModel party, float range, string weapon)
    {
        if (command.Kind == CommandKind.Guard) return AttackTarget(member, command, monsters, party, range, false);
        if (weapon is not ("shortbow" or "throwingknife" or "wand"))
            return AttackTarget(member, command, monsters, party, range, true);
        if (!command.Automatic && command.Kind == CommandKind.Attack)
        {
            var marked = command.FindTarget(monsters);
            if (marked != null && Vector2.Distance(marked.Position, member.Position) <= range) return marked;
        }

        Monster best = null;
        float score = float.PositiveInfinity, distance = float.PositiveInfinity;
        foreach (var enemy in monsters)
        {
            if (!enemy.CanBeTargeted) continue;
            float d = Vector2.Distance(enemy.Position, member.Position);
            if (d > range) continue;
            float value = weapon == "shortbow" ? -d : weapon == "wand" ? -enemy.Hp : enemy.Hp;
            if (best != null && (value > score || value == score && (d > distance || d == distance && enemy.Id >= best.Id)))
                continue;
            best = enemy;
            score = value;
            distance = d;
        }
        return best;
    }

    public static Monster AttackTarget(PartyMember member, MemberCommand command, IReadOnlyList<Monster> monsters,
        PartyModel party, float range, bool skill, bool canAttackNearby = false)
    {
        if (command.Kind == CommandKind.Attack)
        {
            var target = command.FindTarget(monsters);
            if (target != null && Vector2.Distance(target.Position, member.Position) <= range) return target;
            if (!skill) return null;
        }
        // 이동을 마쳐도 Move 명령은 남는다. 대기·도착 시에는 자리를 지키며 사거리 안의 적을 고른다.
        bool holdPosition = command.Kind is CommandKind.None or CommandKind.Move;
        bool counterOnly = !skill && !(canAttackNearby && holdPosition);
        Monster nearest = null;
        float closest = float.PositiveInfinity;
        foreach (var monster in monsters)
        {
            if (!monster.CanBeTargeted) continue;
            float distance = Vector2.Distance(monster.Position, member.Position);
            if (distance > range || distance > closest || (distance == closest && (!LabProfile.Free || nearest == null || monster.Id >= nearest.Id))) continue;
            if (counterOnly)
            {
                var pursued = MonsterTargetRule.Pick(monster, party);
                if (pursued != member && (command.Kind != CommandKind.Guard || pursued != party.MemberList[command.TargetMember])) continue;
            }
            nearest = monster;
            closest = distance;
        }
        return nearest;
    }
}
