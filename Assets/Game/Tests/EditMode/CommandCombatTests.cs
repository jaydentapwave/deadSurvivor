using NUnit.Framework;
using UnityEngine;

public class CommandCombatTests
{
    private TestRunContext c;
    private const string Sword = "test_blade", Heal = "test_heal";
    private void Prepare(params string[][] equipment)
    {
        c = new TestRunContext(disableBasicAttack: true);
        for (int i = 0; i < equipment.Length; i++)
        {
            if (equipment[i].Length == 0) continue;
            string mode = equipment[i][0] == Heal ? "heal" : "melee";
            string effect = mode == "heal" ? "relic" : "sword";
            var character = c.CharacterRepository.CharacterDataList[i];
            JsonUtility.FromJsonOverwrite("{\"basicAttack\":{\"mode\":\"" + mode +
                "\",\"power\":10,\"range\":3,\"interval\":5,\"effect\":\"" + effect + "\"}}", character);
            equipment[i] = System.Array.Empty<string>();
        }
        c.SetupParty(equipment);
        c.Travel.ResetForStage();
        c.RunModel.SetPhase(RunPhase.Battle);
        foreach(var member in c.PartyModel.MemberList) member.Position = c.PartyModel.Center;
    }
    private Monster Enemy(int id,float x,float hp=100) =>
        c.AddMonster(id,c.PartyModel.Center + Vector2.right*x,hp);
    private void Attack(int i,Monster m) =>
        Assert.IsTrue(c.Command.TrySetCommand(i,new MemberCommand(CommandKind.Attack,monsterId:m.Id,version:m.PlacementVersion)));

    [Test] public void AttackIgnoresCloserEnemy()
    {
        Prepare(new[]{Sword});
        var close = Enemy(1,-10);
        var target = Enemy(2,50);
        Attack(0,target);
        c.StepCombat(30,c.RunRules.SimStep);
        Assert.Less(target.Hp,100);
        Assert.AreEqual(100,close.Hp);
    }

    [Test] public void OutOfRangeWaitsUntilEntry()
    {
        Prepare(new[]{Sword});
        Enemy(1,-10);
        var target = Enemy(2,500);
        Attack(0,target);
        c.StepCombat(1,c.RunRules.SimStep);
        var slot = c.CombatModel.MemberStateList[0];
        Assert.Less(slot.BasicAttackCooldown,0);
        target.Position = c.PartyModel.Center;
        c.StepCombat(1,c.RunRules.SimStep);
        Assert.AreEqual(1,c.CombatModel.GetFireCount("basic:bruno"));
    }

    [Test] public void SameStepLossDefersSecondMemberUntilNextStep()
    {
        Prepare(new[]{Sword},new[]{Sword});
        var target = Enemy(1,30,1);
        var other = Enemy(2,-20);
        other.AggroMember = 1;
        Attack(0,target);
        Attack(1,target);
        var slot = c.CombatModel.MemberStateList[1];
        slot.BasicAttackCooldown = 10;
        c.StepCombat(1,c.RunRules.SimStep);
        // 한 번의 전투 걸음에 앞 대원이 예고한 타격과 뒤 대원의 발동 시점이 겹치게 한다.
        slot.BasicAttackCooldown = 0;
        c.CombatService.Step(1f);
        Assert.IsFalse(target.IsAlive);
        Assert.Less(slot.BasicAttackCooldown,0);
        Assert.AreEqual(1,c.CombatModel.GetFireCount("basic:bruno"));
        Assert.AreEqual(100,other.Hp);
        c.Command.Step(c.RunRules.SimStep);
        c.StepCombat(1,c.RunRules.SimStep);
        Assert.AreEqual(CommandKind.None,c.Commands[1].Kind);
        Assert.AreSame(other,c.CombatModel.MemberStateList[1].PendingActionList[0].Target);
    }

    [TestCase(false)] [TestCase(true)]
    public void HealOnlyDesignatedInjuredAlly(bool full)
    {
        Prepare(new[]{Heal},new string[0],new string[0]);
        var party = c.PartyModel.MemberList;
        party[2].Hp = 1;
        if (!full) party[1].Hp -= 20;
        float before = party[1].Hp;
        c.Command.TrySetCommand(0,new MemberCommand(CommandKind.Heal,ally:1));
        c.StepCombat(30,c.RunRules.SimStep);
        Assert.AreEqual(full ? 0 : 1,c.CombatModel.GetFireCount("basic:bruno"));
        Assert.AreEqual(1,party[2].Hp);
        if (!full) Assert.Greater(party[1].Hp,before);
    }
}
