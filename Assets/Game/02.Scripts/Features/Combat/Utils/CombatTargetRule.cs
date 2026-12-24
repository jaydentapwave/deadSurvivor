using System.Collections.Generic;
using UnityEngine;

public static class CombatTargetRule
{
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
