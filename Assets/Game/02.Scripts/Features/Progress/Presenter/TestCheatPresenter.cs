#if UNITY_EDITOR
using System.Linq;
using VContainer.Unity;

public sealed class TestCheatPresenter : IInitializable
{
    private readonly RegionRepository _regions;
    private readonly StageRepository _stages;
    private readonly ShopRulesRepository _shops;
    private readonly ProgressService _progress;
    private readonly LobbyPresenter _lobby;
    private readonly UI_LobbyView _lobbyView;
    private UI_TestCheatView _view;
    private int _grant;

    public TestCheatPresenter(RegionRepository regions, StageRepository stages, ShopRulesRepository shops,
        ProgressService progress, LobbyPresenter lobby, UI_LobbyView lobbyView)
    {
        _regions = regions;
        _stages = stages;
        _shops = shops;
        _progress = progress;
        _lobby = lobby;
        _lobbyView = lobbyView;
    }

    public void Initialize()
    {
        var regions = _regions.RegionDataList;
        var tables = regions.SelectMany(r => r.stages).Where(_stages.Has)
            .Select(id => _stages.Get(id).shopTable).Where(id => !string.IsNullOrEmpty(id)).Distinct().Select(_shops.Get);
        _grant = TestCheatMath.SoulStoneGrant(tables);
        _view = UI_TestCheatView.Create(_lobbyView);
        _view.Toggle.onClick.AddListener(() => _view.UpdateUI(_grant, "", !_view.Panel.gameObject.activeSelf));
        _view.Close.onClick.AddListener(() => _view.UpdateUI(_grant, "", false));
        _view.Actions["OpenStageMap"].onClick.AddListener(() => Show(_progress.CheatOpenStageMap(regions, _stages.Has)));
        _view.Actions["MaxHeroLevels"].onClick.AddListener(() => Show(_progress.CheatMaxHeroLevels()));
        _view.Actions["AddSoulStones"].onClick.AddListener(() => Show(_progress.CheatAddSoulStones(_grant)));
        _view.Actions["UnlockAll"].onClick.AddListener(() => Show(_progress.CheatUnlockAll(regions, _stages.Has, _grant)));
        _view.Actions["ResetProgress"].onClick.AddListener(() => Show(_progress.CheatResetProgress()));
        _view.UpdateUI(_grant, "", false);
    }

    private void Show(SaveResult result)
    {
        if (result != SaveResult.Saved)
        {
            GameLogger.LogWarning($"[TestCheatPresenter] 저장 실패 ({result})");
        }
        _lobby.RefreshForCheat();
        _view.UpdateUI(_grant, result == SaveResult.Saved ? "저장됨" : "저장 실패", true);
    }
}
#endif
