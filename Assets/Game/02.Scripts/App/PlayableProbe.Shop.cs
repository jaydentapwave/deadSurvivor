#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class PlayableProbe
{
    private static ShopModel Shop => Resolve<ShopModel>();
    private static UI_ShopView ShopView => Resolve<UI_ShopView>();
    private static ProgressModel Progress => Resolve<ProgressModel>();

    public static bool IsTempSave
    {
        get
        {
            string directory = UnityEditor.SessionState.GetString("Playable.SaveDir", "");
            if (directory.Length == 0)
            {
                return false;
            }
            if (Screen == "OutGame")
            {
                var entry = Resolve<OutGamePresenter>();
                return entry.PreviewDirectory == LabProfile.Directory(directory, LabMode.Command);
            }
            return Resolve<SaveService>().FirstAccessDirectory == directory;
        }
    }

    public static int SoulStones => Progress.SoulStones.CurrentValue;
    public static int RunSoulStones => Resolve<RunModel>().RunSoulStones.CurrentValue;
    public static int LastSoulGain => Resolve<RunModel>().LastSoulGain;
    public static string ResultSoulText => Resolve<UI_ResultView>().SoulText;
    public static string ResultButtonText => Resolve<UI_ResultView>().ButtonText;

    public static void PressResultNext() => Click(Resolve<UI_ResultView>().ToLobbyButton);
    public static bool LastMoveSucceeded { get; private set; }
    public static int MoveMember { get; private set; }
    public static int BeforeMoveCount { get; private set; }

    public static int EquippedCount(int member) => Resolve<PartyModel>().MemberList[member].EquippedItemIdList.Count;
    public static void MoveFirstItemToOtherMember()
    {
        var bags = Resolve<BagModel>();
        var source = bags.GetBag(0)[0];
        var service = Resolve<BagService>();
        var rules = Resolve<BagRulesRepository>().Rules;
        LastMoveSucceeded = false;
        for (int member = 1; member < bags.MemberCount; member++)
        {
            for (int rotation = 0; rotation < 4; rotation++)
            {
                for (int y = 0; y < rules.BagHeight; y++)
                {
                    for (int x = 0; x < rules.BagWidth; x++)
                    {
                        if (!service.CanPlace(bags, source.Uid, member, x, y, rotation))
                        {
                            continue;
                        }

                        BeforeMoveCount = BagItemCount(member);
                        PressDrop(source.Uid, rotation, BagTarget.Cell(member, x, y));
                        MoveMember = member;
                        LastMoveSucceeded = bags.GetBag(member).Any(i => i.Uid == source.Uid);
                        return;
                    }
                }
            }
        }
    }

    public static int ShopSlotCount => Shop.Slots.Count;
    public static bool ShopHasEveryPartyRole => Resolve<PartyModel>().MemberList.All(m => Shop.Slots.Any(s => Resolve<ItemRepository>().Get(s.ItemId).Role == Resolve<CharacterRepository>().Get(m.CharacterId).Role));
    public static int ShopBonusSlotGrade => Shop.Slots.Last(s => s.Bonus).Grade;
    public static string ShopSoulText => ShopView.WalletText;
    public static bool IsPrepInsideSafeArea
    {
        get
        {
            var prep = Resolve<UI_PrepView>();
            return InsideSafeArea(prep.BagViews.Select(v => (RectTransform)v.transform)
                .Concat(new[] { (RectTransform)prep.ItemInfoView.transform, (RectTransform)prep.CancelButton.transform,
                    (RectTransform)prep.BackToMapButton.transform }));
        }
    }
    public static bool IsShopInsideSafeArea => InsideSafeArea(ShopView.VisibleElements);

    public static bool ShopElementsOverlap
    {
        get
        {
            var rects = ShopView.VisibleElements.Select(ScreenRect).ToArray();
            return rects.SelectMany((r, i) => rects.Skip(i + 1).Select(r.Overlaps)).Any(overlap => overlap);
        }
    }

    public static int ArmedSoulStones { get; private set; }

    public static void ArmShopTally() => ArmedSoulStones = SoulStones;
    public static void TapShopTab(int index) => Click(ShopView.Tabs[index]);
    public static void TapShopSlot(int index) => Click(ShopView.Slots[index]);
    public static int ShopSelectedTab => Shop.Member;
    public static int MemberWithMostFreeCells => Enumerable.Range(0, Resolve<BagModel>().MemberCount).OrderBy(i => Resolve<BagModel>().GetBag(i).Sum(item => Resolve<ItemRepository>().Get(item.ItemId).Shape.Count)).First();
    public static int CheapestAffordableNewSlot => Enumerable.Range(0, ShopSlotCount).Where(i => !Shop.Slots[i].Sold && Shop.Slots[i].Price <= SoulStones && !HasItem(Shop.Slots[i].ItemId)).OrderBy(i => Shop.Slots[i].Price).First();

    public static bool HasItem(string id) => Progress.Snapshot().heroes.Any(h => h.items.Any(i => i.itemId == id));
    public static int LastBuySlot { get; private set; }
    public static int LastBuyPrice { get; private set; }
    public static string LastBoughtItemId { get; private set; }
    public static string LastBuyResult => Shop.LastResult.ToString();

    public static bool IsShopSlotSold(int index) => Shop.Slots[index].Sold;
    public static void PressShopBuy()
    {
        LastBuySlot = Shop.SelectedSlot;
        var slot = Shop.Slots[LastBuySlot];
        LastBuyPrice = slot.Price;
        LastBoughtItemId = slot.ItemId;
        Click(ShopView.Buy);
    }

    private static PlayableCommandDevice _bagMouse;
    private static int _dragUid, _sourceMember, _targetMember;
    private static Vector2Int _sourceCell, _targetCell;

    public static void BuyDragSupport()
    {
        int slot = Enumerable.Range(0, ShopSlotCount).First(i =>
            Resolve<ItemRepository>().Get(Shop.Slots[i].ItemId).Mode == ItemMode.Passive &&
            Shop.Slots[i].Price <= SoulStones && !HasItem(Shop.Slots[i].ItemId));
        TapShopTab(Enumerable.Range(0, Resolve<PartyModel>().MemberList.Count).First(i => Resolve<PartyModel>().MemberList[i].IsAlive));
        TapShopSlot(slot);
        PressShopBuy();
        EquipLabSupport(Shop.Member);
    }

    private static void EquipLabSupport(int member)
    {
        if (Shop.LastResult != ShopResult.NewItem) return;
        using var copy = Resolve<BagModel>().CreateCopy();
        var held = copy.Waiting.Single(w => w.Uid == Shop.SelectedUid);
        if (!Resolve<ShopService>().PreviewSupport(copy, member, Shop.Slots[LastBuySlot], out var sample))
            throw new InvalidOperationException("보조품을 장착할 칸이 없습니다");
        ShopView.Waiting.ReportPressed(held.Uid);
        ShopView.Waiting.ReportDragStarted(held.Uid);
        ShopView.Waiting.ReportDropped(BagTarget.Cell(member, sample.X, sample.Y));
        if (Shop.LastResult != ShopResult.Moved) throw new InvalidOperationException("공용 보조품 장착 실패");
    }

    public static void TapPrepWeapon()
    {
        var view = Resolve<UI_PrepView>().BagViews[0];
        var weapon = Resolve<ShopService>().EquippedWeapon(0);
        var cells = new System.Collections.Generic.List<Vector2Int>();
        BagRules.GetItemCells(weapon, Resolve<ItemRepository>(), cells);
        var cell = view.GetCellGraphic(cells[0].y * 4 + cells[0].x).GetComponentInParent<UI_BagCellView>();
        var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        cell.OnPointerDown(pointer);
        cell.OnPointerUp(pointer);
        if (Resolve<BagPresenter>().PickedUid != weapon.Uid) throw new InvalidOperationException("정비 무기 선택 실패");
    }

    public static void BeginBagMouse(bool weapon)
    {
        var bags = Resolve<BagModel>();
        var party = Resolve<PartyModel>().MemberList;
        var views = Screen == "Shop" ? ShopView.Bags : Resolve<UI_PrepView>().BagViews;
        var items = Resolve<ItemRepository>();
        var item = Enumerable.Range(0, bags.MemberCount).Where(i => party[i].IsAlive)
            .SelectMany(i => bags.GetBag(i)).First(v => weapon ? items.Get(v.ItemId).Mode != ItemMode.Passive : v.ItemId == LastBoughtItemId);
        bags.FindItem(item.Uid, out _sourceMember);
        _dragUid = item.Uid;
        _sourceCell = new Vector2Int(item.X, item.Y);
        _targetMember = Enumerable.Range(0, bags.MemberCount).First(i => i != _sourceMember && party[i].IsAlive);
        var empty = Enumerable.Range(0, 16).First(i => BagRules.Fits(bags.GetBag(_targetMember), item.Uid,
            items.Get(item.ItemId).Shape, item.Rotation, i % 4, i / 4, items, 4, 4, out _));
        _targetCell = new Vector2Int(empty % 4, empty / 4);
        var cells = new System.Collections.Generic.List<Vector2Int>();
        BagRules.GetCells(items.Get(item.ItemId).Shape, item.Rotation, cells);
        var offset = cells.Last();
        // 칸 중앙의 그림 바깥, 오른쪽 경계 한 단위 안쪽에서 집고 놓는다.
        Vector2 Point(int member, Vector2Int cell)
        {
            var graphic = views[member].GetCellGraphic(cell.y * 4 + cell.x);
            var rect = (RectTransform)graphic.GetComponentInParent<UI_BagCellView>().transform;
            var bounds = ScreenRect(rect);
            return new Vector2(bounds.xMax - bounds.width / rect.rect.width, bounds.center.y);
        }
        _bagMouse = new GameObject("Bag mouse").AddComponent<PlayableCommandDevice>();
        _bagMouse.HoldBeforeRelease = true;
        _bagMouse.Begin("mouse", () => Point(_sourceMember, _sourceCell + offset),
            () => Point(_targetMember, _targetCell + offset), null);
    }

    public static bool BagPreviewVisible
    {
        get
        {
            var views = Screen == "Shop" ? ShopView.Bags : Resolve<UI_PrepView>().BagViews;
            var mark = BagCellMark.Valid;
            return views[_targetMember].GetComponentsInChildren<UI_BagCellView>().Any(c => c.Mark == mark);
        }
    }

    public static void ReleaseBagMouse() => _bagMouse.HoldBeforeRelease = false;
    public static bool BagMouseResult()
    {
        if (!IsDeviceDragDone) return false;
        var bags = Resolve<BagModel>();
        var item = bags.FindItem(_dragUid, out int owner);
        int expected = _targetMember;
        var cell = _targetCell;
        if (item == null || owner != expected || item.X != cell.x || item.Y != cell.y) return false;
        var root = UnityEditor.SessionState.GetString("Playable.SaveDir", "");
        var save = Resolve<SaveService>();
        if (root.Length == 0 || save.FirstAccessDirectory != LabProfile.Directory(root, LabProfile.Active)) return false;
        string id = Resolve<PartyModel>().MemberList[owner].CharacterId;
        var heroes = save.Load().heroes;
        return heroes.SelectMany(h => h.items).Count(v => v.uid == _dragUid) == 1 &&
            heroes.Single(h => h.characterId == id).items.Any(v => v.uid == _dragUid && v.x == cell.x && v.y == cell.y);
    }

    public static int SellTargetMember { get; private set; }
    public static int SellTargetUid { get; private set; }
    public static string SellTargetItemId { get; private set; }
    public static bool ArmedSellTargetOwned { get; private set; }
    public static int LastSellPrice { get; private set; }

    public static void ArmSellTarget(string exceptId)
    {
        var bags = Resolve<BagModel>();
        var target = Enumerable.Range(0, bags.MemberCount).SelectMany(i => bags.GetBag(i)).First(i => i.ItemId != exceptId);
        bags.FindItem(target.Uid, out var owner);
        SellTargetMember = owner;
        SellTargetUid = target.Uid;
        SellTargetItemId = target.ItemId;
        ArmedSellTargetOwned = bags.GetBag(owner).Any(i => i.Uid == target.Uid && i.ItemId == target.ItemId);
        LastSellPrice = Resolve<ShopService>().SalePrice(target.Grade);
    }

    public static void TapShopBagItem(int uid)
    {
        var bag = Resolve<BagModel>();
        var item = bag.FindItem(uid, out int owner);
        if (owner != Shop.Member)
        {
            throw new InvalidOperationException("선택한 대원의 배낭에 없는 아이템");
        }

        var occupied = new System.Collections.Generic.List<Vector2Int>();
        BagRules.GetItemCells(item, Resolve<ItemRepository>(), occupied);
        var first = occupied[0];
        int index = first.y * Resolve<BagRulesRepository>().Rules.BagWidth + first.x;
        var cell = ShopView.Bag.GetCellGraphic(index).GetComponentInParent<UI_BagCellView>();
        cell.OnPointerDown(new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current));
    }

    public static void PressShopSell() => Click(ShopView.Sell);
    public static void FinishFieldLoot()
    {
        if (!FreeTempProfile || Screen != "Shop") throw new InvalidOperationException("임시 원정 전리품 화면이 필요합니다");
        PressShopToMap();
        var confirm = GameObject.Find("ConfirmClear");
        if (confirm != null) Click(confirm.GetComponent<UnityEngine.UI.Button>());
    }

    public static void PressShopToMap() => Click(ShopView.Leave);
    public static int SceneLoadCount { get; private set; }
    public static int ArmedSceneLoadCount { get; private set; }

    private static void CountLoad(Scene scene, LoadSceneMode mode) => SceneLoadCount++;
    public static void ArmSceneLoadCount()
    {
        SceneManager.sceneLoaded -= CountLoad;
        SceneManager.sceneLoaded += CountLoad;
        ArmedSceneLoadCount = SceneLoadCount;
    }

    public static int HeroLevel(int i) => Progress.Hero(Resolve<CharacterRepository>().CharacterDataList[i].Id).level;
    public static string LobbyCardName(int i) => Resolve<UI_LobbyView>().CardName(i);
    public static string ExpectedLobbyCardName(int i) => $"{Resolve<CharacterRepository>().CharacterDataList[i].Name} Lv {HeroLevel(i)}";
    public static string ArmedLobbyCardName { get; private set; }
    public static int ArmedHeroLevel { get; private set; }

    public static void ArmPersistCheck()
    {
        ArmShopTally();
        ArmedHeroLevel = HeroLevel(0);
        ArmedLobbyCardName = LobbyCardName(0);
    }
}
#endif
