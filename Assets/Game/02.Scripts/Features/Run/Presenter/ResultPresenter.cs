using System;
using System.Linq;
using R3;
using VContainer.Unity;

// 결과와 정산을 보여 주고 상점이나 지도로 이동한다.
public class ResultPresenter : IInitializable, IDisposable
{
    private readonly RunModel _runModel;
    private readonly RunService _runService;
    private readonly CharacterRepository _characters;
    private readonly StageData _stage;
    private readonly SpriteAtlasService _sprites;
    private readonly UI_ResultView _resultView;
    private readonly CompositeDisposable _disposables = new();

    public ResultPresenter(RunModel runModel, RunService runService, StageData stage, UI_ResultView resultView, CharacterRepository characters,
        SpriteAtlasService sprites = null)
    {
        _runModel = runModel;
        _runService = runService;
        _characters = characters;
        _sprites = sprites;
        _stage = stage;
        _resultView = resultView;
    }

    public void Initialize()
    {
        _runModel.Phase.Where(phase => phase == RunPhase.Result).Subscribe(_ => OnResultEntered()).AddTo(_disposables);
        _resultView.RetryButton.OnClickAsObservable().Subscribe(_ => { _runService.RetrySettlement(); OnResultEntered(); }).AddTo(_disposables);
        _resultView.ToLobbyButton.OnClickAsObservable().Subscribe(_ => OnToLobbyClicked()).AddTo(_disposables);
    }

    public void Dispose() => _disposables.Dispose();

    public void OnToLobbyClicked()
    {
        if (!LabProfile.Free && _runModel.Outcome.CurrentValue == RunOutcome.Win && _runModel.SettlementResult == SaveResult.Saved)
            _runService.OpenShop();
        else _runService.OpenStageMap();
    }

    private void OnResultEntered()
    {
        var lab = _runService.Lab;
        _resultView.UpdateUI(_runModel.Outcome.CurrentValue, _runModel.IsAbandoned.CurrentValue, _runModel.ClearedZoneCount.CurrentValue,
            _stage.zones.Length, _runModel.Kills.CurrentValue, _runModel.TotalBattleSeconds.CurrentValue, _runModel.LastSoulGain, _runModel.LastExpGain,
            string.Join("·", _runModel.LeveledHeroes.Select(id => _characters.Get(id).Name)), _runModel.SettlementResult, lab);
        if (lab != null)
        {
            _resultView.ShowLabRecord(lab, _runService.DownedMembers, _runService.ChosenSkillNames,
                _runService.LabFailureReason, _sprites?.Forest);
        }
    }
}
