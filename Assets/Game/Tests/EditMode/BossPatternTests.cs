using NUnit.Framework;
using UnityEngine;

public class BossPatternTests
{
    private static TestRunContext Setup(out Monster boss)
    {
        var c = new TestRunContext();
        c.RunService.StartRun(101, 0);
        boss = c.CreateMonster(50, "boar_chief", c.PartyModel.MemberList[0].Position);
        c.MonsterModel.Add(boss);
        return c;
    }

    [Test]
    public void RoarTelegraphsWithoutAttackingAndClearsAggro()
    {
        var c = Setup(out var boss);
        var other = c.CreateMonster(51, "slime", boss.Position + Vector2.right * 500);
        c.MonsterModel.Add(other);
        other.AggroMember = boss.AggroMember = 0;
        other.TauntSeconds = boss.TauntSeconds = 5;
        boss.PatternClockList[0] = 0;
        var position = boss.Position;
        float hp = c.PartyModel.MemberList[0].Hp;
        c.MonsterBehaviorService.Tick(.1f);
        Assert.AreEqual(0, boss.ActivePattern);
        c.MonsterBehaviorService.Tick(.5f);
        Assert.AreEqual(position, boss.Position);
        Assert.AreEqual(hp, c.PartyModel.MemberList[0].Hp);
        Assert.AreEqual(0, other.AggroMember);
        c.MonsterBehaviorService.Tick(.51f);
        Assert.AreEqual(-1, boss.ActivePattern);
        Assert.AreEqual(-1, other.AggroMember);
        Assert.AreEqual(0, other.TauntSeconds);
        Assert.AreEqual(-1, boss.AggroMember);
        Assert.AreEqual(1, c.MonsterModel.BossPatternCount("roar"));
    }

    [Test]
    public void SummonRespectsMaxAliveAndAddsRemaining()
    {
        var c = Setup(out var boss);
        for (int i = 0; i < 4; i++)
        {
            c.MonsterModel.Add(c.CreateMonster(i, "slime", boss.Position + Vector2.right * 500));
        }

        boss.PatternClockList[1] = 0;
        c.MonsterBehaviorService.Tick(.01f);
        c.MonsterBehaviorService.Tick(1f);
        Assert.AreEqual(6, c.MonsterService.AliveCount);
        Assert.AreEqual(1, c.MonsterModel.SpawnTarget);
        Assert.AreEqual(1, c.MonsterModel.SpawnedCount);
        Assert.AreEqual(6, c.MonsterService.EnemiesRemaining);
    }

    [Test]
    public void DashDelaysPatternsAndSimultaneousExpiryUsesOrder()
    {
        var c = Setup(out var boss);
        var patterns = new BossPatternService(c.MonsterModel, c.MonsterSpawnService, c.MonsterRepository);
        boss.PatternClockList[0] = boss.PatternClockList[1] = 0;
        boss.Phase = MonsterPhase.Dash;
        Assert.IsFalse(patterns.Tick(boss, .1f));
        boss.Phase = MonsterPhase.Approach;
        Assert.IsTrue(patterns.Tick(boss, .1f));
        Assert.AreEqual(0, boss.ActivePattern);
        patterns.Tick(boss, 1f);
        Assert.AreEqual(0, c.MonsterModel.BossPatternCount("summon"));
        patterns.Tick(boss, .1f);
        Assert.AreEqual(1, boss.ActivePattern);
        boss.Hp = 0;
        c.MonsterBehaviorService.Tick(2);
        Assert.AreEqual(0, c.MonsterModel.BossPatternCount("summon"));
    }

    [Test]
    public void PatternCountSurvivesWaveEndAndResetsForNewRun()
    {
        var c = Setup(out var boss);
        boss.PatternClockList[0] = 0;
        c.MonsterBehaviorService.Tick(.1f);
        c.MonsterBehaviorService.Tick(1f);
        Assert.AreEqual(1, c.MonsterModel.BossPatternCount("roar"));
        c.RunService.TogglePause();
        c.RunService.Abandon();
        Assert.AreEqual(1, c.MonsterModel.BossPatternCount("roar"));
        c.RunService.ReturnToLobby();
        c.RunService.StartRun(101, 1);
        Assert.AreEqual(0, c.MonsterModel.BossPatternCount("roar"));
    }

    [TestCase(30)]
    [TestCase(144)]
    public void PatternStepAcrossFrameRates(int fps)
    {
        var c = Setup(out var boss);
        boss.Position += Vector2.right * 2500;
        boss.PatternClockList[0] = 0;
        int frame = 0;
        while (frame++ < fps * 2 && c.MonsterModel.BossPatternCount("roar") == 0)
        {
            c.RunService.AdvanceFrame(1f / fps);
        }

        Assert.AreEqual(1, c.MonsterModel.BossPatternCount("roar"));
        Assert.AreEqual(31f / 30, c.RunModel.TotalBattleSeconds.CurrentValue, .0001f);
    }
}
