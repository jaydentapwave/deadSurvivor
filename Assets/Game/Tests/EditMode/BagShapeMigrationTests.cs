using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public sealed class BagShapeMigrationTests
{
    private CharacterRepository _characters;
    private BagRulesData _rules;
    private ItemRepository _items;
    private LabCatalog _lab;

    [OneTimeSetUp]
    public void Load()
    {
        var resources = new ResourceService();
        _characters = new CharacterRepository(resources);
        _rules = new BagRulesRepository(resources).Rules;
        _items = new ItemRepository(resources, true);
        _lab = new LabCatalog(resources);
    }

    private SaveData Save(params SavedItem[] gear)
    {
        var save = new SaveData { version = 1 };
        foreach (var character in _characters.CharacterDataList)
        {
            save.heroes.Add(new HeroSaveData { characterId = character.Id, level = 1 });
        }
        save.heroes[0].items.AddRange(gear);
        return save;
    }

    private SaveData Restore(SaveData save, bool lab = false) =>
        SaveRepairUtils.Restore(save, _characters, _items, _rules, 4, 10, new List<string>(), lab: lab ? _lab : null);

    private static SavedItem Gear(string id, int uid, int x, int y) =>
        new() { itemId = id, uid = uid, x = x, y = y, grade = 2 };

    [TestCase("firestaff", 0, 1)]
    [TestCase("axe", 0, 0)]
    [TestCase("banner", 0, 0)]
    [TestCase("lantern", 0, 0)]
    [TestCase("censer", 0, 0)]
    [TestCase("meteorstaff", 0, 3)]
    [TestCase("wand", 0, 3)]
    [TestCase("quiver", 0, 3)]
    [TestCase("leather", 2, 2)]
    [TestCase("robe", 2, 2)]
    [TestCase("vestment", 0, 3)]
    public void LegacyValidGearSurvivesAndReloads(string id, int x, int y)
    {
        var save = Save(Gear(id, 13, x, y), Gear("ring", 17, 1, 0));
        var migrated = Restore(save, true);
        var reloaded = Restore(migrated.Copy(), true);
        var gear = reloaded.heroes[0].items;
        CollectionAssert.AreEquivalent(new[] { 13, 17 }, gear.Select(s => s.uid));
        Assert.AreEqual(2, gear.Single(s => s.itemId == id).grade);
        Assert.AreEqual(x, save.heroes[0].items[0].x);
        Assert.AreEqual(y, save.heroes[0].items[0].y);
        Assert.Greater(reloaded.nextUid, 17);
    }

    [Test]
    public void ValidCurrentPlacementIsUnchangedAndDamagedSavesDoNotRepack()
    {
        var save = Save(Gear("wand", 7, 3, 0));
        var current = Restore(save);
        var wand = current.heroes[0].items.Single();
        Assert.AreEqual((3, 0, 0), (wand.x, wand.y, wand.rotation));
        wand.x = 0;
        wand.y = 3;
        Assert.IsEmpty(Restore(current).heroes[0].items);
        Assert.IsEmpty(Restore(Save(Gear("wand", 7, 3, 3))).heroes[0].items);
        var overlap = Save(Gear("ring", 1, 0, 0), Gear("axe", 2, 0, 0));
        Assert.AreEqual(1, Restore(overlap).heroes[0].items.Count);
    }

    [TestCase(false, 0)]
    [TestCase(true, 0)]
    [TestCase(true, BagModel.WaitingCapacity)]
    public void ExpandedBagUsesOnlyFreeSlotsAndRecoversOnReload(bool lab, int waiting)
    {
        var save = Save(Gear("orb", 1, 0, 0), Gear("spellbook", 2, 2, 0),
            Gear("ironshield", 3, 0, 2), Gear("robe", 4, 2, 2), Gear("ring", 5, 3, 2));
        for (int i = 0; i < waiting; i++)
        {
            save.waitingWeapons.Add(Gear("sword", 10 + i, i, 0));
        }
        var restored = Restore(Restore(save, lab).Copy(), lab);
        var hero = restored.heroes[0];
        var all = hero.items.Concat(hero.bagOverflow).Concat(restored.waitingWeapons);
        CollectionAssert.AreEquivalent(save.heroes[0].items.Concat(save.waitingWeapons).Select(s => (s.uid, s.grade)),
            all.Select(s => (s.uid, s.grade)));
        if (lab && waiting == 0)
        {
            Assert.AreEqual(1, restored.waitingWeapons.Count);
            Assert.IsEmpty(hero.bagOverflow);
            return;
        }

        Assert.AreEqual(waiting, restored.waitingWeapons.Count);
        var pending = hero.bagOverflow.Single();
        hero.items.Clear();
        var recovered = Restore(restored.Copy(), lab).heroes[0];
        Assert.IsEmpty(recovered.bagOverflow);
        Assert.AreEqual(pending.uid, recovered.items.Single().uid);
    }

    [Test]
    public void PreviousRevisionKeepsRotatedAndPendingGearThroughTwoLoads()
    {
        var sword = Gear("sword", 17, 3, 0);
        sword.rotation = 1;
        var save = Save(sword, Gear("shortbow", 19, 0, 3), Gear("ironshield", 23, 0, 0));
        save.bagShapeRevision = 1;
        save.heroes[0].bagOverflow.Add(Gear("ring", 24, 2, 1));
        var waiting = Gear("axe", 25, 0, 0);
        waiting.rotation = 3;
        save.waitingWeapons.Add(waiting);
        var restored = Restore(save, true);
        Assert.AreEqual(2, restored.bagShapeRevision);
        Assert.AreEqual(1, sword.rotation);
        Assert.AreEqual(3, waiting.rotation);
        var again = Restore(restored.Copy(), true);
        var hero = again.heroes[0];
        CollectionAssert.AreEquivalent(new[] { 17, 19, 23, 24 }, hero.items.Select(i => i.uid));
        Assert.True(hero.items.Concat(again.waitingWeapons).All(i => i.rotation == 0 && i.grade == 2));
        Assert.AreEqual(25, again.waitingWeapons.Single().uid);
        CollectionAssert.AreEqual(restored.heroes[0].items.Select(i => (i.uid, i.x, i.y)),
            hero.items.Select(i => (i.uid, i.x, i.y)));
    }

    [Test]
    public void ExpandedGreatswordsPreserveAttackAndOverflowWithFullStorage()
    {
        var save = Save(Enumerable.Range(0, 4).Select(i => Gear("greatsword", 10 + i, 0, i)).ToArray());
        save.bagShapeRevision = 1;
        save.heroes[0].bagOverflow.Add(Gear("wand", 14, 0, 0));
        for (int i = 0; i < BagModel.WaitingCapacity; ++i)
            save.waitingWeapons.Add(Gear("sword", 30 + i, i, 0));
        var restored = Restore(Restore(save, true).Copy(), true);
        var hero = restored.heroes[0];
        Assert.AreEqual(2, hero.items.Count);
        Assert.AreEqual(3, hero.bagOverflow.Count);
        CollectionAssert.AreEquivalent(new[] { 10, 11, 12, 13, 14 },
            hero.items.Concat(hero.bagOverflow).Select(i => i.uid));
        Assert.AreEqual(BagModel.WaitingCapacity, restored.waitingWeapons.Count);
    }

    [TestCase("missing", 0, 0)]
    [TestCase("ring", 0, 1)]
    [TestCase("ring", 4, 0)]
    [TestCase("ring", 0, 1, true)]
    public void OneCorruptEntryDoesNotDiscardValidRotatedGear(string id, int x, int y, bool invalidFirst = false)
    {
        var sword = Gear("sword", 10, 0, 0);
        sword.rotation = 1;
        var bad = Gear(id, 12, x, y);
        var save = Save(invalidFirst ? bad : sword, invalidFirst ? sword : bad, Gear("whetstone", 20, 3, 3));
        save.bagShapeRevision = 1;
        var again = Restore(Restore(save, true).Copy(), true);
        var gear = again.heroes[0].items;
        CollectionAssert.AreEquivalent(new[] { 10, 20 }, gear.Select(i => i.uid));
        Assert.AreEqual((2, 0), (gear[0].grade, gear[0].rotation));
        Assert.AreEqual(1, sword.rotation);
    }
}
