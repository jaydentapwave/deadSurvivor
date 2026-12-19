using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEngine;

public class PassiveRollTests
{
    [Test]
    public void IndependentOffersAreRepeatableAndBalanced()
    {
        var catalog = new LabCatalog(new ResourceService());
        foreach (var owner in catalog.Rules.startExp)
        {
            var hero = new HeroSaveData { characterId = owner.characterId, level = 50 };
            var counts = catalog.PassivesByOrder.Where(p => p.characterId == hero.characterId).ToDictionary(p => p.id,p => 0);
            for (int seed = 1; seed <= 10000; ++seed)
            {
                var cards = catalog.Roll(seed, hero);
                Assert.AreEqual(3,cards.Distinct().Count());
                CollectionAssert.AreEqual(cards,catalog.Roll(seed, hero));
                foreach (var card in cards) ++counts[card.id];
            }
            foreach (var count in counts.Values) Assert.That(count, Is.InRange(4500,5500));
            foreach (var id in counts.Keys)
            {
                hero.passives.Add(new PassiveRank { id=id,rank=3 });
                var cards = catalog.Roll(100,hero);
                Assert.AreEqual(Math.Min(3,6-hero.passives.Count),cards.Length);
                Assert.False(cards.Any(c=>hero.passives.Any(p=>p.id==c.id)));
            }
            Assert.Zero(catalog.Pending(hero));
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
        LabProfile.Returning = LabMode.Main;
        StageSelection.Clear();
    }

    private void ClearZone()
    {
        for (int i=0; i<2000 && _c.TravelModel.IsTraveling; ++i) _c.RunService.Step(_c.RunRules.SimStep);
        _c.PrepareZoneClearStep();
        _c.RunService.Step(_c.RunRules.SimStep);
        Assert.AreEqual(RunPhase.SkillChoice,_c.RunModel.Phase.CurrentValue);
    }

    private void Choose()
    {
        var run = _c.RunService;
        run.ChooseLab(run.ChoosingHero.characterId,run.Choices.First().id,run.LabScreenVersion);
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
        Assert.AreEqual("lena",_c.RunService.ChoosingHero.characterId);
        Choose();
        Assert.AreEqual(RunPhase.Battle,_c.RunModel.Phase.CurrentValue);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void BothStagePaths(bool detour)
    {
        var route = detour ? new[]{"z1","z2","d1","z3","z4"} : new[]{"z1","z2","z3","z4"};
        var balances = detour ? new[]{46,38,44,56,84} : new[]{46,38,50,78};
        _c.PartyModel.MemberList[1].Hp = 0;
        for (int i=0;i<route.Length;i++)
        {
            if (i>0) _c.RunService.Depart(route[i]);
            ClearZone();
            Assert.Zero(_c.PartyModel.MemberList[1].Hp);
            Assert.AreEqual(i%2==0?"bruno":"mira",_c.RunService.ChoosingHero.characterId);
            Choose();
            Assert.AreEqual(i%2==0?"lena":"bolt",_c.RunService.ChoosingHero.characterId);
            Choose();
            if (i==route.Length-1) _c.RunService.OpenShop();
            Assert.AreEqual(balances[i],_c.Progress.SoulStones.CurrentValue);
            Assert.AreEqual(route[i]=="d1"?5:4,_c.Shop.Slots.Count);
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
        Choose();
        _c.RunService.OpenStageMap();
        _c.RunService.Depart("z2");
        _c.RunModel.AddReward(7,0);
        foreach (var member in _c.PartyModel.MemberList) member.Hp=0;
        _c.RunService.Step(_c.RunRules.SimStep);
        Assert.AreEqual(RunPhase.Result,_c.RunModel.Phase.CurrentValue);
        Assert.AreEqual(49,Load().Progress.SoulStones.CurrentValue);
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
        Assert.AreEqual(46,_c.Progress.SoulStones.CurrentValue);
        Assert.AreEqual(2,_c.Progress.Hero("bruno").level);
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
            Assert.AreEqual(5,first.Length);
            Assert.True(first.All(s=>_c.ItemRepository.Get(s.ItemId).Mode==ItemMode.Passive));
        }
    }

    [Test]
    public void RepairRanksFromDisk()
    {
        var save=_c.Progress.Snapshot();
        var hero=save.heroes.First(h=>h.characterId=="bruno");
        hero.level=4;
        hero.passives=new List<PassiveRank> {
            new() {id="counter",rank=0},new() {id="counter",rank=3},new() {id="burn",rank=2},
            new() {id="unknown",rank=2},new() {id="ironWall",rank=4} };
        _c.ProgressService.Commit(save);
        var restored=Load().Progress.Hero("bruno");
        CollectionAssert.AreEqual(new[]{"counter","ironWall"},restored.passives.Select(p=>p.id));
        CollectionAssert.AreEqual(new[]{1,2},restored.passives.Select(p=>p.rank));
    }
}

public class LabBuildGuardTests
{
    [Test]
    public void ReleasePlayerExcludesLabPresenter()
    {
        var target=EditorUserBuildSettings.activeBuildTarget;
        var settings=new ScriptCompilationSettings { target=target,group=BuildPipeline.GetBuildTargetGroup(target) };
        var dir=Path.GetFullPath(Path.Combine("Temp","LabBuild-"+Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(dir);
        try
        {
            var result=PlayerBuildInterface.CompilePlayerScripts(settings,dir);
            var game=result.assemblies.Single(path=>Path.GetFileName(path)=="Game.dll");
            Assert.False(System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(Path.Combine(dir,Path.GetFileName(game)))).Contains("LabPresenter"));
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
        var auto=new SaveService(files,LabProfile.Directory("base",LabMode.Auto));
        c.ProgressService.WriteLabProfile(auto,catalog,"depart");
        string other=files.Files[Path.Combine("base","lab-auto","progress.json")];
        c.ProgressService.WriteLabProfile(command,catalog,"depart");
        var old=command.Load();
        old.soulStones=45;
        var hero=old.heroes.Single(h=>h.characterId=="bruno");
        hero.level=4;
        hero.passives.Add(new PassiveRank { id="counter",rank=2 });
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
