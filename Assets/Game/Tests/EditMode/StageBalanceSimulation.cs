using System;
using System.Linq;
using UnityEngine;

// EditMode 측정은 HUD 대신 명령·스킬 서비스를 호출한다. 실제 입력 경로는 Play 대조에서 확인한다.
public static class StageBalanceSimulation
{
    public static string Measure(string id, int seed)
    {
        if (Application.isPlaying) throw new InvalidOperationException("EditMode에서 실행해야 합니다");
        var resources = new ResourceService();
        var stage = new StageRepository(resources).Get(id);
        var bag = new BagModel();
        var items = new ItemRepository(resources);
        var c = new TestRunContext(stage: stage, itemRepository: items, bagModel: bag,
            placementInfo: new BagPlacementInfo(bag, new GradeRepository(resources), items), files: new F15.ShopTestFiles());
        if (c.ProgressService.ApplyMeasureProgress(id) != SaveResult.Saved)
            throw new InvalidOperationException("측정용 진행 초기화 실패");
        var rules = resources.LoadJson<CommandRulesData>("Data/Command/command_rules");
        var heights = resources.LoadJson<FieldHeightData>(stage.heightFile);
        var terrain = TerrainHeightGrid.FromMillimetres(heights.cell, heights.originX, heights.originZ, heights.width, heights.depth, heights.heightsMm);
        var visual = MeadowHillMath.Build(terrain, resources.LoadJson<FieldLayoutData>(stage.layoutFile));
        var policy = new BalanceBotPolicy(0);
        const float aspect = 1920f / 1080;
        var view = c.ViewRules;
        var rotation = TiltedViewMath.UprightRotation(view.TiltDegrees);
        float distance = SideCameraMath.Distance(view.Distance, view.FitWidthMeters, aspect);
        float shift = SideCameraMath.ScreenShift(view.TiltDegrees, distance, TiltedCameraRig.FocusHeight, view.FocusScreenY);
        void Project()
        {
            float x = SideCameraMath.FocusX(c.TravelModel.AnchorX.CurrentValue, stage.xMin, stage.xMax, distance * SideCameraMath.TanHalfFov * aspect);
            var focus = new Vector3(x, TerrainHeightMath.Sample(terrain, x, stage.LaneCenterZ), stage.LaneCenterZ);
            var camera = focus + Vector3.up * TiltedCameraRig.FocusHeight + rotation * (Vector3.up * shift - Vector3.forward * distance);
            var frame = new PerspectiveFrame(camera, rotation, 20, aspect, 1080, view.NearClip, view.FarClip);
            view.SetProjection(frame, c.RunRules.UnitScale, terrain, visual);
            c.MonsterService.SetPlacementProjection(frame, focus, terrain, c.RunRules.UnitScale);
        }

        int Nearest(int i)
        {
            var screen = new Rect(0, 0, 1920, 1080);
            foreach (var enemy in BalanceBotPolicy.Enemies(c.PartyModel.MemberList[i], c.MonsterModel.MonsterList))
            {
                var world = IsoProjection.FloorToWorld(enemy.Position, c.RunRules.UnitScale, visual);
                if (screen.Contains(view.Frame.Project(world))) return enemy.Id;
            }
            return -1;
        }

        void Issue(int member, int ally, int enemy)
        {
            var command = ally >= 0 ? new MemberCommand(CommandKind.Heal, ally: ally)
                : new MemberCommand(CommandKind.Attack, monsterId: enemy,
                    version: c.MonsterModel.MonsterList.First(m => m.Id == enemy).PlacementVersion);
            c.Command.TrySetCommand(member, command);
        }

        c.RunService.StartRun(seed, 1);
        int pendingSkill = -1;
        for (int frame = 0; frame < 100000 && c.RunModel.Phase.CurrentValue != RunPhase.Result; frame++)
        {
            Project();
            if (c.RunModel.Phase.CurrentValue == RunPhase.Map) c.RunService.Depart(c.MapModel.Selected.CurrentValue);
            c.RunService.Step(c.RunRules.SimStep);
            if (c.RunModel.Phase.CurrentValue != RunPhase.Battle) continue;
            if (pendingSkill >= 0) c.CombatService.TryUseSkill(pendingSkill, 0, out _);
            pendingSkill = -1;
            if (!policy.IsDue(c.RunModel.TotalBattleSeconds.CurrentValue, c.TravelModel.IsTraveling)) continue;
            BalanceBotPolicy.GiveCommands(c.PartyModel, c.Commands, rules, c.CharacterRepository, Nearest, Issue);
            pendingSkill = BalanceBotPolicy.SkillMember(c.PartyModel, c.CombatModel, c.EquipmentStatService, c.Commands, c.MonsterModel);
        }
        if (c.RunModel.Phase.CurrentValue != RunPhase.Result) throw new InvalidOperationException($"측정 미완료 {id} {seed}");
        var members = c.PartyModel.MemberList;
        return FormattableString.Invariant($"stage={id} seed={seed} outcome={c.RunModel.Outcome.CurrentValue} battleSeconds={c.RunModel.TotalBattleSeconds.CurrentValue:F3} aliveCount={c.PartyService.AliveCount} hpSum={members.Where(m => m.IsAlive).Sum(m => m.Hp):R} maxHpSum={members.Sum(m => m.MaxHp):R}");
    }
}
