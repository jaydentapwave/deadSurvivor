using System;
using System.Collections.Generic;
using R3;
using UnityEngine;
using VContainer.Unity;

// 정비 화면(V3): 정비로 바뀌면 완료 웨이브와 원정대 자리를 채우고, 다음 웨이브 버튼으로 다음 웨이브를 연다
public class PrepPresenter : IInitializable, IDisposable
{
    private readonly RunModel _runModel;
    private readonly RunService _runService;
    private readonly PartyModel _partyModel;
    private readonly CharacterRepository _characterRepository;
    private readonly UI_PrepView _prepView;
    private readonly BagModel _bags;
    private readonly ItemRepository _items;
    private readonly CompositeDisposable _disposables = new();
    private readonly List<string> _memberLineList = new();
    private readonly List<float> _memberHpRatioList = new();

    public PrepPresenter(RunModel runModel, RunService runService, PartyModel partyModel, CombatModel combatModel,
        CharacterRepository characterRepository, UI_PrepView prepView, BagModel bags, ItemRepository items)
    {
        _runModel = runModel;
        _runService = runService;
        _partyModel = partyModel;
        _characterRepository = characterRepository;
        _prepView = prepView;
        _bags = bags;
        _items = items;
    }

    public void Initialize()
    {
        _runModel.Phase.Where(phase => phase == RunPhase.Prep).Subscribe(_ => OnPrepEntered()).AddTo(_disposables);
        _bags.Version.Where(_ => LabProfile.Free && _runModel.Phase.CurrentValue == RunPhase.Prep).Subscribe(_ => OnPrepEntered()).AddTo(_disposables);
        _prepView.BackToMapButton.OnClickAsObservable().Subscribe(_ => OnBackToMapClicked()).AddTo(_disposables);
    }

    public void Dispose() => _disposables.Dispose();

    public void OnBackToMapClicked() => _runService.ReturnToMap();


    private void OnPrepEntered()
    {
        _memberLineList.Clear();
        _memberHpRatioList.Clear();
        foreach (var member in _partyModel.MemberList)
        {
            var characterName = _characterRepository.Get(member.CharacterId).Name;
            if (LabProfile.Free) characterName += " · " + _items.AnchorText(_bags.GetBag(_memberLineList.Count));
            var hpLine = member.IsAlive ? $"HP {Mathf.CeilToInt(member.Hp)}/{Mathf.CeilToInt(member.MaxHp)}" : "쓰러짐";
            _memberLineList.Add($"{characterName}\n{hpLine}");
            _memberHpRatioList.Add(member.Hp / member.MaxHp);
        }

        _prepView.UpdateUI(_memberLineList, _memberHpRatioList);
    }
}
