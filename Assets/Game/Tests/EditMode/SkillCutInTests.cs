using NUnit.Framework;
using UnityEngine;

public class SkillCutInTests
{
    private static SkillCue Cast(string member, float grade)
    {
        return new SkillCue
        {
            Kind = SkillCueKind.Cast, Member = new PartyMember(member, 10, 0, Vector2.zero),
            Slot = new BattleItemSlot(null) { GradeMultiplier = grade }, Duration = .3f
        };
    }

    [TestCase("bruno")]
    [TestCase("lena")]
    [TestCase("mira")]
    [TestCase("bolt")]
    public void RareCastSlowsWindupAndSharesRepeatDelayAcrossMembers(string id)
    {
        var state = new SkillCutIn();
        Assert.IsFalse(state.TryBegin(Cast(id, 1.4f), 2));
        Assert.IsTrue(state.TryBegin(Cast(id, 2), 2));
        Assert.That(state.Advance(.1f, true), Is.EqualTo(.032f).Within(.00001f));
        Assert.AreEqual(.1f, state.Advance(.1f, false));
        state.Advance(1f, false);
        Assert.IsNull(state.Cast);
        Assert.IsFalse(state.TryBegin(Cast("bolt", 3), 2));
        state.Advance(12f, false);
        Assert.IsTrue(state.TryBegin(Cast("bolt", 3), 2));
    }

    [Test]
    public void FrameCrossingEndOfSlowWindowPreservesRemainderAndCancellationRestoresTime()
    {
        using var run = new RunModel();
        var state = run.SkillCutIn;
        var cast = Cast("mira", 2);
        state.TryBegin(cast, 2);
        Assert.That(state.Advance(.4f, true), Is.EqualTo(.24f * .32f + .16f).Within(.00001f));
        cast.Member.Hp = 0;
        Assert.AreEqual(.05f, state.Advance(.05f, true));
        Assert.IsNull(state.Cast);
        run.SetPhase(RunPhase.Result);
        Assert.IsTrue(state.TryBegin(Cast("lena", 2), 2));
        run.SetPhase(RunPhase.Prep);
        Assert.IsNull(state.Cast);
        Assert.AreEqual(1f, state.FrameScale);
    }
}
