using System;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

internal abstract class ClasslessFixture
{
    internal sealed class Reload : ISceneReloader
    {
        public bool Success = true;
        public bool TryReloadActiveScene() => Success;
    }

    protected readonly Reload reload = new();
    protected F15.ShopTestFiles files;
    protected TestRunContext c;
    protected TestRunContext Load() => new(files: files, saveDirectory: LabProfile.Directory("test", LabProfile.Active));

    [SetUp]
    public void Open()
    {
        files = new F15.ShopTestFiles();
        LabProfile.Switch(LabMode.Command, "stage_1_1", reload);
        c = Load();
        var save = c.Progress.Snapshot();
        save.passiveSeed = 101;
        Assert.AreEqual(SaveResult.Saved, c.ProgressService.Commit(save));
    }

    [TearDown]
    public void Close()
    {
        reload.Success = true;
        LabProfile.Switch(LabMode.Main, null, reload);
        StageSelection.Clear();
    }

    protected void Start() => c.RunService.DepartWithChoices(101, 1);
    protected void ClearZone()
    {
        for (int i = 0; i < 2000 && c.TravelModel.IsTraveling; i++) c.RunService.Step(c.RunRules.SimStep);
        c.PrepareZoneClearStep();
        c.RunService.Step(c.RunRules.SimStep);
    }

    protected void Choose(int index = 0)
    {
        var run = c.RunService;
        run.ChooseLab(run.ChoosingHero.characterId, run.Choices[index].id, run.LabScreenVersion);
    }
}

internal sealed class ClasslessGearTests : ClasslessFixture
{
    [Test]
    public void All80Pairs()
    {
        Start();
        c.RunModel.SetPhase(RunPhase.Shop);
        var weapons = c.ItemRepository.ItemDataList.Where(w => w.Mode != ItemMode.Passive).ToArray();
        Assert.AreEqual(20, weapons.Length);
        for (int i = 0; i < 4; i++)
        foreach (var w in weapons)
        {
            using var bag = new BagModel();
            bag.Reset(4, 100);
            var offer = new ShopSlot { ItemId = w.Id };
            Assert.AreEqual(ShopResult.NewItem, c.ShopService.PrepareLab(bag, offer, i, BagTarget.Cell(i, 0, 0), out _, out var gear), w.Id);
            Assert.AreEqual(SaveResult.Saved, c.ProgressService.Commit(c.BagService.WriteBack(bag)));
            Assert.AreEqual(gear.Uid, Load().Progress.Hero(c.PartyModel.MemberList[i].CharacterId).items.Single().uid);
        }
    }

    [Test]
    public void FailedSwitchRetainsExpeditionSaveAndStage()
    {
        reload.Success = false;
        Assert.False(LabProfile.Switch(LabMode.Main, null, reload));
        Assert.AreEqual(LabMode.Command, LabProfile.Active);
        Assert.True(LabProfile.Free);
        Assert.AreEqual(System.IO.Path.Combine("test", "lab-free-command"), LabProfile.Directory("test", LabProfile.Active));
        Assert.AreEqual("test", LabProfile.Directory("test", LabMode.Main));
    }
}

internal sealed class ClasslessRunTests : ClasslessFixture
{
    [TestCase(false)]
    [TestCase(true)]
    public void BothPaths(bool detour)
    {
        string[] route = detour ? new[] { "z1", "z2", "d1", "z3", "z4" } : new[] { "z1", "z2", "z3", "z4" };
        string[] owners = { "bruno", "lena", "mira", "bolt" };
        int serial = 0;
        int[] milestones = { 1, 3, 6, 8, 9, 11, 14, 16 };
        int[] offsets = { 45, 30, 15, 0 };
        for (int run = 0; run < 4; run++)
        {
            c = Load();
            Start();
            for (int i = 0; i < route.Length; i++)
            {
                if (i > 0) c.RunService.Depart(route[i]);
                ClearZone();
                int clears = run * route.Length + i + 1;
                if (milestones.Contains((clears - 1) % 16 + 1))
                {
                    int member = serial % owners.Length;
                    Assert.AreEqual(owners[member], c.RunService.ChoosingHero.characterId, $"누적 {clears}");
                    Assert.AreEqual(2 + member + 4 * (serial / 4), c.RunService.LearningLevel);
                    serial++;
                    Choose();
                }
                Assert.AreEqual(serial, c.Progress.Snapshot().choice.serial);
                Assert.IsNull(c.RunService.ChoosingHero);
                for (int member = 0; member < owners.Length; member++)
                {
                    var hero = c.Progress.Hero(owners[member]);
                    int total = offsets[member] + clears * 30;
                    Assert.AreEqual(1 + total / 60, hero.level);
                    Assert.AreEqual(total % 60, hero.exp);
                }
                if (i == route.Length - 1)
                {
                    Assert.AreEqual(RunOutcome.Win, c.RunModel.Outcome.CurrentValue);
                    c.RunService.OpenShop();
                    Assert.AreEqual(RunPhase.Shop, c.RunModel.Phase.CurrentValue);
                    Assert.IsNotEmpty(c.Shop.Slots);
                }
                else
                {
                    Assert.AreEqual(RunPhase.Shop, c.RunModel.Phase.CurrentValue);
                    c.RunService.OpenStageMap();
                }
            }
        }
    }
}

internal sealed class ClasslessChoiceTests : ClasslessFixture
{
    [TestCase("")]
    [TestCase("firestaff")]
    public void FirstMigratedOfferHonorsLenasPreview(string advertised)
    {
        var save = c.Progress.Snapshot();
        save.choice.pending = new FreeOffer { heroId = "lena", key = "old/card", level = 3,
            candidateIds = new[] { "freeMagic" }, offerIds = new[] { advertised } };
        ClasslessChoices.Accept(save, "freeMagic");
        CollectionAssert.AreEqual(string.IsNullOrEmpty(advertised) ? Array.Empty<string>() : new[] { advertised },
            save.choice.reservations.Select(r => r.itemId));
        Assert.False(save.choice.reservations.Any(r => r.opening));
    }

    [Test]
    public void EligiblePoolAndOffer()
    {
        var lab = c.ProgressService.Lab;
        var save = c.Progress.Snapshot();
        var hero = save.heroes.Single(h => h.characterId == "bruno");
        void ProposeBruno(string key)
        {
            save.choice.grants.Add(new FreeSkillGrant { heroId = "bruno", level = 2, key = key });
            ClasslessChoices.Propose(save, lab, c.ItemRepository);
        }
        ProposeBruno("a");
        CollectionAssert.AreEqual(new[] { "freeSweep", "freeHaste", "freePrecision" }, save.choice.pending.candidateIds);
        Assert.AreEqual("longbow", save.choice.pending.offerIds[2]);
        ClasslessChoices.Accept(save, "freePrecision");
        Assert.AreEqual(1, save.choice.reservations.Count);
        foreach (var row in lab.PassivesByOrder.Where(p => p.id != "freeSweep" && p.id != "freeHealth"))
            hero.passives.Add(new PassiveRank { id = row.id, rank = 3 });
        ProposeBruno("b");
        CollectionAssert.AreEquivalent(new[] { "freeSweep", "freeHealth" }, save.choice.pending.candidateIds);
        Assert.True(save.choice.pending.offerIds.All(string.IsNullOrEmpty));
        hero.passives.Add(new PassiveRank { id = "freeSweep", rank = 3 });
        save.choice.pending = null;
        ProposeBruno("c");
        CollectionAssert.AreEqual(new[] { "freeHealth" }, save.choice.pending.candidateIds);
        hero.passives.Add(new PassiveRank { id = "freeHealth", rank = 3 });
        save.choice.pending = null;
        ProposeBruno("d");
        Assert.IsNull(save.choice.pending);
        Assert.IsEmpty(save.choice.grants);
        foreach (var h in save.heroes) h.passives = lab.PassivesByOrder.Select(p => new PassiveRank { id = p.id, rank = 3 }).ToList();
        save.choice.pending = null;
        ProposeBruno("e");
        Assert.IsNull(save.choice.pending);
    }
}

internal sealed class ClasslessStatTests : ClasslessFixture
{
    [TestCase("sword", "freeSweep", 7.112f)]
    [TestCase("firestaff", "freeChain", 4.488f)]
    public void ThirdHitDamagesAnotherEnemyOnce(string weapon, string passive, float expected)
    {
        var save = c.Progress.Snapshot();
        foreach (var h in save.heroes) h.items.Clear();
        var hero = save.heroes.Single(h => h.characterId == "bolt");
        hero.items.Add(new SavedItem { uid = save.nextUid++, itemId = weapon });
        hero.passives.Add(new PassiveRank { id = passive, rank = 1 });
        c.ProgressService.Commit(save);
        Start();
        var owner = c.PartyModel.MemberList[3];
        var first = c.AddMonster(901, owner.Position + Vector2.right * 30, 1000);
        var second = c.AddMonster(902, first.Position + Vector2.up * 85, 1000);
        Assert.True(c.Command.TrySetCommand(3, new MemberCommand(CommandKind.Attack,
            monsterId: first.Id, version: first.PlacementVersion)));
        for (int i = 0; i < 200 && second.Hp == 1000; i++) c.CombatService.Step(1f / 30);
        Assert.That(second.Hp, Is.EqualTo(1000f - expected).Within(.01f));
        Assert.AreEqual(3, c.CombatModel.GetFireCount(weapon));
    }

    [Test]
    public void LearningHealthUsesTheOwnersNewLevelImmediately()
    {
        var save = c.Progress.Snapshot();
        var lab = c.ProgressService.Lab;
        save.heroes.Single(h => h.characterId == "bruno").passives = lab.PassivesByOrder
            .Where(p => p.id != "freeHealth").Select(p => new PassiveRank { id = p.id, rank = lab.Rules.maxRank }).ToList();
        c.ProgressService.Commit(save);
        Start();
        ClearZone();
        var bruno = c.PartyModel.MemberList.Single(h => h.CharacterId == "bruno");
        Assert.AreEqual(2, bruno.Level);
        Assert.AreEqual("freeHealth", c.RunService.Choices.Single().id);
        float before = bruno.MaxHp;
        Choose();
        float baseHp = HeroStatMath.Resolve(c.CharacterRepository.Get("bruno"), 2).hp;
        Assert.That(bruno.MaxHp, Is.EqualTo(before + baseHp * .15f + 3).Within(.001f));
        Assert.AreEqual(1, Load().Progress.Hero("bruno").passives.Single(p => p.id == "freeHealth").rank);
    }

    [Test]
    public void TwoOwnersKeepIndependentCountersAndBlessingStrength()
    {
        var save = c.Progress.Snapshot();
        save.heroes[0].passives.Add(new PassiveRank { id = "freeBless", rank = 3 });
        save.heroes[1].passives.Add(new PassiveRank { id = "freeBless", rank = 1 });
        save.heroes[2].passives.Add(new PassiveRank { id = "freeWall", rank = 1 });
        save.heroes[2].passives.Add(new PassiveRank { id = "freeHealth", rank = 1 });
        c.ProgressService.Commit(save);
        Start();
        var members = c.PartyModel.MemberList;
        var ally = members[2];
        Assert.That(ally.MaxHp, Is.EqualTo(223.5f).Within(.001));
        c.AddMonster(83, ally.Position).AggroMember = 2;
        c.AddMonster(84, ally.Position).AggroMember = 2;
        c.PartyService.ApplyDamage(ally, 50);
        Assert.That(ally.Hp, Is.EqualTo(ally.MaxHp - 50 * .95f * .88f).Within(.001));
        c.PartyService.Heal(ally, 1, members[0], HealSource.Basic);
        c.PartyService.Heal(ally, 1, members[1], HealSource.Basic);
        Assert.That(c.Passives.Blessing(ally), Is.EqualTo(.2f).Within(.001));
        c.Passives.Tick(5);
        Assert.Zero(c.Passives.Blessing(ally));
        var sweep = c.ItemRepository.Passive("freeSweep");
        Assert.False(c.Passives.CountHit(members[0], sweep));
        Assert.False(c.Passives.CountHit(members[0], sweep));
        Assert.False(c.Passives.CountHit(members[1], sweep));
        Assert.True(c.Passives.CountHit(members[0], sweep));
    }

    [Test]
    public void FirstClearBowPowerUsesEachOwnersLevelAndPrecision()
    {
        Start();
        ClearZone();
        Choose(2);
        var items = c.ItemRepository;
        float BowPower(string id)
        {
            var hero = c.Progress.Hero(id);
            var character = c.CharacterRepository.Get(id);
            return items.FreePower(hero, items.BasicAttack(character, items.Get("longbow")), "longbow",
                items.WeaponMultiplier(0), 0, HeroStatMath.Resolve(character, hero.level).atk, new[] { "longbow" });
        }
        Assert.That(BowPower("bruno"), Is.EqualTo(27.01566f).Within(.001f));
        Assert.That(BowPower("lena"), Is.EqualTo(22.05f).Within(.001f));
    }

    [Test]
    public void TagCombination()
    {
        var items = c.ItemRepository;
        var hero = c.Progress.Hero("bruno");
        var character = c.CharacterRepository.Get(hero.characterId);
        hero.passives.Add(new PassiveRank { id = "freePrecision", rank = 1 });
        hero.passives.Add(new PassiveRank { id = "freeMagic", rank = 1 });
        float Power(string id, int grade = 0, float atk = 1) => items.FreePower(hero, items.BasicAttack(character, items.Get(id)),
            id, items.WeaponMultiplier(grade), 0, atk, new[] { id, id });
        Assert.That(Power("longbow"), Is.EqualTo(25.7292f).Within(.001));
        Assert.That(Power("firestaff"), Is.EqualTo(15.862f).Within(.001));
        Assert.That(Power("sword", 1), Is.EqualTo(25.5024f).Within(.001));
        Assert.AreEqual(3, items.Get("sword").Shape.Count);
        Assert.AreEqual(6, Power("relic", atk: 9));
        hero.passives.Add(new PassiveRank { id = "freeMastery", rank = 1 });
        Assert.That(Power("relic"), Is.EqualTo(6.18f).Within(.001));
    }

    [Test]
    public void AttributeGrowthSurvivesReloadAndBelongsToItsOwner()
    {
        Start();
        ClearZone();
        Choose(2);
        var loaded = Load();
        var items = loaded.ItemRepository;
        var bruno = loaded.Progress.Hero("bruno");
        Assert.AreEqual(3, items.Attributes(bruno).dex);
        Assert.AreEqual(0, items.Attributes(loaded.Progress.Hero("lena")).dex);
        Assert.That(items.Attributes(bruno).BonusPercent(items.Weights("sword")), Is.EqualTo(1.2f).Within(.001f));
        Assert.Zero(items.Attributes(bruno).BonusPercent(items.Weights("greatsword")));
        var save = loaded.Progress.Snapshot();
        save.heroes.Single(h => h.characterId == "bruno").passives.Single().rank = 3;
        Assert.AreEqual(SaveResult.Saved, loaded.ProgressService.Commit(save));
        var restored = Load();
        Assert.AreEqual(9, restored.ItemRepository.Attributes(restored.Progress.Hero("bruno")).dex);
    }

    [Test]
    public void HealingWeightsUseSpiritAndVitalityWithoutAttackModifiers()
    {
        var items = c.ItemRepository;
        var hero = c.Progress.Hero("bolt");
        hero.passives.Add(new PassiveRank { id = "freeHealing", rank = 2 });
        hero.passives.Add(new PassiveRank { id = "freeHealth", rank = 1 });
        var basic = items.BasicAttack(c.CharacterRepository.Get("bolt"), items.Get("chalice"));
        float heal = items.FreePower(hero, basic, "chalice", items.WeaponMultiplier(1),
            .4f, 2f, new[] { "chalice" }, .2f);
        Assert.That(heal, Is.EqualTo(10f * 1.8f * 1.051f * 1.35f).Within(.001f));
    }

    [Test]
    public void EveryWeaponUsesAllOfItsWeightOnce()
    {
        var stats = new HeroAttributes { str = 10, dex = 10, @int = 10, wis = 10, vit = 10 };
        var items = c.ItemRepository;
        var weapons = items.ItemDataList.Where(item => item.Mode != ItemMode.Passive).ToArray();
        Assert.AreEqual(20, weapons.Length);
        foreach (var item in weapons)
        {
            Assert.AreEqual(10f, stats.BonusPercent(items.Weights(item.Id)), item.Id);
        }
        foreach (var skill in c.ProgressService.Lab.PassivesByOrder)
        {
            Assert.True(skill.gain.ValidTotal(3), skill.id);
        }
    }
}

internal sealed class ClasslessSaveTests : ClasslessFixture
{
    private sealed class FailDisplay : ISaveFileSystem
    {
        private readonly ISaveFileSystem inner;
        public bool armed;
        public FailDisplay(ISaveFileSystem inner) => this.inner = inner;
        public string Read(string path) => inner.Read(path);
        public bool Exists(string path) => inner.Exists(path);
        public void Delete(string path) => inner.Delete(path);
        public void CreateDirectory(string path) => inner.CreateDirectory(path);
        public void Move(string source, string destination) => inner.Move(source, destination);
        public void Write(string path, string contents) => inner.Write(path, contents);
        public void Replace(string source, string destination)
        {
            var data = JsonUtility.FromJson<SaveData>(Read(source));
            if (armed && !string.IsNullOrEmpty(data.choice?.displayKey))
            {
                armed = false;
                throw new System.IO.IOException("진열 저장 실패");
            }
            inner.Replace(source, destination);
        }
    }

    [Test]
    public void FreshProfileAndResetStartWithOffsetsAlreadyApplied()
    {
        var catalog = c.ProgressService.Lab;
        var file = new SaveService(files, LabProfile.Directory("test", LabMode.Command));
        var fresh = c.ProgressService.LabSnapshot(null, catalog);
        var changed = c.Progress.Snapshot();
        changed.heroes[0].level = 4;
        c.ProgressService.Commit(changed);
        Assert.AreEqual(SaveResult.Saved, c.ProgressService.WriteLabProfile(file, catalog, "reset"));
        foreach (var profile in new[] { fresh, Load().Progress.Snapshot() })
        {
            Assert.True(profile.choice.personalExpApplied);
            Assert.True(profile.heroes.All(h => h.level == 1));
            CollectionAssert.AreEqual(new[] { 45, 30, 15, 0 }, catalog.Rules.heroOrder
                .Select(id => profile.heroes.Single(h => h.characterId == id).exp));
            Assert.IsEmpty(profile.choice.grants);
        }
    }

    [Test]
    public void OldProfileMigratesOnSuccessfulSettlementAndQueuesBothOwners()
    {
        var old = c.Progress.Snapshot();
        old.choice.personalExpApplied = false;
        old.choice.grants = null;
        foreach (var hero in old.heroes) hero.exp = 0;
        old.heroes.Single(h => h.characterId == "bruno").exp = 50;
        old.heroes.Single(h => h.characterId == "lena").level = 2;
        old.heroes.Single(h => h.characterId == "mira").level = 4;
        old.choice.reservations.Add(new FreeReservation { key = "old", itemId = "longbow" });
        old.heroes[0].passives.Add(new PassiveRank { id = "freeSweep", rank = 1 });
        Assert.AreEqual(SaveResult.Saved, c.ProgressService.Commit(old));
        c = Load();
        Start();
        Assert.AreEqual(c.ProgressService.Lab.Text("free.next", "bruno", 2), c.RunService.MapPreview(id => id));
        c.RunModel.AddReward(11, 0);
        c.RunModel.SetPaused(true);
        c.RunService.Abandon();
        var failed = Load().Progress.Snapshot();
        Assert.False(failed.choice.personalExpApplied);
        Assert.AreEqual(50, failed.heroes.Single(h => h.characterId == "bruno").exp);
        Assert.AreEqual(old.soulStones + 5, failed.soulStones);
        c = Load();
        Start();
        files.FailReplace = true;
        LogAssert.Expect(LogType.Error, new Regex("저장 실패"));
        ClearZone();
        Assert.True(c.RunService.LabWriteFailed);
        var beforeRetry = Load().Progress.Snapshot();
        Assert.False(beforeRetry.choice.personalExpApplied);
        Assert.IsEmpty(beforeRetry.choice.grants);
        Assert.AreEqual(50, beforeRetry.heroes.Single(h => h.characterId == "bruno").exp);
        files.FailReplace = false;
        c.RunService.RetryLab();
        c.RunService.RetryLab();
        var saved = Load().Progress.Snapshot();
        Assert.True(saved.choice.personalExpApplied);
        Assert.AreEqual(old.passiveSeed, saved.passiveSeed);
        Assert.AreEqual("longbow", saved.choice.reservations.Single().itemId);
        Assert.AreEqual(old.heroes[0].items[0].uid, saved.heroes[0].items[0].uid);
        Assert.AreEqual(1, saved.heroes[0].passives.Single().rank);
        Assert.AreEqual(3, c.Progress.Hero("bruno").level);
        Assert.AreEqual(5, c.Progress.Hero("bruno").exp);
        Assert.AreEqual("bruno", saved.choice.pending.heroId);
        Assert.AreEqual(2, saved.choice.pending.level);
        Assert.AreEqual("lena", saved.choice.grants.Single().heroId);
        Assert.AreEqual(3, saved.choice.grants.Single().level);
        Assert.AreEqual(saved.choice.pending.key, saved.choice.grants.Single().key);
        Choose();
        Assert.AreEqual(RunPhase.Shop, c.RunModel.Phase.CurrentValue);
        c.RunService.OpenStageMap();
        Assert.AreEqual(c.ProgressService.Lab.Text("free.next", "lena", 3), c.RunService.MapPreview(id => id));
        c.RunService.Depart("z2");
        ClearZone();
        Assert.AreEqual("lena", c.RunService.ChoosingHero.characterId);
        Assert.AreEqual(35, c.Progress.Hero("bruno").exp);
        Assert.IsEmpty(c.Progress.Snapshot().choice.grants);
    }

    [Test]
    public void OldPendingCardAndReservationSurviveReloadBeforeMigration()
    {
        var old = c.Progress.Snapshot();
        old.choice.personalExpApplied = false;
        foreach (var hero in old.heroes) hero.exp = 0;
        old.choice.serial = 1;
        old.choice.pending = new FreeOffer { heroId = "mira", key = "old/card",
            candidateIds = new[] { "freeHealth" }, offerIds = new[] { "" } };
        old.choice.reservations.Add(new FreeReservation { key = "old/shop", itemId = "longbow" });
        c.ProgressService.Commit(old);
        c = Load();
        Start();
        Assert.AreEqual("mira", c.RunService.ChoosingHero.characterId);
        Assert.AreEqual("freeHealth", c.RunService.Choices.Single().id);
        Choose();
        Assert.False(c.Progress.Snapshot().choice.personalExpApplied);
        Assert.AreEqual("old/shop", c.Progress.Snapshot().choice.reservations.Single().key);
        Assert.AreEqual(1, c.Progress.Hero("mira").passives.Single().rank);
        ClearZone();
        Assert.AreEqual("bruno", c.RunService.ChoosingHero.characterId);
        Assert.True(c.Progress.Snapshot().choice.personalExpApplied);
    }

    [Test]
    public void MapPreviewIncludesTheUpcomingMigration()
    {
        var old = c.Progress.Snapshot();
        old.choice.personalExpApplied = false;
        foreach (var hero in old.heroes) hero.exp = 0;
        var lena = old.heroes.Single(h => h.characterId == "lena");
        lena.level = 2;
        lena.exp = 30;
        c.ProgressService.Commit(old);
        Start();
        var lab = c.ProgressService.Lab;
        Assert.AreEqual(lab.Text("free.next", "bruno", 2), c.RunService.MapPreview(id => id));
        ClearZone();
        Assert.AreEqual("bruno", c.RunService.ChoosingHero.characterId);
        Assert.AreEqual("lena", c.Progress.Snapshot().choice.grants.Single().heroId);
    }

    [Test]
    public void QueueRepairAndReservedWeaponKeepTheOriginalGrant()
    {
        var save = c.Progress.Snapshot();
        var lab = c.ProgressService.Lab;
        var bruno = save.heroes.Single(h => h.characterId == "bruno");
        bruno.passives = lab.PassivesByOrder.Where(p => p.id != "freePrecision")
            .Select(p => new PassiveRank { id = p.id, rank = lab.Rules.maxRank }).ToList();
        var grant = new FreeSkillGrant { heroId = "bruno", key = "a", level = 2 };
        save.choice.grants.Add(grant);
        save.choice.grants.Add(grant);
        save.choice.grants.Add(new FreeSkillGrant { heroId = "unknown", key = "a", level = 2 });
        save.choice.reservations.Add(new FreeReservation { key = "previous", itemId = "longbow" });
        c.ProgressService.Commit(save);
        save = Load().Progress.Snapshot();
        Assert.AreEqual("bruno", save.choice.grants.Single().heroId);
        ClasslessChoices.Propose(save, lab, c.ItemRepository);
        Assert.True(string.IsNullOrEmpty(save.choice.pending?.key));
        Assert.AreEqual("a", save.choice.grants.Single().key);
        save.choice.reservations.Clear();
        ClasslessChoices.Propose(save, lab, c.ItemRepository);
        Assert.AreEqual("bruno", save.choice.pending.heroId);
        Assert.AreEqual("freePrecision", save.choice.pending.candidateIds.Single());
        Assert.IsEmpty(save.choice.grants);
    }

    [Test]
    public void FailedDisplayRetainsReservationAndRetryConsumesItOnce()
    {
        var storage = new FailDisplay(files);
        c = new TestRunContext(files: storage, saveDirectory: LabProfile.Directory("test", LabMode.Command));
        Start();
        ClearZone();
        int version = c.RunService.LabScreenVersion;
        storage.armed = true;
        LogAssert.Expect(LogType.Error, new Regex("저장 실패"));
        Choose(2);
        c.RunService.ChooseLab("bruno", "freePrecision", version);
        var pending = Load().Progress.Snapshot().choice;
        Assert.AreEqual(1, pending.serial);
        Assert.AreEqual("longbow", pending.reservations.Single().itemId);
        Assert.True(c.RunService.LabWriteFailed);
        c.RunService.RetryLab();
        var displayed = Load().Progress.Snapshot().choice;
        Assert.IsEmpty(displayed.reservations);
        CollectionAssert.AreEqual(new[] { "longbow", "sword" }, displayed.displayedWeapons);
        Assert.AreEqual(pending.reservations.Single().key, displayed.displayKey);
    }

    [Test]
    public void RetryAndRestore()
    {
        Start();
        ClearZone();
        string[] choices = c.RunService.Choices.Select(p => p.id).ToArray();
        string key = c.Progress.Snapshot().choice.pending.key;
        c = Load();
        Start();
        Assert.AreEqual(key, c.Progress.Snapshot().choice.pending.key);
        CollectionAssert.AreEqual(choices, c.RunService.Choices.Select(p => p.id));
        files.FailReplace = true;
        LogAssert.Expect(LogType.Error, new Regex("저장 실패"));
        Choose(2);
        Assert.Zero(Load().Progress.Snapshot().choice.serial);
        files.FailReplace = false;
        c.RunService.RetryLab();
        c.RunService.RetryLab();
        Assert.AreEqual(1, Load().Progress.Snapshot().choice.serial);
        Assert.AreEqual("longbow", Load().Progress.Snapshot().choice.reservations.Single().itemId);
        ClearZone();
        Assert.AreEqual(RunPhase.Shop, c.RunModel.Phase.CurrentValue);
        int slot = c.Shop.Slots.FindIndex(s => s.ItemId == "longbow");
        Assert.GreaterOrEqual(slot, 0);
        Assert.IsEmpty(Load().Progress.Snapshot().choice.reservations);
        int stones = c.Progress.SoulStones.CurrentValue;
        files.FailReplace = true;
        LogAssert.Expect(LogType.Error, new Regex("저장 실패"));
        Assert.AreEqual(ShopResult.SaveFailed, c.ShopService.TryBuy(slot));
        Assert.AreEqual(stones, c.Progress.SoulStones.CurrentValue);
        files.FailReplace = false;
        Assert.AreEqual(ShopResult.NewItem, c.ShopService.TryBuy(slot));
        Assert.AreEqual(ShopResult.Sold, c.ShopService.TryBuy(slot));
        Assert.AreEqual(stones - 30, Load().Progress.SoulStones.CurrentValue);
    }
}

internal sealed class ClasslessAiTests : ClasslessFixture
{
    [TestCase("longbow", 11f)]
    [TestCase("sword", 2.5f)]
    public void MovementStopsAtRealWeaponReach(string id, float meters)
    {
        var save = c.Progress.Snapshot();
        var hero = save.heroes.Single(h => h.characterId == "bruno");
        hero.items[0].itemId = id;
        c.ProgressService.Commit(save);
        Start();
        float unit = c.RunRules.UnitScale;
        var owner = c.PartyModel.MemberList[0];
        var bounds = c.Command.FloorBounds;
        var target = c.AddMonster(907, new Vector2(bounds.xMax - 1, bounds.center.y));
        owner.Position = target.Position - Vector2.right * ((meters + 1) / unit);
        Assert.True(c.Command.TrySetCommand(0, new MemberCommand(CommandKind.Attack,
            monsterId: target.Id, version: target.PlacementVersion)));
        for (int i = 0; i < 90; i++) c.Command.Step(1f / 30);
        Assert.That(Vector2.Distance(owner.Position, target.Position) * unit, Is.EqualTo(meters).Within(.001f));
        owner.Position = Vector2.zero;
        float boundary = meters * (1f / unit);
        target.Position = Vector2.right * (boundary + .1f);
        c.CombatService.Step(0);
        Assert.IsEmpty(c.CombatModel.MemberStateList[0].PendingActionList);
        target.Position = Vector2.right * boundary;
        c.CombatService.Step(0);
        Assert.AreEqual(id, c.CombatModel.MemberStateList[0].PendingActionList.Single().Weapon.Item.Id);
    }

    [Test]
    public void AnchorDistance()
    {
        var save = c.Progress.Snapshot();
        var hero = save.heroes.Single(h => h.characterId == "bruno");
        hero.items.Single().y = 2;
        hero.items.Add(new SavedItem { itemId = "longbow", uid = save.nextUid++, x = 0, y = 0 });
        c.ProgressService.Commit(save);
        Start();
        Assert.AreEqual(11, c.CombatModel.MemberStateList[0].WeaponRange(1));
        Assert.AreEqual("longbow", c.CombatModel.MemberStateList[0].DisplayWeapon(0).Item.Id);
        Assert.AreEqual("sword", c.CombatModel.MemberStateList[0].DisplayWeapon(1).Item.Id);
        var bag = c.BagModel.GetBag(0);
        var sword = bag.Single(w => w.ItemId == "sword");
        var bow = bag.Single(w => w.ItemId == "longbow");
        (sword.Y, bow.Y) = (bow.Y, sword.Y);
        using var snapshot = c.BagModel.CreateCopy();
        c.BagService.Adopt(snapshot);
        c.CombatService.PrepareWave();
        Assert.AreEqual(2.5f, c.CombatModel.MemberStateList[0].WeaponRange(1));
        Assert.AreEqual("sword", c.CombatModel.MemberStateList[0].DisplayWeapon(0).Item.Id);
        Assert.AreEqual("longbow", c.CombatModel.MemberStateList[0].DisplayWeapon(1).Item.Id);
        var member = c.PartyModel.MemberList[0];
        var target = c.AddMonster(201, member.Position);
        foreach (float offset in new[] { -.01f, 0f, .01f })
        {
            target.Position = member.Position + Vector2.right * (2.5f + offset);
            Assert.AreEqual(offset <= 0, CombatTargetRule.AttackTarget(member, new MemberCommand(CommandKind.Attack,
                monsterId: target.Id, version: target.PlacementVersion), c.MonsterModel.MonsterList, c.PartyModel, 2.5f, false) == target);
        }
        Assert.False(c.Command.TrySetCommand(3, new MemberCommand(CommandKind.Attack, monsterId: target.Id)));
        Assert.True(c.Command.TrySetCommand(0, new MemberCommand(CommandKind.Move, destination: member.Position)));
        c.Command.Step(1);
        Assert.AreEqual(CommandKind.Move, c.Commands[0].Kind);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void TotalWipeSettlesAsDefeatEvenOnFinalClear(bool lastEnemyDefeated)
    {
        Start();
        if (lastEnemyDefeated) c.PrepareZoneClearStep();
        foreach (var member in c.PartyModel.MemberList) member.Hp = 0;
        c.RunService.Step(c.RunRules.SimStep);
        Assert.AreEqual(RunPhase.Result, c.RunModel.Phase.CurrentValue);
        Assert.AreEqual(RunOutcome.Lose, c.RunModel.Outcome.CurrentValue);
        Assert.IsNull(c.RunService.LabFailureReason);
        Assert.Zero(c.RunModel.ClearedZoneCount.CurrentValue);
    }

    [Test]
    public void FinalClearPrecedesLossOfLastAttacker()
    {
        Start();
        c.PrepareZoneClearStep();
        for (int i = 0; i < 3; i++) c.PartyModel.MemberList[i].Hp = 0;
        c.RunService.Step(c.RunRules.SimStep);
        Assert.AreEqual(RunPhase.SkillChoice, c.RunModel.Phase.CurrentValue);
        Choose();
        Assert.AreEqual(RunPhase.Shop, c.RunModel.Phase.CurrentValue);
        Assert.False(c.RunService.CanFreeDepart);
        int offer = c.Shop.Slots.FindIndex(slot => slot.ItemId == "longbow");
        var destination = BagTarget.Cell(3, 0, 2);
        Assert.AreEqual(ShopResult.NewItem, c.ShopService.TryBuy(offer, destination));
        Assert.True(c.RunService.CanFreeDepart);
    }

    [Test]
    public void HealingAnchorApproachesInjuredAlly()
    {
        Start();
        var healer = c.PartyModel.MemberList[3];
        var ally = c.PartyModel.MemberList[1];
        ally.Hp = ally.MaxHp / 2;
        c.Command.Step(1);
        Assert.AreEqual(CommandKind.Heal, c.Commands[3].Kind);
        Assert.AreEqual(1, c.Commands[3].TargetMember);
        ally.Hp = ally.MaxHp;
        c.Command.Step(1);
        Assert.AreEqual(CommandKind.Guard, c.Commands[3].Kind);
        Assert.AreNotEqual(3, c.Commands[3].TargetMember);
    }

    [Test]
    public void NoAttack()
    {
        Start();
        ClearZone();
        Choose();
        for (int i = 1; i <= 2; i++)
        {
            c.ShopService.SelectMember(i);
            Assert.AreEqual(ShopResult.Stored, c.ShopService.TryDrop(c.BagModel.GetBag(i).Single().Uid, -1, i, 0, 0));
        }
        c.ShopService.SelectMember(0);
        int sword = c.BagModel.GetBag(0).Single().Uid;
        Assert.AreEqual(ShopResult.LastAttack, c.ShopService.TryDrop(sword, -1, 0, 0, 0));
        Assert.AreEqual(ShopResult.LastAttack, c.ShopService.TrySell(sword));
        c.RunService.OpenStageMap();
        c.RunService.Depart("z2");
        c.PartyModel.MemberList[0].Hp = 0;
        c.RunService.Step(c.RunRules.SimStep);
        Assert.AreEqual(RunOutcome.Lose, c.RunModel.Outcome.CurrentValue);
        int writes = files.Writes;
        c.RunService.Step(c.RunRules.SimStep);
        Assert.AreEqual(writes, files.Writes);
        var save = c.Progress.Snapshot();
        save.heroes.Single(h => h.characterId == "bruno").items.Clear();
        Assert.False(c.ProgressService.HasFreeAttacker(save));
    }
}
