using UnityEngine;
using Screen = UnityEngine.Device.Screen;

// 장식과 F12 명령 입력·선 층만 화면 끝까지 넓힌다. 카드·버튼은 안전 영역 안에 둔다.
public class UI_SafeAreaBleed : MonoBehaviour
{
    [SerializeField] private bool left;
    [SerializeField] private bool bottom;
    [SerializeField] private bool right;
    [SerializeField] private bool top;
    private RectTransform _rect;
    private Canvas _canvas;

    private void Awake()
    {
        _rect = (RectTransform)transform;
        _canvas = GetComponentInParent<Canvas>().rootCanvas;
    }

    private void LateUpdate()
    {
        if (_canvas.scaleFactor <= 0 || Screen.width <= 0 || Screen.height <= 0) return;
        var inset = SafeAreaLayout.Bleed(new Vector2(Screen.width, Screen.height),
            UI_SafeAreaPanel.CurrentSafeArea, _canvas.scaleFactor, left, bottom, right, top);
        _rect.offsetMin = new Vector2(-inset.x, -inset.y);
        _rect.offsetMax = new Vector2(inset.z, inset.w);
    }
}
