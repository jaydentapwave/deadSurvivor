#if UNITY_EDITOR
using System;
using System.Linq;
using R3;
using VContainer.Unity;

public sealed class TestCheatPresenter : IInitializable, IStartable, IDisposable
{
    private readonly ViewRulesData _viewRules;
    private readonly StageData _stage;
    private readonly RegionRepository _regions;
    private readonly StageRepository _stages;
    private readonly ShopRulesRepository _shops;
    private readonly ProgressService _progress;
    private readonly LobbyPresenter _lobby;
    private readonly UI_LobbyView _lobbyView;
    private UI_TestCheatView _view;
    private readonly UI_BattleHudView _hud;
    private readonly UI_ShopView _shopView;
    private readonly ShopModel _shop;
    private readonly ProgressModel _model;
    private readonly RunModel _run;
    private readonly RunService _flow;
    private readonly CompositeDisposable _subscriptions = new();
    private const int Grant = TestCheatMath.SoulStonePack;

    public TestCheatPresenter(RegionRepository regions, StageRepository stages, ShopRulesRepository shops,
        ProgressService progress, LobbyPresenter lobby, UI_LobbyView lobbyView,
        UI_BattleHudView hud, UI_ShopView shopView, ShopModel shop, ProgressModel model, RunModel run, RunService flow,
        ViewRulesData viewRules, StageData stage)
    {
        _viewRules = viewRules;
        _stage = stage;
        _regions = regions;
        _stages = stages;
        _shops = shops;
        _progress = progress;
        _lobby = lobby;
        _lobbyView = lobbyView;
        _hud = hud;
        _shopView = shopView;
        _shop = shop;
        _model = model;
        _run = run;
        _flow = flow;
    }

    public void Initialize()
    {
        var regions = _regions.RegionDataList;
        var tables = regions.SelectMany(r => r.stages).Where(_stages.Has)
            .Select(id => _stages.Get(id).shopTable).Where(id => !string.IsNullOrEmpty(id)).Distinct().Select(_shops.Get);
        int unlockGrant = TestCheatMath.SoulStoneGrant(tables);
        _view = UI_TestCheatView.Create(_lobbyView);
        _view.Toggle.onClick.AddListener(() => _view.UpdateUI(Grant, "", !_view.Panel.gameObject.activeSelf));
        _view.Close.onClick.AddListener(() => _view.UpdateUI(Grant, "", false));
        _view.Actions["OpenStageMap"].onClick.AddListener(() => Show(_progress.CheatOpenStageMap(regions, _stages.Has)));
        _view.Actions["MaxHeroLevels"].onClick.AddListener(() => Show(_progress.CheatMaxHeroLevels()));
        _view.Actions["AddSoulStones"].onClick.AddListener(() => OnGrant(RunPhase.Lobby));
        _view.Actions["UnlockAll"].onClick.AddListener(() => Show(_progress.CheatUnlockAll(regions, _stages.Has, unlockGrant)));
        _view.Actions["ResetProgress"].onClick.AddListener(() => Show(_progress.CheatResetProgress()));
        _view.UpdateUI(Grant, "", false);
        _view.CreateRunControls(_hud, _shopView);
        if (LabProfile.Free && _stage.id == "stage_1_1")
        {
            _view.CreateForestComparison(_hud);
            _view.ShowWeapons.onClick.AddListener(() => OnForestComparisonClicked(false));
            _view.EffectsOnly.onClick.AddListener(() => OnForestComparisonClicked(true));
            _view.ShowForestComparison(_viewRules.ForestEffectsOnly);
        }
        _view.ClearZone.onClick.AddListener(() => _flow.CheatClearZone());
        _view.BattleGrant.onClick.AddListener(() => OnGrant(RunPhase.Battle));
        _view.ShopGrant.onClick.AddListener(() => OnGrant(RunPhase.Shop));
        _run.IsPaused.Subscribe(paused => _view.ShowPauseTools(paused, _model.SoulStones.CurrentValue))
            .AddTo(_subscriptions);
        _model.SoulStones.Subscribe(_view.ShowShopBalance).AddTo(_subscriptions);
    }

    public void Start()
    {
        // 상점 Presenter가 배치를 마친 뒤에 잔액 표시 영역을 맞춘다.
        _run.Phase.Where(p => p == RunPhase.Shop).Subscribe(_ => _view.AlignShopGrant())
            .AddTo(_subscriptions);
    }

    public void Dispose() => _subscriptions.Dispose();

    private void OnForestComparisonClicked(bool effectsOnly)
    {
        _viewRules.ForestEffectsOnly = effectsOnly;
        _view.ShowForestComparison(effectsOnly);
    }

    private void OnGrant(RunPhase phase)
    {
        if (phase != _run.Phase.CurrentValue || (phase == RunPhase.Battle && !_run.IsPaused.CurrentValue) ||
            _flow.LabWriteFailed || _run.PendingSettlement != null)
        {
            return;
        }

        int before = _model.SoulStones.CurrentValue;
        bool saved = before >= TestCheatMath.SoulStoneCheatCap || _progress.CheatAddSoulStones(Grant) == SaveResult.Saved;
        int balance = _model.SoulStones.CurrentValue;
        string message = !saved ? "저장 실패" : balance == before ? "지급 상한 도달" : $"영혼석 +{balance - before:N0}";
        if (phase == RunPhase.Lobby)
        {
            _lobby.RefreshForCheat();
            _view.UpdateUI(Grant, message, true);
            return;
        }
        if (phase == RunPhase.Shop)
        {
            if (_shop.LastResult == ShopResult.NotEnoughSoulStones)
            {
                _shop.LastResult = null;
            }
            _shop.Changed();
            if (_progress.Lab == null)
            {
                _view.ShowShopGrant(balance, message);
                return;
            }
            _shopView.ShowHint(message, saved ? CaravanUi.Mint : CaravanUi.Coral);
            return;
        }
        _view.ShowBattleGrant(balance, message);
    }

    private void Show(SaveResult result)
    {
        if (result != SaveResult.Saved)
        {
            GameLogger.LogWarning($"[TestCheatPresenter] 저장 실패 ({result})");
        }
        _lobby.RefreshForCheat();
        _view.UpdateUI(Grant, result == SaveResult.Saved ? "저장됨" : "저장 실패", true);
    }
}
#endif
