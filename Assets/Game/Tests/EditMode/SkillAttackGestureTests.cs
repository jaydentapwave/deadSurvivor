using NUnit.Framework;
using UnityEngine;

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
