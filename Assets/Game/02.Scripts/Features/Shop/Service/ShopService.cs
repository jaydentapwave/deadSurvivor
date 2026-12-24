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

    private ZoneData _zone;

    internal string[] DisplayedWeapons() => DisplayedWeapons(_shop.Slots);
    private string[] DisplayedWeapons(IEnumerable<ShopSlot> slots) => slots.Where(s => _items.Get(s.ItemId).Mode != ItemMode.Passive).Select(s => s.ItemId).ToArray();
    internal void OpenLab(ZoneData zone) => Open(zone);
    internal void Open() => Open(null);
    private void Open(ZoneData zone)
    {
        _zone = zone;
        _shop.RerollCount = 0;
        _shop.Slots = RollStock(0);
        _shop.Member = 0;
        _shop.SelectedSlot = _shop.SelectedUid = -1;
        _shop.LastResult = null;
        _shop.Changed();
    }

    private List<ShopSlot> RollStock(int roll)
    {
        var zone = _zone;
        int seedBase = _run.RunSeed.CurrentValue;
        if (zone != null)
        {
            seedBase = unchecked(seedBase * 16777619 ^ zone.order);
        }
        int stockSeed = unchecked(seedBase + roll * 1000003);
        var legendary = new HashSet<string>(Enumerable.Range(0, _bags.MemberCount).SelectMany(i => _bags.GetBag(i)).Where(i => i.Grade == _grades.LastGrade).Select(i => i.ItemId));
        legendary.UnionWith(_bags.Waiting.Where(w => w.Grade == _grades.LastGrade).Select(w => w.ItemId));
        legendary.UnionWith(BenchedHeroes().SelectMany(h => h.items)
            .Where(item => item.grade == _grades.LastGrade).Select(item => item.itemId));
        if (zone != null)
        {
            var slots = ShopRollMath.Roll(stockSeed,
                _rules, zone.reward.shopBonusSlots, Array.Empty<string>(),
                _items.ItemDataList.Where(item => item.Mode == ItemMode.Passive), legendary,
                _progressService.Lab.Rules.shopSupportSlots);
            int seed = unchecked(stockSeed + 104729);
            var random = new Random(seed);
            var roles = _party.MemberList.Select(m => _characters.Get(m.CharacterId).Role)
                .OrderBy(_ => random.Next()).ToArray();
            var weapons = _items.ItemDataList.Where(item => item.Mode != ItemMode.Passive);
            var offers = ShopRollMath.Roll(seed, _rules, 0, LabProfile.Free ? Array.Empty<string>() : roles, weapons, LabProfile.Free ? new HashSet<string>() : legendary,
                _progressService.Lab.Rules.shopWeaponSlots);
            if (LabProfile.Free && offers.Count >= 2)
            {
                var reservation = roll == 0 ? _progress.Snapshot().choice.reservations.FirstOrDefault() : null;
                if (reservation != null)
                {
                    offers[0].ItemId = reservation.itemId;
                    offers[0].Grade = 0;
                    offers[0].Price = _rules.buyPrices[0];
                }
                var held = Enumerable.Range(0, _bags.MemberCount).SelectMany(i => _bags.GetBag(i)).Concat(_bags.Waiting)
                    .Where(w => w.ItemId != offers[0].ItemId && w.Grade == 0 && _items.Get(w.ItemId).Mode != ItemMode.Passive)
                    .OrderBy(w => w.ItemId, StringComparer.Ordinal).ToList();
                if (reservation?.opening == true) offers[1].ItemId = "sword";
                else if (held.Count > 0) offers[1].ItemId = held[random.Next(held.Count)].ItemId;
                else if (offers[1].ItemId == offers[0].ItemId) offers[1].ItemId = weapons.First(w => w.Id != offers[0].ItemId).Id;
                offers[1].Grade = 0;
                offers[1].Price = _rules.buyPrices[0];
            }
            else if (roll == 0 && _run.ClearedZoneCount.CurrentValue == 1 && offers.Count >= 2)
            {
                // 첫 상점은 가급적 같은 등급의 재료와 새 무기를 서로 다른 직업에 하나씩 준다.
                var held = Enumerable.Range(0, _bags.MemberCount).SelectMany(i => _bags.GetBag(i))
                    .Concat(_bags.Waiting).Where(w => w.Grade == offers[0].Grade && w.Grade < _grades.LastGrade)
                    .Select(w => w.ItemId).ToHashSet();
                var choices = weapons.Where(w => !legendary.Contains(w.Id) && roles.Contains(w.Role))
                    .OrderBy(w => w.Id, StringComparer.Ordinal).ToList();
                var pairs = (from a in choices where held.Contains(a.Id)
                             from b in choices where a.Role != b.Role && Owned(b.Id) == null &&
                                 !_bags.Waiting.Any(w => w.ItemId == b.Id)
                             select (a.Id, fresh: b.Id)).ToList();
                if (pairs.Count > 0)
                {
                    var pair = pairs[random.Next(pairs.Count)];
                    offers[0].ItemId = pair.Id;
                    offers[1].ItemId = pair.fresh;
                }
            }
            slots.AddRange(offers);
            return slots;
        }
        return ShopRollMath.Roll(stockSeed, _rules, _run.ShopBonusSlots.CurrentValue,
            _party.MemberList.Select(m => _characters.Get(m.CharacterId).Role), _items.ItemDataList, legendary);
    }

    public ShopResult TryReroll()
    {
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

            if (LabProfile.Free)
            {
                var next = _progress.Snapshot();
                next.choice.displayedWeapons = DisplayedWeapons(slots);
                var saved = _progressService.Commit(next);
                if (saved != SaveResult.Saved)
                {
                    return Finish(saved == SaveResult.ReloadedExisting ? ShopResult.ReloadedExisting : ShopResult.SaveFailed);
                }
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

        int owner = WeaponOwner(_shop.Slots[slot].ItemId);
        if (owner >= 0) _shop.Member = owner;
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

    private IEnumerable<HeroSaveData> BenchedHeroes() => _characters.CharacterDataList
        .Where(c => !_party.MemberList.Any(m => m.CharacterId == c.Id)).Select(c => _progress.Hero(c.Id));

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

        return _bags.Waiting.FirstOrDefault(w => w.ItemId == id) ?? BenchedHeroes().SelectMany(hero => hero.items).FirstOrDefault(item => item.itemId == id)?.ToBagItem();
    }

    internal BagItem FindGear(int uid, out int owner)
    {
        var item = _bags.FindItem(uid, out owner);
        if (item != null) return item;
        item = _bags.Waiting.FirstOrDefault(w => w.Uid == uid);
        if (item != null) owner = InventoryMember(item.ItemId);
        return item;
    }

    private int InventoryMember(string id)
    {
        int owner = WeaponOwner(id);
        return owner < 0 ? _shop.Member : owner;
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

    public bool CanReceive(BagItem owned, int weaponOwner)
    {
        if (LabProfile.Active == LabMode.Main) return true;
        if (weaponOwner >= 0) return _bagService.CanChange(weaponOwner);
        int owner = _shop.Member;
        if (owned != null) _bags.FindItem(owned.Uid, out owner);
        return owner >= 0 && _bagService.CanChange(owner);
    }

    internal bool IsUnlocked(int owner) => _bagService.CanChange(owner);
    public bool CanSell(BagItem item) => LabProfile.Active == LabMode.Main ||
        _bags.Waiting.Any(w => w.Uid == item.Uid) ||
        (_bagService.CanChange(_shop.Member) && _bagService.CanRemoveWeapon(_bags, _shop.Member, item));

    public int WeaponOwner(string itemId)
    {
        if (LabProfile.Active == LabMode.Main || LabProfile.Free) return -1;
        var item = _items.Get(itemId);
        if (item.Mode == ItemMode.Passive) return -1;
        for (int i = 0; i < _party.MemberList.Count; i++)
            if (_characters.Get(_party.MemberList[i].CharacterId).Role == item.Role) return i;
        return -1;
    }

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
        recipient = weapon && !LabProfile.Free ? WeaponOwner(slot.ItemId) : member;
        item = null;
        if (weapon && recipient < 0) return ShopResult.WeaponOwner;
        if (weapon && !LabProfile.Free && !_bagService.CanChange(recipient)) return ShopResult.Locked;

        if (!weapon && Owned(slot.ItemId) is BagItem existing)
        {
            item = copy.FindGear(existing.Uid, out recipient);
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
            item = new BagItem(copy.TakeUid(), slot.ItemId, slot.Grade, 0, free, 0);
            copy.AddWaiting(item);
            return ShopResult.NewItem;
        }

        // 직접 구매는 최종 배치만 검사하므로 공용함이 가득 차도 장착·합성이 된다.
        var place = target.Value;
        if (place.Member < BagModel.WaitingMember || place.Member >= copy.MemberCount) return ShopResult.OutOfBag;
        recipient = place.Member;
        item = new BagItem(copy.TakeUid(), slot.ItemId, slot.Grade, 0, -1, 0);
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
        if (!BagRules.FindFirstPlace(bag, 0, data.Shape, _items, _size, out var place, allowRotation: false)) return false;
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
            _items, _size, out var place, allowRotation: false)) return false;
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
            }
            return Commit(proposed, -slot.Price, result, slot);
        }

        var owned = Owned(slot.ItemId);
        int weaponOwner = WeaponOwner(slot.ItemId);
        int recipient = weaponOwner >= 0 ? weaponOwner : _shop.Member;
        int refund = 0;
        if (!CanReceive(owned, weaponOwner)) return Finish(ShopResult.Locked);
        using var copy = _bags.CreateCopy();
        if (owned != null)
        {
            var activeItem = copy.FindItem(owned.Uid, out int owner);
            if (activeItem == null)
            {
                var next = _bagService.WriteBack(copy);
                var hero = next.heroes.First(h => h.items.Any(i => i.uid == owned.Uid));
                ItemLevelMath.AddDuplicate(owned, slot.Grade, _grades.GradeDataList);
                hero.items[hero.items.FindIndex(i => i.uid == owned.Uid)] = SavedItem.From(owned);
                _shop.LevelUpText = _progressService.Lab?.Text("itemLevelUp", _items.Get(slot.ItemId).Name, _characters.Get(hero.characterId).Name) ?? $"{_items.Get(slot.ItemId).Name} 레벨 업 ({_characters.Get(hero.characterId).Name})";
                return Commit(next, null, -slot.Price, ShopResult.LevelUp, slot);
            }
            _shop.LevelUpText = _progressService.Lab?.Text("itemLevelUp", _items.Get(slot.ItemId).Name, _characters.Get(_party.MemberList[owner].CharacterId).Name) ?? $"{_items.Get(slot.ItemId).Name} 레벨 업 ({_characters.Get(_party.MemberList[owner].CharacterId).Name})";
            ItemLevelMath.AddDuplicate(activeItem, slot.Grade, _grades.GradeDataList);
        }
        else
        {
            if (weaponOwner >= 0)
            {
                var old = copy.FindItem(EquippedWeapon(recipient).Uid, out _);
                refund = SalePrice(old.Grade);
                copy.RemoveItem(old);
            }
            if (!BagRules.FindFirstPlace(copy.GetBag(recipient), 0, _items.Get(slot.ItemId).Shape, _items, _size, out var place))
            {
                return Finish(ShopResult.NoSpace);
            }

            copy.AddToBag(recipient, new BagItem(copy.TakeUid(), slot.ItemId, slot.Grade, place.rotation, place.x, place.y));
        }

        return Commit(copy, refund - slot.Price, owned == null ? ShopResult.NewItem : ShopResult.LevelUp, slot);
    }

    public ShopResult TrySell(int uid)
    {
        if (_run.Phase.CurrentValue != RunPhase.Shop)
        {
            return Finish(ShopResult.NotShop);
        }

        using var copy = _bags.CreateCopy();
        var waiting = copy.Waiting.FirstOrDefault(w => w.Uid == uid);
        if (waiting != null && InventoryMember(waiting.ItemId) == _shop.Member)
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
        BagFailReason.WeaponOwner => ShopResult.WeaponOwner,
        _ => ShopResult.NoSpace
    };

    private ShopResult Commit(BagModel copy, int priceDelta, ShopResult success, ShopSlot sold = null)
    {
        return Commit(_bagService.WriteBack(copy), copy, priceDelta, success, sold);
    }

    private ShopResult Commit(SaveData next, BagModel copy, int priceDelta, ShopResult success, ShopSlot sold)
    {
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
            _shop.Member = InventoryMember(sold.ItemId);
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
