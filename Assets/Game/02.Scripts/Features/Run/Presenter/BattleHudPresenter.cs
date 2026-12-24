using System;
using R3;
using VContainer.Unity;

// 전투 화면 표시줄(V2): 상단 값과 하단 캐릭터별 칸을 매 프레임 갱신하고, 배속·일시정지 버튼을 규칙에 넘긴다
public class BattleHudPresenter : IInitializable, ILateTickable, IDisposable
{
    private readonly CommandModel _commands;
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
        SpriteAtlasService spriteAtlasService, UI_BattleHudView battleHudView, CommandModel commands, CombatModel combatModel)
    {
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
            _battleHudView.InitializeH1();
            if (_battleHudView.UsesPortraitCards)
            {
                _battleHudView.WeaponToggle.OnClickAsObservable().Subscribe(_ => _runService.ToggleWeaponDisplay()).AddTo(_disposables);
                _battleHudView.SetWeaponLabels(_runService.Lab.Text("weaponDisplay.basic"),
                    _runService.Lab.Text("weaponDisplay.floating"));
            }
            _h1Initialized = true;
        }
        _battleHudView.UpdateUI(_runModel.Wave.CurrentValue, _runModel.WaveCount.CurrentValue, _runModel.Kills.CurrentValue,
            _runModel.EnemiesRemaining.CurrentValue,
            _runRules.SpeedOptions[_runModel.SpeedIndex.CurrentValue], _runModel.IsPaused.CurrentValue, _runModel.FloatingWeapons);
        UpdateMemberStatusViews();
        var cutIn = _runModel.SkillCutIn;
        if (cutIn.Cast == null)
        {
            _cutIn?.Hide();
            _shownCast = null;
        }
        else
        {
            var characterId = cutIn.Cast.Member.CharacterId;
            var portrait = _spriteAtlasService.H1?.Get(characterId)?.Portrait;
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
            var face = _spriteAtlasService.H1?.Get(member.CharacterId)?.Portrait;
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
