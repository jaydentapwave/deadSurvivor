using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace F16
{
    public class StageMapMigrationTests
    {
        [Test]
        public void StoredAndRepeatedMigrationHaveOneCompleteMap()
        {
            var view = ZoneMapPresenterTests.SceneView<UI_StageMapView>();
            var canvas = view.GetComponentInParent<Canvas>(true);
            CheckCanvas(canvas);
            var clone = Object.Instantiate(canvas);
            try
            {
                var apply = Type.GetType("MainSceneStageMapMigration, Game.Editor", true).GetMethod("ApplyToCanvas");
                apply.Invoke(null, new object[] { clone });
                apply.Invoke(null, new object[] { clone });
                CheckCanvas(clone);
            }
            finally { Object.DestroyImmediate(clone.gameObject); }
        }

        private static void CheckCanvas(Canvas canvas)
        {
            var safe = canvas.transform.Find("SafeArea");
            foreach (string name in new[] {"LobbyView","BattleHudView","PrepView","ResultView","ShopView","StageMapView"})
                Assert.AreEqual(1, safe.Cast<Transform>().Count(t => t.name == name), name);
            var map = safe.GetComponentsInChildren<UI_StageMapView>(true).Single();
            Assert.AreEqual(10, map.Slots.Distinct().Count());
            Assert.AreEqual(10, map.GetComponentsInChildren<UI_StageMapSlotView>(true).Length);
            var row = map.transform.Cast<Transform>().Single(t => t.name.StartsWith("Region"));
            Assert.AreEqual("RegionRow", row.name);
            Assert.AreSame(map.RegionName, row.Find("Name").GetComponent<Text>());
            Assert.AreSame(map.PreviousRegion, row.Find("PreviousRegion").GetComponent<Button>());
            Assert.AreSame(map.NextRegion, row.Find("NextRegion").GetComponent<Button>());
            Assert.AreEqual("◀", map.PreviousRegion.GetComponentInChildren<Text>(true).text);
            Assert.AreEqual("▶", map.NextRegion.GetComponentInChildren<Text>(true).text);
            foreach (var component in map.Slots.Cast<MonoBehaviour>().Append(map))
            {
                var so = new SerializedObject(component);
                foreach (var field in component.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
                             .Where(f => f.IsDefined(typeof(SerializeField), false)))
                {
                    var property = so.FindProperty(field.Name);
                    if (property.isArray)
                    {
                        for (int i = 0; i < property.arraySize; i++) Assert.IsNotNull(property.GetArrayElementAtIndex(i).objectReferenceValue);
                    }
                    else Assert.IsNotNull(property.objectReferenceValue, field.Name);
                }
            }
            var lobby = safe.GetComponentInChildren<UI_LobbyView>(true);
            Assert.AreEqual("지도로", lobby.ToMapButton.GetComponentInChildren<Text>(true).text);
            var cards = lobby.GetComponentsInChildren<UI_CharacterCardView>(true);
            Assert.AreEqual(4, cards.Length);
            foreach (var card in cards)
            {
                var exp = card.GetComponentsInChildren<Text>(true).Single(t => t.name == "ExpText");
                Assert.AreSame(exp, new SerializedObject(card).FindProperty("expText").objectReferenceValue);
            }
        }
    }

    public class LobbyPresenterTests
    {
        [TestCase(1, 0)]
        [TestCase(2, 3)]
        [TestCase(-1, 0)]
        public void CardsReflectSavedPartyAndLevels(int level, int exp)
        {
            var c = new TestRunContext();
            if (level == -1) level = c.HeroLevels.maxLevel;
            var saved = c.Progress.Snapshot();
            foreach (var h in saved.heroes) { h.level = level; h.exp = exp; }
            c.Progress.Adopt(saved);
            var view = ZoneMapPresenterTests.SceneView<UI_LobbyView>();
            using var factory = new PlaceholderSpriteFactory();
            using var presenter = new LobbyPresenter(c.RunModel, c.HeroLevels, c.RunService, c.CharacterRepository, c.ItemRepository,
                factory, new SpriteAtlasService(c.ResourceService), view, c.Progress);
            presenter.Initialize();
            Assert.AreEqual("지도로", view.ToMapButton.GetComponentInChildren<Text>(true).text);
            var cards = view.GetComponentsInChildren<UI_CharacterCardView>(true);
            Assert.AreEqual(4, cards.Length);
            foreach (var pair in cards.Zip(c.CharacterRepository.CharacterDataList, (v, data) => (v, data)))
            {
                var (v, data) = pair;
                var stats = HeroStatMath.Resolve(data, level);
                string Value(string row) => v.transform.Find(row).GetComponent<Text>().text;
                Assert.AreEqual($"{data.Name} Lv {level}", v.NameText);
                Assert.AreEqual(data.Role, Value("Role"));
                Assert.AreEqual(stats.hp.ToString(), Value("Hp"));
                Assert.AreEqual($"×{stats.atk:0.0#}", Value("Atk"));
                Assert.AreEqual($"{Mathf.RoundToInt(stats.def * 100)}%", Value("Def"));
                Assert.AreEqual(c.ItemRepository.Get(data.StartItem).Name, Value("Item"));
                Assert.AreEqual(level == c.HeroLevels.maxLevel ? "경험치 MAX" : $"경험치 {exp}/{c.HeroLevels.expToNext[level-1]}", Value("ExpText"));
            }
        }
    }

    public class StageMapPresenterTests
    {
        [Test]
        public void LabelsAndVisibleControlsFollowSelectionAndClearHistory()
        {
            var c = new TestRunContext();
            var view = ZoneMapPresenterTests.SceneView<UI_StageMapView>();
            view.gameObject.SetActive(true);
            using var map = new StageMapModel();
            var service = new StageMapService(map, new RegionRepository(c.ResourceService), new StageRepository(c.ResourceService),
                c.Progress, c.Stage, c.RunService, new RunSettingsModel(c.RunRules), new StageMapServiceTests.Reloader());
            using var presenter = new StageMapPresenter(map, service, c.RunModel, c.RunService, c.MonsterRepository, view, null);
            presenter.Initialize();
            c.RunService.OpenStageMap();
            Assert.AreEqual("1-1 · 들판", view.transform.Find("Info/Heading").GetComponent<Text>().text);
            Assert.AreEqual("열림", view.StateText);
            Assert.AreEqual("출전", view.DepartText);
            Assert.AreEqual("적 " + string.Join("·", c.Stage.zones.SelectMany(z => z.waves).SelectMany(w => w.enemies)
                .Select(e => c.MonsterRepository.Get(e.monster).Name).Distinct()), view.transform.Find("Info/Enemies").GetComponent<Text>().text);
            Assert.AreEqual("추천 레벨 1", view.transform.Find("Info/Level").GetComponent<Text>().text);
            Assert.AreEqual("들판", view.RegionName.text);
            Assert.AreEqual(10, view.Slots.Count(slot => slot.isActiveAndEnabled));
            Assert.IsFalse(view.PreviousRegion.isActiveAndEnabled);
            Assert.IsFalse(view.NextRegion.isActiveAndEnabled);
            var boss = view.Slots[9].transform.Find("Boss").GetComponent<Text>();
            Assert.IsTrue(boss.isActiveAndEnabled);
            Assert.AreEqual("보스", boss.text);
            view.Slots[1].Button.onClick.Invoke();
            Assert.IsTrue(view.Slots[1].LockVisible);
            Assert.AreEqual("잠김 — 앞 스테이지를 깨면 열립니다", view.StateText);
            Assert.IsFalse(view.Depart.interactable);
            Assert.AreEqual("U3_button_disabled", view.Depart.image.overrideSprite.name);
            c.RunService.ReturnToLobby();
            var next = c.Progress.Snapshot();
            next.clearedStageIdList.Add(c.Stage.id);
            c.Progress.Adopt(next);
            c.RunService.OpenStageMap();
            Assert.IsTrue(view.Slots[0].Checked);
            Assert.AreEqual(view.Slots[1].StageId, map.Selected.CurrentValue);
            Assert.AreEqual("열림", view.StateText);
            Assert.AreEqual("출전", view.DepartText);
            Assert.IsTrue(view.Depart.interactable);
            Assert.AreEqual("U3_button_highlight", view.Depart.image.overrideSprite.name);
            view.Slots[1].Button.onClick.Invoke();
            Assert.IsFalse(view.Slots[1].LockVisible);
            Assert.IsFalse(view.Slots[1].ReadyLabelVisible);
            Assert.AreEqual("열림", view.StateText);
            Assert.IsTrue(view.transform.Find("Info/Level").gameObject.activeSelf);
            Assert.AreEqual("추천 레벨 2", view.transform.Find("Info/Level").GetComponent<Text>().text);
            Assert.IsTrue(view.Depart.interactable);
            c.RunService.ReturnToLobby();
            next.clearedStageIdList = new RegionRepository(c.ResourceService).Get(c.Stage.region).stages.ToList();
            c.Progress.Adopt(next);
            c.RunService.OpenStageMap();
            view.Slots[0].Button.onClick.Invoke();
            Assert.IsTrue(view.Slots[0].ReadyLabelVisible);
            Assert.AreEqual("준비 중", view.StateText);
            Assert.IsFalse(view.transform.Find("Info/Level").gameObject.activeSelf);
            Assert.IsFalse(view.transform.Find("Info/Enemies").gameObject.activeSelf);
            Assert.IsFalse(view.Depart.interactable);
            Assert.AreEqual("U3_button_disabled", view.Depart.image.overrideSprite.name);
        }

        [Test]
        public void RegionArrowsFollowRevealedRegions()
        {
            var c = new TestRunContext();
            var regions = new RegionRepository(c.ResourceService);
            var saved = c.Progress.Snapshot();
            saved.clearedStageIdList.AddRange(regions.RegionDataList[0].stages);
            c.Progress.Adopt(saved);
            var view = ZoneMapPresenterTests.SceneView<UI_StageMapView>();
            view.gameObject.SetActive(true);
            using var map = new StageMapModel();
            var service = new StageMapService(map, regions, new StageRepository(c.ResourceService), c.Progress,
                c.Stage, c.RunService, new RunSettingsModel(c.RunRules), new StageMapServiceTests.Reloader());
            using var presenter = new StageMapPresenter(map, service, c.RunModel, c.RunService, c.MonsterRepository, view, null);
            presenter.Initialize();
            c.RunService.OpenStageMap();
            Assert.AreEqual("숲길", view.RegionName.text);
            Assert.IsTrue(view.PreviousRegion.isActiveAndEnabled);
            Assert.IsFalse(view.NextRegion.isActiveAndEnabled);
            view.PreviousRegion.onClick.Invoke();
            Assert.AreEqual("들판", view.RegionName.text);
            Assert.IsFalse(view.PreviousRegion.isActiveAndEnabled);
            Assert.IsTrue(view.NextRegion.isActiveAndEnabled);
            view.NextRegion.onClick.Invoke();
            Assert.AreEqual("숲길", view.RegionName.text);
            view.UpdateUI(service.ShownSlots.Take(2).ToArray(), "숲길", true, false, service.Selected, "", "");
            Assert.AreEqual(2, view.Slots.Count(slot => slot.isActiveAndEnabled));
            Assert.IsTrue(view.Slots.Skip(2).All(slot => slot.StageId == null));
        }
    }

    public class PlayableProbeCheckTests
    {
        [Test]
        public void SetClearedStagesRequiresTempSave()
        {
            const string key = "Playable.SaveDir";
            string previous = SessionState.GetString(key, "");
            try
            {
                SessionState.EraseString(key);
                var error = Assert.Throws<InvalidOperationException>(() => PlayableProbe.SetClearedStagesForCheck("a"));
                Assert.AreEqual("판정용 임시 저장 폴더가 필요합니다", error.Message);
            }
            finally
            {
                SessionState.SetString(key, previous);
            }
        }
    }

    public class PlayableNavigationPlanTests
    {
        [TestCase(RunPhase.Result, RunOutcome.Win, false, "Result,Shop,StageMap")]
        [TestCase(RunPhase.Result, RunOutcome.Lose, false, "Result,StageMap")]
        [TestCase(RunPhase.Result, RunOutcome.Win, true, "Result,StageMap")]
        [TestCase(RunPhase.Shop, RunOutcome.Win, false, "Shop,StageMap")]
        [TestCase(RunPhase.StageMap, RunOutcome.None, false, "StageMap")]
        [TestCase(RunPhase.Squad, RunOutcome.None, false, "Squad,StageMap")]
        [TestCase(RunPhase.Lobby, RunOutcome.None, false, "")]
        public void ButtonSequence(RunPhase phase, RunOutcome outcome, bool recovered, string expected) =>
            Assert.AreEqual(expected, string.Join(",", PlayableNavigationPlan.ToLobby(phase, outcome, recovered)));

        [TestCase(RunPhase.Battle)]
        [TestCase(RunPhase.Map)]
        [TestCase(RunPhase.Prep)]
        public void ActiveRunHasNoPath(RunPhase phase) => Assert.Throws<InvalidOperationException>(() =>
            PlayableNavigationPlan.ToLobby(phase, RunOutcome.None, false));

        [TestCase(RunOutcome.Win)]
        [TestCase(RunOutcome.Lose)]
        public void ResultButtonsEndAtCamp(RunOutcome outcome)
        {
            var c = F15.ShopTestSetup.Open(new F15.ShopTestFiles());
            c.RunModel.SetOutcome(outcome);
            c.RunModel.SetPhase(RunPhase.Result);
            var result = ZoneMapPresenterTests.SceneView<UI_ResultView>();
            var canvas = result.GetComponentInParent<Canvas>(true);
            using var resultPresenter = new ResultPresenter(c.RunModel, c.RunService, c.Stage, result, c.CharacterRepository);
            using var shop = new ShopPresenter(c.Shop, c.ShopService, c.RunModel, c.RunService, c.Progress, c.PartyModel,
                c.BagModel, c.CharacterRepository, c.ItemRepository, c.GradeRepository, new SpriteAtlasService(c.ResourceService),
                canvas.GetComponentInChildren<UI_ShopView>(true), c.CombatRulesRepository);
            using var map = new StageMapPresenter(null, null, c.RunModel, c.RunService, c.MonsterRepository,
                canvas.GetComponentInChildren<UI_StageMapView>(true), null);
            foreach (var source in PlayableNavigationPlan.ToLobby(RunPhase.Result, outcome, false))
            {
                Assert.AreEqual(source, c.RunModel.Phase.CurrentValue);
                switch (source)
                {
                    case RunPhase.Result: resultPresenter.OnToLobbyClicked(); break;
                    case RunPhase.Shop: shop.OnToMapClicked(); break;
                    case RunPhase.StageMap: map.OnToLobbyClicked(); break;
                }
            }
            Assert.AreEqual(RunPhase.Lobby, c.RunModel.Phase.CurrentValue);
        }
    }
}
