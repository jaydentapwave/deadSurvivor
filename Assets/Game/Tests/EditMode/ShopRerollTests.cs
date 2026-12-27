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
    public void RepeatedRerollsKeepBalanceAndResetSequenceAtTheNextZone()
    {
        FirstShop();
        int balance = c.Progress.SoulStones.CurrentValue;
        for (int i = 0; i < 6; i++)
        {
            Assert.AreEqual(i, c.Shop.RerollCount);
            var previous = c.Shop.Slots.Select(s => (s.ItemId, s.Grade)).ToArray();
            Assert.AreEqual(ShopResult.Rerolled, c.ShopService.TryReroll());
            CollectionAssert.AreNotEquivalent(previous, c.Shop.Slots.Select(s => (s.ItemId, s.Grade)).ToArray());
            Assert.AreEqual(balance, c.Progress.SoulStones.CurrentValue);
            Assert.AreEqual(balance, Load().Progress.SoulStones.CurrentValue);
        }
        c.RunService.OpenStageMap();
        Assert.AreEqual(ShopResult.NotShop, c.ShopService.TryReroll());
        c.RunService.Depart("z2");
        ClearZone();
        Assert.AreEqual(RunPhase.Shop, c.RunModel.Phase.CurrentValue);
        Assert.Zero(c.Shop.RerollCount);
        Assert.AreEqual(ShopResult.Rerolled, c.ShopService.TryReroll());
        c.RunService.OpenStageMap();
        c.RunService.Depart("d1");
        ClearZone();
        Choose();
        int bonus = c.Shop.Slots.Count(s => s.Bonus);
        Assert.Positive(bonus);
        Assert.AreEqual(ShopResult.Rerolled, c.ShopService.TryReroll());
        Assert.AreEqual(bonus, c.Shop.Slots.Count(s => s.Bonus));
    }

    [Test]
    public void ReplacesSoldStockAndPreservesGearAndChoice()
    {
        FirstShop();
        CollectionAssert.AreEqual(new[] { "sword", "throwingknife" }, c.ShopService.DisplayedWeapons());
        Assert.AreEqual(ShopResult.NewItem, c.ShopService.TryBuy(4));
        int uid = c.BagModel.Waiting.Single().Uid;
        var saved = c.Progress.Snapshot();
        var equipped = saved.heroes.SelectMany(h => h.items).Select(i => i.uid).ToArray();
        Assert.AreEqual(ShopResult.Rerolled, c.ShopService.TryReroll());
        Assert.AreEqual(6, c.Shop.Slots.Count);
        Assert.True(c.Shop.Slots.All(s => !s.Sold));
        Assert.AreEqual(-1, c.Shop.SelectedUid);
        Assert.AreEqual(uid, c.BagModel.Waiting.Single().Uid);
        var after = Load().Progress.Snapshot();
        Assert.AreEqual(saved.soulStones, after.soulStones);
        Assert.AreEqual(uid, after.waitingWeapons.Single().uid);
        CollectionAssert.AreEqual(equipped, after.heroes.SelectMany(h => h.items).Select(i => i.uid).ToArray());
        Assert.IsEmpty(after.choice.reservations);
        Assert.AreEqual(saved.choice.displayKey, after.choice.displayKey);
        CollectionAssert.AreEqual(c.ShopService.DisplayedWeapons(), after.choice.displayedWeapons);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void SaveFailurePreservesSelectionAndSequence(bool first)
    {
        FirstShop();
        if (!first)
        {
            Assert.AreEqual(ShopResult.Rerolled, c.ShopService.TryReroll());
        }
        c.ShopService.SelectSlot(1);
        var stock = c.Shop.Slots;
        int balance = c.Progress.SoulStones.CurrentValue;
        int count = c.Shop.RerollCount;
        files.FailReplace = true;
        ShopTestSetup.ExpectWriteFailure();
        Assert.AreEqual(ShopResult.SaveFailed, c.ShopService.TryReroll());
        Assert.AreSame(stock, c.Shop.Slots);
        Assert.AreEqual(1, c.Shop.SelectedSlot);
        Assert.AreEqual(count, c.Shop.RerollCount);
        Assert.AreEqual(balance, c.Progress.SoulStones.CurrentValue);
        files.FailReplace = false;
        Assert.AreEqual(ShopResult.Rerolled, c.ShopService.TryReroll());
        Assert.AreEqual(-1, c.Shop.SelectedSlot);
        Assert.AreEqual(balance, Load().Progress.SoulStones.CurrentValue);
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
