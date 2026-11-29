using System;
using R3;
using UnityEngine;
using VContainer.Unity;

// 화면 전환과 동료 합류에 맞춰 대사를 보여 준다. 전투 시간과 원정대 상태를 바꾸지 않는다.
public sealed class FirstExpeditionDialoguePresenter : IInitializable, ILateTickable, IDisposable
{
    private const float FieldLineSeconds = 4.5f;

    private static readonly Line[] Departure =
    {
        new("bruno", "볼트, 해 지기 전에 이 들판을 건너자."),
        new("bolt", "소원의 샘이 정말 있을까?\n한 모금이면 소원 하나가 이뤄진대."),
        new("bruno", "그래서 여기까지 왔잖아. 가자, 볼트."),
    };

    private static readonly Line[] LenaJoined =
    {
        new("lena", "활은 멀쩡해. 나도 같이 싸울게."),
        new("bruno", "좋아. 다음 놈은 네가 먼저 봐 줘."),
    };

    private static readonly Line[] MiraJoined =
    {
        new("mira", "한 발만 늦었으면 지팡이도 놓칠 뻔했어."),
        new("lena", "잘 붙잡았네. 우리 앞길도 밝혀 줘."),
    };

    private static readonly Line[] LenaCamp =
    {
        new("lena", "고마워. 나도 소원의 샘에 가려던 참이야."),
        new("bruno", "같이 가자. 앞은 내가 볼게. 뒤는 네가 맡아 줘."),
    };

    private static readonly Line[] MiraCamp =
    {
        new("mira", "샘물은 넷이 마셔도 모자라지 않겠지?"),
        new("bolt", "한 모금씩이면 되잖아. 이제 넷이서 가자."),
    };

    private readonly RunModel _run;
    private readonly FirstExpeditionService _expedition;
    private readonly PartyModel _party;
    private readonly CharacterRepository _characters;
    private readonly SpriteAtlasService _sprites;
    private readonly BagPresenter _bags;
    private readonly UI_BattleHudView _hud;
    private readonly UI_PrepView _prep;

    private UI_FirstExpeditionDialogueView _view;
    private IDisposable _phaseSubscription;
    private Line[] _lines;
    private int _lineIndex;
    private float _remainingSeconds;
    private bool _isCamp;

    public FirstExpeditionDialoguePresenter(RunModel run, FirstExpeditionService expedition, PartyModel party,
        CharacterRepository characters, SpriteAtlasService sprites, BagPresenter bags, UI_BattleHudView hud, UI_PrepView prep)
    {
        _run = run;
        _expedition = expedition;
        _party = party;
        _characters = characters;
        _sprites = sprites;
        _bags = bags;
        _hud = hud;
        _prep = prep;
    }

    public void Initialize()
    {
        var root = new GameObject("FirstExpeditionDialogue", typeof(RectTransform));
        root.transform.SetParent(_hud.transform, false);
        _view = root.AddComponent<UI_FirstExpeditionDialogueView>();
        _view.Initialize(_hud.EncounterCueFont, OnAdvanceClicked);
        _expedition.CompanionJoined += OnCompanionJoined;
        _phaseSubscription = _run.Phase.Subscribe(OnPhaseChanged);
    }

    public void LateTick()
    {
        if (_lines == null)
        {
            return;
        }

        if (_isCamp)
        {
            if (_bags.PickedUid >= 0)
            {
                Close();
            }

            return;
        }

        _remainingSeconds -= Time.unscaledDeltaTime;
        if (_remainingSeconds <= 0f)
        {
            ShowNextLine();
        }
    }

    public void Dispose()
    {
        _expedition.CompanionJoined -= OnCompanionJoined;
        _phaseSubscription?.Dispose();
        if (_view != null)
        {
            UnityEngine.Object.Destroy(_view.gameObject);
        }
    }

    private void OnCompanionJoined(string characterId)
    {
        var lines = characterId switch
        {
            "lena" => LenaJoined,
            "mira" => MiraJoined,
            _ => null,
        };
        if (lines != null)
        {
            Open(lines, (RectTransform)_hud.transform, false);
        }
    }

    private void OnPhaseChanged(RunPhase phase)
    {
        Close();
        if (phase == RunPhase.Battle && _run.Wave.CurrentValue == 1 && _expedition.HasEncounter)
        {
            Open(Departure, (RectTransform)_hud.transform, false);
            return;
        }

        var completedWave = _run.CompletedWave.CurrentValue;
        if (phase == RunPhase.Prep && _expedition.IsLearningAtCamp(completedWave) && completedWave is 2 or 3)
        {
            Open(completedWave == 2 ? LenaCamp : MiraCamp, (RectTransform)_prep.ItemInfoView.transform, true);
        }
    }

    private void Open(Line[] lines, RectTransform parent, bool isCamp)
    {
        _lines = lines;
        _isCamp = isCamp;
        _lineIndex = -1;
        _view.ShowAt(parent, isCamp);
        ShowNextLine();
    }

    private void Close()
    {
        _lines = null;
        _view.gameObject.SetActive(false);
    }

    private void OnAdvanceClicked()
    {
        if (_lines != null)
        {
            ShowNextLine();
        }
    }

    private void ShowNextLine()
    {
        _lineIndex = FindNextSpeaker(_lineIndex + 1);
        if (_lineIndex == _lines.Length)
        {
            Close();
            return;
        }

        var line = _lines[_lineIndex];
        var character = _characters.Get(line.CharacterId);
        var portrait = _sprites.Get(character.Sprite + SpriteAtlasService.FrontSuffix);
        _view.UpdateUI(character.Name, line.Text, portrait, FindNextSpeaker(_lineIndex + 1) < _lines.Length);
        _remainingSeconds = FieldLineSeconds;
    }

    private int FindNextSpeaker(int start)
    {
        for (var i = start; i < _lines.Length; i++)
        {
            foreach (var member in _party.MemberList)
            {
                if (member.CharacterId == _lines[i].CharacterId && member.IsAlive)
                {
                    return i;
                }
            }
        }

        return _lines.Length;
    }

    private readonly struct Line
    {
        public string CharacterId { get; }
        public string Text { get; }

        public Line(string characterId, string text)
        {
            CharacterId = characterId;
            Text = text;
        }
    }
}
