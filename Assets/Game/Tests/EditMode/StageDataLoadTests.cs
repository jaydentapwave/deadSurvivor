using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class StageDataLoadTests
{
    [Test]
    public void MeadowStagesLoad()
    {
        var c = new TestRunContext();
        var ids = new RegionRepository(c.ResourceService).Get(c.Stage.region).stages;
        Assert.AreEqual(10, ids.Length);
        foreach (var id in ids)
        {
            var stage = new StageRepository(c.ResourceService).Get(id);
            Assert.AreEqual(id, stage.id);
            foreach (var entry in stage.zones.SelectMany(z => z.waves).SelectMany(w => w.enemies))
                Assert.AreEqual(entry.monster, c.MonsterRepository.Get(entry.monster).Id);
            var last = stage.zones.Single(z => z.kind == "boss").waves.Last();
            Assert.AreEqual(1, last.enemies.Where(e => c.MonsterRepository.Get(e.monster).Boss != null).Sum(e => e.count));
            Assert.IsNotNull(c.ResourceService.LoadJson<FieldLayoutData>(stage.layoutFile));
            Assert.IsNotNull(c.ResourceService.LoadJson<FieldHeightData>(stage.heightFile));
        }
    }

    [Test]
    public void StartingStageAndRegionAgree()
    {
        var c = new TestRunContext();
        Assert.AreEqual("1-1", c.Stage.label);
        Assert.AreEqual(5, c.Stage.zones.Length);
        var fork = c.Stage.zones.Single(zone => zone.id == "z2");
        var branch = c.Stage.zones.Single(zone => zone.kind == "deadend");
        CollectionAssert.AreEquivalent(new[] { "z3", branch.id }, fork.links);
        Assert.AreEqual(fork.mapCol, branch.mapCol);
        Assert.Greater(branch.mapRow, fork.mapRow);
        Assert.IsEmpty(branch.links);
        Assert.That(branch.waves.Length, Is.InRange(1, 2));
        Assert.AreEqual(30, branch.reward.soulStones);
        Assert.AreEqual(1, branch.reward.shopBonusSlots);
        Assert.AreEqual(1, c.Stage.zones.Count(zone => zone.kind == "boss"));
        Assert.Contains(c.Stage.id, new RegionRepository(c.ResourceService).Get(c.Stage.region).stages);
    }

    [Test]
    public void MainRouteFollowsTheConceptWaveAndHealthCurve()
    {
        var zones = new TestRunContext().Stage.zones.Where(z => z.kind != "deadend").OrderBy(z => z.order).ToArray();
        var counts = new[] { new[] { 3, 5 }, new[] { 5, 6 }, new[] { 6, 7, 8 }, new[] { 8, 12 } };
        var baseHp = zones[0].waves[0].enemies[0].hpScale;
        var min = new[] { 1f, 1.3f, 1.3f, 1.8f };
        var max = new[] { 1f, 1.6f, 1.6f, 2f };
        for (int i = 0; i < zones.Length; i++)
        {
            CollectionAssert.AreEqual(counts[i], zones[i].waves.Select(w => w.enemies.Sum(e => e.count)));
            foreach (var wave in zones[i].waves)
            {
                if (i == 0) Assert.AreEqual(1, wave.enemies.Select(e => e.monster).Distinct().Count());
                foreach (var enemy in wave.enemies)
                    Assert.That(enemy.hpScale / baseHp, Is.InRange(min[i] - .0001f, max[i] + .0001f));
            }
        }
        Assert.IsTrue(zones.Last().waves.Last().enemies.Any(e => e.monster == "boar_chief"));
    }

    [Test]
    public void TrialCanWinAfterVisitingItsDeadEnd()
    {
        var stage = new StageRepository(new ResourceService()).Get("stage_1_1_trial");
        var c = new TestRunContext(stage: stage);
        c.RunService.StartRun(5101, 1);
        var visited = new System.Collections.Generic.List<string>();
        while (visited.Count < stage.zones.Length)
        {
            visited.Add(c.TravelModel.CurrentZone.CurrentValue.kind);
            c.PrepareZoneClearStep();
            c.RunService.Step(c.RunRules.SimStep);
            if (c.RunModel.Phase.CurrentValue == RunPhase.Result)
            {
                break;
            }
            c.RunService.Depart(c.MapModel.Selected.CurrentValue);
            for (int step = 0; c.TravelModel.IsTraveling && step < 1500; step++)
            {
                c.RunService.Step(c.RunRules.SimStep);
            }
            Assert.IsFalse(c.TravelModel.IsTraveling);
        }
        Assert.Contains("deadend", visited);
        Assert.AreEqual("boss", visited.Last());
        Assert.AreEqual(RunOutcome.Win, c.RunModel.Outcome.CurrentValue);
    }

    [Test]
    public void AlternativeThreeZoneStageCanTravelToItsDeadEnd()
    {
        var stage = JsonUtility.FromJson<StageData>(@"{""startZone"":""fork"",""partySpots"":[{""x"":1,""z"":0}],
            ""zones"":[{""id"":""fork"",""links"":[""final"",""offshoot""],""length"":10},
            {""id"":""offshoot"",""kind"":""deadend"",""x"":10,""length"":6,""links"":[]},
            {""id"":""final"",""kind"":""boss"",""x"":16,""length"":5,""links"":[]}]}");
        var c = new TestRunContext();
        var party = new PartyModel();
        party.Add(new PartyMember("walker", 1, 0, Vector2.zero));
        var mapModel = new ZoneMapModel();
        var map = new ZoneMapService(stage, mapModel, c.TravelModel);
        var travel = new ZoneTravelService(stage, c.TravelModel, party, c.RunRules, c.RunModel, new EventBus(), mapModel);
        travel.ResetForStage();
        map.ResetForStage();
        map.MarkCleared(c.TravelModel.CurrentZone.CurrentValue);
        c.RunModel.SetPhase(RunPhase.Battle);
        Assert.IsTrue(travel.TryBeginTravel("offshoot"));
        travel.Step(10);
        Assert.AreEqual("deadend", c.TravelModel.CurrentZone.CurrentValue.kind);
        Assert.AreEqual(14f, party.MemberList[0].Position.x * c.RunRules.UnitScale, .001f);
    }
}
