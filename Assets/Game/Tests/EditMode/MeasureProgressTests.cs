#if UNITY_EDITOR
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

public class MeasureProgressTests
{
    [Test]
    public void ProgressPreservesInventoryAndCanBeReloaded()
    {
        var files = new F15.ShopTestFiles();
        var c = F15.ShopTestSetup.Open(files);
        var expected = c.Progress.Snapshot();
        var ids = new RegionRepository(c.ResourceService).Get(c.Stage.region).stages;
        expected.clearedStageIdList = ids.Take(4).ToList();
        Assert.AreEqual(4, expected.heroes.Count);
        foreach (var hero in expected.heroes)
        {
            hero.level = 5;
            hero.exp = 0;
        }
        for (int i = 0; i < 2; i++)
        {
            Assert.AreEqual(SaveResult.Saved, c.ProgressService.ApplyMeasureProgress(ids[4]));
            Assert.AreEqual(JsonUtility.ToJson(expected), JsonUtility.ToJson(c.Progress.Snapshot()));
        }
        var restored = new TestRunContext(files: files, saveDirectory: "test");
        Assert.AreEqual(JsonUtility.ToJson(expected), JsonUtility.ToJson(restored.Progress.Snapshot()));
    }

    [Test]
    public void PreviousRegionCanHaveThreeStages()
    {
        var c = F15.ShopTestSetup.Open(new F15.ShopTestFiles());
        var first = new RegionData { order = 1, stages = new[] { "a", "b", "c" } };
        var second = new RegionData { order = 2, stages = new[] { "d", "e", "f" } };
        c.ProgressService.ApplyMeasureProgress(new StageData { id = "d", recommendedLevel = 3 }, new[] { second, first });
        CollectionAssert.AreEqual(first.stages, c.Progress.ClearedStageIdList);
    }

    [Test]
    public void MeasureWithoutTemporarySaveOnlyWarns()
    {
        const string key = "Playable.SaveDir";
        var old = SessionState.GetString(key, "");
        try
        {
            SessionState.EraseString(key);
            LogAssert.Expect(LogType.Warning, "[PlayableProbe] 측정에는 판정용 임시 저장 폴더가 필요합니다");
            PlayableProbe.UseMeasureProgress("missing");
        }
        finally { SessionState.SetString(key, old); }
    }

    [Test]
    public void MeasurementEntryPointsAreEditorOnly()
    {
        var folder = Path.Combine(Application.dataPath, "Game/02.Scripts");
        foreach (var path in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories))
        {
            var source = File.ReadAllText(path).Trim();
            if (!source.Contains("UseMeasureProgress") && !source.Contains("ApplyMeasureProgress")) continue;
            Assert.That(source, Does.StartWith("#if UNITY_EDITOR"), path);
            Assert.That(source.IndexOf("#endif"), Is.EqualTo(source.Length - "#endif".Length), path);
        }
    }
}
#endif
