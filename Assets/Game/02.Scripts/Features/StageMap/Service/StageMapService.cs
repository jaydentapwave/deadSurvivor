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
    private IReadOnlyList<RegionData> _regionList;
    private int _shownIndex;
    public IReadOnlyList<StageMapSlot> ShownSlots { get; private set; } = System.Array.Empty<StageMapSlot>();
    public bool CanShowPreviousRegion => _shownIndex > 0;
    public bool CanShowNextRegion => _shownIndex + 1 < _map.RevealedRegionCount;
    public bool CanDepart => Selected?.CanDepart == true;

    public void Refresh()
    {
        var slots = new List<StageMapSlot>();
        var firstSlotIndices = new List<int>();
        _regionList = _regions.RegionDataList;
        foreach (var region in _regionList)
        {
            firstSlotIndices.Add(slots.Count);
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
        _map.RevealedRegionCount = StageMapMath.RevealedRegionCount(firstSlotIndices, states);
        ShowRegion(_map.RevealedRegionCount - 1);
        var returnId = _map.ReturnStageId;
        _map.ReturnStageId = null;
        if (returnId == null) return;
        for (int i = 0; i < _map.RevealedRegionCount; i++)
        {
            if (!_regionList[i].stages.Contains(returnId)) continue;
            ShowRegion(i);
            Select(returnId);
            break;
        }
    }

    public void ShowPreviousRegion() => Page(-1);
    public void ShowNextRegion() => Page(1);

    private void Page(int offset)
    {
        int index = _shownIndex + offset;
        if (index < 0 || index >= _map.RevealedRegionCount)
        {
            GameLogger.LogWarning("[StageMapService] 이동할 수 없는 지역입니다");
            return;
        }
        ShowRegion(index);
    }

    private void ShowRegion(int index)
    {
        _shownIndex = index;
        var region = index < 0 ? null : _regionList[index];
        ShownSlots = _map.Slots.Where(slot => slot.Region == region).ToArray();
        _map.Show(region?.id);
        _map.Select(StageMapMath.DefaultSelection(ShownSlots));
        if (_map.Selected.CurrentValue == null)
            GameLogger.LogWarning("[StageMapService] 출전 가능한 스테이지가 없습니다");
    }

    public void Select(string id)
    {
        if (!ShownSlots.Any(slot => slot.Id == id))
        {
            GameLogger.LogWarning($"[StageMapService] 보이는 지역에 없는 칸: {id}");
            return;
        }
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
