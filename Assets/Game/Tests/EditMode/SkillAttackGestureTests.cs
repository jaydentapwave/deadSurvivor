using NUnit.Framework;
using UnityEngine;
using UnityEditor;

public sealed class SkillAttackGestureTests
{
    [TestCase("bruno", "sword")]
    [TestCase("lena", "shortbow")]
    [TestCase("mira", "firestaff")]
    [TestCase("bolt", "relic")]
    public void LateSkillKeepsCurrentPoseAndLandsOnAuthoredImpact(string memberId, string itemId)
    {
        var resources = new ResourceService();
        using var art = new SeolhwaMotionLibrary(resources, memberId);
        var set = art.Motions(itemId);
        var motion = new MemberAttackMotion();
        var facing = new SpriteFacing(FacingDirection.Right, true);
        motion.Start(resources.LoadJson<CharacterData>("Data/Character/" + memberId).Motion, facing, 5f);
        motion.Advance(motion.HitSeconds - .03f);
        var before = set.Sample(false, 0f, motion);
        var id = motion.AttackId;
        motion.MarkSkill(itemId);
        var gesture = SkillAttackGesture.For(motion.SkillItemId);
        Assert.IsTrue(gesture.Enabled);
        Assert.AreSame(before, gesture.Sample(set, motion, out var angles));
        Assert.AreEqual(Vector2.zero, angles);
        Assert.IsTrue(motion.Advance(.03f));
        Assert.AreEqual(id, motion.AttackId);
        Assert.IsTrue(motion.Facing.IsFlipped);
        Assert.AreSame(set.Impact, gesture.Sample(set, motion, out angles));
        Assert.AreEqual(gesture.ImpactAngles, angles);
        motion.Advance((motion.Duration - motion.HitSeconds) * .1f);
        Assert.AreSame(set.Impact, gesture.Sample(set, motion, out angles));
        Assert.AreEqual(gesture.ImpactAngles, angles);
        motion.Stop();
        Assert.IsNull(motion.SkillItemId);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ImpactHoldsActorAndFadesTwoLayeredPosesOnTheRunningClock(bool flipped)
    {
        var resources = new ResourceService();
        using var art = new SeolhwaMotionLibrary(resources);
        var root = new GameObject("Skill actor");
        try
        {
            var view = root.AddComponent<MemberView>();
            var serialized = new SerializedObject(view);
            foreach (var name in new[] { "bodyRenderer", "flashRenderer" })
            {
                var child = new GameObject(name);
                child.transform.SetParent(root.transform, false);
                serialized.FindProperty(name).objectReferenceValue = child.AddComponent<SpriteRenderer>();
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var set = art.Motions("sword");
            var rest = set.Idle.Frames[0].Body;
            view.InitializeDirections(new[] { rest, rest, rest, rest, rest });
            view.InitializeLayers(set);
            view.SetHeldWeapon("sword", art.Weapon("sword"));
            var facing = new SpriteFacing(FacingDirection.Right, flipped);
            view.ApplyDQHit(new DQHitRecord(1, 1, facing));
            Assert.IsNull(root.transform.Find("Skill afterimage 1"));

            view.ApplyDQHit(new DQHitRecord(2, 2, facing, "sword"));
            var first = root.transform.Find("Skill afterimage 1");
            var second = root.transform.Find("Skill afterimage 2");
            Assert.IsTrue(first.gameObject.activeSelf && second.gameObject.activeSelf);
            Assert.AreSame(view.WeaponRenderer.sprite, first.GetComponent<MemberMotionLayers>().Weapon.sprite);
            Assert.AreNotSame(first.GetComponent<SpriteRenderer>().sprite, second.GetComponent<SpriteRenderer>().sprite);
            Assert.AreEqual(flipped, first.GetComponent<SpriteRenderer>().flipX);
            Assert.Greater((flipped ? -1f : 1f) * view.BodyOffset.x, .4f);
            Assert.AreEqual(Vector3.zero, root.transform.position);
            var fade = second.GetComponent<SpriteRenderer>();
            var alpha = fade.color.a;
            view.AdvanceDQClock(0f);
            view.ApplyAnimation(false, 0f, new MemberAttackMotion());
            Assert.AreEqual(alpha, fade.color.a);
            Assert.AreSame(set.Impact.Body, view.BodyRenderer.sprite);
            view.AdvanceDQClock(.04f);
            view.ApplyAnimation(false, 0f, new MemberAttackMotion());
            Assert.AreSame(set.Impact.Body, view.BodyRenderer.sprite);
            Assert.Less(fade.color.a, alpha);
            view.AdvanceDQClock(.02f);
            view.ApplyAnimation(false, 0f, new MemberAttackMotion());
            Assert.AreNotSame(set.Impact.Body, view.BodyRenderer.sprite);
            Assert.AreEqual(Vector3.zero, view.BodyOffset);
            view.AdvanceDQClock(.14f);
            Assert.IsFalse(first.gameObject.activeSelf || second.gameObject.activeSelf);
            view.ApplyDQHit(new DQHitRecord(3, 3, facing, "sword"));
            Assert.AreSame(second, root.transform.Find("Skill afterimage 2"));
            view.ResetDQVisualState();
            Assert.IsFalse(first.gameObject.activeSelf || second.gameObject.activeSelf);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void EveryLabWeaponHasItsOwnReleaseAndTheFirstReservationOwnsThePose()
    {
        var resources = new ResourceService();
        var releases = new System.Collections.Generic.HashSet<Vector2>();
        foreach (var id in new[] { "sword", "axe", "greatsword", "spear", "mace", "shortbow", "crossbow",
            "longbow", "repeater", "throwingknife", "firestaff", "wand", "meteorstaff", "starorb",
            "stormtome", "relic", "censer", "chalice", "harp", "lighthammer" })
        {
            var gesture = SkillAttackGesture.For(id);
            Assert.IsTrue(gesture.Enabled, id);
            Assert.IsTrue(releases.Add(gesture.ImpactAngles), id);
        }
        var motion = new MemberAttackMotion();
        var data = resources.LoadJson<CharacterData>("Data/Character/bruno").Motion;
        motion.Start(data, SpriteFacing.Front, 1f);
        motion.MarkSkill("sword");
        motion.MarkSkill("axe");
        Assert.AreEqual("sword", motion.SkillItemId);
        motion.Start(data, SpriteFacing.Front, 1f);
        Assert.IsNull(motion.SkillItemId);
    }
}
