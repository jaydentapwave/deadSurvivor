using System.Linq;
using NUnit.Framework;
using UnityEngine;

public sealed class AutoBattleRuleTests
{
    private sealed class Reload : ISceneReloader { public bool TryReloadActiveScene() => true; }
    private readonly Reload reload = new();
    private TestRunContext c;
    private MemberCommand Pick(int index, MemberCommand previous = default) =>
        AutoBattleRule.Choose(index, previous, c.PartyModel, c.MonsterModel.MonsterList,
            c.MonsterModel.MonsterList, c.ProgressService.Lab.Rules, c.RunRules.UnitScale);

    [SetUp]
    public void Begin()
    {
        LabProfile.Switch(LabMode.Auto, "stage_1_1", reload);
        c = Start();
    }

    private static TestRunContext Start()
    {
        var context = new TestRunContext(files: new F15.ShopTestFiles());
        context.RunService.DepartWithChoices(101, 1);
        return context;
    }

    [TearDown]
    public void End()
    {
        LabProfile.Switch(LabMode.Main, null, reload);
        LabProfile.Returning = LabMode.Main;
        StageSelection.Clear();
    }

    [Test]
    public void FirstZoneWavesOpenOnBothSidesAndWalkInFromBelow()
    {
        var zone = c.TravelModel.CurrentZone.CurrentValue;
        float anchor = zone.Anchor / c.RunRules.UnitScale;
        float edge = c.Stage.laneZMin / c.RunRules.UnitScale;
        float dt = c.RunRules.SimStep;
        CollectionAssert.AreEqual(new[] { 3, 5, 9, 9, 10, 10 }, zone.waves.Select(w => w.enemies.Sum(e => e.count)));
        foreach (var wave in zone.waves)
        {
            c.MonsterService.BeginWave(wave, 1, zone, zone.entryInterval);
            c.SpawnWholeWave(wave);
            var monsters = c.MonsterModel.MonsterList;
            Assert.Greater(monsters[0].Position.x, anchor);
            Assert.Less(monsters[1].Position.x, anchor);
            var bottom = monsters[2];
            Assert.IsFalse(bottom.CanBeTargeted);
            float start = bottom.Position.y;
            c.MonsterService.TickMove(dt);
            Assert.Greater(bottom.Position.y, start);
            Assert.Less(bottom.Position.y, edge);
            int steps = Mathf.CeilToInt((edge - start) / (bottom.Data.Speed * dt));
            for (int i = 0; i < steps; i++) c.MonsterService.TickMove(dt);
            Assert.GreaterOrEqual(bottom.Position.y, edge);
            Assert.IsTrue(bottom.CanBeTargeted);
        }
    }

    [Test]
    public void ThreatHealthClusterAndLockedTargetDeath()
    {
        c.MonsterModel.Clear();
        var origin = c.PartyModel.MemberList[0].Position;
        var a = c.AddMonster(8, origin, 2);
        var b = c.AddMonster(9, origin, 3);
        var lone = c.AddMonster(1, origin + Vector2.right * (10 / c.RunRules.UnitScale), 1);
        a.AggroMember = b.AggroMember = 0;
        lone.AggroMember = 2;
        var bruno = Pick(0);
        Assert.AreEqual(lone.Id, bruno.TargetMonsterId);
        var lena = Pick(1);
        var mira = Pick(2);
        Assert.AreEqual(lone.Id, lena.TargetMonsterId);
        Assert.AreEqual(b.Id, mira.TargetMonsterId);
        a.Hp = .1f;
        b.Hp = .05f;
        lone.AggroMember = 0;
        a.AggroMember = 2;
        Assert.AreEqual(a.Id, Pick(0).TargetMonsterId);
        Assert.AreEqual(lone.Id, Pick(0, bruno).TargetMonsterId);
        Assert.AreEqual(lone.Id, Pick(1, lena).TargetMonsterId);
        Assert.AreEqual(b.Id, Pick(2, mira).TargetMonsterId);
        lone.Hp = b.Hp = 0;
        Assert.AreEqual(a.Id, Pick(0, bruno).TargetMonsterId);
        Assert.AreEqual(a.Id, Pick(1, lena).TargetMonsterId);
        Assert.AreEqual(a.Id, Pick(2, mira).TargetMonsterId);
    }

    [Test]
    public void TiesUseDistanceThenIdAndBoltFollowsSurvivor()
    {
        c.MonsterModel.Clear();
        var party = c.PartyModel.MemberList;
        var origin = party[1].Position;
        c.AddMonster(1, origin + Vector2.right);
        c.AddMonster(3, origin);
        c.AddMonster(2, origin);
        Assert.AreEqual(2, Pick(1).TargetMonsterId);
        Assert.AreEqual(0, Pick(3).TargetMember);
        party[0].Hp = 0;
        Assert.AreEqual(1, Pick(3).TargetMember);
        party[2].Hp *= .5f;
        Assert.AreEqual(CommandKind.Heal, Pick(3).Kind);
        Assert.AreEqual(2, Pick(3).TargetMember);
    }

    [Test]
    public void AutoAcquiresAtEightMetersAndIdleMemberJoinsActualAttackBeyondDetection()
    {
        c.MonsterModel.Clear();
        Assert.AreEqual(9f, c.ProgressService.Lab.Rules.autoCombatHalfWidthMeters);
        var zone = c.Command.FloorBounds;
        var enemy = c.AddMonster(1, zone.center + Vector2.right * (8f / c.RunRules.UnitScale));
        c.PartyModel.MemberList[1].Position = enemy.Position - Vector2.right * 100;
        c.PartyModel.MemberList[0].Hp = 0;
        c.Command.Step(.5f);
        Assert.AreEqual(enemy.Id, c.Commands[1].TargetMonsterId);
        enemy.Position = new Vector2(zone.xMax - 1, zone.center.y);
        c.CombatService.Step(0f);
        Assert.AreSame(enemy, c.CombatModel.MemberStateList[1].PendingActionList.Single().Target);
        var member = c.PartyModel.MemberList[0];
        member.Hp = member.MaxHp;
        c.Command.Step(.5f);
        Assert.AreEqual(enemy.Id, c.Commands[0].TargetMonsterId);
        Assert.AreEqual(enemy.Id, c.Commands[1].TargetMonsterId);
        Assert.AreNotEqual(CommandKind.Attack, c.Commands[3].Kind);
    }

    [Test]
    public void WholeBodyMustEnterToAcquireButLeavingDoesNotBreakLock()
    {
        c.MonsterModel.Clear();
        var zone = c.Command.FloorBounds;
        float anchor = c.TravelModel.CurrentZone.CurrentValue.Anchor / c.RunRules.UnitScale;
        float half = c.ProgressService.Lab.Rules.autoCombatHalfWidthMeters / c.RunRules.UnitScale;
        var slime = c.AddMonster(90, new Vector2(anchor + half, zone.center.y));
        var outside = slime.Position;
        var positions = c.PartyModel.MemberList.Select(m => m.Position).ToArray();
        c.Command.Step(c.ProgressService.Lab.Rules.autoDecisionSeconds);
        CollectionAssert.AreEqual(positions, c.PartyModel.MemberList.Select(m => m.Position));
        Assert.True(Enumerable.Range(0, positions.Length).All(i => c.Commands[i].Kind == CommandKind.None));
        slime.Position -= Vector2.right * slime.Data.Radius;
        var other = c.AddMonster(91, outside, 1);
        c.Command.Step(c.ProgressService.Lab.Rules.autoDecisionSeconds);
        Assert.AreEqual(slime.Id, c.Commands[1].TargetMonsterId);
        slime.Position = outside;
        c.Command.Step(c.ProgressService.Lab.Rules.autoDecisionSeconds);
        for (int i = 0; i < 3; i++)
        {
            Assert.AreEqual(slime.Id, c.Commands[i].TargetMonsterId);
        }
        other.Position = zone.center;
        c.Command.Step(c.ProgressService.Lab.Rules.autoDecisionSeconds);
        for (int i = 0; i < 3; i++)
        {
            Assert.AreEqual(slime.Id, c.Commands[i].TargetMonsterId);
        }
        slime.Hp = 0;
        c.Command.Step(c.ProgressService.Lab.Rules.autoDecisionSeconds);
        for (int i = 0; i < 3; i++)
        {
            Assert.AreEqual(other.Id, c.Commands[i].TargetMonsterId);
        }
    }

    [Test]
    public void OnlyStrandedRangedEnemyCanBePursuedOutsideTheCombatArea()
    {
        c.MonsterModel.Clear();
        var zone = c.Command.FloorBounds;
        // 9m 탐지선은 1구역 양 끝과 겹친다. 중심만 안쪽이고 몸 일부가 밖인 적으로 경계를 확인한다.
        var shooter = c.CreateMonster(11, "mushroom", new Vector2(zone.xMax - 1, zone.center.y));
        c.MonsterModel.Add(shooter);
        c.PartyModel.MemberList[0].Position = shooter.Position - Vector2.right * shooter.Data.Projectile.Range * .8f;
        var walker = c.AddMonster(12, shooter.Position);
        c.Command.Step(.5f);
        Assert.AreEqual(CommandKind.None, c.Commands[0].Kind);
        walker.Hp = 0;
        var before = c.PartyModel.MemberList[0].Position;
        c.Command.Step(.5f);
        Assert.AreEqual(shooter.Id, c.Commands[0].TargetMonsterId);
        Assert.Greater(c.PartyModel.MemberList[0].Position.x, before.x);
    }

    [Test]
    public void NoCommandsInTransitAndNoAutomaticWeaponSkills()
    {
        c.TravelModel.Begin(c.Stage.zones.Last());
        c.AddMonster(303, Vector2.zero);
        c.Command.Step(1);
        Assert.True(Enumerable.Range(0,4).All(i => c.Commands[i].Kind == CommandKind.None));
        c.TravelModel.Enter(c.Stage.zones.First());
        c.StepSeconds(4);
        Assert.IsEmpty(c.CombatModel.MemberStateList.SelectMany(m => m.SkillSlotList));
        Assert.True(c.CombatModel.MemberStateList.All(m => m.AutoWeapons.Count == 1));
        Assert.False(c.Command.TrySetCommand(0, new MemberCommand(CommandKind.Move)));
    }

    [Test]
    public void SameSeedAndAutomaticWeaponsProduceSameZoneResultAtBothSpeeds()
    {
        var fast = Start();
        fast.RunService.ToggleSpeed();
        var original = fast.MonsterModel.PlacementFrame;
        fast.MonsterModel.PlacementFrame = new PerspectiveFrame(original.Position, original.Rotation,
            original.FieldOfView, 4f / 3f, original.Height, original.Near, original.Far);
        foreach (var game in new[] { c, fast })
        {
            int frames = game == fast ? 30 : 60;
            for (int i = 0; i < frames; i++) game.RunService.AdvanceFrame(game.RunRules.SimStep);
            Assert.False(game.CombatService.TryUseSkill(0, 0, out _));
            for (int i = 0; i < 10000 && game.RunModel.Phase.CurrentValue == RunPhase.Battle; i++)
                game.RunService.AdvanceFrame(game.RunRules.SimStep);
            Assert.AreEqual(RunPhase.SkillChoice, game.RunModel.Phase.CurrentValue);
        }
        Assert.AreEqual(c.RunModel.TotalBattleSeconds.CurrentValue, fast.RunModel.TotalBattleSeconds.CurrentValue);
        Assert.AreEqual(c.RunModel.Kills.CurrentValue, fast.RunModel.Kills.CurrentValue);
        CollectionAssert.AreEqual(c.PartyModel.MemberList.Select(m => m.Hp), fast.PartyModel.MemberList.Select(m => m.Hp));
    }
}
