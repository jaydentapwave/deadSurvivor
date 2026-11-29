using UnityEngine;

public static class StageLaneMath
{
    public static Vector2 ClampToLane(Vector2 position, Rect lane) =>
        new(Mathf.Clamp(position.x, lane.xMin, lane.xMax), Mathf.Clamp(position.y, lane.yMin, lane.yMax));

    public static Rect FloorBounds(StageData stage, float unitScale, float edge) =>
        Rect.MinMaxRect(stage.xMin / unitScale + edge, stage.laneZMin / unitScale,
            stage.xMax / unitScale - edge, stage.laneZMax / unitScale);
}
