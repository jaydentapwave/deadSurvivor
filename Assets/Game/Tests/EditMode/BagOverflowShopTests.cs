using System.Linq;
using F15;
using NUnit.Framework;

internal sealed class BagOverflowShopTests : ClasslessFixture
{
    private SavedItem OpenMigratedShop(bool expedition, int grade)
    {
        if (!expedition)
        {
            LabProfile.Switch(LabMode.Main, null, reload);
            c = Load();
        }
        var save = c.Progress.Snapshot();
        save.bagShapeRevision = 0;
        save.soulStones = 10000;
        var hero = save.heroes[0];
        hero.items.Clear();
        void Place(string id, int x, int y)
        {
            hero.items.Add(new SavedItem { uid = save.nextUid++, itemId = id, x = x, y = y, grade = grade });
        }
        Place("orb", 0, 0);
        Place("spellbook", 2, 0);
        Place("ironshield", 0, 2);
        Place("robe", 2, 2);
        Place("ring", 3, 2);
        if (expedition)
        {
            for (int i = 0; i < BagModel.WaitingCapacity; i++)
            {
                save.waitingWeapons.Add(new SavedItem { uid = save.nextUid++, itemId = "sword", x = i });
            }
        }
        Assert.AreEqual(SaveResult.Saved, c.ProgressService.Commit(save));
        c = Load();
        c.PartyService.CreateParty();
        c.BagService.ResetRun();
        c.RunModel.SetPhase(RunPhase.Shop);
        c.ShopService.SelectMember(1);
        return c.Progress.Hero(hero.characterId).bagOverflow.Single();
    }

    [TestCase(false)]
    [TestCase(true)]
    public void DuplicateUpgradesOverflowAndReloadKeepsOriginalUid(bool expedition)
    {
        var stored = OpenMigratedShop(expedition, 2);
        if (expedition)
        {
            c.SetTestLoot(stored.itemId);
            using var preview = c.BagModel.CreateCopy();
            Assert.AreEqual(ShopResult.LevelUp, c.ShopService.PrepareLab(preview, c.Shop.Slots[0],
                1, null, out int owner, out var upgraded));
            Assert.Less(owner, 0);
            Assert.AreEqual((stored.uid, 1), (upgraded.Uid, upgraded.Exp));
            Assert.Zero(c.ShopService.Owned(stored.itemId).Exp);
        }
        else
        {
            ShopTestSetup.Offer(c, stored.itemId, 0);
        }
        int balance = c.Progress.SoulStones.CurrentValue;
        int price = c.Shop.Slots[0].Price;
        Assert.AreEqual(ShopResult.LevelUp, c.ShopService.TryBuy(0));
        var reloaded = Load().Progress.Snapshot();
        var unique = reloaded.heroes.SelectMany(h => h.items.Concat(h.bagOverflow))
            .Concat(reloaded.waitingWeapons).Single(s => s.itemId == stored.itemId);
        Assert.AreEqual((stored.uid, 2, 1), (unique.uid, unique.grade, unique.exp));
        Assert.AreEqual(balance - price, reloaded.soulStones);
        if (expedition)
        {
            Assert.IsEmpty(reloaded.choice.loot);
            Assert.AreEqual(BagModel.WaitingCapacity, reloaded.waitingWeapons.Count);
        }
    }

    [Test]
    public void MaximumGradeOverflowIsExcludedFromFullCatalogRoll()
    {
        var stored = OpenMigratedShop(false, c.GradeRepository.LastGrade);
        c.ShopRules.slotCount = c.ItemRepository.ItemDataList.Count();
        c.ShopService.Open();
        Assert.IsNotEmpty(c.Shop.Slots);
        Assert.IsFalse(c.Shop.Slots.Any(slot => slot.ItemId == stored.itemId));
    }
}
