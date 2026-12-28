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

    public static bool StartingWeaponsVisible()
    {
        var views = Resolve<IReadOnlyList<MemberView>>();
        return views.Count >= 4 && views.Take(4).All(view => view.WeaponRenderer != null &&
            view.WeaponRenderer.enabled && view.WeaponRenderer.gameObject.activeInHierarchy && view.WeaponRenderer.sprite != null);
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
    public static bool LabEntryToolsMatch()
    {
        var screen = GameObject.Find("LabScreen");
        return screen != null && LabShows("Reset") && !LabShows("ClearBag") && !LabShows("FontNotice")
            && !screen.GetComponentsInChildren<Text>().Any(label => label.text.Contains("영혼석"));
    }
    public static void PressLab(string button) => Click(GameObject.Find("LabScreen/" + button).GetComponent<Button>());
    public static bool FreeTempProfile
    {
        get
        {
            string root = UnityEditor.SessionState.GetString("Playable.SaveDir", "");
            return root.Length > 0 && LabProfile.Free && Resolve<SaveService>().FirstAccessDirectory ==
                LabProfile.Directory(root, LabProfile.Active);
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

    public static void FreeInspectAttackDrop()
    {
        if (!FreeTempProfile) throw new InvalidOperationException("자유 장비 임시 저장이 필요합니다");
        TapShopSlot(Shop.Slots.FindIndex(s => Resolve<ItemRepository>().Attacks(s.ItemId) && s.Grade == 0));
    }

    public static void FreeMove(string itemId, int source, int destination, int cell)
    {
        if (!FreeTempProfile) throw new InvalidOperationException("자유 장비 임시 저장이 필요합니다");
        var model = Resolve<BagModel>();
        var item = (source < 0 ? model.Waiting : model.GetBag(source)).First(w => w.ItemId == itemId);
        // 분배에서는 개인 배낭 사이만 입력 가능하다. 정비 보관 경계는 서비스 검사로 구분한다.
        if (source < 0 || destination < 0)
        {
            var service = Resolve<ShopService>();
            service.SelectMember(source >= 0 ? source : destination);
            service.TryDrop(item.Uid, destination, destination < 0 ? cell : cell % 4,
                destination < 0 ? 0 : cell / 4, item.Rotation);
            return;
        }
        var view = ShopView.Bags[source];
        view.ReportPressed(item.Uid);
        view.ReportDragStarted(item.Uid);
        view.ReportDropped(BagTarget.Cell(destination, cell % 4, cell / 4));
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

    public static void PreparePassiveCapture()
    {
        if (!IsTempSave) throw new InvalidOperationException("판정용 저장이 필요합니다");
        var catalog = new LabCatalog(Resolve<ResourceService>());
        var file = new SaveService(Resolve<ISaveFileSystem>(), LabProfile.Directory(SaveService.DefaultDirectory(), LabMode.Command));
        var save = Resolve<ProgressService>().LabSnapshot(file.Load(),catalog);
        string[] sample = { "combo", "heavy", "ignite", "steel" };
        for (int i = 0; i < sample.Length; i++)
        {
            var owner = save.heroes.Single(h => h.characterId == catalog.Rules.heroOrder[i]);
            owner.activeCards = new List<string> { sample[i] };
            owner.level = catalog.Rules.GrowthFor(owner.characterId).firstSkillLevel;
            owner.passives = new List<PassiveRank> { new PassiveRank { id = sample[i], rank = 1 } };
        }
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

    public static void ReopenLabEntrance()
    {
        string root = UnityEditor.SessionState.GetString("Playable.SaveDir", "");
        if (root.Length == 0 || LabProfile.Active == LabMode.Main || Resolve<SaveService>().FirstAccessDirectory != LabProfile.Directory(root, LabProfile.Active))
            throw new InvalidOperationException("판정용 저장이 필요합니다");
        StopBot();
        if (!LabProfile.Switch(LabMode.Main, null, SceneReloader.ToOutGame))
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
                if (!IsShopSlotSold(slot) || LastBuyPrice != 0 || before != SoulStones)
                    throw new InvalidOperationException("보조품 수령 후 재화 불일치");
                EquipLabSupport(member);
                LabSupportCost += LastBuyPrice;
                break;
            }
        }
    }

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
#endif
