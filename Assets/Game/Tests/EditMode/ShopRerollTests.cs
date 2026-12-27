using System.Linq;
using F15;
using NUnit.Framework;

internal sealed class ShopRerollTests : ClasslessFixture
{
    private void FirstShop()
    {
        Start();
        ClearZone();
        Choose(2);
        Assert.AreEqual(RunPhase.Shop, c.RunModel.Phase.CurrentValue);
    }

    [Test]
    public void CannotRegenerateClaimedGearOrSellOwnedItems()
    {
        FirstShop();
        int balance = c.Progress.SoulStones.CurrentValue;
        var uid = c.Shop.Slots[0].LootUid;
        Assert.AreEqual(ShopResult.NewItem, c.ShopService.TryBuy(0));
        Assert.AreEqual(ShopResult.NotShop, c.ShopService.TrySell(uid));
        Assert.AreEqual(ShopResult.NotShop, c.ShopService.TryReroll());
        Assert.AreEqual(ShopResult.Sold, c.ShopService.TryBuy(0));
        Assert.AreEqual(balance, Load().Progress.SoulStones.CurrentValue);
        Assert.AreEqual(uid, Load().Progress.WaitingWeapons.Single().uid);
        c.RunService.OpenStageMap();
        Assert.AreEqual(RunPhase.Shop, c.RunModel.Phase.CurrentValue);
        int remaining = c.RunService.RemainingLoot;
        files.FailReplace = true;
        ShopTestSetup.ExpectWriteFailure();
        Assert.False(c.RunService.FinishLoot(true));
        Assert.AreEqual(remaining, Load().Progress.Snapshot().choice.loot.Count);
        files.FailReplace = false;
        Assert.True(c.RunService.FinishLoot(true));
        Assert.AreEqual(RunPhase.Map, c.RunModel.Phase.CurrentValue);
        Assert.AreEqual(uid, Load().Progress.WaitingWeapons.Single().uid);
    }

    [Test]
    public void FieldDropsStopAtCapacityAndAreLostOnAbandon()
    {
        Start();
        c.RunService.CollectFieldLoot(10000, 0);
        Assert.AreEqual(4, c.RunService.FieldDropCount);
        Assert.IsEmpty(Load().Progress.Snapshot().choice.loot);
        c.RunModel.SetPaused(true);
        c.RunService.Abandon();
        Assert.Zero(c.RunService.FieldDropCount);
        Assert.IsEmpty(Load().Progress.Snapshot().choice.loot);
    }

    [Test]
    public void LatestEligibleWeightIsUsedOncePerZoneIncludingDuplicateKeys()
    {
        var next = c.Progress.Snapshot();
        foreach (var id in new[] { "sword", "axe", "axe", "longbow" })
            next.choice.reservations.Add(new FreeReservation { key = "same", itemId = id });
        c.ProgressService.Commit(next);
        Start();
        var pool = (ItemData[])typeof(RunService).GetField("_ordinaryWeapons",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(c.RunService);
        Assert.AreEqual(2, pool.Count(i => i.Id == "axe"));
        Assert.AreEqual(1, pool.Count(i => i.Id == "sword"));
        Assert.AreEqual(0, pool.Count(i => i.Id == "longbow"));
        ClearZone();
        CollectionAssert.AreEqual(new[] { "sword", "axe", "longbow" },
            Load().Progress.Snapshot().choice.reservations.Select(r => r.itemId));
        Choose();
        Assert.True(c.RunService.FinishLoot(true));
        var weights = c.Progress.Snapshot().choice.reservations.Select(r => r.itemId).ToArray();
        c.RunService.Abandon();
        CollectionAssert.AreEqual(weights, Load().Progress.Snapshot().choice.reservations.Select(r => r.itemId));
    }

    [TestCase(3, 1)]
    [TestCase(4, 0)]
    public void OrdinaryKillRollBoundary(int roll, int expected)
    {
        int order = c.Stage.zones[0].order;
        int seed = Enumerable.Range(1, 10000).First(i =>
            new System.Random(unchecked(i * 16777619 ^ order)).Next(100) == roll);
        c.RunService.DepartWithChoices(seed, 1);
        c.RunService.CollectFieldLoot(0, 0);
        Assert.Zero(c.RunService.FieldDropCount);
        c.RunService.CollectFieldLoot(1, 0);
        Assert.AreEqual(expected, c.RunService.FieldDropCount);
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(66)]
    public void MainShopRerollsWithoutSpendingOrWriting(int balance)
    {
        LabProfile.Switch(LabMode.Main, null, reload);
        var storage = new ShopTestFiles();
        c = ShopTestSetup.Open(storage, balance);
        storage.FailReplace = true;
        for (int i = 1; i <= 6; i++)
        {
            Assert.AreEqual(ShopResult.Rerolled, c.ShopService.TryReroll());
            Assert.AreEqual(i, c.Shop.RerollCount);
            Assert.AreEqual(balance, c.Progress.SoulStones.CurrentValue);
        }
    }
}
