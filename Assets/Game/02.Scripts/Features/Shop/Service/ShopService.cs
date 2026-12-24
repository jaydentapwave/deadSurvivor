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

    internal void OpenLab(ZoneData zone) => Open(zone);
    internal void Open() => Open(null);
    private void Open(ZoneData zone)
    {
        var legendary = new HashSet<string>(Enumerable.Range(0, _bags.MemberCount).SelectMany(i => _bags.GetBag(i)).Where(i => i.Grade == _grades.LastGrade).Select(i => i.ItemId));
        legendary.UnionWith(_bags.Waiting.Where(w => w.Grade == _grades.LastGrade).Select(w => w.ItemId));
        legendary.UnionWith(BenchedHeroes().SelectMany(h => h.items)
            .Where(item => item.grade == _grades.LastGrade).Select(item => item.itemId));
        if (zone != null)
        {
            _shop.Slots = ShopRollMath.Roll(unchecked(_run.RunSeed.CurrentValue * 16777619 ^ zone.order),
                _rules, zone.reward.shopBonusSlots, Array.Empty<string>(),
                _items.ItemDataList.Where(item => item.Mode == ItemMode.Passive), legendary,
                _progressService.Lab.Rules.shopSupportSlots);
            int seed = unchecked((_run.RunSeed.CurrentValue * 16777619 ^ zone.order) + 104729);
            var random = new Random(seed);
            var roles = _party.MemberList.Select(m => _characters.Get(m.CharacterId).Role)
                .OrderBy(_ => random.Next()).ToArray();
            var weapons = _items.ItemDataList.Where(item => item.Mode != ItemMode.Passive);
            var offers = ShopRollMath.Roll(seed, _rules, 0, roles, weapons, legendary,
                _progressService.Lab.Rules.shopWeaponSlots);
            if (_run.ClearedZoneCount.CurrentValue == 1 && offers.Count >= 2)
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
            _shop.Slots.AddRange(offers);
        }
        else _shop.Slots = ShopRollMath.Roll(_run.RunSeed.CurrentValue, _rules, _run.ShopBonusSlots.CurrentValue, _party.MemberList.Select(m => _characters.Get(m.CharacterId).Role), _items.ItemDataList, legendary);
        _placement = null;
        _shop.Member = 0;
        _shop.SelectedSlot = _shop.SelectedUid = -1;
        _shop.LastResult = null;
        _shop.Changed();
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
        _placement = null;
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
        _placement = null;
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

        _placement = null;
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

        return BenchedHeroes().SelectMany(hero => hero.items).FirstOrDefault(item => item.itemId == id)?.ToBagItem();
    }

    internal BagItem FindGear(int uid, out int owner)
    {
        var item = _bags.FindItem(uid, out owner);
        if (item != null) return item;
        item = _bags.Waiting.FirstOrDefault(w => w.Uid == uid);
        if (item != null) owner = WeaponOwner(item.ItemId);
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

    public bool CanReceive(BagItem owned, int weaponOwner)
    {
        if (LabProfile.Active == LabMode.Main) return true;
        if (weaponOwner >= 0) return _bagService.CanChange(weaponOwner);
        int owner = _shop.Member;
        if (owned != null) _bags.FindItem(owned.Uid, out owner);
        return owner >= 0 && _bagService.CanChange(owner);
    }

    public bool CanSell(BagItem item) => LabProfile.Active == LabMode.Main ||
        _bags.Waiting.Any(w => w.Uid == item.Uid) ||
        (_bagService.CanChange(_shop.Member) && (_items.Get(item.ItemId).Mode == ItemMode.Passive ||
            _bags.GetBag(_shop.Member).Any(other => other.Uid != item.Uid && _items.Get(other.ItemId).Mode != ItemMode.Passive)));

    public int WeaponOwner(string itemId)
    {
        if (LabProfile.Active == LabMode.Main) return -1;
        var item = _items.Get(itemId);
        if (item.Mode == ItemMode.Passive) return -1;
        for (int i = 0; i < _party.MemberList.Count; i++)
            if (_characters.Get(_party.MemberList[i].CharacterId).Role == item.Role) return i;
        return -1;
    }

    public BagItem EquippedWeapon(int owner) =>
        _bags.GetBag(owner).First(item => _items.Get(item.ItemId).Mode != ItemMode.Passive);

    private BagTarget? _placement;

    public void ClearInspection()
    {
        if (_shop.SelectedUid < 0 && _shop.SelectedSlot < 0) return;
        _shop.SelectedUid = _shop.SelectedSlot = -1;
        _placement = null;
        _shop.LastResult = null;
        _shop.Changed();
    }

    public void ChoosePlacement(BagTarget target)
    {
        if (LabProfile.Active == LabMode.Main || _shop.SelectedSlot < 0 ||
            _items.Get(_shop.Slots[_shop.SelectedSlot].ItemId).Mode != ItemMode.Passive ||
            target.Member < 0 || target.Member >= _bags.MemberCount) return;
        _shop.Member = target.Member;
        _placement = target;
        _shop.LastResult = null;
        _shop.Changed();
    }

    // Both inspection and checkout apply this operation to a disposable copy.
    internal ShopResult PrepareLab(BagModel copy, ShopSlot slot, int member, BagTarget? target,
        out int recipient, out BagItem item, out int refund)
    {
        refund = 0;
        recipient = member;
        var definition = _items.Get(slot.ItemId);
        item = null;
        if (definition.Mode != ItemMode.Passive)
        {
            recipient = WeaponOwner(slot.ItemId);
            if (recipient < 0 || recipient != member) return ShopResult.WeaponOwner;
            if (!_bagService.CanChange(recipient)) return ShopResult.Locked;
            if (copy.Waiting.Count >= BagModel.WaitingCapacity) return ShopResult.WaitingFull;
            int free = Enumerable.Range(0, BagModel.WaitingCapacity).First(i => copy.WaitingAt(i) == null);
            item = new BagItem(copy.TakeUid(), slot.ItemId, slot.Grade, 0, free, 0);
            copy.AddWaiting(item);
            return ShopResult.NewItem;
        }
        var owned = Owned(slot.ItemId);
        if (owned != null)
        {
            item = copy.FindItem(owned.Uid, out recipient);
            if (item == null || !_bagService.CanChange(recipient)) return ShopResult.Locked;
            ItemLevelMath.AddDuplicate(item, slot.Grade, _grades.GradeDataList);
            return ShopResult.LevelUp;
        }
        if (!_bagService.CanChange(member)) return ShopResult.Locked;
        var bag = copy.GetBag(member);
        bool fits = BagRules.FindFirstPlace(bag, 0, definition.Shape, _items, _size, out var place);
        if (fits && definition.BonusNeedsAdjacent && definition.Mode == ItemMode.Passive)
        {
            var weapons = bag.Where(entry => _items.Get(entry.ItemId).Mode != ItemMode.Passive &&
                EquipmentStatService.IsTargetMatched(definition.BonusTarget, _items.Get(entry.ItemId).Mode)).ToList();
            var candidate = new BagItem(copy.NextUid, slot.ItemId, slot.Grade, 0, 0, 0);
            int left = target?.X ?? 0;
            int top = target?.Y ?? 0;
            int right = target.HasValue ? left + 1 : _size.BagWidth;
            int bottom = target.HasValue ? top + 1 : _size.BagHeight;
            bool found = false;
            for (int rotation = 0; rotation < 4 && !found; rotation++)
            {
                candidate.Rotation = rotation;
                for (int y = top; y < bottom && !found; y++)
                {
                    candidate.Y = y;
                    for (int x = left; x < right; x++)
                    {
                        candidate.X = x;
                        if (weapons.Any(weapon => BagRules.IsAdjacent(candidate, weapon, _items)) &&
                            BagRules.Fits(bag, 0, definition.Shape, rotation, x, y, _items, _size.BagWidth, _size.BagHeight, out _))
                        {
                            place = (rotation, x, y);
                            found = true;
                            break;
                        }
                    }
                }
            }
        }
        if (target is BagTarget cell)
        {
            place.x = cell.X;
            place.y = cell.Y;
            fits = BagRules.Fits(bag, 0, definition.Shape, place.rotation, cell.X, cell.Y, _items,
                _size.BagWidth, _size.BagHeight, out var reason);
            for (int step = 1; !fits && step < 4; step++)
            {
                int rotation = (place.rotation + step) % 4;
                if (BagRules.Fits(bag, 0, definition.Shape, rotation, cell.X, cell.Y, _items,
                    _size.BagWidth, _size.BagHeight, out _))
                {
                    place.rotation = rotation;
                    fits = true;
                }
            }
            if (!fits)
            {
                item = new BagItem(copy.NextUid, slot.ItemId, slot.Grade, place.rotation, cell.X, cell.Y);
                return reason == BagFailReason.Overlap ? ShopResult.Overlap : ShopResult.OutOfBag;
            }
        }
        if (!fits) return ShopResult.NoSpace;
        item = new BagItem(copy.TakeUid(), slot.ItemId, slot.Grade, place.rotation, place.x, place.y);
        copy.AddToBag(member, item);
        return ShopResult.NewItem;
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

    internal BagTarget? Placement => _placement;

    public int SalePrice(int grade) => (int)Math.Floor(_rules.buyPrices[grade] * (double)_rules.sellRatio);
    public ShopResult TryBuy(int index)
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
            bool selected = _shop.SelectedSlot == index;
            int target = selected ? _shop.Member : WeaponOwner(slot.ItemId);
            var result = PrepareLab(proposed, slot, target < 0 ? _shop.Member : target,
                selected ? _placement : null, out _, out var purchased, out int returned);
            if (result != ShopResult.NewItem && result != ShopResult.LevelUp) return Finish(result);
            if (result == ShopResult.LevelUp)
            {
                var previous = Owned(slot.ItemId);
                string change = _progressService.Lab.Text(purchased.Grade > previous.Grade ? "weaponGradeUp" :
                    purchased.Exp > previous.Exp ? "weaponExpUp" : "weaponUnchanged");
                _shop.LevelUpText = $"{_items.Get(slot.ItemId).Name} · {change}";
            }
            return Commit(proposed, returned - slot.Price, result, slot);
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
        if (waiting != null && WeaponOwner(waiting.ItemId) == _shop.Member)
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
            return Finish(ShopResult.Locked);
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

    // 미리보기와 확정은 모두 사본에서만 실행한다. 대기 무기는 직업 확인 뒤에만 가방에 넣는다.
    private ShopResult PlanDrop(BagModel copy, int uid, BagTarget place, int rotation)
    {
        var item = copy.FindItem(uid, out int owner);
        bool waiting = item == null;
        if (waiting)
        {
            item = copy.Waiting.FirstOrDefault(w => w.Uid == uid);
            if (item == null) return ShopResult.NotFound;
            owner = WeaponOwner(item.ItemId);
        }
        if (owner < 0 || owner != _shop.Member) return ShopResult.NotFound;
        if (place.Member == BagModel.WaitingMember && _items.UsesAutoWeapons)
        {
            if (place.X < 0 || place.X >= BagModel.WaitingCapacity || place.Y != 0) return ShopResult.OutOfBag;
            if (_items.Get(item.ItemId).Mode == ItemMode.Passive) return ShopResult.WeaponOwner;
            if (!waiting && !CanSell(item)) return ShopResult.Locked;
            var target = copy.WaitingAt(place.X);
            if (target != null && !CanMerge(item, target)) return ShopResult.Overlap;
            if (waiting) copy.RemoveWaiting(item);
            else copy.RemoveItem(item);
            if (target != null)
            {
                target.Grade++;
                return ShopResult.Merged;
            }
            item.X = place.X;
            item.Y = 0;
            copy.AddWaiting(item);
            return ShopResult.Stored;
        }
        if (place.Member < 0 || place.Member >= copy.MemberCount) return ShopResult.OutOfBag;
        if (waiting)
        {
            if (place.Member != owner) return ShopResult.WeaponOwner;
            copy.RemoveWaiting(item);
            copy.AddToBag(owner, item);
        }

        if (!_bagService.TryApply(copy, uid, rotation, place, out var reason))
        {
            return reason switch
            {
                BagFailReason.OutOfBag => ShopResult.OutOfBag,
                BagFailReason.Overlap => ShopResult.Overlap,
                BagFailReason.Locked => ShopResult.Locked,
                BagFailReason.WeaponOwner => ShopResult.WeaponOwner,
                _ => ShopResult.NoSpace
            };
        }
        return copy.FindItem(uid, out _) == null ? ShopResult.Merged : ShopResult.Moved;
    }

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
            _shop.Member = WeaponOwner(sold.ItemId);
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
