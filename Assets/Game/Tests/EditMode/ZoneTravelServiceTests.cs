using NUnit.Framework;
using UnityEngine;

public class ZoneTravelServiceTests
{
    [TestCase(false)]
    [TestCase(true)]
    public void OnlyOpenZonesCanBeEntered(bool visitBranch)
    {
        var c = new TestRunContext();
        var model = c.TravelModel;
        Assert.IsFalse(c.Travel.TryBeginTravel(c.Stage.startZone));
        c.RunService.StartRun(1, 0);
        Assert.AreEqual(c.Stage.startZone, model.CurrentZone.CurrentValue.id);
        Assert.IsFalse(c.Travel.TryBeginTravel("unlinked"));
        var route = visitBranch ? new[] { "z2", "d1", "z3", "z4" } : new[] { "z2", "z3", "z4" };
        foreach (var id in route)
        {
            var from = model.CurrentZone.CurrentValue;
            var to = System.Array.Find(c.Stage.zones, z => z.id == id);
            if (from.id == "d1") Assert.AreEqual(ZoneState.Open, c.MapModel.State(to.id));
            else Assert.IsFalse(c.Travel.TryBeginTravel(to.id));
            c.Map.MarkCleared(from);
            Assert.IsFalse(c.Travel.TryBeginTravel(from.id));
            Assert.IsTrue(c.Travel.TryBeginTravel(to.id));
            Assert.IsFalse(c.Travel.TryBeginTravel(to.id));
            int steps = 0;
            while (model.IsTraveling && steps++ < 1000)
            {
                Assert.AreSame(from, model.CurrentZone.CurrentValue);
                c.Travel.Step(c.RunRules.SimStep);
            }
            Assert.AreSame(to, model.CurrentZone.CurrentValue);
            Assert.AreEqual(to.Anchor, model.AnchorX.CurrentValue);
        }
        Assert.IsFalse(c.Travel.TryBeginTravel(c.Stage.startZone));
    }

    [Test]
    public void FixedStepsAndFallenMemberArrivalMatchAcrossFrameRates()
    {
        int firstSteps = 0;
        foreach (int fps in new[] { 30, 60, 144 })
        {
            var c = new TestRunContext();
            c.RunService.StartRun(1, 0);
            var target = c.Stage.zones[1];
            var members = c.PartyModel.MemberList;
            var origin = members[2].Position;
            members[2].Hp = 0;
            c.Map.MarkCleared(c.TravelModel.CurrentZone.CurrentValue);
            Assert.IsTrue(c.Travel.TryBeginTravel(target.id));
            int frames = 0;
            while (c.TravelModel.IsTraveling && frames++ < fps * 10)
            {
                Assert.AreEqual(origin, members[2].Position);
                c.RunService.AdvanceFrame(1f / fps);
            }
            Assert.AreSame(target, c.TravelModel.CurrentZone.CurrentValue);
            int steps = Mathf.RoundToInt(c.RunModel.TotalBattleSeconds.CurrentValue / c.RunRules.SimStep);
            if (firstSteps == 0) firstSteps = steps;
            Assert.AreEqual(firstSteps, steps);
            for (int i = 0; i < members.Count; i++) Assert.AreEqual(c.Travel.Spot(target, i), members[i].Position);
            Assert.AreEqual(target.Anchor, c.PartyModel.Center.x * c.RunRules.UnitScale, .001f);
        }
    }
}
