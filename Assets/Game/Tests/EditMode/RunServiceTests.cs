using NUnit.Framework;
using R3;

// AC9·AC10·AC11 — 한 판 규칙(기획서 C절)
public class RunServiceTests
{

    [Test]
    public void WipeMidWaveIsImmediateLose()
    {
        var context = new TestRunContext();
        context.RunService.StartRun(1, 0f);
        context.StepSeconds(5f);

        context.PlaceKillingContact(1f);
        context.RunService.Step(context.RunRules.SimStep);

        Assert.AreEqual(5f + context.RunRules.SimStep, context.RunModel.TotalBattleSeconds.CurrentValue, 0.001f);
        Assert.AreEqual(RunPhase.Result, context.RunModel.Phase.CurrentValue);
        Assert.AreEqual(RunOutcome.Lose, context.RunModel.Outcome.CurrentValue);
    }

    [Test]
    public void PauseStopsTime()
    {
        var context = new TestRunContext();
        context.RunService.StartRun(1, 0f);
        context.RunService.AdvanceFrame(1f);
        var before = context.RunModel.TotalBattleSeconds.CurrentValue;

        context.RunService.TogglePause();
        for (var i = 0; i < 120; i++)
        {
            context.RunService.AdvanceFrame(1f / 60f);
        }

        Assert.IsTrue(context.RunModel.IsPaused.CurrentValue);
        Assert.AreEqual(before, context.RunModel.TotalBattleSeconds.CurrentValue);

        context.RunService.TogglePause();
        context.RunService.AdvanceFrame(1f);
        Assert.AreEqual(before + 1f, context.RunModel.TotalBattleSeconds.CurrentValue, 0.001f);
    }

    // 알고리즘 검증 지적: 144fps(1/144초 × 144)와 1초 1번이 같은 걸음 수
    [TestCase(144)]
    [TestCase(60)]
    [TestCase(30)]
    [TestCase(3)]
    public void FrameRateDoesNotChangeStepCount(int framesPerSecond)
    {
        var split = new TestRunContext();
        var whole = new TestRunContext();
        split.RunService.StartRun(1, 0f);
        whole.RunService.StartRun(1, 0f);
        for (var i = 0; i < framesPerSecond; i++)
        {
            split.RunService.AdvanceFrame(1f / framesPerSecond);
        }

        whole.RunService.AdvanceFrame(1f);
        Assert.AreEqual(whole.RunModel.TotalBattleSeconds.CurrentValue, split.RunModel.TotalBattleSeconds.CurrentValue);
        Assert.AreEqual(1f, whole.RunModel.TotalBattleSeconds.CurrentValue, 0.001f);
    }

    [Test]
    public void SpeedDoubles()
    {
        var normal = new TestRunContext();
        var fast = new TestRunContext();
        normal.RunService.StartRun(1, 0f);
        fast.RunService.StartRun(1, 0f);
        fast.RunService.ToggleSpeed();

        for (var i = 0; i < 60; i++)
        {
            normal.RunService.AdvanceFrame(1f / 60f);
            fast.RunService.AdvanceFrame(1f / 60f);
        }

        var normalSpent = normal.RunModel.TotalBattleSeconds.CurrentValue;
        var fastSpent = fast.RunModel.TotalBattleSeconds.CurrentValue;
        Assert.AreEqual(1, fast.RunModel.SpeedIndex.CurrentValue);
        Assert.AreEqual(1f, normalSpent, 0.001f);
        Assert.AreEqual(2f, fastSpent, 0.001f);
    }

    [Test]
    public void PhaseSubscribersSeeFinalValues()
    {
        var context = new TestRunContext();
        var mapCleared = -1;
        var resultCleared = -1;
        var resultSeconds = -1f;
        var outcome = RunOutcome.None;
        using var subscription = context.RunModel.Phase.Subscribe(phase =>
        {
            if (phase == RunPhase.Map)
                mapCleared = context.RunModel.ClearedZoneCount.CurrentValue;
            if (phase == RunPhase.Result)
            {
                resultCleared = context.RunModel.ClearedZoneCount.CurrentValue;
                resultSeconds = context.RunModel.TotalBattleSeconds.CurrentValue;
                outcome = context.RunModel.Outcome.CurrentValue;
            }
        });

        context.RunService.StartRun(1, 1f);
        context.PrepareZoneClearStep();
        context.RunService.Step(context.RunRules.SimStep);
        Assert.AreEqual(1, mapCleared);
        context.RunService.Abandon();
        Assert.AreEqual(RunOutcome.Lose, outcome);
        Assert.AreEqual(1, resultCleared);
        Assert.AreEqual(context.RunModel.TotalBattleSeconds.CurrentValue, resultSeconds);
    }

    [Test]
    public void ReturnToLobbyThenNewRunStartsFresh()
    {
        var context = new TestRunContext();
        context.RunService.StartRun(1, 1f);
        context.StepSeconds(15f);
        context.PlaceKillingContact(1f);
        context.RunService.Step(context.RunRules.SimStep);
        Assert.AreEqual(RunPhase.Result, context.RunModel.Phase.CurrentValue);

        context.RunService.ReturnToLobby();
        Assert.AreEqual(RunPhase.Lobby, context.RunModel.Phase.CurrentValue);
        Assert.AreEqual(0, context.MonsterModel.MonsterList.Count);
        Assert.AreEqual(0, context.PartyModel.MemberList.Count);

        context.RunService.StartRun(2, 1f);
        Assert.AreEqual(RunPhase.Battle, context.RunModel.Phase.CurrentValue);
        Assert.AreEqual(1, context.RunModel.Wave.CurrentValue);
        Assert.AreEqual(0, context.RunModel.Kills.CurrentValue);
        Assert.AreEqual(4, context.PartyService.AliveCount);
        Assert.AreEqual(0, context.RunModel.ClearedZoneCount.CurrentValue);
        Assert.AreEqual(0f, context.RunModel.TotalBattleSeconds.CurrentValue);
        Assert.IsFalse(context.RunModel.IsAbandoned.CurrentValue);
        Assert.AreEqual(2, context.RunModel.RunCount.CurrentValue);
    }
}
