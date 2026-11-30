#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;

public sealed partial class ProgressService
{
    public SaveResult ApplyMeasureProgress(string stageId)
    {
        var resources = new ResourceService();
        return ApplyMeasureProgress(new StageRepository(resources).Get(stageId),
            new RegionRepository(resources).RegionDataList);
    }

    public SaveResult ApplyMeasureProgress(StageData stage, IReadOnlyList<RegionData> regions)
    {
        var preceding = regions.OrderBy(r => r.order).SelectMany(r => r.stages).ToList();
        var index = preceding.IndexOf(stage.id);
        if (index < 0) throw new System.ArgumentException("지역에 없는 스테이지", nameof(stage));
        var next = _model.Snapshot();
        next.clearedStageIdList = preceding.GetRange(0, index);
        foreach (var character in _characters.CharacterDataList)
        {
            var hero = next.heroes.Single(h => h.characterId == character.Id);
            hero.level = stage.recommendedLevel;
            hero.exp = 0;
        }
        return Commit(next);
    }
}
#endif
