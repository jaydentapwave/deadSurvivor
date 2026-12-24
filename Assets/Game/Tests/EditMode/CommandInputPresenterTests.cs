using NUnit.Framework;
using UnityEngine;

public class CommandInputPresenterTests
{
    private TestRunContext c;
    private CommandInputPresenter presenter;
    private GameObject root;
    private TerrainHeightGrid judgment, visual;
    private float Scale => c.RunRules.UnitScale;

    [SetUp] public void Setup()
    {
        c = new TestRunContext();
        c.RunService.StartRun(1,0);
        root = new GameObject("hud",typeof(RectTransform),typeof(UI_BattleHudView));
        foreach(var name in new[]{"TopBar","BottomPanel"})
        {
            var r = (RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            r.SetParent(root.transform);
            r.position = new Vector3(-10000,-10000);
        }
        judgment = TerrainHeightGrid.FromMillimetres(100,-40,-40,2,2,new[]{500,500,500,500});
        visual = TerrainHeightGrid.FromMillimetres(100,-40,-40,2,2,new[]{1500,1500,1500,1500});
        var rotation = Quaternion.Euler(32,0,0);
        var center = new Vector3(c.Stage.zones[0].Anchor,0,0);
        var frame = new PerspectiveFrame(center - rotation * Vector3.forward * 19,rotation,38,16f/9,1080);
        c.ViewRules.SetProjection(frame,Scale,judgment,visual);
        presenter = new CommandInputPresenter(c.Command,c.Commands,c.ResourceService.LoadJson<CommandRulesData>("Data/Command/command_rules"),
            c.PartyModel,c.MonsterModel,c.CharacterRepository,c.ViewRules,new JudgmentTerrain(judgment),null,null,root.GetComponent<UI_BattleHudView>(), c.RunService);
    }

    [TearDown] public void TearDown() => Object.DestroyImmediate(root);
    [Test] public void GroundUsesJudgmentGrid()
    {
        var floor = new Vector2(9,-3)/Scale;
        var px = presenter.GroundScreenPoint(floor);
        var frame = c.ViewRules.Frame;
        var uv = new Vector2(px.x/(frame.Height*frame.Aspect),px.y/frame.Height);
        Assert.IsTrue(PerspectiveViewMath.TryTerrain(frame,uv,visual,out var wrong));
        Assert.AreEqual(CommandPreview.Move,presenter.Resolve(0,presenter.MemberCapsule(0).Center,px,true,out var command,out _));
        Assert.Less((command.DestinationFloor-floor).magnitude*Scale,.01f);
        Assert.Greater(Vector2.Distance(new Vector2(wrong.x,wrong.z),floor*Scale),.5f);
    }

    [Test] public void FailedRayCancels()
    {
        Assert.AreEqual(CommandPreview.Cancel,presenter.Resolve(0,Vector2.zero,new Vector2(900,10000),true,out _,out _));
    }

    [Test] public void DownedMemberExcludedFromPick()
    {
        var pos = presenter.MemberCapsule(1).Center;
        c.PartyModel.MemberList[1].Hp = 0;
        presenter.OnPointerDown(2,pos);
        Assert.AreNotEqual(1,c.Commands.SelectedMember.CurrentValue);
    }

    [Test] public void LineEndMatchesRingAtTargetFoot()
    {
        var from = presenter.MemberCapsule(0).Center;
        var monster = c.AddMonster(22,new Vector2(20,1)/Scale);
        var body = presenter.MonsterCapsule(monster);
        Assert.AreEqual(CommandPreview.Attack,presenter.Resolve(0,from,body.Center,false,out _,out var end));
        Assert.AreEqual(body.Foot,end);
        body = presenter.MemberCapsule(1);
        Assert.AreEqual(CommandPreview.Guard,presenter.Resolve(0,from,body.Center,false,out _,out end));
        Assert.AreEqual(body.Foot,end);
        var ground = presenter.GroundScreenPoint(new Vector2(8,-4)/Scale);
        Assert.AreEqual(CommandPreview.Move,presenter.Resolve(0,from,ground,false,out var move,out end));
        Assert.AreEqual(presenter.GroundScreenPoint(move.DestinationFloor),end);
        Assert.AreEqual(CommandPreview.Tap,presenter.Resolve(0,from,from,false,out _,out end));
        Assert.AreEqual(from,end);
    }
}
