using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;

public class TerrainDataContractTests
{
    private static TerrainHeightGrid LoadGrid()
    {
        var data = JsonUtility.FromJson<FieldHeightData>(File.ReadAllText("Assets/Game/03.Resources/Resources/Data/Field/field_height.json"));
        return TerrainHeightGrid.FromMillimetres(data.cell, data.originX, data.originZ, data.width, data.depth, data.heightsMm);
    }

    [Test]
    public void ActorDepthBiasIncludesPaintedPartyMaterial()
    {
        var actor = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/03.Resources/Materials/HD2D/HD2D_SpriteLit.mat");
        // BackgroundCard selects the preserved colour palette, not actor/background identity.
        Assert.That(actor.GetFloat("_BackgroundCard"), Is.EqualTo(1));
        var shader = File.ReadAllText(AssetDatabase.GetAssetPath(actor.shader));
        // Per-sprite bias from the visible height grid, for every sprite (no BackgroundCard exception, no global value).
        Assert.That(shader, Does.Contain("float depthBias = SpriteDepthBias();"));
        Assert.That(shader, Does.Not.Contain("_HD2DActorDepthBias"));
    }

    [Test]
    public void TV1ActualHeightArrayFitsConfiguredDepthPad()
    {
        var grid = LoadGrid();
        var view = JsonUtility.FromJson<ViewRulesData>(File.ReadAllText("Assets/Game/03.Resources/Resources/Data/View/view_rules.json"));
        // The old field was authored for the original 18-degree camera.
        const float legacyFieldTiltDegrees = 18f;
        var required = RequiredDepthPad(grid.ReliefWithin(32), legacyFieldTiltDegrees);
        Assert.That(grid.IsFlat, Is.False);
        Assert.That(view.TerrainDepthPad, Is.GreaterThanOrEqualTo(required));
        Assert.That(grid.MaxSlope, Is.LessThanOrEqualTo(.2f));
        Assert.That(grid.MaxVertexCurvature, Is.LessThanOrEqualTo(.08f));
    }

    private static float RequiredDepthPad(float relief, float tiltDegrees)
    {
        var radians = tiltDegrees * Mathf.Deg2Rad;
        return (relief * Mathf.Cos(radians) + 1f / 48f) / Mathf.Sin(radians);
    }

    [Test]
    public void StageHeightFitsConfiguredDepthPadAtBattleTilt()
    {
        var resources = new ResourceService();
        var run = resources.LoadJson<RunRulesData>("Data/Run/run_rules");
        var stage = new StageRepository(resources).Get(run.StageId);
        var data = resources.LoadJson<FieldHeightData>(stage.heightFile);
        var grid = TerrainHeightGrid.FromMillimetres(data.cell, data.originX, data.originZ,
            data.width, data.depth, data.heightsMm);
        var view = resources.LoadJson<ViewRulesData>("Data/View/view_rules");
        var minimum = float.PositiveInfinity;
        var maximum = float.NegativeInfinity;
        for (int row = 0; row < grid.Depth; row++)
        {
            float z = grid.OriginZ + row * grid.Cell;
            if (z < stage.laneZMin || z > stage.laneZMax) continue;
            for (int column = 0; column < grid.Width; column++)
            {
                float x = grid.OriginX + column * grid.Cell;
                if (x < stage.xMin || x > stage.xMax) continue;
                minimum = Mathf.Min(minimum, grid.Height(column, row));
                maximum = Mathf.Max(maximum, grid.Height(column, row));
            }
        }
        Assert.That(minimum, Is.LessThanOrEqualTo(maximum));
        Assert.That(view.TerrainDepthPad, Is.GreaterThanOrEqualTo(RequiredDepthPad(maximum - minimum, view.TiltDegrees)));
    }

    [Test]
    public void TV2CentersAreClampedToEachPadsNewLimitBeforeSpawnAndRecycle()
    {
        var lane = Rect.MinMaxRect(-32, -24, 32, 24);
        const float pad = .907692f;
        var extent = new Vector2(10, 11.25f + pad);
        var inner = Rect.MinMaxRect(lane.xMin + extent.x, lane.yMin + extent.y,
            lane.xMax - extent.x, lane.yMax - extent.y);
        for (int i = 0; i <= 40; i++)
        for (int j = 0; j <= 40; j++)
        {
            var center = StageLaneMath.ClampToLane(lane.min + Vector2.Scale(lane.size, new Vector2(i, j) / 40), inner);
            for (int degree = 0; degree < 360; degree++)
            {
                var angle = degree * Mathf.Deg2Rad;
                var d = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float recycle = Mathf.Min((extent.x + 1.695f) / Mathf.Max(.0001f, Mathf.Abs(d.x)),
                    (extent.y + 1.695f) / Mathf.Max(.0001f, Mathf.Abs(d.y)));
                Check(extent.magnitude + .791f);
                Check(recycle);
                void Check(float distance)
                {
                    var point = StageLaneMath.ClampToLane(center + d * distance, lane);
                    Assert.That(point.x, Is.InRange(lane.xMin, lane.xMax));
                    Assert.That(point.y, Is.InRange(lane.yMin, lane.yMax));
                    var offset = point - center;
                    if (Mathf.Abs(offset.x) < extent.x - .0001f)
                        Assert.GreaterOrEqual(Mathf.Abs(offset.y) - 11.25f, pad - .0001f);
                }
            }
        }
    }

    [Test]
    public void TW1WaterAndBridgeSurroundingsRemainFlat()
    {
        var grid = LoadGrid();
        var layout = JsonUtility.FromJson<FieldLayoutData>(File.ReadAllText("Assets/Game/03.Resources/Resources/Data/Field/field_layout.json"));
        foreach (var water in layout.water)
        {
            for (var segment = 0; segment < water.points.Length - 1; segment++)
            {
                for (var i = 0; i <= 20; i++)
                {
                    Check(Vector2.Lerp(water.points[segment], water.points[segment + 1], i / 20f), water.width * .5f + 1.5f);
                }
            }
        }
        foreach (var placement in layout.placements.Where(p => p.prop == "bridge")) { Check(placement.Floor, 2.5f); }
        void Check(Vector2 center, float radius)
        {
            for (var angle = 0; angle < 360; angle += 15)
            {
                for (var r = 0; r <= 4; r++)
                {
                    var point = center + new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * (r * radius / 4);
                    Assert.That(TerrainHeightMath.Sample(grid, point.x, point.y), Is.EqualTo(0).Within(.001f), point.ToString());
                }
            }
        }
    }
}
