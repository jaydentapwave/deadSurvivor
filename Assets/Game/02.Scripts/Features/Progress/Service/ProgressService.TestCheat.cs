#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;

public sealed partial class ProgressService
{
    private List<string> CheatClearedStages(IEnumerable<RegionData> regions, Func<string, bool> hasStage)
    {
        var prefix = TestCheatMath.ReachableClearedStages(regions, hasStage);
        if (prefix.Count == 0)
        {
            GameLogger.LogWarning("[ProgressService] 열 수 있는 스테이지가 없습니다.");
        }
        return prefix.Union(_model.ClearedStageIdList).ToList();
    }

    public SaveResult CheatOpenStageMap(IEnumerable<RegionData> regions, Func<string, bool> hasStage)
        => ReplaceClearedStages(CheatClearedStages(regions, hasStage));

    private void CheatSetLevels(SaveData next)
    {
        foreach (var hero in next.heroes)
        {
            hero.level = _levels.maxLevel;
            hero.exp = 0;
        }
    }

    private static void CheatGrant(SaveData next, int grant)
    {
        if (grant == 0)
        {
            GameLogger.LogWarning("[ProgressService] 지급할 영혼석이 없습니다. 상점 표를 확인하세요.");
        }
        next.soulStones = TestCheatMath.AddSoulStones(next.soulStones, grant, TestCheatMath.SoulStoneCheatCap);
    }

    public SaveResult CheatMaxHeroLevels()
    {
        var next = _model.Snapshot();
        CheatSetLevels(next);
        return Commit(next);
    }

    public SaveResult CheatAddSoulStones(int grant)
    {
        var next = _model.Snapshot();
        CheatGrant(next, grant);
        return Commit(next);
    }

    public SaveResult CheatUnlockAll(IEnumerable<RegionData> regions, Func<string, bool> hasStage, int grant)
    {
        var next = _model.Snapshot();
        next.clearedStageIdList = CheatClearedStages(regions, hasStage);
        CheatSetLevels(next);
        CheatGrant(next, grant);
        return Commit(next);
    }

    public SaveResult CheatResetProgress()
    {
        var warnings = new List<string>();
        var fresh = SaveRepairUtils.Restore(null, _characters, _items, _bags.Rules, _grades.LastGrade, _levels.maxLevel, warnings);
        foreach (var warning in warnings)
        {
            GameLogger.LogWarning("[ProgressService] " + warning);
        }
        return Commit(fresh);
    }
}
#endif
