using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class ForestCastTests
{
    [Test]
    public void ForestBodiesUseTheApprovedGridAndMatchingFaces()
    {
        var resources = new ResourceService();
        using var atlas = new SpriteAtlasService(resources);
        Assert.IsNull(atlas.Forest);
        var art = atlas.LoadForest();
        Assert.IsFalse(ShaderUtil.ShaderHasError(art.Lighting.shader));
        Assert.AreEqual(new Vector4(0, 215, 0, 680), art.Road.border);
        foreach (var id in new[] { "bruno", "lena", "mira", "bolt" })
        {
            var body = art.Member(id);
            Assert.AreSame(body.texture, atlas.BattlePortrait(id).texture);
            Assert.AreEqual(FilterMode.Point, body.texture.filterMode);
            Assert.AreEqual(1, body.texture.mipmapCount);
            Assert.AreEqual(Const.PixelsPerUnit, body.pixelsPerUnit);
            Assert.AreEqual(0, body.pivot.y);
            Assert.That(body.rect.height, Is.InRange(69f, 75f));
        }
        using var alternate = new ForestCastArt(resources, true);
        Assert.AreEqual("motion_sol", alternate.Motion("bruno")[0].texture.name);
        Assert.AreEqual("fp_sol", alternate.Member("bruno").name);
        Assert.AreEqual("fp_porter", art.Member("bruno").name);
        Assert.IsNull(art.Monster("boar_chief", 3));
        Assert.IsNull(art.Monster("meadow_lord", 1));
    }

    [Test]
    public void ForestCastKeepsTheBattleLaneAcrossMainAndBranchZones()
    {
        using var atlas = new SpriteAtlasService(new ResourceService());
        var camera = new GameObject("Forest camera", typeof(Camera));
        try
        {
            var forest = atlas.LoadForest();
            var meadow = new H1MeadowView(camera.GetComponent<Camera>(), atlas.LoadH1(), forest);
            var plate = camera.transform.Find("H1 Meadow/Plate").GetComponent<SpriteRenderer>();
            var props = camera.transform.Find("H1 Meadow/Windroad props").GetComponent<SpriteRenderer>();
            Assert.AreSame(forest.Road, plate.sprite);
            var first = camera.transform.Find("H1 Meadow/Forest prop 0").GetComponent<SpriteRenderer>();
            var second = camera.transform.Find("H1 Meadow/Forest prop 1").GetComponent<SpriteRenderer>();
            var spark = atlas.LoadH1().WindroadSprite("spark");
            var renderers = camera.GetComponentsInChildren<SpriteRenderer>();
            void Check(string zone, string name, bool loot = false)
            {
                meadow.UpdateView(.5f, zone, 2, loot);
                var sprite = plate.sprite;
                Assert.AreEqual(name, sprite.name, zone);
                Assert.AreEqual(new Vector2(1920, 1080), sprite.rect.size);
                Assert.AreEqual(1f, sprite.pixelsPerUnit);
                Assert.AreEqual(FilterMode.Point, sprite.texture.filterMode);
                Assert.AreEqual(new Vector4(0, 215, 0, 680), sprite.border);
                Assert.AreEqual(SpriteDrawMode.Sliced, plate.drawMode);
                Assert.AreEqual(new Vector2(1920, 1320), plate.size);
                Assert.IsFalse(props.enabled);
                Assert.IsNull(props.sprite);
                var primary = zone switch
                {
                    "z2" => "brook", "z3" => "shrine", "d1" => "hoist", "z4" => "flags", _ => "mill"
                };
                Assert.AreEqual("prop_" + primary, first.sprite.texture.name);
                Assert.AreEqual(zone is "z1" or "z4", second.enabled);
                if (second.enabled)
                    Assert.AreEqual(zone == "z1" ? "prop_banner" : "prop_fire", second.sprite.texture.name);
                else
                    Assert.IsNull(second.sprite);
                foreach (var layer in new[] { first, second })
                {
                    if (!layer.enabled) continue;
                    var start = layer.sprite;
                    Assert.AreEqual(FilterMode.Point, start.texture.filterMode);
                    Assert.AreEqual(.5f, start.pixelsPerUnit);
                    Assert.AreEqual(new Vector2(0, start.rect.height), start.pivot);
                    var anchor = layer.transform.localPosition;
                    Assert.LessOrEqual(plate.size.y / 2 - anchor.y + start.rect.height * 2, sprite.border.w);
                    meadow.UpdateView(.8f, zone, 2, loot);
                    Assert.AreSame(start, layer.sprite);
                    meadow.UpdateView(.8f, zone, 2.5f, loot);
                    Assert.AreNotSame(start, layer.sprite);
                    Assert.AreSame(start.texture, layer.sprite.texture);
                    Assert.AreEqual(anchor, layer.transform.localPosition);
                    meadow.UpdateView(.5f, zone, 18, loot);
                    Assert.AreSame(start, layer.sprite);
                }
                var ripples = System.Array.FindAll(renderers, r => r.enabled && r.sprite == spark);
                Assert.AreEqual(zone == "z2", ripples.Length > 0, zone);
                foreach (var ripple in ripples)
                {
                    var p = ripple.transform.localPosition;
                    Assert.That(plate.size.x / 2 + p.x, Is.InRange(960f, 1270f));
                    Assert.That(plate.size.y / 2 - p.y, Is.InRange(520f, 580f));
                }
            }
            Check("z1", "fp_road");
            Check("z2", "fp_road_brook");
            Check("d1", "fp_road_mine");
            Check("d1", "fp_road_mine", true);
            Check("z2", "fp_road_brook");
            Check("z3", "fp_road_shrine");
            Check("z4", "fp_road_camp");
            Check("z1", "fp_road");
            Assert.AreSame(forest.Road, plate.sprite);
        }
        finally
        {
            Object.DestroyImmediate(camera);
        }
    }

    [TestCase("slime", 1, "marten")]
    [TestCase("slime", 3, "mantis")]
    [TestCase("rock", 1, "pangolin")]
    [TestCase("mushroom", 1, "toad")]
    [TestCase("boar", 1, "rail")]
    [TestCase("puffer", 1, "ant")]
    public void EnemyKeepsFacingAndWarningsAndResetsWhenPooled(string id, int number, string key)
    {
        var resources = new ResourceService();
        using var atlas = new SpriteAtlasService(resources);
        using var effects = new EffectSpriteCache(resources);
        var art = atlas.LoadForest();
        var body = art.Monster(id, number);
        Assert.AreEqual("fp_" + key, body.name);
        Assert.Less(body.rect.height, art.Member("mira").rect.height);
        var view = Object.Instantiate(resources.Load<MonsterView>("Prefab/MonsterView"));
        try
        {
            var original = view.BodyRenderer.sharedMaterial;
            view.Initialize(body, body, true, body, body, id == "boar" ? 250 : 0, id == "puffer" ? 80 : 0, .0113f);
            view.InitializeEffects(effects);
            view.InitializeDQ(atlas.DQ.Get(id));
            var motion = art.EnemyMotion(body);
            Assert.AreSame(motion, art.EnemyMotion(body));
            Assert.AreEqual(FilterMode.Point, motion[0].texture.filterMode);
            Assert.AreEqual(6f, motion[0].pivot.y, .001f);
            view.InitializeH1(body, art.EnemyLighting, motion);
            view.ApplyMotion(new SpriteFacing(FacingDirection.Right, true), Vector2Int.zero);
            view.ApplyDQAnimation(0, true);
            Assert.AreSame(motion[4], view.BodyRenderer.sprite);
            view.ReactToForestHit();
            view.ApplyDQAnimation(0, true);
            Assert.AreSame(motion[20], view.BodyRenderer.sprite);
            Assert.IsFalse(view.IsFlipped);
            view.ApplyMotion(new SpriteFacing(FacingDirection.Right, false), Vector2Int.zero);
            var phase = id == "boar" ? MonsterPhase.Windup : id == "puffer" ? MonsterPhase.Fuse : MonsterPhase.Approach;
            view.UpdateState(phase, Vector2.right, .1f);
            view.ApplyDQAnimation(0, false);
            Assert.IsTrue(view.IsFlipped);
            if (phase != MonsterPhase.Approach) Assert.That(view.DQFrame, Is.InRange(12, 14));
            Assert.AreEqual(id == "boar", view.IsDashLineVisible);
            Assert.AreEqual(id == "puffer", view.IsBlastAreaVisible);
            Assert.AreEqual(14, motion.Sample(MonsterPhase.Approach, 0, 0, false, 0, .19f, .2f, .5f, 0, -1));
            Assert.AreEqual(15, motion.Sample(MonsterPhase.Approach, 0, 0, false, 0, .2f, .2f, .5f, 0, -1));
            Assert.AreEqual(31, motion.Sample(MonsterPhase.Dash, 0, 0, true, 0, .2f, .2f, .5f, .1f, 1));
            if (id == "slime" || id == "mushroom")
            {
                view.BeginDQAttack(view.Facing, true);
                view.ApplyDQAnimation(0, false);
                Assert.AreSame(motion[15], view.BodyRenderer.sprite);
            }
            view.BeginDQFall();
            view.ApplyDQAnimation(0, false);
            Assert.AreSame(motion[24], view.BodyRenderer.sprite);
            view.Initialize(art.Road, null, true, body, body, 0, 0, .0113f);
            Assert.AreSame(original, view.BodyRenderer.sharedMaterial);
            Assert.AreSame(art.Road, view.BodyRenderer.sprite);
            Assert.AreEqual(Vector3.one, view.BodyRenderer.transform.localScale);
        }
        finally
        {
            Object.DestroyImmediate(view.gameObject);
        }
    }
}
