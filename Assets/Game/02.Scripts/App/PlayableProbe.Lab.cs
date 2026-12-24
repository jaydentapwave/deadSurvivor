#if UNITY_EDITOR
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public static partial class PlayableProbe
{
    public static Vector2 FreeMoveGroundPoint(int member)
    {
        var from = MemberScreenPoint(member);
        var origin = Resolve<PartyModel>().MemberList[member].Position;
        var bounds = Resolve<CommandService>().FloorBounds;
        foreach (float meters in new[] { 3f, 5f, 7f })
        {
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4;
                var floor = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (meters / UnitScale);
                if (!bounds.Contains(floor)) continue;
                var point = CommandInput.GroundScreenPoint(floor);
                if (UI_SafeAreaPanel.CurrentSafeArea.Contains(point) &&
                    CommandInput.Resolve(member, from, point, true, out _, out _) == CommandPreview.Move)
                    return point;
            }
        }
        throw new InvalidOperationException("드래그할 빈 이동 지점을 찾지 못했습니다.");
    }

    public static void TraceNextAutoZone()
    {
        if (!IsTempSave) throw new InvalidOperationException("판정용 저장이 필요합니다");
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += AttachTrace;
    }

    private static void AttachTrace(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= AttachTrace;
        Resolve<RunSettingsModel>().Set(101, 1);
        new GameObject("Auto zone trace").AddComponent<AutoZoneTrace>();
    }

    public static void SeedNextLabRun(int seed)
    {
        if (!IsTempSave) throw new InvalidOperationException("판정용 저장이 필요합니다");
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnLoad;
        void OnLoad(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnLoad;
            UseRunSettings(seed, 1);
        }
    }

    public static bool ResultPointerConfirmed { get; private set; }

    public static void ArmResultPointer()
    {
        ResultPointerConfirmed = false;
        var result = Resolve<UI_ResultView>();
        var probe = result.gameObject.AddComponent<LabResultPointerProbe>();
        probe.Confirm = () => ResultPointerConfirmed = ResultButtonReceivesPointer();
    }

    private static bool ResultButtonReceivesPointer()
    {
        var button = Resolve<UI_ResultView>().ToLobbyButton;
        var events = UnityEngine.EventSystems.EventSystem.current;
        var point = new UnityEngine.EventSystems.PointerEventData(events) { position = ScreenRect((RectTransform)button.transform).center };
        var hits = new List<UnityEngine.EventSystems.RaycastResult>();
        events.RaycastAll(point, hits);
        return button.interactable && hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == button;
    }

    public static bool AdvanceToLabDefeat()
    {
        string root = UnityEditor.SessionState.GetString("Playable.SaveDir", "");
        if (root.Length == 0 || LabProfile.Active != LabMode.Command ||
            Resolve<SaveService>().FirstAccessDirectory != LabProfile.Directory(root, LabMode.Command))
            throw new InvalidOperationException("명령 시험판 임시 저장이 필요합니다");
        if (Screen == "SkillChoice" && LabShows("Choice0")) PressLab("Choice0");
        else if (Screen == "Shop") PressShopToMap();
        else if (Screen == "Map" && CanPressMapDepart) PressMapDepart();
        return Screen == "Result" && Outcome == "Lose" && AliveCount == 0 && !IsAbandoned;
    }

    // 실제 결과를 찍은 뒤 표시용 사본에 대원별 최장 이름 3·3·2·2개를 넣는다.
    public static void ShowLongestSkillRecord()
    {
        var view = Resolve<UI_ResultView>();
        var text = view.transform.Find("Box/LevelUp").GetComponent<Text>();
        var lab = Resolve<RunService>().Lab;
        var settings = text.GetGenerationSettings(Vector2.zero);
        var names = lab.PassivesByOrder.GroupBy(p => p.characterId).SelectMany(group =>
            group.Select(p => lab.Text("recordRank", lab.Text(p.id + ".name"), 3))
                .OrderByDescending(name => text.cachedTextGeneratorForLayout.GetPreferredWidth(name, settings))
                .Take(group.Key == "bruno" || group.Key == "lena" ? 3 : 2));
        text.text = lab.Text("recordSkills", string.Join(" · ", names));
    }

    public static bool FullSkillRecordFits()
    {
        Canvas.ForceUpdateCanvases();
        var view = Resolve<UI_ResultView>();
        var text = view.transform.Find("Box/LevelUp").GetComponent<Text>();
        return text.preferredHeight <= text.rectTransform.rect.height &&
            ScreenRect(text.rectTransform).yMin > ScreenRect((RectTransform)view.ToLobbyButton.transform).yMax;
    }

    public static void PressLabEntry() => Click(GameObject.Find("LabEntry").GetComponent<Button>());
    public static bool LabShows(string button) => GameObject.Find("LabScreen/" + button)?.GetComponent<Button>() != null;
    public static void PressLab(string button) => Click(GameObject.Find("LabScreen/" + button).GetComponent<Button>());
    public static bool FreeTempProfile
    {
        get
        {
            string root = UnityEditor.SessionState.GetString("Playable.SaveDir", "");
            return root.Length > 0 && LabProfile.Free && Resolve<SaveService>().FirstAccessDirectory ==
                LabProfile.Directory(root, LabProfile.Active, LabRuleSet.Free);
        }
    }

    public static int FreeSelections => Progress.Snapshot().choice.serial;
    public static int FreeLearningLevel => Resolve<RunService>().LearningLevel;
    public static float FreeAnchor(int member) => Resolve<CombatModel>().MemberStateList[member].BasicAttack?.Range ?? 0;
    public static bool FreeCardsFit()
    {
        var screen = GameObject.Find("LabScreen");
        if (screen == null) return false;
        var cards = screen.GetComponentsInChildren<Button>().Where(b => b.name.StartsWith("Choice")).ToArray();
        if (cards.Length != 3 || !InsideSafeArea(cards.Select(b => (RectTransform)b.transform))) return false;
        return cards.All(card =>
        {
            var icon = card.transform.Find("Artwork/SkillIcon") as RectTransform;
            var application = card.transform.Find("Application") as RectTransform;
            if (icon == null || application == null) return false;
            var texts = card.GetComponentsInChildren<Text>().Where(t => t.text.Length > 0).ToArray();
            var occupied = new List<Rect> { ScreenRect(icon) };
            foreach (var text in texts)
            {
                var rect = ScreenRect(text.rectTransform);
                if (text.preferredHeight > text.rectTransform.rect.height + 1 || occupied.Any(r => r.Overlaps(rect)))
                    return false;
                occupied.Add(rect);
            }
            return true;
        });
    }

    public static void FreeBuyBow()
    {
        if (!FreeTempProfile) throw new InvalidOperationException("자유 장비 임시 저장이 필요합니다");
        TapShopSlot(Shop.Slots.FindIndex(s => s.ItemId == "longbow" && s.Grade == 0));
        PressShopBuy();
    }

    public static void FreeMove(string itemId, int source, int destination, int cell)
    {
        if (!FreeTempProfile) throw new InvalidOperationException("자유 장비 임시 저장이 필요합니다");
        var model = Resolve<BagModel>();
        var item = (source < 0 ? model.Waiting : model.GetBag(source)).First(w => w.ItemId == itemId);
        var view = source < 0 ? ShopView.Waiting : ShopView.Bags[source];
        view.ReportPressed(item.Uid);
        view.ReportDragStarted(item.Uid);
        view.ReportDropped(BagTarget.Cell(destination, destination < 0 ? cell : cell % 4, destination < 0 ? 0 : cell / 4));
    }

    public static bool FreeOwns(int member, string id) =>
        Progress.Hero(Resolve<PartyModel>().MemberList[member].CharacterId).items.Any(w => w.itemId == id);

    public static void FreeDefeatAttackers()
    {
        if (!FreeTempProfile || Screen != "Battle") throw new InvalidOperationException("자유 장비 검증 전투가 필요합니다");
        var party = Resolve<PartyModel>().MemberList;
        foreach (var member in party.Where(m => m.IsAlive && m.EquippedItemIdList.Any(Resolve<ItemRepository>().Attacks)))
            Resolve<PartyService>().ApplyDamage(member, member.MaxHp * 100);
    }

    public static bool LabCanDepart => GameObject.Find("LabScreen/Depart").GetComponent<Button>().interactable;
    public static bool LabFieldHidden => Resolve<IReadOnlyList<MemberView>>().All(view => !view.gameObject.activeSelf && !view.IsFlashOn);

    // 가장 긴 마력 방벽 설명이 두 번째 구역의 실제 추첨으로 나오게 임시 저장의 추첨 번호만 고정한다.
    public static void PrepareLabCaptureSeed()
    {
        if (!IsTempSave) throw new InvalidOperationException("판정용 저장이 필요합니다");
        var catalog = new LabCatalog(Resolve<ResourceService>());
        var file = new SaveService(Resolve<ISaveFileSystem>(), LabProfile.Directory(SaveService.DefaultDirectory(), LabMode.Command));
        var progress = Resolve<ProgressService>();
        var save = progress.LabSnapshot(file.Load(), catalog);
        var mira = save.heroes.Single(hero => hero.characterId == "mira");
        save.passiveSeed = Enumerable.Range(1,10000).First(seed => catalog.Roll(seed,mira).Any(p => p.id == "manaBarrier"));
        if (file.TrySave(save,out _) != SaveResult.Saved) throw new InvalidOperationException("추첨 번호 저장 실패");
    }

    public static void PreparePassiveCapture()
    {
        if (!IsTempSave) throw new InvalidOperationException("판정용 저장이 필요합니다");
        var catalog = new LabCatalog(Resolve<ResourceService>());
        var file = new SaveService(Resolve<ISaveFileSystem>(), LabProfile.Directory(SaveService.DefaultDirectory(), LabMode.Command));
        var save = Resolve<ProgressService>().LabSnapshot(file.Load(),catalog);
        var sample = new[] { "battleCry", "splitArrow", "spreadingEmber", "protectionPrayer" };
        foreach (string id in sample)
        {
            var row = catalog.PassivesByOrder.Single(p => p.id == id);
            var owner = save.heroes.Single(h => h.characterId == row.characterId);
            owner.level = 2;
            owner.passives = new List<PassiveRank> { new PassiveRank { id = id, rank = 1 } };
        }
        var bruno = save.heroes.Single(h => h.characterId == "bruno");
        save.passiveSeed = Enumerable.Range(1,1000).First(seed => catalog.Roll(seed,bruno).Any(p => p.id == "battleCry"));
        if (file.TrySave(save,out _) != SaveResult.Saved) throw new InvalidOperationException("판정용 저장 실패");
    }

    public static bool CancelKeepsCommandSave(string button)
    {
        if (!IsTempSave) throw new InvalidOperationException("임시 저장이 필요합니다");
        string path = System.IO.Path.Combine(LabProfile.Directory(SaveService.DefaultDirectory(), LabMode.Command), "progress.json");
        var before = System.IO.File.ReadAllBytes(path);
        PressLab(button);
        PressLab("Cancel");
        return LabCanDepart && before.SequenceEqual(System.IO.File.ReadAllBytes(path));
    }

    public static void ArmPassiveCapture(string id)
    {
        var rules = Resolve<LabPassiveCombatRules>();
        var catalog = Resolve<ProgressService>().Lab;
        var row = catalog.PassivesByOrder.Single(p => p.id == id);
        var owner = rules.Owner(row.characterId);
        string name = catalog.Text(id + ".name");
        new GameObject("Capture passive impact").AddComponent<PlayableSkillFreeze>().When = () => owner.PassiveNotice == name;
    }

    public static bool HasPrayerShield => Resolve<PartyModel>().MemberList.Any(m => m.SkillShield > 0);

    public static void ReopenLabEntrance()
    {
        string root = UnityEditor.SessionState.GetString("Playable.SaveDir", "");
        if (root.Length == 0 || LabProfile.Active == LabMode.Main || Resolve<SaveService>().FirstAccessDirectory != LabProfile.Directory(root, LabProfile.Active, LabProfile.Rules))
            throw new InvalidOperationException("판정용 저장이 필요합니다");
        StopBot();
        if (!LabProfile.Switch(LabMode.Main, null, Resolve<ISceneReloader>()))
            throw new InvalidOperationException("입구 전환 실패");
    }

    public static int LabSupportCost { get; private set; }

    public static void BuyLabSupport()
    {
        if (LabProfile.Active != LabMode.Command) throw new InvalidOperationException("명령 전투 상점이 필요합니다");
        var party = Resolve<PartyModel>().MemberList;
        var items = Resolve<ItemRepository>();
        LabSupportCost = 0;
        var slots = Enumerable.Range(0, ShopSlotCount)
            .Where(i => items.Get(Shop.Slots[i].ItemId).Mode == ItemMode.Passive && Shop.Slots[i].Price <= SoulStones)
            .OrderByDescending(i => items.Get(Shop.Slots[i].ItemId).BaseEffect is ItemEffectKind.Attack or ItemEffectKind.Shield or ItemEffectKind.Def);
        foreach (int slot in slots)
        {
            if (Shop.Slots[slot].Price > SoulStones) continue;
            var effect = items.Get(Shop.Slots[slot].ItemId).BaseEffect;
            string recipient = effect switch {
                ItemEffectKind.Heal => "bolt",
                ItemEffectKind.Attack or ItemEffectKind.Haste or ItemEffectKind.ExtraShots or ItemEffectKind.Pierce => "lena",
                ItemEffectKind.Chain or ItemEffectKind.Radius => "mira",
                _ => "bruno"
            };
            foreach (int member in Enumerable.Range(0, party.Count).Where(i => party[i].IsAlive)
                .OrderByDescending(i => party[i].CharacterId == recipient))
            {
                TapShopTab(member);
                TapShopSlot(slot);
                if (!ShopView.Buy.interactable) continue;
                int before = SoulStones;
                PressShopBuy();
                if (!IsShopSlotSold(slot) || LastBuyPrice <= 0 || before - SoulStones != LastBuyPrice)
                    throw new InvalidOperationException("보조품 결제 금액 불일치");
                EquipLabSupport(member);
                LabSupportCost += LastBuyPrice;
                break;
            }
        }
    }

    public static int LabSampleBalance { get; private set; }
    private static string _originalWeapon;
    private static string _sampleWeapon;
    public static bool LabSampleAdded => HasItem(_originalWeapon) && LastBoughtItemId == _sampleWeapon && HasItem(LastBoughtItemId) && IsShopSlotSold(LastBuySlot)
        && LastBuyResult == ShopResult.Moved.ToString() && SoulStones == LabSampleBalance
        && !Progress.WaitingWeapons.Any(w => w.itemId == _sampleWeapon);

    public static void BuyAndDragLabSample()
    {
        PressShopBuy();
        var bags = Resolve<BagModel>();
        var service = Resolve<ShopService>();
        var received = bags.Waiting.LastOrDefault();
        if (LastBuyResult != ShopResult.NewItem.ToString() || received?.ItemId != _sampleWeapon ||
            !Progress.WaitingWeapons.Any(w => w.uid == received.Uid) || HasItem(_sampleWeapon))
            throw new InvalidOperationException("구매 대기 무기 확인 실패");
        int member = service.WeaponOwner(received.ItemId);
        var items = Resolve<ItemRepository>();
        if (!BagRules.FindFirstPlace(bags.GetBag(member), received.Uid, items.Get(received.ItemId).Shape,
            items, Resolve<BagRulesRepository>().Rules, out var p, allowRotation: false))
            throw new InvalidOperationException("장착할 빈칸이 없습니다");
        var device = new GameObject("Lab weapon drag").AddComponent<PlayableCommandDevice>();
        device.Begin("mouse", () => ScreenRect(ShopView.Waiting.GetCellGraphic(received.X).rectTransform).center,
            () => ScreenRect(ShopView.Bags[member].GetCellGraphic(p.y * 4 + p.x).rectTransform).center, null);
    }

    // 임시 프로필에서 지정 아이템이 실제 추첨되는 시드를 찾아 구매 화면을 재현한다.
    public static void SelectLabWeaponSample(string id)
    {
        string root = UnityEditor.SessionState.GetString("Playable.SaveDir", "");
        if (root.Length == 0 || LabProfile.Active != LabMode.Command ||
            Resolve<SaveService>().FirstAccessDirectory != LabProfile.Directory(root, LabMode.Command))
            throw new InvalidOperationException("시험판 판정용 저장이 필요합니다");
        var service = Resolve<ShopService>();
        // 이전 견본만 매각해 다음 견본도 같은 빈 공간에서 시험한다.
        if (_sampleWeapon != null && service.Owned(_sampleWeapon) is BagItem previous)
        {
            service.SelectItem(previous.Uid);
            Click(ShopView.Sell);
            if (HasItem(_sampleWeapon))
            {
                throw new InvalidOperationException(_sampleWeapon);
            }
        }
        _sampleWeapon = id;
        var run = Resolve<RunModel>();
        var zone = Resolve<ZoneTravelModel>().CurrentZone.CurrentValue;
        int previousSeed = run.RunSeed.CurrentValue;
        for (int seed = 1; seed <= 2000; seed++)
        {
            run.SetRunSeed(seed);
            service.OpenLab(zone);
            run.SetRunSeed(previousSeed);
            int index = Shop.Slots.FindIndex(s => s.ItemId == id && s.Grade == 0);
            if (index < 0) continue;
            var next = Progress.Snapshot();
            next.soulStones = 46;
            if (Resolve<ProgressService>().Commit(next) != SaveResult.Saved) throw new InvalidOperationException(id);
            TapShopSlot(index);
            _originalWeapon = service.EquippedWeapon(service.WeaponOwner(id)).ItemId;
            LabSampleBalance = 46 - Shop.Slots[index].Price;
            return;
        }
        throw new InvalidOperationException(id);
    }

    public static bool LabHasBarrier => Resolve<RunService>().Choices.Any(p => p.id == "manaBarrier");
    public static string LabChoosing => Resolve<RunService>().ChoosingHero?.characterId;
}

[DefaultExecutionOrder(32000)]
public sealed class LabResultPointerProbe : MonoBehaviour
{
    public Func<bool> Confirm;
    private void LateUpdate()
    {
        if (Confirm()) Destroy(this);
    }
}

public sealed class AutoZoneTrace : MonoBehaviour
{
    private readonly System.Text.StringBuilder rows = new("time,wave,engaged,kind,id,floorX,floorY,minX,minY,maxX,maxY,inside\n");
    private float sampled = -1;
    private void LateUpdate()
    {
        var run = PlayableProbe.Resolve<RunModel>();
        if (run.Phase.CurrentValue != RunPhase.Battle)
        {
            if (sampled >= 0)
            {
                System.IO.File.WriteAllText("Logs/auto-zone-trace.csv", rows.ToString());
                Destroy(gameObject);
            }
            return;
        }
        float time = run.TotalBattleSeconds.CurrentValue;
        if (time == sampled) return;
        sampled = time;
        var camera = PlayableProbe.Resolve<Camera>();
        var party = PlayableProbe.Resolve<PartyModel>().MemberList;
        var views = PlayableProbe.Resolve<IReadOnlyList<MemberView>>();
        var orders = PlayableProbe.Resolve<CommandModel>();
        var service = PlayableProbe.Resolve<CommandService>();
        bool engaged = Enumerable.Range(0, party.Count).Any(i => orders[i].Kind == CommandKind.Attack && service.IsEngaged(i));
        void Sample(string kind, int id, Vector2 floor, SpriteRenderer renderer)
        {
            var bounds = renderer.localBounds;
            Vector2 lo = Vector2.positiveInfinity, hi = Vector2.negativeInfinity;
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                {
                    var world = renderer.transform.TransformPoint(bounds.center + Vector3.Scale(bounds.extents,new Vector3(x,y,0)));
                    Vector2 uv = camera.WorldToViewportPoint(world);
                    lo = Vector2.Min(lo, uv);
                    hi = Vector2.Max(hi, uv);
                }
            bool inside = lo.x >= 0 && lo.y >= 0 && hi.x <= 1 && hi.y <= 1;
            rows.AppendLine(FormattableString.Invariant($"{time},{run.Wave.CurrentValue},{engaged},{kind},{id},{floor.x},{floor.y},{lo.x},{lo.y},{hi.x},{hi.y},{inside}"));
        }
        for (int i=0; i<party.Count; i++)
            if (party[i].IsAlive) Sample("member", i, party[i].Position, views[i].BodyRenderer);
        var registry = PlayableProbe.Resolve<MonsterViewRegistry>();
        foreach (var enemy in PlayableProbe.Resolve<MonsterModel>().MonsterList)
            if (enemy.CanBeTargeted && registry.TryGet(enemy.Id, out var view))
                Sample("enemy", enemy.Id, enemy.Position, view.BodyRenderer);
    }
}
#endif
