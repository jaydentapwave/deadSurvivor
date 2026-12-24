using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using F15;

namespace F19
{
    public class SquadRulesTests
    {
        private readonly string[] _order = { "bruno", "lena", "mira", "bolt" };

        [Test]
        public void LimitsAndSelectionOrder()
        {
            var selected = _order.ToList();
            Assert.AreEqual("", SquadRules.Toggle(selected, _order, "lena", 2, 4));
            Assert.AreEqual(3, selected.Count);
            SquadRules.Toggle(selected, _order, "mira", 2, 4);
            Assert.AreEqual("최소 2명", SquadRules.Toggle(selected, _order, "bruno", 2, 4));
            CollectionAssert.AreEqual(new[] {"bruno","bolt"}, selected);
            Assert.AreEqual("", SquadRules.Toggle(selected, _order, "mira", 2, 4));
            CollectionAssert.AreEqual(new[] {"bruno","mira","bolt"}, selected);
            Assert.AreEqual("최대 4명", SquadRules.Toggle(_order.ToList(), _order.Append("fifth").ToArray(), "fifth", 2, 4));
            for (int count = 0; count <= 5; count++)
                Assert.AreEqual(count >= 2 && count <= 4, SquadRules.CanDepart(count, 2, 4));
        }

        [TestCase("x,bruno", "bruno,lena,mira,bolt", true)]
        [TestCase("bolt,bolt,lena", "lena,bolt", true)]
        [TestCase("bolt,bruno", "bruno,bolt", false)]
        public void SquadRepair(string input, string expected, bool warning)
        {
            var result = SquadRules.Restore(input.Split(','), _order, 2, 4, out bool repaired);
            Assert.AreEqual((expected, warning), (string.Join(",", result), repaired));
        }
    }

    public class SquadServiceTests
    {
        private TestRunContext _c;
        private ShopTestFiles _files;
        private StageMapModel _map;
        private StageMapService _stages;
        private SquadModel _model;
        private SquadService _service;
        private F16.StageMapServiceTests.Reloader _reload;

        [SetUp]
        public void SetUp()
        {
            StageSelection.Clear();
            _files = new ShopTestFiles();
            _c = new TestRunContext(files: _files, saveDirectory: "squad");
            _map = new StageMapModel();
            _model = new SquadModel();
            _reload = new F16.StageMapServiceTests.Reloader();
            _stages = new StageMapService(_map, new RegionRepository(_c.ResourceService), new StageRepository(_c.ResourceService),
                _c.Progress, _c.Stage, _c.RunService, new RunSettingsModel(_c.RunRules), _reload);
            _service = new SquadService(_model,_map,_stages,_c.RunModel,_c.Progress,_c.ProgressService,_c.RunRules,_c.CharacterRepository);
            _c.RunService.OpenStageMap();
            _stages.Refresh();
        }

        [TearDown]
        public void TearDown()
        {
            StageSelection.Clear();
            _model.Dispose();
            _map.Dispose();
        }
        private void Open() => _service.Open(_stages.Selected.Id);
        private void SelectPair()
        {
            Open();
            _service.Toggle("lena");
            _service.Toggle("mira");
        }

        [Test]
        public void SameBagMoveStaysInMemory()
        {
            Open();
            var item = _model.Bags.GetBag(0).Single();
            Assert.IsTrue(_c.BagService.TryDrop(_model.Bags, item.Uid, 0, 0, 1, 0, out var reason), reason.ToString());
            Assert.AreEqual(1, item.Y);
            Assert.AreNotEqual(item.Y, _c.Progress.Hero("bruno").items.Single().y);
            Assert.Zero(_files.Writes);
        }

        [Test]
        public void OpenUsesSavedSquad()
        {
            Open();
            CollectionAssert.AreEqual(_service.Order, _model.Selected.CurrentValue);
            _service.Toggle("lena");
            _service.BackToMap();
            _c.ProgressService.Load();
            Open();
            CollectionAssert.AreEqual(new[]{"bruno","mira","bolt"}, _model.Selected.CurrentValue);
        }

        [TestCase("x,bruno","bruno,lena,mira,bolt",true)]
        [TestCase("bolt,bolt,lena","lena,bolt",true)]
        [TestCase("bolt,bruno","bruno,bolt",false)]
        public void RestoreReportsRepairsThroughRealLoad(string input, string expected, bool warned)
        {
            var saved = _c.Progress.Snapshot();
            saved.lastSquadIdList = input.Split(',').ToList();
            _files.Files["squad/progress.json"] = JsonUtility.ToJson(saved);
            if (warned) LogAssert.Expect(LogType.Warning, "[ProgressService] 편성 복구");
            _c.ProgressService.Load();
            Assert.AreEqual(expected, string.Join(",", _c.Progress.LastSquadIds));
            LogAssert.NoUnexpectedReceived();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MissingAndEmptySquadFieldLoadAsDefault(bool empty)
        {
            _files.Files["squad/progress.json"] = empty ? "{\"version\":1,\"lastSquadIdList\":[]}" : "{\"version\":1}";
            _c.ProgressService.Load();
            CollectionAssert.AreEqual(_service.Order,_c.Progress.LastSquadIds);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void BackToMapRestoresRegionAndSlot()
        {
            _c.ProgressService.ReplaceClearedStages(Enumerable.Range(1,10).Select(i => "stage_1_" + i).ToArray());
            var view = ZoneMapPresenterTests.SceneView<UI_StageMapView>();
            using var presenter = new StageMapPresenter(_map,_stages,_c.RunModel,_c.RunService,_c.MonsterRepository,view,_service);
            presenter.Initialize();
            string lastRegion = _map.ShownRegionId.CurrentValue;
            _stages.ShowPreviousRegion();
            _stages.Select("stage_1_3");
            view.Depart.onClick.Invoke();
            Assert.AreEqual(RunPhase.Squad, _c.RunModel.Phase.CurrentValue);
            _service.BackToMap();
            Assert.AreEqual("stage_1_3",_map.Selected.CurrentValue);
            Assert.AreNotEqual(lastRegion,_map.ShownRegionId.CurrentValue);
            Assert.Zero(_c.RunModel.RunCount.CurrentValue);
            _c.RunService.ReturnToLobby();
            _c.RunService.OpenStageMap();
            Assert.AreEqual(lastRegion,_map.ShownRegionId.CurrentValue);
        }

        [Test]
        public void SaveFailedKeepsDraftAndReloadReplacesIt()
        {
            SelectPair();
            _service.BackToMap();
            Open();
            _service.Toggle("lena");
            _files.FailReplace = true;
            ShopTestSetup.ExpectWriteFailure();
            _service.Depart();
            Assert.AreEqual(RunPhase.Squad,_c.RunModel.Phase.CurrentValue);
            Assert.AreEqual(("저장하지 못했습니다",3),(_model.Message,_model.Selected.CurrentValue.Count));
            _files.FailReplace = false;
            _files.FailRead = true;
            ShopTestSetup.ExpectReadFailure();
            _c.ProgressService.Load();
            _files.FailRead = false;
            _model.Bags.RemoveItem(_model.Bags.GetBag(0)[0]);
            _service.Depart();
            Assert.AreEqual(("저장을 다시 읽었습니다",2),(_model.Message,_model.Selected.CurrentValue.Count));
            Assert.AreEqual(1,_model.Bags.GetBag(0).Count);
            _service.Depart();
            Assert.AreEqual(RunPhase.Battle,_c.RunModel.Phase.CurrentValue);
            Assert.AreEqual(1,_c.Progress.Hero("bruno").items.Count);
        }

        [Test]
        public void DifferentStageSavedBeforeReload()
        {
            _c.ProgressService.ReplaceClearedStages(new[]{"stage_1_1"});
            _stages.Refresh();
            _stages.Select("stage_1_2");
            SelectPair();
            _service.Depart();
            Assert.AreEqual(1,_reload.Calls);
            var next = new TestRunContext(files:_files,saveDirectory:"squad",stage:new StageRepository(_c.ResourceService).Get("stage_1_2"));
            new StageDepartStarter(next.RunService,new RunSettingsModel(next.RunRules)).Start();
            CollectionAssert.AreEqual(new[]{"bruno","bolt"}, next.PartyModel.MemberList.Select(m => m.CharacterId));
        }

        [Test]
        public void BenchedItemPickPreviewApplyWithoutWrite()
        {
            var view = ZoneMapPresenterTests.SceneView<UI_SquadView>();
            var prep = view.GetComponentInParent<Canvas>(true).GetComponentInChildren<UI_PrepView>(true);
            var preview = new BagPreviewService(_c.BagModel,_c.BagService,_c.PartyModel,_c.ItemRepository,_c.CharacterRepository,
                _c.CombatRulesRepository,_c.GradeRepository,_c.BagRulesRepository);
            using var bags = new BagPresenter(_c.BagModel,_c.BagService,preview,_c.RunModel,_c.PartyModel,_c.ItemRepository,
                _c.GradeRepository,_c.CharacterRepository,_c.CombatRulesRepository,_c.EquipmentStatService,_c.BagRulesRepository,
                prep,new SpriteAtlasService(_c.ResourceService));
            using var presenter = new SquadPresenter(_model,_service,view,new StageRepository(_c.ResourceService),_c.CharacterRepository,
                _c.MonsterRepository,_c.Progress,bags,_c.BagService);
            presenter.Initialize();
            bags.Initialize();
            _c.ProgressService.ReplaceClearedStages(new[]{"stage_1_1"});
            _stages.Refresh();
            _stages.Select("stage_1_2");
            var saved = _c.Progress.Snapshot();
            var mira = saved.heroes.Single(h => h.characterId == "mira");
            mira.items.Add(new SavedItem { uid = saved.nextUid++, itemId = "spellbook", x = 2, y = 0 });
            Assert.AreEqual(SaveResult.Saved, _c.ProgressService.Commit(saved));
            int writes = _files.Writes;
            Open();
            Assert.AreEqual("1-2",view.StageLabel);
            Assert.AreEqual("적 " + string.Join("·",_c.MonsterRepository.NamesInZones(_stages.Selected.Stage.zones)),view.EnemiesText);
            Assert.Zero(_c.RunModel.RunCount.CurrentValue);
            Assert.Zero(_reload.Calls);
            Assert.Zero(_c.CombatModel.MemberStateList.Count);
            for (int i = 0; i < view.Cards.Count; i++)
            {
                var hero = _c.CharacterRepository.CharacterDataList[i];
                string label = view.Cards[i].GetComponentInChildren<Text>(true).text;
                StringAssert.Contains("✓ " + hero.Name, label);
                StringAssert.Contains("Lv " + _c.Progress.Hero(hero.Id).level, label);
                StringAssert.Contains(hero.SquadRole, label);
            }
            view.Cards[2].Button.onClick.Invoke();
            Assert.IsTrue(view.IsBenched(2));
            var item = _model.Bags.GetBag(2).Single(b => b.ItemId == "spellbook");
            bags.OnItemPressed(item.Uid);
            Assert.AreEqual(item.Uid,bags.PickedUid);
            Assert.IsTrue(view.Info.GetComponentsInChildren<Text>(true).Any(t => t.text.Contains(_c.ItemRepository.Get(item.ItemId).Name)));
            Assert.IsTrue(view.Info.GetComponentsInChildren<Text>(true).Any(t => t.text.Contains("상태: ")));
            var occupied = _model.Bags.GetBag(0)[0];
            Assert.IsFalse(_c.BagService.TryDrop(_model.Bags,item.Uid,0,occupied.X,occupied.Y,0,out var reason));
            Assert.AreEqual(BagFailReason.Overlap,reason);
            Assert.IsTrue(BagRules.FindFirstPlace(_model.Bags.GetBag(0),item.Uid,_c.ItemRepository.Get(item.ItemId).Shape,
                _c.ItemRepository,_c.BagRulesRepository.Rules,out var place,allowRotation:false));
            var target = BagTarget.Cell(0,place.x,place.y);
            bags.OnTargetTapped(target);
            Assert.AreEqual("U9_cell_droppable", ((Image)view.Bags[0].GetCellGraphic(place.y * 4 + place.x)).sprite.name);
            Assert.IsTrue(view.Info.GetComponentsInChildren<Text>(true).Any(t => t.text.Contains("발동") || t.text.Contains("[개선]")));
            bags.OnTargetTapped(target);
            Assert.IsFalse(_model.Bags.GetBag(2).Any(b => b.Uid == item.Uid));
            Assert.IsTrue(_model.Bags.GetBag(0).Any(i => i.Uid == item.Uid));
            Assert.Zero(_c.PartyModel.MemberList.Count);
            Assert.Zero(_c.BagModel.MemberCount);
            Assert.AreEqual(writes,_files.Writes);
            _service.BackToMap();
            Assert.AreEqual(writes+1,_files.Writes);
            _c.ProgressService.Load();
            Assert.IsTrue(_c.Progress.Hero("bruno").items.Any(i => i.uid == item.Uid && i.x == place.x && i.y == place.y));
            Assert.IsFalse(_c.Progress.LastSquadIds.Contains("mira"));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void TwoHeroRunAndBenchedPurchasePersist()
        {
            var saved = _c.Progress.Snapshot();
            saved.soulStones = 5000;
            saved.heroes.Single(h => h.characterId == "mira").items.Single().exp = _c.GradeRepository.Get(0).ExpToNext - 1;
            _c.Progress.Adopt(saved);
            SelectPair();
            _service.Depart();
            CollectionAssert.AreEqual(new[]{"bruno","bolt"},_c.PartyModel.MemberList.Select(m => m.CharacterId));
            Assert.AreEqual(2,_c.PartyService.AliveCount);
            Assert.AreEqual(2,_c.BagModel.MemberCount);
            Assert.AreEqual(_c.Progress.Hero("bolt").items[0].uid,_c.BagModel.GetBag(1)[0].Uid);
            var settled = _c.ProgressService.SettleRun(_c.BagModel,_c.PartyModel.MemberList,true,3,0,10,out _,out _, new(),"stage_1_1",100);
            foreach (var hero in settled.heroes)
                Assert.AreEqual(_c.Progress.LastSquadIds.Contains(hero.characterId),hero.exp>0 || hero.level>1);
            _c.ProgressService.Commit(settled);
            _c.RunModel.SetOutcome(RunOutcome.Win);
            _c.RunModel.SetPhase(RunPhase.Result);
            _c.RunService.OpenShop();
            var shopView = ZoneMapPresenterTests.SceneView<UI_ShopView>();
            using var shopPresenter = new ShopPresenter(_c.Shop,_c.ShopService,_c.RunModel,_c.RunService,_c.Progress,
                _c.PartyModel,_c.BagModel,_c.CharacterRepository,_c.ItemRepository,_c.GradeRepository,
                new SpriteAtlasService(_c.ResourceService),shopView, _c.CombatRulesRepository);
            shopPresenter.Initialize();
            Assert.AreEqual(2,shopView.Tabs.Count(tab => tab.gameObject.activeSelf));
            CollectionAssert.AreEqual(_c.PartyModel.MemberList.Select(m => _c.CharacterRepository.Get(m.CharacterId).Role),
                _c.Shop.Slots.Take(2).Select(s => _c.ItemRepository.Get(s.ItemId).Role));
            var bench = _c.Progress.Hero("mira").items.Single();
            int slot = -1;
            for (int seed = 1; seed <= 100 && slot < 0; seed++)
            {
                _c.RunModel.SetRunSeed(seed);
                _c.ShopService.Open();
                slot = _c.Shop.Slots.FindIndex(s => s.ItemId == bench.itemId);
            }
            Assert.GreaterOrEqual(slot, 0, "미라의 아이템 종류가 진열되어야 한다");
            var offer = _c.Shop.Slots[slot];
            Assert.AreEqual(ShopResult.LevelUp,_c.ShopService.TryBuy(slot));
            Assert.IsTrue(offer.Sold);
            _c.ProgressService.Load();
            Assert.AreEqual(1,_c.Progress.Snapshot().heroes.SelectMany(h => h.items).Count(i => i.itemId == bench.itemId));
            Assert.Greater(_c.Progress.Hero("mira").items.Single().grade,bench.grade);
            StringAssert.Contains("미라",_c.Shop.LevelUpText);
            var next = _c.Progress.Snapshot();
            next.heroes.Single(h => h.characterId == "mira").items[0].grade = _c.GradeRepository.LastGrade;
            _c.Progress.Adopt(next);
            for (int seed = 1; seed <= 16; seed++)
            {
                _c.RunModel.SetRunSeed(seed);
                _c.ShopService.Open();
                Assert.IsFalse(_c.Shop.Slots.Any(s => s.ItemId == bench.itemId));
            }
        }
    }
}
