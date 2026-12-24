using UnityEngine;
using VContainer.Unity;

// 매 프레임 시간을 한 판 규칙에 넘긴다(배속·일시정지·고정 간격 쪼개기는 RunService.AdvanceFrame).
// 판이 끝나면 다른 시스템에 알리는 사실로 RunEndedEvent를 낸다(F1에는 받는 쪽 없음).
public class BattlePresenter : ITickable
{
    private readonly RunModel _runModel;
    private readonly RunService _runService;
    private readonly EventBus _eventBus;

    private readonly CombatModel _combat;
    private readonly ZoneTravelModel _travel;
    private readonly bool _usesCutIn;
    private readonly float _rareMultiplier;

    public BattlePresenter(RunModel runModel, RunService runService, EventBus eventBus,
        StageData stage, GradeRepository grades, CombatModel combat, ZoneTravelModel travel)
    {
        _combat = combat;
        _travel = travel;
        _usesCutIn = stage.MapStageId == "stage_1_1";
        _rareMultiplier = float.PositiveInfinity;
        foreach (var grade in grades.GradeDataList)
        {
            if (grade.Id == "rare")
            {
                _rareMultiplier = grade.Mult;
                break;
            }
        }
        _runModel = runModel;
        _runService = runService;
        _eventBus = eventBus;
    }

    public void Tick()
    {
        if (_runModel.Phase.CurrentValue != RunPhase.Battle)
        {
            return;
        }

        if (_runModel.IsPaused.CurrentValue)
        {
            return;
        }

        float seconds = Time.deltaTime;
        if (_usesCutIn)
        {
            var cutIn = _runModel.SkillCutIn;
            if (_travel.IsTraveling)
            {
                cutIn.Cancel(false);
            }
            bool preparing = false;
            for (int i = 0; !_travel.IsTraveling && i < _combat.SkillCues.Count; i++)
            {
                var cue = _combat.SkillCues[i];
                if (cue.Kind == SkillCueKind.Cast && (cue == cutIn.Cast || cutIn.TryBegin(cue, _rareMultiplier)))
                {
                    preparing = true;
                    break;
                }
            }
            seconds = cutIn.Advance(seconds, preparing);
        }
        _runService.AdvanceFrame(seconds);
        if (_runModel.Phase.CurrentValue == RunPhase.Result)
        {
            _eventBus.Publish(new GameEvent.RunEndedEvent { Outcome = _runModel.Outcome.CurrentValue });
        }
    }
}
