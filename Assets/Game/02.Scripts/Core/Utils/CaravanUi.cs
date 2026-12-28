using UnityEngine;
using UnityEngine.UI;

// 숲길 원정의 공통 색상과 픽셀 테두리. 작은 칸은 무채색 명암만, 큰 판은 황동 장식을 더한다.
internal static class CaravanUi
{
    public static readonly Color32 Ink = new(29, 27, 27, 255);
    public static readonly Color32 Slate = new(40, 51, 44, 255);
    public static readonly Color32 Tile = new(83, 69, 54, 255);
    public static readonly Color32 Teal = new(63, 98, 64, 255);
    public static readonly Color32 Mint = new(179, 226, 131, 255);
    public static readonly Color32 Cream = new(255, 242, 209, 255);
    public static readonly Color32 Muted = new(209, 199, 170, 255);
    public static readonly Color32 Gold = new(247, 192, 96, 255);
    public static readonly Color32 Coral = new(255, 155, 119, 255);
    public static readonly Color32 Brass = new(181, 134, 76, 255);

    private static Sprite _surface;
    private static Sprite _trim;
    private static Sprite _foliage;

    // 640×360 기준 한 칸에 한 픽셀. 가운데만 늘어나므로 모서리와 잎은 크기가 일정하다.
    private static Sprite Slice(string name, int edge, Color32[] pixels)
    {
        int size = edge * 2 + 1;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100, 0,
            SpriteMeshType.FullRect, Vector4.one * edge);
        sprite.name = name;
        return sprite;
    }

    private static int Distance(int x, int y)
    {
        return Mathf.Min(Mathf.Min(x, y), (x + y - 4) / 2);
    }

    private static Sprite Surface()
    {
        if (_surface != null)
        {
            return _surface;
        }
        const int edge = 8, size = edge * 2 + 1;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int dx = edge - Mathf.Abs(x - edge);
                int dy = edge - Mathf.Abs(y - edge);
                if (dx + dy < 4)
                {
                    continue;
                }
                int d = Distance(dx, dy);
                byte light = (byte)(d == 0 ? 76 : y < 3 ? 150 : d == 1 ? 252 : y >= size - 5 ? 247 : 226);
                pixels[y * size + x] = new Color32(light, light, light, 255);
            }
        }
        _surface = Slice("CaravanPanel", edge, pixels);
        return _surface;
    }

    private static Sprite Inlay(bool leaves)
    {
        const int edge = 20, size = edge * 2 + 1;
        var pixels = new Color32[size * size];
        var shade = new Color32(85, 52, 33, 255);
        var bright = new Color32(255, 224, 152, 255);
        var edgeColor = new Color32(155, 109, 65, 255);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int dx = edge - Mathf.Abs(x - edge);
                int dy = edge - Mathf.Abs(y - edge);
                int d = Distance(dx, dy);
                int corner = dx + dy;
                if (corner < 4)
                {
                    continue;
                }
                Color32 color = default;
                if (d == 0)
                {
                    color = Ink;
                }
                else if (d == 1)
                {
                    color = corner < 12 ? Gold : y >= edge ? Brass : edgeColor;
                }
                else if (d == 2)
                {
                    color = shade;
                }
                if (corner == 8 && dx >= 2 && dy >= 2)
                {
                    color = bright;
                }
                pixels[y * size + x] = color;
            }
        }
        if (leaves)
        {
            // 두 위 모서리에서 판 안쪽으로 뻗는 잎과 황동 못.
            string[] sprig = {
                "    ..     ..    ",
                "   .++..  .++... ",
                "   .+ggg..+gggo. ",
                "   .ogoog.oog..  ",
                " .. .oo#**...    ",
                ".+o..##**..      ",
                ".+go.#.*.        ",
                " .og..           ",
                " .go.            ",
                "  ..             "
            };
            for (int row = 0; row < sprig.Length; row++)
            {
                for (int x = 0; x < sprig[row].Length; x++)
                {
                    char mark = sprig[row][x];
                    if (mark == ' ')
                    {
                        continue;
                    }
                    var color = mark switch
                    {
                        '+' => new Color32(191, 209, 110, 255),
                        'g' => new Color32(111, 153, 75, 255),
                        'o' => new Color32(61, 102, 66, 255),
                        '*' => bright, '#' => Brass, _ => Ink
                    };
                    int line = (size - 1 - row) * size;
                    pixels[line + x] = pixels[line + size - 1 - x] = color;
                }
            }
        }
        return Slice(leaves ? "ForestSprig" : "BrassInlay", edge, pixels);
    }

    public static void Trim(Transform parent, bool leaves = false)
    {
        if (parent.Find("ForestTrim") != null)
        {
            return;
        }
        if (leaves && _foliage == null)
        {
            _foliage = Inlay(true);
        }
        if (!leaves && _trim == null)
        {
            _trim = Inlay(false);
        }
        var rim = Layer(parent, "ForestTrim", Color.white);
        rim.sprite = leaves ? _foliage : _trim;
        rim.transform.SetAsLastSibling();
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
        if (fill == (Color)Gold)
        {
            Trim(face.transform);
        }
        var label = button.GetComponentInChildren<Text>(true);
        label.color = text;
        label.font = UiTypography.Display;
    }
}
