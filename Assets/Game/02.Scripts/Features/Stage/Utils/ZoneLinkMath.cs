public static class ZoneLinkMath
{
    public static bool IsAdjacent(ZoneData from, ZoneData to) =>
        to.x == from.x + from.length || from.x == to.x + to.length;
}
