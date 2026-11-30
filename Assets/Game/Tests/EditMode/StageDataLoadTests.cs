using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class StageDataLoadTests
{
    [Test]
    public void StartingStageAndRegionAgree()
    {
        var c = new TestRunContext();
        Assert.AreEqual("1-1", c.Stage.label);
        Assert.AreEqual(4, c.Stage.zones.Length);
        Assert.AreEqual(1, c.Stage.zones.Count(zone => zone.kind == "boss"));
        Assert.Contains(c.Stage.id, new RegionRepository(c.ResourceService).Get(c.Stage.region).stages);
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
