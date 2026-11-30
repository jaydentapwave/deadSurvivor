using NUnit.Framework;
using UnityEngine;

public class DownedMemberTests
{
    [Test]
    public void DownedMemberSlotsDoNotTick()
    {
        var context = Create(new[] { "t_sword" });
        var member = context.PartyModel.MemberList[0];
        context.AddMonster(1, member.Position + new Vector2(30f, 0f));
        var slot = context.CombatModel.MemberStateList[0].SlotList[0];
        slot.SkillCooldown = 0.5f;
        member.Hp = 0f;

        context.StepCombat(30, context.RunRules.SimStep);

        Assert.AreEqual(0.5f, slot.SkillCooldown);
        Assert.AreEqual(0, context.CombatModel.GetFireCount("t_sword"));
    }

    [Test]
    public void DownedMemberIsNotHealedNorShareProviderNorReceiver()
    {
        // 0: 성물(단일 회복), 1: 성전(나눔 제공자), 2: 쓰러짐, 3: 부적(나눔)
        var context = Create(new[] { "t_relic" }, new[] { "t_scripture" }, new string[0], new[] { "t_amulet" });
        var members = context.PartyModel.MemberList;
        members[2].Hp = 0f;

        context.StepCombat(100, context.RunRules.SimStep);

        Assert.AreEqual(0f, members[2].Hp);
        Assert.AreEqual(-1, context.CombatModel.MemberStateList[2].ShareProvider, "downed receiver");
        Assert.AreEqual(0, context.CombatModel.GetFireCount("t_relic"), "no hurt living member");

        members[1].Hp = 0f;
        context.CombatService.Step(context.RunRules.SimStep);
        Assert.AreEqual(3, context.CombatModel.MemberStateList[0].ShareProvider, "downed provider replaced");
    }

    [Test]
    public void CanChangeEquipmentOnlyWhenAlive()
    {
        var context = Create(new[] { "t_sword" }, new[] { "t_bow" });
        context.PartyModel.MemberList[1].Hp = 0f;

        Assert.IsTrue(context.PartyService.CanChangeEquipment(0));
        Assert.IsFalse(context.PartyService.CanChangeEquipment(1));
    }

    private static TestRunContext Create(params string[][] itemIdsPerMember)
    {
        var context = new TestRunContext(CombatTestItems.CreateRepository(), disableBasicAttack: true);
        context.SetupParty(itemIdsPerMember);
        return context;
    }
}
