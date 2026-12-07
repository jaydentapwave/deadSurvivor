using System;
using VContainer.Unity;

public sealed class ZoneHudPresenter : ILateTickable
{
    private readonly UI_ZoneHudView _view;
    private readonly ZoneTravelModel _travel;
    private readonly StageData _stage;

    public ZoneHudPresenter(UI_ZoneHudView view, ZoneTravelModel travel, StageData stage)
    {
        _view = view;
        _travel = travel;
        _stage = stage;
    }


    public void LateTick()
    {
        var zone = _travel.CurrentZone.CurrentValue;
        if (zone == null) return;
        _view.UpdateUI($"{_stage.label} · 구역 {zone.order}/{_stage.zones.Length}");
    }
}
