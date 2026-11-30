using System.Collections.Generic;
using System.Linq;

public sealed class StageMapService
{
    private readonly StageMapModel _map;
    private readonly RegionRepository _regions;
    private readonly StageRepository _stages;
    private readonly ProgressModel _progress;
    private readonly StageData _loaded;
    private readonly RunService _run;
    private readonly RunSettingsModel _settings;
    private readonly ISceneReloader _reloader;

    public StageMapService(StageMapModel map, RegionRepository regions, StageRepository stages, ProgressModel progress,
        StageData loaded, RunService run, RunSettingsModel settings, ISceneReloader reloader)
    {
        _map = map;
        _regions = regions;
        _stages = stages;
        _progress = progress;
        _loaded = loaded;
        _run = run;
        _settings = settings;
        _reloader = reloader;
    }

    public StageMapSlot Selected => _map.Slots.FirstOrDefault(s => s.Id == _map.Selected.CurrentValue);
    public bool CanDepart => Selected?.CanDepart == true;

    public void Refresh()
    {
        var slots = new List<StageMapSlot>();
        foreach (var region in _regions.RegionDataList)
        {
            for (int i = 0; i < region.stages.Length; i++)
            {
                string id = region.stages[i];
                var stage = _stages.Has(id) ? _stages.Get(id) : null;
                slots.Add(new StageMapSlot { Id = id, Region = region, Stage = stage,
                    Label = stage?.label ?? $"{region.order}-{i + 1}" });
            }
        }

        var ids = slots.Select(s => s.Id).ToArray();
        var cleared = new HashSet<string>(_progress.ClearedStageIdList);
        var unknown = cleared.Except(ids).ToArray();
        if (unknown.Length > 0)
            GameLogger.LogWarning($"[StageMapService] 지도에 없는 깬 스테이지: {string.Join(", ", unknown)}");
        var states = StageMapMath.ResolveStates(ids, cleared);
        for (int i = 0; i < slots.Count; i++)
            slots[i].State = states[i];
        _map.Slots = slots;
        _map.Select(StageMapMath.DefaultSelection(slots));
        if (_map.Selected.CurrentValue == null)
            GameLogger.LogWarning("[StageMapService] 출전 가능한 스테이지가 없습니다");
    }

    public void Select(string id)
    {
        if (_map.Slots.Any(slot => slot.Id == id))
            _map.Select(id);
    }

    public void Depart()
    {
        var slot = Selected;
        if (slot?.CanDepart != true)
        {
            GameLogger.LogWarning("[StageMapService] 출전할 수 없는 칸입니다");
            return;
        }
        if (StageDepartPlanner.Decide(slot.Id, _loaded.MapStageId) == StageDepartMode.InScene)
        {
            _run.StartRun(_settings.Seed, _settings.EnemyCountScale);
            return;
        }
        var previous = StageSelection.Request(slot.Id, true);
        if (!_reloader.TryReloadActiveScene())
            StageSelection.Restore(previous);
    }
}
