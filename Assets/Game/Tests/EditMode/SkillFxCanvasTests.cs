using NUnit.Framework;
using UnityEngine;

public class SkillFxCanvasTests
{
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
