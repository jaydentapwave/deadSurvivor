using System.Collections.Generic;
using System.Linq;

public sealed class SquadService
{
    private readonly SquadModel _model;
    private readonly StageMapService _map;
    private readonly StageMapModel _mapModel;
    private readonly RunModel _run;
    private readonly ProgressModel _progress;
    private readonly ProgressService _save;
    private readonly RunRulesData _rules;
    public IReadOnlyList<string> Order { get; }
    public bool CanDepart => SquadRules.CanDepart(_model.Selected.CurrentValue.Count, _rules.SquadMinSize,
        System.Math.Min(Order.Count, _rules.SquadMaxSize));

    public SquadService(SquadModel model, StageMapModel mapModel, StageMapService map, RunModel run,
        ProgressModel progress, ProgressService save, RunRulesData rules, CharacterRepository characters)
    {
        _model = model;
        _mapModel = mapModel;
        _map = map;
        _run = run;
        _progress = progress;
        _save = save;
        _rules = rules;
        Order = characters.CharacterDataList.Select(c => c.Id).ToArray();
    }

    public void Open(string stageId)
    {
        if (_run.Phase.CurrentValue != RunPhase.StageMap || !_map.CanDepart || _map.Selected.Id != stageId)
        {
            GameLogger.LogWarning($"[SquadService] 편성을 열 수 없습니다 (화면 {_run.Phase.CurrentValue}, 스테이지 {stageId})");
            return;
        }
        _model.StageId = stageId;
        Restore("");
        _run.SetPhase(RunPhase.Squad);
    }

    private void Restore(string message)
    {
        _model.Bags.Reset(Order.Count, _progress.NextUid);
        for (int i = 0; i < Order.Count; i++)
            foreach (var item in _progress.Hero(Order[i]).items)
                _model.Bags.AddToBag(i, item.ToBagItem());
        _model.Update(_progress.LastSquadIds.ToArray(), message);
        _model.Bags.IncrementVersion();
    }

    public void Toggle(string id)
    {
        var selected = _model.Selected.CurrentValue.ToList();
        string message = SquadRules.Toggle(selected, Order, id, _rules.SquadMinSize, _rules.SquadMaxSize);
        _model.Update(selected, message);
    }

    public void BackToMap() => Leave(false);
    public void Depart() => Leave(true);

    private void Leave(bool depart)
    {
        if (_run.Phase.CurrentValue != RunPhase.Squad || depart && !CanDepart)
        {
            GameLogger.LogWarning($"[SquadService] 편성을 나갈 수 없습니다 (화면 {_run.Phase.CurrentValue}, 출전 요청 {depart})");
            return;
        }
        var selected = _model.Selected.CurrentValue;
        var result = _save.Commit(_save.SetSquad(_model.Bags, Order, selected));
        if (result == SaveResult.ReloadedExisting) Restore("저장을 다시 읽었습니다");
        else if (result != SaveResult.Saved) _model.Update(selected.ToArray(), "저장하지 못했습니다");
        else if (depart) _map.Depart();
        else
        {
            _mapModel.ReturnStageId = _model.StageId;
            _run.SetPhase(RunPhase.StageMap);
        }
        if (_run.Phase.CurrentValue != RunPhase.Squad) _model.Bags.Reset(0);
    }
}
