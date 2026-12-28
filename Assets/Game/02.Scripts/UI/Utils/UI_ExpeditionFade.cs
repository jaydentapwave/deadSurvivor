using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

// 출정 한 번 동안만 두 장면 위에 같은 색을 유지한다.
internal static class UI_ExpeditionFade
{
    public static async UniTask PlayAsync(RectTransform source, Action enter)
    {
        var root = new GameObject("ExpeditionFade", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        UnityEngine.Object.DontDestroyOnLoad(root);
        try
        {
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            var veil = ExpeditionUi.Box(root.transform, "Veil", 0, 0, 1, 1).gameObject.AddComponent<Image>();
            veil.color = new Color32(10, 13, 18, 0);
            veil.raycastTarget = true;
            await FadeAsync(veil, 0, 1, .22f);
            // 완전히 덮은 프레임을 그린 뒤에만 동기 장면 로드를 요청한다.
            await UniTask.NextFrame();
            if (source == null) return;
            enter();
            await UniTask.NextFrame();
            await FadeAsync(veil, 1, 0, .34f);
        }
        finally
        {
            if (root != null) UnityEngine.Object.Destroy(root);
        }
    }

    private static async UniTask FadeAsync(Image veil, float from, float to, float duration)
    {
        float elapsed = 0;
        var tint = veil.color;
        while (elapsed < duration)
        {
            await UniTask.NextFrame();
            if (veil == null) return;
            // 장면 로드로 길어진 한 프레임이 페이드 전체를 건너뛰지 않게 한다.
            elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
            tint.a = Mathf.SmoothStep(from, to, elapsed / duration);
            veil.color = tint;
        }
    }
}
