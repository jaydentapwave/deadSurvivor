using System.Collections.Generic;
using UnityEngine;
using VContainer;
using VContainer.Unity;

// Main.unity의 모든 등록과 장면 소유 컨테이너의 종료 수명(기획서 A절).
public class GameSceneLifetimeScope : LifetimeScope
{
    // Unity quit precedes native view destruction. Base OnDestroy is too late for
    // some child/UI destruction orders; the existing idempotent owner cleanup
    // also removes VContainer's player-loop entries before their next tick.
    private void OnApplicationQuit() => DisposeCore();

    private const string RunRulesPath = "Data/Run/run_rules";
    private const string GroundPathPath = "Data/Field/ground_path";
    private const string PlaceholderCombatPath = "Data/Run/placeholder_combat";

    [SerializeField] private MemberView[] memberViews;
    // 투사체·고리 그림의 부모(F3)
    [SerializeField] private Transform combatEffectRoot;
    [SerializeField] private EnemyShotView enemyShotPrefab;
    [SerializeField] private Transform enemyShotParent;
    // 피해 숫자·몬스터 HP 막대 프리팹과 풀 부모(F6)
    [SerializeField] private DamageNumberView damageNumberPrefab;
    [SerializeField] private Transform damageNumberParent;
    [SerializeField] private MonsterHpBarView monsterHpBarPrefab;
    [SerializeField] private Transform monsterHpBarParent;

    [SerializeField] private UI_SquadView squadView;

    protected override void Configure(IContainerBuilder builder)
    {
        // Core
        builder.Register<ResourceService>(Lifetime.Scoped);
        builder.Register<PoolManager>(Lifetime.Scoped);
        builder.Register<EventBus>(Lifetime.Scoped);
        builder.Register<PlaceholderSpriteFactory>(Lifetime.Scoped);
        builder.Register<SpriteAtlasService>(Lifetime.Scoped);

        // 데이터
        builder.Register(resolver => resolver.Resolve<ResourceService>().LoadJson<CombatEffectData>("Data/Combat/combat_effects"), Lifetime.Scoped);
        builder.Register(resolver => resolver.Resolve<ResourceService>().LoadJson<RunRulesData>(RunRulesPath), Lifetime.Scoped);
        builder.Register(resolver => resolver.Resolve<ResourceService>().LoadJson<GroundPathData>(GroundPathPath), Lifetime.Scoped);
        builder.Register<StageRepository>(Lifetime.Scoped);
        builder.Register<RegionRepository>(Lifetime.Scoped);
        builder.Register(r => r.Resolve<StageRepository>().Get(
StageSelection.ResolveStageId(r.Resolve<RunRulesData>().StageId)), Lifetime.Scoped);
        builder.Register(r => r.Resolve<RegionRepository>().Get(r.Resolve<StageData>().region), Lifetime.Scoped);
        builder.Register(r => r.Resolve<ResourceService>().LoadJson<FieldLayoutData>(r.Resolve<StageData>().layoutFile), Lifetime.Scoped);
        builder.Register(r => new JudgmentTerrain(CreateTerrainGrid(r.Resolve<ResourceService>()
            .LoadJson<FieldHeightData>(r.Resolve<StageData>().heightFile))), Lifetime.Scoped);
        builder.Register(resolver => MeadowHillMath.Build(resolver.Resolve<JudgmentTerrain>().Grid, resolver.Resolve<FieldLayoutData>()), Lifetime.Scoped);
        builder.Register(resolver => resolver.Resolve<ResourceService>().LoadJson<PlaceholderCombatData>(PlaceholderCombatPath),
            Lifetime.Scoped);
        builder.Register<CharacterRepository>(Lifetime.Scoped);
        builder.Register<ItemRepository>(Lifetime.Scoped);
        builder.Register<CombatRulesRepository>(Lifetime.Scoped);
        builder.Register<MonsterRepository>(Lifetime.Scoped);
        builder.Register<GradeRepository>(Lifetime.Scoped);
        builder.Register<BagRulesRepository>(Lifetime.Scoped);
        builder.Register<FeedbackRulesRepository>(Lifetime.Scoped);
        builder.Register(resolver => resolver.Resolve<FeedbackRulesRepository>().Rules.Haptic, Lifetime.Scoped);

        builder.Register(r => r.Resolve<ResourceService>().LoadJson<CommandRulesData>("Data/Command/command_rules"), Lifetime.Scoped);
        builder.Register<CommandModel>(Lifetime.Scoped);
        builder.Register<CommandService>(Lifetime.Scoped);

        builder.Register<ProgressModel>(Lifetime.Scoped);
        builder.Register<ISaveFileSystem, SaveFileSystem>(Lifetime.Scoped);
        builder.Register(r => new SaveService(r.Resolve<ISaveFileSystem>(), LabProfile.Directory(SaveService.DefaultDirectory(), LabProfile.Active, LabProfile.Rules)), Lifetime.Scoped);
        builder.Register<HeroLevelRepository>(Lifetime.Scoped);
        builder.Register(r => r.Resolve<HeroLevelRepository>().Rules, Lifetime.Scoped);
        builder.Register<ShopRulesRepository>(Lifetime.Scoped);
        builder.Register(r => r.Resolve<ShopRulesRepository>().Get(r.Resolve<StageData>().shopTable), Lifetime.Scoped);
        builder.Register<ProgressService>(Lifetime.Scoped);
        builder.RegisterComponentInHierarchy<UI_ShopView>();
        builder.Register<ShopModel>(Lifetime.Scoped);
        builder.Register<ShopService>(Lifetime.Scoped);
        builder.RegisterBuildCallback(r => r.Resolve<ProgressService>().Load());

        // 모델
        builder.Register(r => r.Resolve<ResourceService>().LoadJson<ViewRulesData>("Data/View/view_rules"), Lifetime.Scoped);
        builder.Register<RunModel>(Lifetime.Scoped);
        builder.Register<RunSettingsModel>(Lifetime.Scoped);
        builder.Register<PartyModel>(Lifetime.Scoped);
        builder.Register<MonsterModel>(Lifetime.Scoped);
        builder.Register<CombatModel>(Lifetime.Scoped);
        builder.Register<BagModel>(Lifetime.Scoped);
        builder.Register<CombatFeedbackModel>(Lifetime.Scoped);

        // 서비스
        builder.Register<ZoneMapService>(Lifetime.Scoped);
        builder.RegisterComponent(squadView);
        builder.Register<SquadModel>(Lifetime.Scoped);
        builder.Register<SquadService>(Lifetime.Scoped);
        builder.RegisterEntryPoint<SquadPresenter>(Lifetime.Scoped).AsSelf();
        builder.Register<StageMapModel>(Lifetime.Scoped);
        builder.Register<StageMapService>(Lifetime.Scoped);
        builder.Register<ISceneReloader, SceneReloader>(Lifetime.Scoped);
        builder.RegisterComponentInHierarchy<UI_StageMapView>();
        builder.RegisterEntryPoint<StageMapPresenter>(Lifetime.Scoped).AsSelf();
        builder.RegisterEntryPoint<StageDepartStarter>(Lifetime.Scoped);
        builder.Register<ZoneMapModel>(Lifetime.Scoped);
        builder.Register<BossPatternService>(Lifetime.Scoped);
        builder.RegisterComponentInHierarchy<UI_ZoneMapView>();
        builder.RegisterEntryPoint<ZoneMapPresenter>(Lifetime.Scoped).AsSelf();
        builder.Register<ZoneTravelService>(Lifetime.Scoped);
        builder.Register<ZoneTravelModel>(Lifetime.Scoped);
        builder.Register<RunService>(Lifetime.Scoped);
        builder.RegisterBuildCallback(r => r.Resolve<RunService>().LabReloader = r.Resolve<ISceneReloader>());
        builder.Register<PartyService>(Lifetime.Scoped);
        builder.Register<IItemPlacementInfo, BagPlacementInfo>(Lifetime.Scoped);
        builder.Register<EquipmentStatService>(Lifetime.Scoped);
        builder.Register<LabPassiveCombatRules>(Lifetime.Scoped);
        builder.Register<CombatService>(Lifetime.Scoped);
        builder.Register<MonsterService>(Lifetime.Scoped);
        builder.Register<MonsterSpawnService>(Lifetime.Scoped);
        builder.Register<MonsterBehaviorService>(Lifetime.Scoped);
        builder.Register<ContactBehavior>(Lifetime.Scoped).As<IMonsterBehavior>();
        builder.Register<ProjectileBehavior>(Lifetime.Scoped).As<IMonsterBehavior>();
        builder.Register<ChargeBehavior>(Lifetime.Scoped).As<IMonsterBehavior>();
        builder.Register<BombBehavior>(Lifetime.Scoped).As<IMonsterBehavior>();
        builder.Register<EnemyShotService>(Lifetime.Scoped);
        builder.Register<BagService>(Lifetime.Scoped);
        builder.Register<BagPreviewService>(Lifetime.Scoped);
        // 판정 봇(PlayableBot)과 시험이 쓰는 자동 장착 계획(F5 E절)
        builder.Register<HapticService>(Lifetime.Scoped);

        // 생성·등록부
        builder.Register<MonsterViewFactory>(Lifetime.Scoped);
        builder.Register<MonsterViewRegistry>(Lifetime.Scoped);
        builder.Register<EffectSpriteCache>(Lifetime.Scoped);
        builder.Register<ProjectileViewFactory>(Lifetime.Scoped).WithParameter(combatEffectRoot);
        builder.Register<ProjectileViewRegistry>(Lifetime.Scoped);
        builder.Register<EnemyShotViewFactory>(Lifetime.Scoped).WithParameter(enemyShotPrefab).WithParameter(enemyShotParent);
        builder.Register<EnemyShotViewRegistry>(Lifetime.Scoped);
        builder.Register<DamageNumberViewFactory>(Lifetime.Scoped).WithParameter(damageNumberPrefab).WithParameter(damageNumberParent);
        builder.Register<DamageNumberViewRegistry>(Lifetime.Scoped);
        builder.Register<MonsterHpBarViewFactory>(Lifetime.Scoped).WithParameter(monsterHpBarPrefab).WithParameter(monsterHpBarParent);
        builder.Register<MonsterHpBarViewRegistry>(Lifetime.Scoped);

        // 장면 컴포넌트
        builder.RegisterComponentInHierarchy<Camera>();
        builder.RegisterComponentInHierarchy<FieldView>();
        builder.RegisterComponentInHierarchy<UI_LobbyView>();
        builder.RegisterComponentInHierarchy<UI_BattleHudView>();
        builder.RegisterComponentInHierarchy<UI_CommandInputView>();
        builder.RegisterComponentInHierarchy<UI_CommandLineView>();
        builder.RegisterComponentInHierarchy<UI_ZoneHudView>();
        builder.RegisterEntryPoint<ZoneHudPresenter>(Lifetime.Scoped).AsSelf();
        builder.RegisterComponentInHierarchy<UI_PrepView>();
        builder.RegisterComponentInHierarchy<UI_ResultView>();
        builder.RegisterComponentInHierarchy<TiltedCameraRig>();
        // 같은 형 컴포넌트 여럿은 따로 등록할 수 없어(VContainer 형 충돌) 장면 순서 목록 하나로 넘긴다
        builder.RegisterInstance<IReadOnlyList<MemberView>>(memberViews);

        // 진입점(판정 진입점이 꺼낼 수 있게 자기 형으로도 등록)
        builder.RegisterEntryPoint<ScreenPresenter>(Lifetime.Scoped).AsSelf();
        builder.RegisterEntryPoint<LobbyPresenter>(Lifetime.Scoped).AsSelf();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        builder.RegisterEntryPoint<LabPresenter>(Lifetime.Scoped).AsSelf();
#endif
#if UNITY_EDITOR
        builder.RegisterEntryPoint<TestCheatPresenter>(Lifetime.Scoped);
#endif
        builder.RegisterEntryPoint<BattlePresenter>(Lifetime.Scoped).AsSelf();
        builder.RegisterEntryPoint<BattleHudPresenter>(Lifetime.Scoped).AsSelf();
        builder.RegisterEntryPoint<PrepPresenter>(Lifetime.Scoped).AsSelf();
        builder.RegisterEntryPoint<ShopPresenter>(Lifetime.Scoped);
        builder.RegisterEntryPoint<ResultPresenter>(Lifetime.Scoped).AsSelf();
        // Finalize shake before WorldPresenter snapshots this frame's projection.
        builder.RegisterEntryPoint<HitReactionPresenter>(Lifetime.Scoped).AsSelf();
        builder.RegisterEntryPoint<WorldPresenter>(Lifetime.Scoped).AsSelf();
        builder.RegisterEntryPoint<CommandInputPresenter>(Lifetime.Scoped).AsSelf();
        builder.RegisterEntryPoint<FieldOcclusionPresenter>(Lifetime.Scoped).AsSelf();
        builder.RegisterEntryPoint<AmbientEffectsPresenter>(Lifetime.Scoped).AsSelf();
        builder.RegisterEntryPoint<SkillButtonPresenter>(Lifetime.Scoped).AsSelf();
        builder.RegisterEntryPoint<BattleItemListPresenter>(Lifetime.Scoped).AsSelf();
        builder.RegisterEntryPoint<SkillSoundPresenter>(Lifetime.Scoped).WithParameter(combatEffectRoot);
        builder.RegisterEntryPoint<CombatWorldPresenter>(Lifetime.Scoped).AsSelf();
        builder.RegisterEntryPoint<MonsterStatePresenter>(Lifetime.Scoped).AsSelf();
        builder.RegisterEntryPoint<EnemyShotPresenter>(Lifetime.Scoped).AsSelf();
        builder.RegisterEntryPoint<BagPresenter>(Lifetime.Scoped).AsSelf();
        // F6 피드백. Rig가 초점과 흔들림을 따로 받아 LateTick 순서에 의존하지 않는다.
        builder.RegisterEntryPoint<DamageNumberPresenter>(Lifetime.Scoped).AsSelf();
        builder.RegisterEntryPoint<HpLossPresenter>(Lifetime.Scoped).AsSelf();
        builder.RegisterEntryPoint<MonsterHpBarPresenter>(Lifetime.Scoped).AsSelf();
    }
    // D-T8: logging belongs to the Game loading boundary, never HD2D.View.
    private static TerrainHeightGrid CreateTerrainGrid(FieldHeightData data)
    {
        try
        {
            return TerrainHeightGrid.FromMillimetres(data.cell, data.originX, data.originZ, data.width, data.depth, data.heightsMm);
        }
        catch (System.ArgumentException exception)
        {
            GameLogger.LogError($"[GameSceneLifetimeScope] Invalid field_height: {exception.Message}");
            throw;
        }
    }
}
