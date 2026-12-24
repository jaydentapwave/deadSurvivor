using System;
using R3;
using VContainer.Unity;

// 현재 단계의 화면 하나만 켠다.
public class ScreenPresenter : IInitializable, IDisposable
{
    private readonly RunModel _runModel;
    private readonly RunService _run;
    private readonly BagModel _bags;
    private readonly ShopModel _shop;
    private readonly UI_PrepView _prepView;
    private readonly UI_ShopView _shopView;
    private UI_InventoryClearView _dialog;
    public System.Collections.Generic.IReadOnlyDictionary<RunPhase, UnityEngine.GameObject> ScreenRoots { get; }
    private readonly CompositeDisposable _disposables = new();

    public ScreenPresenter(RunModel runModel, UI_LobbyView lobbyView, UI_BattleHudView battleHudView, UI_PrepView prepView,
        UI_ResultView resultView, UI_ZoneMapView map, UI_ShopView shop, UI_StageMapView stageMap, UI_SquadView squad,
        RunService run, BagModel bags, ShopModel shopModel)
    {
        ScreenRoots = new System.Collections.Generic.SortedDictionary<RunPhase, UnityEngine.GameObject>
        {
            [RunPhase.Lobby] = lobbyView.gameObject, [RunPhase.Battle] = battleHudView.gameObject,
            [RunPhase.Map] = map.gameObject, [RunPhase.Prep] = prepView.gameObject, [RunPhase.Result] = resultView.gameObject,
            [RunPhase.Shop] = shop.gameObject, [RunPhase.StageMap] = stageMap.gameObject, [RunPhase.Squad] = squad.gameObject
        };
        _runModel = runModel;
        _run = run;
        _bags = bags;
        _shop = shopModel;
        _shopView = shop;
        _prepView = prepView;
    }

    public void Initialize()
    {
        foreach (var screen in ScreenRoots.Values) UiTypography.Apply(screen);
        FontNoticeUi.Attach(ScreenRoots[RunPhase.Lobby].transform);
        _shopView.Bags[0].ClearRequested += AskClear;
        _prepView.BagViews[0].ClearRequested += AskClear;
        _runModel.Phase.Subscribe(OnPhaseChanged).AddTo(_disposables);
    }

    public void Dispose()
    {
        _shopView.Bags[0].ClearRequested -= AskClear;
        _prepView.BagViews[0].ClearRequested -= AskClear;
        _disposables.Dispose();
    }

    private void AskClear(UI_InventoryClearView dialog)
    {
        if (_bags.Waiting.Count == 0) return;
        var phase = _runModel.Phase.CurrentValue;
        int version = _bags.Version.CurrentValue;
        _dialog = dialog;
        dialog.Ask(_bags.Waiting.Count, () =>
        {
            if (!_run.ClearSharedInventory(phase, version)) return false;
            if (phase == RunPhase.Shop)
            {
                _shopView.ClearArrival();
                _shop.SelectedUid = _shop.SelectedSlot = -1;
                _shop.LastResult = null;
                _shop.Changed();
                _shopView.ShowHint("공용 인벤토리를 비웠습니다.", CaravanUi.Mint);
            }
            else _prepView.CancelButton.onClick.Invoke();
            return true;
        });
    }

    private void OnPhaseChanged(RunPhase phase)
    {
        _dialog?.Close();
        _dialog = null;
        foreach (var screen in ScreenRoots)
            screen.Value.SetActive(screen.Key == phase);
    }
}
