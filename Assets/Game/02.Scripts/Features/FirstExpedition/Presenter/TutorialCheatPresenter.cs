#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using R3;
using UnityEngine;
using UnityEngine.Events;
using VContainer.Unity;

// 로비와 튜토리얼에만 보이는 개발 메뉴. 현재 판 정리와 재출발은 RunService에 맡긴다.
public sealed class TutorialCheatPresenter : IInitializable, IDisposable
{
    private static readonly Vector2 TopRight = Vector2.one;
    private static readonly Color PanelColor = new(.08f, .10f, .14f, .97f);
    private static readonly Color ButtonColor = new(.19f, .25f, .34f, 1f);

    private readonly RunModel _run;
    private readonly RunService _runService;
    private readonly RunSettingsModel _settings;
    private readonly UI_LobbyView _lobby;
    private readonly UI_BattleHudView _hud;

    private IDisposable _phaseSubscription;
    private RectTransform _root;
    private RectTransform _panel;
    private UnityEngine.UI.Text _toggleLabel;

    public TutorialCheatPresenter(RunModel run, RunService runService, RunSettingsModel settings,
        UI_LobbyView lobby, UI_BattleHudView hud)
    {
        _run = run;
        _runService = runService;
        _settings = settings;
        _lobby = lobby;
        _hud = hud;
    }

    public void Initialize()
    {
        var safeArea = _lobby.GetComponentInParent<UI_SafeAreaPanel>(true);
        _root = AttachTopRight("TutorialCheat", safeArea.transform, new Vector2(-8f, -42f), new Vector2(166f, 122f));
        _toggleLabel = CreateButton("OpenTutorialCheat", "치트", _root, Vector2.zero, new Vector2(52f, 30f), OnToggleClicked);

        _panel = AttachTopRight("TutorialCheatActions", _root, new Vector2(0f, -34f), new Vector2(166f, 88f));
        _panel.gameObject.AddComponent<UnityEngine.UI.Image>().color = PanelColor;
        var actionSize = new Vector2(154f, 36f);
        CreateButton("RestartTutorial", "튜토리얼부터 하기", _panel, new Vector2(-6f, -6f), actionSize, OnRestartTutorialClicked);
        CreateButton("FinishTutorial", "튜토리얼 끝내기", _panel, new Vector2(-6f, -46f), actionSize, OnFinishTutorialClicked);

        _phaseSubscription = _run.Phase.Subscribe(OnPhaseChanged);
    }

    public void Dispose()
    {
        _phaseSubscription?.Dispose();
        if (_root != null)
        {
            UnityEngine.Object.Destroy(_root.gameObject);
        }
    }

    private void OnPhaseChanged(RunPhase phase)
    {
        UpdatePanel(false);
        _root.gameObject.SetActive(_runService.CanUseTutorialCheats);
    }

    private void OnToggleClicked() => UpdatePanel(!_panel.gameObject.activeSelf);

    private void UpdatePanel(bool isOpen)
    {
        _panel.gameObject.SetActive(isOpen);
        _toggleLabel.text = isOpen ? "닫기" : "치트";
    }

    private void OnRestartTutorialClicked() =>
        _runService.RestartForTutorialTesting(_settings.Seed, _settings.EnemyCountScale, true);

    private void OnFinishTutorialClicked() =>
        _runService.RestartForTutorialTesting(_settings.Seed, _settings.EnemyCountScale, false);

    private UnityEngine.UI.Text CreateButton(string name, string title, RectTransform parent, Vector2 position, Vector2 size, UnityAction onClick)
    {
        var rect = AttachTopRight(name, parent, position, size);
        var background = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
        background.color = ButtonColor;
        var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(onClick);

        var label = new GameObject("Label", typeof(RectTransform)).AddComponent<UnityEngine.UI.Text>();
        label.rectTransform.SetParent(rect, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = Vector2.zero;
        label.rectTransform.offsetMax = Vector2.zero;
        label.font = _hud.EncounterCueFont;
        label.fontSize = 13;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.color = Color.white;
        label.text = title;
        return label;
    }

    private static RectTransform AttachTopRight(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = TopRight;
        rect.anchorMax = TopRight;
        rect.pivot = TopRight;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }
}
#endif
