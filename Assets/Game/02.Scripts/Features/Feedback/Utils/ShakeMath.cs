using UnityEngine;

// 카메라 흔들림 순수 계산(F6 기획서 D절). 난수를 쓰지 않는다
public static class ShakeMath
{
    // 프레임마다 번갈아 쓰는 방향(축마다 ±1)
    private static readonly Vector2Int[] Directions =
    {
        new(1, 1), new(-1, -1), new(1, -1), new(-1, 1),
    };

    // 축마다 round(amplitudePx × 남은 시간 ÷ seconds) 픽셀, 1/PPU 유닛 배수. 남은 시간이 0 이하면 0
    public static Vector2 GetOffset(float remaining, float seconds, int amplitudePx, int step)
    {
        return (Vector2)GetScreenPixels(remaining, seconds, amplitudePx, step, 540) / Const.PixelsPerUnit;
    }

    public static Vector2Int GetScreenPixels(float remaining, float seconds, int amplitudePx, int step, int screenHeight)
    {
        if (remaining <= 0f || seconds <= 0f)
        {
            return Vector2Int.zero;
        }

        var pixels = Mathf.RoundToInt(amplitudePx * (screenHeight / 540f) * Mathf.Clamp01(remaining / seconds));
        var direction = Directions[((step % Directions.Length) + Directions.Length) % Directions.Length];
        return direction * pixels;
    }

    // 지난 시작에서 minInterval이 지났는가
    public static bool CanStart(float now, float lastStart, float minInterval) => now - lastStart >= minInterval;
}
