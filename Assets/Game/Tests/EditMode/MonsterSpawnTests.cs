using NUnit.Framework;
using UnityEngine;

[Category("DQScreen")]
public class MonsterSpawnTests
{
    [TestCase(89f, true)]
    [TestCase(40f, false)]
    public void B1B2SpawnClipsBoundaryFixtureButPreservesCentralDistance(float centerX, bool isClipped)
    {
        var context = new TestRunContext();
        float scale = context.RunRules.UnitScale;
        var lane = context.Lane;
        context.PartyModel.SetCenter(new Vector2(Mathf.Clamp(centerX / scale, lane.xMin, lane.xMax), 0f));
        var position = context.MonsterSpawnService.ResolveSideEntry("right", 0f, out var constrained);
        Assert.AreEqual(isClipped, constrained);
        Assert.AreEqual(0f, position.y, 0.001f);
        if (isClipped)
            Assert.AreEqual(lane.xMax, position.x, 0.001f);
        else
        {
            Assert.Greater(position.x, context.PartyModel.Center.x);
            Assert.IsTrue(IsOutside(context, position));
        }
    }

    [Test]
    public void FieldProjectionDoesNotSpawnInsideDetachedCameraView()
    {
        var context = new TestRunContext();
        context.PartyModel.SetCenter(new Vector2(context.Lane.xMax, 0f));
        var position = context.MonsterSpawnService.ResolveSideEntry("left", 0f);
        Assert.AreEqual(position, StageLaneMath.ClampToLane(position, context.Lane));
        Assert.Less(position.x, context.PartyModel.Center.x);
        Assert.IsTrue(IsOutside(context, position));
    }

    [TestCase("left")]
    [TestCase("right")]
    public void FieldEdgeStopsAtSameSideInPerspective(string side)
    {
        var context = new TestRunContext();
        float edge = side == "left" ? context.Lane.xMin : context.Lane.xMax;
        context.PartyModel.SetCenter(new Vector2(edge, 0f));
        float margin = context.MonsterRepository.SpawnRules.EntryDepthMargin / context.RunRules.UnitScale;
        foreach (float z in new[] { context.Lane.yMin + margin, 0f, context.Lane.yMax - margin })
        {
            var entry = context.MonsterSpawnService.ResolveSideEntry(side, z);
            Assert.AreEqual(edge, entry.x, 0.001f);
            Assert.AreEqual(z, entry.y, 0.001f);
        }
    }

    private static bool IsOutside(TestRunContext context, Vector2 position)
    {
        var model = context.MonsterModel;
        var frame = model.PlacementFrame;
        float scale = context.RunRules.UnitScale;
        var viewCenter = model.GetViewCenter(context.PartyModel.Center);
        var focus = IsoProjection.FloorToWorld(viewCenter, scale, model.PlacementTerrain);
        var translated = new PerspectiveFrame(frame.Position + focus - model.PlacementFocus, frame.Rotation,
            frame.FieldOfView, frame.Aspect, frame.Height, frame.Near, frame.Far);
        return PerspectivePlacementMath.Outside(translated, model.PlacementTerrain, position * scale,
            context.MonsterRepository.SpawnRules.SpawnMargin * scale);
    }
}
