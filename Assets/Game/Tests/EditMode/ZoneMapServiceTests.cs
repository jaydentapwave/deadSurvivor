using System;
using NUnit.Framework;
using UnityEngine;

public class ZoneMapServiceTests
{
    [Test]
    public void ForkRemainsOpenAndNonAdjacentZonePlacesAtOnce()
    {
        var stage = new StageRepository(new ResourceService()).Get("stage_1_1_trial");
        var c = new TestRunContext(stage: stage);
        c.RunService.StartRun(1, 1);
        Assert.AreEqual(ZoneState.Open, c.MapModel.State(stage.startZone));
        Assert.IsFalse(c.Map.CanDepart(stage.startZone));
        Assert.AreEqual(ZoneState.Locked, c.MapModel.State("d1"));
        c.Map.MarkCleared(stage.zones[0]);
        Assert.IsFalse(c.Map.CanDepart(stage.startZone));
        c.Map.MarkCleared(Array.Find(stage.zones, z => z.id == "z2"));
        Assert.AreEqual("d1", c.MapModel.Selected.CurrentValue);
        var member = c.PartyModel.MemberList[1];
        member.Hp = 0;
        c.RunModel.SetPhase(RunPhase.Map);
        c.RunService.Depart("d1");
        var target = c.TravelModel.CurrentZone.CurrentValue;
        Assert.AreEqual("d1", target.id);
        Assert.IsFalse(c.TravelModel.IsTraveling);
        for (int i = 0; i < c.PartyModel.MemberList.Count; i++)
        {
            Assert.AreEqual(c.Travel.Spot(target, i), c.PartyModel.MemberList[i].Position);
        }

        Assert.AreEqual(0, member.Hp);
        Assert.AreEqual(1, c.RunModel.Wave.CurrentValue);
        c.Map.MarkCleared(target);
        Assert.IsTrue(c.Map.CanDepart("z3"));
        c.Map.ResetForStage();
        Assert.AreEqual(ZoneState.Locked, c.MapModel.State("d1"));
    }
}

public class ZoneLinkMathTests
{
    [TestCase(3, true)]
    [TestCase(-3, true)]
    [TestCase(4, false)]
    [TestCase(2, false)]
    public void OnlyTouchingEndpointsAreAdjacent(int x, bool expected)
    {
        Assert.AreEqual(expected, ZoneLinkMath.IsAdjacent(
            new ZoneData { x = 0, length = 3 }, new ZoneData { x = x, length = 3 }));
    }
}
