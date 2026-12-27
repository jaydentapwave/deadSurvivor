using System.Linq;
using F15;
using NUnit.Framework;

public sealed class ZoneCheatTests
{
    private sealed class Reload : ISceneReloader { public bool TryReloadActiveScene() => true; }
    private readonly Reload _reload = new();
    private ShopTestFiles _files;
    private TestRunContext _c;

    private TestRunContext Load() => new(files: _files, saveDirectory: LabProfile.Directory("test", LabProfile.Active));

    private void Start(LabMode mode)
    {
        LabProfile.Switch(mode, "stage_1_1", _reload);
        _files = new ShopTestFiles();
        _c = Load();
        var next = _c.Progress.Snapshot();
        next.passiveSeed = 73;
        Assert.AreEqual(SaveResult.Saved, _c.ProgressService.Commit(next));
        _c.RunService.DepartWithChoices(101, 1);
    }

    [TearDown]
    public void End()
    {
        LabProfile.Switch(LabMode.Main, null, _reload);
        StageSelection.Clear();
    }

    [TestCase(LabMode.Command)]
    public void ClearEachZoneOnceIncludingTravelAndBoss(LabMode mode)
    {
        Start(mode);
        var flow = _c.RunService;
        var run = _c.RunModel;
        Assert.False(flow.CheatClearZone());
        foreach (var zone in new[] { "z1", "z2", "z3", "z4" })
        {
            if (zone != "z1")
            {
                Assert.True(flow.FinishLoot(true));
                flow.Depart(zone);
            }
            flow.TogglePause();
            int cleared = run.ClearedZoneCount.CurrentValue;
            Assert.True(flow.CheatClearZone());
            Assert.False(flow.CheatClearZone());
            Assert.False(run.IsPaused.CurrentValue);
            Assert.False(run.IsWaveGap.CurrentValue);
            Assert.False(_c.TravelModel.IsTraveling);
            Assert.AreEqual(zone, _c.TravelModel.CurrentZone.CurrentValue.id);
            Assert.AreEqual(cleared + 1, run.ClearedZoneCount.CurrentValue);
            Assert.Zero(run.EnemiesRemaining.CurrentValue);
            Assert.IsEmpty(_c.MonsterModel.MonsterList);
            Assert.AreEqual(zone == "z1" ? "bruno" : zone == "z3" ? "lena" : null, flow.ChoosingHero?.characterId);
            Assert.AreEqual(zone is "z1" or "z3" ? RunPhase.SkillChoice :
                RunPhase.Shop, run.Phase.CurrentValue);
            for (int i = 0; i < 5 && flow.ChoosingHero != null; i++)
            {
                flow.ChooseLab(flow.ChoosingHero.characterId, flow.Choices.First().id, flow.LabScreenVersion);
            }
            Assert.AreEqual(RunPhase.Shop, run.Phase.CurrentValue);
        }
        Assert.True(flow.FinishLoot(true));
        Assert.AreEqual(RunPhase.Result, run.Phase.CurrentValue);
        Assert.AreEqual(RunOutcome.Win, run.Outcome.CurrentValue);
        Assert.AreEqual(111, run.Kills.CurrentValue);
        Assert.AreEqual(270, Load().Progress.SoulStones.CurrentValue);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ClearAfterKillsOrDuringGapAndRetrySave(bool gap)
    {
        Start(LabMode.Command);
        var run = _c.RunModel;
        var flow = _c.RunService;
        for (int i = 0; i < 1000; i++)
        {
            flow.Step(_c.RunRules.SimStep);
            if (gap ? run.IsWaveGap.CurrentValue : run.Kills.CurrentValue > 0)
            {
                break;
            }
            foreach (var monster in _c.MonsterModel.MonsterList)
            {
                monster.Hp = 0;
            }
        }
        Assert.Greater(run.Kills.CurrentValue, 0);
        Assert.AreEqual(gap, run.IsWaveGap.CurrentValue);
        _files.FailReplace = true;
        ShopTestSetup.ExpectWriteFailure();
        flow.TogglePause();
        Assert.True(flow.CheatClearZone());
        Assert.True(flow.LabWriteFailed);
        Assert.False(flow.CheatClearZone());
        Assert.AreEqual(30, _c.Progress.SoulStones.CurrentValue);
        _files.FailReplace = false;
        flow.RetryLab();
        flow.RetryLab();
        Assert.AreEqual(18, run.Kills.CurrentValue);
        Assert.AreEqual(66, Load().Progress.SoulStones.CurrentValue);
        Assert.AreEqual(1, run.ClearedZoneCount.CurrentValue);
    }

    [Test]
    public void GrantPersistsAcrossSettlementAndStopsAtCap()
    {
        Start(LabMode.Command);
        Assert.AreEqual(1000, TestCheatMath.SoulStonePack);
        Assert.AreEqual(SaveResult.Saved, _c.ProgressService.CheatAddSoulStones(TestCheatMath.SoulStonePack));
        Assert.AreEqual(1030, Load().Progress.SoulStones.CurrentValue);
        _c.RunService.TogglePause();
        Assert.True(_c.RunService.CheatClearZone());
        Assert.AreEqual(1066, Load().Progress.SoulStones.CurrentValue);
        var next = _c.Progress.Snapshot();
        next.soulStones = 99990;
        _c.ProgressService.Commit(next);
        _c.ProgressService.CheatAddSoulStones(TestCheatMath.SoulStonePack);
        Assert.AreEqual(99999, Load().Progress.SoulStones.CurrentValue);
    }
}
