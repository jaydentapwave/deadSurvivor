using System.Collections.Generic;
using UnityEngine;

public readonly struct CommandCapsule
{
    public readonly Vector2 Foot, Head;
    public readonly int Id;
    public readonly bool Monster;
    public CommandCapsule(Vector2 foot, Vector2 head, int id, bool monster)
    {
        Foot = foot; Head = head; Id = id; Monster = monster;
    }
    public Vector2 Center => (Foot + Head) * .5f;
}

public enum CommandPreview { Tap, Cancel, Attack, Heal, Guard, Move }

public static class CommandPickMath
{
    public static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        var edge = b - a;
        float t = edge.sqrMagnitude == 0 ? 0 : Mathf.Clamp01(Vector2.Dot(point - a, edge) / edge.sqrMagnitude);
        return Vector2.Distance(point, a + t * edge);
    }

    // 목록은 살아 있는 몬스터 생성 순서, 그 뒤 살아 있는 대원 편성 순서다.
    private static int Closest(IReadOnlyList<CommandCapsule> candidates, Vector2 px, float radius, bool membersOnly)
    {
        int best = -1;
        float min = float.PositiveInfinity;
        for (int i = 0; i < candidates.Count; i++)
        {
            var candidate = candidates[i];
            if (membersOnly && candidate.Monster) continue;
            float distance = DistanceToSegment(px, candidate.Foot, candidate.Head);
            if (distance <= radius && distance < min) { min = distance; best = i; }
        }
        return best;
    }

    public static int PickMember(IReadOnlyList<CommandCapsule> candidates, Vector2 px, float radius)
    {
        int index = Closest(candidates, px, radius, true);
        return index < 0 ? -1 : candidates[index].Id;
    }

    public static CommandPreview ResolveRelease(IReadOnlyList<CommandCapsule> candidates, Vector2 down, Vector2 px,
        float minDrag, float radius, bool overHud, int owner, CommandKind allyKind, out int id)
    {
        id = -1;
        if (Vector2.Distance(down, px) < minDrag) return CommandPreview.Tap;
        if (overHud) return CommandPreview.Cancel;
        int index = Closest(candidates, px, radius, false);
        if (index < 0) return CommandPreview.Move;
        var target = candidates[index];
        id = target.Id;
        if (target.Monster) return CommandPreview.Attack;
        if (id == owner) return CommandPreview.Cancel;
        return allyKind == CommandKind.Heal ? CommandPreview.Heal : CommandPreview.Guard;
    }

    public static Vector2 ClampToZone(Vector2 pos, Rect zone) =>
        new(Mathf.Clamp(pos.x, zone.xMin, zone.xMax), Mathf.Clamp(pos.y, zone.yMin, zone.yMax));
}
