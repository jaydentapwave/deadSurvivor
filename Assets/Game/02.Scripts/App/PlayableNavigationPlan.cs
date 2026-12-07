#if UNITY_EDITOR
using System;

public static class PlayableNavigationPlan
{
    public static RunPhase[] ToLobby(RunPhase phase, RunOutcome outcome, bool reloadedExisting) => phase switch
    {
        RunPhase.Result when outcome == RunOutcome.Win && !reloadedExisting =>
            new[] { RunPhase.Result, RunPhase.Shop, RunPhase.StageMap },
        RunPhase.Result => new[] { RunPhase.Result, RunPhase.StageMap },
        RunPhase.Shop => new[] { RunPhase.Shop, RunPhase.StageMap },
        RunPhase.Squad => new[] { RunPhase.Squad, RunPhase.StageMap },
        RunPhase.StageMap => new[] { RunPhase.StageMap },
        RunPhase.Lobby => Array.Empty<RunPhase>(),
        _ => throw new InvalidOperationException($"{phase}에서 야영지로 갈 수 없습니다")
    };
}
#endif
