public static class SideEntryMath
{
    public static string Side(string side, int index) =>
        side == "both" ? (index % 2 == 0 ? "right" : "left") : side;
}
