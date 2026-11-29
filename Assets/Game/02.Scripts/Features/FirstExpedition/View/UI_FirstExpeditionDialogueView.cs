using System;
using UnityEngine;

public sealed class UI_FirstExpeditionDialogueView : MonoBehaviour
{
    private static readonly Color PanelColor = new(.08f, .10f, .12f, .97f);
    private static readonly Color BorderColor = new(.67f, .52f, .30f);
    private static readonly Color TextColor = new(.96f, .93f, .84f);

    private RectTransform _panel;
    private UnityEngine.UI.Image _portrait;
    private UnityEngine.UI.Text _speaker;
    private UnityEngine.UI.Text _line;
    private UnityEngine.UI.Text _next;
    private RectTransform _nextRect;

    public void Initialize(Font font, Action advance)
    {
        _panel = (RectTransform)transform;
        var background = gameObject.AddComponent<UnityEngine.UI.Image>();
        background.color = PanelColor;
        background.raycastTarget = false;

        var accent = CreateChild("Accent").gameObject.AddComponent<UnityEngine.UI.Image>();
        Place(accent.rectTransform, new Vector2(0f, 1f), Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0f, 1f));
        accent.color = BorderColor;
        accent.raycastTarget = false;

        _portrait = CreateChild("Portrait").gameObject.AddComponent<UnityEngine.UI.Image>();
        _portrait.preserveAspect = true;
        _portrait.raycastTarget = false;
        _speaker = CreateText("FirstExpeditionStorySpeaker", font, 12, TextAnchor.MiddleLeft, new Color(1f, .81f, .49f));
        _speaker.verticalOverflow = VerticalWrapMode.Overflow;
        _line = CreateText("FirstExpeditionStoryLine", font, 13, TextAnchor.UpperLeft, TextColor);

        _nextRect = CreateChild("FirstExpeditionStoryNext");
        var buttonBackground = _nextRect.gameObject.AddComponent<UnityEngine.UI.Image>();
        buttonBackground.color = new Color(.26f, .22f, .15f);
        var button = _nextRect.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = buttonBackground;
        button.onClick.AddListener(() => advance());
        _next = CreateText("Label", font, 11, TextAnchor.MiddleCenter, TextColor, _nextRect);
        Stretch(_next.rectTransform, Vector2.zero, Vector2.zero);
    }

    public void ShowAt(RectTransform parent, bool isCamp)
    {
        _panel.SetParent(parent, false);
        _panel.SetAsLastSibling();
        if (isCamp)
        {
            Stretch(_panel, new Vector2(3f, 3f), new Vector2(-3f, -3f));
        }
        else
        {
            var anchor = new Vector2(.5f, 0f);
            Place(_panel, anchor, anchor, anchor, new Vector2(0f, 72f), new Vector2(358f, 76f));
        }

        var topLeft = new Vector2(0f, 1f);
        var topRight = Vector2.one;
        var bottomRight = Vector2.right;
        var portraitSize = isCamp ? new Vector2(25f, 29f) : new Vector2(44f, 53f);
        Place(_portrait.rectTransform, topLeft, topLeft, topLeft, new Vector2(8f, -7f), portraitSize);
        Place(_speaker.rectTransform, topLeft, topRight, topLeft,
            new Vector2(isCamp ? 38f : 59f, -5f), new Vector2(isCamp ? -46f : -113f, 22f));
        Place(_line.rectTransform, Vector2.zero, Vector2.one, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        _line.rectTransform.offsetMin = isCamp ? new Vector2(9f, 23f) : new Vector2(59f, 6f);
        _line.rectTransform.offsetMax = isCamp ? new Vector2(-9f, -35f) : new Vector2(-56f, -27f);
        _line.fontSize = isCamp ? 12 : 13;
        Place(_nextRect, bottomRight, bottomRight, bottomRight,
            new Vector2(-6f, 4f), new Vector2(44f, isCamp ? 20f : 29f));
        gameObject.SetActive(true);
    }

    public void UpdateUI(string speaker, string line, Sprite portrait, bool hasNext)
    {
        _portrait.sprite = portrait;
        _portrait.enabled = portrait != null;
        _speaker.text = speaker;
        _line.text = line;
        _next.text = hasNext ? "다음" : "닫기";
    }

    private UnityEngine.UI.Text CreateText(string name, Font font, int size, TextAnchor alignment, Color color, RectTransform parent = null)
    {
        var text = CreateChild(name, parent).gameObject.AddComponent<UnityEngine.UI.Text>();
        text.font = font;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    private RectTransform CreateChild(string name, RectTransform parent = null)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent != null ? parent : _panel, false);
        return rect;
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = min;
        rect.offsetMax = max;
    }

    private static void Place(RectTransform rect, Vector2 min, Vector2 max, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
