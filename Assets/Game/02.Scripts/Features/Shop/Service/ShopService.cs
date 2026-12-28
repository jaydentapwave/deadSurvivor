using System;
using System.Collections.Generic;
using System.Linq;

public sealed class ShopService
{
    private readonly ShopModel _shop;
    private readonly ShopRulesData _rules;
    private readonly RunModel _run;
    private readonly ProgressModel _progress;
    private readonly ProgressService _progressService;
    private readonly PartyModel _party;
    private readonly CharacterRepository _characters;
    private readonly BagModel _bags;
    private readonly BagService _bagService;
    private readonly BagRulesData _size;
    private readonly ItemRepository _items;
    private readonly GradeRepository _grades;
    public ShopService(ShopModel shop, ShopRulesData rules, RunModel run, ProgressModel progress, ProgressService progressService, PartyModel party, CharacterRepository characters, BagModel bags, BagService bagService, BagRulesRepository size, ItemRepository items, GradeRepository grades)
    {
        _shop = shop;
        _rules = rules;
        _run = run;
        _progress = progress;
        _progressService = progressService;
        _party = party;
        _characters = characters;
        _bags = bags;
        _bagService = bagService;
        _size = size.Rules;
        _items = items;
        _grades = grades;
    }

    internal void OpenLoot(FreeChoiceState state) => Show(state.loot.Select(item => new ShopSlot
        { ItemId = item.itemId, Grade = item.grade, LootUid = item.uid, LootKey = state.lootKey }).ToList());
    internal void Open() => Show(RollStock(0));
    private void Show(List<ShopSlot> slots)
    {
        _shop.RerollCount = 0;
        _shop.Slots = slots;
        _shop.Member = 0;
        _shop.SelectedSlot = _shop.SelectedUid = -1;
        _shop.LastResult = null;
        _shop.Changed();
    }

    private List<ShopSlot> RollStock(int roll)
    {
        int stockSeed = unchecked(_run.RunSeed.CurrentValue + roll * 1000003);
        var legendary = new HashSet<string>(Enumerable.Range(0, _bags.MemberCount).SelectMany(i => _bags.GetBag(i)).Where(i => i.Grade == _grades.LastGrade).Select(i => i.ItemId));
        legendary.UnionWith(_bags.Waiting.Where(w => w.Grade == _grades.LastGrade).Select(w => w.ItemId));
        legendary.UnionWith(StoredItems()
            .Where(item => item.grade == _grades.LastGrade).Select(item => item.itemId));
        return ShopRollMath.Roll(stockSeed, _rules, _run.ShopBonusSlots.CurrentValue,
            _party.MemberList.Select(m => _characters.Get(m.CharacterId).Role), _items.ItemDataList, legendary);
    }

    public ShopResult TryReroll()
    {
        if (LabProfile.Free) return Finish(ShopResult.NotShop);
        if (_run.Phase.CurrentValue != RunPhase.Shop)
        {
            return Finish(ShopResult.NotShop);
        }

        // 같은 상품의 순서만 바뀌면 다시 뽑는다. 판매된 칸이 채워지는 것도 새 진열이다.
        const int attempts = 4;
        for (int i = 1; i <= attempts; i++)
        {
            var slots = RollStock(unchecked(_shop.RerollCount * attempts + i));
            if (slots.Count == 0 || (slots.Count == _shop.Slots.Count &&
                slots.All(s => _shop.Slots.Any(old => !old.Sold && old.ItemId == s.ItemId && old.Grade == s.Grade))))
            {
                continue;
            }

            _shop.Slots = slots;
            _shop.RerollCount++;
            _shop.SelectedSlot = _shop.SelectedUid = -1;
            return Finish(ShopResult.Rerolled);
        }
        return Finish(ShopResult.NoNewOffers);
    }

    public void SelectMember(int member)
    {
        if (member < 0 || member >= _bags.MemberCount)
        {
            return;
        }

        if (LabProfile.Active != LabMode.Main && _shop.Member == member)
        {
            _shop.SelectedSlot = -1;
        }
        _shop.Member = member;
        _shop.SelectedUid = -1;
        _shop.LastResult = null;
        _shop.Changed();
    }

    public void SelectSlot(int slot)
    {
        if (slot < 0 || slot >= _shop.Slots.Count || _shop.Slots[slot].Sold)
        {
            return;
        }

        _shop.SelectedSlot = LabProfile.Active != LabMode.Main && _shop.SelectedSlot == slot ? -1 : slot;
        _shop.SelectedUid = -1;
        _shop.LastResult = null;
        _shop.Changed();
    }

    public void SelectItem(int uid)
    {
        if (FindGear(uid, out int owner) == null || owner < 0)
        {
            return;
        }

        _shop.Member = owner;
        _shop.SelectedUid = uid;
        _shop.SelectedSlot = -1;
        _shop.LastResult = null;
        _shop.Changed();
    }

    // 출전 중인 대원의 가방은 실시간 모델을 쓰되, 회수 대기품은 전원 저장본에만 있다.
    private IEnumerable<SavedItem> Overflow() => _characters.CharacterDataList
        .SelectMany(c => _progress.Hero(c.Id).bagOverflow);

    private IEnumerable<SavedItem> StoredItems() => _characters.CharacterDataList
        .Where(c => !_party.MemberList.Any(m => m.CharacterId == c.Id))
        .SelectMany(c => _progress.Hero(c.Id).items).Concat(Overflow());

    public BagItem Owned(string id)
    {
        for (int i = 0; i < _bags.MemberCount; i++)
        {
            foreach (var item in _bags.GetBag(i))
            {
                if (item.ItemId == id)
                {
                    return item;
                }
            }
        }

        return _bags.Waiting.FirstOrDefault(w => w.ItemId == id) ?? StoredItems().FirstOrDefault(item => item.itemId == id)?.ToBagItem();
    }

    internal BagItem FindGear(int uid, out int owner)
    {
        var item = _bags.FindItem(uid, out owner);
        if (item != null) return item;
        item = _bags.Waiting.FirstOrDefault(w => w.Uid == uid);
        if (item != null) owner = _shop.Member;
        return item;
    }

    public void DropOutside() => Finish(ShopResult.OutOfBag);
    public bool CanPlace(int uid, BagTarget target, int rotation)
    {
        using var copy = _bags.CreateCopy();
        return PlanDrop(copy, uid, target, rotation) is ShopResult.Moved or ShopResult.Merged or ShopResult.Stored;
    }

    internal bool CanMerge(BagItem source, BagItem target) => _bagService.CanMerge(source, target);
    internal BagItem MergeTarget(BagItem source, BagTarget place) => _bagService.MergeTarget(_bags, source, place);
    public string BagText(string key) => _progressService.BagText(key);

    public string LockedText => _progressService.Lab.Text("locked");

    public bool CanReceive(BagItem owned)
    {
        if (LabProfile.Active == LabMode.Main) return true;
        int owner = _shop.Member;
        if (owned != null && Overflow().Any(s => s.uid == owned.Uid))
        {
            return owned.Grade < _grades.LastGrade;
        }
        if (owned != null) _bags.FindItem(owned.Uid, out owner);
        return owner >= 0 && _bagService.CanChange(owner);
    }

    internal bool IsUnlocked(int owner) => _bagService.CanChange(owner);
    public bool CanSell(BagItem item) => !LabProfile.Free;

    public BagItem EquippedWeapon(int owner) =>
        _bags.GetBag(owner).First(item => _items.Get(item.ItemId).Mode != ItemMode.Passive);


    public void ClearInspection()
    {
        if (_shop.SelectedUid < 0 && _shop.SelectedSlot < 0) return;
        _shop.SelectedUid = _shop.SelectedSlot = -1;
        _shop.LastResult = null;
        _shop.Changed();
    }

    // 구매와 드래그 미리보기는 버릴 수 있는 사본에서 같은 판정을 사용한다.
    internal ShopResult PrepareLab(BagModel copy, ShopSlot slot, int member, BagTarget? target,
        out int recipient, out BagItem item)
    {
        var data = _items.Get(slot.ItemId);
        bool weapon = data.Mode != ItemMode.Passive;
        recipient = member;
        item = null;

        if (!weapon && Owned(slot.ItemId) is BagItem existing)
        {
            item = copy.FindGear(existing.Uid, out recipient);
            if (item == null && Overflow().Any(s => s.uid == existing.Uid))
            {
                // 대기품은 화면상 칸이 없어서 강화 버튼으로만 받는다. 미리보기는 사본에 적용한다.
                if (target.HasValue)
                {
                    return ShopResult.Overlap;
                }
                item = existing;
            }
            if (item == null || (recipient >= 0 && !_bagService.CanChange(recipient))) return ShopResult.Locked;
            if (target is BagTarget cell)
            {
                if (cell.Member != recipient) return ShopResult.Overlap;
                var hit = recipient < 0 ? copy.WaitingAt(cell.X) :
                    BagRules.FindItemAt(copy.GetBag(recipient), cell.X, cell.Y, 0, _items);
                if (hit?.Uid != existing.Uid) return ShopResult.Overlap;
            }
            if (item.Grade >= _grades.LastGrade) return ShopResult.Sold;
            ItemLevelMath.AddDuplicate(item, slot.Grade, _grades.GradeDataList);
            return ShopResult.LevelUp;
        }

        if (!target.HasValue)
        {
            if (copy.Waiting.Count >= BagModel.WaitingCapacity) return ShopResult.WaitingFull;
            int free = Enumerable.Range(0, BagModel.WaitingCapacity).First(i => copy.WaitingAt(i) == null);
            item = new BagItem(slot.LootUid > 0 ? slot.LootUid : copy.TakeUid(), slot.ItemId, slot.Grade, 0, free, 0);
            copy.AddWaiting(item);
            return ShopResult.NewItem;
        }

        // 직접 구매는 최종 배치만 검사하므로 공용함이 가득 차도 장착·합성이 된다.
        var place = target.Value;
        if (place.Member < BagModel.WaitingMember || place.Member >= copy.MemberCount) return ShopResult.OutOfBag;
        recipient = place.Member;
        item = new BagItem(slot.LootUid > 0 ? slot.LootUid : copy.TakeUid(), slot.ItemId, slot.Grade, 0, -1, 0);
        copy.AddWaiting(item);
        if (!_bagService.TryApply(copy, item.Uid, 0, place, out var failure)) return DropFailure(failure);
        return copy.FindGear(item.Uid, out _) == null ? ShopResult.Merged : ShopResult.NewItem;
    }

    internal bool PreviewSupport(BagModel copy, int member, ShopSlot slot, out BagItem item)
    {
        item = null;
        if (!_bagService.CanChange(member)) return false;
        var data = _items.Get(slot.ItemId);
        var bag = copy.GetBag(member);
        if (!BagRules.FindFirstPlace(bag, 0, data.Shape, _items, _size, out var place)) return false;
        var candidate = new BagItem(copy.TakeUid(), data.Id, slot.Grade, 0, place.x, place.y);
        if (data.BonusNeedsAdjacent)
        {
            var weapons = bag.Where(w => _items.Get(w.ItemId).Mode != ItemMode.Passive &&
                EquipmentStatService.IsTargetMatched(data.BonusTarget, _items.Get(w.ItemId).Mode)).ToList();
            for (int i = 0; i < _size.BagWidth * _size.BagHeight; i++)
            {
                candidate.X = i % _size.BagWidth;
                candidate.Y = i / _size.BagWidth;
                if (weapons.Any(w => BagRules.IsAdjacent(candidate, w, _items)) &&
                    BagRules.Fits(bag, 0, data.Shape, 0, candidate.X, candidate.Y, _items,
                        _size.BagWidth, _size.BagHeight, out _))
                {
                    place.x = candidate.X;
                    place.y = candidate.Y;
                    break;
                }
            }
        }
        candidate.X = place.x;
        candidate.Y = place.y;
        copy.AddToBag(member, candidate);
        item = candidate;
        return true;
    }

    internal ShopResult PreviewBuy(int index, BagTarget target)
    {
        var slot = _shop.Slots[index];
        if (slot.Sold) return ShopResult.Sold;
        if (_progress.SoulStones.CurrentValue < slot.Price) return ShopResult.NotEnoughSoulStones;
        using var copy = _bags.CreateCopy();
        return PrepareLab(copy, slot, _shop.Member, target, out _, out _);
    }

    internal bool PreviewEquip(BagModel copy, int member, BagItem item)
    {
        if (!BagRules.FindFirstPlace(copy.GetBag(member), item.Uid, _items.Get(item.ItemId).Shape,
            _items, _size, out var place)) return false;
        copy.RemoveWaiting(item);
        (item.X, item.Y, item.Rotation) = (place.x, place.y, place.rotation);
        copy.AddToBag(member, item);
        return true;
    }



    public int SalePrice(int grade) => (int)Math.Floor(_rules.buyPrices[grade] * (double)_rules.sellRatio);
    public ShopResult TryBuy(int index) => TryBuy(index, null);

    internal ShopResult TryBuy(int index, BagTarget? destination)
    {
        if (_run.Phase.CurrentValue != RunPhase.Shop)
        {
            return Finish(ShopResult.NotShop);
        }

        if (index < 0 || index >= _shop.Slots.Count)
        {
            return Finish(ShopResult.NotFound);
        }

        var slot = _shop.Slots[index];
        if (slot.Sold)
        {
            return Finish(ShopResult.Sold);
        }

        if (_progress.SoulStones.CurrentValue < slot.Price)
        {
            return Finish(ShopResult.NotEnoughSoulStones);
        }

        if (LabProfile.Active != LabMode.Main)
        {
            using var proposed = _bags.CreateCopy();
            var result = PrepareLab(proposed, slot, _shop.Member, destination, out _, out var purchased);
            if (result is not (ShopResult.NewItem or ShopResult.LevelUp or ShopResult.Merged)) return Finish(result);
            if (result == ShopResult.Merged)
                _shop.LevelUpText = $"합성 완료 · {_grades.Get(slot.Grade + 1).Name} {_items.Get(slot.ItemId).Name}";
            if (result == ShopResult.LevelUp)
            {
                var previous = Owned(slot.ItemId);
                string change = _progressService.Lab.Text(purchased.Grade > previous.Grade ? "weaponGradeUp" :
                    purchased.Exp > previous.Exp ? "weaponExpUp" : "weaponUnchanged");
                _shop.LevelUpText = $"{_items.Get(slot.ItemId).Name} · {change}";
                if (proposed.FindGear(purchased.Uid, out _) == null)
                {
                    var next = _bagService.WriteBack(proposed);
                    UpdateStored(next, purchased);
                    return Commit(next, null, -slot.Price, result, slot);
                }
            }
            return Commit(proposed, -slot.Price, result, slot);
        }

        var owned = Owned(slot.ItemId);
        int recipient = _shop.Member;
        using var copy = _bags.CreateCopy();
        if (owned != null)
        {
            var activeItem = copy.FindItem(owned.Uid, out int owner);
            if (activeItem == null)
            {
                var next = _bagService.WriteBack(copy);
                ItemLevelMath.AddDuplicate(owned, slot.Grade, _grades.GradeDataList);
                var hero = UpdateStored(next, owned);
                _shop.LevelUpText = _progressService.Lab?.Text("itemLevelUp", _items.Get(slot.ItemId).Name, _characters.Get(hero.characterId).Name) ?? $"{_items.Get(slot.ItemId).Name} 레벨 업 ({_characters.Get(hero.characterId).Name})";
                return Commit(next, null, -slot.Price, ShopResult.LevelUp, slot);
            }
            _shop.LevelUpText = _progressService.Lab?.Text("itemLevelUp", _items.Get(slot.ItemId).Name, _characters.Get(_party.MemberList[owner].CharacterId).Name) ?? $"{_items.Get(slot.ItemId).Name} 레벨 업 ({_characters.Get(_party.MemberList[owner].CharacterId).Name})";
            ItemLevelMath.AddDuplicate(activeItem, slot.Grade, _grades.GradeDataList);
        }
        else
        {
            if (!BagRules.FindFirstPlace(copy.GetBag(recipient), 0, _items.Get(slot.ItemId).Shape, _items, _size, out var place))
            {
                return Finish(ShopResult.NoSpace);
            }

            copy.AddToBag(recipient, new BagItem(slot.LootUid > 0 ? slot.LootUid : copy.TakeUid(), slot.ItemId, slot.Grade, place.rotation, place.x, place.y));
        }

        return Commit(copy, -slot.Price, owned == null ? ShopResult.NewItem : ShopResult.LevelUp, slot);
    }

    private static HeroSaveData UpdateStored(SaveData next, BagItem upgraded)
    {
        var entry = (from hero in next.heroes
                     from saved in hero.items.Concat(hero.bagOverflow)
                     where saved.uid == upgraded.Uid
                     select (hero, saved)).Single();
        entry.saved.grade = upgraded.Grade;
        entry.saved.exp = upgraded.Exp;
        return entry.hero;
    }

    public ShopResult TrySell(int uid)
    {
        if (LabProfile.Free) return Finish(ShopResult.NotShop);
        if (_run.Phase.CurrentValue != RunPhase.Shop)
        {
            return Finish(ShopResult.NotShop);
        }

        using var copy = _bags.CreateCopy();
        var waiting = copy.Waiting.FirstOrDefault(w => w.Uid == uid);
        if (waiting != null)
        {
            copy.RemoveWaiting(waiting);
            return Commit(copy, SalePrice(waiting.Grade), ShopResult.SoldItem);
        }
        var item = copy.FindItem(uid, out var owner);
        if (item == null || owner != _shop.Member)
        {
            return Finish(ShopResult.NotFound);
        }

        if (!CanSell(item))
            return Finish(LabProfile.Free && _bagService.CanChange(owner) ? ShopResult.LastAttack : ShopResult.Locked);
        copy.RemoveItem(item);
        return Commit(copy, SalePrice(item.Grade), ShopResult.SoldItem);
    }

    public ShopResult TryMoveToMember(int uid, int target)
    {
        if (_run.Phase.CurrentValue != RunPhase.Shop)
        {
            return Finish(ShopResult.NotShop);
        }

        var item = _bags.FindItem(uid, out var owner);
        if (item == null || owner != _shop.Member || target == owner || target < 0 || target >= _bags.MemberCount)
        {
            return Finish(ShopResult.NotFound);
        }

        if (!BagRules.FindFirstPlace(_bags.GetBag(target), uid, _items.Get(item.ItemId).Shape, _items, _size, out var place))
        {
            return Finish(ShopResult.NoSpace);
        }

        return TryDrop(uid, target, place.x, place.y, place.rotation);
    }

    public ShopResult TryDrop(int uid, int target, int x, int y, int rotation) =>
        TryDrop(uid, BagTarget.Cell(target, x, y), rotation);

    internal ShopResult TryDrop(int uid, BagTarget place, int rotation)
    {
        if (_run.Phase.CurrentValue != RunPhase.Shop) return Finish(ShopResult.NotShop);
        using var copy = _bags.CreateCopy();
        var source = FindGear(uid, out _);
        var result = PlanDrop(copy, uid, place, rotation);
        if (result == ShopResult.Merged)
            _shop.LevelUpText = $"합성 완료 · {_grades.Get(source.Grade + 1).Name} {_items.Get(source.ItemId).Name}";
        return result is ShopResult.Moved or ShopResult.Merged or ShopResult.Stored
            ? Commit(copy, 0, result) : Finish(result);
    }

    internal ShopResult PlanDrop(BagModel copy, int uid, BagTarget place, int rotation)
    {
        if (FindGear(uid, out int owner) == null || owner != _shop.Member) return ShopResult.NotFound;
        if (place.Member < BagModel.WaitingMember || place.Member >= copy.MemberCount) return ShopResult.OutOfBag;
        if (!_bagService.TryApply(copy, uid, rotation, place, out var reason)) return DropFailure(reason);
        if (copy.FindGear(uid, out _) == null) return ShopResult.Merged;
        return place.Member == BagModel.WaitingMember ? ShopResult.Stored : ShopResult.Moved;
    }

    private static ShopResult DropFailure(BagFailReason reason) => reason switch
    {
        BagFailReason.OutOfBag => ShopResult.OutOfBag,
        BagFailReason.Overlap => ShopResult.Overlap,
        BagFailReason.LastAttack => ShopResult.LastAttack,
        BagFailReason.Locked => ShopResult.Locked,
        _ => ShopResult.NoSpace
    };

    private ShopResult Commit(BagModel copy, int priceDelta, ShopResult success, ShopSlot sold = null)
    {
        return Commit(_bagService.WriteBack(copy), copy, priceDelta, success, sold);
    }

    private ShopResult Commit(SaveData next, BagModel copy, int priceDelta, ShopResult success, ShopSlot sold)
    {
        if (LabProfile.Free && sold != null)
        {
            if (next.choice.lootKey != sold.LootKey || next.choice.loot.RemoveAll(item => item.uid == sold.LootUid &&
                item.itemId == sold.ItemId && item.grade == sold.Grade) != 1) return Finish(ShopResult.NotFound);
            priceDelta = 0;
        }
        next.soulStones += priceDelta;
        var saved = _progressService.Commit(next);
        if (saved != SaveResult.Saved)
        {
            return Finish(saved == SaveResult.ReloadedExisting ? ShopResult.ReloadedExisting : ShopResult.SaveFailed);
        }

        if (sold != null)
        {
            sold.Sold = true;
        }

        if (sold != null && copy != null && copy.Waiting.Count > _bags.Waiting.Count)
        {
            _shop.SelectedSlot = -1;
            _shop.SelectedUid = copy.Waiting.Last().Uid;
        }
        else _shop.SelectedSlot = _shop.SelectedUid = -1;
        if (copy != null) _bagService.Adopt(copy);
        return Finish(success);
    }

    private ShopResult Finish(ShopResult result)
    {
        _shop.LastResult = result;
        _shop.Changed();
        return result;
    }
}
