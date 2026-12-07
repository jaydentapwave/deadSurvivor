using System;
using R3;
using VContainer.Unity;

public sealed class StageMapPresenter : IInitializable, IDisposable
{
    private readonly SquadService _squad;
    private readonly StageMapModel _map;
    private readonly StageMapService _service;
    private readonly RunModel _run;
    private readonly RunService _flow;
    private readonly MonsterRepository _monsters;
    private readonly UI_StageMapView _view;
    private readonly CompositeDisposable _subscriptions = new();

    public StageMapPresenter(StageMapModel map, StageMapService service, RunModel run, RunService flow,
        MonsterRepository monsters, UI_StageMapView view, SquadService squad)
    {
        _squad = squad;
        _map = map;
        _service = service;
        _run = run;
        _flow = flow;
        _monsters = monsters;
        _view = view;
    }

    public void Initialize()
    {
        foreach (var slot in _view.Slots)
            slot.Button.OnClickAsObservable().Subscribe(_ => _service.Select(slot.StageId)).AddTo(_subscriptions);
        _view.PreviousRegion.OnClickAsObservable().Subscribe(_ => OnPreviousRegionClicked()).AddTo(_subscriptions);
        _view.NextRegion.OnClickAsObservable().Subscribe(_ => OnNextRegionClicked()).AddTo(_subscriptions);
        _view.Depart.OnClickAsObservable().Subscribe(_ => _squad.Open(_map.Selected.CurrentValue)).AddTo(_subscriptions);
        _view.Lobby.OnClickAsObservable().Subscribe(_ => OnToLobbyClicked()).AddTo(_subscriptions);
        _run.Phase.Where(p => p == RunPhase.StageMap).Subscribe(_ =>
        {
            _service.Refresh();
            Render();
        }).AddTo(_subscriptions);
        _map.ShownRegionId.Skip(1).Subscribe(_ => Render()).AddTo(_subscriptions);
        _map.Selected.Skip(1).Subscribe(_ => Render()).AddTo(_subscriptions);
    }

    public void OnToLobbyClicked() => _flow.ReturnToLobby();

    private void OnPreviousRegionClicked() => _service.ShowPreviousRegion();
    private void OnNextRegionClicked() => _service.ShowNextRegion();

    private void Render()
    {
        var slot = _service.Selected;
        string status = slot == null ? "" : slot.State == StageMapSlotState.Locked ? "잠김 — 앞 스테이지를 깨면 열립니다" :
            !slot.IsReady ? "준비 중" : slot.State == StageMapSlotState.Cleared ? "깸 ✓" : "열림";
        string enemies = slot?.Stage == null ? "" : string.Join("·", _monsters.NamesInZones(slot.Stage.zones));
        var shown = _service.ShownSlots;
        _view.UpdateUI(shown, shown.Count > 0 ? shown[0].Region.name : "", _service.CanShowPreviousRegion,
            _service.CanShowNextRegion, slot, status, enemies);
    }

    public void Dispose() => _subscriptions.Dispose();
}
