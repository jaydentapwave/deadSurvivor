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

    internal void Open()
    {
        var legendary = new HashSet<string>(Enumerable.Range(0, _bags.MemberCount).SelectMany(i => _bags.GetBag(i)).Where(i => i.Grade == _grades.LastGrade).Select(i => i.ItemId));
        _shop.Slots = ShopRollMath.Roll(_run.RunSeed.CurrentValue, _rules, _run.ShopBonusSlots.CurrentValue, _party.MemberList.Select(m => _characters.Get(m.CharacterId).Role), _items.ItemDataList, legendary);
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

        _shop.SelectedSlot = slot;
        _shop.SelectedUid = -1;
        _shop.LastResult = null;
        _shop.Changed();
    }

    public void SelectItem(int uid)
    {
        if (_bags.FindItem(uid, out int owner) == null || owner != _shop.Member)
        {
            return;
        }

        _shop.SelectedUid = uid;
        _shop.SelectedSlot = -1;
        _shop.LastResult = null;
        _shop.Changed();
    }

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

        return null;
    }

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

        var owned = Owned(slot.ItemId);
        using var copy = _bags.CreateCopy();
        if (owned != null)
        {
            ItemLevelMath.AddDuplicate(copy.FindItem(owned.Uid, out _), slot.Grade, _grades.GradeDataList);
        }
        else
        {
            if (!FindPlace(copy, _shop.Member, slot.ItemId, 0, out var place))
            {
                return Finish(ShopResult.NoSpace);
            }

            copy.AddToBag(_shop.Member, new BagItem(copy.TakeUid(), slot.ItemId, slot.Grade, place.rotation, place.x, place.y));
        }

        return Commit(copy, -slot.Price, owned == null ? ShopResult.NewItem : ShopResult.LevelUp, slot);
    }

    public ShopResult TrySell(int uid)
    {
        if (_run.Phase.CurrentValue != RunPhase.Shop)
        {
            return Finish(ShopResult.NotShop);
        }

        using var copy = _bags.CreateCopy();
        var item = copy.FindItem(uid, out var owner);
        if (item == null || owner != _shop.Member)
        {
            return Finish(ShopResult.NotFound);
        }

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

        if (!FindPlace(_bags, target, item.ItemId, uid, out var place))
        {
            return Finish(ShopResult.NoSpace);
        }

        return TryDrop(uid, target, place.x, place.y, place.rotation);
    }

    public ShopResult TryDrop(int uid, int target, int x, int y, int rotation)
    {
        if (_run.Phase.CurrentValue != RunPhase.Shop)
        {
            return Finish(ShopResult.NotShop);
        }

        using var copy = _bags.CreateCopy();
        if (copy.FindItem(uid, out int owner) == null || owner != _shop.Member)
        {
            return Finish(ShopResult.NotFound);
        }

        if (!_bagService.TryDrop(copy, uid, target, x, y, rotation, out _))
        {
            return Finish(ShopResult.NoSpace);
        }

        return Commit(copy, 0, ShopResult.Moved);
    }

    private bool FindPlace(BagModel bags, int member, string itemId, int exclude, out (int rotation, int x, int y) place)
    {
        var shape = _items.Get(itemId).Shape;
        for (int rotation = 0; rotation < 4; rotation++)
        {
            for (int y = 0; y < _size.BagHeight; y++)
            {
                for (int x = 0; x < _size.BagWidth; x++)
                {
                    if (BagRules.Fits(bags.GetBag(member), exclude, shape, rotation, x, y, _items, _size.BagWidth, _size.BagHeight, out _))
                    {
                        place = (rotation, x, y);
                        return true;
                    }
                }
            }
        }

        place = default;
        return false;
    }

    private ShopResult Commit(BagModel copy, int priceDelta, ShopResult success, ShopSlot sold = null)
    {
        var next = _bagService.WriteBack(copy);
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

        _shop.SelectedSlot = _shop.SelectedUid = -1;
        _bagService.Adopt(copy);
        return Finish(success);
    }

    private ShopResult Finish(ShopResult result)
    {
        _shop.LastResult = result;
        _shop.Changed();
        return result;
    }
}
