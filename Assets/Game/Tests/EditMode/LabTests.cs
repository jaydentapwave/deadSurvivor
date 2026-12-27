using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEngine;

public class ExpeditionCatalogTests
{
    [Test]
    public void EverySharedPassiveHasThreeRanksAndLocalizedCardText()
    {
        var catalog = new LabCatalog(new ResourceService());
        Assert.AreEqual(16, catalog.PassivesByOrder.Select(skill => skill.id).Distinct().Count());
        foreach (var skill in catalog.PassivesByOrder)
        {
            Assert.IsNotEmpty(catalog.Text(skill.id + ".name"));
            Assert.AreEqual(catalog.Rules.maxRank, skill.values.Length);
            for (int rank = 0; rank < skill.values.Length; rank++)
                Assert.IsNotEmpty(catalog.Effect(skill, rank));
        }
    }
}

public class LabProgressTests
{
    private sealed class Reload : ISceneReloader { public bool TryReloadActiveScene() => true; }
    private readonly Reload _reload = new();
    private F15.ShopTestFiles _files;
    private TestRunContext _c;
    private TestRunContext Load() => new(files:_files,saveDirectory:LabProfile.Directory("test",LabProfile.Active));

    [SetUp]
    public void Setup()
    {
        _files = new F15.ShopTestFiles();
        LabProfile.Switch(LabMode.Command,"stage_1_1",_reload);
        _c = Load();
        var fresh = _c.Progress.Snapshot();
        fresh.passiveSeed = 73;
        _c.ProgressService.Commit(fresh);
        _c.RunService.DepartWithChoices(101,1);
    }

    [TearDown]
    public void End()
    {
        LabProfile.Switch(LabMode.Main,null,_reload);
        StageSelection.Clear();
    }

    private void ClearZone()
    {
        for (int i=0; i<2000 && _c.TravelModel.IsTraveling; ++i) _c.RunService.Step(_c.RunRules.SimStep);
        _c.PrepareZoneClearStep();
        _c.RunService.Step(_c.RunRules.SimStep);
        var run = _c.RunService;
        var expected = run.LabWriteFailed || run.ChoosingHero != null ? RunPhase.SkillChoice :
            _c.TravelModel.CurrentZone.CurrentValue.id == "z4" ? RunPhase.Result : RunPhase.Shop;
        Assert.AreEqual(expected, _c.RunModel.Phase.CurrentValue);
    }

    private void Choose()
    {
        var run = _c.RunService;
        run.ChooseLab(run.ChoosingHero.characterId,run.Choices.First().id,run.LabScreenVersion);
    }

    [TestCase("slime")]
    [TestCase("mushroom")]
    [TestCase("boar")]
    public void FreeMembersSupportIsolatedBoltOnlyWhenThreatened(string monster)
    {
        _c.MonsterModel.Clear();
        var party = _c.PartyModel.MemberList;
        var bolt = party[3];
        bolt.Position = party[0].Position + Vector2.right * 650;
        var data = _c.MonsterRepository.Get(monster);
        var enemy = new Monster(1, data, bolt.Position + Vector2.right * 500, 100, data.Damage, 0);
        _c.MonsterModel.Add(enemy);
        _c.Command.Step(.5f);
        Assert.AreEqual(CommandKind.None, _c.Commands[0].Kind);

        enemy.Position = bolt.Position + Vector2.right * 20;
        if (monster == "boar") enemy.Phase = MonsterPhase.Windup;
        if (monster == "slime") _c.AddMonster(2, bolt.Position + Vector2.up * 20);
        Assert.True(_c.Command.TrySetCommand(1, new MemberCommand(CommandKind.Guard, ally: 2)));
        _c.Command.Step(.5f);
        Assert.AreEqual(enemy.Id, _c.Commands[0].TargetMonsterId);
        Assert.AreEqual(CommandKind.Guard, _c.Commands[1].Kind);
        _c.CombatService.Step(0f);
        Assert.IsEmpty(_c.CombatModel.MemberStateList[0].PendingActionList);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void FirstZoneKeepsBrunosStartingWeaponsThroughSettlement(bool hasGreatsword)
    {
        if (hasGreatsword)
        {
            var next = _c.Progress.Snapshot();
            var hero = next.heroes.Single(h => h.characterId == "bruno");
            hero.items.Add(new SavedItem { uid = next.nextUid++, itemId = "greatsword", x = 0, y = 2 });
            Assert.AreEqual(SaveResult.Saved, _c.ProgressService.Commit(next));
            _c = Load();
            _c.RunService.DepartWithChoices(101, 1);
        }
        var expected = hasGreatsword ? new[] { "sword", "greatsword" } : new[] { "sword" };
        int uid = _c.BagModel.NextUid;
        Assert.AreEqual(140f, _c.TravelModel.CurrentZone.CurrentValue.waves[0].enemies[0].hpScale * 20);
        for (int step = 0; step < 1800 && _c.RunModel.Wave.CurrentValue < 3; step++)
        {
            foreach (var monster in _c.MonsterModel.MonsterList) monster.Hp = 0;
            _c.RunService.Step(_c.RunRules.SimStep);
        }
        Assert.AreEqual(3, _c.RunModel.Wave.CurrentValue);
        CollectionAssert.AreEqual(expected, _c.BagModel.GetBag(0).Select(i => i.ItemId));
        Assert.AreEqual(expected.Length, _c.CombatModel.MemberStateList[0].AutoWeapons.Count);
        ClearZone();
        Assert.AreEqual(uid, _c.BagModel.NextUid);
        var gear = Load().Progress.Hero("bruno").items;
        CollectionAssert.AreEqual(expected, gear.Select(i => i.itemId));
        Assert.True(gear.All(item => item.grade == 0 && item.exp == 0));
    }

    [Test]
    public void CommandBattleApproachesAtOneAndAHalfRangesButOnlyHitsWithinReach()
    {
        _c.MonsterModel.Clear();
        var member = _c.PartyModel.MemberList[0];
        var origin = member.Position;
        var state = _c.CombatModel.MemberStateList[0];
        float range = BasicAttackMath.Range(state.BasicAttack, state.Stats, 1f / _c.RunRules.UnitScale);
        var enemy = _c.AddMonster(1, origin + Vector2.right * (range * 1.5f + 1));
        _c.Command.Step(.5f);
        Assert.AreEqual(origin, member.Position);
        enemy.Position = origin + Vector2.right * (range * 1.5f);
        _c.CombatService.Step(0f);
        Assert.IsEmpty(state.PendingActionList);
        _c.Command.Step(.5f);
        Assert.AreEqual(enemy.Id, _c.Commands[0].TargetMonsterId);
        Assert.Greater(member.Position.x, origin.x);
        for (int tick = 0; tick < 20 && Vector2.Distance(member.Position, enemy.Position) > range; tick++)
            _c.Command.Step(.1f);
        _c.Command.Step(0f);
        _c.CombatService.Step(0f);
        Assert.AreEqual(2, state.PendingActionList.Count);
        Assert.True(state.PendingActionList.All(action => action.Target == enemy));
        Assert.LessOrEqual(Vector2.Distance(member.Position, enemy.Position), range);
    }

    [Test]
    public void MovingCannotCastOrShareAnUnfiredWeapon()
    {
        _c.MonsterModel.Clear();
        var party = _c.PartyModel.MemberList;
        var origin = party[0].Position;
        party[1].Position = origin + Vector2.right * (5f / _c.RunRules.UnitScale);
        party[2].Position = origin - Vector2.right * 300;
        var enemy = _c.AddMonster(1, party[1].Position + Vector2.right * 80);
        Assert.IsTrue(_c.Command.TrySetCommand(1, new MemberCommand(CommandKind.Move,
            party[1].Position + Vector2.up * 200)));
        _c.Command.Step(.05f);
        Assert.False(_c.CombatService.TryUseSkill(1, 0, out _));
        _c.CombatService.Step(.05f);
        _c.CombatService.Step(.35f);
        var archer = _c.CombatModel.MemberStateList[1];
        Assert.IsFalse(archer.AttackMotion.IsPreparing);
        Assert.LessOrEqual(archer.BasicAttackCooldown, 0f);
        Assert.Zero(_c.CombatModel.GetFireCount("skill:shortbow"));
        Assert.Zero(_c.CombatModel.GetFireCount("shortbow"));
        _c.Command.Step(.45f);
        Assert.AreNotEqual(enemy.Id, _c.Commands[0].TargetMonsterId);
        Assert.AreEqual(CommandKind.Move, _c.Commands[1].Kind);
        Assert.IsTrue(_c.Command.TrySetCommand(0, new MemberCommand(CommandKind.Move, party[0].Position)));
        _c.Command.Step(.5f);
        Assert.AreEqual(CommandKind.Move, _c.Commands[0].Kind);
    }

    [TestCase("idle")]
    [TestCase("move")]
    [TestCase("guard")]
    [TestCase("attack")]
    [TestCase("recycled")]
    [TestCase("down")]
    public void CommandBattleJoinsDistantAllyOnlyWhenFree(string situation)
    {
        _c.MonsterModel.Clear();
        var party = _c.PartyModel.MemberList;
        var origin = party[0].Position;
        party[1].Position = origin + Vector2.right * (5f / _c.RunRules.UnitScale);
        party[2].Position = origin - Vector2.right * 300;
        var enemy = _c.AddMonster(1, party[1].Position + Vector2.right * 20);
        _c.CombatService.Step(0f);
        Assert.AreEqual(2, _c.CombatModel.MemberStateList[1].PendingActionList.Count);
        Assert.True(_c.CombatModel.MemberStateList[1].PendingActionList.All(action => action.Target == enemy));
        switch (situation)
        {
            case "move":
                _c.Command.TrySetCommand(0, new MemberCommand(CommandKind.Move, origin - Vector2.right * 250));
                break;
            case "guard":
                _c.Command.TrySetCommand(0, new MemberCommand(CommandKind.Guard, ally: 2));
                break;
            case "attack":
                var other = _c.AddMonster(2, origin - Vector2.right * 250);
                _c.Command.TrySetCommand(0, new MemberCommand(CommandKind.Attack,
                    monsterId: other.Id, version: other.PlacementVersion));
                break;
            case "recycled":
                enemy.PlacementVersion++;
                break;
            case "down":
                party[1].Hp = 0;
                break;
        }
        _c.Command.Step(.5f);
        if (situation == "idle")
        {
            Assert.AreEqual(enemy.Id, _c.Commands[0].TargetMonsterId);
            Assert.Greater(party[0].Position.x, origin.x);
        }
        else if (situation == "recycled" || situation == "down")
        {
            Assert.AreEqual(CommandKind.None, _c.Commands[0].Kind);
        }
        else
        {
            Assert.Less(party[0].Position.x, origin.x);
            Assert.AreNotEqual(enemy.Id, _c.Commands[0].TargetMonsterId);
        }
        Assert.AreNotEqual(CommandKind.Attack, _c.Commands[3].Kind);
    }

    [Test]
    public void CommandBattleHoldsPositionAndAttacksNearestEnemyThreateningAnAlly()
    {
        _c.MonsterModel.Clear();
        var member = _c.PartyModel.MemberList[0];
        var origin = member.Position;
        var state = _c.CombatModel.MemberStateList[0];
        var enemy = _c.AddMonster(1, origin + Vector2.right * 1000);
        enemy.AggroMember = 1;
        _c.Command.Step(1f);
        _c.CombatService.Step(0f);
        Assert.AreEqual(origin, member.Position);
        Assert.IsEmpty(state.PendingActionList);

        enemy.Position = origin + Vector2.right * 40;
        var nearest = _c.AddMonster(2, origin + Vector2.right * 20);
        nearest.AggroMember = 1;
        _c.AddMonster(3, origin).IsWaitingForEncounter = true;
        _c.CombatService.Step(0f);
        Assert.AreEqual(2, state.PendingActionList.Count);
        Assert.True(state.PendingActionList.All(action => action.Target == nearest));
        Assert.AreEqual(CommandKind.None, _c.Commands[0].Kind);
    }

    [Test]
    public void CommandBattleResumesNearbyAttacksAfterMoving()
    {
        _c.MonsterModel.Clear();
        var destination = _c.PartyModel.MemberList[0].Position + Vector2.right;
        var enemy = _c.AddMonster(1, destination);
        enemy.AggroMember = 1;
        Assert.IsTrue(_c.Command.TrySetCommand(0, new MemberCommand(CommandKind.Move, destination)));
        _c.Command.Step(_c.RunRules.SimStep);
        _c.CombatService.Step(0f);
        var state = _c.CombatModel.MemberStateList[0];
        Assert.IsEmpty(state.PendingActionList);
        _c.Command.Step(_c.RunRules.SimStep);
        _c.CombatService.Step(0f);
        Assert.AreEqual(destination, _c.PartyModel.MemberList[0].Position);
        Assert.AreEqual(CommandKind.Move, _c.Commands[0].Kind);
        Assert.AreEqual(2, state.PendingActionList.Count);
        Assert.True(state.PendingActionList.All(action => action.Target == enemy));
    }

    [TestCase(CommandKind.Attack)]
    [TestCase(CommandKind.Guard)]
    public void CommandBattleHonorsOrdersOverCloserEnemies(CommandKind kind)
    {
        _c.MonsterModel.Clear();
        var origin = _c.PartyModel.MemberList[0].Position;
        _c.AddMonster(1, origin).AggroMember = 2;
        var target = _c.AddMonster(2, origin + Vector2.right * 40);
        target.AggroMember = 1;
        var order = kind == CommandKind.Guard
            ? new MemberCommand(kind, ally: 1)
            : new MemberCommand(kind, monsterId: target.Id, version: target.PlacementVersion);
        Assert.IsTrue(_c.Command.TrySetCommand(0, order));
        _c.CombatService.Step(0f);
        Assert.AreEqual(2, _c.CombatModel.MemberStateList[0].PendingActionList.Count);
        Assert.True(_c.CombatModel.MemberStateList[0].PendingActionList.All(action => action.Target == target));
    }

    [Test]
    public void ReopenBetweenClearAndChoice()
    {
        ClearZone();
        var offers = _c.RunService.Choices.Select(p=>p.id).ToArray();
        _c = Load();
        _c.RunService.DepartWithChoices(101,1);
        CollectionAssert.AreEqual(offers,_c.RunService.Choices.Select(p=>p.id));
        Choose();
        _c = Load();
        _c.RunService.DepartWithChoices(101,1);
        Assert.IsNull(_c.RunService.ChoosingHero);
        Assert.AreEqual(RunPhase.Battle,_c.RunModel.Phase.CurrentValue);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void BothStagePaths(bool detour)
    {
        var route = detour ? new[]{"z1","z2","d1","z3","z4"} : new[]{"z1","z2","z3","z4"};
        // 30개로 시작, 매번 30개 구매. 본길 18·32·33마리, 보스방 일반 27 + 보스 1, 갈림길 24 + 보물 30.
        var balances = detour ? new[]{66,100,148,184,228} : new[]{66,100,136,180};
        _c.PartyModel.MemberList[1].Hp = 0;
        for (int i=0;i<route.Length;i++)
        {
            if (i>0) _c.RunService.Depart(route[i]);
            ClearZone();
            Assert.Zero(_c.PartyModel.MemberList[1].Hp);
            var expectedHero = i == 0 ? "bruno" : i == 2 ? "lena" : null;
            Assert.AreEqual(expectedHero, _c.RunService.ChoosingHero?.characterId);
            if (expectedHero != null) Choose();
            if (i==route.Length-1) _c.RunService.OpenShop();
            Assert.AreEqual(balances[i],_c.Progress.SoulStones.CurrentValue);
            Assert.AreEqual(route[i]=="d1"?5:4,_c.Shop.Slots.Count(s => _c.ItemRepository.Get(s.ItemId).Mode == ItemMode.Passive));
            _c.ShopService.SelectMember(new[]{0,2,3}[i%3]);
            Assert.That(_c.ShopService.TryBuy(0),Is.EqualTo(ShopResult.NewItem).Or.EqualTo(ShopResult.LevelUp));
            if (i<route.Length-1) _c.RunService.OpenStageMap();
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void BagPlacementSurvivesNextSettlement(bool abandon)
    {
        ClearZone();
        Choose();
        _c.RunService.OpenStageMap();
        _c.RunService.OpenPrep();
        var sword=_c.BagModel.GetBag(0).Single();
        Assert.True(_c.BagService.Drop(sword.Uid,0,0,2,0,out _));
        _c.RunService.ReturnToMap();
        if (abandon) _c.RunService.Abandon();
        else
        {
            _c.RunService.Depart("z2");
            ClearZone();
        }
        Assert.AreEqual(2,Load().Progress.Hero("bruno").items.Single().y);
    }

    [Test]
    public void LossOnlyHalvesUnsettledStones()
    {
        ClearZone();
        Choose();
        _c.RunService.OpenStageMap();
        _c.RunService.Depart("z2");
        _c.RunModel.AddReward(7,0);
        foreach (var member in _c.PartyModel.MemberList) member.Hp=0;
        _c.RunService.Step(_c.RunRules.SimStep);
        Assert.AreEqual(RunPhase.Result,_c.RunModel.Phase.CurrentValue);
        Assert.AreEqual(69,Load().Progress.SoulStones.CurrentValue);
        Assert.AreEqual(39, _c.RunModel.LastSoulGain);
        Assert.AreEqual(30, _c.RunModel.LastExpGain);
        Assert.AreEqual(2,Load().Progress.Hero("bruno").level);
    }

    [Test]
    public void FailedWriteRetriesTheSameZone()
    {
        _files.FailReplace=true;
        UnityEngine.TestTools.LogAssert.Expect(LogType.Error,new System.Text.RegularExpressions.Regex("저장 실패"));
        ClearZone();
        Assert.AreEqual(30,_c.Progress.SoulStones.CurrentValue);
        _files.FailReplace=false;
        _c.RunService.RetryLab();
        _c.RunService.RetryLab();
        Assert.AreEqual(36, _c.RunModel.LastSoulGain);
        Assert.AreEqual(30, _c.RunModel.LastExpGain);
        Assert.AreEqual(66,_c.Progress.SoulStones.CurrentValue);
        Assert.AreEqual(2,_c.Progress.Hero("bruno").level);
    }

    private BagItem BuySupport()
    {
        ClearZone();
        Choose();
        int slot = _c.Shop.Slots.FindIndex(s => _c.ItemRepository.Get(s.ItemId).Mode == ItemMode.Passive);
        Assert.AreEqual(ShopResult.NewItem, _c.ShopService.TryBuy(slot));
        EquipWaiting();
        return _c.BagModel.GetBag(0).Single(i => i.ItemId == _c.Shop.Slots[slot].ItemId);
    }

    [Test]
    public void InspectingExactCellLeavesInventoryIntactUntilPurchase()
    {
        ClearZone();
        Choose();
        var slot = _c.Shop.Slots[0];
        slot.ItemId = "ring";
        slot.Price = 1;
        _c.ShopService.SelectSlot(0);
        var wallet = _c.Progress.SoulStones.CurrentValue;
        var before = JsonUtility.ToJson(_c.BagService.WriteBack(_c.BagModel));
        var writes = _files.Writes;
        var weapon = _c.ShopService.EquippedWeapon(0);
        Assert.AreEqual(ShopResult.Overlap, _c.ShopService.TryBuy(0, BagTarget.Cell(0, weapon.X, weapon.Y)));
        var destination = BagTarget.Cell(0, 3, 3);
        using var preview = _c.BagModel.CreateCopy();
        Assert.AreEqual(ShopResult.NewItem, _c.ShopService.PrepareLab(preview, slot, 0,
            destination, out _, out var expected));
        Assert.AreEqual(before, JsonUtility.ToJson(_c.BagService.WriteBack(_c.BagModel)));
        Assert.AreEqual(wallet, _c.Progress.SoulStones.CurrentValue);
        Assert.AreEqual(writes, _files.Writes);
        Assert.IsFalse(slot.Sold);
        Assert.AreEqual(ShopResult.NewItem, _c.ShopService.TryBuy(0, destination));
        var actual = _c.ShopService.Owned("ring");
        Assert.AreEqual((3, 3, expected.Rotation, expected.Uid), (actual.X, actual.Y, actual.Rotation, actual.Uid));
        Assert.AreEqual(wallet - 1, _c.Progress.SoulStones.CurrentValue);
    }

    [Test]
    public void DuplicatePreviewAndPurchaseFollowOwnerAcrossMemberTabs()
    {
        var existing = BuySupport();
        var slot = _c.Shop.Slots[0];
        slot.ItemId = existing.ItemId;
        slot.Grade = 0;
        slot.Price = 1;
        slot.Sold = false;
        _c.ShopService.SelectSlot(0);
        _c.ShopService.SelectMember(2);
        Assert.AreEqual(0, _c.Shop.SelectedSlot);
        int wallet = _c.Progress.SoulStones.CurrentValue;
        var original = (existing.Grade, existing.Exp);
        using var copy = _c.BagModel.CreateCopy();
        Assert.AreEqual(ShopResult.LevelUp, _c.ShopService.PrepareLab(copy, slot, 2, null,
            out int owner, out var preview));
        Assert.AreEqual(0, owner);
        Assert.AreEqual(original, (existing.Grade, existing.Exp));
        Assert.AreEqual(ShopResult.LevelUp, _c.ShopService.TryBuy(0));
        var actual = _c.BagModel.FindItem(existing.Uid, out int recipient);
        Assert.AreEqual(owner, recipient);
        Assert.AreEqual((preview.Grade, preview.Exp), (actual.Grade, actual.Exp));
        Assert.AreEqual(wallet - 1, _c.Progress.SoulStones.CurrentValue);
    }

    [Test]
    public void RepeaterPreviewKeepsShortbowAndShowsBothAutomaticRanges()
    {
        ClearZone();
        Choose();
        _c.Shop.Slots[0].ItemId = "repeater";
        var view = ZoneMapPresenterTests.SceneView<UI_ShopView>();
        view.gameObject.SetActive(true);
        using var presenter = new ShopPresenter(_c.Shop, _c.ShopService, _c.RunModel, _c.RunService,
            _c.Progress, _c.PartyModel, _c.BagModel, _c.CharacterRepository, _c.ItemRepository,
            _c.GradeRepository, new SpriteAtlasService(_c.ResourceService), view, _c.CombatRulesRepository);
        presenter.Initialize();
        _c.ShopService.SelectMember(1);
        _c.ShopService.SelectSlot(0);
        string sheet = view.GetComponentsInChildren<UnityEngine.UI.Text>().Single(t => t.name == "MemberStats").text;
        sheet = System.Text.RegularExpressions.Regex.Replace(sheet, "<[^>]+>", "");
        StringAssert.Contains("단궁", sheet);
        StringAssert.Contains("연발 석궁", sheet);
        StringAssert.Contains("0.42초 · 7m", sheet);
        StringAssert.Contains("0.7초 · 8m", sheet);
        StringAssert.DoesNotContain("스킬", sheet);
    }

    [Test]
    public void InspectMemberClearsOwnedItemAndRetappingMemberClearsOffer()
    {
        var item = BuySupport();
        _c.ShopService.SelectItem(item.Uid);
        _c.ShopService.SelectMember(1);
        Assert.AreEqual(-1, _c.Shop.SelectedUid);
        Assert.AreEqual(1, _c.Shop.Member);
        int offer = _c.Shop.Slots.FindIndex(slot => !slot.Sold);
        _c.ShopService.SelectSlot(offer);
        _c.ShopService.SelectMember(_c.Shop.Member);
        Assert.AreEqual(-1, _c.Shop.SelectedSlot);
    }

    [Test]
    public void DefaultConditionalPlacementBuysAtPreviewedWeaponEdge()
    {
        ClearZone();
        Choose();
        var slot = _c.Shop.Slots[0];
        slot.ItemId = "quiver";
        slot.Price = 1;
        const int owner = 1;
        Assert.AreEqual("shortbow", _c.ShopService.EquippedWeapon(owner).ItemId);
        _c.ShopService.SelectSlot(0);
        _c.ShopService.SelectMember(owner);
        using var copy = _c.BagModel.CreateCopy();
        Assert.True(_c.ShopService.PreviewSupport(copy, owner, slot, out var item));
        Assert.True(BagRules.IsAdjacent(item, _c.ShopService.EquippedWeapon(owner), _c.ItemRepository));
        Assert.AreEqual(ShopResult.NewItem, _c.ShopService.TryBuy(0, BagTarget.Cell(owner, item.X, item.Y)));
        var bought = _c.ShopService.Owned("quiver");
        Assert.AreEqual((item.X, item.Y, item.Rotation), (bought.X, bought.Y, bought.Rotation));
    }

    [Test]
    public void VictoryShopAllowsFallenMemberToMoveAndBuy()
    {
        var item = BuySupport();
        _c.PartyModel.MemberList[1].Hp = 0;
        _c.ShopService.SelectItem(item.Uid);
        Assert.AreEqual(ShopResult.Locked, _c.ShopService.TryDrop(item.Uid, 1, item.X, item.Y, item.Rotation));
        _c.RunModel.SetOutcome(RunOutcome.Win);
        Assert.True(BagRules.FindFirstPlace(_c.BagModel.GetBag(1), item.Uid, _c.ItemRepository.Get(item.ItemId).Shape,
            _c.ItemRepository, _c.BagRulesRepository.Rules, out var place));
        Assert.AreEqual(ShopResult.Moved, _c.ShopService.TryDrop(item.Uid, 1, place.x, place.y, place.rotation));
        _c.ShopService.SelectMember(1);
        var slot = _c.Shop.Slots[4];
        slot.ItemId = item.ItemId;
        slot.Price = 1;
        slot.Sold = false;
        Assert.AreEqual(ShopResult.LevelUp, _c.ShopService.TryBuy(4));
    }

    [Test]
    public void RejectedDropPreservesBagsAndFileAndShowsReason(
        [Values(false, true)] bool prep, [Values("bagOutside", "bagOverlap", "lockedWeapon", "locked", "saveError")] string key)
    {
        var support = BuySupport();
        var item = key == "lockedWeapon" ? _c.ShopService.EquippedWeapon(0) : support;
        var target = key switch
        {
            "bagOverlap" => BagTarget.Cell(0, 0, 0),
            "lockedWeapon" or "locked" => BagTarget.Cell(1, 0, 1),
            "bagOutside" => BagTarget.Cell(0, -1, -1),
            _ => BagTarget.Cell(0, item.X, item.Y)
        };
        if (key is "locked" or "lockedWeapon") _c.PartyModel.MemberList[1].Hp = 0;
        if (key == "saveError")
        {
            _files.FailReplace = true;
            F15.ShopTestSetup.ExpectWriteFailure();
        }
        string Bags() => JsonUtility.ToJson(_c.BagService.WriteBack(_c.BagModel));
        string before = Bags();
        string path = Path.Combine(LabProfile.Directory("test", LabProfile.Active), "progress.json");
        string disk = _files.Read(path);
        string expected = _c.ProgressService.Lab.Text(key == "lockedWeapon" ? "locked" : key);
        var sprites = new SpriteAtlasService(_c.ResourceService);
        if (prep)
        {
            var view = ZoneMapPresenterTests.SceneView<UI_PrepView>();
            view.gameObject.SetActive(true);
            _c.RunModel.SetPhase(RunPhase.Prep);
            var preview = new BagPreviewService(_c.BagModel, _c.BagService, _c.PartyModel, _c.ItemRepository,
                _c.CharacterRepository, _c.CombatRulesRepository, _c.GradeRepository, _c.BagRulesRepository);
            using var presenter = new BagPresenter(_c.BagModel, _c.BagService, preview, _c.RunModel, _c.PartyModel,
                _c.ItemRepository, _c.GradeRepository, _c.CharacterRepository, _c.CombatRulesRepository,
                _c.EquipmentStatService, _c.BagRulesRepository, view, sprites, _c.ProgressService);
            presenter.Initialize();
            presenter.OnItemPressed(item.Uid);
            presenter.OnItemDropped(target);
            Assert.True(view.ItemInfoView.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t => t.text.Contains(expected)));
        }
        else
        {
            var view = ZoneMapPresenterTests.SceneView<UI_ShopView>();
            view.gameObject.SetActive(true);
            using var presenter = new ShopPresenter(_c.Shop, _c.ShopService, _c.RunModel, _c.RunService, _c.Progress,
                _c.PartyModel, _c.BagModel, _c.CharacterRepository, _c.ItemRepository, _c.GradeRepository, sprites, view, _c.CombatRulesRepository);
            presenter.Initialize();
            view.Bags[0].ReportPressed(item.Uid);
            view.Bags[0].ReportDropped(target);
            Assert.True(view.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t => t.text.Contains(expected)));
            if (key == "bagOutside")
            {
                view.Bags[0].ReportDropped(null);
                Assert.AreEqual(ShopResult.OutOfBag, _c.Shop.LastResult);
                Assert.True(view.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t => t.text.Contains(expected)));
            }
        }
        Assert.AreEqual(before, Bags());
        Assert.AreEqual(disk, _files.Read(path));
    }

    [Test]
    public void LabWeaponPurchasePreservesAllGearAndRollsBackFailures()
    {
        ClearZone();
        Choose();
        var slot = _c.Shop.Slots[4];
        slot.ItemId = "greatsword";
        slot.Price = 30;
        slot.Grade = 0;
        int wallet = _c.Progress.SoulStones.CurrentValue;
        var before = _c.ShopService.EquippedWeapon(0);
        slot.Price = wallet + 1;
        Assert.AreEqual(ShopResult.NotEnoughSoulStones, _c.ShopService.TryBuy(4));
        slot.Price = 30;
        _c.PartyModel.MemberList[0].Hp = 0;
        Assert.AreEqual(ShopResult.Locked, _c.ShopService.TryBuy(4, BagTarget.Cell(0, 0, 0)));
        _c.PartyModel.MemberList[0].Hp = 1;
        _files.FailReplace = true;
        UnityEngine.TestTools.LogAssert.Expect(LogType.Error,new System.Text.RegularExpressions.Regex("저장 실패"));
        Assert.AreEqual(ShopResult.SaveFailed, _c.ShopService.TryBuy(4));
        Assert.AreEqual(before.Uid, _c.ShopService.EquippedWeapon(0).Uid);
        Assert.AreEqual(wallet, _c.Progress.SoulStones.CurrentValue);
        Assert.False(slot.Sold);
        _files.FailReplace = false;
        Assert.AreEqual(ShopResult.NewItem, _c.ShopService.TryBuy(4));
        Assert.AreEqual(before.Uid, _c.ShopService.EquippedWeapon(0).Uid);
        Assert.AreEqual(wallet - 30, _c.Progress.SoulStones.CurrentValue);
        Assert.True(slot.Sold);
        Assert.AreEqual("greatsword", Load().Progress.WaitingWeapons.Single().itemId);
        Assert.AreEqual(1, _c.BagModel.GetBag(0).Count);
        EquipWaiting();
        slot.Sold = false;
        slot.ItemId = "spear";
        slot.Price = 1;
        Assert.AreEqual(ShopResult.NewItem, _c.ShopService.TryBuy(4));
        EquipWaiting();
        slot.Sold = false;
        Assert.AreEqual(ShopResult.NewItem, _c.ShopService.TryBuy(4));
        var spear = _c.ShopService.Owned("spear");
        Assert.AreEqual(ShopResult.Merged, _c.ShopService.TryDrop(_c.BagModel.Waiting.Single().Uid, 0, spear.X, spear.Y, 0));
        var restored = Load();
        var gear = restored.Progress.Hero("bruno").items;
        CollectionAssert.AreEquivalent(new[] { "sword", "spear", "greatsword" }, gear.Select(w => w.itemId));
        Assert.AreEqual(1, gear.Single(w => w.itemId == "spear").grade);
        Assert.Zero(gear.Single(w => w.itemId == "spear").exp);
        Assert.AreEqual(wallet - 32, restored.Progress.SoulStones.CurrentValue);
        foreach (var w in gear)
        {
            var placed = _c.ShopService.Owned(w.itemId);
            Assert.AreEqual((placed.Uid, placed.X, placed.Y, placed.Rotation, placed.Grade),
                (w.uid, w.x, w.y, w.rotation, w.grade));
        }
        Assert.AreEqual(ShopResult.SoldItem, _c.ShopService.TrySell(before.Uid));
        Assert.AreEqual(ShopResult.SoldItem, _c.ShopService.TrySell(_c.ShopService.Owned("spear").Uid));
        Assert.AreEqual(ShopResult.SoldItem, _c.ShopService.TrySell(_c.ShopService.Owned("greatsword").Uid));
    }

    [TestCase("sword", 14.0f, 1.0f, 2.5f)]
    [TestCase("axe", 22.0f, 1.6f, 3.0f)]
    [TestCase("greatsword", 30.0f, 2.1f, 3.0f)]
    [TestCase("spear", 13.0f, 1.0f, 4.0f)]
    [TestCase("mace", 17.0f, 1.3f, 2.5f)]
    [TestCase("shortbow", 9.0f, 0.7f, 8.0f)]
    [TestCase("crossbow", 18.0f, 1.4f, 10.0f)]
    [TestCase("longbow", 21.0f, 1.6f, 11.0f)]
    [TestCase("repeater", 5.5f, 0.42f, 7.0f)]
    [TestCase("throwingknife", 10.0f, 0.7f, 5.5f)]
    [TestCase("firestaff", 11.0f, 1.3f, 7.0f)]
    [TestCase("wand", 10.0f, 1.2f, 7.0f)]
    [TestCase("meteorstaff", 17.0f, 2.0f, 8.0f)]
    [TestCase("starorb", 8.0f, 0.9f, 8.0f)]
    [TestCase("stormtome", 9.0f, 1.1f, 6.0f)]
    [TestCase("relic", 6.0f, 1.5f, 6.0f)]
    [TestCase("censer", 5.0f, 1.3f, 5.0f)]
    [TestCase("chalice", 10.0f, 2.4f, 5.0f)]
    [TestCase("harp", 5.0f, 1.2f, 7.0f)]
    [TestCase("lighthammer", 5.0f, 1.5f, 4.5f)]
    public void LabWeaponAttackAtRangeBoundary(string id, float power, float interval, float meters)
    {
        int index = _c.SetupPartyByRole(id);
        _c.Travel.ResetForStage();
        var owner = _c.PartyModel.MemberList[index];
        owner.Position = Vector2.zero;
        var hero = _c.CharacterRepository.Get(owner.CharacterId);
        var state = _c.CombatModel.MemberStateList[index];
        float edge = meters * (1f / _c.RunRules.UnitScale);
        bool heal = hero.BasicAttack.Mode == "heal";
        var enemy = _c.AddMonster(707, Vector2.right * (edge + .1f));
        var ally = _c.PartyModel.MemberList[0];
        if (heal)
        {
            ally.Position = enemy.Position;
            ally.Hp = 1;
        }
        var command = heal ? new MemberCommand(CommandKind.Heal, ally: 0)
            : new MemberCommand(CommandKind.Attack, monsterId: enemy.Id, version: enemy.PlacementVersion);
        Assert.True(_c.Command.TrySetCommand(index, command));
        _c.CombatService.Step(0);
        Assert.False(state.PendingActionList.Any(action => action.Weapon != null));
        Assert.AreEqual(state.AutoWeapons[0].Item.Skill.RangeScale > 1 ? 1 : 0, state.PendingActionList.Count);
        enemy.Position = Vector2.right * edge;
        if (heal) ally.Position = enemy.Position;
        _c.CombatService.Step(0);
        var hit = state.PendingActionList.Single(action => action.Weapon != null);
        Assert.IsEmpty(state.SkillSlotList);
        Assert.AreEqual(id, hit.Weapon.Item.Id);
        Assert.IsNull(hit.Slot);
        Assert.AreEqual(interval, state.BasicAttackCooldown, .0001f);
        Assert.AreEqual(heal ? power : power * HeroStatMath.Resolve(hero, owner.Level).atk, hit.Power, .0001f);
        Assert.AreEqual(edge, hit.Range, .0001f);
        if (heal) Assert.AreSame(ally,hit.HealTargetList.Single());
        else Assert.AreSame(enemy,hit.Target);
    }

    [TestCase(2f, 10)]
    [TestCase(2.5f, 10)]
    [TestCase(2.8f, 0)]
    public void IndependentWeaponsRespectEachRangeAndInterval(float distance, int swordCount)
    {
        _c.SetupParty(new[] { "greatsword", "sword" });
        _c.Travel.ResetForStage();
        var member = _c.PartyModel.MemberList[0];
        var enemy = _c.AddMonster(707, member.Position + Vector2.right * (distance * (1f / _c.RunRules.UnitScale)), 100000);
        Assert.True(_c.Command.TrySetCommand(0, new MemberCommand(CommandKind.Attack, monsterId: enemy.Id, version: enemy.PlacementVersion)));
        var state = _c.CombatModel.MemberStateList[0];
        Assert.IsEmpty(state.SkillSlotList);
        Assert.False(_c.CombatService.TryUseSkill(0, 0, out var reason));
        Assert.AreEqual(SkillRejectReason.NoSlot, reason);
        _c.CombatService.Step(0);
        for (int tick = 1; tick < 300; tick++)
        {
            _c.CombatService.Step(1f / 30);
        }
        Assert.AreEqual(swordCount, _c.CombatModel.GetFireCount("sword"));
        Assert.AreEqual(5, _c.CombatModel.GetFireCount("greatsword"));
        Assert.AreEqual(swordCount + 5, _c.CombatModel.GetFireCount("basic:bruno"));
        Assert.AreEqual(swordCount == 0 ? 0 : 2, _c.CombatModel.GetFireCount("skill:sword"));
        Assert.Greater(_c.CombatModel.GetFireCount("skill:greatsword"), 0);
        Assert.Less(enemy.Hp, 100000);
    }

    [Test]
    public void DuplicateAutoSkillsKeepIndependentClocksAcrossWaves()
    {
        _c.SetupParty(new[] { "shortbow", "shortbow", "orb" });
        _c.Travel.ResetForStage();
        var member = _c.PartyModel.MemberList[0];
        var state = _c.CombatModel.MemberStateList[0];
        var first = state.AutoWeapons[0];
        var second = state.AutoWeapons[1];
        var enemy = _c.AddMonster(710, member.Position + Vector2.right * 80, 100000);
        second.SkillCooldown = 1;
        _c.CombatService.Step(0);
        var skill = state.PendingActionList.Single(a => a.Slot != null);
        var basic = state.PendingActionList.Single(a => a.Weapon == first);
        Assert.AreSame(first, skill.Slot);
        Assert.AreEqual(basic.Power * first.Item.Skill.PowerScale, skill.Power, .0001f);
        Assert.AreEqual(basic.Range * first.Item.Skill.RangeScale, skill.Range, .0001f);
        Assert.AreEqual(first.Item.Skill.Cooldown / (1 + first.Stats.Haste), first.SkillCooldown);
        for (int i = 0; i < 30 && first.SkillHitCount == 0; i++) _c.CombatService.Step(1f / 30);
        Assert.AreEqual(2, _c.CombatModel.GetFireCount("basic:bruno"));
        Assert.AreEqual(1, first.SkillHitCount);
        Assert.Zero(second.SkillHitCount);
        Assert.True(_c.CombatModel.ProjectileList.Any(p => p.SkillId == "shortbow" && p.Target == enemy));
        float remaining = first.SkillCooldown;
        var orb = state.SlotList[2];
        Assert.Greater(orb.PulseCooldown, 0f);
        _c.CombatService.PrepareWave();
        Assert.Zero(orb.PulseCooldown);
        Assert.AreSame(first, state.AutoWeapons[0]);
        Assert.AreEqual(remaining, first.SkillCooldown);
        for (int i = 0; i < 32; i++) _c.CombatService.Step(1f / 30);
        Assert.AreEqual(1, first.SkillHitCount);
        Assert.AreEqual(1, second.SkillHitCount);
        Assert.AreEqual(2, _c.CombatModel.GetFireCount("skill:shortbow"));
        _c.CombatService.PrepareWave(firstWave: true);
        Assert.True(state.AutoWeapons.All(weapon => weapon.SkillCooldown == 0f));
    }

    [Test]
    public void AutoHealWaitsForAnInjuredAllyAndRechecksAtRelease()
    {
        _c.SetupParty(new[] { "relic" }, Array.Empty<string>(), Array.Empty<string>());
        _c.Travel.ResetForStage();
        var party = _c.PartyModel.MemberList;
        var state = _c.CombatModel.MemberStateList[0];
        var slot = state.AutoWeapons.Single();
        party[1].Position = party[2].Position = party[0].Position;
        _c.CombatService.Step(20);
        Assert.IsEmpty(state.PendingActionList);
        party[1].Hp = 1;
        _c.RunModel.SetPaused(true);
        _c.CombatService.Step(0);
        Assert.Zero(slot.SkillCooldown);
        _c.RunModel.SetPaused(false);
        _c.CombatService.Step(0);
        var action = state.PendingActionList.Single(a => a.Slot == slot);
        Assert.AreSame(party[1], action.HealTargetList[0]);
        party[1].Hp = party[1].MaxHp;
        party[2].Hp = 1;
        _c.CombatService.Step(state.AttackMotion.HitSeconds);
        Assert.AreSame(party[2], action.HealTargetList[0]);
        Assert.AreEqual(1 + slot.Basic.Power + action.Power, party[2].Hp, .001f);
        Assert.AreEqual(1, slot.SkillHitCount);
        Assert.AreEqual(1, slot.AttackCount);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void InterruptedAutoHealRefundsOnlyTheUnreleasedSkill(bool downed)
    {
        _c.SetupParty(new[] { "chalice", "relic" }, Array.Empty<string>());
        _c.Travel.ResetForStage();
        var owner = _c.PartyModel.MemberList[0];
        var ally = _c.PartyModel.MemberList[1];
        var state = _c.CombatModel.MemberStateList[0];
        ally.Position = owner.Position;
        ally.Hp = 1;
        var chalice = state.AutoWeapons[0];
        var relic = state.AutoWeapons[1];
        chalice.SkillCooldown = 1;
        _c.CombatService.Step(0);
        _c.CombatService.Step(state.AttackMotion.HitSeconds);
        Assert.AreEqual(1, relic.SkillHitCount);
        ally.Hp = 1;
        _c.CombatService.Step(chalice.SkillCooldown);
        Assert.AreSame(chalice, state.PendingActionList.Single(a => a.Slot != null).Slot);
        float releasedCooldown = relic.SkillCooldown;
        if (downed)
        {
            owner.Hp = 0;
            _c.CombatService.Step(0);
            owner.Hp = owner.MaxHp;
        }
        else
        {
            _c.CombatService.PrepareWave();
        }
        Assert.Zero(chalice.SkillCooldown);
        Assert.Zero(chalice.SkillHitCount);
        Assert.Greater(releasedCooldown, 0f);
        Assert.AreEqual(releasedCooldown, relic.SkillCooldown);
        _c.CombatService.Step(0);
        Assert.AreSame(chalice, state.PendingActionList.Single(a => a.Slot != null).Slot);
    }

    [Test]
    public void CanceledHealingMotionDoesNotPublishHit()
    {
        _c.SetupParty(Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), new[] { "relic", "chalice" });
        _c.Travel.ResetForStage();
        var events = new EventBus();
        int hits = 0;
        using var subscription = events.Subscribe<GameEvent.MemberAttackHitEvent>((in GameEvent.MemberAttackHitEvent e) => hits++);
        var combat = new CombatService(_c.CombatModel, _c.PartyModel, _c.PartyService, _c.MonsterModel,
            _c.MonsterService, _c.ItemRepository, _c.CharacterRepository, _c.EquipmentStatService,
            _c.CombatRulesRepository, _c.ViewRules, _c.Commands, _c.TravelModel, _c.RunModel, _c.RunRules, events, _c.Passives);
        var bolt = _c.PartyModel.MemberList[3];
        var state = _c.CombatModel.MemberStateList[3];
        bolt.Hp -= 1;
        combat.Step(0);
        Assert.AreEqual(4, state.PendingActionList.Count);
        bolt.Hp = bolt.MaxHp;
        combat.Step(state.AttackMotion.HitSeconds);
        Assert.Zero(hits);
        Assert.Zero(_c.CombatModel.GetFireCount("basic:bolt"));
        bolt.Hp -= 1;
        combat.Step(0);
        combat.Step(state.AttackMotion.HitSeconds);
        Assert.AreEqual(1, hits);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ConcurrentHealsChooseAgainAfterTheFirstRestoresFullHp(bool twoInjured)
    {
        _c.SetupParty(Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), new[] { "relic", "chalice" });
        _c.Travel.ResetForStage();
        var party = _c.PartyModel.MemberList;
        foreach (var member in party)
        {
            member.Position = Vector2.zero;
        }
        party[0].Hp -= 1;
        if (twoInjured)
        {
            party[1].Hp -= 1;
        }
        _c.CombatService.Step(0);
        var state = _c.CombatModel.MemberStateList[3];
        Assert.AreEqual(4, state.PendingActionList.Count);
        _c.CombatService.Step(state.AttackMotion.HitSeconds);
        Assert.AreEqual(party[0].MaxHp, party[0].Hp);
        Assert.AreEqual(party[1].MaxHp, party[1].Hp);
        Assert.AreEqual(twoInjured ? 2 : 1, _c.CombatModel.GetFireCount("basic:bolt"));
        if (!twoInjured)
        {
            Assert.Zero(state.AutoWeapons[1].AttackCooldown);
            party[1].Hp -= 1;
            _c.CombatService.Step(0);
            Assert.AreEqual("chalice", state.PendingActionList.Single(action => action.Weapon != null).Weapon.Item.Id);
        }
    }

    [Test]
    public void FullBagStillAllowsPurchaseAndMerge()
    {
        ClearZone();
        Choose();
        var old = _c.ShopService.EquippedWeapon(0);
        var cells = new List<Vector2Int>();
        BagRules.GetItemCells(old, _c.ItemRepository, cells);
        for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
                if (!cells.Contains(new Vector2Int(x, y)))
                    _c.BagModel.AddToBag(0, new BagItem(_c.BagModel.TakeUid(), "ring", 0, 0, x, y));
        var source = BuySword();
        Assert.AreEqual(ShopResult.Overlap, _c.ShopService.TryDrop(source.Uid, 1, 0, 0, 0));
        Assert.AreEqual(ShopResult.OutOfBag, _c.ShopService.TryDrop(source.Uid, 0, 4, 4, 0));
        Assert.AreEqual(ShopResult.Overlap, _c.ShopService.TryDrop(source.Uid, 0, 0, 3, 0));
        Assert.AreEqual(1, _c.BagModel.Waiting.Count);
        Assert.AreEqual(ShopResult.Merged, _c.ShopService.TryDrop(source.Uid, 0, cells.Last().x, cells.Last().y, 0));
        Assert.AreEqual(1, _c.BagModel.FindItem(old.Uid, out _).Grade);
        Assert.IsEmpty(_c.BagModel.Waiting);
    }

    private BagItem BuySword()
    {
        _c.Shop.Slots[4] = new ShopSlot { ItemId = "sword", Price = 30 };
        _c.ShopService.SelectSlot(4);
        Assert.AreEqual(ShopResult.NewItem, _c.ShopService.TryBuy(4));
        return _c.BagModel.Waiting.Last();
    }

    private void EquipWaiting()
    {
        var w = _c.BagModel.Waiting.Single();
        Assert.True(BagRules.FindFirstPlace(_c.BagModel.GetBag(0), w.Uid, _c.ItemRepository.Get(w.ItemId).Shape,
            _c.ItemRepository, _c.BagRulesRepository.Rules, out var p));
        Assert.AreEqual(ShopResult.Moved, _c.ShopService.TryDrop(w.Uid, 0, p.x, p.y, p.rotation));
    }

    [Test]
    public void DuplicateWeaponsPersistAndMergeOnlyOnSuccessfulWrite()
    {
        ClearZone();
        Choose();
        var original = _c.ShopService.EquippedWeapon(0);
        var copy = BuySword();
        EquipWaiting();
        var loaded = Load().Progress.Hero("bruno").items;
        Assert.AreEqual(2, loaded.Count(w => w.itemId == "sword"));
        Assert.AreEqual(2, loaded.Select(w => w.uid).Distinct().Count());
        Assert.AreEqual(2, _c.PartyModel.MemberList[0].EquippedItemIdList.Count);
        var target = BagTarget.Cell(0, -1, 0).Hover(original.Uid);
        _files.FailReplace = true;
        F15.ShopTestSetup.ExpectWriteFailure();
        Assert.AreEqual(ShopResult.SaveFailed, _c.ShopService.TryDrop(copy.Uid, target, 0));
        Assert.AreEqual(2, _c.BagModel.GetBag(0).Count);
        Assert.Zero(_c.BagModel.FindItem(original.Uid, out _).Grade);
        _files.FailReplace = false;
        Assert.AreEqual(ShopResult.Merged, _c.ShopService.TryDrop(copy.Uid, target, 0));
        var upgraded = Load().Progress.Hero("bruno").items.Single();
        Assert.AreEqual((original.Uid, original.X, original.Y, 1), (upgraded.uid, upgraded.x, upgraded.y, upgraded.grade));
        Assert.AreEqual(ShopResult.Stored, _c.ShopService.TryDrop(original.Uid, -1, 0, 0, 0));
    }

    [Test]
    public void WaitingPairCanMergeAndSellWithoutChangingEquippedWeapon()
    {
        ClearZone();
        Choose();
        var initial = _c.Progress.SoulStones.CurrentValue;
        var first = BuySword();
        var second = BuySword();
        Assert.AreEqual(ShopResult.Merged, _c.ShopService.TryDrop(second.Uid, -1, 0, 0, 0));
        Assert.AreEqual(1, Load().Progress.WaitingWeapons.Single().grade);
        Assert.Zero(_c.ShopService.EquippedWeapon(0).Grade);
        _c.ShopService.SelectItem(first.Uid);
        Assert.AreEqual(ShopResult.Overlap, _c.ShopService.TryDrop(first.Uid, 0, 0, 0, 0));
        Assert.AreEqual(ShopResult.SoldItem, _c.ShopService.TrySell(first.Uid));
        Assert.AreEqual(initial - 30, _c.Progress.SoulStones.CurrentValue);
        Assert.IsEmpty(Load().Progress.WaitingWeapons);
    }

    [Test]
    public void MergeKeepsDestinationSlotAcrossReloadAndReusesTheHole()
    {
        ClearZone();
        Choose();
        var first = BuySword();
        var second = BuySword();
        Assert.AreEqual(ShopResult.Stored, _c.ShopService.TryDrop(second.Uid, -1, 5, 0, 0));
        Assert.AreEqual(ShopResult.Merged, _c.ShopService.TryDrop(first.Uid, -1, 5, 0, 0));
        var saved = Load().Progress.WaitingWeapons.Single();
        Assert.AreEqual((second.Uid, 5, 1), (saved.uid, saved.x, saved.grade));
        _c.Shop.Slots[4] = new ShopSlot { ItemId = "sword", Price = 1 };
        Assert.AreEqual(ShopResult.NewItem, _c.ShopService.TryBuy(4));
        Assert.AreEqual(0, _c.BagModel.Waiting.Last().X);
        Assert.AreEqual(second.Uid, _c.BagModel.WaitingAt(5).Uid);
    }

    [Test]
    public void FirstOffersIncludeNewAndMatchingWeapons()
    {
        ClearZone();
        Choose();
        var offers = _c.Shop.Slots.Where(s => _c.ItemRepository.Get(s.ItemId).Mode != ItemMode.Passive).ToArray();
        Assert.AreEqual(2, offers.Length);
        Assert.True(offers.Any(s => _c.ShopService.Owned(s.ItemId)?.Grade == s.Grade));
        Assert.True(offers.Any(s => _c.ShopService.Owned(s.ItemId) == null));
    }

    [Test]
    public void WeaponPreviewRequiresSpaceInThePurchasedOrientation()
    {
        ClearZone();
        Choose();
        using var copy = _c.BagModel.CreateCopy();
        for (int y = 1; y < 4; y++)
            for (int x = 0; x < 3; x++)
                copy.AddToBag(0, new BagItem(copy.TakeUid(), "ring", 0, 0, x, y));
        var weapon = new BagItem(copy.TakeUid(), "sword", 0, 0, 0, 0);
        copy.AddWaiting(weapon);
        Assert.False(_c.ShopService.PreviewEquip(copy, 0, weapon));
        Assert.AreSame(weapon, copy.Waiting.Single());
    }

    [TestCase("sword", 0)]
    [TestCase("relic", 3)]
    public void RealCombatUsesBothCopiesOrOneUpgradedWeapon(string id, int member)
    {
        float Volley(bool merged)
        {
            using var bags = new BagModel();
            bags.Reset(4);
            bags.AddToBag(member, new BagItem(bags.TakeUid(), id, merged ? 1 : 0, 0, 0, 0));
            if (!merged) bags.AddToBag(member, new BagItem(bags.TakeUid(), id, 0, 0, 0, 2));
            bags.AddWaiting(new BagItem(bags.TakeUid(), id, 4, 0, 0, 0));
            var placement = new BagPlacementInfo(bags, _c.GradeRepository, _c.ItemRepository);
            var ctx = new TestRunContext(_c.ItemRepository, placement, bags, files: new F15.ShopTestFiles());
            ctx.SetupParty(Enumerable.Range(0, 4).Select(i => bags.GetBag(i).Select(w => w.ItemId).ToArray()).ToArray());
            ctx.Travel.ResetForStage();
            var owner = ctx.PartyModel.MemberList[member];
            var ally = ctx.PartyModel.MemberList[0];
            if (member == 0)
            {
                var enemy = ctx.AddMonster(712, owner.Position + Vector2.right, 100000);
                Assert.True(ctx.Command.TrySetCommand(0, new MemberCommand(CommandKind.Attack,
                    monsterId: enemy.Id, version: enemy.PlacementVersion)));
            }
            else
            {
                ally.Position = owner.Position;
                ally.Hp = 1;
                Assert.True(ctx.Command.TrySetCommand(member, new MemberCommand(CommandKind.Heal, ally: 0)));
            }
            ctx.CombatService.Step(0);
            var actions = ctx.CombatModel.MemberStateList[member].PendingActionList;
            Assert.AreEqual(merged ? 1 : 2, actions.Count(action => action.Weapon != null));
            Assert.AreEqual(merged ? 1 : 2, actions.Count(action => action.Slot != null));
            return actions.Sum(action => action.Power);
        }
        Assert.AreEqual(Volley(false) * .9f, Volley(true), .0001f);
    }

    [Test]
    public void SharedSupportKeepsUpgradeAndCanMoveToAnotherHeroAndBack()
    {
        ClearZone();
        Choose();
        _c.Shop.Slots[0] = new ShopSlot { ItemId = "ring", Price = 1 };
        Assert.AreEqual(ShopResult.NewItem, _c.ShopService.TryBuy(0));
        var item = _c.BagModel.Waiting.Single();
        Assert.AreEqual(item.Uid, Load().Progress.WaitingWeapons.Single().uid);
        _c.Shop.Slots[1] = new ShopSlot { ItemId = "ring", Price = 1 };
        Assert.AreEqual(ShopResult.LevelUp, _c.ShopService.TryBuy(1));
        var upgraded = Load().Progress.WaitingWeapons.Single();
        Assert.AreEqual(item.Uid, upgraded.uid);
        Assert.Greater(upgraded.grade + upgraded.exp, 0);
        Assert.True(BagRules.FindFirstPlace(_c.BagModel.GetBag(1), item.Uid, _c.ItemRepository.Get(item.ItemId).Shape,
            _c.ItemRepository, _c.BagRulesRepository.Rules, out var p));
        Assert.AreEqual(ShopResult.Moved, _c.ShopService.TryDrop(item.Uid, 1, p.x, p.y, p.rotation));
        Assert.IsEmpty(Load().Progress.WaitingWeapons);
        _c.ShopService.SelectItem(item.Uid);
        Assert.AreEqual(ShopResult.Stored, _c.ShopService.TryDrop(item.Uid, BagModel.WaitingMember, 9, 0, 0));
        var stored = Load().Progress.WaitingWeapons.Single();
        Assert.AreEqual((upgraded.uid, upgraded.grade, upgraded.exp, 9), (stored.uid, stored.grade, stored.exp, stored.x));
        Assert.AreEqual(ShopResult.SoldItem, _c.ShopService.TrySell(item.Uid));
        Assert.IsEmpty(Load().Progress.WaitingWeapons);
    }

    [Test]
    public void DirectPurchaseMergesEvenWhenFullAndOnlyChargesOnSuccessfulSave()
    {
        ClearZone();
        Choose();
        for (int i = 0; i < BagModel.WaitingCapacity; i++)
            _c.BagModel.AddWaiting(new BagItem(_c.BagModel.TakeUid(), "sword", 0, 0, i, 0));
        var weapon = _c.ShopService.EquippedWeapon(0);
        var target = BagTarget.Cell(0, weapon.X, weapon.Y).Hover(weapon.Uid);
        _c.Shop.Slots[4] = new ShopSlot { ItemId = "sword", Price = 30 };
        int wallet = _c.Progress.SoulStones.CurrentValue;
        Assert.AreEqual(ShopResult.Overlap, _c.ShopService.TryBuy(4, BagTarget.Cell(1, 0, 0)));
        _files.FailReplace = true;
        F15.ShopTestSetup.ExpectWriteFailure();
        Assert.AreEqual(ShopResult.SaveFailed, _c.ShopService.TryBuy(4, target));
        Assert.AreEqual(wallet, _c.Progress.SoulStones.CurrentValue);
        Assert.False(_c.Shop.Slots[4].Sold);
        Assert.Zero(_c.ShopService.EquippedWeapon(0).Grade);
        _files.FailReplace = false;
        Assert.AreEqual(ShopResult.Merged, _c.ShopService.TryBuy(4, target));
        Assert.AreEqual(wallet - 30, _c.Progress.SoulStones.CurrentValue);
        Assert.True(_c.Shop.Slots[4].Sold);
        var saved = Load().Progress;
        Assert.AreEqual(BagModel.WaitingCapacity, saved.WaitingWeapons.Count);
        Assert.AreEqual(1, saved.Hero("bruno").items.Single(w => w.uid == weapon.Uid).grade);
    }

    [Test]
    public void WaitingLimitPreservesStockAndWalletButAllowsMatchingMerge()
    {
        ClearZone();
        Choose();
        for (int i = 0; i < BagModel.WaitingCapacity; i++)
            _c.BagModel.AddWaiting(new BagItem(_c.BagModel.TakeUid(), "sword", 0, 0, i, 0));
        var slot = _c.Shop.Slots[4];
        int wallet = _c.Progress.SoulStones.CurrentValue;
        Assert.AreEqual(ShopResult.WaitingFull, _c.ShopService.TryBuy(4));
        Assert.False(slot.Sold);
        Assert.AreEqual(wallet, _c.Progress.SoulStones.CurrentValue);
        Assert.AreEqual(ShopResult.Merged, _c.ShopService.TryDrop(_c.ShopService.EquippedWeapon(0).Uid, -1, 0, 0, 0));
        Assert.AreEqual(BagModel.WaitingCapacity, _c.BagModel.Waiting.Count);
        Assert.AreEqual(1, _c.BagModel.Waiting.Single(item => item.X == 0).Grade);
    }

    [Test]
    public void LegacyExperienceConvertsOnceAndWaitingUidIsRepaired()
    {
        var data = _c.Progress.Snapshot();
        var sword = data.heroes.First(h => h.characterId == "bruno").items.Single();
        sword.exp = 1;
        data.waitingWeapons.Add(new SavedItem { uid = sword.uid, itemId = sword.itemId });
        _c.ProgressService.Commit(data);
        var loaded = Load();
        var snapshot = loaded.Progress.Snapshot();
        Assert.AreEqual(data.soulStones + 30, snapshot.soulStones);
        Assert.AreNotEqual(sword.uid, snapshot.waitingWeapons.Single().uid);
        loaded.ProgressService.Commit(snapshot);
        Assert.AreEqual(snapshot.soulStones, Load().Progress.SoulStones.CurrentValue);
    }

    [TestCase(0, 1.8f)]
    [TestCase(1, 3.24f)]
    [TestCase(2, 5.832f)]
    [TestCase(3, 10.4976f)]
    public void MergeTradesTenPercentForHalfTheSpace(int grade, float expected)
    {
        var item = _c.ShopService.EquippedWeapon(0);
        item.Grade = grade;
        var second = new BagItem(_c.BagModel.TakeUid(), item.ItemId, grade, 0, 0, 1);
        _c.BagModel.AddToBag(0, second);
        var info = new BagPlacementInfo(_c.BagModel, _c.GradeRepository, _c.ItemRepository);
        float pair = info.GetGradeMultiplier(0, 0) + info.GetGradeMultiplier(0, 1);
        Assert.True(_c.BagService.TryDrop(_c.BagModel, second.Uid, 0, item.X, item.Y, 0, out _));
        Assert.AreEqual(expected, info.GetGradeMultiplier(0, 0), .0001f);
        Assert.AreEqual(.9f, expected / pair, .0001f);
        Assert.False(_c.ShopService.CanMerge(item, item));
        Assert.False(_c.ShopService.CanMerge(item, second));
        Assert.False(_c.ShopService.CanMerge(item, new BagItem(99, "axe", item.Grade, 0, 0, 0)));
        if (grade == 3) Assert.False(_c.ShopService.CanMerge(item, new BagItem(98, item.ItemId, 4, 0, 0, 0)));
    }

    [Test]
    public void AllFourMembersCanUseTwentyWeaponsAndKeepStartingAttacks()
    {
        Assert.AreEqual(44, _c.ItemRepository.ItemDataList.Count());
        foreach (var hero in _c.CharacterRepository.CharacterDataList)
        {
            var weapons = _c.ItemRepository.ItemDataList.Where(item => item.Mode != ItemMode.Passive).ToList();
            Assert.AreEqual(20, weapons.Count);
            foreach (var weapon in weapons)
            {
                var basic = _c.ItemRepository.BasicAttack(hero, weapon);
                Assert.AreEqual(_c.ItemRepository.SkillEffect(weapon), basic.Effect);
                Assert.AreEqual(_c.ItemRepository.Tagged(weapon.Id, "heal"), basic.Mode == "heal");
            }
            var attack = _c.ItemRepository.BasicAttack(hero, _c.ItemRepository.Get(hero.StartItem));
            Assert.AreEqual(hero.BasicAttack.Power,attack.Power);
            Assert.AreEqual(hero.BasicAttack.Interval,attack.Interval);
            Assert.AreEqual(hero.BasicAttack.Range,attack.Range);
            Assert.AreEqual(hero.BasicAttack.Effect,attack.Effect);
        }
    }

    [Test]
    public void SameRunAndZoneHaveSameSupportOffers()
    {
        var zone=_c.Stage.zones.First(z=>z.kind=="deadend");
        for (int seed=1;seed<=1000;seed++)
        {
            _c.RunModel.SetRunSeed(seed);
            _c.ShopService.OpenLab(zone);
            var first=_c.Shop.Slots.Select(s=>(s.ItemId,s.Grade,s.Price)).ToArray();
            _c.ShopService.OpenLab(zone);
            CollectionAssert.AreEqual(first,_c.Shop.Slots.Select(s=>(s.ItemId,s.Grade,s.Price)));
            Assert.AreEqual(5,first.Count(s => _c.ItemRepository.Get(s.ItemId).Mode == ItemMode.Passive));
            Assert.AreEqual(7,first.Length);
            Assert.AreEqual(2,first.Skip(5).Select(s=>s.ItemId).Distinct().Count());
        }
    }

    [Test]
    public void RepairRanksFromDisk()
    {
        var save=_c.Progress.Snapshot();
        var hero=save.heroes.First(h=>h.characterId=="bruno");
        hero.level=4;
        hero.passives=new List<PassiveRank> {
            new() {id="heavy",rank=0},new() {id="heavy",rank=3},new() {id="burn",rank=2},
            new() {id="unknown",rank=2},new() {id="instinct",rank=4} };
        _c.ProgressService.Commit(save);
        var restored=Load().Progress.Hero("bruno");
        CollectionAssert.AreEqual(new[]{"heavy","instinct"},restored.passives.Select(p=>p.id));
        CollectionAssert.AreEqual(new[]{3,3},restored.passives.Select(p=>p.rank));
    }
}

public class LabBuildGuardTests
{
    [Test]
    public void ReleasePlayerIncludesExpeditionLobbyAndSkillsButExcludesProfileTools()
    {
        var target=EditorUserBuildSettings.activeBuildTarget;
        var settings=new ScriptCompilationSettings { target=target,group=BuildPipeline.GetBuildTargetGroup(target) };
        var dir=Path.GetFullPath(Path.Combine("Temp","LabBuild-"+Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(dir);
        try
        {
            var result=PlayerBuildInterface.CompilePlayerScripts(settings,dir);
            var game=result.assemblies.Single(path=>Path.GetFileName(path)=="Game.dll");
            string symbols = System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(Path.Combine(dir,Path.GetFileName(game))));
            StringAssert.Contains("OutGamePresenter", symbols);
            StringAssert.Contains("LabPresenter", symbols);
            StringAssert.DoesNotContain("AddProfileTools", symbols);
        }
        finally { Directory.Delete(dir,true); }
    }
}

public class LabSaveTests
{
    [Test]
    public void ProfilesAndResetActionsAreIndependentOnDisk()
    {
        var files = new F15.ShopTestFiles();
        var c = new TestRunContext(files:files,saveDirectory:"base");
        var main = c.Progress.Snapshot();
        main.soulStones=123;
        c.ProgressService.Commit(main);
        string original=files.Files[Path.Combine("base","progress.json")];
        var catalog=new LabCatalog(c.ResourceService);
        var command=new SaveService(files,LabProfile.Directory("base",LabMode.Command));
        var auto=new SaveService(files,Path.Combine("base","lab-auto"));
        c.ProgressService.WriteLabProfile(auto,catalog,"depart");
        string other=files.Files[Path.Combine("base","lab-auto","progress.json")];
        c.ProgressService.WriteLabProfile(command,catalog,"depart");
        var old=command.Load();
        old.soulStones=45;
        var hero=old.heroes.Single(h=>h.characterId=="bruno");
        hero.level=4;
        hero.passives.Add(new PassiveRank { id="heavy",rank=2 });
        hero.items.Clear();
        command.TrySave(old,out _);
        c.ProgressService.WriteLabProfile(command,catalog,"clearBag");
        var cleared=command.Load();
        var bruno=cleared.heroes.Single(h=>h.characterId=="bruno");
        Assert.AreEqual(("sword",4,2,45,old.passiveSeed),(bruno.items.Single().itemId,bruno.level,
            bruno.passives.Single().rank,cleared.soulStones,cleared.passiveSeed));
        c.ProgressService.WriteLabProfile(command,catalog,"reset");
        var fresh=command.Load();
        Assert.AreNotEqual(old.passiveSeed,fresh.passiveSeed);
        Assert.AreEqual(30,fresh.soulStones);
        Assert.True(fresh.heroes.All(h=>h.level==1 && h.passives.Count==0 && h.items.Count==1));
        Assert.AreEqual(original,files.Files[Path.Combine("base","progress.json")]);
        Assert.AreEqual(other,files.Files[Path.Combine("base","lab-auto","progress.json")]);
    }
}
