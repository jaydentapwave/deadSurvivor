using System;
using System.Collections.Generic;
using R3;

public sealed class ShopSlot
{
    public string ItemId;
    public int Grade;
    public int LootUid;
    public string LootKey;
    public int Price;
    public bool Bonus;
    public bool Sold;
}

public enum ShopResult
{
    NewItem,
    WaitingFull,
    Merged,
    Stored,
    LevelUp,
    SoldItem,
    Moved,
    NotShop,
    Sold,
    NotEnoughSoulStones,
    NoSpace,
    NotFound,
    SaveFailed,
    Locked,
    ReloadedExisting,
    LastAttack,
    OutOfBag,
    Overlap,
    Rerolled,
    NoNewOffers
}

public sealed class ShopModel : IDisposable
{
    public List<ShopSlot> Slots { get; internal set; } = new();
    public int RerollCount { get; internal set; }
    public int Member { get; internal set; }
    public int SelectedSlot { get; internal set; } = -1;
    public int SelectedUid { get; internal set; } = -1;
    public string LevelUpText { get; internal set; }
    public ShopResult? LastResult { get; internal set; }

    private readonly ReactiveProperty<int> _version = new(0);
    public ReadOnlyReactiveProperty<int> Version => _version;

    internal void Changed() => _version.Value++;
    public void Dispose() => _version.Dispose();
}
