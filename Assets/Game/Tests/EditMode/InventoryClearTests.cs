using System.Linq;
using NUnit.Framework;

public sealed class InventoryClearTests
{
    private sealed class Reload : ISceneReloader { public bool TryReloadActiveScene() => true; }
    private readonly Reload _reload = new();
    private F15.ShopTestFiles _files;
    private TestRunContext _c;
    private TestRunContext Load() => new(files: _files, saveDirectory: LabProfile.Directory("test", LabProfile.Active));

    [SetUp]
    public void Setup()
    {
        LabProfile.Switch(LabMode.Command, "stage_1_1", _reload);
        _files = new F15.ShopTestFiles();
        _c = Load();
        var fresh = _c.Progress.Snapshot();
        fresh.passiveSeed = 73;
        Assert.AreEqual(SaveResult.Saved, _c.ProgressService.Commit(fresh));
        var run = _c.RunService;
        run.DepartWithChoices(101, 1);
        _c.PrepareZoneClearStep();
        run.Step(_c.RunRules.SimStep);
        for (int i = 0; i < 5 && run.ChoosingHero != null; i++)
            run.ChooseLab(run.ChoosingHero.characterId, run.Choices.First().id, run.LabScreenVersion);
        Assert.AreEqual(RunPhase.Shop, _c.RunModel.Phase.CurrentValue);
        _c.SetTestLoot("sword", "ring");
    }

    [TearDown]
    public void End()
    {
        LabProfile.Switch(LabMode.Main, null, _reload);
        StageSelection.Clear();
    }

    [Test]
    public void ClearsOnlyStoredItemsAndPersists()
    {
        const RunPhase phase = RunPhase.Shop;
        Assert.AreEqual(ShopResult.NewItem, _c.ShopService.TryBuy(0));
        Assert.AreEqual(ShopResult.NewItem, _c.ShopService.TryBuy(1));
        var bags = _c.BagModel;
        var expected = _c.Progress.Snapshot();
        Assert.AreEqual(2, expected.waitingWeapons.Count);
        expected.waitingWeapons.Clear();
        var equipped = bags.GetBag(0).Single();
        int version = bags.Version.CurrentValue;
        Assert.True(_c.RunService.ClearSharedInventory(phase, version));
        Assert.IsEmpty(bags.Waiting);
        Assert.AreSame(equipped, bags.GetBag(0).Single());
        Assert.AreEqual(version + 1, bags.Version.CurrentValue);
        Assert.True(_c.Shop.Slots[0].Sold && _c.Shop.Slots[1].Sold);
        Assert.AreEqual(UnityEngine.JsonUtility.ToJson(expected), UnityEngine.JsonUtility.ToJson(Load().Progress.Snapshot()));
        Assert.False(_c.RunService.ClearSharedInventory(phase, version + 1));
    }

    [Test]
    public void MapKeepsStoredItemsLocked()
    {
        Assert.AreEqual(ShopResult.NewItem, _c.ShopService.TryBuy(0));
        Assert.True(_c.RunService.FinishLoot(true));
        Assert.AreEqual(RunPhase.Map, _c.RunModel.Phase.CurrentValue);
        Assert.False(_c.RunService.ClearSharedInventory(RunPhase.Map, _c.BagModel.Version.CurrentValue));
        Assert.AreEqual(1, _c.BagModel.Waiting.Count);
        Assert.AreEqual(1, Load().Progress.WaitingWeapons.Count);
    }

    [Test]
    public void RejectsStaleConfirmationAndFailedSave()
    {
        var bags = _c.BagModel;
        Assert.AreEqual(ShopResult.NewItem, _c.ShopService.TryBuy(0));
        int version = bags.Version.CurrentValue;
        Assert.AreEqual(ShopResult.NewItem, _c.ShopService.TryBuy(1));
        Assert.False(_c.RunService.ClearSharedInventory(RunPhase.Shop, version));
        version = bags.Version.CurrentValue;
        Assert.False(_c.RunService.ClearSharedInventory(RunPhase.Prep, version));
        _files.FailReplace = true;
        F15.ShopTestSetup.ExpectWriteFailure();
        Assert.False(_c.RunService.ClearSharedInventory(RunPhase.Shop, version));
        Assert.AreEqual(version, bags.Version.CurrentValue);
        Assert.AreEqual(2, bags.Waiting.Count);
        Assert.AreEqual(2, _c.Progress.WaitingWeapons.Count);
        _files.FailReplace = false;
        Assert.AreEqual(2, Load().Progress.WaitingWeapons.Count);
    }
}
