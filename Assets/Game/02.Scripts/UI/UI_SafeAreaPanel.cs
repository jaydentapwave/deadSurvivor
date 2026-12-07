using UnityEngine;
using Screen = UnityEngine.Device.Screen;

// Canvas 루트 아래 안전 영역 판넬(기획서 I절). 가장자리 UI는 이 판넬에 앵커한다. 화면 크기·safeArea가 바뀌면 다시 맞춘다.
public class UI_SafeAreaPanel : MonoBehaviour
{
    [SerializeField] private RectTransform panel;

#if UNITY_EDITOR
    public static Rect? EditorSafeAreaOverride;
#endif
    public static Rect CurrentSafeArea
    {
        get
        {
#if UNITY_EDITOR
            if (EditorSafeAreaOverride.HasValue)
            {
                return EditorSafeAreaOverride.Value;
            }
#endif
            return Screen.safeArea;
        }
    }

    // Last area measured by the Game view during its own frame. Editor callbacks can see another window.
    public Rect AppliedSafeArea => _appliedSafeArea;
    private Rect _appliedSafeArea;
    private Vector2Int _appliedScreenSize;

    private void Awake() => Apply();

    private void Update()
    {
        if (CurrentSafeArea != _appliedSafeArea || Screen.width != _appliedScreenSize.x || Screen.height != _appliedScreenSize.y)
        {
            Apply();
        }
    }

    public void Apply()
    {
        // Resolution is briefly zero while the active display changes orientation.
        if (Screen.width <= 0 || Screen.height <= 0) return;
        _appliedSafeArea = CurrentSafeArea;
        _appliedScreenSize = new Vector2Int(Screen.width, Screen.height);
        var (anchorMin, anchorMax) = SafeAreaLayout.Calculate(_appliedScreenSize, _appliedSafeArea);
        panel.anchorMin = anchorMin;
        panel.anchorMax = anchorMax;
        panel.anchoredPosition = Vector2.zero;
        panel.sizeDelta = Vector2.zero;
    }
}
