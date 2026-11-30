using System;
using System.Collections.Generic;
using R3;

public sealed class StageMapSlot
{
    public string Id;
    public RegionData Region;
    public StageData Stage;
    public string Label;
    public StageMapSlotState State;
    public bool IsReady => Stage != null;
    public bool IsBoss => Id == Region.bossStage;
    public bool CanDepart => IsReady && State != StageMapSlotState.Locked;
}

public sealed class StageMapModel : IDisposable
{
    private readonly ReactiveProperty<string> _selected = new(null);
    public IReadOnlyList<StageMapSlot> Slots { get; internal set; } = Array.Empty<StageMapSlot>();
    public ReadOnlyReactiveProperty<string> Selected => _selected;
    internal string ReturnStageId { get; set; }
    internal void Select(string id) => _selected.Value = id;
    private readonly ReactiveProperty<string> _shownRegionId = new(null);
    public ReadOnlyReactiveProperty<string> ShownRegionId => _shownRegionId;
    public int RevealedRegionCount { get; internal set; }
    internal void Show(string id) => _shownRegionId.Value = id;

    public void Dispose()
    {
        _selected.Dispose();
        _shownRegionId.Dispose();
    }
}
