using UnityEngine;

public static class SideCameraMath
{
    public static readonly float TanHalfFov = Mathf.Tan(10f * Mathf.Deg2Rad);

    public static float Distance(float baseDistance, float fitWidthMeters, float aspect) =>
        Mathf.Max(baseDistance, fitWidthMeters / (2f * TanHalfFov * aspect));

    public static float ScreenShift(float tiltDegrees, float distance, float focusHeight, float focusScreenY)
    {
        float tilt = tiltDegrees * Mathf.Deg2Rad;
        float depth = distance + focusHeight * Mathf.Sin(tilt);
        return -focusHeight * Mathf.Cos(tilt) - (focusScreenY - .5f) * 2f * TanHalfFov * depth;
    }

    public static float FocusX(float anchorX, float xMin, float xMax, float halfW) =>
        xMax - xMin < 2f * halfW ? (xMin + xMax) * .5f : Mathf.Clamp(anchorX, xMin + halfW, xMax - halfW);
}
