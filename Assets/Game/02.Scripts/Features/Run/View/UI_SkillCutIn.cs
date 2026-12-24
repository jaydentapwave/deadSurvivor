using UnityEngine;
using UnityEngine.UI;

// 전장의 위쪽에만 일러스트와 기술명을 겹친다. 이 레이어는 터치를 받지 않는다.
internal sealed class UI_SkillCutIn
{
    private readonly CanvasGroup _group;
    private readonly Image _portrait;
    private readonly RectTransform _ribbon;
    private readonly Text _name;
    private readonly Text _skill;
    private readonly Image _accent;
    private readonly Image _frame;
    private readonly Image _slash;
    private readonly RectTransform _streaks;

    public UI_SkillCutIn(Transform parent)
    {
        var layer = Box(parent, "SkillCutIn", Vector2.zero, Vector2.one);
        _group = layer.gameObject.AddComponent<CanvasGroup>();
        _group.interactable = false;
        _group.blocksRaycasts = false;
        AddImage(layer, new Color(.045f, .045f, .12f, .28f));

        _ribbon = Box(layer, "Ribbon", new Vector2(0, .62f), new Vector2(.75f, .82f));
        AddImage(_ribbon, new Color(.065f, .085f, .15f, .92f));
        _ribbon.gameObject.AddComponent<RectMask2D>();
        _streaks = Box(_ribbon, "SpeedLines", new Vector2(0, 0), new Vector2(.29f, 1f));
        var glint = new Color(.85f, .93f, 1f, .34f);
        Stroke(_streaks, "Long", .05f, .60f, .90f, 1f, 5f, glint);
        Stroke(_streaks, "Short", .32f, .48f, .88f, .6f, 5f, glint);
        Stroke(_streaks, "Tail", .16f, .32f, .67f, .6f, 5f, glint);
        Stroke(_ribbon, "TopEdge", .18f, .985f, .98f, .65f, 0, glint);
        _slash = Stroke(_ribbon, "EndSlash", .91f, .49f, 1.07f, 1.3f, 69f, glint);

        var frame = Box(_ribbon, "PortraitFrame", new Vector2(.33f, .065f), new Vector2(.33f, .935f));
        _frame = AddImage(frame, Color.white);
        var square = frame.gameObject.AddComponent<AspectRatioFitter>();
        square.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
        square.aspectRatio = 1;
        var face = Box(frame, "Illustration", Vector2.zero, Vector2.one);
        face.offsetMin = Vector2.one * 1.25f;
        face.offsetMax = -face.offsetMin;
        _portrait = AddImage(face, Color.white);
        _portrait.preserveAspect = true;
        _name = Label("Character", .58f, .85f, 15, UiTypography.Strong);
        _skill = Label("Skill", .18f, .65f, 29, UiTypography.Display);
        _accent = AddImage(Box(_ribbon, "Underline", new Vector2(.48f, .13f), new Vector2(.87f, .145f)), CaravanUi.Gold);
    }

    public void Bind(Sprite portrait, string memberName, string skillName, Color accent)
    {
        _portrait.sprite = portrait;
        _name.text = memberName;
        _name.color = _accent.color = _frame.color = accent;
        _slash.color = new Color(accent.r, accent.g, accent.b, .65f);
        _skill.text = skillName;
    }

    public void Show(float elapsed)
    {
        _group.gameObject.SetActive(true);
        float enter = Mathf.SmoothStep(0, 1, elapsed / .12f);
        float leave = Mathf.SmoothStep(0, 1, (elapsed - .4f) / .16f);
        float streakEnter = Mathf.Clamp01(elapsed / .20f);
        _streaks.anchoredPosition = new Vector2(Mathf.Lerp(-22f, 0f, streakEnter) + 12f * leave, 0);
        _group.alpha = Mathf.Min(1f, elapsed / .045f) * (1f - leave);
        _ribbon.anchoredPosition = new Vector2((-1 + enter - .15f * leave) * _ribbon.rect.width, 0);
    }

    public void Hide()
    {
        _group.gameObject.SetActive(false);
    }

    private static Image Stroke(RectTransform parent, string name, float x0, float y, float x1,
        float width, float angle, Color color)
    {
        var rect = Box(parent, name, new Vector2(x0, y), new Vector2(x1, y));
        rect.sizeDelta = new Vector2(0, width);
        rect.localRotation = Quaternion.Euler(0, 0, angle);
        return AddImage(rect, color);
    }

    private Text Label(string name, float bottom, float top, int size, Font font)
    {
        var rect = Box(_ribbon, name, new Vector2(.48f, bottom), new Vector2(.98f, top));
        var label = rect.gameObject.AddComponent<Text>();
        label.font = font;
        label.fontSize = size;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 8;
        label.resizeTextMaxSize = size;
        label.alignment = TextAnchor.MiddleLeft;
        label.color = Color.white;
        label.raycastTarget = false;
        return label;
    }

    private static RectTransform Box(Transform parent, string name, Vector2 min, Vector2 max)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static Image AddImage(RectTransform box, Color color)
    {
        var image = box.gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        image.color = color;
        return image;
    }
}
