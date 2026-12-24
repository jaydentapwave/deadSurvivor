using UnityEngine;
using UnityEngine.UI;

// 1-1과 실험판의 공통 표면. 민트는 선택, 금색은 실행과 비용에 쓴다.
internal static class CaravanUi
{
    public static readonly Color32 Ink = new(19, 26, 44, 255);
    public static readonly Color32 Slate = new(38, 50, 76, 255);
    public static readonly Color32 Tile = new(55, 71, 102, 255);
    public static readonly Color32 Teal = new(26, 100, 109, 255);
    public static readonly Color32 Mint = new(109, 246, 210, 255);
    public static readonly Color32 Cream = new(255, 250, 233, 255);
    public static readonly Color32 Muted = new(193, 210, 230, 255);
    public static readonly Color32 Gold = new(255, 201, 79, 255);
    public static readonly Color32 Coral = new(255, 155, 143, 255);

    private static Sprite _surface;

    // 모서리와 위쪽 빛, 아래쪽 음영만 고정한다. 크기가 달라도 한 장을 공유한다.
    private static Sprite Surface()
    {
        if (_surface != null) return _surface;
        const int size = 48, radius = 18;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "CaravanPanel", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
        };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int dx = Mathf.Max(0, radius - Mathf.Min(x, size - 1 - x));
                int dy = Mathf.Max(0, radius - Mathf.Min(y, size - 1 - y));
                float distance = radius - Mathf.Sqrt(dx * dx + dy * dy);
                float light = distance < 3 ? .38f : y < 9 && distance < 9 ? .68f :
                    y > size - 8 && distance < 7 ? 1f : .94f;
                pixels[y * size + x] = new Color(light, light, light, Mathf.Clamp01(distance + .5f));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        _surface = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 300, 0,
            SpriteMeshType.FullRect, Vector4.one * 21);
        _surface.name = texture.name;
        return _surface;
    }

    private static Sprite _readyRim;

    // 안쪽 1단위의 선과 양쪽으로 번지는 빛을 한 장에 굽는다. 모서리 반경은 Surface와 같다.
    public static Sprite ReadyRim()
    {
        if (_readyRim != null) return _readyRim;
        const int size = 64, radius = 18, margin = 12;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "PortraitReadyRim", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
        };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int dx = Mathf.Max(0, margin + radius - Mathf.Min(x, size - 1 - x));
                int dy = Mathf.Max(0, margin + radius - Mathf.Min(y, size - 1 - y));
                float distance = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - radius + 1);
                float line = Mathf.Clamp01(2 - distance);
                var color = Color.Lerp(Gold, Cream, line * .76f);
                color.a = Mathf.Max(line, .65f * Mathf.Exp(-distance * distance / 42));
                pixels[y * size + x] = color;
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        _readyRim = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 300, 0,
            SpriteMeshType.FullRect, Vector4.one * 30);
        _readyRim.name = texture.name;
        return _readyRim;
    }

    public static void Panel(Image image, Color fill)
    {
        image.sprite = Surface();
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1;
        image.fillCenter = true;
        image.color = fill;
    }

    public static Image Layer(Transform parent, string name, Color color, float inset = 0f)
    {
        var layer = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        layer.GetComponent<LayoutElement>().ignoreLayout = true;
        var image = layer.GetComponent<Image>();
        Panel(image, color);
        image.raycastTarget = false;
        var rect = image.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.one * inset;
        rect.offsetMax = -rect.offsetMin;
        rect.SetAsFirstSibling();
        return image;
    }

    public static void Action(Button button, Color fill, Color text)
    {
        var face = button.GetComponent<Image>();
        // 정비와 결과 버튼은 예전 자식 그림에 SpriteSwap이 연결돼 있다.
        if (button.transition == Selectable.Transition.SpriteSwap && button.targetGraphic != face)
        {
            if (button.targetGraphic != null) button.targetGraphic.enabled = false;
            button.targetGraphic = face;
            button.transition = Selectable.Transition.ColorTint;
        }
        Panel(face, fill);
        var label = button.GetComponentInChildren<Text>(true);
        label.color = text;
        label.font = UiTypography.Display;
    }
}
