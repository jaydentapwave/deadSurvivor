using System;
using System.Collections.Generic;

// 산 몬스터를 목록 순서로 행동시킨다(기획서 A절 공통 규칙). 행동별 규칙은 IMonsterBehavior 구현이 맡는다.
public class MonsterBehaviorService
{
    private readonly MonsterModel _monsterModel;
    private readonly BossPatternService _patterns;
    private readonly PartyModel _party;
    private readonly UnityEngine.Rect _lane;
    // MonsterBehavior 값 → 행동 객체
    private readonly IMonsterBehavior[] _behaviorTable;

    public MonsterBehaviorService(MonsterModel monsterModel, PartyModel party, IReadOnlyList<IMonsterBehavior> behaviorList, RunRulesData runRules, MonsterRepository monsterRepository, StageData stage, BossPatternService patterns)
    {
        _monsterModel = monsterModel;
        _party = party;
        _patterns = patterns;
        _lane = StageLaneMath.FloorBounds(stage, runRules.UnitScale, monsterRepository.SpawnRules.FieldEdgeMargin);
        var kinds = (MonsterBehavior[])Enum.GetValues(typeof(MonsterBehavior));
        _behaviorTable = new IMonsterBehavior[kinds.Length];
        foreach (var kind in kinds)
        {
            foreach (var behavior in behaviorList)
            {
                if (behavior.CanHandle(kind))
                {
                    _behaviorTable[(int)kind] = behavior;
                    break;
                }
            }

            if (_behaviorTable[(int)kind] == null)
            {
                GameLogger.LogError($"[MonsterBehaviorService] No behavior for {kind}");
            }
        }
    }

    // 공격 대기는 매 걸음 준다. 산 대원이 없으면 멈춘다. 행동 중 목록이 늘지 않으므로 인덱스로 돈다
    public void Tick(float deltaSeconds)
    {
        var monsterList = _monsterModel.MonsterList;
        int count = monsterList.Count;
        for (var i = 0; i < count; i++)
        {
            var monster = monsterList[i];
            if (!monster.IsAlive || monster.IsWaitingForEncounter)
            {
                monster.CancelAttackWindup();
                continue;
            }

            // 아래에서 걸어오는 동안에는 전투 구역 안으로 위치를 강제 보정하지 않는다.
            if (monster.IsEnteringFromBottom)
            {
                var position = monster.Position;
                position.y = UnityEngine.Mathf.MoveTowards(position.y, _lane.yMin, monster.Data.Speed * deltaSeconds);
                monster.Position = position;
                monster.IsEnteringFromBottom = position.y < _lane.yMin;
                continue;
            }

            monster.AttackClock -= deltaSeconds;
            monster.TauntSeconds = UnityEngine.Mathf.Max(0, monster.TauntSeconds - deltaSeconds);
            if (monster.AggroMember >= 0 && !_party.MemberList[monster.AggroMember].IsAlive)
            {
                monster.AggroMember = -1;
                monster.TauntSeconds = 0;
            }
            if (monster.Data.Boss != null && _patterns.Tick(monster, deltaSeconds))
            {
                continue;
            }

            var target = MonsterTargetRule.Pick(monster, _party);
            if (target == null)
            {
                monster.CancelAttackWindup();
                continue;
            }

            _behaviorTable[(int)monster.Behavior].Tick(monster, target, deltaSeconds);
            // Dash damage is evaluated on the original step segment before clipping its final position.
            monster.Position = StageLaneMath.ClampToLane(monster.Position, _lane);
        }
    }
}
