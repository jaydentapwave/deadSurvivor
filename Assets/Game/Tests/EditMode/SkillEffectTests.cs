using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class SkillEffectTests
{
    [TestCase("sword")]
    [TestCase("axe")]
    [TestCase("shortbow")]
    [TestCase("crossbow")]
    [TestCase("firestaff")]
    [TestCase("wand")]
    [TestCase("relic")]
    [TestCase("censer")]
    public void RealWeaponUsesItsConfiguredEffect(string id)
    {
        var c = new TestRunContext(disableBasicAttack: true);
        int i = c.SetupPartyByRole(id);
        var member = c.PartyModel.MemberList[i];
        var state = c.CombatModel.MemberStateList[i];
        var primary = c.AddMonster(1, member.Position + Vector2.right * 40, 500);
        var secondOffset = id == "wand" ? 75 : -50;
        var behind = c.AddMonster(2, member.Position + Vector2.right * secondOffset, 500);
        for (int m = 3; m <= 6; m++) c.AddMonster(m, member.Position + Vector2.right * (m * 65), 500);
        if (id == "relic")
        {
            var party = c.PartyModel.MemberList;
            party[0].Hp = 1;
            party[1].Hp -= 60;
            c.Command.TrySetCommand(i, new MemberCommand(CommandKind.Heal, ally: 1));
        }
        c.UseSkill(i);
        c.CombatService.Step(0);
        if (id == "censer")
        {
            Assert.AreEqual(SkillRejectReason.NoTarget, state.SkillSlotList[0].LastReject);
            c.PartyModel.MemberList[0].Hp = 1;
            member.Hp -= 50;
            c.UseSkill(i);
            c.CombatService.Step(0);
        }
        Assert.AreEqual(1, c.CombatModel.GetFireCount("skill:" + id));
        float hit = state.AttackMotion.HitSeconds;
        c.CombatService.Step(hit - .001f);
        c.CombatService.Step(.001f);
        switch (id)
        {
            case "sword":
                Assert.AreEqual(500 - 22 * .8f * 1.8f, primary.Hp, .001);
                Assert.AreEqual(3, behind.TauntSeconds);
                break;
            case "axe":
                Assert.AreEqual(500 - 35 * .8f * 1.5f, behind.Hp, .001);
                Assert.AreEqual(3, behind.TauntSeconds);
                break;
            case "shortbow":
                Assert.AreEqual(3, c.CombatModel.ProjectileList.Count);
                break;
            case "crossbow":
                var shot = c.CombatModel.ProjectileList.Single();
                Assert.AreEqual(3, shot.Pierce);
                Assert.AreEqual(c.ItemRepository.Get(id).Range * c.CombatRules.RangeUnit * 1.3f, shot.Range, .001);
                break;
            case "firestaff":
                Assert.AreEqual(c.CombatRules.ExplosionRadius * 1.6f, c.CombatModel.ProjectileList.Single().ExplosionRadius, .001);
                break;
            case "wand":
                Assert.AreEqual(6, c.CombatFeedbackModel.MonsterHitList.Count);
                break;
            case "relic":
                Assert.AreEqual(1, c.PartyModel.MemberList[0].Hp);
                Assert.AreEqual(c.PartyModel.MemberList[1].MaxHp - 60 + 48, c.PartyModel.MemberList[1].Hp);
                break;
            case "censer":
                Assert.AreEqual(19, c.PartyModel.MemberList[0].Hp);
                Assert.AreEqual(member.MaxHp - 50 + 18, member.Hp);
                break;
        }
    }

    [Test]
    public void GradeAndHasteApplyWhenCommandedTargetIsOutOfRange()
    {
        var placement = new FakePlacementInfo();
        placement.SetGrade(0, 0, 1.4f);
        var c = new TestRunContext(placementInfo: placement, disableBasicAttack: true);
        c.SetupParty(new[] { "sword", "ring" });
        var member = c.PartyModel.MemberList[0];
        var far = c.AddMonster(1, member.Position + Vector2.right * 500);
        var near = c.AddMonster(2, member.Position + Vector2.left * 20, 100);
        c.Command.TrySetCommand(0, new MemberCommand(CommandKind.Attack, monsterId: far.Id, version: far.PlacementVersion));
        c.UseSkill(0);
        c.CombatService.Step(0);
        var state = c.CombatModel.MemberStateList[0];
        Assert.AreSame(near, state.PendingActionList[0].Target);
        Assert.AreEqual(8f / (1 + state.SkillSlotList[0].Stats.Haste), state.SkillSlotList[0].SkillCooldown);
        c.CombatService.Step(state.AttackMotion.HitSeconds);
        Assert.AreEqual(100 - 22f * .8f * 1.8f * 1.4f, near.Hp, .001);
    }
}

public class SkillRecordTests
{
    [Test]
    public void TauntRecordsPreviousLockAndDistanceOnlyForTheSkill()
    {
        var c = new TestRunContext();
        c.SetupParty(new[] { "sword" });
        var origin = c.PartyModel.MemberList[0].Position;
        Monster At(int id, float meters) => c.AddMonster(id, origin + Vector2.right * (meters / c.RunRules.UnitScale));
        At(1, .5f); At(2, 1.5f); var locked = At(3, 2.5f); var far = At(4, 3.5f);
        c.MonsterService.Taunt(locked, 0, 2);
        c.UseSkill(0);
        c.StepCombat(10, c.RunRules.SimStep);
        var state = c.CombatModel.MemberStateList[0];
        CollectionAssert.AreEqual(new[] { 1 }, state.LastSkillHit);
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, state.LastSkillTaunt.Select(t => t.Id));
        CollectionAssert.AreEqual(new[] { false, false, true }, state.LastSkillTaunt.Select(t => t.WasLockedToSource));
        Assert.AreEqual(1.5f, state.LastSkillTaunt[1].Distance, .001);
        Assert.AreEqual(-1, far.AggroMember);
        var snapshot = state.LastSkillTaunt.ToArray();
        c.StepCombat(60, c.RunRules.SimStep);
        CollectionAssert.AreEqual(snapshot, state.LastSkillTaunt);
    }
}
