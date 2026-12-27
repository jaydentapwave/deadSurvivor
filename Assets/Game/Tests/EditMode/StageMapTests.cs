using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace F16
{
    public class StageMapMathTests
    {
        [TestCase("", "Open,Locked,Locked,Locked")]
        [TestCase("a", "Cleared,Open,Locked,Locked")]
        [TestCase("a,b", "Cleared,Cleared,Open,Locked")]
        [TestCase("a,c", "Cleared,Open,Cleared,Open")]
        [TestCase("a,c,unknown", "Cleared,Open,Cleared,Open")]
        public void Resolve(string history, string expected)
        {
            var cleared = new HashSet<string>(history.Split(',').Where(s => s.Length > 0));
            Assert.AreEqual(expected, string.Join(",", StageMapMath.ResolveStates(new[] { "a", "b", "c", "d" }, cleared)));
        }

        [TestCase(0, 0, 1)]
        [TestCase(0, 9, 1)]
        [TestCase(0, 10, 2)]
        [TestCase(0, 20, 3)]
        [TestCase(10, 1, 2)]
        [TestCase(10, 11, 3)]
        [TestCase(20, 1, 1)]
        public void RevealedRegionCount(int first, int length, int expected)
        {
            var ids = Enumerable.Range(0, 30).Select(i => i.ToString()).ToArray();
            var cleared = ids.Skip(first).Take(length).ToHashSet();
            if (first == 10 && length == 1)
            {
                cleared.Add(ids[0]);
            }
            var states = StageMapMath.ResolveStates(ids, cleared);
            Assert.AreEqual(expected, StageMapMath.RevealedRegionCount(new[] { 0, 10, 20 }, states));
        }

        [Test]
        public void ClearingMeadowOpensForestEntrance()
        {
            var regions = new RegionRepository(new ResourceService()).RegionDataList;
            var states = StageMapMath.ResolveStates(regions.SelectMany(r => r.stages).ToArray(), regions[0].stages.ToHashSet());
            Assert.AreEqual(StageMapSlotState.Open, states[10]);
            Assert.AreEqual(StageMapSlotState.Locked, states[11]);
        }
    }

    public class StageMapServiceTests
    {
        private class Regions : RegionRepository
        {
            public Regions() : base(null) {}
            public override IReadOnlyList<RegionData> RegionDataList { get; } = new[]
            {
                new RegionData { id = "first", name = "첫 지역", order = 1, stages = new[] {"a","b","c","d"}, bossStage = "d" },
                new RegionData { id = "second", name = "다음 지역", order = 2, stages = new[] {"e","f","g","h"}, bossStage = "h" }
            };
        }

        private class Stages : StageRepository
        {
            public bool SecondReady, ForestReady;
            public Stages() : base(null) {}
            public override bool Has(string id) => id == "a" || id == "b" && SecondReady || id == "e" && ForestReady;
            public override StageData Get(string id) => new() { id = id, label = id };
        }

        internal class Reloader : ISceneReloader
        {
            public int Calls;
            public bool Success = true;
            public bool TryReloadActiveScene() { Calls++; return Success; }
        }

        private TestRunContext _context;
        private StageMapModel _map;
        private StageMapService _service;
        private Stages _stages;
        private Reloader _reloader;

        [SetUp]
        public void SetUp()
        {
            StageSelection.Clear();
            _context = new TestRunContext();
            _context.Stage.trialOf = "a";
            _context.RunService.OpenStageMap();
            _map = new StageMapModel();
            _stages = new Stages();
            _reloader = new Reloader();
            _service = new StageMapService(_map, new Regions(), _stages, _context.Progress, _context.Stage,
                _context.RunService, new RunSettingsModel(_context.RunRules), _reloader);
            _service.Refresh();
        }
        [TearDown] public void TearDown() { StageSelection.Clear(); _map.Dispose(); }

        private void ClearFirst()
        {
            var saved = _context.Progress.Snapshot();
            saved.clearedStageIdList.Add("a");
            _context.Progress.Adopt(saved);
            _service.Refresh();
        }

        [Test]
        public void ArbitraryRegionSizeReadinessAndDefaultSelection()
        {
            Assert.AreEqual(8, _map.Slots.Count);
            Assert.AreEqual("2-3", _map.Slots[6].Label);
            Assert.IsTrue(_map.Slots[7].IsBoss);
            Assert.AreEqual("a", _service.Selected.Id);
            ClearFirst();
            Assert.AreEqual("a", _service.Selected.Id);
            foreach (var id in new[] { "b", "h" })
            {
                if (id == "h")
                {
                    LogAssert.Expect(LogType.Warning, "[StageMapService] 보이는 지역에 없는 칸: h");
                }
                _service.Select(id);
                Assert.AreEqual("b", _service.Selected.Id);
                Assert.IsFalse(_service.CanDepart);
                LogAssert.Expect(LogType.Warning, "[StageMapService] 출전할 수 없는 칸입니다");
                _service.Depart();
            }
            Assert.AreEqual(0, _reloader.Calls);
            Assert.AreEqual(0, _context.RunModel.RunCount.CurrentValue);
            _stages.SecondReady = true;
            _service.Refresh();
            Assert.AreEqual("b", _service.Selected.Id);
        }

        [TestCase("", false, "first", "a", true)]
        [TestCase("abcd", false, "second", "e", false)]
        [TestCase("abcd", true, "second", "e", true)]
        [TestCase("ab", false, "first", "b", true)]
        public void ShownRegionAndDefaultSelection(string cleared, bool forestReady, string region, string selected, bool canDepart)
        {
            _stages.SecondReady = true;
            _stages.ForestReady = forestReady;
            var saved = _context.Progress.Snapshot();
            saved.clearedStageIdList = cleared.Select(c => c.ToString()).ToList();
            _context.Progress.Adopt(saved);
            _service.Refresh();
            Assert.AreEqual(region, _map.ShownRegionId.CurrentValue);
            Assert.AreEqual(selected, _service.Selected.Id);
            Assert.AreEqual(canDepart, _service.CanDepart);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void RegionPaging()
        {
            var saved = _context.Progress.Snapshot();
            saved.clearedStageIdList.AddRange(new[] { "a", "b", "c", "d" });
            _context.Progress.Adopt(saved);
            _service.Refresh();
            Assert.AreEqual(2, _map.RevealedRegionCount);
            Assert.AreEqual((true, false), (_service.CanShowPreviousRegion, _service.CanShowNextRegion));
            LogAssert.Expect(LogType.Warning, "[StageMapService] 이동할 수 없는 지역입니다");
            _service.ShowNextRegion();
            Assert.AreEqual("e", _service.Selected.Id);
            _service.ShowPreviousRegion();
            Assert.AreEqual("first", _map.ShownRegionId.CurrentValue);
            Assert.AreEqual((false, true), (_service.CanShowPreviousRegion, _service.CanShowNextRegion));
            LogAssert.Expect(LogType.Warning, "[StageMapService] 이동할 수 없는 지역입니다");
            _service.ShowPreviousRegion();
            LogAssert.Expect(LogType.Warning, "[StageMapService] 보이는 지역에 없는 칸: e");
            _service.Select("e");
            Assert.AreEqual("a", _service.Selected.Id);
            _service.Refresh();
            Assert.AreEqual("second", _map.ShownRegionId.CurrentValue);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DepartBranches(bool different)
        {
            if (different) { _stages.SecondReady = true; ClearFirst(); }
            _service.Depart();
            Assert.AreEqual(different ? 1 : 0, _reloader.Calls);
            Assert.AreEqual(different ? 0 : 1, _context.RunModel.RunCount.CurrentValue);
            Assert.AreEqual(different ? RunPhase.StageMap : RunPhase.Battle, _context.RunModel.Phase.CurrentValue);
            Assert.AreEqual(different, StageSelection.ShouldDepartOnLoad);
            Assert.AreEqual(different ? "b" : null, StageSelection.StageId);
        }

        [TestCase(null)]
        [TestCase("stage_1_1_trial")]
        public void ReloadFailureRestoresSelection(string previous)
        {
            StageSelection.Request(previous, false);
            _reloader.Success = false;
            _stages.SecondReady = true;
            ClearFirst();
            _service.Depart();
            Assert.AreEqual(previous, StageSelection.StageId);
            Assert.IsFalse(StageSelection.ShouldDepartOnLoad);
            Assert.AreEqual(RunPhase.StageMap, _context.RunModel.Phase.CurrentValue);
            Assert.AreEqual(1, _reloader.Calls);
            LogAssert.NoUnexpectedReceived();
        }
    }

    public class StageSelectionTests
    {
        [SetUp] public void Before() => StageSelection.Clear();
        [TearDown] public void After() => StageSelection.Clear();

        [Test]
        public void ResolveAndRestore()
        {
            Assert.AreEqual("default", StageSelection.ResolveStageId("default"));
            var old = StageSelection.Request("selected", true);
            Assert.AreEqual("selected", StageSelection.ResolveStageId("default"));
            Assert.IsTrue(StageSelection.ConsumeDepartOnLoad());
            Assert.IsFalse(StageSelection.ConsumeDepartOnLoad());
            StageSelection.Restore(old);
            Assert.AreEqual("default", StageSelection.ResolveStageId("default"));
        }
    }

    public class StageDepartPlannerTests
    {
        [TestCase("a", "a", StageDepartMode.InScene)]
        [TestCase("a", "b", StageDepartMode.Reload)]
        public void Decide(string selected, string loaded, StageDepartMode expected) =>
            Assert.AreEqual(expected, StageDepartPlanner.Decide(selected, loaded));
    }

    public class StageDepartStarterTests
    {
        [SetUp] public void Before() => StageSelection.Clear();
        [TearDown] public void After() => StageSelection.Clear();
        [Test]
        public void ConsumeOnlyOnce()
        {
            var c = new TestRunContext();
            var settings = new RunSettingsModel(c.RunRules);
            settings.Set(345, 1);
            var starter = new StageDepartStarter(c.RunService, settings);
            starter.Start();
            Assert.AreEqual(RunPhase.Lobby, c.RunModel.Phase.CurrentValue);
            StageSelection.Request(c.Stage.id, true);
            starter.Start();
            starter.Start();
            Assert.AreEqual(RunPhase.Battle, c.RunModel.Phase.CurrentValue);
            Assert.AreEqual(345, c.RunModel.RunSeed.CurrentValue);
            Assert.AreEqual(1, c.RunModel.RunCount.CurrentValue);
            Assert.IsFalse(StageSelection.ShouldDepartOnLoad);
        }
    }

    public class StageMapFlowTests
    {
        [Test]
        public void CampLoseShopAndFreshDeparture()
        {
            var c = new TestRunContext();
            c.RunService.OpenStageMap();
            Assert.AreEqual(RunPhase.StageMap, c.RunModel.Phase.CurrentValue);
            c.RunService.ReturnToLobby();
            Assert.AreEqual(RunPhase.Lobby, c.RunModel.Phase.CurrentValue);
            c.RunService.OpenStageMap();
            c.RunService.StartRun(101, 1);
            c.RunModel.AddReward(10, 0);
            c.RunModel.SetKills(4);
            F15.ShopTestSetup.Abandon(c);
            c.RunService.OpenStageMap();
            Assert.AreEqual(RunPhase.StageMap, c.RunModel.Phase.CurrentValue);
            Assert.AreEqual(0, c.BagModel.MemberCount);
            c.RunService.StartRun(102, 1);
            Assert.AreEqual((RunPhase.Battle, 1, 0, 0), (c.RunModel.Phase.CurrentValue,
                c.RunModel.Wave.CurrentValue, c.RunModel.Kills.CurrentValue, c.RunModel.RunSoulStones.CurrentValue));
            Assert.AreEqual(c.Stage.startZone, c.TravelModel.CurrentZone.CurrentValue.id);
            Assert.AreEqual(c.Progress.Hero(c.PartyModel.MemberList[0].CharacterId).items[0].uid, c.BagModel.GetBag(0)[0].Uid);
            var shop = F15.ShopTestSetup.Open(new F15.ShopTestFiles());
            shop.RunService.OpenStageMap();
            Assert.AreEqual(RunPhase.StageMap, shop.RunModel.Phase.CurrentValue);
        }

        [TestCase(RunPhase.Battle)]
        [TestCase(RunPhase.Map)]
        [TestCase(RunPhase.Prep)]
        [TestCase(RunPhase.Result)]
        public void RefuseDuringRunOrPendingSettlement(RunPhase phase)
        {
            var c = new TestRunContext();
            c.RunModel.SetPhase(phase);
            if (phase == RunPhase.Result)
            {
                c.RunModel.SetOutcome(RunOutcome.Win);
                c.RunModel.PendingSettlement = c.Progress.Snapshot();
            }
            LogAssert.Expect(LogType.Warning, $"[RunService] OpenStageMap in {phase}");
            c.RunService.OpenStageMap();
            Assert.AreEqual(phase, c.RunModel.Phase.CurrentValue);
        }
    }

    public class BuildSettingsTests
    {
        [Test]
        public void OutGameOpensFirstAndMainIsTheBattleScene()
        {
            var scenes = EditorBuildSettings.scenes;
            Assert.AreEqual(2, scenes.Length);
            Assert.AreEqual(SceneReloader.OutGamePath, scenes[0].path);
            Assert.AreEqual(SceneReloader.MainPath, scenes[1].path);
            foreach (var scene in scenes)
            {
                Assert.IsTrue(scene.enabled);
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(scene.path));
            }
        }

        private sealed class Destination : ISceneReloader
        {
            public bool Available = true;
            public bool TryReloadActiveScene() => Available;
        }

        [TestCase(LabRuleSet.Free, LabMode.Auto)]
        [TestCase(LabRuleSet.Free, LabMode.Command)]
        [TestCase(LabRuleSet.Legacy, LabMode.Auto)]
        [TestCase(LabRuleSet.Legacy, LabMode.Command)]
        public void BattleAndReturnPreserveCampaignAndRollBackMissingScenes(LabRuleSet rules, LabMode mode)
        {
            var destination = new Destination { Available = false };
            var original = StageSelection.Request("stage_1_2", false);
            try
            {
                Assert.IsFalse(LabProfile.Switch(mode, "stage_1_1", destination, rules));
                Assert.AreEqual(LabMode.Main, LabProfile.Active);
                Assert.AreEqual("stage_1_2", StageSelection.StageId);
                Assert.IsFalse(StageSelection.ShouldDepartOnLoad);
                destination.Available = true;
                Assert.IsTrue(LabProfile.Switch(mode, "stage_1_1", destination, rules));
                Assert.AreEqual("stage_1_1", StageSelection.StageId);
                Assert.IsTrue(StageSelection.ConsumeDepartOnLoad());
                Assert.IsFalse(StageSelection.ConsumeDepartOnLoad());
                destination.Available = false;
                Assert.IsFalse(LabProfile.Switch(LabMode.Main, null, destination));
                Assert.AreEqual(mode, LabProfile.Active);
                Assert.AreEqual(rules, LabProfile.Rules);
                Assert.AreEqual("stage_1_1", StageSelection.StageId);
                destination.Available = true;
                Assert.IsTrue(LabProfile.Switch(LabMode.Main, null, destination));
                Assert.AreEqual(mode, LabProfile.Returning);
                Assert.AreEqual(rules, LabProfile.ReturningRules);
                Assert.AreEqual("stage_1_2", StageSelection.StageId);
                Assert.IsFalse(StageSelection.ShouldDepartOnLoad);
            }
            finally
            {
                destination.Available = true;
                LabProfile.Switch(LabMode.Main, null, destination);
                LabProfile.Returning = LabMode.Main;
                StageSelection.Restore(original);
            }
        }
    }
}
