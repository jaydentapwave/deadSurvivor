using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class SkillUseTests
{
    private TestRunContext c;
    private MemberCombatState state;
    [SetUp]
    public void Prepare()
    {
        c = new TestRunContext();
        c.SetupParty(new[] { "sword", "axe" });
        c.Travel.ResetForStage();
        state = c.CombatModel.MemberStateList[0];
    }
    [Test]
    public void QueuedSlotsRunInBagOrderBeforeBasicAndHitTogether()
    {
        var enemy = c.AddMonster(1, c.PartyModel.MemberList[0].Position + Vector2.right * 20, 200);
        c.UseSkill(0, 1);
        c.UseSkill(0);
        Assert.IsFalse(c.CombatService.TryUseSkill(0, 0, out var reason));
        Assert.AreEqual(SkillRejectReason.Queued, reason);
        Assert.AreEqual(0, state.SkillSlotList[0].SkillCooldown);
        c.CombatService.Step(0);
        CollectionAssert.AreEqual(new[] { "sword", "axe", "sword" }, state.PendingActionList.Select(a => a.Effect));
        Assert.AreEqual(200, enemy.Hp);
        Assert.IsFalse(c.CombatService.TryUseSkill(0, 0, out reason));
        Assert.AreEqual(SkillRejectReason.Cooling, reason);
        c.CombatService.Step(state.AttackMotion.HitSeconds);
        var hits = c.CombatFeedbackModel.MonsterHitList;
        Assert.AreEqual(3, hits.Count);
        Assert.AreEqual(22 * .8f * 1.8f, hits[0].Amount, .001f);
        Assert.AreEqual(35 * .8f * 1.5f, hits[1].Amount, .001f);
        Assert.AreEqual(14 * .8f, hits[2].Amount, .001f);
    }

    [Test]
    public void WithoutMotionSkillKillChangesNextBasicTarget()
    {
        typeof(CharacterData).GetField("motion", System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic).SetValue(c.CharacterRepository.Get("bruno"), null);
        var pos = c.PartyModel.MemberList[0].Position;
        var dead = c.AddMonster(1, pos + Vector2.right, 1);
        var other = c.AddMonster(2, pos + Vector2.left * 30, 100);
        c.UseSkill(0);
        c.CombatService.Step(0);
        Assert.IsFalse(dead.IsAlive);
        Assert.AreEqual(100 - 14 * .8f, other.Hp, .001);
    }

    [Test]
    public void EqualFixedStepsPreserveSkillAndTauntClocksAtBothSpeeds()
    {
        (float cd, float taunt) Clocks(int speed)
        {
            var ctx = new TestRunContext();
            ctx.RunService.StartRun(19, 0);
            var origin = ctx.PartyModel.MemberList[0].Position;
            var enemy = ctx.AddMonster(23, origin + Vector2.right * 160);
            ctx.UseSkill(0);
            ctx.RunModel.SetSpeedIndex(speed);
            for (int i = 0; i < (speed == 0 ? 30 : 15); i++)
                ctx.RunService.AdvanceFrame(1f / 30);
            var slot = ctx.CombatModel.MemberStateList[0].SkillSlotList[0];
            var result = (slot.SkillCooldown, enemy.TauntSeconds);
            Assert.Greater(result.TauntSeconds, 0);
            ctx.RunModel.SetPaused(true);
            ctx.RunService.AdvanceFrame(3);
            Assert.AreEqual(result, (slot.SkillCooldown, enemy.TauntSeconds));
            return result;
        }
        Assert.AreEqual(Clocks(0), Clocks(1));
    }

    [TestCase("down", SkillRejectReason.MemberDown)]
    [TestCase("paused", SkillRejectReason.Paused)]
    [TestCase("prep", SkillRejectReason.NotBattle)]
    [TestCase("travel", SkillRejectReason.Traveling)]
    public void RejectsUnavailableInput(string situation, SkillRejectReason expected)
    {
        if (situation == "down") c.PartyModel.MemberList[0].Hp = 0;
        if (situation == "paused") c.RunModel.SetPaused(true);
        if (situation == "prep") c.RunModel.SetPhase(RunPhase.Prep);
        if (situation == "travel") Assert.IsTrue(c.Travel.TryBeginTravel(c.Stage.zones[1].id));
        Assert.IsFalse(c.CombatService.TryUseSkill(0, 0, out var reason));
        Assert.AreEqual(expected, reason);
    }

    [TestCase("down")]
    [TestCase("travel")]
    [TestCase("wave-end")]
    [TestCase("reset")]
    public void TransitionCancelsPendingInput(string transition)
    {
        c.UseSkill(0);
        var slot = state.SkillSlotList[0];
        if (transition == "down") c.PartyModel.MemberList[0].Hp = 0;
        if (transition == "travel") c.Travel.TryBeginTravel(c.Stage.zones[1].id);
        if (transition == "wave-end") c.CombatService.ClearProjectiles();
        if (transition == "reset") c.CombatService.ResetRun();
        c.CombatService.Step(0);
        Assert.IsFalse(slot.IsSkillQueued);
        Assert.AreEqual(SkillRejectReason.Cancelled, slot.LastReject);
        Assert.AreEqual(0, c.CombatModel.GetFireCount("skill:sword"));
    }

    [Test]
    public void NoTargetKeepsCooldownAndWaveKeepsUnchangedSkills()
    {
        c.UseSkill(0, 1);
        c.CombatService.Step(0);
        Assert.AreEqual(SkillRejectReason.NoTarget, state.SkillSlotList[1].LastReject);
        Assert.AreEqual(0, state.SkillSlotList[1].SkillCooldown);
        c.UseSkill(0);
        c.CombatService.Step(0);
        c.CombatService.PrepareWave();
        Assert.AreEqual(8, state.SkillSlotList[0].SkillCooldown);
        c.CombatService.ReviveMember(0);
        Assert.AreEqual(0, state.SkillSlotList[0].SkillCooldown);
    }
}
