using System;
using System.Collections.Generic;
using System.Linq;
using R3;
using UnityEngine;
using VContainer.Unity;

public sealed partial class ShopPresenter : IInitializable, IDisposable
{
    private readonly ShopModel _shop;
    private readonly ShopService _service;
    private readonly RunModel _run;
    private readonly RunService _flow;
    private readonly ProgressModel _progress;
    private readonly PartyModel _party;
    private readonly BagModel _bags;
    private readonly CharacterRepository _characters;
    private readonly ItemRepository _items;
    private readonly GradeRepository _grades;
    private readonly SpriteAtlasService _sprites;
    private readonly UI_ShopView _view;
    private readonly CompositeDisposable _subscriptions = new();
    public ShopPresenter(ShopModel shop, ShopService service, RunModel run, RunService flow, ProgressModel progress, PartyModel party, BagModel bags, CharacterRepository characters, ItemRepository items, GradeRepository grades, SpriteAtlasService sprites, UI_ShopView view, CombatRulesRepository combatRules)
    {
        _shop = shop;
        _service = service;
        _run = run;
        _flow = flow;
        _progress = progress;
        _party = party;
        _bags = bags;
        _characters = characters;
        _items = items;
        _grades = grades;
        _sprites = sprites;
        _view = view;
        _combatRules = combatRules;
    }

    public void Initialize()
    {
        for (int i = 0; i < _view.Slots.Count; i++)
        {
            int slot = i;
            _view.Slots[i].OnClickAsObservable().Subscribe(_ => _service.SelectSlot(slot)).AddTo(_subscriptions);
        }

        for (int i = 0; i < _view.Tabs.Count; i++)
        {
            int member = i;
            _view.Tabs[i].OnClickAsObservable().Subscribe(_ => _service.SelectMember(member)).AddTo(_subscriptions);
        }

        for (int member = 0; member < _view.Bags.Count; member++)
        {
            var bag = _view.Bags[member];
            bag.Initialize(member, 4);
            BindBag(bag);
        }
        _view.RerollClicked += OnRerollClicked;
        _view.Dismiss += _service.ClearInspection;
        _view.OfferDragged += PreviewOffer;
        _view.OfferDropped += DropOffer;
        _view.Buy.OnClickAsObservable().Subscribe(_ => Buy(_shop.SelectedSlot, _lootTarget)).AddTo(_subscriptions);
        _view.Sell.OnClickAsObservable().Subscribe(_ => _service.TrySell(_shop.SelectedUid)).AddTo(_subscriptions);
        _view.Leave.OnClickAsObservable().Subscribe(_ => OnToMapClicked()).AddTo(_subscriptions);
        _run.Phase.Where(p => p == RunPhase.Shop).Subscribe(_ => RenderSelection()).AddTo(_subscriptions);
        _shop.Version.Where(_ => _run.Phase.CurrentValue == RunPhase.Shop).Subscribe(_ => RenderSelection()).AddTo(_subscriptions);
    }

    private void BindBag(UI_BagView bag)
    {
        bag.Pressed.Subscribe(uid =>
        {
            if (uid > 0)
            {
                _view.ClearArrival();
                _service.SelectItem(uid);
            }
            else if (_flow.Lab != null && (!LabProfile.Free || _shop.SelectedSlot < 0)) _service.ClearInspection();
        }).AddTo(_subscriptions);
        bag.Tapped.Subscribe(target =>
        {
            if (LabProfile.Free && _shop.SelectedSlot >= 0) Buy(_shop.SelectedSlot, target);
        }).AddTo(_subscriptions);
        bag.DragStarted.Where(_ => _flow.Lab != null).Subscribe(uid =>
        {
            _service.SelectItem(uid);
            _view.HideTooltip();
        }).AddTo(_subscriptions);
        bag.Dragged.Subscribe(target =>
        {
            _preview = target;
            if (_flow.Lab != null) ShowDropHint(_service.FindGear(_shop.SelectedUid, out _), target);
            RenderBags();
        }).AddTo(_subscriptions);
        bag.Dropped.Subscribe(target =>
        {
            _preview = null;
            var item = _service.FindGear(_shop.SelectedUid, out _);
            if (item == null) return;
            if (!target.HasValue)
            {
                _service.DropOutside();
                return;
            }
            var place = target.Value;
            _service.TryDrop(item.Uid, place, item.Rotation);
        }).AddTo(_subscriptions);
    }

    private BagTarget? _preview;
    private int _dragSlot = -1;

    private void OnRerollClicked()
    {
        if (_service.TryReroll() == ShopResult.Rerolled)
        {
            _view.ClearArrival();
        }
    }

    private void Buy(int index, BagTarget? destination)
    {
        if (_flow.Lab != null) _view.ClearArrival();
        var result = _service.TryBuy(index, destination);
        if (_view.Waiting == null || result != ShopResult.NewItem) return;
        var received = _bags.Waiting.FirstOrDefault(w => w.Uid == _shop.SelectedUid);
        if (received != null) _view.Deliver(index, received.X, destination.HasValue);
    }

    private void PreviewOffer(int index, BagTarget? target)
    {
        if (_dragSlot < 0)
        {
            _view.ClearArrival();
            if (_shop.SelectedSlot != index) _service.SelectSlot(index);
            _view.HideTooltip();
        }
        _dragSlot = index;
        _preview = target;
        ShowDropHint(DraggedItem(), target);
        RenderBags();
    }

    private void DropOffer(int index, BagTarget? target)
    {
        _dragSlot = -1;
        _preview = null;
        if (target.HasValue) Buy(index, target);
        else _service.ClearInspection();
    }

    private BagItem DraggedItem()
    {
        if (_dragSlot < 0) return _service.FindGear(_shop.SelectedUid, out _);
        var slot = _shop.Slots[_dragSlot];
        return new BagItem(_bags.NextUid, slot.ItemId, slot.Grade, 0, 0, 0);
    }

    private BagCellMark DropMark(BagItem picked, BagTarget target)
    {
        if (_dragSlot >= 0)
            return _service.PreviewBuy(_dragSlot, target) switch
            {
                ShopResult.Merged or ShopResult.LevelUp => BagCellMark.Merge,
                ShopResult.NewItem => BagCellMark.Valid,
                _ => BagCellMark.Invalid
            };
        if (!_service.CanPlace(picked.Uid, target, picked.Rotation)) return BagCellMark.Invalid;
        var merge = target.Member < 0 ? _bags.WaitingAt(target.X) : _service.MergeTarget(picked, target);
        return merge != null ? BagCellMark.Merge : BagCellMark.Valid;
    }

    private void ShowDropHint(BagItem picked, BagTarget? target)
    {
        if (picked == null) return;
        if (!target.HasValue)
        {
            _view.ShowHint("빈칸에 장착 · 금색 무기에 겹쳐 합성", CaravanUi.Cream);
            return;
        }
        var place = target.Value;
        var mark = DropMark(picked, place);
        var item = _items.Get(picked.ItemId);
        string cost = _dragSlot < 0 || LabProfile.Free ? "" : $"◆ {_shop.Slots[_dragSlot].Price}  ·  ";
        if (LabProfile.Free && mark != BagCellMark.Invalid && place.Member >= 0)
        {
            using var copy = _bags.CreateCopy();
            if (_dragSlot >= 0) _service.PrepareLab(copy, _shop.Slots[_dragSlot], _shop.Member, place, out _, out _);
            else _service.PlanDrop(copy, picked.Uid, place, picked.Rotation);
            var bag = copy.GetBag(place.Member);
            var (slot, _) = _items.Anchor(bag);
            if (slot >= 0) cost += _flow.Lab.Text("free.anchor", _items.RangeMeters(bag[slot].ItemId)) + " · ";
        }
        if (mark == BagCellMark.Merge)
            _view.ShowHint(cost + (item.Mode == ItemMode.Passive ? $"{item.Name} 강화" :
                $"{_grades.Get(picked.Grade + 1).Name} {item.Name} 합성"), CaravanUi.Gold);
        else if (mark == BagCellMark.Invalid)
            _view.ShowHint("여기에는 놓을 수 없습니다", CaravanUi.Coral);
        else _view.ShowHint(cost + (place.Member < 0 ? "공용 인벤토리에 보관" : $"{Hero(place.Member)}에게 장착"), CaravanUi.Mint);
    }

    private void RenderSelection()
    {
        _preview = null;
        _dragSlot = -1;
        Render();
    }

    private Sprite Icon(ItemData item) => string.IsNullOrEmpty(item.Icon) ? null : _sprites.Get(item.Icon);
    private Color GradeColor(int index)
    {
        ColorUtility.TryParseHtmlString(_grades.Get(index).Color, out var color);
        return color;
    }

    private void Render()
    {
        var lab = _flow.Lab;
        var offers = _shop.Slots.Select((s, i) =>
        {
            var data = _items.Get(s.ItemId);
            if (LabProfile.Free)
            {
                return new ShopSlotDisplay
                {
                    Label = data.Name, Icon = Icon(data), Selected = i == _shop.SelectedSlot, Sold = s.Sold
                };
            }
            string suffix = s.Sold ? "구매함" : $"◆ {s.Price}";
            if (lab != null)
            {
                suffix = _grades.Get(s.Grade).Name;
            }
            return new ShopSlotDisplay
            {
                PriceLabel = suffix,
                Role = lab == null ? "" : Role(data),
                Selected = i == _shop.SelectedSlot,
                Label = lab != null ? (s.Bonus ? "★ " : "") + data.Name : $"{(i == _shop.SelectedSlot ? "✓ " : "")}{data.Name}\n{(s.Bonus ? "보너스 " : "")}{suffix}",
                Color = GradeColor(s.Grade),
                Icon = Icon(data),
                Sold = s.Sold
            };
        }).ToArray();
        var tabs = _party.MemberList.Select(m => ($"{_characters.Get(m.CharacterId).Name} Lv {_progress.Hero(m.CharacterId).level}") + (_run.LeveledHeroes.Contains(m.CharacterId) ? " ▲" : "")).ToArray();
        if (lab != null)
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                var bag = _bags.GetBag(i);
                var lead = _items.Anchor(bag).slot;
                if (LabProfile.Free && lead >= 0)
                {
                    var id = _party.MemberList[i].CharacterId;
                    string level = $"Lv. {_progress.Hero(id).level}";
                    tabs[i] = $"{Hero(i)}  <size=8><color=#FFDA91>{level}    {_items.RangeMeters(bag[lead].ItemId):0.##}m</color></size>";
                }
                else tabs[i] += "\n" + _items.AnchorText(bag);
            }
            RenderInspection(lab, offers, tabs);
            return;
        }
        RenderBags();

        string description = "";
        bool buying = _shop.SelectedSlot >= 0;
        bool selling = _shop.SelectedUid > 0;
        if (buying)
        {
            var slot = _shop.Slots[_shop.SelectedSlot];
            var owned = _service.Owned(slot.ItemId);
            buying = _service.CanReceive(owned);
            string prediction = lab?.Text("newItem") ?? "새 아이템";
            if (owned != null)
            {
                var after = owned.Clone();
                ItemLevelMath.AddDuplicate(after, slot.Grade, _grades.GradeDataList);
                prediction = after.Grade == owned.Grade ? $"경험치 {owned.Exp}/{_grades.Get(owned.Grade).ExpToNext} → {after.Exp}/{_grades.Get(after.Grade).ExpToNext}" : $"레벨 업 {_grades.Get(owned.Grade).Name} → {_grades.Get(after.Grade).Name}";
            }

            description = $"{_items.Get(slot.ItemId).Name} · {_grades.Get(slot.Grade).Name}\n{prediction}";
        }

        if (selling)
        {
            var item = _bags.FindItem(_shop.SelectedUid, out _);
            selling = _service.CanSell(item);
            description = $"{_items.Get(item.ItemId).Name} · {_grades.Get(item.Grade).Name}\n경험치 {item.Exp}/{_grades.Get(item.Grade).ExpToNext} · 판매 {_service.SalePrice(item.Grade)}";
        }

        string message = _shop.LastResult switch
        {
            ShopResult.Rerolled => "상품을 새로 뽑았습니다.",
            ShopResult.NoNewOffers => "새로 뽑을 상품이 없습니다.",
            ShopResult.OutOfBag => _service.BagText("bagOutside"),
            ShopResult.Overlap => _service.BagText("bagOverlap"),
            ShopResult.NotEnoughSoulStones => lab?.Text("poor") ?? "영혼석이 모자랍니다",
            ShopResult.Locked => _service.LockedText,
            ShopResult.LevelUp => _shop.LevelUpText,
            ShopResult.NoSpace => lab?.Text("full") ?? "빈칸이 없습니다",
            ShopResult.SaveFailed or ShopResult.ReloadedExisting => lab?.Text("saveError") ?? "저장하지 못했습니다",
            _ => ""
        };
        _view.UpdateUI(_progress.SoulStones.CurrentValue, offers, tabs, _shop.Member, description, message, buying, selling);
    }

    private void RenderBags()
    {
        var picked = DraggedItem();
        var preview = _preview;
        bool automatic = LabProfile.Free && _dragSlot < 0 && _shop.SelectedSlot >= 0 && _lootTarget.HasValue;
        if (automatic)
        {
            var slot = _shop.Slots[_shop.SelectedSlot];
            picked = new BagItem(_bags.NextUid, slot.ItemId, slot.Grade, 0, 0, 0);
            preview = _lootTarget;
        }
        if (_view.Waiting != null)
        {
            var waiting = Enumerable.Repeat(new BagCellDisplay { Uid = -1, Label = "" }, BagModel.WaitingCapacity).ToArray();
            for (int i = 0; i < _bags.Waiting.Count; i++)
            {
                var item = _bags.Waiting[i];
                var data = _items.Get(item.ItemId);
                waiting[item.X] = new BagCellDisplay
                {
                    Uid = item.Uid, Label = data.Name, Icon = Icon(data), GradeColor = GradeColor(item.Grade),
                    IconUv = new Rect(0, 0, 1, 1), Rotation = item.Rotation, IsPicked = item.Uid == _shop.SelectedUid,
                    Mark = _service.CanMerge(picked, item) ? BagCellMark.Merge : BagCellMark.None
                };
            }
            if (_preview is BagTarget hover && hover.Member == BagModel.WaitingMember && hover.X >= 0 && hover.X < waiting.Length && picked != null)
                waiting[hover.X].Mark = DropMark(picked, hover);
            _view.ShowWaiting(waiting, _bags.Waiting.Count);
        }
        for (int member = 0; member < _view.Bags.Count; member++)
        {
            var bag = _view.Bags[member];
            bag.gameObject.SetActive(member < _bags.MemberCount);
            if (member >= _bags.MemberCount) continue;
            var cells = Enumerable.Repeat(new BagCellDisplay { Uid = -1, Label = "" }, 16).ToList();
            var occupied = new List<Vector2Int>();
            foreach (var item in _bags.GetBag(member))
            {
                var definition = _items.Get(item.ItemId);
                var icon = Icon(definition);
                BagRules.GetItemCells(item, _items, occupied);
                var size = icon == null ? Vector2Int.one : ItemIconUtils.GetSize(icon, item.Rotation);
                foreach (var pos in occupied)
                {
                    cells[pos.y * 4 + pos.x] = new BagCellDisplay
                    {
                        Uid = item.Uid,
                        GradeColor = GradeColor(item.Grade),
                        IsPicked = item.Uid == _shop.SelectedUid,
                        Mark = _service.CanMerge(picked, item) ? BagCellMark.Merge : BagCellMark.None,
                        Icon = icon,
                        Rotation = item.Rotation,
                        Offset = pos - new Vector2Int(item.X, item.Y),
                        IconUv = ItemIconUtils.GetCellUv(pos - new Vector2Int(item.X, item.Y), size),
                        Label = pos == occupied[0] ? definition.Name : ""
                    };
                }
            }
            if (preview is BagTarget target && target.Member == member && picked != null)
            {
                var merge = _service.MergeTarget(picked, target);
                if (merge != null) BagRules.GetItemCells(merge, _items, occupied);
                else BagRules.GetPlacedCells(_items.Get(picked.ItemId).Shape, picked.Rotation, target.X, target.Y, occupied);
                var mark = automatic ? BagCellMark.Valid : DropMark(picked, target);
                foreach (var pos in occupied.Where(p => p.x >= 0 && p.y >= 0 && p.x < 4 && p.y < 4))
                {
                    int index = pos.y * 4 + pos.x;
                    var cell = cells[index];
                    cell.Mark = mark;
                    cells[index] = cell;
                }
            }
            if (LabProfile.Free) BagCellDisplay.MarkAnchor(_items, _bags.GetBag(member), cells);
            bag.ActiveLootBag = member == _shop.Member;
            bag.UpdateUI(cells, false, _flow.Lab != null);
        }
    }

    private UI_InventoryClearView _forfeitDialog;
    public void OnToMapClicked()
    {
        if (!LabProfile.Free) { _flow.OpenStageMap(); return; }
        int count = _flow.RemainingLoot;
        if (count == 0)
        {
            if (!_flow.FinishLoot(false)) _view.ShowHint(_flow.Lab.Text("saveError"), CaravanUi.Coral);
            return;
        }
        _forfeitDialog ??= new UI_InventoryClearView(_view.transform);
        var icons = _shop.Slots.Where(slot => !slot.Sold).Select(slot => Icon(_items.Get(slot.ItemId))).ToArray();
        _forfeitDialog.Ask(count, () => count == _flow.RemainingLoot && _flow.FinishLoot(true), loot: true, icons: icons);
    }

    public void Dispose()
    {
        _view.RerollClicked -= OnRerollClicked;
        _view.Dismiss -= _service.ClearInspection;
        _view.OfferDragged -= PreviewOffer;
        _view.OfferDropped -= DropOffer;
        _subscriptions.Dispose();
    }
}
