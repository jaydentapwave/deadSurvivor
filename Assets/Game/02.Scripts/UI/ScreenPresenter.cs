using System;
using R3;
using VContainer.Unity;

// 현재 단계의 화면 하나만 켠다.
public class ScreenPresenter : IInitializable, IDisposable
{
    private readonly RunModel _runModel;
    public System.Collections.Generic.IReadOnlyDictionary<RunPhase, UnityEngine.GameObject> ScreenRoots { get; }
    private readonly CompositeDisposable _disposables = new();

    public ScreenPresenter(RunModel runModel, UI_LobbyView lobbyView, UI_BattleHudView battleHudView, UI_PrepView prepView,
        UI_ResultView resultView, UI_ZoneMapView map, UI_ShopView shop, UI_StageMapView stageMap, UI_SquadView squad)
    {
        ScreenRoots = new System.Collections.Generic.SortedDictionary<RunPhase, UnityEngine.GameObject>
        {
            [RunPhase.Lobby] = lobbyView.gameObject, [RunPhase.Battle] = battleHudView.gameObject,
            [RunPhase.Map] = map.gameObject, [RunPhase.Prep] = prepView.gameObject, [RunPhase.Result] = resultView.gameObject,
            [RunPhase.Shop] = shop.gameObject, [RunPhase.StageMap] = stageMap.gameObject, [RunPhase.Squad] = squad.gameObject
        };
        _runModel = runModel;
    }

    public void Initialize()
    {
        foreach (var screen in ScreenRoots.Values) UiTypography.Apply(screen);
        FontNoticeUi.Attach(ScreenRoots[RunPhase.Lobby].transform);
        _runModel.Phase.Subscribe(OnPhaseChanged).AddTo(_disposables);
    }

    public void Dispose() => _disposables.Dispose();

    private void OnPhaseChanged(RunPhase phase)
    {
        foreach (var screen in ScreenRoots)
            screen.Value.SetActive(screen.Key == phase);
    }
}
