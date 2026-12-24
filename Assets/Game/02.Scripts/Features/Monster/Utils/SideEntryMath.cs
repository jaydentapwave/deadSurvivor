public static class SideEntryMath
{
    public static string Side(string side, int index) => side switch
    {
        "both" => index % 2 == 0 ? "right" : "left",
        "threeSides" => (index % 3) switch { 0 => "right", 1 => "left", _ => "bottom" },
        _ => side
    };
}
