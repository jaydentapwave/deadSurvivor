#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class UI_TestCheatView : MonoBehaviour
{
    public Button Toggle { get; private set; }
    public Button Close { get; private set; }
    public RectTransform Panel { get; private set; }
    public readonly Dictionary<string, Button> Actions = new();
    private Font _font;
    private Text _result;
    private Text _stones;

    public static UI_TestCheatView Create(UI_LobbyView lobby)
    {
        var root = Box("TestCheat", lobby.transform, 8, 5, 94, 22);
        var view = root.gameObject.AddComponent<UI_TestCheatView>();
        view._font = lobby.ToMapButton.GetComponentInChildren<Text>(true).font;
        view.Toggle = view.MakeButton("Toggle", "테스트 도구", root, 0, 0, 94);
        view.Panel = Box("Panel", root, 0, 26, 136, 194);
        view.Panel.gameObject.AddComponent<Image>().color = new Color(.10f, .13f, .16f, .98f);
        view.AddAction("OpenStageMap", "지도 전부 열기");
        view.AddAction("MaxHeroLevels", "영웅 최고 레벨");
        view._stones = view.AddAction("AddSoulStones", "").GetComponentInChildren<Text>();
        view.AddAction("UnlockAll", "전부 해금");
        view.AddAction("ResetProgress", "진행 지우기");
        view.Close = view.MakeButton("Close", "닫기", view.Panel, 6, 148, 124);
        view._result = view.Label(Box("Result", view.Panel, 6, 172, 124, 20), "");
        return view;
    }

    private static RectTransform Box(string name, Transform parent, float right, float top, float width, float height)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(-right, -top);
        return rect;
    }

    private Button AddAction(string kind, string caption)
    {
        var button = MakeButton(kind, caption, Panel, 6, 6 + Actions.Count * 28, 124);
        Actions.Add(kind, button);
        return button;
    }

    private Button MakeButton(string name, string caption, RectTransform parent, float right, float top, float width)
    {
        var rect = Box(name, parent, right, top, width, 22);
        var background = rect.gameObject.AddComponent<Image>();
        background.color = new Color(.23f, .29f, .34f);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        Label(Box("Label", rect, 0, 0, width, 22), caption);
        return button;
    }

    private Text Label(RectTransform rect, string caption)
    {
        var label = rect.gameObject.AddComponent<Text>();
        label.font = _font;
        label.fontSize = 13;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.text = caption;
        return label;
    }

    public void UpdateUI(int grant, string resultText, bool isOpen)
    {
        Panel.gameObject.SetActive(isOpen);
        _stones.text = $"영혼석 +{grant}";
        _result.text = resultText;
    }

    private void OnDisable() => Panel.gameObject.SetActive(false);
}
#endif
