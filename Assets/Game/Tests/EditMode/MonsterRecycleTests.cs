using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// F4 AC13 — 멀어진 적 재배치
[Category("DQScreen")]
public class MonsterRecycleTests
{
    [Test]
    public void B4RecycleNearLegalPartyLimitClipsToFieldEdge()
    {
        var context = new TestRunContext();
        context.BeginWaveOnly(1, 3);
        var extent = TiltedViewMath.Footprint(PixelScaleMath.OrthographicSize(1080, 48, 2), 16f / 9f, .5f) / context.RunRules.UnitScale;
        context.MonsterService.SetViewHalfExtent(extent);
        var limit = context.Lane.xMax;
        context.PartyModel.SetCenter(new Vector2(limit - extent.x, 0f));
        context.MonsterRecycleService.BeginWave();
        var rules = context.MonsterRepository.SpawnRules.Recycle;
        var monster = context.CreateMonster(1, "slime", context.PartyModel.Center - Vector2.right * (extent.x + rules.OutsideMargin + 100f));
        context.MonsterModel.Add(monster);
        typeof(MonsterSpawnService).GetField("_positionRandom", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .SetValue(context.MonsterSpawnService, new DiagonalPositionRandom());
        var unclippedAxis = Mathf.Min(extent.x + rules.PlaceMargin, extent.y + rules.PlaceMargin);
        Assert.Greater(context.PartyModel.Center.x + unclippedAxis * 2f, limit);
        var version = monster.PlacementVersion;
        context.MonsterRecycleService.Tick(rules.HoldSeconds + .01f);
        Assert.AreEqual(version + 1, monster.PlacementVersion);
        Assert.AreEqual(monster.Position, StageLaneMath.ClampToLane(monster.Position, context.Lane));
        Assert.That(monster.Position.y, Is.EqualTo(context.Lane.yMax).Within(.001f));
    }

    private class DiagonalPositionRandom : System.Random
    {
        public override double NextDouble() => .125d;
    }

    [Test]
    public void FarBehindMovedAfterHold()
    {
        var context = new TestRunContext();
        context.BeginWaveOnly(1, 3);
        var extent = context.MonsterModel.ViewHalfExtent;
        var recycle = context.MonsterRepository.SpawnRules.Recycle;
        // 원정대는 +x로 움직인다. behind는 뒤(−x) 멀리, ahead는 앞(+x) 멀리
        var behind = context.CreateMonster(1, "slime", context.PartyModel.Center - Vector2.right * (extent.x + recycle.OutsideMargin + 100f));
        var ahead = context.CreateMonster(2, "slime", context.PartyModel.Center + Vector2.right * (extent.x + recycle.OutsideMargin + 100f));
        context.MonsterModel.Add(behind);
        context.MonsterModel.Add(ahead);
        var behindStart = behind.Position;
        var aheadStart = ahead.Position;
        var dt = context.RunRules.SimStep;

        var movedAt = -1f;
        for (var i = 1; i <= Mathf.RoundToInt(4f / dt); i++)
        {
            context.PartyModel.SetCenter(context.PartyModel.Center + Vector2.right * 0.001f);
            context.MonsterRecycleService.UpdatePartyHeading();
            context.MonsterRecycleService.Tick(dt);
            if (movedAt < 0f && behind.Position != behindStart)
            {
                movedAt = i * dt;
            }
        }

        Assert.AreEqual(recycle.HoldSeconds, movedAt, dt + 1e-3f);
        Assert.AreEqual(aheadStart, ahead.Position);
        var offset = behind.Position - context.PartyModel.Center;
        var frame = context.MonsterModel.PlacementFrame;
        var foot = frame.Project(IsoProjection.FloorToWorld(behind.Position,context.RunRules.UnitScale,TerrainHeightGrid.Flat));
        Assert.IsTrue(behind.PlacementBoundaryConstrained || foot.x<0 || foot.x>frame.Height*frame.Aspect || foot.y<0 || foot.y>frame.Height, $"offset {offset}");
        Assert.AreEqual(StageLaneMath.ClampToLane(behind.Position, context.Lane), behind.Position);
        Assert.Greater(offset.magnitude,extent.magnitude);
        Assert.GreaterOrEqual(behind.AttackClock, recycle.MinAttackDelay - dt - 1e-3f);
    }

    [Test]
    public void VisibleMonsterStaysWhenPartyWalksPastCameraClamp()
    {
        var context = new TestRunContext();
        context.BeginWaveOnly(1, 3);
        context.MonsterService.SetViewHalfExtent(new Vector2(300f, 300f));
        context.PartyModel.SetCenter(new Vector2(context.Lane.xMax, 0));
        context.MonsterRecycleService.BeginWave();
        var monster = context.CreateMonster(1, "slime", context.MonsterModel.GetViewCenter(context.PartyModel.Center));
        context.MonsterModel.Add(monster);
        var version = monster.PlacementVersion;

        context.MonsterRecycleService.Tick(context.MonsterRepository.SpawnRules.Recycle.HoldSeconds + .01f);

        Assert.AreEqual(version, monster.PlacementVersion);
    }

    [Test]
    public void AtMostTwoPerInterval()
    {
        var context = new TestRunContext();
        context.BeginWaveOnly(1, 3);
        var extent = context.MonsterModel.ViewHalfExtent;
        var recycle = context.MonsterRepository.SpawnRules.Recycle;
        var startList = new List<Vector2>();
        for (var i = 0; i < 5; i++)
        {
            var monster = context.CreateMonster(i + 1, "slime", new Vector2(0f, extent.y + recycle.OutsideMargin + 100f + i));
            context.MonsterModel.Add(monster);
            startList.Add(monster.Position);
        }

        var dt = context.RunRules.SimStep;
        var movedCountList = new List<int>();
        for (var i = 1; i <= Mathf.RoundToInt(4.2f / dt); i++)
        {
            context.MonsterRecycleService.UpdatePartyHeading();
            context.MonsterRecycleService.Tick(dt);
            var moved = 0;
            for (var m = 0; m < 5; m++)
            {
                if (context.MonsterModel.MonsterList[m].Position != startList[m])
                {
                    moved++;
                }
            }

            movedCountList.Add(moved);
        }

        // 걸음마다 옮긴 수의 증가가 2 이하이고, 옮긴 걸음 사이는 checkInterval 이상
        var lastMoveStep = -1000;
        for (var i = 1; i < movedCountList.Count; i++)
        {
            var increase = movedCountList[i] - movedCountList[i - 1];
            Assert.LessOrEqual(increase, recycle.MaxPerCheck);
            if (increase > 0)
            {
                Assert.GreaterOrEqual((i - lastMoveStep) * dt, recycle.CheckInterval - 1e-3f);
                lastMoveStep = i;
            }
        }

        Assert.AreEqual(5, movedCountList[movedCountList.Count - 1]);
        Assert.AreEqual(2, movedCountList[Mathf.RoundToInt(3.1f / dt)]);
    }

    [Test]
    public void BusyPhasesNotMoved()
    {
        var context = new TestRunContext();
        context.BeginWaveOnly(1, 3);
        var extent = context.MonsterModel.ViewHalfExtent;
        var recycle = context.MonsterRepository.SpawnRules.Recycle;
        var phases = new[] { MonsterPhase.Windup, MonsterPhase.Dash, MonsterPhase.Swarm, MonsterPhase.Fuse };
        for (var i = 0; i < phases.Length; i++)
        {
            var monster = context.CreateMonster(i + 1, "boar", new Vector2(extent.x + recycle.OutsideMargin + 100f, i * 10f));
            monster.Phase = phases[i];
            context.MonsterModel.Add(monster);
        }

        for (var i = 0; i < Mathf.RoundToInt(5f / context.RunRules.SimStep); i++)
        {
            context.MonsterRecycleService.UpdatePartyHeading();
            context.MonsterRecycleService.Tick(context.RunRules.SimStep);
        }

        for (var i = 0; i < phases.Length; i++)
        {
            Assert.AreEqual(new Vector2(extent.x + recycle.OutsideMargin + 100f, i * 10f), context.MonsterModel.MonsterList[i].Position,
                phases[i].ToString());
        }
    }
}
