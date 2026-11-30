using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public class ZoneMapPresenterTests
{
    internal static T SceneView<T>() where T : Component
    {
        var scene = EditorSceneManager.OpenScene("Assets/Game/01.Scene/Main.unity");
        return scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<T>(true)).Single();
    }

    [Test]
    public void MapCellsPreviewRewardPartyAndDepartureReflectSelection()
    {
        var c = new TestRunContext(stage: new StageRepository(new ResourceService()).Get("stage_1_1_trial"));
        c.RunService.StartRun(1, 1);
        c.PartyModel.MemberList[2].Hp = 0;
        var view = SceneView<UI_ZoneMapView>();
        view.gameObject.SetActive(true);
        using var presenter = new ZoneMapPresenter(c.Map, c.MapModel, c.TravelModel, c.RunModel, c.RunService, c.Stage,
            c.MonsterRepository, c.CharacterRepository, c.PartyModel, view);
        presenter.Initialize();
        c.Map.MarkCleared(c.Stage.zones[0]);
        c.Map.MarkCleared(c.Stage.zones[1]);
        c.RunModel.SetPhase(RunPhase.Map);
        Assert.AreEqual(5, view.Cells.Count(cell => cell.gameObject.activeSelf));
        Assert.IsTrue(view.Cells[0].Checked);
        Assert.AreEqual(4, view.HpLineCount);
        var lines = view.GetComponentsInChildren<Text>().Select(t => t.text).ToArray();
        CollectionAssert.Contains(lines, "구역\n✓ 클리어 · 지금");
        CollectionAssert.Contains(lines, "구역\n열림");
        CollectionAssert.Contains(lines, "막다른 구역\n정예 + 보물\n열림");
        CollectionAssert.Contains(lines, "☠ 보스\n잠김");
        Assert.IsTrue(lines.Any(t => t.Contains("쓰러짐")));
        Assert.IsTrue(lines.Any(t => t.Contains("슬라임") && t.Contains("웨이브 1") &&
            t.Contains("영혼석 +30") && t.Contains("상점 진열 +1")));
        Assert.IsTrue(view.DepartButton.interactable);
        c.Map.Select("z4");
        Assert.IsFalse(view.DepartButton.interactable);
    }
}

public class ResultPresenterTests
{
    [TestCase(RunOutcome.Win, false, "승리")]
    [TestCase(RunOutcome.Lose, false, "패배")]
    [TestCase(RunOutcome.Lose, true, "패배 — 포기")]
    public void ResultDisplaysFinalValues(RunOutcome outcome, bool abandoned, string title)
    {
        var c = new TestRunContext();
        var view = ZoneMapPresenterTests.SceneView<UI_ResultView>();
        using var presenter = new ResultPresenter(c.RunModel, c.RunService, c.Stage, view, c.CharacterRepository);
        presenter.Initialize();
        c.RunModel.SetOutcome(outcome);
        c.RunModel.SetIsAbandoned(abandoned);
        c.RunModel.SetKills(15);
        c.RunModel.SetClearedZoneCount(2);
        c.RunModel.SetTotalBattleSeconds(65.9f);
        c.RunModel.SetPhase(RunPhase.Result);
        Assert.AreEqual(title, view.Title);
        Assert.AreEqual("깬 구역 2/5", view.ClearedZonesText);
        var lines = view.GetComponentsInChildren<Text>(true).Select(t => t.text);
        foreach (var expected in new[] { "처치 15", "전투 시간 1:05", "영혼석 +0", "경험치 +0", outcome == RunOutcome.Win ? "상점으로" : "지도로" })
        {
            Assert.Contains(expected, lines.ToArray());
        }
    }

    [TestCase(1, false)]
    [TestCase(120, true)]
    public void SettlementShowsActualGainsAndOnlyNamesHeroesWhoLeveled(int kills, bool levelUp)
    {
        var c = new TestRunContext(files: new F15.ShopTestFiles());
        var view = ZoneMapPresenterTests.SceneView<UI_ResultView>();
        using var presenter = new ResultPresenter(c.RunModel, c.RunService, c.Stage, view, c.CharacterRepository);
        presenter.Initialize();
        c.RunService.StartRun(17, 1);
        c.RunModel.AddReward(7, 0);
        c.RunModel.SetKills(kills);
        F15.ShopTestSetup.Abandon(c);

        Assert.AreEqual("영혼석 +3", view.SoulText);
        var labels = view.GetComponentsInChildren<Text>(true);
        Assert.IsTrue(labels.Any(label => label.text == $"경험치 +{kills / 2}"));
        var levelLine = labels.Single(label => label.name == "LevelUp");
        Assert.AreEqual(levelUp, levelLine.gameObject.activeSelf);
        if (levelUp)
        {
            StringAssert.StartsWith("레벨 업 ", levelLine.text);
            foreach (var hero in c.CharacterRepository.CharacterDataList)
            {
                StringAssert.Contains(hero.Name, levelLine.text);
            }
        }
    }
}

public class BattleHudPresenterTests
{
    [Test]
    public void WaveRemainingAndPausedControls()
    {
        var view = ZoneMapPresenterTests.SceneView<UI_BattleHudView>();
        view.UpdateUI(2, 3, 7, 5, 1, true);
        Assert.AreEqual("남은 적 5", view.EnemiesText);
        Assert.AreEqual("웨이브 2/3", view.transform.Find("TopBar/Wave").GetComponent<Text>().text);
        Assert.IsTrue(view.AbandonButton.gameObject.activeSelf);
        view.UpdateUI(2, 3, 8, 4, 1, false);
        Assert.IsFalse(view.AbandonButton.gameObject.activeSelf);
    }
}
