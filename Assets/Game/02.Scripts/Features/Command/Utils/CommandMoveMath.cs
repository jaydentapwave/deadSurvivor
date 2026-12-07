using UnityEngine;

public static class CommandMoveMath
{
    public static float StopDistance(CommandKind kind, float shortestRange, CommandRulesData rules, float scale)
    {
        if (kind == CommandKind.Move) return 0f;
        if (kind == CommandKind.Guard) return rules.guardMeters / scale;
        return float.IsPositiveInfinity(shortestRange) ? rules.fallbackEngageMeters / scale : shortestRange * rules.engageRatio;
    }

    public static bool IsEngaged(Vector2 pos, Vector2 target, float stop) => Vector2.Distance(pos, target) <= stop;

    public static Vector2 StepToward(Vector2 pos, Vector2 target, float stop, float step, Rect zone)
    {
        if (IsEngaged(pos, target, stop)) return pos;
        var goal = target + (pos - target).normalized * stop;
        return Vector2.MoveTowards(pos, CommandPickMath.ClampToZone(goal, zone), step);
    }
}
