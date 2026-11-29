using UnityEngine;

public static class SideFacingMath
{
    public static bool IsFlipped(bool lastFlipped, float dx, float minMove) =>
        Mathf.Abs(dx) <= minMove ? lastFlipped : dx < 0;

    public static SpriteFacing Facing(SpriteFacing previous, float dx, float minMove) =>
        new(FacingDirection.Right, IsFlipped(previous.IsFlipped, dx, minMove));
}
