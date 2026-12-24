using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class RunStageFlowTests
{
    private static TestRunContext Start(float scale = 1)
    {
        var c = new TestRunContext();
        c.RunService.StartRun(101, scale);
        return c;
    }

    private static void Step(TestRunContext c, int count = 1)
    {
        for (int i = 0; i < count; i++)
        {
            c.RunService.Step(c.RunRules.SimStep);
        }
    }

    private static void CloseFirstWave(TestRunContext c)
    {
        c.SpawnWholeWave(c.Stage.zones[0].waves[0]);
        foreach (var enemy in c.MonsterModel.MonsterList)
        {
            enemy.Hp = 0;
        }

        Step(c);
        Assert.IsTrue(c.RunModel.IsWaveGap.CurrentValue);
    }

    private static void ClearZone(TestRunContext c)
    {
        c.PrepareZoneClearStep();
        Step(c);
    }

    [Test]
    public void WaveGapThenNextWave()
    {
        var c = Start();
        CloseFirstWave(c);
        Step(c, 59);
        Assert.AreEqual(1, c.RunModel.Wave.CurrentValue);
        Step(c);
        Assert.AreEqual(2, c.RunModel.Wave.CurrentValue);
        Assert.AreEqual(0, c.MonsterModel.SpawnedCount);
        Step(c);
        Assert.AreEqual(1, c.MonsterModel.SpawnedCount);
    }

    [Test]
    public void ZoneIntervalsApplyToTheNextWaveAndResetOnDefaultZones()
    {
        var c = Start();
        var zone = c.Stage.zones[0];
        zone.waveGapSeconds = .8f;
        zone.entryInterval = .3f;
        CloseFirstWave(c);
        Step(c, 23);
        Assert.IsTrue(c.RunModel.IsWaveGap.CurrentValue);
        Step(c);
        Assert.AreEqual(2, c.RunModel.Wave.CurrentValue);
        Assert.AreEqual(0, c.MonsterModel.SpawnedCount);
        Step(c, 9);
        Assert.AreEqual(1, c.MonsterModel.SpawnedCount);
        Step(c);
        Assert.AreEqual(2, c.MonsterModel.SpawnedCount);
        ClearZone(c);
        c.RunService.Depart("z2");
        for (int i = 0; i < 1500 && c.TravelModel.IsTraveling; i++)
        {
            Step(c);
        }
        Assert.IsFalse(c.TravelModel.IsTraveling);
        Step(c, 18);
        Assert.AreEqual(1, c.MonsterModel.SpawnedCount);
        Step(c);
        Assert.AreEqual(2, c.MonsterModel.SpawnedCount);
    }

    [Test]
    public void TinyGapOpensNextStep()
    {
        var c = Start();
        JsonUtility.FromJsonOverwrite("{\"waveGapSeconds\":0.01}", c.RunRules);
        CloseFirstWave(c);
        Step(c);
        Assert.AreEqual(2, c.RunModel.Wave.CurrentValue);
        Assert.AreEqual(0, c.MonsterModel.SpawnedCount);
    }

    [TestCase(30)]
    [TestCase(60)]
    [TestCase(144)]
    public void GapAcrossFrameRates(int fps)
    {
        var c = Start();
        CloseFirstWave(c);
        for (int i = 0; i < 2 * fps - 1; i++)
        {
            c.RunService.AdvanceFrame(1f / fps);
        }

        Assert.AreEqual(1, c.RunModel.Wave.CurrentValue);
        c.RunService.AdvanceFrame(1f / fps);
        Assert.AreEqual(2, c.RunModel.Wave.CurrentValue);
        Assert.AreEqual(0, c.MonsterModel.SpawnedCount);
        c.RunService.AdvanceFrame(c.RunRules.SimStep);
        Assert.AreEqual(1, c.MonsterModel.SpawnedCount);
        Assert.AreEqual(62 * c.RunRules.SimStep, c.RunModel.TotalBattleSeconds.CurrentValue, 1e-5f);
    }

    [Test]
    public void LongFrameAcrossGapBoundary()
    {
        var a = Start();
        var b = Start();
        CloseFirstWave(a);
        CloseFirstWave(b);
        Step(a, 55);
        Step(b, 55);
        a.RunService.AdvanceFrame(.5f);
        for (int i = 0; i < 30; i++)
        {
            b.RunService.AdvanceFrame(1f / 60);
        }

        Assert.AreEqual(2, a.RunModel.Wave.CurrentValue);
        Assert.AreEqual(1, a.MonsterModel.SpawnedCount);
        Assert.AreEqual(a.MonsterModel.SpawnedCount, b.MonsterModel.SpawnedCount);
        Assert.AreEqual(a.RunModel.TotalBattleSeconds.CurrentValue, b.RunModel.TotalBattleSeconds.CurrentValue);
    }

    [Test]
    public void PauseFreezesGap()
    {
        var c = Start();
        CloseFirstWave(c);
        var time = c.RunModel.TotalBattleSeconds.CurrentValue;
        c.RunService.TogglePause();
        c.RunService.AdvanceFrame(30);
        Assert.AreEqual(time, c.RunModel.TotalBattleSeconds.CurrentValue);
        c.RunService.TogglePause();
        Step(c, 59);
        Assert.IsTrue(c.RunModel.IsWaveGap.CurrentValue);
    }

    [Test]
    public void WipeAndClearSameStepIsLose()
    {
        var c = Start();
        c.PrepareZoneClearStep();
        foreach (var m in c.PartyModel.MemberList)
        {
            m.Hp = 0;
        }

        Step(c);
        Assert.AreEqual(RunOutcome.Lose, c.RunModel.Outcome.CurrentValue);
        Assert.AreEqual(0, c.RunModel.ClearedZoneCount.CurrentValue);
    }

    [Test]
    public void EmptyWaveNeverClears()
    {
        var c = Start(0);
        c.RunService.AdvanceFrame(80);
        Assert.AreEqual(RunPhase.Battle, c.RunModel.Phase.CurrentValue);
        Assert.AreEqual(1, c.RunModel.Wave.CurrentValue);
        Assert.AreEqual(0, c.RunModel.EnemiesRemaining.CurrentValue);
    }

    [Test]
    public void IncorrectPhaseCallsWarnAndPreserveRun()
    {
        var c = Start();
        LogAssert.Expect(LogType.Warning, "[RunService] StartRun in Battle");
        c.RunService.StartRun(202, 1);
        LogAssert.Expect(LogType.Warning, "[RunService] Expected Map, currently Battle");
        c.RunService.Depart(c.Stage.startZone);
        LogAssert.Expect(LogType.Warning, "[RunService] Expected Map, currently Battle");
        c.RunService.OpenPrep();
        LogAssert.Expect(LogType.Warning, "[RunService] Expected Prep, currently Battle");
        c.RunService.ReturnToMap();
        LogAssert.Expect(LogType.Warning, "[RunService] ReturnToLobby in Battle");
        c.RunService.ReturnToLobby();
        LogAssert.Expect(LogType.Warning, "[RunService] Abandon requires map or paused battle");
        c.RunService.Abandon();
        Assert.AreEqual(101, c.RunModel.RunSeed.CurrentValue);
        Assert.AreEqual(1, c.RunModel.RunCount.CurrentValue);
        Assert.AreEqual(RunPhase.Battle, c.RunModel.Phase.CurrentValue);
        Assert.AreEqual(1, c.RunModel.Wave.CurrentValue);

        ClearZone(c);
        LogAssert.Expect(LogType.Warning, $"[RunService] Zone unavailable: {c.Stage.startZone}");
        c.RunService.Depart(c.Stage.startZone);
        Assert.AreEqual(RunPhase.Map, c.RunModel.Phase.CurrentValue);
        c.RunService.Abandon();
        LogAssert.Expect(LogType.Warning, "[RunService] Abandon requires map or paused battle");
        c.RunService.Abandon();
        Assert.AreEqual(RunPhase.Result, c.RunModel.Phase.CurrentValue);
        c.RunService.ReturnToLobby();
        Assert.AreEqual(RunPhase.Lobby, c.RunModel.Phase.CurrentValue);
    }

    [Test]
    public void LastWaveOpensMap()
    {
        var c = Start();
        ClearZone(c);
        Assert.AreEqual(RunPhase.Map, c.RunModel.Phase.CurrentValue);
        c.RunService.OpenPrep();
        Assert.AreEqual(RunPhase.Prep, c.RunModel.Phase.CurrentValue);
        c.RunService.ReturnToMap();
        Assert.AreEqual(RunPhase.Map, c.RunModel.Phase.CurrentValue);
    }

    [Test]
    public void ZoneClearClearsEnemyShots()
    {
        var c = Start();
        c.PrepareZoneClearStep();
        var member = c.PartyModel.MemberList[0];
        c.MonsterModel.AddEnemyShot(new EnemyShot(1, member.Position + Vector2.right * 40,
            Vector2.left, 100, 10, 300, 5, "#ffffff"));
        Step(c);
        Assert.AreEqual(RunPhase.Map, c.RunModel.Phase.CurrentValue);
        Assert.IsEmpty(c.MonsterModel.EnemyShotList);
        Assert.IsEmpty(c.CombatModel.ProjectileList);
        Assert.IsEmpty(c.CombatModel.BurstList);
        var hp = c.PartyModel.MemberList.Select(m => m.Hp).ToArray();
        c.RunService.Depart(c.MapModel.Selected.CurrentValue);
        while (c.TravelModel.IsTraveling)
        {
            Step(c);
        }

        CollectionAssert.AreEqual(hp, c.PartyModel.MemberList.Select(m => m.Hp));
    }

    [Test]
    public void NoSpawnWhileTraveling()
    {
        var c = Start();
        ClearZone(c);
        c.RunService.Depart(c.MapModel.Selected.CurrentValue);
        Assert.IsTrue(c.TravelModel.IsTraveling);
        for (int i = 0; c.TravelModel.IsTraveling && i < 1000; i++)
        {
            Step(c);
            Assert.IsEmpty(c.MonsterModel.MonsterList);
        }
        Assert.IsFalse(c.TravelModel.IsTraveling);
        Assert.AreEqual(1, c.RunModel.Wave.CurrentValue);
        Step(c);
        Assert.AreEqual(1, c.MonsterModel.MonsterList.Count);
    }

    [Test]
    public void DownedStaysDownUntilNextRun()
    {
        var c = Start();
        c.PartyModel.MemberList[1].Hp = 0;
        ClearZone(c);
        c.RunService.OpenPrep();
        Assert.AreEqual(0, c.PartyModel.MemberList[1].Hp);
        var item = c.BagModel.GetBag(1)[0];
        Assert.IsFalse(c.BagService.Drop(item.Uid, 1, 0, 2, 0, out var reason));
        Assert.AreEqual(BagFailReason.Locked, reason);
        c.RunService.ReturnToMap();
        c.RunService.Depart(c.MapModel.Selected.CurrentValue);
        Step(c, 200);
        Assert.AreEqual(0, c.PartyModel.MemberList[1].Hp);
        c.RunService.TogglePause();
        c.RunService.Abandon();
        c.RunService.ReturnToLobby();
        c.RunService.StartRun(101, 1);
        Assert.IsTrue(c.PartyModel.MemberList.All(m => m.Hp == m.MaxHp));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void AbandonFromMapAndPause(bool fromMap)
    {
        var c = Start();
        c.RunService.OpenPrep();
        c.RunService.ReturnToMap();
        c.RunService.Depart(c.Stage.startZone);
        c.RunService.Abandon();
        Assert.AreEqual(RunPhase.Battle, c.RunModel.Phase.CurrentValue);
        if (fromMap)
        {
            ClearZone(c);
            c.RunService.OpenPrep();
            c.RunService.Abandon();
            Assert.AreEqual(RunPhase.Prep, c.RunModel.Phase.CurrentValue);
            c.RunService.ReturnToMap();
        }
        else
        {
            c.RunService.TogglePause();
        }

        c.RunService.Abandon();
        Assert.IsTrue(c.RunModel.IsAbandoned.CurrentValue);
        Assert.AreEqual(RunOutcome.Lose, c.RunModel.Outcome.CurrentValue);
        Assert.AreEqual(RunPhase.Result, c.RunModel.Phase.CurrentValue);
    }

    [Test]
    public void BossZoneClearWins()
    {
        var stage = new StageRepository(new ResourceService()).Get("stage_1_1_trial");
        stage.startZone = stage.zones.Single(zone => zone.kind == "boss").id;
        var c = new TestRunContext(stage: stage);
        c.RunService.StartRun(5101, 1);
        c.PrepareZoneClearStep();
        Assert.AreEqual(RunPhase.Battle, c.RunModel.Phase.CurrentValue);
        Step(c);
        Assert.AreEqual(RunPhase.Result, c.RunModel.Phase.CurrentValue);
        Assert.AreEqual(RunOutcome.Win, c.RunModel.Outcome.CurrentValue);
        Assert.AreEqual(1, c.RunModel.ClearedZoneCount.CurrentValue);
    }
}
