#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using VContainer;
using Object = UnityEngine.Object;

// 플레이 가능 판정용 진입점(기획서 H절, .ai/rules/playable-check.md). 판정 경로(tools/playable/*.json)의 식이 부른다.
// 장면 LifetimeScope 컨테이너에서 모델·Presenter를 꺼내 읽고, 버튼은 Presenter의 버튼 처리 메서드(onClick과 같은 길)를 부른다.
// 승패·단계를 써 넣지 않는다. 게임 코드는 이 클래스를 모른다.
public static partial class PlayableProbe
{
    private const string CloneSuffix = "(Clone)";
    private static int _lastPlacedMember = -1;
    private static string _lastPlacedItemId;

    [Flags]
    public enum BotMode
    {
        None = 0,
        Map = 1,
        Circle = 2,
        Command = 8,
    }


    // 장면이 아직 없으면 "None"
    public static string Screen
    {
        get
        {
            var scope = Object.FindAnyObjectByType<GameSceneLifetimeScope>();
            return scope == null || scope.Container == null ? "None" : scope.Container.Resolve<RunModel>().Phase.CurrentValue.ToString();
        }
    }

    public static int CardCount => Resolve<LobbyPresenter>().CardCount;
    public static bool CanDepart => Resolve<LobbyPresenter>().CanDepart;
    public static int Wave => Resolve<RunModel>().Wave.CurrentValue;
    public static int AliveCount => Resolve<PartyService>().AliveCount;
    public static int Kills => Resolve<RunModel>().Kills.CurrentValue;
    public static int EnemyCount => Resolve<MonsterService>().AliveCount;
    public static string Outcome => Resolve<RunModel>().Outcome.CurrentValue.ToString();
    public static float TotalBattleSeconds => BattleSeconds;
    public static float BattleSeconds => Resolve<RunModel>().TotalBattleSeconds.CurrentValue;
    // Play 뒤 시작한 판 수
    public static int RunCount => Resolve<RunModel>().RunCount.CurrentValue;

    // 원정대가 데이터의 캐릭터 수만큼 있고 각자 장착 목록이 시작 아이템 하나뿐인가
    public static bool HasOnlyStartItems
    {
        get
        {
            var characterRepository = Resolve<CharacterRepository>();
            var memberList = Resolve<PartyModel>().MemberList;
            if (memberList.Count != characterRepository.CharacterDataList.Count)
            {
                return false;
            }

            foreach (var member in memberList)
            {
                var items = member.EquippedItemIdList;
                if (items.Count != 1 || items[0] != characterRepository.Get(member.CharacterId).StartItem)
                {
                    return false;
                }
            }

            return true;
        }
    }

    // F3 전투(기획서 H절)
    public static float MemberHp(int member) => Resolve<PartyModel>().MemberList[member].Hp;
    public static float MemberMaxHp(int member) => Resolve<PartyModel>().MemberList[member].MaxHp;
    public static float MemberShield(int member) => Resolve<PartyModel>().MemberList[member].Shield;
    public static bool IsMemberAlive(int member) => Resolve<PartyModel>().MemberList[member].IsAlive;
    public static int BattleItemCount(int member) => Resolve<CombatModel>().MemberStateList[member].SlotList.Count;
    public static string ItemState(int member, int slot) => Resolve<BattleItemListPresenter>().GetItemState(member, slot).ToString();
    // 이번 판 그 아이템의 원정대 전체 발동 수
    public static int FireCount(string itemId) => Resolve<CombatModel>().GetFireCount(itemId);
    // 전투 아이템 칸(발동 목록)에 그 id가 있는가. F5의 IsPlacedItemActive가 이것을 부른다
    public static bool HasBattleItem(int member, string itemId)
    {
        foreach (var slot in Resolve<CombatModel>().MemberStateList[member].SlotList)
        {
            if (slot.Item.Id == itemId)
            {
                return true;
            }
        }

        return false;
    }

    // 쓰러진 대원 중 가장 앞 번호, 없으면 −1
    public static int FirstDownMember
    {
        get
        {
            var memberList = Resolve<PartyModel>().MemberList;
            for (var i = 0; i < memberList.Count; i++)
            {
                if (!memberList[i].IsAlive)
                {
                    return i;
                }
            }

            return -1;
        }
    }

    // 원정대 중심(바닥 좌표)
    public static float PartyX => Resolve<PartyModel>().Center.x;
    public static float PartyY => Resolve<PartyModel>().Center.y;
    // MarkPositions 뒤 중심 변화
    public static float CameraError
    {
        get
        {
            // The camera follows the judgment grid at the clamped view centre (step 11 view-only hills do not move it).
            var target = Resolve<MonsterModel>().GetViewCenter(Resolve<PartyModel>().Center);
            var expected = IsoProjection.FloorToWorld(target, Resolve<RunRulesData>().UnitScale, Resolve<JudgmentTerrain>().Grid);
            var camera = Resolve<Camera>().transform;
            var rig = Resolve<TiltedCameraRig>();
            var restored = camera.position + camera.forward * rig.Distance - camera.right * rig.ShakeOffset.x - camera.up * rig.ShakeOffset.y;
            var diff = restored - Vector3.up * TiltedCameraRig.FocusHeight - expected;
            return new Vector2(Vector3.Dot(diff, camera.right), Vector3.Dot(diff, camera.up)).magnitude;
        }
    }

    // 전투에 살아 있는 행동 종류와 적 투사체를 센다.
    // 지금 살아 있는 몬스터의 행동 종류 수
    public static int AliveBehaviorKinds
    {
        get
        {
            var kindSet = new System.Collections.Generic.HashSet<MonsterBehavior>();
            foreach (var monster in Resolve<MonsterModel>().MonsterList)
            {
                if (monster.IsAlive)
                {
                    kindSet.Add(monster.Behavior);
                }
            }

            return kindSet.Count;
        }
    }

    // 지금 날아가는 적 투사체 수
    public static int EnemyShotCount
    {
        get
        {
            var count = 0;
            foreach (var shot in Resolve<MonsterModel>().EnemyShotList)
            {
                if (shot.IsAlive)
                {
                    count++;
                }
            }

            return count;
        }
    }

    // F5 가방·전리품(기획서 H절). 읽기는 BagModel·Presenter를 읽기만, 조작은 BagPresenter 처리 메서드(사람이 누르는 길)만 부른다
    public static int StashCount => Resolve<BagModel>().StashList.Count;

    public static int BagItemCount(int member) => Resolve<BagModel>().GetBag(member).Count;

    // 원정대 전체 가방 아이템 수
    public static int EquippedItemCount
    {
        get
        {
            var bagModel = Resolve<BagModel>();
            var count = 0;
            for (var member = 0; member < bagModel.MemberCount; member++)
            {
                count += bagModel.GetBag(member).Count;
            }

            return count;
        }
    }

    // 가방·보관함 전체에서 가장 높은 등급 번호(아이템이 없으면 −1)
    public static int MaxItemGrade
    {
        get
        {
            var bagModel = Resolve<BagModel>();
            var maxGrade = -1;
            for (var member = 0; member < bagModel.MemberCount; member++)
            {
                foreach (var item in bagModel.GetBag(member))
                {
                    maxGrade = Mathf.Max(maxGrade, item.Grade);
                }
            }

            foreach (var item in bagModel.StashList)
            {
                maxGrade = Mathf.Max(maxGrade, item.Grade);
            }

            return maxGrade;
        }
    }

    // PlaceFirstStashItem이 놓은 대원(없으면 −1)과 아이템 id. 판정 경로 안에서만 쓰는 진입점 기록
    public static int LastPlacedMember => _lastPlacedMember;

    // 놓은 아이템이 다음 웨이브 그 대원의 발동 목록(전투 아이템 칸)에 있고, 칸 수가 가방 아이템 수와 같다
    public static bool IsPlacedItemActive => _lastPlacedMember >= 0 && HasBattleItem(_lastPlacedMember, _lastPlacedItemId)
        && BattleItemCount(_lastPlacedMember) == BagItemCount(_lastPlacedMember);

    // 보관함 아이템과 합성할 수 있는 살아 있는 대원 가방·보관함 아이템이 있다
    public static bool HasMergePair => FindMergePair(out _, out _);

    // 보관함 첫 아이템을 살아 있는 대원 순 × 회전 0~3 × y·x 순으로 처음 빈 칸 놓기가 되는 곳에 놓는다
    public static void PlaceFirstStashItem()
    {
        var bagModel = Resolve<BagModel>();
        if (bagModel.StashList.Count == 0)
        {
            GameLogger.LogWarning("[PlayableProbe] PlaceFirstStashItem: stash is empty");
            return;
        }

        var uid = bagModel.StashList[0].Uid;
        var itemId = bagModel.StashList[0].ItemId;
        var bagService = Resolve<BagService>();
        var bagRules = Resolve<BagRulesRepository>().Rules;
        var memberList = Resolve<PartyModel>().MemberList;
        for (var member = 0; member < memberList.Count; member++)
        {
            if (!memberList[member].IsAlive)
            {
                continue;
            }

            for (var rotation = 0; rotation < 4; rotation++)
            {
                for (var y = 0; y < bagRules.BagHeight; y++)
                {
                    for (var x = 0; x < bagRules.BagWidth; x++)
                    {
                        if (!bagService.CanPlace(bagModel, uid, member, x, y, rotation))
                        {
                            continue;
                        }

                        PressDrop(uid, rotation, BagTarget.Cell(member, x, y));
                        _lastPlacedMember = member;
                        _lastPlacedItemId = itemId;
                        return;
                    }
                }
            }
        }

        GameLogger.LogWarning($"[PlayableProbe] PlaceFirstStashItem: no empty place for {itemId}");
    }

    // HasMergePair의 첫 쌍을 같은 길(집기 → 대상에 놓기)로 합성한다
    public static void MergeFirstPair()
    {
        if (!FindMergePair(out var sourceUid, out var target))
        {
            GameLogger.LogWarning("[PlayableProbe] MergeFirstPair: no merge pair");
            return;
        }

        PressDrop(sourceUid, 0, target);
    }

    // 집기 → 회전 rotation번 맞추기 → 대상에 놓기(드래그 놓기와 같은 처리)
    public static void PressDrop(int uid, int rotation, BagTarget target)
    {
        var bagPresenter = Resolve<BagPresenter>();
        bagPresenter.OnItemPressed(uid);
        for (var i = 0; i < 4 && bagPresenter.PickedRotation != rotation; i++)
        {
            bagPresenter.RotatePickedItem();
        }

        bagPresenter.OnItemDropped(target);
    }

    // 합성 대상을 놓을 대상으로: 가방 아이템이면 그 아이템이 차지한 첫 칸(놓기가 그 칸 아이템과 합성으로 간다), 보관함이면 그 항목
    internal static BagTarget GetMergeTarget(int targetUid)
    {
        var bagModel = Resolve<BagModel>();
        var target = bagModel.FindItem(targetUid, out var owner);
        if (owner < 0)
        {
            return BagTarget.StashItem(targetUid);
        }

        var cellList = new System.Collections.Generic.List<Vector2Int>();
        BagRules.GetItemCells(target, Resolve<ItemRepository>(), cellList);
        return BagTarget.Cell(owner, cellList[0].x, cellList[0].y);
    }

    // 보관함 앞에서부터, 대상 = 살아 있는 대원 가방(대원 순, 목록 순) → 보관함의 다른 아이템
    private static bool FindMergePair(out int sourceUid, out BagTarget target)
    {
        var bagModel = Resolve<BagModel>();
        var lastGrade = Resolve<GradeRepository>().LastGrade;
        var memberList = Resolve<PartyModel>().MemberList;
        foreach (var source in bagModel.StashList)
        {
            for (var member = 0; member < bagModel.MemberCount && member < memberList.Count; member++)
            {
                if (!memberList[member].IsAlive)
                {
                    continue;
                }

                foreach (var item in bagModel.GetBag(member))
                {
                    if (BagRules.CanMerge(source, item, lastGrade))
                    {
                        sourceUid = source.Uid;
                        target = GetMergeTarget(item.Uid);
                        return true;
                    }
                }
            }

            foreach (var item in bagModel.StashList)
            {
                if (BagRules.CanMerge(source, item, lastGrade))
                {
                    sourceUid = source.Uid;
                    target = BagTarget.StashItem(item.Uid);
                    return true;
                }
            }
        }

        sourceUid = -1;
        target = default;
        return false;
    }

    // F6 전투 피드백(기획서 H절). Model·Registry·Presenter·Service를 읽기만 한다
    public static int DamageNumberCount => Resolve<DamageNumberViewRegistry>().Count;
    public static int DamageNumberShownTotal => Resolve<CombatFeedbackModel>().DamageNumberShownTotal;
    public static int DamageNumberPeak => Resolve<CombatFeedbackModel>().DamageNumberPeak;
    public static int DamageNumberMaxActive => Resolve<FeedbackRulesRepository>().Rules.DamageNumber.MaxActive;
    // 빨간 구간이 보이는 가장 앞 대원, 없으면 −1
    public static int MemberWithHpLoss => Resolve<HpLossPresenter>().MemberWithHpLoss;
    public static float HpLossRatio(int member) => Resolve<HpLossPresenter>().GetLossRatio(member);
    public static int ShakeCount => Resolve<CombatFeedbackModel>().ShakeCount;
    public static bool IsShaking => Resolve<HitReactionPresenter>().IsShaking;
    public static int HapticCount => Resolve<HapticService>().PlayCount;
    public static int MonsterHpBarCount => Resolve<MonsterHpBarViewRegistry>().Count;
    public static int AlwaysShownHpBarCount => Resolve<MonsterHpBarPresenter>().AlwaysShownCount;
    public static int MonsterHpBarRuleViolations => Resolve<MonsterHpBarPresenter>().CountRuleViolations();
    public static int MonsterHpBarHiddenByCap => Resolve<MonsterHpBarPresenter>().HiddenByCapCount;
    // MarkFrameStats 뒤 Time.unscaledDeltaTime 95백분위(ms), 표본 없으면 −1
    public static float FrameMsP95SinceMark => FrameSampler != null ? FrameSampler.FrameMsP95 : -1f;
    public static int FrameSamplesSinceMark => FrameSampler != null ? FrameSampler.SampleCount : 0;
    // MarkFrameStats 뒤 살아 있는 몬스터 최대 수
    public static int EnemyPeakSinceMark => FrameSampler != null ? FrameSampler.EnemyPeak : 0;
    // 그림 넣기(기획서 I절). Presenter·View를 읽기만 한다
    public static int CardPortraitCount => Resolve<UI_LobbyView>().PortraitCount;
    // 그림을 그리는 산 대원 수
    public static int MemberSpriteCount
    {
        get
        {
            var count = 0;
            var memberList = Resolve<PartyModel>().MemberList;
            var memberViewList = Resolve<IReadOnlyList<MemberView>>();
            for (var i = 0; i < memberList.Count && i < memberViewList.Count; i++)
            {
                if (memberList[i].IsAlive && memberViewList[i].gameObject.activeSelf && memberViewList[i].HasArt)
                {
                    count++;
                }
            }

            return count;
        }
    }

    // Missing static/walk/attack direction entries that require nearest-source substitution.
    public static int FacingFallbackCount => Resolve<IReadOnlyList<MemberView>>().Sum(view => view.FacingFallbackCount)
        + Object.FindObjectsByType<MonsterView>(FindObjectsSortMode.None).Sum(view => view.FacingFallbackCount);

    public static string MemberFacing(int member) => Resolve<IReadOnlyList<MemberView>>()[member].Facing.Label;
    public static int IdleOffsetsSeen => Resolve<WorldPresenter>().IdleOffsetsSeen;

    // 쓰러짐·예고(아트 기준서 3.10). 몸 그림 이름(아틀라스 복제의 "(Clone)"을 뗀 것)·몸 밝기(색의 r, 흰색 1)
    public static string MemberSpriteName(int member) =>
        Resolve<IReadOnlyList<MemberView>>()[member].BodySpriteName.Replace(CloneSuffix, string.Empty);
    public static float MemberBodyBrightness(int member) => Resolve<IReadOnlyList<MemberView>>()[member].BodyColor.r;
    // 대원 0~3의 몸 그림 이름을 쉼표로
    public static string MemberSpriteNames
    {
        get
        {
            var memberViewList = Resolve<IReadOnlyList<MemberView>>();
            var nameList = new List<string>();
            for (var i = 0; i < memberViewList.Count; i++)
            {
                nameList.Add(MemberSpriteName(i));
            }

            return string.Join(",", nameList);
        }
    }

    // 지금 그 예고 그림을 보이는 산 몬스터 수
    public static int WarningShownCount(string spriteName) => CountWarnings(spriteName, false);
    // 그중 몸 발(피벗)이 카메라 화면 안쪽 10% 여백 안에 있는 수(캡처에 찍히는 것)
    public static int WarningOnScreenCount(string spriteName) => CountWarnings(spriteName, true);

    // MarkWarnings 뒤 끝난 예고(그 그림)의 수·가장 긴 표시 시간(게임 시간 초, 없으면 −1)·끝난 뒤 산 채 평소 그림으로 돌아온 수·지난 흔들림 오프셋 종류 수
    public static int WarningEndedCount(string spriteName) => WarningSampler != null ? WarningSampler.GetEndedCount(spriteName) : 0;
    public static float WarningMaxSeconds(string spriteName) => WarningSampler != null ? WarningSampler.GetMaxSeconds(spriteName) : -1f;
    public static int WarningReturnedCount(string spriteName) => WarningSampler != null ? WarningSampler.GetReturnedCount(spriteName) : 0;
    public static int WarningShakeOffsetsSeen(string spriteName) =>
        WarningSampler != null ? WarningSampler.GetShakeOffsetsSeen(spriteName) : 0;

    // 캡처용: 그 예고가 화면 안쪽에 보이면 그 프레임에 게임 시간을 멈추고(timeScale 0) true. 명령 왕복(약 1초)이 예고(0.8초)보다 길어 wait 식 안에서 멈춘다
    public static bool PauseAtWarningOnScreen(string spriteName)
    {
        if (WarningOnScreenCount(spriteName) < 1)
        {
            return false;
        }

        Time.timeScale = 0f;
        return true;
    }

    // 멈춘 게임 시간을 실제 시간 seconds만큼 1배로 흘린 뒤 다시 멈춘다(MarkWarnings 뒤에만)
    public static void AdvanceGameTime(float seconds) => WarningSampler.AdvanceGameTime(seconds);

    // MarkWarnings 뒤 끝난 예고마다 "그림 이름 몬스터 번호 시작 끝 표시초"(게임 시간) 한 줄을 프로젝트 기준 경로에 쓴다
    public static void WriteWarningLog(string path) =>
        System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "..", path),
            WarningSampler != null ? WarningSampler.Log : string.Empty);

    // 예고 표본을 새로 모은다
    public static void MarkWarnings()
    {
        var sampler = WarningSampler;
        if (sampler == null)
        {
            sampler = new GameObject(nameof(PlayableWarningSampler)).AddComponent<PlayableWarningSampler>();
        }

        sampler.Mark();
    }

    private static PlayableWarningSampler WarningSampler => Object.FindAnyObjectByType<PlayableWarningSampler>();

    private static int CountWarnings(string spriteName, bool isOnScreenOnly)
    {
        var registry = Resolve<MonsterViewRegistry>();
        var camera = Resolve<Camera>();
        var count = 0;
        foreach (var monster in Resolve<MonsterModel>().MonsterList)
        {
            if (!monster.IsAlive || !registry.TryGet(monster.Id, out var view) || !view.IsWarning
                || view.WarningSpriteName.Replace(CloneSuffix, string.Empty) != spriteName)
            {
                continue;
            }

            var viewport = camera.WorldToViewportPoint(view.transform.position);
            if (!isOnScreenOnly || (viewport.x > 0.1f && viewport.x < 0.9f && viewport.y > 0.1f && viewport.y < 0.9f))
            {
                count++;
            }
        }

        return count;
    }
    public static int MemberHitFlashTotal => Resolve<WorldPresenter>().MemberHitFlashTotal;
    public static float MemberFlashMaxSeconds => Resolve<WorldPresenter>().MemberFlashMaxSeconds;

    // 바닥(바닥 넣기 T1·T5): 그림 이름이 spritePrefix로 시작하는 타일 수(isOnScreenOnly면 칸 가운데가 화면 안인 것만).
    // 빈 접두어는 모든 타일. 임시 마름모 = 풀(grass_)·흙길(path_) 그림이 아닌 타일
    public static int GroundTileCount(string spritePrefix, bool isOnScreenOnly)
    {
        var tilemap = Resolve<FieldView>().Tilemap;
        var camera = Resolve<Camera>();
        var count = 0;
        foreach (var position in tilemap.cellBounds.allPositionsWithin)
        {
            var sprite = tilemap.GetSprite(position);
            if (sprite == null || !sprite.name.StartsWith(spritePrefix, StringComparison.Ordinal))
            {
                continue;
            }

            var viewport = camera.WorldToViewportPoint(tilemap.GetCellCenterWorld(position));
            if (!isOnScreenOnly || (viewport.x > 0f && viewport.x < 1f && viewport.y > 0f && viewport.y < 1f))
            {
                count++;
            }
        }

        return count;
    }

    public static int FieldFadedCount => Resolve<FieldOcclusionPresenter>().FadedCount;
    public static int FieldGroundVisibleCount => Resolve<FieldView>().GroundVisibleCount(Resolve<Camera>());
    public static int FieldPartVisibleCount(string kind) => Resolve<FieldView>().PartVisibleCount(kind, Resolve<Camera>());
    public static int FieldPartCount(string kind) => Resolve<FieldView>().PartCount(kind);

    public static int PlaceholderGroundTileCount =>
        GroundTileCount(string.Empty, false) - GroundTileCount("grass_", false) - GroundTileCount("path_", false);

    // 그림을 그리는 산 몬스터 수
    public static int MonsterSpriteCount => CountMonsterViews(true);

    // 임시 도형을 그리는 산 대원·몬스터 수
    public static int PlaceholderBodyCount
    {
        get
        {
            var count = CountMonsterViews(false);
            var memberList = Resolve<PartyModel>().MemberList;
            var memberViewList = Resolve<IReadOnlyList<MemberView>>();
            for (var i = 0; i < memberList.Count && i < memberViewList.Count; i++)
            {
                if (memberList[i].IsAlive && memberViewList[i].gameObject.activeSelf && !memberViewList[i].HasArt)
                {
                    count++;
                }
            }

            return count;
        }
    }

    private static int CountMonsterViews(bool hasArt)
    {
        var registry = Resolve<MonsterViewRegistry>();
        var count = 0;
        foreach (var monster in Resolve<MonsterModel>().MonsterList)
        {
            if (monster.IsAlive && registry.TryGet(monster.Id, out var view) && view.HasArt == hasArt)
            {
                count++;
            }
        }

        return count;
    }

    // T1~T5: 실제 풀에서 표시한 횟수와 현재 카메라 안 그림 수. 짧은 효과는 상태 숫자와 함께 확인한다.
    public static IEnumerable<IEffectFrameSource> EffectSources()
    {
        var registry = Resolve<ProjectileViewRegistry>();
        foreach (var id in registry.ProjectileIds)
        {
            registry.TryGetProjectile(id, out var view);
            yield return view;
        }
        foreach (var id in registry.BurstIds)
        {
            registry.TryGetBurst(id, out var view);
            yield return view;
        }
        var shots = Resolve<EnemyShotViewRegistry>();
        foreach (var id in shots.ShotIds)
        {
            shots.TryGet(id, out var view);
            yield return view;
        }
        foreach (var monster in Resolve<MonsterViewRegistry>().Views)
        {
            yield return monster.DashFrameSource;
            yield return monster.BlastFrameSource;
        }
    }

    public static float PartyGroundHeight
    {
        get
        {
            var position = Resolve<PartyModel>().Center * Resolve<RunRulesData>().UnitScale;
            return TerrainHeightMath.Sample(Resolve<TerrainHeightGrid>(), position.x, position.y);
        }
    }

    public static float TerrainFootError
    {
        get
        {
            var grid = Resolve<TerrainHeightGrid>();
            var error = 0f;
            foreach (var view in Resolve<IReadOnlyList<MemberView>>())
            {
                if (view.gameObject.activeInHierarchy) { Check(view.transform.position); }
            }
            foreach (var view in Resolve<MonsterViewRegistry>().Views)
            {
                if (view.gameObject.activeInHierarchy) { Check(view.transform.position); }
            }
            return error;
            void Check(Vector3 foot)
            {
                error = Mathf.Max(error, Mathf.Abs(foot.y - TerrainHeightMath.Sample(grid, foot.x, foot.z)));
            }
        }
    }

    public static int SpawnFootVisibleCount => Resolve<WorldPresenter>().SpawnFootVisibleCount;
    public static int SpawnBodyVisibleCount => Resolve<WorldPresenter>().SpawnBodyVisibleCount;

    public static void WriteTerrainSpawnReport(string path)
    {
        var height = 0f;
        foreach (var data in Resolve<MonsterRepository>().MonsterDataList)
        {
            height = Mathf.Max(height, Resolve<MonsterViewFactory>().GetHeadHeight(data));
        }
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
        System.IO.File.WriteAllText(System.IO.Path.ChangeExtension(path, "csv"), Resolve<WorldPresenter>().PlacementObservations);
        var presenter = Resolve<WorldPresenter>();
        System.IO.File.WriteAllText(System.IO.Path.ChangeExtension(path, ".directions.json"),
            Newtonsoft.Json.JsonConvert.SerializeObject(new { order = new[] { "north", "east", "west", "south" },
                feet = presenter.SpawnFeetByDirection, bodies = presenter.SpawnBodiesByDirection }));
        System.IO.File.WriteAllText(path, string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "{{\"SpawnFootVisibleCount\":{0},\"SpawnBodyVisibleCount\":{1},\"maxMonsterHeadHeight\":{2},\"TerrainFootError\":{3},\"PartyGroundHeight\":{4}}}",
            SpawnFootVisibleCount, SpawnBodyVisibleCount, height, TerrainFootError, PartyGroundHeight));
    }

    public static string EffectFrameSequence(string key) => Resolve<CombatWorldPresenter>().GetFrameSequence(key);

    public static int EffectShownCount(string spriteName) => Resolve<CombatWorldPresenter>().GetShownCount(spriteName);

    public static int EffectVisibleCount(string spriteName)
    {
        var count = 0;
        var registry = Resolve<ProjectileViewRegistry>();
        foreach (var id in registry.ProjectileIds)
        {
            registry.TryGetProjectile(id, out var view);
            if (IsEffectVisible(view, spriteName) && IsProjectileAwayFromParty(view))
            {
                count++;
            }
        }

        foreach (var id in registry.BurstIds)
        {
            registry.TryGetBurst(id, out var view);
            if (IsEffectVisible(view, spriteName))
            {
                count++;
            }
        }

        return count;
    }

    public static bool IsEffectCaptureReady => EffectSampler != null && EffectSampler.IsCaptured;

    private static PlayableEffectSampler EffectSampler => Object.FindAnyObjectByType<PlayableEffectSampler>();

    public static bool IsBattleFxReady => Object.FindAnyObjectByType<PlayableBattleFxSampler>() != null
        && Object.FindAnyObjectByType<PlayableBattleFxSampler>().IsReady;
    public static void ArmBattleFxCapture()
    {
        var sampler = Object.FindAnyObjectByType<PlayableBattleFxSampler>();
        if (sampler == null)
        {
            sampler = new GameObject(nameof(PlayableBattleFxSampler)).AddComponent<PlayableBattleFxSampler>();
        }
        sampler.Arm();
    }

    public static bool PauseAtBattleEffects()
    {
        if (Wave < 3)
        {
            return false;
        }
        var keys = new HashSet<string>();
        var registry = Resolve<ProjectileViewRegistry>();
        foreach (var id in registry.BurstIds)
        {
            registry.TryGetBurst(id, out var view);
            if (view.gameObject.activeInHierarchy)
            {
                keys.Add(view.EffectKey);
            }
        }
        if (!keys.Contains("slash_sword") || !keys.Contains("hit_star")
            || !(keys.Contains("heal_area") || keys.Contains("pulse") || keys.Contains("ground_boom")))
        {
            return false;
        }
        Time.timeScale = 0;
        System.IO.Directory.CreateDirectory("output/hd2d-fx");
        System.IO.File.WriteAllText("output/hd2d-fx/battle-context.txt", $"wave={Wave} unityFrame={Time.frameCount} keys={string.Join(",",keys)}\n");
        return true;
    }

    public static CombatEffectClipData EffectClip(string key) => Resolve<CombatEffectData>().GetClip(key);
    public static Camera EffectCamera => Resolve<Camera>();
    public static bool IsEffectSequenceReady => Object.FindAnyObjectByType<PlayableEffectSequenceSampler>() != null
        && Object.FindAnyObjectByType<PlayableEffectSequenceSampler>().IsCaptured;
    public static bool EffectSequenceHasAllFrames => Object.FindAnyObjectByType<PlayableEffectSequenceSampler>().HasAllFrames;

    public static void ArmEffectSequence(string key, string directory, float seconds = .35f)
    {
        var sampler = Object.FindAnyObjectByType<PlayableEffectSequenceSampler>();
        if (sampler == null)
        {
            sampler = new GameObject(nameof(PlayableEffectSequenceSampler)).AddComponent<PlayableEffectSequenceSampler>();
        }
        sampler.Arm(key, directory, seconds);
    }

    public static void ArmEffectCapture(string spriteName, string evidenceDirectory)
    {
        var sampler = EffectSampler;
        if (sampler == null)
        {
            sampler = new GameObject(nameof(PlayableEffectSampler)).AddComponent<PlayableEffectSampler>();
        }

        sampler.Arm(spriteName, evidenceDirectory);
        Time.timeScale = 1f;
    }

    // 효과 확인용 장비 입력: 정비 중 전리품 지급 API → 기존 집기/드롭 입력. HP·쿨·피해는 직접 쓰지 않는다.
    public static void GrantAndEquipEffectTrialItem(string itemId, int member)
    {
        if (Screen != nameof(RunPhase.Prep))
        {
            throw new InvalidOperationException("[PlayableProbe] Effect trial equipment requires Prep");
        }

        var bagService = Resolve<BagService>();
        var bagModel = Resolve<BagModel>();
        bagService.AddLoot(new[] { itemId });
        var uid = bagModel.LastGrantedUidList[0];
        var rules = Resolve<BagRulesRepository>().Rules;
        for (var rotation = 0; rotation < 4; rotation++)
        {
            for (var y = 0; y < rules.BagHeight; y++)
            {
                for (var x = 0; x < rules.BagWidth; x++)
                {
                    if (bagService.CanPlace(bagModel, uid, member, x, y, rotation))
                    {
                        PressDrop(uid, rotation, BagTarget.Cell(member, x, y));
                        return;
                    }
                }
            }
        }

        throw new InvalidOperationException($"[PlayableProbe] No equipment space for {itemId}");
    }

    // 투사체가 발사자 몸과 겹친 첫 프레임 대신, 궤적을 읽을 수 있는 비행 중 프레임을 잡는다.
    private static bool IsProjectileAwayFromParty(IEffectFrameSource source)
    {
        var renderer = source.ActiveRenderer;
        var rules = Resolve<RunRulesData>();
        foreach (var member in Resolve<PartyModel>().MemberList)
        {
            var foot = IsoProjection.FloorToWorld(member.Position, rules.UnitScale, Resolve<TerrainHeightGrid>());
            var camera = Resolve<Camera>();
            var center = camera.WorldToViewportPoint(renderer.bounds.center);
            foot = camera.WorldToViewportPoint(foot);
            var unitPixels = Vector3.Distance(camera.WorldToScreenPoint(renderer.bounds.center), camera.WorldToScreenPoint(renderer.bounds.center + camera.transform.right / Const.PixelsPerUnit));
            if (Mathf.Abs(center.x - foot.x) < 24f * unitPixels / camera.pixelWidth
                && center.y > foot.y && center.y < foot.y + 52f * unitPixels / camera.pixelHeight)
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsEffectVisible(IEffectFrameSource source, string spriteName)
    {
        if (!source.IsShown)
        {
            return false;
        }
        var point = Resolve<Camera>().WorldToViewportPoint(source.ActiveRenderer.bounds.center);
        return (source.SourceSprite.name == spriteName + "(Clone)" || source.SourceSprite.name.StartsWith(Resolve<CombatEffectData>().GetClip(spriteName).Sprite + "_", StringComparison.Ordinal)) && source.Alpha > 0f
            && point.z > 0f && point.x > 0f && point.x < 1f && point.y > 0f && point.y < 1f;
    }

    // MarkFrameStats 뒤 그리기 호출·set-pass 95백분위(그림 넣기 I절), 표본 없으면 −1
    public static float RenderBatchesP95 => FrameSampler != null ? FrameSampler.BatchesP95 : -1f;
    public static float SetPassCallsP95 => FrameSampler != null ? FrameSampler.SetPassCallsP95 : -1f;

    // 프레임 표본을 새로 모은다
    public static void MarkFrameStats()
    {
        var sampler = FrameSampler;
        if (sampler == null)
        {
            sampler = new GameObject(nameof(PlayableFrameSampler)).AddComponent<PlayableFrameSampler>();
        }

        sampler.Mark();
    }

    [System.Serializable]
    private class PerfRecord
    {
        public string verdict = "NOT_JUDGED";
        public string budget_source = "r6 7단계 미정";
        public float batches_p95;
        public float set_pass_p95;
        public float frame_ms_p95;
        public int enemy_count;
        public string quality;
        public string pipeline;
    }

    public static void WritePerfRecord(string path)
    {
        var record = new PerfRecord
        {
            batches_p95 = RenderBatchesP95,
            set_pass_p95 = SetPassCallsP95,
            frame_ms_p95 = FrameMsP95SinceMark,
            enemy_count = EnemyCount,
            quality = QualitySettings.names[QualitySettings.GetQualityLevel()],
            pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name,
        };
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
        System.IO.File.WriteAllText(path, JsonUtility.ToJson(record, true));
    }

    private static PlayableFrameSampler FrameSampler => Object.FindAnyObjectByType<PlayableFrameSampler>();

    public static void PressDepart() => Resolve<LobbyPresenter>().OnDepartClicked();

    public static string StageId => Resolve<StageData>().id;
    public static int ZoneOrder => Resolve<ZoneTravelModel>().CurrentZone.CurrentValue.order;
    public static int ZoneCount => Resolve<StageData>().zones.Length;
    public static int TravelTargetOrder => Resolve<ZoneTravelModel>().Target.CurrentValue?.order ?? 0;
    public static bool IsTraveling => Resolve<ZoneTravelModel>().IsTraveling;
    public static string ZoneLabel => Resolve<UI_ZoneHudView>().Label;
    public static float CameraFocusX => Resolve<TiltedCameraRig>().Focus.x;
    public static float ZoneAnchor(int order) => Zone(order).Anchor;
    private static ZoneData Zone(int order) => Array.Find(Resolve<StageData>().zones, z => z.order == order);
    public static bool AreMembersInZone(int order)
    {
        var zone = Zone(order);
        var members = Resolve<PartyModel>().MemberList;
        var service = Resolve<ZoneTravelService>();
        float scale = Resolve<RunRulesData>().UnitScale;
        for (int i = 0; i < members.Count; i++)
        {
            float x = members[i].Position.x * scale;
            if (x < zone.x || x >= zone.x + zone.length || !members[i].Position.Equals(service.Spot(zone, i))) return false;
        }
        return true;
    }
    public static void ArmZoneArrivalCapture(string kind)
    {
        var capture = new GameObject("Capture zone arrival").AddComponent<PlayableSkillFreeze>();
        capture.When = () => CurrentZoneKind == kind && !IsTraveling;
    }

    public static bool IsZoneBoundaryInView(int order)
    {
        float x = Zone(order).x, z = Resolve<StageData>().LaneCenterZ;
        var point = new Vector3(x, TerrainHeightMath.Sample(Resolve<TerrainHeightGrid>(), x, z), z);
        var screen = Resolve<Camera>().WorldToViewportPoint(point);
        return screen.z > 0 && screen.x >= .25f && screen.x <= .75f;
    }
    public static void ArmBoundaryFreeze(int order) =>
        new GameObject("Zone boundary capture").AddComponent<PlayableZoneBoundaryFreeze>().Arm(order);
    public static bool IsBoundaryFrozen => Object.FindAnyObjectByType<PlayableZoneBoundaryFreeze>()?.FrozenFrame >= 0;
    public static void ReleaseBoundaryFreeze() => Object.FindAnyObjectByType<PlayableZoneBoundaryFreeze>().Release();
    public static bool NotImplemented(string feature) => throw new NotImplementedException($"경로의 다음 단계는 {feature}이 채운다");


    private static UI_ZoneMapView MapView => Resolve<UI_ZoneMapView>();
    private static UI_BattleHudView Hud => Resolve<UI_BattleHudView>();
    public static int WaveCount => Resolve<RunModel>().WaveCount.CurrentValue;
    public static int EnemiesRemaining => Resolve<RunModel>().EnemiesRemaining.CurrentValue;
    public static string HudEnemiesText => Hud.EnemiesText;
    public static string ZoneState(string id) => Resolve<ZoneMapModel>().State(id).ToString();
    public static string CurrentZoneKind => Resolve<ZoneTravelModel>().CurrentZone.CurrentValue.kind;
    public static int MapVisibleCellCount => MapView.Cells.Count(c => c.gameObject.activeInHierarchy);
    public static bool IsMapCellChecked(string id) => MapView.Cells.Single(c => c.ZoneId == id).Checked;
    public static string SelectedMapZone => Resolve<ZoneMapModel>().Selected.CurrentValue;
    public static bool CanPressMapDepart => MapView.DepartButton.isActiveAndEnabled && MapView.DepartButton.IsInteractable();
    public static int MapPreviewWaveCount => MapView.PreviewWaveCount;
    public static int MapMemberHpLineCount => MapView.HpLineCount;
    public static bool IsMapInsideSafeArea => MapView.InsideSafeArea;
    public static bool MapElementsOverlap => MapView.ElementsOverlap;

    private static void Click(UnityEngine.UI.Button button)
    {
        if (!button.isActiveAndEnabled || !button.IsInteractable())
            throw new InvalidOperationException($"Button unavailable: {button.name}");
        button.onClick.Invoke();
    }

    public static void TapMapCell(string id) => Click(MapView.Cells.Single(c => c.ZoneId == id).Button);
    public static void PressMapPrep() => Click(MapView.PrepButton);
    public static void PressPrepToMap() => Click(Resolve<UI_PrepView>().BackToMapButton);
    public static void PressMapDepart() => Click(MapView.DepartButton);
    public static void PressMapAbandon() => Click(MapView.AbandonButton);
    public static void PressPauseAbandon() => Click(Hud.AbandonButton);
    public static void PressPause() => Click(Hud.PauseButton);
    public static bool IsPauseAbandonVisible => Hud.AbandonButton.gameObject.activeInHierarchy;
    public static bool IsPaused => Resolve<RunModel>().IsPaused.CurrentValue;
    public static bool IsAbandoned => Resolve<RunModel>().IsAbandoned.CurrentValue;
    public static string ResultTitle => Resolve<UI_ResultView>().Title;
    public static string ResultClearedZonesText => Resolve<UI_ResultView>().ClearedZonesText;
    public static int BossAliveCount => Resolve<MonsterModel>().MonsterList.Count(m => m.IsAlive && m.Data.Boss != null);
    public static int BossPatternCount(string type) => Resolve<MonsterModel>().BossPatternCount(type);
    public static int RunSeed => Resolve<RunModel>().RunSeed.CurrentValue;

    public static void ReloadWithStage(string id)
    {
        PlayableStageOverride.StageId = id;
        var path = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path,
            new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
    }

    public static void RefreshLayout()
    {
        Canvas.ForceUpdateCanvases();
        foreach (var panel in Object.FindObjectsByType<UI_SafeAreaPanel>(FindObjectsSortMode.None))
        {
            panel.Apply();
        }

        Canvas.ForceUpdateCanvases();
    }

    private static Rect ScreenRect(RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        var canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var a = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
        var b = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
        return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
    }

    private static IEnumerable<RectTransform> ActiveControls(Transform root)
    {
        foreach (var button in root.GetComponentsInChildren<UnityEngine.UI.Button>())
        {
            if (button.isActiveAndEnabled)
            {
                yield return (RectTransform)button.transform;
            }
        }

        foreach (var label in root.GetComponentsInChildren<UnityEngine.UI.Text>())
        {
            if (label.isActiveAndEnabled && !string.IsNullOrEmpty(label.text) &&
                        label.GetComponentInParent<UnityEngine.UI.Button>() == null)
            {
                yield return label.rectTransform;
            }
        }
    }

    private static IEnumerable<RectTransform> HudElements()
    {
        foreach (var control in ActiveControls(Hud.transform.Find("TopBar")))
        {
            yield return control;
        }

        if (IsPauseAbandonVisible)
        {
            yield return (RectTransform)Hud.AbandonButton.transform;
        }

        foreach (var card in Hud.MemberStatusViews)
        {
            if (card.gameObject.activeInHierarchy)
            {
                yield return (RectTransform)card.transform;
            }
        }
    }

    private static bool InsideSafeArea(IEnumerable<RectTransform> controls)
    {
        var elements = controls.Distinct().ToArray();
        if (elements.Length == 0)
        {
            return false;
        }

        var safe = elements[0].GetComponentInParent<UI_SafeAreaPanel>().AppliedSafeArea;
        var rects = elements.Select(ScreenRect).ToArray();
        return rects.Length > 0 && rects.All(r => r.width > 0 && r.height > 0 &&
            r.xMin >= safe.xMin - .01f && r.yMin >= safe.yMin - .01f &&
            r.xMax <= safe.xMax + .01f && r.yMax <= safe.yMax + .01f);
    }

    public static bool IsHudInsideSafeArea => InsideSafeArea(HudElements());
    public static bool IsResultInsideSafeArea => InsideSafeArea(ActiveControls(Resolve<UI_ResultView>().transform));
    public static bool HudElementsOverlap
    {
        get
        {
            var rects = HudElements().Distinct().Select(ScreenRect).ToArray();
            for (int i = 0; i < rects.Length; i++)
                for (int j = i + 1; j < rects.Length; j++)
                    if (rects[i].Overlaps(rects[j])) return true;
            return false;
        }
    }

    private static int _ordersAtArm;
    private static Vector2[] _previousPositions;
    public static int AttackHealCommandsSinceArm => Resolve<CommandModel>().TargetOrderCount - _ordersAtArm;
    public static int CircleMoveAcceptedCount { get; private set; }
    public static float CircleMovedMeters { get; private set; }

    public static void ArmCommandTally()
    {
        _ordersAtArm = Resolve<CommandModel>().TargetOrderCount;
        _previousPositions = Resolve<PartyModel>().MemberList.Select(m => m.Position).ToArray();
        CircleMoveAcceptedCount = 0;
        CircleMovedMeters = 0;
    }

    internal static void GiveCircleMoves()
    {
        var commands = Resolve<CommandModel>();
        var party = Resolve<PartyModel>().MemberList;
        var input = CommandInput;
        var bounds = Resolve<CommandService>().FloorBounds;
        float scale = UnitScale;
        if (_previousPositions == null || _previousPositions.Length != party.Count)
        {
            _previousPositions = party.Select(m => m.Position).ToArray();
        }

        var angle = BattleSeconds * Mathf.PI * .5f;
        for (int i = 0; i < party.Count; i++)
        {
            var member = party[i];
            if (!member.IsAlive)
            {
                continue;
            }

            CircleMovedMeters += Vector2.Distance(_previousPositions[i], member.Position) * scale;
            _previousPositions[i] = member.Position;
            var from = input.MemberCapsule(i).Center;
            for (int turn = 0; turn < 8; turn++)
            {
                float direction = angle + turn * Mathf.PI * .25f;
                var floor = member.Position + new Vector2(Mathf.Sin(direction), Mathf.Cos(direction)) * (1.5f / scale);
                var to = input.GroundScreenPoint(CommandPickMath.ClampToZone(floor, bounds));
                if (input.Resolve(i, from, to, false, out _, out _) != CommandPreview.Move)
                {
                    continue;
                }

                var accepted = commands.MoveOrderCount;
                DragCommand(from, to);
                if (commands.MoveOrderCount > accepted && commands.LastMoveOwner == i)
                {
                    CircleMoveAcceptedCount++;
                }

                break;
            }
        }
    }

    private static CommandInputPresenter CommandInput => Resolve<CommandInputPresenter>();
    private static MemberCommand Order(int i) => Resolve<CommandModel>()[i];
    private static float UnitScale => Resolve<RunRulesData>().UnitScale;
    public static int SelectedMember => Resolve<CommandModel>().SelectedMember.CurrentValue;
    public static string CommandKind(int i) => Order(i).Kind.ToString();
    public static string CommandEndReason(int i) => Order(i).EndReason.ToString();
    public static int CommandTargetMonsterId(int i) => Order(i).Kind == global::CommandKind.Attack ? Order(i).TargetMonsterId : -1;
    public static int CommandTargetMember(int i) => Order(i).Kind is global::CommandKind.Heal or global::CommandKind.Guard ? Order(i).TargetMember : -1;
    public static float CommandDestinationX(int i) => Order(i).DestinationFloor.x * UnitScale;
    public static float CommandDestinationZ(int i) => Order(i).DestinationFloor.y * UnitScale;
    public static float MemberX(int i) => Resolve<PartyModel>().MemberList[i].Position.x * UnitScale;
    public static float MemberZ(int i) => Resolve<PartyModel>().MemberList[i].Position.y * UnitScale;
    public static bool IsMemberAtDestination(int i) => Order(i).Kind == global::CommandKind.Move &&
        Resolve<PartyModel>().MemberList[i].Position.Equals(Order(i).DestinationFloor);
    public static bool IsMemberEngaged(int i) => Resolve<CommandService>().IsEngaged(i);
    public static bool AreAllCommandsNone => Enumerable.Range(0, Resolve<PartyModel>().MemberList.Count)
        .All(i => Order(i).Kind == global::CommandKind.None);
    public static bool IsCommandLineVisible => CommandInput.IsDrawing;
    public static string CommandLinePreview => CommandInput.Preview.ToString();
    public static int LinePreviewMonsterId => CommandInput.PreviewMonsterId;
    public static Vector2 MemberScreenPoint(int i) => CommandInput.MemberCapsule(i).Center;
    public static Vector2 MonsterScreenPointById(int id) => CommandInput.MonsterCapsule(Resolve<MonsterModel>().MonsterList.First(m => m.Id == id)).Center;
    public static Vector2 GroundScreenPoint(float x, float z) => CommandInput.GroundScreenPoint(new Vector2(x,z) / UnitScale);

    public static void TapMemberCard(int i)
    {
        var button = Resolve<UI_BattleHudView>().MemberStatusViews[i].CardButton;
        if (!button.gameObject.activeInHierarchy || !button.interactable) throw new InvalidOperationException("Card unavailable");
        button.onClick.Invoke();
    }

    private static Func<Vector2> _dragPoint;
    public static void BeginCommandDrag(Vector2 px)
    {
        _dragPoint = () => px;
        CommandInput.OnPointerDown(0, px);
    }
    private static void MoveCommandDrag(Func<Vector2> point)
    {
        _dragPoint = point;
        CommandInput.OnPointerMoved(0, point());
    }
    public static void MoveCommandDrag(Vector2 px) => MoveCommandDrag(() => px);
    public static void MoveCommandDragToMonster(int id) => MoveCommandDrag(() => MonsterScreenPointById(id));
    public static void MoveCommandDragToMember(int i) => MoveCommandDrag(() => MemberScreenPoint(i));
    public static void MoveCommandDragToGround(float x, float z) => MoveCommandDrag(() => GroundScreenPoint(x,z));
    public static void EndCommandDrag() => CommandInput.OnPointerUp(0, _dragPoint());
    public static void DragCommand(Vector2 from, Vector2 to) { BeginCommandDrag(from); MoveCommandDrag(to); EndCommandDrag(); }
    public static void ReplayCommandDragToMonster(int member, int id)
    {
        BeginCommandDrag(MemberScreenPoint(member));
        MoveCommandDragToMonster(id);
    }

    public static IEnumerable<int> CommandableMonsterIds(int i)
    {
        var presenter = CommandInput;
        var frame = Resolve<ViewRulesData>().Frame;
        var screen = new Rect(0, 0, frame.Height * frame.Aspect, frame.Height);
        var origin = MemberScreenPoint(i);
        var floor = Resolve<PartyModel>().MemberList[i].Position;
        foreach (var m in Resolve<MonsterModel>().MonsterList.Where(m => m.CanBeTargeted).OrderBy(m => (m.Position - floor).sqrMagnitude))
        {
            var px = presenter.MonsterCapsule(m).Center;
            if (screen.Contains(px) && presenter.Resolve(i, origin, px, false, out var command, out _) == CommandPreview.Attack &&
                command.TargetMonsterId == m.Id) yield return m.Id;
        }
    }
    public static int NearestCommandableMonsterId(int i) => CommandableMonsterIds(i).DefaultIfEmpty(-1).First();
    public static int PinnedTargetId { get; internal set; } = -1;
    public static bool IsCommandTargetFrozen => PinnedTargetId >= 0 && Time.timeScale == 0;
    public static void ArmCommandTargetFreeze(int i)
    {
        PinnedTargetId = -1;
        new GameObject("Command target capture").AddComponent<PlayableCommandFreeze>().Member = i;
    }
    private static MemberCombatState CombatState(int i) => Resolve<CombatModel>().MemberStateList[i];
    private static BattleItemSlot SkillSlot(int i, int k) => CombatState(i).SkillSlotList.ElementAtOrDefault(k);
    private static UI_SkillButtonView SkillView(int i, int k) => Resolve<UI_BattleHudView>().MemberStatusViews[i].SkillButtonViews[k];
    public static bool IsSkillButtonVisible(int i, int k) => SkillView(i, k).gameObject.activeInHierarchy;
    public static string SkillItemId(int i, int k) => SkillSlot(i, k)?.Item.Id ?? "";
    public static float SkillCooldown(int i, int k) => SkillSlot(i, k)?.SkillCooldown ?? 0;
    public static float SkillCooldownFill(int i, int k) => SkillView(i, k).Fill;
    public static bool IsSkillReady(int i, int k) => SkillSlot(i, k) is { IsSkillQueued: false, SkillCooldown: <= 0 };
    public static int SkillFireCount(int i, int k) => FireCount("skill:" + SkillItemId(i, k));
    public static int BasicAttackFireCount(int i) => FireCount("basic:" + Resolve<PartyModel>().MemberList[i].CharacterId);
    public static string LastSkillReject(int i, int k) => SkillSlot(i, k)?.LastReject.ToString() ?? "";
    public static int CounterAttackCount => Resolve<CombatModel>().CounterAttackCount;
    public static int CounterAttackCountAtArm { get; private set; }
    public static void ArmCounterCount() => CounterAttackCountAtArm = CounterAttackCount;
    public static int MonsterAggroMember(int id) => Resolve<MonsterModel>().MonsterList.FirstOrDefault(m => m.Id == id)?.AggroMember ?? -1;
    public static void TapSkillButton(int i, int k)
    {
        var button = SkillView(i, k).Button;
        if (!button.gameObject.activeInHierarchy || !button.interactable) throw new InvalidOperationException("Skill button unavailable");
        button.onClick.Invoke();
    }

    private static float SkillRange(BattleItemSlot slot) =>
        Resolve<EquipmentStatService>().GetRange(slot.Item, slot.Stats) * slot.Item.Skill.RangeScale;
    public static int SkillPrimaryTargetId(int i, int k)
    {
        var party = Resolve<PartyModel>();
        var slot = SkillSlot(i, k);
        if (slot == null || slot.Item.IsHealMode) return -1;
        return CombatTargetRule.AttackTarget(party.MemberList[i], Order(i), Resolve<MonsterModel>().MonsterList,
            party, SkillRange(slot), true)?.Id ?? -1;
    }
    public static bool HasSkillTarget(int i, int k)
    {
        var slot = SkillSlot(i, k);
        if (slot == null) return false;
        if (!slot.Item.IsHealMode) return slot.Item.Skill.TauntRadius > 0 || SkillPrimaryTargetId(i, k) >= 0;
        var party = Resolve<PartyModel>().MemberList;
        var range = SkillRange(slot);
        return party.Any(m => m.IsAlive && m.Hp < m.MaxHp && Vector2.Distance(m.Position, party[i].Position) <= range);
    }
    private static float BasicRangeMeters(int i)
    {
        var member = Resolve<PartyModel>().MemberList[i];
        return UnitScale * BasicAttackMath.Range(Resolve<CharacterRepository>().Get(member.CharacterId).BasicAttack,
            CombatState(i).Stats, Resolve<CombatRulesRepository>().Rules.RangeUnit);
    }
    private static IEnumerable<Monster> TauntCandidates(int i, int k)
    {
        var primary = SkillPrimaryTargetId(i, k);
        var low = BasicRangeMeters(i) + .3f;
        var high = SkillSlot(i, k).Item.Skill.TauntRadius - .5f;
        var position = Resolve<PartyModel>().MemberList[i].Position;
        foreach (var m in Resolve<MonsterModel>().MonsterList)
        {
            var distance = Vector2.Distance(position, m.Position) * UnitScale;
            if (m.Id != primary && m.CanBeTargeted && distance >= low && distance <= high &&
                !(m.AggroMember == i && m.TauntSeconds > 0)) yield return m;
        }
    }
    public static int TauntCandidateCount(int i) => TauntCandidates(i, 0).Count();
    private static int _member, _slot, _primary, _beforeHit;
    private static HashSet<int> _candidates;
    private static HashSet<DamageNumberEntry> _beforeNumbers;
    private static DamageNumberEntry _number;
    private static MonsterData _primaryData;
    public static void ArmFreezeOnSkillTargets(int i, int k)
    {
        var capture = new GameObject("Capture skill targets").AddComponent<PlayableSkillFreeze>();
        var member = Resolve<PartyModel>().MemberList[i];
        var motion = Resolve<CharacterRepository>().Get(member.CharacterId).Motion;
        var windup = Enum.GetValues(typeof(FacingDirection)).Cast<FacingDirection>().Max(motion.HitSeconds);
        var range = SkillRange(SkillSlot(i, k));
        // Observe a stationary attack with a second monster beyond the damage cone through windup.
        // Keep the original candidate set and check the actual hit and taunt records afterward.
        capture.When = () => IsSkillButtonVisible(i, k) && IsSkillReady(i, k) &&
            !Resolve<CommandModel>().HasMovedThisStep[i] && SkillPrimaryTargetId(i, k) >= 0 &&
            TauntCandidates(i, k).Any(m => Vector2.Distance(member.Position, m.Position) > range + windup * m.Data.Speed);
    }

    public static void ArmSkillCapture(int i, int k)
    {
        _member = i; _slot = k;
        _primary = SkillPrimaryTargetId(i, k);
        _primaryData = Resolve<MonsterModel>().MonsterList.FirstOrDefault(m => m.Id == _primary)?.Data;
        _candidates = new HashSet<int>(TauntCandidates(i, k).Select(m => m.Id));
        _beforeHit = SkillSlot(i, k).SkillHitCount;
        _beforeNumbers = new HashSet<DamageNumberEntry>(Resolve<DamageNumberViewRegistry>().EntryList);
        _number = null;
        new GameObject("Capture skill impact").AddComponent<PlayableSkillFreeze>().When = () => SkillImpactOccurred;
    }
    internal static bool SkillImpactOccurred => SkillSlot(_member, _slot).SkillHitCount > _beforeHit;
    public static bool IsSkillCaptureReady
    {
        get
        {
            if (!SkillImpactOccurred || Time.timeScale != 0) return false;
            _number ??= Resolve<DamageNumberViewRegistry>().EntryList.FirstOrDefault(e => e.MonsterId == _primary && !_beforeNumbers.Contains(e));
            return IsCapturedDamageNumberVisible;
        }
    }
    private static bool VisibleInCamera(Component view)
    {
        if (!view.gameObject.activeInHierarchy) return false;
        var point = Resolve<Camera>().WorldToViewportPoint(view.transform.position);
        return point.z > 0 && point.x >= 0 && point.x <= 1 && point.y >= 0 && point.y <= 1;
    }
    public static bool IsCapturedDamageNumberVisible => _number != null &&
        Resolve<DamageNumberViewRegistry>().EntryList.Contains(_number) && VisibleInCamera(_number.View);
    public static bool PrimaryHitConfirmed => CombatState(_member).LastSkillHitItem == SkillItemId(_member, _slot) &&
        CombatState(_member).LastSkillHit.Contains(_primary);
    public static int TauntProofCount => CombatState(_member).LastSkillTaunt.Count(record => _candidates.Contains(record.Id)
        && record.Id != _primary && !record.WasLockedToSource && record.Distance > BasicRangeMeters(_member)
        && record.Distance <= SkillSlot(_member, _slot).Item.Skill.TauntRadius && Resolve<MonsterModel>().MonsterList.Any(m =>
            m.Id == record.Id && m.IsAlive && m.AggroMember == _member && m.TauntSeconds > 0));
    public static bool CapturedDamageNumberAtExpectedPoint
    {
        get
        {
            if (!IsCapturedDamageNumberVisible) return false;
            var list = Resolve<DamageNumberViewRegistry>().EntryList;
            var rules = Resolve<FeedbackRulesRepository>().Rules.DamageNumber;
            int i = Enumerable.Range(0, list.Count).First(index => list[index] == _number);
            var stack = DamageNumberMotion.GetStackOffsetPx(list, i, rules.FontSizePx);
            var origin = DamageNumberMotion.GetStackOrigin(list, i);
            var source = list.Last(entry => entry.MonsterId == _number.MonsterId);
            if (_primaryData == null) return false;
            var view = Resolve<ViewRulesData>();
            var expectedHead = view.IndicatorPosition(source.AnchorPosition,
                Resolve<MonsterViewFactory>().GetHeadHeight(_primaryData), rules.OffsetPx);
            var cam = Resolve<Camera>();
            if (Vector2.Distance(cam.WorldToScreenPoint(expectedHead), cam.WorldToScreenPoint(origin)) > 1) return false;
            var expected = origin + view.IndicatorOffset(origin,
                new Vector2(stack.x, stack.y + DamageNumberMotion.GetRisePx(_number.Age, rules)));
            return Vector2.Distance(cam.WorldToScreenPoint(expected), cam.WorldToScreenPoint(_number.View.transform.position)) <= 1;
        }
    }
    private static IEnumerable<(Monster, MonsterHpBarView)> VisibleBars()
    {
        var bars = Resolve<MonsterHpBarViewRegistry>();
        foreach (var monster in Resolve<MonsterModel>().MonsterList)
            if (bars.TryGet(monster.Id, out var bar) && VisibleInCamera(bar)) yield return (monster, bar);
    }
    public static int VisibleMonsterHpBarCount => VisibleBars().Count();
    public static bool MonsterHpBarsAboveHeads
    {
        get
        {
            var cam = Resolve<Camera>();
            var view = Resolve<ViewRulesData>();
            var rules = Resolve<FeedbackRulesRepository>().Rules.MonsterHp;
            var count = 0;
            foreach (var (monster, bar) in VisibleBars())
            {
                count++;
                var foot = IsoProjection.FloorToWorldSnapped(monster.Position, UnitScale, view.SinTilt, view.VisualTerrain);
                var head = view.IndicatorPosition(foot, Resolve<MonsterViewFactory>().GetHeadHeight(monster.Data), 0);
                var diff = cam.WorldToScreenPoint(bar.transform.position).y - cam.WorldToScreenPoint(head).y;
                if (diff <= 0 || diff > (rules.OffsetPx + 1) * cam.pixelHeight / 540f + 1) return false;
            }
            return count > 0;
        }
    }
    public static bool AreSkillButtonsInsideCards
    {
        get
        {
            int count = 0;
            foreach (var card in Resolve<UI_BattleHudView>().MemberStatusViews)
            {
                var parent = (RectTransform)card.transform;
                Rect Bounds(Transform child)
                {
                    var corners = new Vector3[4];
                    ((RectTransform)child).GetWorldCorners(corners);
                    var min = parent.InverseTransformPoint(corners[0]);
                    var max = parent.InverseTransformPoint(corners[2]);
                    return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
                }
                foreach (var button in card.SkillButtonViews)
                {
                    if (!button.gameObject.activeInHierarchy) continue;
                    count++;
                    var box = Bounds(button.transform);
                    if (!parent.rect.Contains(box.min) || !parent.rect.Contains(box.max) ||
                        box.Overlaps(Bounds(parent.Find("Name"))) || box.Overlaps(Bounds(parent.Find("HpBar")))) return false;
                }
            }
            return count > 0;
        }
    }
    public static int BotSkillUseCount { get; internal set; }
    private static float _beforeFreeze;
    public static float TimeScaleBeforeFreeze => _beforeFreeze;
    public static void FreezeTime() { if (Time.timeScale > 0) _beforeFreeze = Time.timeScale; Time.timeScale = 0; }
    public static void ReleaseTime() => Time.timeScale = _beforeFreeze;

    public static int BotKillsAtStart { get; internal set; }
    public static int BotAcceptedCommandCount { get; internal set; }
    public static int AddedInputDeviceCount => PlayableCommandDevice.AddedCount;
    public static bool IsDeviceDragDone => AddedInputDeviceCount == 0;
    public static void StartDeviceDrag(string device, Vector2 from, Vector2 to) =>
        new GameObject("Command pointer").AddComponent<PlayableCommandDevice>().Begin(device, () => from, () => to, null);

    public static void StartDeviceDrag(string device, int member, Func<Vector2> destination, CommandPreview expected)
    {
        new GameObject("Command pointer").AddComponent<PlayableCommandDevice>().Begin(device,
            () => MemberScreenPoint(member), destination,
            (from, to) => CommandInput.Resolve(member, from, to, true, out _, out _) == expected);
    }

    public static void PressToLobby() => Resolve<ResultPresenter>().OnToLobbyClicked();

    // 다음 판 설정(게임의 시작 입력). 로비 출발이 이 값을 쓴다
    public static void UseRunSettings(int seed, float enemyCountScale) => Resolve<RunSettingsModel>().Set(seed, enemyCountScale);

    public static void StartBot(BotMode mode)
    {
        var bot = Object.FindAnyObjectByType<PlayableBot>();
        if (bot == null)
        {
            bot = new GameObject(nameof(PlayableBot)).AddComponent<PlayableBot>();
        }

        bot.SetMode(mode);
    }

    public static void StopBot()
    {
        var bot = Object.FindAnyObjectByType<PlayableBot>();
        if (bot != null)
        {
            // 같은 프레임에 StartBot을 다시 부르면 새 봇으로 시작한다.
            bot.SetMode(BotMode.None);
            Object.DestroyImmediate(bot.gameObject);
        }
    }

    internal static T Resolve<T>()
    {
        var scope = Object.FindAnyObjectByType<GameSceneLifetimeScope>();
        if (scope == null || scope.Container == null)
        {
            throw new InvalidOperationException("[PlayableProbe] GameSceneLifetimeScope not found (Play Main.unity first)");
        }

        return scope.Container.Resolve<T>();
    }

}

// 구역 경계에 도달한 프레임을 고정한다.
[DefaultExecutionOrder(32000)]
public sealed class PlayableZoneBoundaryFreeze : MonoBehaviour
{
    private int _order;
    private float _timeScale;
    public int FrozenFrame { get; private set; } = -1;
    public void Arm(int order) { _order = order; _timeScale = Time.timeScale; }
    private void LateUpdate()
    {
        if (FrozenFrame >= 0 || !PlayableProbe.IsTraveling || !PlayableProbe.IsZoneBoundaryInView(_order)) return;
        FrozenFrame = Time.frameCount;
        Time.timeScale = 0;
    }
    public void Release()
    {
        Time.timeScale = _timeScale;
        Destroy(gameObject);
    }
}

[DefaultExecutionOrder(32000)]
public sealed class PlayableCommandFreeze : MonoBehaviour
{
    public int Member;
    private void LateUpdate()
    {
        int enemy = PlayableProbe.NearestCommandableMonsterId(Member);
        if (enemy < 0) return;
        PlayableProbe.PinnedTargetId = enemy;
        PlayableProbe.FreezeTime();
        Destroy(gameObject);
    }
}

[DefaultExecutionOrder(32000)]
public sealed class PlayableSkillFreeze : MonoBehaviour
{
    public Func<bool> When { private get; set; }

    private void LateUpdate()
    {
        if (!When()) return;
        PlayableProbe.FreezeTime();
        Destroy(gameObject);
    }
}

public sealed class PlayableCommandDevice : MonoBehaviour
{
    private InputDevice _device;
    private string _deviceName;
    private Func<Vector2> _origin, _destination;
    private Func<Vector2, Vector2, bool> _canRelease;
    private Vector2 _from;
    private int _frame;
    public static int AddedCount { get; private set; }

    public void Begin(string device, Func<Vector2> origin, Func<Vector2> destination,
        Func<Vector2, Vector2, bool> canRelease)
    {
        _deviceName = device;
        _origin = origin;
        _destination = destination;
        _canRelease = canRelease;
    }

    private void Update()
    {
        if (_frame == 7) { Destroy(gameObject); return; }
        // 장치 추가에 따른 UI 액션 바인딩과 첫 누름을 서로 다른 입력 갱신에서 처리한다.
        if (_device == null)
        {
            _device = _deviceName switch {
                "touch" => InputSystem.AddDevice<Touchscreen>(),
                "mouse" => InputSystem.AddDevice<Mouse>(),
                _ => throw new ArgumentException(_deviceName)
            };
            AddedCount++;
            if (_device is Mouse)
                InputSystem.QueueStateEvent(_device, new MouseState { position = _origin() });
            return;
        }
        // Let the EventSystem consume pointer-up before removing the device.
        if (_frame == 6) { _frame++; return; }
        var to = _destination();
        if (_frame == 0)
        {
            _from = _origin();
            if (_canRelease != null && !_canRelease(_from, to)) return;
        }
        // Wait with the pointer held if a monster crosses the intended ground or ally.
        if (_frame == 5 && _canRelease != null && !_canRelease(_from, to)) return;
        var pos = Vector2.Lerp(_from, to, Mathf.Min(_frame, 4) / 4f);
        if (_device is Touchscreen)
        {
            var phase = _frame == 0 ? UnityEngine.InputSystem.TouchPhase.Began :
                _frame == 5 ? UnityEngine.InputSystem.TouchPhase.Ended : UnityEngine.InputSystem.TouchPhase.Moved;
            InputSystem.QueueStateEvent(_device, new TouchState { touchId = 1, position = pos, phase = phase });
        }
        else InputSystem.QueueStateEvent(_device, new MouseState { position = pos }.WithButton(MouseButton.Left, _frame < 5));
        _frame++;
    }
    private void OnDestroy()
    {
        if (_device == null) return;
        InputSystem.RemoveDevice(_device);
        AddedCount--;
    }
}

public class PlayableBot : MonoBehaviour
{
    private const PlayableProbe.BotMode SupportedModes =
        PlayableProbe.BotMode.Map | PlayableProbe.BotMode.Circle | PlayableProbe.BotMode.Command;

    public PlayableProbe.BotMode Mode => _mode;

    private PlayableProbe.BotMode _mode;
    private float _nextCommand;
    private int _skillMember = -1, _skillFrame, _startingCount;
    private bool _tapped;
    public void SetMode(PlayableProbe.BotMode mode)
    {
        var unsupported = mode & ~SupportedModes;
        if (unsupported != PlayableProbe.BotMode.None)
        {
            GameLogger.LogWarning($"[PlayableBot] Not implemented yet, ignored: {unsupported}");
        }

        if ((mode & PlayableProbe.BotMode.Command) != 0)
        {
            PlayableProbe.BotKillsAtStart = PlayableProbe.Kills;
            PlayableProbe.BotAcceptedCommandCount = 0;
            _skillMember = -1;
            PlayableProbe.BotSkillUseCount = 0;
            _nextCommand = PlayableProbe.BattleSeconds;
        }
        _mode = mode & SupportedModes;
    }

    private void Update()
    {
        var screen = PlayableProbe.Screen;
        if (_skillMember >= 0 && (_mode & PlayableProbe.BotMode.Command) != 0 && screen == nameof(RunPhase.Battle))
        {
            if (_tapped && PlayableProbe.SkillFireCount(_skillMember, 0) > _startingCount)
            {
                PlayableProbe.BotSkillUseCount++;
                _skillMember = -1;
            }
            else if (!_tapped && PlayableProbe.IsSkillButtonVisible(_skillMember, 0))
            {
                if (PlayableProbe.Resolve<UI_BattleHudView>().MemberStatusViews[_skillMember].SkillButtonViews[0].Button.interactable)
                    PlayableProbe.TapSkillButton(_skillMember, 0);
                _tapped = true;
            }
            else if (Time.frameCount > _skillFrame + 3) _skillMember = -1;
        }
        if ((_mode & PlayableProbe.BotMode.Command) != 0 && screen == nameof(RunPhase.Battle) &&
            !PlayableProbe.IsTraveling && PlayableProbe.BattleSeconds >= _nextCommand)
        {
            _nextCommand = PlayableProbe.BattleSeconds + 1;
            GiveCommands();
            if (_skillMember < 0)
            {
                var party = PlayableProbe.Resolve<PartyModel>().MemberList;
                for (int i = 0; i < party.Count; i++)
                {
                    if (!party[i].IsAlive || !PlayableProbe.IsSkillReady(i, 0) || !PlayableProbe.HasSkillTarget(i, 0)) continue;
                    PlayableProbe.TapMemberCard(i);
                    _skillMember = i;
                    _skillFrame = Time.frameCount;
                    _startingCount = PlayableProbe.SkillFireCount(i, 0);
                    _tapped = false;
                    break;
                }
            }
        }
        if ((_mode & PlayableProbe.BotMode.Map) != 0 && screen == nameof(RunPhase.Map) &&
            PlayableProbe.CanPressMapDepart)
            PlayableProbe.PressMapDepart();

        if ((_mode & PlayableProbe.BotMode.Circle) != 0 && screen == nameof(RunPhase.Battle) &&
            !PlayableProbe.IsTraveling && !PlayableProbe.IsPaused)
            PlayableProbe.GiveCircleMoves();
    }

    private static void GiveCommands()
    {
        var party = PlayableProbe.Resolve<PartyModel>().MemberList;
        var rules = PlayableProbe.Resolve<CommandRulesData>();
        var characters = PlayableProbe.Resolve<CharacterRepository>();
        for (int i = 0; i < party.Count; i++)
        {
            if (!party[i].IsAlive || PlayableProbe.CommandKind(i) != "None") continue;
            int ally = -1;
            if (rules.ForAlly(characters.Get(party[i].CharacterId).Role) == CommandKind.Heal)
                ally = Enumerable.Range(0, party.Count).Where(j => j != i && party[j].IsAlive && party[j].Hp < .7f * party[j].MaxHp)
                    .OrderBy(j => party[j].Hp / party[j].MaxHp).DefaultIfEmpty(-1).First();
            int enemy = ally < 0 ? PlayableProbe.NearestCommandableMonsterId(i) : -1;
            if (ally < 0 && enemy < 0) continue;
            PlayableProbe.BeginCommandDrag(PlayableProbe.MemberScreenPoint(i));
            if (ally >= 0) PlayableProbe.MoveCommandDragToMember(ally);
            else PlayableProbe.MoveCommandDragToMonster(enemy);
            PlayableProbe.EndCommandDrag();
            if (ally >= 0 ? PlayableProbe.CommandKind(i) == "Heal" && PlayableProbe.CommandTargetMember(i) == ally :
                PlayableProbe.CommandKind(i) == "Attack" && PlayableProbe.CommandTargetMonsterId(i) == enemy)
                PlayableProbe.BotAcceptedCommandCount++;
        }
    }

}

// 판정용 프레임 시간·적 수·그리기 호출 표본(F6 기획서 H절 MarkFrameStats, 그림 넣기 기획서 I절). 표시 뒤 매 프레임
// Time.unscaledDeltaTime, 살아 있는 몬스터 수, 직전 프레임의 UnityStats.drawCalls(Unity 6.4에는 batches가 없다)·setPassCalls를 모은다
public class PlayableFrameSampler : MonoBehaviour
{
    private const float Percentile = 0.95f;

    private readonly List<float> _frameMsList = new();
    private readonly List<float> _batchesList = new();
    private readonly List<float> _setPassCallsList = new();
    private readonly List<float> _sortedList = new();
    private bool _isMarked;

    public int SampleCount => _frameMsList.Count;
    public int EnemyPeak { get; private set; }
    public float FrameMsP95 => GetP95(_frameMsList);
    public float BatchesP95 => GetP95(_batchesList);
    public float SetPassCallsP95 => GetP95(_setPassCallsList);

    public void Mark()
    {
        _frameMsList.Clear();
        _batchesList.Clear();
        _setPassCallsList.Clear();
        EnemyPeak = 0;
        _isMarked = true;
    }

    private void Update()
    {
        if (!_isMarked || PlayableProbe.Screen != nameof(RunPhase.Battle))
        {
            return;
        }

        _frameMsList.Add(Time.unscaledDeltaTime * 1000f);
        _batchesList.Add(UnityEditor.UnityStats.drawCalls);
        _setPassCallsList.Add(UnityEditor.UnityStats.setPassCalls);
        EnemyPeak = Mathf.Max(EnemyPeak, PlayableProbe.EnemyCount);
    }

    // 가장 가까운 순위(ceil(n × p)번째), 표본 없으면 −1
    private float GetP95(List<float> sampleList)
    {
        if (sampleList.Count == 0)
        {
            return -1f;
        }

        _sortedList.Clear();
        _sortedList.AddRange(sampleList);
        _sortedList.Sort();
        return _sortedList[Mathf.Clamp(Mathf.CeilToInt(_sortedList.Count * Percentile) - 1, 0, _sortedList.Count - 1)];
    }
}

// 판정용 예고 그림 표본(쓰러짐·예고 T2·T3). 표시 뒤 매 프레임 산 몬스터의 예고 그림 표시를 보고, 몬스터마다 표시 시작 시각(게임 시간)을 적는다.
// 예고가 끝나면(평소 그림으로 돌아오거나 몬스터가 사라짐) 그 그림 이름별로 표시 시간·끝난 수·돌아온 수를 모은다. 흔들림은 표시 중 몸 x 오프셋(픽셀)의 종류.
public class PlayableWarningSampler : MonoBehaviour
{
    private const string CloneSuffix = "(Clone)";

    private readonly Dictionary<int, (string spriteName, float startTime)> _shownDict = new();
    private readonly Dictionary<string, (int ended, int returned, float maxSeconds)> _resultDict = new();
    private readonly Dictionary<string, HashSet<int>> _shakeOffsetSetDict = new();
    private readonly HashSet<int> _seenIdSet = new();
    private readonly List<int> _endedIdList = new();
    private readonly System.Text.StringBuilder _logBuilder = new();
    private bool _isMarked;
    private float _pauseAtUnscaledTime = -1f;

    public string Log => _logBuilder.ToString();

    public void AdvanceGameTime(float seconds)
    {
        _pauseAtUnscaledTime = Time.unscaledTime + seconds;
        Time.timeScale = 1f;
    }

    public void Mark()
    {
        _shownDict.Clear();
        _resultDict.Clear();
        _shakeOffsetSetDict.Clear();
        _logBuilder.Clear();
        _isMarked = true;
    }

    public int GetEndedCount(string spriteName) => _resultDict.TryGetValue(spriteName, out var result) ? result.ended : 0;
    public int GetReturnedCount(string spriteName) => _resultDict.TryGetValue(spriteName, out var result) ? result.returned : 0;
    public float GetMaxSeconds(string spriteName) => _resultDict.TryGetValue(spriteName, out var result) ? result.maxSeconds : -1f;
    public int GetShakeOffsetsSeen(string spriteName) =>
        _shakeOffsetSetDict.TryGetValue(spriteName, out var offsetSet) ? offsetSet.Count : 0;

    private void Update()
    {
        if (_pauseAtUnscaledTime >= 0f && Time.unscaledTime >= _pauseAtUnscaledTime)
        {
            Time.timeScale = 0f;
            _pauseAtUnscaledTime = -1f;
        }

        if (!_isMarked)
        {
            return;
        }

        // 전투가 아니면 몬스터가 모두 치워졌다 — 표시 중이던 예고는 지금 끝난 것으로 센다(다음 전투까지 미루면 정비 시간이 더해진다)
        if (PlayableProbe.Screen != nameof(RunPhase.Battle))
        {
            EndAllShown();
            return;
        }

        var registry = PlayableProbe.Resolve<MonsterViewRegistry>();
        _seenIdSet.Clear();
        foreach (var monster in PlayableProbe.Resolve<MonsterModel>().MonsterList)
        {
            if (!monster.IsAlive || !registry.TryGet(monster.Id, out var view))
            {
                continue;
            }

            _seenIdSet.Add(monster.Id);
            var isShown = _shownDict.TryGetValue(monster.Id, out var shown);
            if (view.IsWarning)
            {
                var spriteName = view.WarningSpriteName.Replace(CloneSuffix, string.Empty);
                if (!isShown)
                {
                    _shownDict.Add(monster.Id, (spriteName, Time.time));
                }

                if (!_shakeOffsetSetDict.TryGetValue(spriteName, out var offsetSet))
                {
                    offsetSet = new HashSet<int>();
                    _shakeOffsetSetDict.Add(spriteName, offsetSet);
                }

                offsetSet.Add(Mathf.RoundToInt(view.BodyOffset.x * Const.PixelsPerUnit));
            }
            else if (isShown)
            {
                EndWarning(monster.Id, shown, true);
            }
        }

        _endedIdList.Clear();
        foreach (var id in _shownDict.Keys)
        {
            if (!_seenIdSet.Contains(id))
            {
                _endedIdList.Add(id);
            }
        }

        foreach (var id in _endedIdList)
        {
            EndWarning(id, _shownDict[id], false);
        }
    }

    private void EndAllShown()
    {
        _endedIdList.Clear();
        _endedIdList.AddRange(_shownDict.Keys);
        foreach (var id in _endedIdList)
        {
            EndWarning(id, _shownDict[id], false);
        }
    }

    private void EndWarning(int monsterId, (string spriteName, float startTime) shown, bool isReturned)
    {
        _shownDict.Remove(monsterId);
        _resultDict.TryGetValue(shown.spriteName, out var result);
        result.ended++;
        result.returned += isReturned ? 1 : 0;
        result.maxSeconds = Mathf.Max(result.maxSeconds, Time.time - shown.startTime);
        _resultDict[shown.spriteName] = result;
        _logBuilder.AppendLine(
            $"{shown.spriteName} monster={monsterId} start={shown.startTime:F3} end={Time.time:F3} shown={Time.time - shown.startTime:F3} returned={isReturned}");
    }
}
// 짧은 효과는 CLI 폴링 주기와 발동 주기가 겹칠 수 있어 프레임 끝에서 포착한다.
[DefaultExecutionOrder(10000)]
public class PlayableEffectSampler : MonoBehaviour
{
    public bool IsCaptured { get; private set; }
    private string _spriteName;
    private string _evidenceDirectory;

    public void Arm(string spriteName, string evidenceDirectory)
    {
        _spriteName = spriteName;
        _evidenceDirectory = evidenceDirectory;
        IsCaptured = false;
    }

    private void LateUpdate()
    {
        if (_spriteName == null || IsCaptured)
        {
            return;
        }

        var count = PlayableProbe.EffectVisibleCount(_spriteName);
        if (count < 1)
        {
            return;
        }

        Time.timeScale = 0f;
        IsCaptured = true;
        var directory = System.IO.Path.GetFullPath(_evidenceDirectory);
        System.IO.Directory.CreateDirectory(directory);
        System.IO.File.AppendAllText(System.IO.Path.Combine(directory, _spriteName + ".txt"),
            $"utc={DateTime.UtcNow:O} frame={Time.frameCount} gameTime={Time.time:F4} visible={count} shown={PlayableProbe.EffectShownCount(_spriteName)}\n");
    }
}
// 실제 게임에서 첫 프레임을 기다린 뒤 1/60s 간격 0.35s를 프레임 끝에서 기록한다.
[DefaultExecutionOrder(11000)]
public class PlayableEffectSequenceSampler : MonoBehaviour
{
    public bool IsCaptured { get; private set; }
    public bool HasAllFrames { get; private set; }
    private string _key;
    private string _prefix;
    private string _directory;
    private int _frameCount;
    private int _ticks;
    private float _oldCaptureDelta;
    private float _oldScale;
    private bool _isArmed;
    private readonly HashSet<int> _seenSet = new();
    private readonly List<int> _seenOrder = new();
    private readonly Dictionary<Sprite, (bool binary, int core)> _pixelDict = new();

    public void Arm(string key, string directory, float seconds)
    {
        StopAllCoroutines();
        RestoreClock();
        var clip = PlayableProbe.EffectClip(key);
        _key = key;
        _prefix = clip.Sprite + "_";
        _frameCount = clip.Frames;
        _ticks = Mathf.RoundToInt(seconds * 60);
        _directory = System.IO.Path.GetFullPath(directory);
        System.IO.Directory.CreateDirectory(_directory);
        _oldCaptureDelta = Time.captureDeltaTime;
        _oldScale = Time.timeScale;
        _isArmed = true;
        IsCaptured = false;
        HasAllFrames = false;
        _seenSet.Clear();
        _seenOrder.Clear();
        Time.captureDeltaTime = 1f / 60f;
        Time.timeScale = 1;
        StartCoroutine(Capture());
    }

    private System.Collections.IEnumerator Capture()
    {
        IEffectFrameSource selected = null;
        var started = false;
        var ended = false;
        var rectangle = new RectInt();
        var recorded = 0;
        var log = new System.Text.StringBuilder("sample,unityFrame,gameTime,frame,sprite,alpha,glowCore,sourceAlphaBinary,visible\n");
        var camera = PlayableProbe.EffectCamera;
        while (_isArmed && recorded < _ticks)
        {
            yield return new WaitForEndOfFrame();
            if (!started)
            {
                foreach (var candidate in PlayableProbe.EffectSources())
                {
                    if (!Matches(candidate) || candidate.FrameNumber != 1 || !HasEnoughFlight(candidate))
                    {
                        continue;
                    }
                    var viewport = camera.WorldToViewportPoint(candidate.ActiveRenderer.bounds.center);
                    if (viewport.z <= 0 || viewport.x <= .05f || viewport.x >= .95f || viewport.y <= .1f || viewport.y >= .9f)
                    {
                        continue;
                    }
                    selected = candidate;
                    started = true;
                    var center = camera.WorldToScreenPoint(candidate.ActiveRenderer.bounds.center);
                    var width = Mathf.Min(640, Screen.width);
                    var height = Mathf.Min(480, Screen.height);
                    rectangle = new RectInt(Mathf.Clamp(Mathf.RoundToInt(center.x - width / 2f), 0, Screen.width - width),
                        Mathf.Clamp(Mathf.RoundToInt(center.y - height / 2f), 0, Screen.height - height), width, height);
                    break;
                }
                if (!started)
                {
                    continue;
                }
            }
            var visible = !ended && Matches(selected);
            if (!visible)
            {
                ended = true;
            }
            var index = visible ? selected.FrameNumber : 0;
            var source = visible ? ReadPixels(selected.SourceSprite) : (binary: true, core: 0);
            var coreIntensity = visible && selected.ActiveRenderer.sharedMaterial.HasProperty("_CoreIntensity") ? selected.ActiveRenderer.sharedMaterial.GetFloat("_CoreIntensity") : 1;
            var core = coreIntensity > 2 ? source.core : 0;
            if (visible)
            {
                _seenSet.Add(index);
                if (_seenOrder.Count == 0 || _seenOrder[_seenOrder.Count - 1] != index)
                {
                    _seenOrder.Add(index);
                }
            }
            var alpha = visible ? Mathf.RoundToInt(selected.Alpha * 255) : 0;
            log.AppendLine($"{recorded},{Time.frameCount},{Time.time:F6},{index},{(visible ? selected.SourceSprite.name : "none")},{alpha},{core},{source.binary},{(visible ? 1 : 0)}");
            var full = ScreenCapture.CaptureScreenshotAsTexture();
            var crop = new Texture2D(rectangle.width, rectangle.height, TextureFormat.RGBA32, false);
            crop.SetPixels(full.GetPixels(rectangle.x, rectangle.y, rectangle.width, rectangle.height));
            crop.Apply();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(_directory, $"{recorded:D3}.png"), crop.EncodeToPNG());
            Object.Destroy(full);
            Object.Destroy(crop);
            recorded++;
        }
        HasAllFrames = _seenOrder.Take(_frameCount).SequenceEqual(Enumerable.Range(1, _frameCount));
        System.IO.File.WriteAllText(System.IO.Path.Combine(_directory, "frames.csv"), log.ToString());
        System.IO.File.WriteAllText(System.IO.Path.Combine(_directory, "state.txt"),
            $"key={_key} samples={recorded} expectedFrames={_frameCount} seen={string.Join(",", _seenSet.OrderBy(i=>i))} hasAllFrames={HasAllFrames}\n");
        RestoreClock();
        Time.timeScale = 0f; // Keep the measured frame stable until the next sampler is armed.
        IsCaptured = true;
    }

    // A real projectile that hits its target before frame N cannot evidence a full clip.
    // Select a new flight with enough remaining range; never extend its actual lifetime.
    private bool HasEnoughFlight(IEffectFrameSource source)
    {
        if (source is not ProjectileView projectileView || _frameCount <= 1) { return true; }
        var registry = PlayableProbe.Resolve<ProjectileViewRegistry>();
        var clip = PlayableProbe.EffectClip(_key);
        var seconds = (_frameCount - 1f) / clip.Fps + 1f / 30f;
        foreach (var projectile in PlayableProbe.Resolve<CombatModel>().ProjectileList)
        {
            if (!registry.TryGetProjectile(projectile.Id, out var view) || view != projectileView) { continue; }
            var remaining = projectile.Range - projectile.Traveled;
            if (projectile.IsExplosion) { remaining = Mathf.Min(remaining, Vector2.Distance(projectile.Position, projectile.TargetPosition)); }
            return remaining > projectile.Speed * seconds;
        }
        return false;
    }

    private bool Matches(IEffectFrameSource source) => source != null && source.IsShown
        && source.SourceSprite != null && source.SourceSprite.name.StartsWith(_prefix, StringComparison.Ordinal);

    private static int FrameNumber(Sprite sprite)
    {
        var name = sprite.name.Replace("(Clone)", string.Empty);
        return int.Parse(name.Substring(name.LastIndexOf('_') + 1));
    }

    private (bool binary, int core) ReadPixels(Sprite sprite)
    {
        if (_pixelDict.TryGetValue(sprite, out var info))
        {
            return info;
        }
        var rect = sprite.textureRect;
        var texture = sprite.texture;
        var target = RenderTexture.GetTemporary((int)rect.width, (int)rect.height, 0, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        var readback = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
        try
        {
            Graphics.Blit(texture, target, new Vector2(rect.width / texture.width, rect.height / texture.height), new Vector2(rect.x / texture.width, rect.y / texture.height));
            RenderTexture.active = target;
            readback.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            readback.Apply();
            var binary = true;
            var core = 0;
            foreach (var color in readback.GetPixels32())
            {
                binary &= color.a == 0 || color.a == 255;
                var max = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
                var min = Mathf.Min(color.r, Mathf.Min(color.g, color.b));
                if (color.a == 255 && max >= .96f * 255 && (max - min) / Mathf.Max(1f, max) < .12f)
                {
                    core++;
                }
            }
            info = (binary, core);
            _pixelDict.Add(sprite, info);
            return info;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(readback);
        }
    }

    private void RestoreClock()
    {
        if (_isArmed)
        {
            Time.captureDeltaTime = _oldCaptureDelta;
            Time.timeScale = _oldScale;
            _isArmed = false;
        }
    }
    private void OnDestroy() => RestoreClock();
}

[DefaultExecutionOrder(12000)]
public class PlayableBattleFxSampler : MonoBehaviour
{
    public bool IsReady { get; private set; }
    private bool _isArmed;
    public void Arm()
    {
        IsReady = false;
        _isArmed = true;
        Time.timeScale = 1;
    }
    private void LateUpdate()
    {
        if (_isArmed && PlayableProbe.PauseAtBattleEffects())
        {
            IsReady = true;
            _isArmed = false;
        }
    }
}

// Eight ordered samples during continuous normal-service movement across the hill fixture.
#endif
