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
        _view.Buy.OnClickAsObservable().Subscribe(_ => _service.TryBuy(_shop.SelectedSlot)).AddTo(_subscriptions);
        _view.Sell.OnClickAsObservable().Subscribe(_ => _service.TrySell(_shop.SelectedUid)).AddTo(_subscriptions);
        _view.Leave.OnClickAsObservable().Subscribe(_ => OnToMapClicked()).AddTo(_subscriptions);
        _run.Phase.Where(p => p == RunPhase.Shop).Subscribe(_ => RenderSelection()).AddTo(_subscriptions);
        _shop.Version.Where(_ => _run.Phase.CurrentValue == RunPhase.Shop).Subscribe(_ => RenderSelection()).AddTo(_subscriptions);
    }

    private void BindBag(UI_BagView bag)
    {
        bag.Pressed.Where(uid => uid > 0 && (_flow.Lab == null || _shop.SelectedSlot < 0)).Subscribe(_service.SelectItem).AddTo(_subscriptions);
        bag.Pressed.Where(uid => uid < 0 && _flow.Lab != null && _shop.SelectedSlot < 0)
            .Subscribe(_ => _service.ClearInspection()).AddTo(_subscriptions);
        bag.DragStarted.Where(_ => _flow.Lab != null).Subscribe(_service.SelectItem).AddTo(_subscriptions);
        bag.Tapped.Where(_ => _flow.Lab != null && _shop.SelectedSlot >= 0)
            .Subscribe(_service.ChoosePlacement).AddTo(_subscriptions);
        bag.Dragged.Subscribe(target =>
        {
            _preview = target;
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

    private void RenderSelection()
    {
        _preview = null;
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
            string suffix = s.Sold ? "구매함" : $"◆ {s.Price}";
            if (lab != null)
            {
                suffix = s.Sold ? lab.Text("sold") : lab.Text("price", s.Price);
            }
            return new ShopSlotDisplay
            {
                PriceLabel = suffix,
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
            int owner = _service.WeaponOwner(slot.ItemId);
            buying = _service.CanReceive(owned, owner);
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
            ShopResult.OutOfBag => _service.BagText("bagOutside"),
            ShopResult.Overlap => _service.BagText("bagOverlap"),
            ShopResult.NotEnoughSoulStones => lab?.Text("poor") ?? "영혼석이 모자랍니다",
            ShopResult.WeaponOwner => lab.Text("weaponOwner"),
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
        var picked = _service.FindGear(_shop.SelectedUid, out _);
        if (_flow.Lab != null)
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
                    Mark = _service.CanMerge(picked, item) ? BagCellMark.Valid : BagCellMark.None
                };
            }
            if (_preview is BagTarget hover && hover.Member == BagModel.WaitingMember && hover.X >= 0 && hover.X < waiting.Length && picked != null)
                waiting[hover.X].Mark = _service.CanPlace(picked.Uid, hover, picked.Rotation) ? BagCellMark.Valid : BagCellMark.Invalid;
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
                        Mark = _service.CanMerge(picked, item) ? BagCellMark.Valid : BagCellMark.None,
                        Icon = icon,
                        Rotation = item.Rotation,
                        Offset = pos - new Vector2Int(item.X, item.Y),
                        IconUv = ItemIconUtils.GetCellUv(pos - new Vector2Int(item.X, item.Y), size),
                        Label = pos == occupied[0] ? definition.Name : ""
                    };
                }
            }
            if (_preview is BagTarget target && target.Member == member && _shop.SelectedUid > 0)
            {
                var merge = _service.MergeTarget(picked, target);
                if (merge != null) BagRules.GetItemCells(merge, _items, occupied);
                else BagRules.GetPlacedCells(_items.Get(picked.ItemId).Shape, picked.Rotation, target.X, target.Y, occupied);
                var mark = _service.CanPlace(picked.Uid, target, picked.Rotation) ? BagCellMark.Valid : BagCellMark.Invalid;
                foreach (var pos in occupied.Where(p => p.x >= 0 && p.y >= 0 && p.x < 4 && p.y < 4))
                {
                    int index = pos.y * 4 + pos.x;
                    var cell = cells[index];
                    cell.Mark = mark;
                    cells[index] = cell;
                }
            }
            if (_purchaseMark != null && member == _purchaseMember && _flow.Lab != null)
            {
                BagRules.GetItemCells(_purchaseMark, _items, occupied);
                var previewIcon = _purchaseValid ? Icon(_items.Get(_purchaseMark.ItemId)) : null;
                var previewSize = previewIcon == null ? Vector2Int.one : ItemIconUtils.GetSize(previewIcon, _purchaseMark.Rotation);
                foreach (var pos in occupied.Where(p => p.x >= 0 && p.y >= 0 && p.x < 4 && p.y < 4))
                {
                    int index = pos.y * 4 + pos.x;
                    var cell = cells[index];
                    if (cell.Uid < 0)
                    {
                        cell.Label = !_purchaseValid ? "불가" : _purchaseBonus ? "배치" : "미발동";
                        if (previewIcon != null && _purchaseBonus)
                        {
                            var offset = pos - new Vector2Int(_purchaseMark.X, _purchaseMark.Y);
                            cell.Icon = previewIcon;
                            cell.IconUv = ItemIconUtils.GetCellUv(offset, previewSize);
                            cell.Rotation = _purchaseMark.Rotation;
                        }
                    }
                    cell.Mark = !_purchaseValid ? BagCellMark.Invalid : _purchaseBonus ? BagCellMark.Valid : BagCellMark.ConditionMissing;
                    cells[index] = cell;
                }
            }
            bag.UpdateUI(cells, false, _flow.Lab != null);
        }
    }

    public void OnToMapClicked() => _flow.OpenStageMap();

    public void Dispose() => _subscriptions.Dispose();
}
