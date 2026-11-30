using NUnit.Framework;
using UnityEngine;

public class BasicAttackTests
{
    private TestRunContext c;
    private PartyMember first;
    private MemberCombatState state;
    [SetUp]
    public void Prepare()
    {
        c = new TestRunContext();
        c.SetupParty(new string[0], new string[0]);
        c.Travel.ResetForStage();
        first = c.PartyModel.MemberList[0];
        state = c.CombatModel.MemberStateList[0];
    }

    [TestCase(105f, 1)]
    [TestCase(105.01f, 0)]
    public void CommandUsesClosedRangeAndIgnoresCloserEnemy(float distance, int count)
    {
        c.AddMonster(2, first.Position);
        var enemy = c.AddMonster(1, first.Position + Vector2.right * distance);
        c.Command.TrySetCommand(0, new MemberCommand(CommandKind.Attack, monsterId: enemy.Id, version: enemy.PlacementVersion));
        c.CombatService.Step(0);
        Assert.AreEqual(count, state.PendingActionList.Count);
        if (count > 0) Assert.AreSame(enemy, state.PendingActionList[0].Target);
    }

    [TestCase(false, 2)]
    [TestCase(true, 1)]
    public void CounterAndGuardUseMonstersActualTarget(bool guard, int expected)
    {
        c.AddMonster(1, first.Position + Vector2.right * 10).AggroMember = 1;
        c.AddMonster(2, first.Position + Vector2.right * 40).AggroMember = 0;
        if (guard) c.Command.TrySetCommand(0, new MemberCommand(CommandKind.Guard, ally: 1));
        c.CombatService.Step(0);
        Assert.AreEqual(expected, state.PendingActionList[0].Target.Id);
    }

    [TestCase(0)]
    [TestCase(1)]
    public void NewMonsterApproachStartsCounterBeforeContact(int i)
    {
        c.RunService.StartRun(37, 0);
        var member = c.PartyModel.MemberList[i];
        foreach (var other in c.PartyModel.MemberList) if (other != member) other.Hp = 0;
        var enemy = c.AddMonster(42, member.Position + Vector2.right * 400);
        Assert.AreEqual(-1, enemy.AggroMember);
        for (int step = 0; step < 900 && c.CombatModel.GetFireCount("basic:" + member.CharacterId) == 0; step++)
        {
            Assert.AreEqual(member.MaxHp, member.Hp);
            c.RunService.AdvanceFrame(c.RunRules.SimStep);
        }
        Assert.AreEqual(1, c.CombatModel.GetFireCount("basic:" + member.CharacterId));
    }

    [TestCase(0f, 1f)]
    [TestCase(.5f, .6666667f)]
    public void HasteScalesInterval(float haste, float expected)
    {
        Assert.AreEqual(expected, BasicAttackMath.Period(c.CharacterRepository.Get("bruno").BasicAttack,
            new CombatStats { Haste = haste }), .00001);
    }

    [Test]
    public void ArrivalStepSuppressesOnlyTheMovingStep()
    {
        c.RunService.StartRun(1, 0);
        first = c.PartyModel.MemberList[0];
        var dest = first.Position + Vector2.right;
        c.AddMonster(22, dest).AggroMember = 0;
        c.Command.TrySetCommand(0, new MemberCommand(CommandKind.Move, dest));
        c.RunService.AdvanceFrame(c.RunRules.SimStep);
        Assert.AreEqual(dest, first.Position);
        Assert.IsTrue(c.Commands.HasMovedThisStep[0]);
        Assert.AreEqual(0, c.CombatModel.GetFireCount("basic:bruno"));
        c.RunService.AdvanceFrame(c.RunRules.SimStep);
        Assert.AreEqual(1, c.CombatModel.GetFireCount("basic:bruno"));
        float cooldown = c.CombatModel.MemberStateList[0].BasicAttackCooldown;
        c.RunModel.SetPaused(true);
        c.RunService.AdvanceFrame(5);
        Assert.AreEqual(cooldown, c.CombatModel.MemberStateList[0].BasicAttackCooldown);
    }
}
