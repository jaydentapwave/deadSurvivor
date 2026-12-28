using System;
using R3;
using VContainer.Unity;

// 전투 화면 표시줄(V2): 상단 값과 하단 캐릭터별 칸을 매 프레임 갱신하고, 배속·일시정지 버튼을 규칙에 넘긴다
public class BattleHudPresenter : IInitializable, ILateTickable, IDisposable
{
    private readonly CommandModel _commands;
    private readonly BagModel _bags;
    private readonly ItemRepository _items;
    private readonly GradeRepository _grades;
    private readonly BagRulesData _bagRules;
    private UI_PortraitInventoryView _inventory;
    private UI_FieldLootView _fieldLoot;
    private int _inspectedMember = -1;
    private int _displayedVersion = -1;
    private int _selected;
    private bool _h1Initialized;
    private UI_SkillCutIn _cutIn;
    private SkillCue _shownCast;
    private readonly RunModel _runModel;
    private readonly RunService _runService;
    private readonly RunRulesData _runRules;
    private readonly PartyModel _partyModel;
    private readonly CombatModel _combatModel;
    private readonly CharacterRepository _characterRepository;
    private readonly SpriteAtlasService _spriteAtlasService;
    private readonly UI_BattleHudView _battleHudView;
    private readonly CompositeDisposable _disposables = new();

    public BattleHudPresenter(RunModel runModel, RunService runService, RunRulesData runRules,
        PartyModel partyModel, CharacterRepository characterRepository,
        SpriteAtlasService spriteAtlasService, UI_BattleHudView battleHudView, CommandModel commands, CombatModel combatModel,
        BagModel bags, ItemRepository items, GradeRepository grades, BagRulesRepository bagRules)
    {
        _bags = bags;
        _items = items;
        _grades = grades;
        _bagRules = bagRules.Rules;
        _combatModel = combatModel;
        _commands = commands;
        _runModel = runModel;
        _runService = runService;
        _runRules = runRules;
        _partyModel = partyModel;
        _characterRepository = characterRepository;
        _spriteAtlasService = spriteAtlasService;
        _battleHudView = battleHudView;
    }

    public void Initialize()
    {
        _commands.SelectedMember.Subscribe(i => _selected = i).AddTo(_disposables);
        if (_characterRepository.CharacterDataList.Count > _battleHudView.MemberStatusViews.Count)
        {
            GameLogger.LogError($"[BattleHudPresenter] characters {_characterRepository.CharacterDataList.Count} > status views {_battleHudView.MemberStatusViews.Count}");
        }

        for (int i = 0; i < _battleHudView.MemberStatusViews.Count; i++)
        {
            int member = i;
            _battleHudView.MemberStatusViews[i].CardButton.OnClickAsObservable()
                .Subscribe(_ => ToggleInventory(member)).AddTo(_disposables);
        }
        _runModel.Phase.Where(phase => phase != RunPhase.Battle)
            .Subscribe(_ =>
            {
                CloseInventory();
                _fieldLoot?.Clear();
            }).AddTo(_disposables);
        _battleHudView.AbandonButton.OnClickAsObservable().Subscribe(_ => _runService.Abandon()).AddTo(_disposables);
        _battleHudView.SpeedButton.OnClickAsObservable().Subscribe(_ => OnSpeedClicked()).AddTo(_disposables);
        _battleHudView.PauseButton.OnClickAsObservable().Subscribe(_ => OnPauseClicked()).AddTo(_disposables);
    }

    public void LateTick()
    {
        if (_runModel.Phase.CurrentValue != RunPhase.Battle)
        {
            _cutIn?.Hide();
            _shownCast = null;
            return;
        }

        if (!_h1Initialized && _spriteAtlasService.H1 != null)
        {
            _battleHudView.InitializeH1(_spriteAtlasService.Forest != null);
            if (LabProfile.Free)
            {
                _fieldLoot = new UI_FieldLootView(_battleHudView.transform, _runService.Lab.Text("fieldLoot.title"));
            }
            _h1Initialized = true;
        }
        UpdateFieldLoot();
        _battleHudView.UpdateUI(_runModel.Wave.CurrentValue, _runModel.WaveCount.CurrentValue, _runModel.Kills.CurrentValue,
            _runModel.EnemiesRemaining.CurrentValue,
            _runRules.SpeedOptions[_runModel.SpeedIndex.CurrentValue], _runModel.IsPaused.CurrentValue, LabProfile.Free ? _runService.FieldDropCount : -1);
        UpdateMemberStatusViews();
        if (_inspectedMember >= 0) RefreshInventory();
        var cutIn = _runModel.SkillCutIn;
        if (cutIn.Cast == null)
        {
            _cutIn?.Hide();
            _shownCast = null;
        }
        else
        {
            var characterId = cutIn.Cast.Member.CharacterId;
            var portrait = _spriteAtlasService.BattlePortrait(characterId);
            if (portrait != null)
            {
                _cutIn ??= new UI_SkillCutIn(_battleHudView.transform);
                if (_shownCast != cutIn.Cast)
                {
                    _shownCast = cutIn.Cast;
                    var character = _characterRepository.Get(characterId);
                    UnityEngine.ColorUtility.TryParseHtmlString(character.Color, out var tint);
                    _cutIn.Bind(portrait, character.Name, cutIn.Cast.Slot.Item.Skill.Name,
                        UnityEngine.Color.Lerp(tint, UnityEngine.Color.white, .45f));
                }
                _cutIn.Show(cutIn.Elapsed);
            }
        }
    }

    private void UpdateFieldLoot()
    {
        if (_fieldLoot == null)
        {
            return;
        }
        var drops = _runService.FieldDrops;
        for (int i = _fieldLoot.Count; i < drops.Count; i++)
        {
            var drop = drops[i];
            var item = _items.Get(drop.itemId);
            var grade = _grades.Get(drop.grade);
            UnityEngine.ColorUtility.TryParseHtmlString(grade.Color, out var tint);
            string label = drop.grade == 0 ? item.Name : _runService.Lab.Text("fieldLoot.graded", grade.Name, item.Name);
            _fieldLoot.Append(label, _spriteAtlasService.Get(item.Icon), tint);
        }
        _fieldLoot.UpdateUI(_runModel.IsPaused.CurrentValue ? 0f : UnityEngine.Time.unscaledDeltaTime);
    }

    private void ToggleInventory(int member)
    {
        if (!_battleHudView.UsesPortraitCards || _runModel.Phase.CurrentValue != RunPhase.Battle) return;
        if (member == _inspectedMember || member >= _bags.MemberCount || member >= _partyModel.MemberList.Count)
        {
            CloseInventory();
            return;
        }

        if (_inventory == null)
        {
            _inventory = new UI_PortraitInventoryView(_battleHudView, _bagRules);
            _inventory.Close.OnClickAsObservable().Subscribe(_ => CloseInventory()).AddTo(_disposables);
        }
        _inspectedMember = member;
        _displayedVersion = -1;
        RefreshInventory();
    }

    private void RefreshInventory()
    {
        if (_inspectedMember >= _bags.MemberCount || _inspectedMember >= _partyModel.MemberList.Count)
        {
            CloseInventory();
            return;
        }

        _inventory.Position(_inspectedMember);
        if (_displayedVersion == _bags.Version.CurrentValue) return;
        var character = _partyModel.MemberList[_inspectedMember].CharacterId;
        var title = _runService.Lab.Text("portraitInventory.title", _characterRepository.Get(character).Name);
        _inventory.Show(title, _bags.GetBag(_inspectedMember),
            _items, _grades, _spriteAtlasService, _spriteAtlasService.BattlePortrait(character));
        _displayedVersion = _bags.Version.CurrentValue;
    }

    private void CloseInventory()
    {
        _inspectedMember = -1;
        _inventory?.Hide();
    }

    public void Dispose() => _disposables.Dispose();

    public void OnSpeedClicked() => _runService.ToggleSpeed();

    public void OnPauseClicked() => _runService.TogglePause();

    private void UpdateMemberStatusViews()
    {
        var memberList = _partyModel.MemberList;
        var statusViews = _battleHudView.MemberStatusViews;
        for (var i = 0; i < statusViews.Count; i++)
        {
            var hasMember = i < memberList.Count;
            statusViews[i].SetVisible(hasMember);
            if (!hasMember)
            {
                continue;
            }

            var member = memberList[i];
            var data = _characterRepository.Get(member.CharacterId);
            var face = _spriteAtlasService.BattlePortrait(member.CharacterId);
            var portraitSprite = face != null ? face : string.IsNullOrEmpty(data.Sprite) ? null
                : _spriteAtlasService.Get(data.Sprite + SpriteAtlasService.FrontSuffix);
            float healFrom = 0, healTo = 0, healAlpha = 0;
            for (int k = _combatModel.SkillCues.Count - 1; k >= 0; k--)
            {
                var cue = _combatModel.SkillCues[k];
                if (cue.Kind == SkillCueKind.Heal && cue.Member == member && cue.Duration > 0)
                {
                    healFrom = cue.HealthBefore;
                    healTo = cue.HealthAfter;
                    healAlpha = UnityEngine.Mathf.Clamp01(1 - cue.Age / cue.Duration);
                    break;
                }
            }
            statusViews[i].UpdateUI(data.Name, member.Hp, member.MaxHp, member.IsAlive, portraitSprite, _selected == i, face != null,
                healFrom, healTo, healAlpha);
            statusViews[i].ShowPassiveStatus(member.SkillShield > 0 ? _runService.Lab?.Text("shieldAmount", UnityEngine.Mathf.CeilToInt(member.SkillShield)) : null, member.PassiveNotice);
        }
    }
}
