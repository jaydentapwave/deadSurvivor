using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class SkillCueTests
{
    [Test]
    public void SwordTauntsBothSidesButOnlyStrikesInFront()
    {
        var run = new TestRunContext(disableBasicAttack: true);
        int owner = run.SetupPartyByRole("sword");
        var member = run.PartyModel.MemberList[owner];
        var front = run.AddMonster(1, member.Position + 15f * Vector2.right, 1000f);
        var back = run.AddMonster(2, member.Position - 25f * Vector2.right, 1000f);
        run.UseSkill(owner);
        run.CombatService.Step(0);
        var cues = run.CombatModel.SkillCues;
        Assert.AreEqual(SkillCueKind.Cast, cues.Single().Kind);
        run.CombatService.Step(cues[0].Duration);
        Assert.AreEqual(0, cues.Count(cue => cue.Kind == SkillCueKind.Cast));
        Assert.AreEqual(front, cues.Single(cue => cue.Kind == SkillCueKind.Impact).Target);
        CollectionAssert.AreEquivalent(new[] { front, back }, cues.Where(cue => cue.Kind == SkillCueKind.Taunt).Select(cue => cue.Target));
        Assert.Less(front.Hp, back.Hp);
        var hit = run.CombatFeedbackModel.MonsterHitList.Single();
        Assert.AreEqual(front.Id, hit.MonsterId);
        Assert.AreEqual("sword", hit.SkillId);
        Assert.AreEqual(member.CharacterId, hit.CharacterId);
        Assert.AreEqual(Vector2.right, hit.Direction);
        run.CombatService.PrepareWave();
        Assert.IsEmpty(cues);
    }

    [TestCase("shortbow", 3)]
    [TestCase("firestaff", 1)]
    public void RangedReleasePrecedesActualImpact(string weapon, int shots)
    {
        var run = new TestRunContext(disableBasicAttack: true);
        int owner = run.SetupPartyByRole(weapon);
        var member = run.PartyModel.MemberList[owner];
        var target = run.AddMonster(1, member.Position + Vector2.right * 180f, 1000f);
        run.UseSkill(owner);
        run.CombatService.Step(0);
        var cues = run.CombatModel.SkillCues;
        var cast = cues.Single();
        Assert.AreSame(run.CombatModel.MemberStateList[owner].SkillSlotList[0], cast.Slot);
        var duration = cast.Duration;
        run.CombatService.Step(duration - .001f);
        run.CombatService.Step(.001f);
        Assert.AreEqual(shots, cues.Single(cue => cue.Kind == SkillCueKind.Release).Index);
        Assert.AreEqual(shots, run.CombatModel.ProjectileList.Count);
        Assert.IsFalse(cues.Any(cue => cue.Kind == SkillCueKind.Impact));
        for (int i = 0; i < 45 && !cues.Any(cue => cue.Kind == SkillCueKind.Impact); i++)
            run.CombatService.Step(1f / 60f);
        var impact = cues.First(cue => cue.Kind == SkillCueKind.Impact);
        Assert.AreEqual(weapon, impact.Id);
        Assert.AreSame(member, impact.Member);
        Assert.IsTrue(run.CombatFeedbackModel.MonsterHitList.Any(hit => hit.SkillId == weapon &&
            hit.CharacterId == member.CharacterId && hit.MonsterId == target.Id && hit.Direction.sqrMagnitude > .99f));
        if (weapon == "firestaff")
        {
            Assert.AreEqual(1, cues.Count(cue => cue.Kind == SkillCueKind.Impact));
            Assert.Greater(impact.Radius, 0);
            Assert.Less(Vector2.Distance(impact.To, target.Position), impact.Radius);
        }
        else Assert.AreSame(target, impact.Target);
    }

    [Test]
    public void HealRecordsOnlyRestoredHpOnRecipient()
    {
        var run = new TestRunContext(disableBasicAttack: true);
        int owner = run.SetupPartyByRole("relic");
        var recipient = run.PartyModel.MemberList[owner];
        recipient.Hp = recipient.MaxHp - 1;
        run.UseSkill(owner);
        run.CombatService.Step(0);
        run.CombatService.Step(run.CombatModel.SkillCues.Single().Duration);
        var heal = run.CombatModel.SkillCues.Single(cue => cue.Kind == SkillCueKind.Heal);
        Assert.AreSame(recipient, heal.Member);
        Assert.AreEqual(1 - 1 / recipient.MaxHp, heal.HealthBefore, .00001f);
        Assert.AreEqual(1, heal.HealthAfter);
        run.PartyService.Heal(recipient, 999);
        var restored = run.CombatFeedbackModel.HealList.Single();
        Assert.AreEqual(1f, restored.Amount);
        Assert.AreEqual(owner, restored.MemberIndex);
    }

    [Test]
    public void WandBasicAttackFiresAProjectileWithoutSkillLinks()
    {
        var run = new TestRunContext();
        int owner = run.SetupPartyByRole("wand");
        run.Travel.ResetForStage();
        var member = run.PartyModel.MemberList[owner];
        var enemy = run.AddMonster(1, member.Position + Vector2.right * 90f, 1000);
        run.Command.TrySetCommand(owner, new MemberCommand(CommandKind.Attack, monsterId: enemy.Id,
            version: enemy.PlacementVersion));
        run.CombatService.Step(0);
        var motion = run.CombatModel.MemberStateList[owner].AttackMotion;
        Assert.IsTrue(motion.IsPreparing);
        run.CombatService.Step(motion.HitSeconds - .001f);
        run.CombatService.Step(.001f);
        Assert.IsTrue(run.CombatModel.ProjectileList.Any(p => p.OwnerMember == owner && p.SkillId == null));
        Assert.IsFalse(run.CombatModel.SkillCues.Any(cue => cue.Kind == SkillCueKind.Chain));
    }

    [Test]
    public void DownedCasterDropsPersistentManaSurgeDisplay()
    {
        var run = new TestRunContext(disableBasicAttack: true);
        int owner = run.SetupPartyByRole("wand");
        var mira = run.PartyModel.MemberList[owner];
        run.CombatModel.Cue(SkillCueKind.Passive, "manaSurge", mira.Position, mira.Position,
            index: 2, member: mira, duration: float.MaxValue);
        mira.Hp = 0;
        run.CombatService.Step(0);
        Assert.IsEmpty(run.CombatModel.SkillCues);
    }

    [Test]
    public void LightningFollowsTheActualSequenceOfTargets()
    {
        var run = new TestRunContext(disableBasicAttack: true);
        int owner = run.SetupPartyByRole("wand");
        var member = run.PartyModel.MemberList[owner];
        var first = run.AddMonster(1, member.Position + Vector2.right * 20f, 1000);
        var second = run.AddMonster(2, first.Position + Vector2.right * 50f, 1000);
        run.UseSkill(owner);
        run.CombatService.Step(0);
        run.CombatService.Step(run.CombatModel.SkillCues.Single().Duration);
        var links = run.CombatModel.SkillCues.Where(cue => cue.Kind == SkillCueKind.Chain).ToArray();
        CollectionAssert.AreEqual(new[] { 0, 1 }, links.Select(cue => cue.Index));
        Assert.AreEqual(first.Position, links[0].To);
        Assert.AreEqual(links[0].To, links[1].From);
        Assert.AreSame(second, links[1].Target);
        CollectionAssert.AreEqual(new[] { first.Id, second.Id },
            run.CombatFeedbackModel.MonsterHitList.Where(hit => hit.SkillId == "wand").Select(hit => hit.MonsterId));
    }
}
