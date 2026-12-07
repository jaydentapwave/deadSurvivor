using System;
using System.Linq;
using R3;
using VContainer.Unity;

public sealed class SquadPresenter : IInitializable, IDisposable
{
    private readonly CompositeDisposable _subscriptions = new();
    private readonly SquadModel _model;
    private readonly SquadService _squad;
    private readonly UI_SquadView _view;
    private readonly StageRepository _stages;
    private readonly CharacterRepository _characters;
    private readonly MonsterRepository _monsters;
    private readonly ProgressModel _progress;
    private readonly BagPresenter _bags;
    private readonly BagService _bagService;

    public SquadPresenter(SquadModel model, SquadService squad, UI_SquadView view, StageRepository stages,
        CharacterRepository characters, MonsterRepository monsters, ProgressModel progress, BagPresenter bags, BagService bagService)
    {
        _model = model;
        _squad = squad;
        _view = view;
        _stages = stages;
        _characters = characters;
        _monsters = monsters;
        _progress = progress;
        _bags = bags;
        _bagService = bagService;
    }

    public void Initialize()
    {
        var order = _squad.Order;
        _bags.BindSquad(new BagContext(_model.Bags, i => order[i], i => _progress.Hero(order[i]).level, i => true,
            i => _model.Bags.GetBag(i).Select(item => item.ItemId).ToArray(), _view.Bags, _view.Info, _view.Cancel,
            (int uid, int rotation, BagTarget target, out BagFailReason reason) =>
                _bagService.TryApply(_model.Bags, uid, rotation, target, out reason)));
        for (int i = 0; i < order.Count; i++)
        {
            string id = order[i];
            _view.Cards[i].Button.OnClickAsObservable().Subscribe(_ => _squad.Toggle(id)).AddTo(_subscriptions);
        }
        _view.Depart.OnClickAsObservable().Subscribe(_ => _squad.Depart()).AddTo(_subscriptions);
        _view.Back.OnClickAsObservable().Subscribe(_ => _squad.BackToMap()).AddTo(_subscriptions);
        _model.Selected.Where(_ => _model.StageId != null).Subscribe(selected =>
        {
            var stage = _stages.Get(_model.StageId);
            _view.UpdateUI(stage, string.Join("·", _monsters.NamesInZones(stage.zones)), _characters.CharacterDataList,
                order.Select(id => _progress.Hero(id).level).ToArray(), selected, _model.Message, _squad.CanDepart);
        }).AddTo(_subscriptions);
    }
    public void Dispose() => _subscriptions.Dispose();
}
