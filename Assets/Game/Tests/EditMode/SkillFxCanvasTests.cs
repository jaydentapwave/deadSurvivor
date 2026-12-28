using NUnit.Framework;
using UnityEngine;

public class SkillFxCanvasTests
{
    [TestCase("bruno", 255, 164, 85)]
    [TestCase("lena", 151, 237, 108)]
    [TestCase("mira", 195, 145, 255)]
    [TestCase("bolt", 132, 255, 213)]
    public void CasterLightUsesMemberPaletteAndActualWindup(string member, int red, int green, int blue)
    {
        using var canvas = new SkillFxCanvas(Resources.Load<Material>("Art/H1/H1Sprite"));
        var frame = new PerspectiveFrame(Vector3.back * 10, Quaternion.identity, 20, 16f / 9f, 540);
        var cue = new SkillCue { Kind = SkillCueKind.Cast, Member = new PartyMember(member, 10, 0, Vector2.zero),
            Age = .05f, Duration = .22f };
        var root = GameObject.Find("Skill effects");
        var mesh = root.GetComponent<MeshFilter>().sharedMesh;
        var renderer = root.GetComponent<MeshRenderer>();

        canvas.Begin(frame);
        SkillCasterFx.Draw(canvas, cue, Vector2.zero, Vector2.left, .3f);
        canvas.End();
        Assert.IsTrue(renderer.enabled);
        var color = mesh.colors32[0];
        Assert.AreEqual(red, (int)color.r);
        Assert.AreEqual(green, (int)color.g);
        Assert.AreEqual(blue, (int)color.b);

        cue.Duration = .055f;
        canvas.Begin(frame);
        SkillCasterFx.Draw(canvas, cue, Vector2.zero, Vector2.left, .3f);
        canvas.End();
        Assert.IsFalse(renderer.enabled);

        cue.Kind = SkillCueKind.Release;
        canvas.Begin(frame);
        SkillCasterFx.Draw(canvas, cue, Vector2.zero, Vector2.left, .3f);
        canvas.End();
        Assert.IsTrue(renderer.enabled);
        cue.Age = .26f;
        canvas.Begin(frame);
        SkillCasterFx.Draw(canvas, cue, Vector2.zero, Vector2.left, .3f);
        canvas.End();
        Assert.IsFalse(renderer.enabled);
    }

    [TestCase(540)]
    [TestCase(1080)]
    public void WeaponAndPassiveShareTheProjectedFootAndClearBetweenFrames(int height)
    {
        var material = Resources.Load<Material>("Art/H1/H1Sprite");
        Assert.IsNotNull(material);
        using var canvas = new SkillFxCanvas(material);
        var frame = new PerspectiveFrame(new Vector3(5, 10, -12), Quaternion.Euler(15, 18, 0),
            20, 16f / 9f, height);
        var foot = frame.Position + frame.Forward * 26 + frame.Right * 3 - frame.Up;
        canvas.Begin(frame);
        var center = canvas.Project(foot);
        canvas.Glow(center, .1f, Color.cyan);
        var to = center + Vector2.right;
        var release = new SkillCue { Kind = SkillCueKind.Release, Id = "sword", HalfAngle = 50, Age = .1f, Duration = .42f };
        SkillWeaponFx.Draw(canvas, release, center, to, 1f, 1.5f);
        var passive = new SkillCue { Kind = SkillCueKind.Passive, Id = "markPrey", Age = .1f, Duration = 2f };
        SkillPassiveFx.Draw(canvas, passive, center, to, 0);
        canvas.End();

        var root = GameObject.Find("Skill effects");
        var renderer = root.GetComponent<MeshRenderer>();
        var mesh = root.GetComponent<MeshFilter>().sharedMesh;
        Assert.IsTrue(renderer.enabled);
        Assert.AreSame(material, renderer.sharedMaterial);
        Assert.That(renderer.sortingOrder, Is.InRange(51, 54));
        Assert.Greater(mesh.vertexCount, 30);
        Assert.AreEqual(0, mesh.colors32[1].a);
        var screen = (Vector2)frame.Project(root.transform.TransformPoint(mesh.vertices[0]));
        Assert.Less(Vector2.Distance(screen, frame.Project(foot)), .01f);
        var rim = (Vector2)frame.Project(root.transform.TransformPoint(mesh.vertices[1]));
        Assert.AreEqual(10f * height / 540f, Vector2.Distance(screen, rim), .01f);

        canvas.Begin(frame);
        canvas.End();
        Assert.IsFalse(renderer.enabled);
        Assert.AreSame(mesh, root.GetComponent<MeshFilter>().sharedMesh);
    }
}

internal sealed class LootWeaponVisualTests : ClasslessFixture
{
    [Test]
    public void EquippedWandHasAVisibleBasicShotWithoutChangingSkillOrBow()
    {
        var shot = new ProjectileState(1, Vector2.zero, Vector2.right, 1, 1, 5, 0, false, 0, Vector2.zero, "wand");
        var bow = new ProjectileState(2, Vector2.zero, Vector2.right, 1, 1, 5, 0, false, 0, Vector2.zero, "shortbow");
        Assert.IsNull(shot.SkillId);
        Assert.IsNull(CombatWorldPresenter.ProjectileVisual(bow));
        var visual = CombatWorldPresenter.ProjectileVisual(shot);
        Assert.AreEqual("wand", visual);
        using var canvas = new SkillFxCanvas(Resources.Load<Material>("Art/H1/H1Sprite"));
        canvas.Begin(new PerspectiveFrame(Vector3.back * 10, Quaternion.identity, 20, 16f / 9f, 540));
        SkillWeaponFx.Projectile(canvas, shot, visual, Vector2.zero, Vector2.right);
        canvas.End();
        Assert.Greater(GameObject.Find("Skill effects").GetComponent<MeshFilter>().sharedMesh.vertexCount, 0);
    }
}
