using NUnit.Framework;
using UnityEngine;

public class CommandServiceTests
{
    private TestRunContext c;
    private PartyMember Member(int i) => c.PartyModel.MemberList[i];
    [SetUp] public void Start()
    {
        c = new TestRunContext();
        c.RunService.StartRun(1,0);
    }

    [Test]
    public void OverwriteAndHoldDestination()
    {
        var origin = Member(0).Position;
        c.Command.TrySetCommand(0,new MemberCommand(CommandKind.Guard, ally:1));
        c.Command.TrySetCommand(0,new MemberCommand(CommandKind.Move,origin + Vector2.right));
        c.Command.Step(1);
        c.Command.Step(1);
        Assert.AreEqual(origin + Vector2.right, Member(0).Position);
        Assert.AreEqual(CommandKind.Move,c.Commands[0].Kind);
    }

    [TestCase("dead")] [TestCase("removed")] [TestCase("waiting")] [TestCase("recycled")]
    public void TargetGone(string change)
    {
        var target = c.AddMonster(42,Member(0).Position);
        c.Command.TrySetCommand(0,new MemberCommand(CommandKind.Attack,monsterId:42,version:target.PlacementVersion));
        if (change == "waiting") target.IsWaitingForEncounter = true;
        else if (change == "recycled") target.PlacementVersion++;
        else { target.Hp = 0; if (change == "removed") c.MonsterModel.RemoveDead(); }
        c.Command.Step(c.RunRules.SimStep);
        Assert.AreEqual(CommandKind.None,c.Commands[0].Kind);
        Assert.AreEqual(CommandEndReason.TargetGone,c.Commands[0].EndReason);
    }

    [TestCase(CommandKind.Heal)] [TestCase(CommandKind.Guard)]
    public void AllyAndSelectedDeath(CommandKind kind)
    {
        var origin = Member(1).Position;
        c.Command.Select(1);
        c.Command.TrySetCommand(1,new MemberCommand(CommandKind.Move,origin + Vector2.up));
        c.Command.TrySetCommand(3,new MemberCommand(kind,ally:1));
        Member(1).Hp = 0;
        c.Command.Step(1);
        Assert.AreEqual(-1,c.Commands.SelectedMember.CurrentValue);
        Assert.AreEqual(CommandEndReason.MemberDown,c.Commands[1].EndReason);
        Assert.AreEqual(CommandEndReason.AllyDown,c.Commands[3].EndReason);
        Assert.AreEqual(origin, Member(1).Position);
    }

    [Test]
    public void LastStepDeathThenReviveDoesNotRestoreCommand()
    {
        c.Command.Select(1);
        var target = c.CreateMonster(81,"slime",Member(1).Position);
        c.MonsterModel.Add(target);
        Member(1).Hp = .01f;
        c.Command.TrySetCommand(1,new MemberCommand(CommandKind.Attack,monsterId:81,version:target.PlacementVersion));
        c.Command.TrySetCommand(3,new MemberCommand(CommandKind.Heal,ally:1));
        c.RunModel.SetRemainingSeconds(c.RunRules.SimStep);
        c.RunService.Step(c.RunRules.SimStep);
        Assert.AreEqual(RunPhase.Prep,c.RunModel.Phase.CurrentValue);
        Assert.IsTrue(c.ReviveService.Revive(1));
        c.RunService.NextWave();
        c.RunService.Step(c.RunRules.SimStep);
        Assert.AreEqual(-1,c.Commands.SelectedMember.CurrentValue);
        Assert.AreEqual(CommandKind.None,c.Commands[1].Kind);
        Assert.AreEqual(CommandEndReason.MemberDown,c.Commands[1].EndReason);
        Assert.AreEqual(CommandKind.None,c.Commands[3].Kind);
        Assert.AreEqual(CommandEndReason.AllyDown,c.Commands[3].EndReason);
    }

    [Test]
    public void TravelHasSolePositionOwnership()
    {
        var zone = c.Stage.zones[1];
        c.Command.TrySetCommand(0,new MemberCommand(CommandKind.Move,Member(0).Position + Vector2.right * 100));
        c.Command.Step(1);
        Assert.IsTrue(c.Travel.TryBeginTravel(zone.id));
        Assert.IsFalse(c.Command.TrySetCommand(0,new MemberCommand(CommandKind.Guard,ally:1)));
        int steps=0;
        while(c.TravelModel.IsTraveling && ++steps < 1000)
        {
            var before = Member(0).Position;
            c.Command.Step(c.RunRules.SimStep);
            Assert.AreEqual(before,Member(0).Position);
            c.Travel.Step(c.RunRules.SimStep);
        }
        for(int i=0;i<c.PartyModel.MemberList.Count;i++)
        {
            Assert.AreEqual(CommandEndReason.Travel,c.Commands[i].EndReason);
            Assert.AreEqual(c.Travel.Spot(zone,i),Member(i).Position);
        }
    }

    [Test]
    public void ReturnAndNewRunResetSelectionAndCommands()
    {
        c.Command.Select(0);
        c.Command.TrySetCommand(0,new MemberCommand(CommandKind.Move,Member(0).Position));
        c.RunModel.SetPhase(RunPhase.Result);
        c.RunService.ReturnToLobby();
        Assert.AreEqual(-1,c.Commands.SelectedMember.CurrentValue);
        Assert.AreEqual(CommandEndReason.Reset,c.Commands[0].EndReason);
        c.RunService.StartRun(2,0);
        Assert.AreEqual(CommandKind.None,c.Commands[0].Kind);
        Assert.AreEqual(-1,c.Commands.SelectedMember.CurrentValue);
    }

    [TestCase(30)] [TestCase(60)] [TestCase(144)]
    public void AdvanceFrameArrivesOnSameFixedStep(int fps)
    {
        var destination = Member(0).Position + Vector2.right * (1.95f / c.RunRules.UnitScale);
        c.Command.TrySetCommand(0,new MemberCommand(CommandKind.Move,destination));
        int frame=0;
        while(!Member(0).Position.Equals(destination) && ++frame <= fps)
            c.RunService.AdvanceFrame(1f/fps);
        Assert.AreEqual(destination,Member(0).Position);
        Assert.AreEqual(20,Mathf.RoundToInt(c.RunModel.TotalBattleSeconds.CurrentValue / c.RunRules.SimStep));
    }

    [Test]
    public void ChaseMovingEnemyAcrossFrameRates()
    {
        Vector2? firstPosition = null;
        int? firstSteps = null;
        foreach (int fps in new[] {30, 60, 144})
        {
            var run = new TestRunContext();
            run.RunService.StartRun(7, 0);
            var member = run.PartyModel.MemberList[0];
            var initialEnemy = member.Position + Vector2.right * (5f / run.RunRules.UnitScale);
            var monster = run.AddMonster(70, initialEnemy);
            run.Command.TrySetCommand(0, new MemberCommand(CommandKind.Attack, monsterId:70, version:monster.PlacementVersion));
            int frames = 0;
            while (!run.Command.IsEngaged(0) && frames++ < fps * 5) run.RunService.AdvanceFrame(1f / fps);
            Assert.IsTrue(run.Command.IsEngaged(0));
            Assert.AreNotEqual(initialEnemy, monster.Position);
            int steps = Mathf.RoundToInt(run.RunModel.TotalBattleSeconds.CurrentValue / run.RunRules.SimStep);
            firstPosition ??= member.Position;
            firstSteps ??= steps;
            Assert.AreEqual(firstPosition.Value,member.Position);
            Assert.AreEqual(firstSteps.Value,steps);
        }
    }

    [TestCase(1f, 0f)] [TestCase(1.1f, .1f)] [TestCase(12f,5f)]
    public void StopAndZoneBoundary(float target,float expected)
    {
        var pos = CommandMoveMath.StepToward(Vector2.zero,Vector2.right*target,1,20,new Rect(0,0,5,5));
        Assert.AreEqual(expected,pos.x,.00001f);
    }

    [Test]
    public void GuardFollowsToDataRadius()
    {
        c.Command.TrySetCommand(0,new MemberCommand(CommandKind.Guard,ally:1));
        c.Command.Step(10);
        Assert.AreEqual(1.5f,Vector2.Distance(Member(0).Position,Member(1).Position)*c.RunRules.UnitScale,.0001f);
    }
}
