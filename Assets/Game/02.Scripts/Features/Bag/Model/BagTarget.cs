public readonly struct BagTarget
{
    public int Member { get; }
    public int X { get; }
    public int Y { get; }

    // 드래그는 무기의 왼쪽 위와 실제 손가락 아래 칸이 다를 수 있다.
    public int? HoverUid { get; }
    private BagTarget(int member, int x, int y, int? hoverUid = null) =>
        (Member, X, Y, HoverUid) = (member, x, y, hoverUid);
    public BagTarget Hover(int uid) => new(Member, X, Y, uid);
    public static BagTarget Cell(int member, int x, int y) => new(member, x, y);
    public bool IsSame(BagTarget other) => Member == other.Member && X == other.X && Y == other.Y && HoverUid == other.HoverUid;
}
