using System;
using System.Collections.Generic;
using R3;
using UnityEngine;
using VContainer.Unity;

// 야영지에서 저장된 대원 카드를 보여 주고 지도를 연다.
public class LobbyPresenter : IInitializable, IDisposable
{
    private readonly RunModel _runModel;
    private readonly HeroLevelData _levels;
    private readonly RunService _runService;
    private readonly CharacterRepository _characterRepository;
    private readonly ItemRepository _itemRepository;
    private readonly PlaceholderSpriteFactory _placeholderSpriteFactory;
    private readonly SpriteAtlasService _spriteAtlasService;
    private readonly UI_LobbyView _lobbyView;
    private readonly CompositeDisposable _disposables = new();

    private readonly ProgressModel _progress;

    public int CardCount { get; private set; }
    public bool CanDepart => _runModel.Phase.CurrentValue == RunPhase.Lobby && CardCount > 0 && _lobbyView.IsDepartInteractable;

    public LobbyPresenter(RunModel runModel, HeroLevelData levels, RunService runService,
        CharacterRepository characterRepository, ItemRepository itemRepository,
        PlaceholderSpriteFactory placeholderSpriteFactory, SpriteAtlasService spriteAtlasService, UI_LobbyView lobbyView, ProgressModel progress)
    {
        _runModel = runModel;
        _levels = levels;
        _runService = runService;
        _characterRepository = characterRepository;
        _itemRepository = itemRepository;
        _placeholderSpriteFactory = placeholderSpriteFactory;
        _spriteAtlasService = spriteAtlasService;
        _progress = progress;
        _lobbyView = lobbyView;
    }

    public void Initialize()
    {
        _runModel.Phase.Where(phase => phase == RunPhase.Lobby).Subscribe(_ => Render()).AddTo(_disposables);
        _lobbyView.ToMapButton.OnClickAsObservable().Subscribe(_ => OnToMapClicked()).AddTo(_disposables);
    }

    private void Render()
    {
        if (LabProfile.Active != LabMode.Main) return;
        var characterDataList = _characterRepository.CharacterDataList;
        if (characterDataList.Count > _lobbyView.CardSlotCount)
        {
            GameLogger.LogError($"[LobbyPresenter] characters {characterDataList.Count} > card slots {_lobbyView.CardSlotCount}");
        }

        var startItemNameList = new List<string>(characterDataList.Count);
        var colorList = new List<Color>(characterDataList.Count);
        // 초상 = 앞 그림(그림 넣기 F절). 키가 비면 null → F1 색 칸
        var portraitSpriteList = new List<Sprite>(characterDataList.Count);
        foreach (var data in characterDataList)
        {
            startItemNameList.Add(_itemRepository.Get(data.StartItem).Name);
            colorList.Add(_placeholderSpriteFactory.ParseColor(data.Color));
            portraitSpriteList.Add(string.IsNullOrEmpty(data.Sprite) ? null : _spriteAtlasService.Get(data.Sprite + SpriteAtlasService.FrontSuffix));
        }

        _lobbyView.UpdateUI(characterDataList, startItemNameList, colorList, portraitSpriteList, _progress, _levels);
        CardCount = Mathf.Min(characterDataList.Count, _lobbyView.CardSlotCount);
    }

    public void Dispose() => _disposables.Dispose();
#if UNITY_EDITOR
    public void RefreshForCheat() => Render();
#endif

    public void OnToMapClicked() =>
        _runService.OpenStageMap();

}
