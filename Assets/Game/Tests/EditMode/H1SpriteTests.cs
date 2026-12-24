using NUnit.Framework;
using UnityEngine;

public class H1SpriteTests
{
    [Test]
    public void SceneReloadCanDestroyCameraBeforeStageScope()
    {
        using var art = new H1SpriteLibrary(new ResourceService());
        var root = new GameObject("H1 camera", typeof(Camera));
        var meadow = new H1MeadowView(root.GetComponent<Camera>(), art);
        Object.DestroyImmediate(root);
        Assert.DoesNotThrow(meadow.Dispose);
    }

    [TestCase("z1", "A2")]
    [TestCase("z2", "B")]
    [TestCase("z3", "C")]
    [TestCase("z4", "D")]
    [TestCase("d1", "A")]
    public void WindroadSamplesSelectedZoneOnBattleClock(string zone, string key)
    {
        using var art = new H1SpriteLibrary(new ResourceService());
        var root = new GameObject("Test field", typeof(Camera));
        try
        {
            var meadow = new H1MeadowView(root.GetComponent<Camera>(), art);
            meadow.UpdateView(.5f, zone, 0);
            var plate = root.transform.Find("H1 Meadow/Plate").GetComponent<SpriteRenderer>();
            var props = root.transform.Find("H1 Meadow/Windroad props").GetComponent<SpriteRenderer>();
            Assert.AreEqual("h1_" + key + "-plate", plate.sprite.name);
            var first = props.sprite;
            float clock = SpriteMotion.Advance(0, .25f, true);
            meadow.UpdateView(.5f, zone, clock);
            var moving = props.sprite;
            Assert.AreNotSame(first, moving);
            meadow.UpdateView(.5f, zone, SpriteMotion.Advance(clock, .25f, false));
            Assert.AreSame(moving, props.sprite);
            meadow.UpdateView(.5f, zone, 16);
            Assert.AreSame(first, props.sprite);
        }
        finally { Object.DestroyImmediate(root); }
    }

    [TestCase("bruno", 14, 2)]
    [TestCase("lena", 12, 3)]
    [TestCase("mira", 14, 3)]
    [TestCase("bolt", 14, 2)]
    public void OriginalFeetAndImpactStayAlignedAtShortPeriods(string id, int walkCount, int hit)
    {
        using var service = new SpriteAtlasService(new ResourceService());
        Assert.IsNull(service.H1);
        var art = service.LoadH1();
        var clips = art.Get(id);
        Assert.AreSame(art, service.LoadH1());
        Assert.IsNotNull(clips.Portrait);
        var attack = new MemberAttackMotion();
        for (var i = 0; i < walkCount; i++)
        {
            var sprite = clips.Sample(true, (i + .5f) / 20, attack);
            Assert.AreEqual(new Vector2(110, 12.5f), sprite.pivot);
            Assert.AreEqual(new Vector2(272, 176), sprite.rect.size);
        }
        Assert.AreSame(clips.Sample(true, 0, attack), clips.Sample(true, (walkCount + .5f) / 20, attack));
        Assert.AreSame(clips.Rest, clips.Sample(false, 2, attack));

        var motion = JsonUtility.FromJson<MemberMotionData>("{\"fps\":10,\"attackFrames\":6,\"hitFront\":" + hit + "}");
        attack.Start(motion, new SpriteFacing(FacingDirection.Right, false), .3f);
        Assert.IsFalse(attack.Advance(attack.HitSeconds * .5f));
        Assert.AreNotSame(clips.Impact, clips.Sample(false, 0, attack));
        Assert.IsTrue(attack.Advance(attack.HitSeconds * .5f));
        Assert.AreSame(clips.Impact, clips.Sample(false, 0, attack));
        Assert.AreEqual(clips.Rest.pivot, clips.Impact.pivot);
    }
}
