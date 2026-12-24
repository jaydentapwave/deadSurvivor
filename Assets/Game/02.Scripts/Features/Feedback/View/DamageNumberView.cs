using TMPro;
using UnityEngine;

// F6의 풀·이동·수명은 유지. 높이9px 원본 숫자를 F6 fontSizePx 높이로 그린다.
public class DamageNumberView : MonoBehaviour
{
    [SerializeField] private TextMeshPro text;
    [SerializeField] private Transform upright;
    [SerializeField] private Material indicatorMaterial;

    private SpriteRenderer[] _digits;
    private Color _color;
    private bool _emphasized;
    private Vector2 _printedSize;

    public void Initialize(int value, Color color, float fontSizePx, Sprite[] sprites, Sprite plus = null, bool emphasized = false)
    {
        text.enabled = false;
        _emphasized = emphasized;
        if (_digits == null)
        {
            // 정수의 최대 10자리와 회복 기호. 풀 인스턴스가 최초로 쓰일 때만 만들고 재사용한다.
            _digits = new SpriteRenderer[11];
            for (var i = 0; i < _digits.Length; i++)
            {
                var child = new GameObject($"Digit{i}");
                child.transform.SetParent(upright, false);
                child.layer = upright.gameObject.layer;
                _digits[i] = child.AddComponent<SpriteRenderer>();
                _digits[i].sortingOrder = 60;
                _digits[i].sharedMaterial = indicatorMaterial;
            }
        }

        var digits = UiArtLayout.Digits(value);
        if (plus != null) digits = "+" + digits;
        var scale = fontSizePx / 9f;
        float width = 0;
        foreach (var digit in digits) width += DigitAdvance(digit);
        _printedSize = new Vector2(width * scale, fontSizePx) / Const.PixelsPerUnit;
        float cursor = -width * .5f;
        _color = color;
        for (var i = 0; i < _digits.Length; i++)
        {
            var renderer = _digits[i];
            renderer.enabled = i < digits.Length;
            if (!renderer.enabled)
            {
                continue;
            }

            renderer.sprite = digits[i] == '+' ? plus : sprites[digits[i] - '0'];
            renderer.color = color;
            renderer.transform.localScale = Vector3.one * scale;
            float advance = DigitAdvance(digits[i]);
            renderer.transform.localPosition = Vector3.right * ((cursor + advance * .5f) * scale / Const.PixelsPerUnit);
            cursor += advance;
        }
    }

    public Rect ScreenBounds(PerspectiveFrame frame)
    {
        var bottomLeft = frame.Project(upright.TransformPoint(new Vector3(-_printedSize.x * .5f, 0f)));
        var topRight = frame.Project(upright.TransformPoint(new Vector3(_printedSize.x * .5f, _printedSize.y)));
        return Rect.MinMaxRect(bottomLeft.x, bottomLeft.y, topRight.x, topRight.y);
    }

    // 7×9 숫자 중 1만 양옆에 투명한 한 칸이 있다. 외곽선 사이에는 한 칸만 남긴다.
    private static float DigitAdvance(char digit) => digit == '1' ? 6f : 8f;

    public void UpdateView(Vector3 worldPosition, float alpha, float age = 0f)
    {
        transform.localPosition = worldPosition;
        upright.localScale = Vector3.one * DamageNumberMotion.Scale(_emphasized, age);
        _color.a = alpha;
        foreach (var digit in _digits)
        {
            digit.color = _color;
        }
    }
}
