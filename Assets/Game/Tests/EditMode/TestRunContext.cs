using System.Linq;
using UnityEngine;

// 시험용 한 판 객체 묶음. 실제 데이터 파일(Resources)을 읽어 GameSceneLifetimeScope와 같은 의존으로 만든다.
internal class TestRunContext
{
    // F1 임시 4자리(F2가 placeholder_combat에서 지운 칸). SetupParty로 만드는 F3 시험의 대원 배치를 그대로 둔다
    private static readonly Vector2[] F1MemberSpots =
    {
        new(-24f, -24f), new(24f, -24f), new(-24f, 24f), new(24f, 24f),
    };

    public readonly ResourceService ResourceService = new();
    public readonly RunRulesData RunRules;
    public readonly ViewRulesData ViewRules;
    public readonly PlaceholderCombatData CombatData;
    public readonly CharacterRepository CharacterRepository;
    public readonly ItemRepository ItemRepository;
    public readonly MonsterRepository MonsterRepository;
    public readonly RunModel RunModel = new();
    public readonly PartyModel PartyModel = new();
    public readonly MonsterModel MonsterModel;
    public readonly StageData Stage;
    public readonly ZoneMapModel MapModel = new();
    public readonly ZoneMapService Map;
    public readonly ZoneTravelService Travel;
    public readonly ZoneTravelModel TravelModel = new();
    public Rect Lane => StageLaneMath.FloorBounds(Stage, RunRules.UnitScale, MonsterRepository.SpawnRules.FieldEdgeMargin);
    public readonly CombatFeedbackModel CombatFeedbackModel = new();
    public readonly LabPassiveCombatRules Passives;
    public readonly PartyService PartyService;
    public readonly CombatRulesRepository CombatRulesRepository;
    public readonly CommandModel Commands = new();
    public readonly CommandService Command;
    public readonly CombatModel CombatModel = new();
    public readonly EquipmentStatService EquipmentStatService;
    public readonly CombatService CombatService;
    public readonly MonsterSpawnService MonsterSpawnService;
    public readonly MonsterBehaviorService MonsterBehaviorService;
    public readonly EnemyShotService EnemyShotService;
    public readonly MonsterService MonsterService;
    public readonly GradeRepository GradeRepository;
    public readonly BagRulesRepository BagRulesRepository;
    public readonly BagModel BagModel;
    public readonly BagService BagService;
    public readonly RunService RunService;
    public readonly ProgressModel Progress = new();
    public readonly ProgressService ProgressService;
    public readonly ShopModel Shop = new();
    public readonly ShopService ShopService;
    public readonly SaveService Save;
    public readonly ShopRulesData ShopRules;
    public readonly HeroLevelData HeroLevels;

    // 기준 화면 640×360px(PPU 48)이 보는 바닥 영역의 반 크기(바닥 단위)
    public Vector2 ReferenceViewHalfExtent => TiltedViewMath.Footprint(360f / Const.PixelsPerUnit / 2f, 16f/9f, .5f) / RunRules.UnitScale;

    public CombatRulesData CombatRules => CombatRulesRepository.Rules;

    // itemRepository·placementInfo: 시험용 아이템 목록·가짜 배치 정보(없으면 실제 데이터 파일·가방 없음).
    // bagModel: 배치 정보 시험이 BagPlacementInfo와 같은 가방 모델을 쓸 때(없으면 새로)
    public TestRunContext(ItemRepository itemRepository = null, IItemPlacementInfo placementInfo = null, BagModel bagModel = null, bool disableBasicAttack = false, StageData stage = null, string spawnRulesOverride = null, ISaveFileSystem files = null, string saveDirectory = null)
    {
        ViewRules = ResourceService.LoadJson<ViewRulesData>("Data/View/view_rules");
        RunRules = ResourceService.LoadJson<RunRulesData>("Data/Run/run_rules");
        Stage = stage ?? new StageRepository(ResourceService).Get(RunRules.StageId);
        MonsterModel = new MonsterModel(Stage, RunRules, ViewRules);
        Map = new ZoneMapService(Stage, MapModel, TravelModel);
        Travel = new ZoneTravelService(Stage, TravelModel, PartyModel, RunRules, RunModel, new EventBus(), MapModel);
        CombatData = ResourceService.LoadJson<PlaceholderCombatData>("Data/Run/placeholder_combat");
        CharacterRepository = new CharacterRepository(ResourceService);
        if (disableBasicAttack)
        {
            var field = typeof(CharacterData).GetField("basicAttack",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            foreach (var character in CharacterRepository.CharacterDataList) field.SetValue(character, null);
        }
        ItemRepository = itemRepository ?? new ItemRepository(ResourceService);
        CombatRulesRepository = new CombatRulesRepository(ResourceService);
        GradeRepository = new GradeRepository(ResourceService);
        BagRulesRepository = new BagRulesRepository(ResourceService);
        Save = new SaveService(files ?? new SaveFileSystem(), saveDirectory ?? System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "deadsurvivor-test-" + System.Guid.NewGuid().ToString("N")));
        HeroLevels = new HeroLevelRepository(ResourceService).Rules;
        string table = Stage.shopTable;
        if (string.IsNullOrEmpty(table)) table = new StageRepository(ResourceService).Get(RunRules.StageId).shopTable;
        ShopRules = new ShopRulesRepository(ResourceService).Get(table);
        ProgressService = new ProgressService(Progress, Save, CharacterRepository, new ItemRepository(ResourceService),
            BagRulesRepository, GradeRepository, HeroLevels, RunRules);
        ProgressService.Load();
        Passives = new LabPassiveCombatRules(PartyModel, MonsterModel, RunRules);
        PartyService = new PartyService(PartyModel, CharacterRepository, CombatFeedbackModel, Progress, Passives);
        MonsterRepository = new MonsterRepository(ResourceService);
        if (spawnRulesOverride != null) JsonUtility.FromJsonOverwrite(spawnRulesOverride, MonsterRepository.SpawnRules);
        MonsterSpawnService = new MonsterSpawnService(MonsterModel, PartyModel, MonsterRepository, RunRules, Stage);
        MonsterBehaviorService = new MonsterBehaviorService(MonsterModel, PartyModel, new IMonsterBehavior[]
        {
            new ContactBehavior(PartyService),
            new ProjectileBehavior(MonsterModel, Travel),
            new ChargeBehavior(MonsterModel, PartyModel, PartyService),
            new BombBehavior(MonsterModel, PartyModel, PartyService),
        }, RunRules, MonsterRepository, Stage, new BossPatternService(MonsterModel, MonsterSpawnService, MonsterRepository));
        EnemyShotService = new EnemyShotService(MonsterModel, PartyModel, PartyService);
        MonsterService = new MonsterService(MonsterModel, MonsterSpawnService, MonsterBehaviorService,
            EnemyShotService, CombatFeedbackModel, CombatRulesRepository);
        var rotation = Quaternion.Euler(18, 0, 0);
        MonsterService.SetPlacementProjection(new PerspectiveFrame(new Vector3(0, .95f, 0) - rotation * Vector3.forward * TiltedCameraRig.DQDistance,
            rotation, 20, 16f / 9f, 1080), Vector3.zero, TerrainHeightGrid.Flat, RunRules.UnitScale);
        EquipmentStatService = new EquipmentStatService(ItemRepository, CombatRulesRepository,
            placementInfo ?? new NoBagPlacementInfo());
        Command = new CommandService(Commands, PartyModel, MonsterModel, TravelModel, RunModel, Travel,
            ResourceService.LoadJson<CommandRulesData>("Data/Command/command_rules"), RunRules, CombatModel, CharacterRepository, CombatRulesRepository, Passives);
        CombatService = new CombatService(CombatModel, PartyModel, PartyService, MonsterModel, MonsterService, ItemRepository,
            CharacterRepository, EquipmentStatService, CombatRulesRepository, ViewRules, Commands, TravelModel, RunModel, RunRules, passives: Passives);
        BagModel = bagModel ?? new BagModel();
        BagService = new BagService(BagModel, RunModel, PartyModel, PartyService, ItemRepository,
            BagRulesRepository, Progress, ProgressService, GradeRepository);
        ShopService = new ShopService(Shop, ShopRules, RunModel, Progress, ProgressService, PartyModel,
            CharacterRepository, BagModel, BagService, BagRulesRepository, ItemRepository, GradeRepository);
        RunService = new RunService(RunModel, TravelModel, RunRules, PartyService, CombatService, MonsterService,
            Travel, Command, BagService, Map, PartyModel, BagModel, Stage, ShopRules, ProgressService, ShopService);
    }

    // 데이터 순서의 캐릭터로 대원을 만들어(F1 자리) 각자 itemIds를 장착하고 전투 판·웨이브를 연다
    public void SetupParty(params string[][] itemIdsPerMember)
    {
        PartyModel.Clear();
        for (var i = 0; i < itemIdsPerMember.Length; i++)
        {
            var data = CharacterRepository.CharacterDataList[i];
            var member = new PartyMember(data.Id, data.Hp, data.Def, F1MemberSpots[i]);
            foreach (var itemId in itemIdsPerMember[i])
            {
                member.Equip(itemId);
            }

            PartyModel.Add(member);
        }

        CombatService.ResetRun();
        CombatService.PrepareWave();
        RunModel.SetPhase(RunPhase.Battle);
    }

    public int SetupPartyByRole(string itemId)
    {
        var equipped = new string[CharacterRepository.CharacterDataList.Count][];
        int owner = -1;
        for (int i = 0; i < equipped.Length; i++)
        {
            bool matches = CharacterRepository.CharacterDataList[i].Role == ItemRepository.Get(itemId).Role;
            equipped[i] = matches ? new[] { itemId } : System.Array.Empty<string>();
            if (matches) owner = i;
        }
        SetupParty(equipped);
        return owner;
    }

    public void UseSkill(int member, int slot = 0)
    {
        bool accepted = CombatService.TryUseSkill(member, slot, out var reason);
        NUnit.Framework.Assert.IsTrue(accepted, reason.ToString());
    }

    public void OrderFirstEnemy()
    {
        while (MonsterModel.MonsterList.Count == 0 && RunModel.Phase.CurrentValue == RunPhase.Battle)
            RunService.Step(RunRules.SimStep);
        var target = MonsterModel.MonsterList[0];
        for (int i = 0; i < 3; i++)
            Command.TrySetCommand(i, new MemberCommand(CommandKind.Attack, monsterId: target.Id, version: target.PlacementVersion));
    }

    // F3 전투 시험용 표적: slime 데이터(반지름 18 = F1 임시 적)에 HP만 hp로
    public Monster AddMonster(int id, Vector2 position, float hp = 1000000f)
    {
        var slime = MonsterRepository.Get("slime");
        var monster = new Monster(id, slime, position, hp, slime.Damage, 0f);
        MonsterModel.Add(monster);
        return monster;
    }

    public void StepCombat(int steps, float stepSeconds)
    {
        for (var i = 0; i < steps; i++)
        {
            CombatService.Step(stepSeconds);
        }
    }

    // 전투가 끝날 때까지(정비·결과) 걸음을 돌리고 돈 걸음 수를 돌려준다
    public int StepUntilBattleEnds(int maxSteps = 100000)
    {
        var steps = 0;
        while (RunModel.Phase.CurrentValue == RunPhase.Battle && steps < maxSteps)
        {
            RunService.Step(RunRules.SimStep);
            steps++;
        }

        return steps;
    }

    public void StepSeconds(float seconds)
    {
        var steps = Mathf.RoundToInt(seconds / RunRules.SimStep);
        for (var i = 0; i < steps && RunModel.Phase.CurrentValue == RunPhase.Battle; i++)
        {
            RunService.Step(RunRules.SimStep);
        }
    }

    // 대원 하나만 HP를 hp로 남기고 나머지를 쓰러뜨린 뒤, 그 대원 접촉 거리에 공격 준비된 적 하나를 둔다
    public PartyMember PlaceKillingContact(float hp)
    {
        var members = PartyModel.MemberList;
        for (var i = 1; i < members.Count; i++)
        {
            members[i].Hp = 0f;
        }

        var survivor = members[0];
        survivor.Hp = hp;
        var slime = MonsterRepository.Get("slime");
        MonsterModel.Add(CreateMonster(9999, "slime", survivor.Position + Vector2.left * (slime.Radius + slime.ContactGap)));
        return survivor;
    }

    // 손으로 놓는 몬스터: 그 종류의 데이터 HP·피해 그대로(웨이브 배수 없음), 공격 대기 0(F1 임시 적과 같은 준비)
    public Monster CreateMonster(int id, string monsterId, Vector2 position)
    {
        var data = MonsterRepository.Get(monsterId);
        return new Monster(id, data, position, data.Hp, data.Damage, 0f);
    }

    // 웨이브 하나를 시작 상태로(원정대 만들기 + 생성 BeginRun·BeginWave). 무기·이동 없이 생성·행동만 볼 때
    public ZoneWave BeginWaveOnly(int wave, int seed, float enemyCountScale = 1f)
    {
        PartyService.CreateParty();
        Travel.ResetForStage();
        var model = MonsterModel;
        var oldFrame = model.PlacementFrame;
        var focus = IsoProjection.FloorToWorld(model.GetViewCenter(PartyModel.Center), RunRules.UnitScale, model.PlacementTerrain);
        MonsterService.SetPlacementProjection(new PerspectiveFrame(oldFrame.Position + focus - model.PlacementFocus,
            oldFrame.Rotation, oldFrame.FieldOfView, oldFrame.Aspect, oldFrame.Height, oldFrame.Near, oldFrame.Far),
            focus, model.PlacementTerrain, RunRules.UnitScale);
        var waveData = TravelModel.CurrentZone.CurrentValue.waves[wave - 1];
        MonsterService.BeginRun(seed);
        MonsterService.BeginWave(waveData, enemyCountScale);
        return waveData;
    }

    // BeginWaveOnly 뒤 웨이브 끝까지 생성만 돌린다(RunService.Step ②·③과 같은 시간 계산). onStep은 걸음마다(경과 시간)
    public void SpawnWholeWave(ZoneWave wave, System.Action<float> onStep = null)
    {
        int steps = 0;
        while (MonsterModel.SpawnedCount < MonsterModel.SpawnTarget)
        {
            MonsterService.TickSpawn(RunRules.SimStep);
            onStep?.Invoke(++steps * RunRules.SimStep);
        }
    }

    // 배치 규칙을 특정 장비로 검사할 때도 실제 정산 목록과 같은 UID를 사용한다.
    internal void SetTestLoot(params string[] ids)
    {
        var next = BagService.WriteBack(BagModel);
        next.choice.loot = ids.Select(id => new SavedItem { itemId = id, uid = BagModel.TakeUid() }).ToList();
        next.nextUid = BagModel.NextUid;
        NUnit.Framework.Assert.AreEqual(SaveResult.Saved, ProgressService.Commit(next));
        ShopService.OpenLoot(next.choice);
    }

    public void PrepareZoneClearStep()
    {
        for (int step = 0; step < 2000; step++)
        {
            foreach (var m in MonsterModel.MonsterList) m.Hp = 0;
            if (RunModel.Wave.CurrentValue == RunModel.WaveCount.CurrentValue && MonsterModel.SpawnedCount > 0 &&
                MonsterModel.SpawnedCount == MonsterModel.SpawnTarget) return;
            RunService.Step(RunRules.SimStep);
        }
        NUnit.Framework.Assert.Fail("Zone did not reach its final spawn.");
    }
}
