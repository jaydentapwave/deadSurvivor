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
            return directory.Length > 0 && Resolve<SaveService>().FirstAccessDirectory == directory;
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
