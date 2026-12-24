using NUnit.Framework;
using UnityEngine;

[Category("DQScreen")]
public class MonsterSpawnTests
{
    private sealed class Reload : ISceneReloader { public bool TryReloadActiveScene() => true; }

    [TestCase(LabMode.Command, 3f, 3f)]
    [TestCase(LabMode.Command, 0f, 2f)]
    [TestCase(LabMode.Command, -1f, 2f)]
    [TestCase(LabMode.Auto, 3f, 2f)]
    [TestCase(LabMode.Main, 3f, 2f)]
    public void WaveUsesPositiveCommandDamageOverrideOnlyInCommandMode(LabMode mode, float commandScale, float expected)
    {
        var reload = new Reload();
        if (mode != LabMode.Main) LabProfile.Switch(mode, "stage_1_1", reload);
        try
        {
            var c = new TestRunContext(files: new F15.ShopTestFiles());
            var enemy = new ZoneEnemy { monster = "slime", side = "left", count = 1, hpScale = 1f,
                damageScale = 2f, commandDamageScale = commandScale };
            c.MonsterSpawnService.BeginWave(new ZoneWave { enemies = new[] { enemy } }, 1f);
            c.MonsterSpawnService.Tick(c.RunRules.SimStep);
            var data = c.MonsterRepository.Get(enemy.monster);
            Assert.AreEqual(data.Damage * expected, c.MonsterModel.MonsterList[0].Damage);

            c.MonsterSpawnService.SpawnNow(data, "right", 1f, .5f);
            Assert.AreEqual(data.Damage * .5f, c.MonsterModel.MonsterList[1].Damage);
        }
        finally
        {
            if (mode != LabMode.Main)
            {
                LabProfile.Switch(LabMode.Main, null, reload);
                LabProfile.Returning = LabMode.Main;
                StageSelection.Clear();
            }
        }
    }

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
