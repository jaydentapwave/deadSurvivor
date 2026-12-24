using NUnit.Framework;
using UnityEngine;

public class HitReactionScreenShakeTests
{
    [Test]
    public void SkillImpactHoldsVisualFootThenRejoinsMovingTargetAndRestoresMaterial()
    {
        var view = Object.Instantiate(Resources.Load<MonsterView>("Prefab/MonsterView"));
        var texture = Texture2D.whiteTexture;
        var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f, 48);
        try
        {
            var body = view.BodyRenderer;
            body.sprite = sprite;
            var material = body.sharedMaterial;
            var normal = new Color(.7f, .8f, .9f);
            body.color = normal;
            var frame = new PerspectiveFrame(Vector3.back * 20, Quaternion.identity, 20, 1.7f, 540);
            var upright = body.transform.parent;
            view.ApplyProjection(frame);
            var rest = frame.Project(upright.position);
            Assert.IsTrue(view.BeginSkillImpact(Vector2.left, Color.green));
            Assert.AreEqual(3000, body.sharedMaterial.renderQueue);
            Assert.AreEqual(Color.white, body.color);
            Assert.IsFalse(view.BeginSkillImpact(Vector2.right, Color.red));
            view.AdvanceSkillImpact(0);
            view.AdvanceSkillImpact(.04f);
            view.UpdateView(Vector3.right);
            view.ApplyProjection(frame);
            Assert.That(frame.Project(upright.position).x, Is.EqualTo(rest.x - 5).Within(.01f));
            Assert.AreEqual(Vector3.right, view.transform.position);
            Assert.Greater(body.color.g, body.color.r);
            Assert.IsFalse(view.AdvanceSkillImpact(.14f));
            view.ApplyProjection(frame);
            Assert.AreSame(material, body.sharedMaterial);
            Assert.That(body.color.r, Is.EqualTo(normal.r).Within(.005f));
            Assert.Greater(frame.Project(upright.position).x, rest.x);
        }
        finally
        {
            Object.DestroyImmediate(view.gameObject);
            Object.DestroyImmediate(sprite);
        }
    }

    [TestCase(540, 2)]
    [TestCase(1080, 4)]
    [TestCase(1536, 6)]
    public void PerspectiveOffsetReturnsRequestedScreenPixels(int height, int expected)
    {
        var frame = new PerspectiveFrame(new Vector3(0, 8, -30), Quaternion.Euler(18, 0, 0), 20, 16f / 9f, height);
        var anchor = new Vector3(1, 1, 3);
        var pixels = ShakeMath.GetScreenPixels(1, 1, 2, 0, height);
        var difference = frame.Project(anchor + frame.PixelOffset(anchor, pixels)) - frame.Project(anchor);
        Assert.AreEqual(expected, difference.x, .5);
        Assert.AreEqual(expected, difference.y, .5);
    }
}
