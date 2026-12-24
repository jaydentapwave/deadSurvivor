using System;
using System.Linq;
using UnityEngine;

// EditMode 측정은 HUD 대신 명령·스킬 서비스를 호출한다. 실제 입력 경로는 Play 대조에서 확인한다.
public static class StageBalanceSimulation
{
    public static string Measure(string id, int seed)
    {
        return Simulate(id, seed, false, false);
    }

    private sealed class NoReload : ISceneReloader
    {
        public bool TryReloadActiveScene() => true;
    }

    // 시험판은 새 저장, 첫 카드, 구매 없이 비교한다. 명령 봇만 스킬을 사용한다.
    public static string MeasureLab(int seed, bool auto, bool detour)
    {
        if (Application.isPlaying || LabProfile.Active != LabMode.Main)
        {
            throw new InvalidOperationException("시험판이 닫힌 EditMode에서만 측정합니다");
        }
        var id = new LabCatalog(new ResourceService()).Rules.stageId;
        var random = UnityEngine.Random.state;
        var returning = LabProfile.Returning;
        var selection = (StageSelection.StageId, StageSelection.ShouldDepartOnLoad);
        var reload = new NoReload();
        try
        {
            LabProfile.Switch(auto ? LabMode.Auto : LabMode.Command, id, reload);
            return Simulate(id, seed, true, detour);
        }
        finally
        {
            LabProfile.Switch(LabMode.Main, null, reload);
            LabProfile.Returning = returning;
            StageSelection.Restore(selection);
            UnityEngine.Random.state = random;
        }
    }

    private static string Simulate(string id, int seed, bool lab, bool detour)
    {
        if (Application.isPlaying) throw new InvalidOperationException("EditMode에서 실행해야 합니다");
        var auto = LabProfile.Active == LabMode.Auto;
        var resources = new ResourceService();
        var stage = new StageRepository(resources).Get(id);
        var bag = new BagModel();
        var items = new ItemRepository(resources);
        var c = new TestRunContext(stage: stage, itemRepository: items, bagModel: bag,
            placementInfo: new BagPlacementInfo(bag, new GradeRepository(resources), items), files: new F15.ShopTestFiles());
        if (lab)
        {
            var fresh = c.Progress.Snapshot();
            fresh.passiveSeed = seed;
            if (c.ProgressService.Commit(fresh) != SaveResult.Saved)
            {
                throw new InvalidOperationException("시험판 측정용 진행 초기화 실패");
            }
        }
        else if (c.ProgressService.ApplyMeasureProgress(id) != SaveResult.Saved)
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

        c.RunService.DepartWithChoices(seed, 1);
        var active = new int[stage.zones.Length];
        var lastStart = new int[active.Length];
        var intervals = new int[active.Length];
        var intervalSteps = new int[active.Length];
        int travel = 0, gap = 0;
        int pendingSkill = -1;
        for (int frame = 0; frame < 100000 && c.RunModel.Phase.CurrentValue != RunPhase.Result; frame++)
        {
            Project();
            var run = c.RunService;
            if (c.RunModel.Phase.CurrentValue == RunPhase.SkillChoice)
            {
                run.ChooseLab(run.ChoosingHero.characterId, run.Choices.First().id, run.LabScreenVersion);
                continue;
            }
            if (c.RunModel.Phase.CurrentValue == RunPhase.Shop)
            {
                run.OpenStageMap();
            }
            if (c.RunModel.Phase.CurrentValue == RunPhase.Map)
            {
                var next = lab && !detour ? stage.zones.First(z => z.kind != "deadend" && c.Map.CanDepart(z.id)).id
                    : c.MapModel.Selected.CurrentValue;
                run.Depart(next);
            }
            if (c.TravelModel.IsTraveling)
            {
                ++travel;
            }
            else if (c.RunModel.IsWaveGap.CurrentValue)
            {
                ++gap;
            }
            else
            {
                int index = c.TravelModel.CurrentZone.CurrentValue.order - 1;
                if (c.MonsterModel.SpawnedCount == 0)
                {
                    if (c.RunModel.Wave.CurrentValue > 1)
                    {
                        intervalSteps[index] += frame - lastStart[index];
                        ++intervals[index];
                    }
                    lastStart[index] = frame;
                }
                ++active[index];
            }
            c.RunService.Step(c.RunRules.SimStep);
            if (auto)
            {
                continue;
            }
            if (c.RunModel.Phase.CurrentValue != RunPhase.Battle) continue;
            if (pendingSkill >= 0) c.CombatService.TryUseSkill(pendingSkill, 0, out _);
            pendingSkill = -1;
            if (!policy.IsDue(c.RunModel.TotalBattleSeconds.CurrentValue, c.TravelModel.IsTraveling)) continue;
            BalanceBotPolicy.GiveCommands(c.PartyModel, c.Commands, rules, c.CharacterRepository, Nearest, Issue);
            pendingSkill = BalanceBotPolicy.SkillMember(c.PartyModel, c.CombatModel, c.EquipmentStatService, c.Commands, c.MonsterModel);
        }
        if (c.RunModel.Phase.CurrentValue != RunPhase.Result) throw new InvalidOperationException($"측정 미완료 {id} {seed}");
        var members = c.PartyModel.MemberList;
        if (lab)
        {
            double dt = c.RunRules.SimStep;
            var zones = string.Join(",", active.Select(ticks => FormattableString.Invariant($"{ticks * dt:F3}")));
            var periods = string.Join(",", intervalSteps.Select((ticks, i) =>
                intervals[i] == 0 ? "-" : FormattableString.Invariant($"{ticks * dt / intervals[i]:F3}")));
            return FormattableString.Invariant($"stage={id} seed={seed} auto={auto} detour={detour} outcome={c.RunModel.Outcome.CurrentValue} combat={active.Sum()*dt:F3} travel={travel*dt:F3} gap={gap*dt:F3} battle={c.RunModel.TotalBattleSeconds.CurrentValue:F3} zones={zones} periods={periods} alive={c.PartyService.AliveCount} kills={c.RunModel.Kills.CurrentValue}");
        }
        return FormattableString.Invariant($"stage={id} seed={seed} outcome={c.RunModel.Outcome.CurrentValue} battleSeconds={c.RunModel.TotalBattleSeconds.CurrentValue:F3} aliveCount={c.PartyService.AliveCount} hpSum={members.Where(m => m.IsAlive).Sum(m => m.Hp):R} maxHpSum={members.Sum(m => m.MaxHp):R}");
    }
}
