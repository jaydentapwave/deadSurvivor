public readonly struct BagTarget
{
    public int Member { get; }
    public int X { get; }
    public int Y { get; }

    private BagTarget(int member, int x, int y) => (Member, X, Y) = (member, x, y);
    public static BagTarget Cell(int member, int x, int y) => new(member, x, y);
    public bool IsSame(BagTarget other) => Member == other.Member && X == other.X && Y == other.Y;
}
