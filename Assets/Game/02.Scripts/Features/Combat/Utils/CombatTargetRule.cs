using System.Collections.Generic;
using UnityEngine;

public static class CombatTargetRule
{
    public static Monster AttackTarget(PartyMember member, MemberCommand command, IReadOnlyList<Monster> monsters,
        PartyModel party, float range, bool skill)
    {
        if (command.Kind == CommandKind.Attack)
        {
            var target = command.FindTarget(monsters);
            if (target != null && Vector2.Distance(target.Position, member.Position) <= range) return target;
            if (!skill) return null;
        }
        Monster nearest = null;
        float closest = float.PositiveInfinity;
        foreach (var monster in monsters)
        {
            if (!monster.CanBeTargeted) continue;
            float distance = Vector2.Distance(monster.Position, member.Position);
            if (distance > range || distance >= closest) continue;
            if (!skill)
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
