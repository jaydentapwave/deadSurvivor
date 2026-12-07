using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class SkillSlotTests
{
    [Test]
    public void ClassWeaponsKeepBagOrderAndNeverFireOnTheirOwn()
    {
        var c = new TestRunContext(CombatTestItems.CreateRepository());
        c.SetupParty(new[] { "sword", "shortbow", "t_ring", "axe", "t_sword" });
        c.AddMonster(1, c.PartyModel.MemberList[0].Position + Vector2.right * 20);
        c.StepCombat(900, 1f / 30);
        var state = c.CombatModel.MemberStateList[0];
        CollectionAssert.AreEqual(new[] { "sword", "axe" }, state.SkillSlotList.Select(s => s.Item.Id));
        Assert.Greater(state.Stats.Haste, 0);
        foreach (var item in state.EquippedItemIdList)
            Assert.AreEqual(0, c.CombatModel.GetFireCount("skill:" + item));
    }

    [Test]
    public void OtherRoleWeaponKeepsItsPulse()
    {
        var item = CombatTestItems.Action("pulse_bow", "projectile", 10, 1, 5, "pulse", 5, 3, 100, "궁수");
        var c = new TestRunContext(CombatTestItems.CreateRepository(item), disableBasicAttack: true);
        c.SetupParty(new[] { item.Id });
        var enemy = c.AddMonster(1, c.PartyModel.MemberList[0].Position, 100);
        c.StepCombat(2, 1);
        Assert.AreEqual(95, enemy.Hp);
        c.StepCombat(2, 1);
        Assert.AreEqual(90, enemy.Hp);
        Assert.AreEqual(0, c.CombatModel.MemberStateList[0].SkillSlotList.Count);
        Assert.AreEqual(0, enemy.AggroMember);
    }
}
