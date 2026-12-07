using NUnit.Framework;
using UnityEngine;

public class AggroTests
{
    [Test]
    public void DamageLocksExpiresAndFallsBackAfterDeath()
    {
        var c = new TestRunContext();
        c.SetupParty(new string[0], new string[0]);
        var party = c.PartyModel.MemberList;
        var m = c.AddMonster(1, party[1].Position + Vector2.up * 10);
        Assert.AreSame(party[1], MonsterTargetRule.Pick(m, c.PartyModel));
        c.MonsterService.ApplyDamage(m, 1, 0, false);
        Assert.AreSame(party[0], MonsterTargetRule.Pick(m, c.PartyModel));
        c.MonsterService.ApplyDamage(m, 1, 1, true);
        c.MonsterService.ApplyDamage(m, 1, 0, false);
        Assert.AreEqual(1, m.AggroMember);
        c.MonsterBehaviorService.Tick(3);
        Assert.AreEqual(0, m.TauntSeconds);
        c.MonsterService.ApplyDamage(m, 1, 0, false);
        Assert.AreEqual(0, m.AggroMember);
        c.MonsterService.Taunt(m, 0, 3);
        party[0].Hp = 0;
        c.MonsterBehaviorService.Tick(0);
        Assert.AreEqual(-1, m.AggroMember);
        Assert.AreEqual(0, m.TauntSeconds);
        Assert.AreSame(party[1], MonsterTargetRule.Pick(m, c.PartyModel));
    }

    [Test]
    public void InvalidHitsNeverChangeAggroAndTauntCanOverrideLock()
    {
        var c = new TestRunContext();
        c.SetupParty(new string[0], new string[0]);
        var enemy = c.AddMonster(1, Vector2.zero);
        c.MonsterService.ApplyDamage(enemy, 0, 0, true);
        Assert.AreEqual(-1, enemy.AggroMember);
        c.MonsterService.ApplyDamage(enemy, 1, 0, true);
        c.MonsterService.ApplyDamage(enemy, 1, -1, false);
        Assert.AreEqual(0, enemy.AggroMember);
        c.MonsterService.ApplyDamage(enemy, 1, 1, true);
        Assert.AreEqual(1, enemy.AggroMember);
        enemy.Hp = 0;
        c.MonsterService.ApplyDamage(enemy, 10, 0, true);
        Assert.AreEqual(1, enemy.AggroMember);
    }

    [TestCase("shortbow")]
    [TestCase("firestaff")]
    [TestCase("wand")]
    public void RangedHitAttributesOwner(string id)
    {
        var c = new TestRunContext(disableBasicAttack: true);
        int i = c.SetupPartyByRole(id);
        var m = c.AddMonster(1, c.PartyModel.MemberList[i].Position + Vector2.right * 100);
        c.UseSkill(i);
        c.StepCombat(60, c.RunRules.SimStep);
        Assert.AreEqual(i, m.AggroMember);
    }

    [Test]
    public void ChargeGroupUsesEachMonstersAggro()
    {
        var c = new TestRunContext();
        c.SetupParty(new string[0], new string[0]);
        var party = c.PartyModel.MemberList;
        var leader = c.CreateMonster(1, "boar", party[0].Position + Vector2.left * 200);
        var follower = c.CreateMonster(2, "boar", leader.Position + Vector2.up * 10);
        c.MonsterModel.Add(leader); c.MonsterModel.Add(follower);
        c.MonsterService.Taunt(follower, 1, 3);
        new ChargeBehavior(c.MonsterModel, c.PartyModel, c.PartyService).Tick(leader, party[0], c.RunRules.SimStep);
        Assert.AreEqual((party[1].Position - follower.Position).normalized, follower.DashDirection);
    }
}

public class MonsterTargetRuleTests
{
    [TestCase(-1, false, 1)]
    [TestCase(0, false, 0)]
    [TestCase(0, true, 1)]
    public void PicksLivingAggressorOrNearestLivingMember(int aggressor, bool down, int expected)
    {
        var context = new TestRunContext();
        context.SetupParty(new string[0], new string[0]);
        var party = context.PartyModel.MemberList;
        party[0].Position = Vector2.zero;
        party[1].Position = Vector2.right * 100;
        var monster = context.AddMonster(1, party[1].Position);
        monster.AggroMember = aggressor;
        if (down) party[0].Hp = 0;
        Assert.AreSame(party[expected], MonsterTargetRule.Pick(monster, context.PartyModel));
    }
}
