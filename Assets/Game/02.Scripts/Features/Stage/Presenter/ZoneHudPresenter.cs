using System;
using VContainer.Unity;

public sealed class ZoneHudPresenter : IInitializable, ILateTickable, IDisposable
{
    private readonly UI_ZoneHudView _view;
    private readonly ZoneTravelModel _travel;
    private readonly ZoneTravelService _service;
    private readonly StageData _stage;
    private readonly RunModel _run;

    public ZoneHudPresenter(UI_ZoneHudView view, ZoneTravelModel travel, ZoneTravelService service, StageData stage, RunModel run)
    {
        _view = view;
        _travel = travel;
        _service = service;
        _stage = stage;
        _run = run;
    }

    public void Initialize() => _view.NextButton.onClick.AddListener(PressNext);
    public void Dispose() => _view.NextButton.onClick.RemoveListener(PressNext);
    private void PressNext() => _service.TryBeginTravel(_travel.CurrentZone.CurrentValue.links[0]);

    public void LateTick()
    {
        var zone = _travel.CurrentZone.CurrentValue;
        if (zone == null) return;
        _view.UpdateUI($"{_stage.label} · 구역 {zone.order}/{_stage.zones.Length}",
            _run.Phase.CurrentValue == RunPhase.Battle && !_travel.IsTraveling && zone.links.Length > 0);
    }
}
