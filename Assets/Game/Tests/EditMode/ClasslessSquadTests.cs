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
    public void MigrationKeepsPendingOwnerAndRefundsRanksOnlyOnce(string advertised)
    {
        var save = c.Progress.Snapshot();
        save.choice.buildVersion = 0;
        var hero = save.heroes.Single(h => h.characterId == "lena");
        hero.passives.Add(new PassiveRank { id = "freeMagic", rank = 3 });
        save.choice.pending = new FreeOffer { heroId = "lena", key = "old/card", level = 3,
            candidateIds = new[] { "freeMagic" }, offerIds = new[] { advertised } };
        save.choice.reservations.Add(new FreeReservation { key = "prior", itemId = "firestaff" });
        var catalog = c.ProgressService.Lab;
        var first = c.ProgressService.LabSnapshot(save, catalog);
        var second = c.ProgressService.LabSnapshot(first, catalog);
        Assert.AreEqual(0, save.choice.buildVersion);
        Assert.AreEqual(3, second.choice.grants.Select(g => g.key).Distinct().Count());
        Assert.AreEqual(3, second.choice.grants.Count);
        Assert.True(second.choice.grants.All(g => g.heroId == "lena"));
        Assert.AreEqual("old/card", second.choice.pending.key);
        CollectionAssert.AreEqual(new[] { "combo", "ignite", "execute" }, second.choice.pending.candidateIds);
        Assert.AreEqual("firestaff", second.choice.reservations.Single().itemId);
        Assert.AreEqual(save.soulStones, second.soulStones);
        Assert.AreEqual(hero.items.Single().uid, second.heroes.Single(h => h.characterId == "lena").items.Single().uid);
    }

    [Test]
    public void RuntimeOffersFollowAll108OpeningPaths()
    {
        var lab = c.ProgressService.Lab;
        int paths = 0;
        void Visit(SaveData save, int member, string path, int depth)
        {
            var hero = save.heroes.Single(h => h.characterId == lab.Rules.heroOrder[member]);
            save.choice.grants.Add(new FreeSkillGrant { heroId = hero.characterId, key = path, level = depth + 2 });
            ClasslessChoices.Propose(save, lab, c.ItemRepository);
            var offer = save.choice.pending;
            CollectionAssert.AreEqual(lab.Hands[path], offer.candidateIds);
            for (int slot = 0; slot < offer.candidateIds.Length; slot++)
            {
                var card = lab.Cards[offer.candidateIds[slot]];
                var expected = card.id == "blastRadius" && hero.activeCards.Contains("detonate") ? "shortbow" : card.weapon;
                Assert.AreEqual(expected, offer.offerIds[slot]);
                if (depth == 2) { paths++; continue; }
                var next = save.Copy();
                var owner = next.heroes.Single(h => h.characterId == hero.characterId);
                owner.passives.Add(new PassiveRank { id = card.id, rank = 1 });
                owner.activeCards.Add(card.id);
                ClasslessChoices.Accept(next, card.id);
                Assert.AreEqual(depth + 1, next.choice.reservations.Count);
                Visit(next, member, path + "-" + (card.order - 1), depth + 1);
            }
        }
        for (int member = 0; member < 4; member++) Visit(c.Progress.Snapshot(), member, member.ToString(), 0);
        Assert.AreEqual(108, paths);
    }

    [Test]
    public void ReopeningBossDisplayKeepsSecondReservation()
    {
        var save = c.Progress.Snapshot();
        save.choice.reservations.Add(new FreeReservation { key = "a", itemId = "wand" });
        save.choice.reservations.Add(new FreeReservation { key = "b", itemId = "axe" });
        c.ProgressService.Commit(save);
        Start();
        foreach (var zone in new[] { "z1", "z2", "z3", "z4" })
        {
            if (zone != "z1") c.RunService.Depart(zone);
            ClearZone();
            if (c.RunService.ChoosingHero != null) Choose();
            if (zone != "z4") c.RunService.OpenStageMap();
        }
        save = c.Progress.Snapshot();
        save.choice.reservations.Add(new FreeReservation { key = "extra1", itemId = "axe" });
        save.choice.reservations.Add(new FreeReservation { key = "extra2", itemId = "wand" });
        c.ProgressService.Commit(save);
        int count = save.choice.reservations.Count;
        c.RunService.OpenShop();
        Assert.AreEqual(count - 1, c.Progress.Snapshot().choice.reservations.Count);
        var displayed = c.ShopService.DisplayedWeapons();
        c.RunModel.SetPhase(RunPhase.Result);
        c.RunService.OpenShop();
        CollectionAssert.AreEqual(displayed, c.ShopService.DisplayedWeapons());
        Assert.AreEqual(count - 1, Load().Progress.Snapshot().choice.reservations.Count);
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
        CollectionAssert.AreEqual(new[] { "combo", "heavy", "instinct" }, save.choice.pending.candidateIds);
        Assert.AreEqual("throwingknife", save.choice.pending.offerIds[0]);
        ClasslessChoices.Accept(save, "combo");
        Assert.AreEqual(1, save.choice.reservations.Count);
        foreach (var row in lab.PassivesByOrder.Where(p => p.id != "shock" && p.id != "instinct"))
            hero.passives.Add(new PassiveRank { id = row.id, rank = 3 });
        ProposeBruno("b");
        CollectionAssert.AreEquivalent(new[] { "shock", "instinct" }, save.choice.pending.candidateIds);
        CollectionAssert.AreEqual(new[] { "sword", "sword" }, save.choice.pending.offerIds);
        hero.passives.Add(new PassiveRank { id = "shock", rank = 3 });
        save.choice.pending = null;
        ProposeBruno("c");
        CollectionAssert.AreEqual(new[] { "instinct" }, save.choice.pending.candidateIds);
        hero.passives.Add(new PassiveRank { id = "instinct", rank = 3 });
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
    [TestCase("sword", 4.9f)]
    [TestCase("wand", 0f)]
    public void ShockUsesOriginalWeaponPower(string weapon, float expected)
    {
        var save = c.Progress.Snapshot();
        foreach (var h in save.heroes) h.items.Clear();
        var hero = save.heroes.Single(h => h.characterId == "bolt");
        hero.items.Add(new SavedItem { uid = save.nextUid++, itemId = weapon });
        hero.passives.Add(new PassiveRank { id = "shock", rank = 1 });
        hero.activeCards.Add("shock");
        c.ProgressService.Commit(save);
        Start();
        var owner = c.PartyModel.MemberList[3];
        var first = c.AddMonster(901, owner.Position + Vector2.right * 30, 1000);
        var second = c.AddMonster(902, first.Position + Vector2.up * 85, 1000);
        var slot = c.CombatModel.MemberStateList[3].AutoWeapons.Single();
        var action = new PendingCombatAction(3, ItemMode.Melee, weapon, false, null, 1, slot.Basic.Power,
            Vector2.right, first, null) { Weapon = slot };
        c.Passives.Hit(owner, first, action, slot.Basic.Power, false, Vector2.right);
        c.Passives.Hit(owner, first, action, slot.Basic.Power, false, Vector2.right);
        Assert.That(second.Hp, Is.EqualTo(1000 - expected).Within(.001f));
    }

    [Test]
    public void LearningInstinctUsesOwnersMaxHpAtZoneStart()
    {
        Start();
        ClearZone();
        Choose(2);
        var owner = c.PartyModel.MemberList[0];
        c.Passives.Begin(c.ProgressService);
        Assert.AreEqual(2, owner.Level);
        Assert.That(owner.SkillShield, Is.EqualTo(owner.MaxHp * .08f).Within(.001f));
        Assert.AreEqual("instinct", Load().Progress.Hero("bruno").activeCards.Single());
    }

    [Test]
    public void TwoOwnersKeepIndependentShieldStrengthAndCounters()
    {
        var save = c.Progress.Snapshot();
        for (int i = 0; i < 2; i++)
        {
            save.heroes[i].passives.Add(new PassiveRank { id = "steel", rank = i == 0 ? 3 : 1 });
            save.heroes[i].activeCards.Add("steel");
        }
        c.ProgressService.Commit(save);
        Start();
        var members = c.PartyModel.MemberList;
        var ally = members[2];
        c.PartyService.ApplyDamage(ally, 50);
        float hp = ally.Hp;
        c.PartyService.Heal(ally, 6, members[0], HealSource.Basic);
        c.PartyService.Heal(ally, 5, members[1], HealSource.Basic);
        Assert.AreEqual(hp + 11, ally.Hp);
        Assert.AreEqual(6, ally.SkillShield);
        c.PartyService.ApplyDamage(ally, 2);
        Assert.That(ally.SkillShield, Is.EqualTo(6 - 2 * (1 - ally.Defense)).Within(.001f));
        c.Passives.Clear();
        Assert.Zero(ally.SkillShield);
    }

    [Test]
    public void HeavyUsesOriginalIntervalWithoutChangingHealing()
    {
        var items = c.ItemRepository;
        var hero = c.Progress.Hero("bruno");
        var character = c.CharacterRepository.Get(hero.characterId);
        hero.passives.Add(new PassiveRank { id = "heavy", rank = 1 });
        float Power(string id, int grade = 0, float atk = 1) => items.FreePower(hero, items.BasicAttack(character, items.Get(id)),
            id, items.WeaponMultiplier(grade), 0, atk, new[] { id });
        Assert.AreEqual(22, Power("axe"));
        hero.activeCards.Add("heavy");
        Assert.That(Power("axe"), Is.EqualTo(27.28f).Within(.001));
        Assert.That(Power("sword"), Is.EqualTo(15.12f).Within(.001));
        Assert.That(Power("sword", 1), Is.EqualTo(15.12f * 1.8f).Within(.001));
        Assert.AreEqual(3, items.Get("sword").Shape.Count);
        Assert.AreEqual(6, Power("relic", atk: 9));
        Assert.That(Power("chalice", 1), Is.EqualTo(18f).Within(.001));
    }

    [Test]
    public void DirectBonusSurvivesReloadAndBelongsToItsOwner()
    {
        Start();
        ClearZone();
        Choose(1);
        var loaded = Load();
        var items = loaded.ItemRepository;
        Assert.AreEqual(8, items.PassiveValue(loaded.Progress.Hero("bruno"), "heavy"));
        Assert.Zero(items.PassiveValue(loaded.Progress.Hero("lena"), "heavy"));
        var save = loaded.Progress.Snapshot();
        save.heroes.Single(h => h.characterId == "bruno").passives.Single().rank = 3;
        Assert.AreEqual(SaveResult.Saved, loaded.ProgressService.Commit(save));
        var restored = Load();
        Assert.AreEqual(16, restored.ItemRepository.PassiveValue(restored.Progress.Hero("bruno"), "heavy"));
    }

    private PartyMember Equip(params string[] ids)
    {
        var save = c.Progress.Snapshot();
        var hero = save.heroes.Single(h => h.characterId == "bruno");
        hero.passives = ids.Select(id => new PassiveRank { id = id, rank = 1 }).ToList();
        hero.activeCards = ids.ToList();
        c.ProgressService.Commit(save);
        Start();
        return c.PartyModel.MemberList[0];
    }

    private PendingCombatAction Strike(PartyMember owner, Monster target, float amount = 1)
    {
        var slot = c.CombatModel.MemberStateList[0].AutoWeapons.Single();
        var action = new PendingCombatAction(0, ItemMode.Melee, "sword", false, null, 1, amount,
            Vector2.right, target, null) { Weapon = slot, UnmodifiedPower = amount };
        c.Passives.Hit(owner, target, action, amount, false, Vector2.right);
        return action;
    }

    [Test]
    public void FourthHitTriggersBothBonusesAndOnlyOncePerAttack()
    {
        var owner = Equip("combo", "haste", "instinct");
        var target = c.AddMonster(950, owner.Position, 100);
        var action = Strike(owner, target);
        c.Passives.Hit(owner, target, action, 1, false, Vector2.right);
        Strike(owner, target); Strike(owner, target);
        Assert.Zero(c.Passives.Speed(owner));
        Strike(owner, target);
        Assert.AreEqual(83, target.Hp);
        Assert.That(c.Passives.Speed(owner), Is.EqualTo(.15f).Within(.0001));
        owner.SkillShield = 0;
        c.Passives.Tick(3);
        Assert.Zero(c.Passives.Speed(owner));
        c.Passives.Tick(5);
        Assert.That(owner.SkillShield, Is.EqualTo(owner.MaxHp * .08f).Within(.001f));
    }

    [Test]
    public void BleedAndFireKeepTheirClocksAndHealOnlyOncePerAction()
    {
        var owner = Equip("bleed", "ignite", "siphon");
        var target = c.AddMonster(951, owner.Position, 100);
        owner.Hp -= 20;
        float start = owner.Hp;
        Strike(owner, target);
        c.Passives.Tick(.5f);
        var action = Strike(owner, target);
        c.Passives.Hit(owner, target, action, 1, false, Vector2.right);
        Assert.AreEqual(start + 2, owner.Hp);
        Assert.Zero(target.BleedingOwners);
        Strike(owner, target);
        Assert.AreEqual(1, target.BleedingOwners);
        Assert.AreEqual(1, target.BurningOwners);
        c.Passives.Tick(.5f);
        Assert.AreEqual(94, target.Hp);
        c.Passives.Tick(2.5f);
        Assert.AreEqual(81, target.Hp);
        Assert.Zero(target.BleedingOwners + target.BurningOwners);
    }

    [Test]
    public void ConsumedFireCannotSpreadButAlliedKillSpreadsRemainingFire()
    {
        var owner = Equip("ignite", "detonate", "spread");
        var target = c.AddMonster(952, owner.Position, 12);
        var other = c.AddMonster(953, owner.Position + Vector2.right, 100);
        Strike(owner, target); Strike(owner, target);
        Assert.False(target.IsAlive);
        Assert.AreEqual(90, other.Hp);
        Assert.Zero(other.BurningOwners);
        var third = c.AddMonster(954, owner.Position + Vector2.up, 100);
        Strike(owner, other);
        c.MonsterService.ApplyDamage(other, 200, 1, false);
        Assert.AreEqual(1, third.BurningOwners);
        Assert.AreEqual(100, third.Hp);
        c.Passives.Tick(1);
        Assert.AreEqual(98, third.Hp);
    }

    [Test]
    public void SpreadSkipsFireAppliedByAnotherOwner()
    {
        var owner = Equip("ignite", "spread");
        var ally = c.PartyModel.MemberList[1];
        var save = c.Progress.Snapshot();
        var hero = save.heroes.Single(h => h.characterId == ally.CharacterId);
        hero.passives.Add(new PassiveRank { id = "ignite", rank = 2 });
        hero.activeCards.Add("ignite");
        c.ProgressService.Commit(save);
        c.Passives.Begin(c.ProgressService);
        var center = c.AddMonster(960, owner.Position, 100);
        var lit = c.AddMonster(961, owner.Position + Vector2.right * 10, 100);
        var near = c.AddMonster(962, owner.Position + Vector2.right * 20, 100);
        var far = c.AddMonster(963, owner.Position + Vector2.right * 30, 100);
        var slot = c.CombatModel.MemberStateList[1].AutoWeapons.Single();
        var attack = new PendingCombatAction(1, ItemMode.Projectile, slot.Item.Id, false, null, 1, 1,
            Vector2.right, lit, null) { Weapon = slot };
        c.Passives.Hit(ally, lit, attack, 0, false, Vector2.right);
        Strike(owner, center);
        c.MonsterService.ApplyDamage(center, 100, 2, false);
        c.Passives.Tick(1);
        Assert.AreEqual((97f, 98f, 98f), (lit.Hp, near.Hp, far.Hp));
    }

    [Test]
    public void FinalTickInEnemyOrderReignitesOnlyAfterExpiry()
    {
        var owner = Equip("ignite", "spread");
        var first = c.AddMonster(970, owner.Position, 100);
        var second = c.AddMonster(971, owner.Position + Vector2.right * 10, 100);
        Strike(owner, second);
        Strike(owner, first);
        c.Passives.Tick(1); c.Passives.Tick(1);
        second.Hp = 2;
        c.Passives.Tick(1);
        Assert.AreEqual(93, first.Hp);
        Assert.AreEqual(1, first.BurningOwners);
        c.Passives.Tick(1);
        Assert.AreEqual(91, first.Hp);
    }

    [Test]
    public void ExecuteAndSlaughterUseBaseKillAndOnlyExtendedRadius()
    {
        var owner = Equip("execute", "slaughter", "blastRadius");
        var target = c.AddMonster(955, owner.Position, 100);
        var other = c.AddMonster(956, owner.Position + Vector2.right * (2.45f / c.RunRules.UnitScale), 7);
        var distant = c.AddMonster(957, other.Position + Vector2.right * 20, 100);
        target.Hp = 30;
        Strike(owner, target, 22);
        Assert.False(target.IsAlive);
        Assert.False(other.IsAlive);
        Assert.AreEqual(100, distant.Hp);
    }

    [Test]
    public void ShieldBashAndDirectCounterRespectShieldAbsorptionAndCooldown()
    {
        var owner = Equip("instinct", "bash", "counter");
        var enemy = c.AddMonster(958, owner.Position, 100);
        Strike(owner, enemy);
        Assert.AreEqual(95, enemy.Hp);
        c.PartyService.ApplyDamage(owner, 1, enemy, IncomingHit.Contact);
        c.PartyService.ApplyDamage(owner, 1, enemy, IncomingHit.Contact);
        Assert.AreEqual(owner.MaxHp, owner.Hp);
        Assert.AreEqual(86, enemy.Hp);
        c.Passives.Tick(1);
        c.PartyService.ApplyDamage(owner, 1, enemy, IncomingHit.Contact);
        Assert.AreEqual(77, enemy.Hp);
    }

    [Test]
    public void FirstShopUsesSmallCatalogButLegacyWeaponsStillLoad()
    {
        var items = c.ItemRepository;
        var ids = items.Offers.Select(item => item.Id).ToArray();
        Assert.AreEqual(13, ids.Distinct().Count());
        Assert.AreEqual(6, ids.Count(items.Attacks));
        Assert.AreEqual(1, ids.Count(id => items.Tagged(id, "heal")));
        Assert.AreEqual(6, ids.Count(id => items.Get(id).Mode == ItemMode.Passive));
        Assert.False(items.CanOffer("longbow"));
        Assert.AreEqual(11f, items.RangeMeters("longbow"));
        foreach (var skill in c.ProgressService.Lab.PassivesByOrder)
            Assert.Contains(skill.weapon, ids);
        Start();
        ClearZone();
        Choose(2);
        Assert.True(c.Shop.Slots.All(slot => items.CanOffer(slot.ItemId)));
    }

    [Test]
    public void AutoAimRespectsRangeAndManualFocus()
    {
        Start();
        var member = c.PartyModel.MemberList[0];
        var close = c.AddMonster(91, member.Position + Vector2.right * 10, 30);
        var weak = c.AddMonster(92, member.Position + Vector2.up * 20, 5);
        var far = c.AddMonster(93, member.Position + Vector2.up * 45, 10);
        var outside = c.AddMonster(94, member.Position + Vector2.up * 55, 1);
        var enemies = new[] { far, outside, weak, close };
        var auto = new MemberCommand(CommandKind.Attack, monsterId: close.Id, version: close.PlacementVersion, automatic: true);
        Monster Pick(string id) => CombatTargetRule.WeaponTarget(member, auto, enemies, c.PartyModel, 45, id);
        Assert.AreSame(weak, Pick("throwingknife"));
        Assert.AreSame(close, Pick("wand"));
        Assert.AreSame(far, Pick("shortbow"));
        var focus = new MemberCommand(CommandKind.Attack, monsterId: weak.Id, version: weak.PlacementVersion);
        Assert.AreSame(weak, CombatTargetRule.WeaponTarget(member, focus, enemies, c.PartyModel, 45, "shortbow"));
        weak.Hp = 0;
        Assert.AreSame(far, Pick("throwingknife"));
    }

    [TestCase("axe", 30, 32)]
    [TestCase("firestaff", 30, 32)]
    [TestCase("firestaff", 60, 125)]
    public void AreaAttackHitsTwoEnemiesOnce(string id, int targetX, int otherX)
    {
        var save = c.Progress.Snapshot();
        foreach (var hero in save.heroes) hero.items.Clear();
        save.heroes[0].items.Add(new SavedItem { uid = save.nextUid++, itemId = id });
        Assert.AreEqual(SaveResult.Saved, c.ProgressService.Commit(save));
        Start();
        var origin = c.PartyModel.MemberList[0].Position;
        var a = c.AddMonster(701, origin + Vector2.right * targetX, 1000);
        var b = c.AddMonster(702, origin + Vector2.right * otherX, 1000);
        var outside = c.AddMonster(703, origin + Vector2.right * (targetX + 76), 1000);
        var beyondSkill = c.AddMonster(704, origin + Vector2.right * (targetX + 200), 1000);
        for (int i = 0; i < 36 && b.Hp == 1000; ++i) c.CombatService.Step(1f / 30);
        Assert.Less(a.Hp, 1000);
        Assert.AreEqual(a.Hp, b.Hp);
        if (id == "firestaff")
        {
            var weapon = c.CombatModel.MemberStateList[0].AutoWeapons.Single();
            float basicDamage = weapon.Basic.Power * HeroStatMath.Resolve(
                c.CharacterRepository.Get("bruno"), c.PartyModel.MemberList[0].Level).atk;
            Assert.AreEqual(1000 - basicDamage * weapon.Item.Skill.PowerScale, outside.Hp, .001f);
            Assert.AreEqual(outside.Hp - basicDamage, b.Hp, .001f);
            Assert.AreEqual(1000, beyondSkill.Hp);
        }
        Assert.AreEqual(1, c.CombatModel.GetFireCount(id));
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
        old.heroes[0].passives.Add(new PassiveRank { id = "shock", rank = 1 });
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
        CollectionAssert.AreEqual(new[] { "ignite", "heavy", "combo" }, c.RunService.Choices.Select(p => p.id));
        Choose();
        Assert.False(c.Progress.Snapshot().choice.personalExpApplied);
        CollectionAssert.AreEqual(new[] { "old/shop", "old/card" }, c.Progress.Snapshot().choice.reservations.Select(r => r.key));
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
        bruno.passives = lab.PassivesByOrder.Where(p => p.id != "combo")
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
        Assert.AreEqual("previous", save.choice.reservations.Single().key);
        Assert.AreEqual("bruno", save.choice.pending.heroId);
        Assert.AreEqual("combo", save.choice.pending.candidateIds.Single());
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
        Choose(0);
        c.RunService.ChooseLab("bruno", "combo", version);
        var pending = Load().Progress.Snapshot().choice;
        Assert.AreEqual(1, pending.serial);
        Assert.AreEqual("throwingknife", pending.reservations.Single().itemId);
        Assert.True(c.RunService.LabWriteFailed);
        c.RunService.RetryLab();
        var displayed = Load().Progress.Snapshot().choice;
        Assert.IsEmpty(displayed.reservations);
        CollectionAssert.AreEqual(new[] { "throwingknife", "sword" }, displayed.displayedWeapons);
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
        Choose(0);
        Assert.Zero(Load().Progress.Snapshot().choice.serial);
        files.FailReplace = false;
        c.RunService.RetryLab();
        c.RunService.RetryLab();
        Assert.AreEqual(1, Load().Progress.Snapshot().choice.serial);
        Assert.AreEqual("throwingknife", Load().Progress.Snapshot().choice.reservations.Single().itemId);
        ClearZone();
        Assert.AreEqual(RunPhase.Shop, c.RunModel.Phase.CurrentValue);
        int slot = c.Shop.Slots.FindIndex(s => s.ItemId == "throwingknife");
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
        var pending = c.CombatModel.MemberStateList[0].PendingActionList;
        Assert.False(pending.Any(action => action.Weapon != null));
        Assert.AreEqual(id == "longbow" ? 1 : 0, pending.Count);
        target.Position = Vector2.right * boundary;
        c.CombatService.Step(0);
        Assert.AreEqual(id, c.CombatModel.MemberStateList[0].PendingActionList.Single(action => action.Weapon != null).Weapon.Item.Id);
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
        int offer = c.Shop.Slots.FindIndex(slot => slot.ItemId == "throwingknife");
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
