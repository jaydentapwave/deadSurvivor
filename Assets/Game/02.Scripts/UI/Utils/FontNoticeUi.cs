using UnityEngine;
using UnityEngine.UI;

// 배포용 야영지와 시험판에서 같은 고지를 연다. 긴 본문은 사용자가 열 때만 만든다.
internal static class FontNoticeUi
{
    public static void Attach(Transform parent)
    {
        var entry = MakeButton(parent, "FontNotice", "글꼴 정보", false);
        entry.onClick.AddListener(() => Open(parent));
    }

    private static void Open(Transform parent)
    {
        var overlay = Box(parent, "FontNoticeOverlay", Vector2.zero, Vector2.one);
        overlay.gameObject.AddComponent<Image>().color = new Color32(8, 13, 27, 230);
        var panel = Box(overlay, "FontNoticePanel", new Vector2(.07f, .045f), new Vector2(.93f, .955f));
        CaravanUi.Panel(panel.gameObject.AddComponent<Image>(), CaravanUi.Slate);
        var heading = Label(panel, "Heading", "글꼴 정보", UiTypography.Display, 19);
        heading.color = CaravanUi.Gold;
        heading.rectTransform.anchorMin = Vector2.up;
        heading.rectTransform.offsetMin = new Vector2(8, -48);
        heading.rectTransform.offsetMax = new Vector2(-8, -2);
        var close = MakeButton(panel, "CloseNotice", "닫기", true);
        close.onClick.AddListener(() =>
        {
            overlay.gameObject.SetActive(false);
            Object.Destroy(overlay.gameObject);
        });

        var viewport = Box(panel, "Viewport", Vector2.zero, Vector2.one);
        viewport.offsetMin = new Vector2(12, 14);
        viewport.offsetMax = new Vector2(-19, -50);
        viewport.gameObject.AddComponent<RectMask2D>();
        var body = Label(viewport, "LicenseText", UiTypography.FontLicenses, UiTypography.Body, 12);
        body.alignment = TextAnchor.UpperLeft;
        body.supportRichText = false;
        body.lineSpacing = 1.12f;
        body.verticalOverflow = VerticalWrapMode.Overflow;
        body.rectTransform.anchorMin = Vector2.up;
        body.rectTransform.pivot = new Vector2(.5f, 1);
        body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = panel.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = body.rectTransform;
        scroll.horizontal = false;
        scroll.scrollSensitivity = 20;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        var track = CaravanUi.Layer(panel, "ScrollTrack", CaravanUi.Ink).rectTransform;
        track.anchorMin = Vector2.right;
        track.offsetMin = new Vector2(-13, 14);
        track.offsetMax = new Vector2(-8, -50);
        var bar = track.gameObject.AddComponent<Scrollbar>();
        bar.transition = Selectable.Transition.None;
        bar.navigation = new Navigation { mode = Navigation.Mode.None };
        bar.direction = Scrollbar.Direction.BottomToTop;
        bar.handleRect = CaravanUi.Layer(track, "Thumb", CaravanUi.Mint).rectTransform;
        scroll.verticalScrollbar = bar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
    }

    private static Button MakeButton(Transform parent, string name, string caption, bool right)
    {
        var corner = right ? Vector2.one : Vector2.up;
        var rect = Box(parent, name, corner, corner);
        rect.pivot = corner;
        rect.sizeDelta = new Vector2(right ? 55 : 66, 44);
        rect.anchoredPosition = new Vector2(right ? -7 : 5, -2);
        var hit = rect.gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = CaravanUi.Layer(rect, "Face", right ? CaravanUi.Teal : CaravanUi.Slate, 5);
        Label(rect, "Caption", caption, UiTypography.Strong, 11);
        return button;
    }

    private static Text Label(Transform parent, string name, string value, Font font, int size)
    {
        var text = Box(parent, name, Vector2.zero, Vector2.one).gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.color = CaravanUi.Cream;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }

    private static RectTransform Box(Transform parent, string name, Vector2 min, Vector2 max)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }
}
