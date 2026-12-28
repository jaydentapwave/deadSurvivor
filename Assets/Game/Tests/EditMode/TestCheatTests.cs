using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using F15;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class TestCheatTests
{
    private ShopTestFiles _files;
    private TestRunContext _game;
    private ProgressService Service => _game.ProgressService;
    private SaveData Snapshot => _game.Progress.Snapshot();
    private string Json => JsonUtility.ToJson(Snapshot);
    private static RegionData Region(params string[] ids) => new() { stages = ids };
    private static readonly RegionData[] Regions = { Region("a", "b", "c"), Region("d", "e") };

    [SetUp]
    public void SetUp()
    {
        _files = new ShopTestFiles();
        _game = new TestRunContext(files: _files, saveDirectory: "test");
    }

    [Test]
    public void OpenStageMapClearsReachablePrefix()
    {
        Assert.AreEqual(SaveResult.Saved, Service.CheatOpenStageMap(Regions, id => id != "d"));
        CollectionAssert.AreEqual(new[] { "a", "b", "c" }, Snapshot.clearedStageIdList);
    }

    [Test]
    public void OpenStageMapKeepsUnknownIds()
    {
        Service.ReplaceClearedStages(new[] { "x_unknown", "a", "another" });
        Service.CheatOpenStageMap(Regions, id => id != "d");
        CollectionAssert.AreEqual(new[] { "a", "b", "c", "x_unknown", "another" }, Snapshot.clearedStageIdList);
    }

    [Test]
    public void OpenStageMapStopsAtMissingStage()
    {
        Service.CheatOpenStageMap(Regions, id => id != "b");
        CollectionAssert.AreEqual(new[] { "a" }, Snapshot.clearedStageIdList);
    }

    [Test]
    public void MaxHeroLevelsSetsEveryHeroToDataMax()
    {
        var expected = Snapshot;
        expected.heroes[1].level = 5;
        expected.heroes[2].level = _game.HeroLevels.maxLevel;
        expected.heroes.ForEach(h => h.exp = 12);
        expected.soulStones = 123;
        expected.clearedStageIdList.Add("a");
        Service.Commit(expected);
        Service.CheatMaxHeroLevels();
        foreach (var hero in expected.heroes)
        {
            hero.level = _game.HeroLevels.maxLevel;
            hero.exp = 0;
        }
        Assert.AreEqual(JsonUtility.ToJson(expected), Json);
    }

    [Test]
    public void SoulStoneGrantFromShopTables()
    {
        var tables = new[] { new ShopRulesData { slotCount = 6, buyPrices = new[] { 480, 10 } },
            new ShopRulesData { slotCount = 4, buyPrices = new[] { 10, 900 } } };
        Assert.AreEqual(4500, TestCheatMath.SoulStoneGrant(tables));
        var before = Json;
        var grant = TestCheatMath.SoulStoneGrant(Array.Empty<ShopRulesData>());
        Assert.AreEqual(0, grant);
        LogAssert.Expect(LogType.Warning, new Regex("상점 표"));
        Service.CheatAddSoulStones(grant);
        Assert.AreEqual(before, Json);
    }

    [TestCase(0, 4500), TestCase(99998, 99999), TestCase(99999, 99999), TestCase(150000, 150000)]
    public void AddSoulStonesStopsAtCap(int before, int expected)
    {
        var next = Snapshot;
        next.soulStones = before;
        Service.Commit(next);
        Service.CheatAddSoulStones(4500);
        Assert.AreEqual(expected, Snapshot.soulStones);
    }

    [Test]
    public void UnlockAllAppliesAllInOneSave()
    {
        var next = Snapshot;
        next.clearedStageIdList.AddRange(new[] { "a", "b" });
        next.heroes[0].level = 3;
        next.soulStones = 100;
        Service.Commit(next);
        int writes = _files.Writes;
        Assert.AreEqual(SaveResult.Saved, Service.CheatUnlockAll(Regions, id => id != "d", 4500));
        Assert.AreEqual(writes + 1, _files.Writes);
        CollectionAssert.AreEqual(new[] { "a", "b", "c" }, Snapshot.clearedStageIdList);
        Assert.AreEqual(4600, Snapshot.soulStones);
        Assert.IsTrue(Snapshot.heroes.All(h => h.level == _game.HeroLevels.maxLevel && h.exp == 0));
    }

    private SaveResult Apply(string kind) => kind switch
    {
        "map" => Service.CheatOpenStageMap(Regions, id => id != "d"),
        "levels" => Service.CheatMaxHeroLevels(),
        "stones" => Service.CheatAddSoulStones(42),
        "all" => Service.CheatUnlockAll(Regions, id => id != "d", 42),
        "reset" => Service.CheatResetProgress(),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    [TestCase("map"), TestCase("levels"), TestCase("all")]
    public void CheatsAreIdempotent(string kind)
    {
        var next = Snapshot;
        next.soulStones = TestCheatMath.SoulStoneCheatCap;
        Service.Commit(next);
        Apply(kind);
        var first = Json;
        Apply(kind);
        Assert.AreEqual(first, Json);
    }

    [TestCase("map"), TestCase("levels"), TestCase("stones"), TestCase("all"), TestCase("reset")]
    public void CheatStateSurvivesReload(string kind)
    {
        var directory = Path.Combine(Application.temporaryCachePath, "cheat-" + Guid.NewGuid().ToString("N"));
        try
        {
            _game = new TestRunContext(saveDirectory: directory);
            Assert.AreEqual(SaveResult.Saved, Apply(kind));
            var before = Json;
            _game = new TestRunContext(saveDirectory: directory);
            Assert.AreEqual(before, Json);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    [TestCase("map"), TestCase("levels"), TestCase("stones"), TestCase("all"), TestCase("reset")]
    public void CheatSaveFailureKeepsModel(string kind)
    {
        Service.CheatAddSoulStones(1);
        var before = Json;
        _files.FailReplace = true;
        ShopTestSetup.ExpectWriteFailure();
        Assert.AreEqual(SaveResult.SaveFailed, Apply(kind));
        Assert.AreEqual(before, Json);
    }

    [TestCase(1, 2, 2), TestCase(3, 4, 9)]
    public void UnlockAllReadsCountsFromData(int count, int size, int available)
    {
        var regions = Enumerable.Range(0, count).Select(r =>
            Region(Enumerable.Range(r * size, size).Select(i => i.ToString()).ToArray())).ToArray();
        _game.HeroLevels.maxLevel = 7;
        Service.CheatUnlockAll(regions, id => int.Parse(id) < available, 123);
        Assert.AreEqual(available, Snapshot.clearedStageIdList.Count);
        Assert.IsTrue(Snapshot.heroes.All(h => h.level == 7));
    }

    [Test]
    public void OldSaveStillLoads()
    {
        const string old = "{\"version\":1,\"soulStones\":170,\"nextUid\":92,\"heroes\":[{\"characterId\":\"bruno\",\"level\":4,\"exp\":12,\"items\":[{\"uid\":91,\"itemId\":\"sword\",\"grade\":1,\"exp\":2,\"rotation\":0,\"x\":0,\"y\":0}]}],\"clearedStageIdList\":[\"stage_1_1\"]}";
        _files.Files[Path.Combine("test", "progress.json")] = old;
        Service.Load();
        var bruno = Snapshot.heroes.Single(h => h.characterId == "bruno");
        Assert.AreEqual((4, 12, 91), (bruno.level, bruno.exp, bruno.items.Single().uid));
        Assert.AreEqual(170, Snapshot.soulStones);
        Assert.AreEqual(2, Snapshot.bagShapeRevision);
        Assert.IsEmpty(bruno.bagOverflow);
        CollectionAssert.AreEqual(new[] { "stage_1_1" }, Snapshot.clearedStageIdList);
        CollectionAssert.AreEquivalent(new[] { "version","bagShapeRevision","passiveSeed","choice","settlement","soulStones","nextUid","waitingWeapons","heroes","clearedStageIdList","lastSquadIdList" }, typeof(SaveData).GetFields().Select(f => f.Name));
        CollectionAssert.AreEquivalent(new[] { "characterId","level","exp","items","bagOverflow","passives","activeCards" }, typeof(HeroSaveData).GetFields().Select(f => f.Name));
        CollectionAssert.AreEquivalent(new[] { "uid","itemId","grade","exp","rotation","x","y" }, typeof(SavedItem).GetFields().Select(f => f.Name));
    }

    [Test]
    public void ResetProgressEqualsFreshLoad()
    {
        var fresh = Json;
        Service.CheatUnlockAll(new[] { Region(Enumerable.Range(1, 10).Select(i => $"stage_1_{i}").ToArray()) }, _ => true, 5000);
        var next = Snapshot;
        next.heroes[0].items.Add(new SavedItem { uid = next.nextUid++, itemId = "sword" });
        Service.Commit(next);
        Assert.AreNotEqual(fresh, Json);
        Assert.AreEqual(SaveResult.Saved, Service.CheatResetProgress());
        Assert.AreEqual(fresh, Json);
        Service.CheatResetProgress();
        Assert.AreEqual(fresh, Json);
        Service.Load();
        Assert.AreEqual(fresh, Json);
        CollectionAssert.AreEqual(new[] { Path.Combine("test", "progress.json") }, _files.Files.Keys);
    }
}
