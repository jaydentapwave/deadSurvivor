// 배낭의 아이템 하나(기획서 A1). 장착 시 X·Y는 왼쪽 위 좌표다. 대기 무기의 X는 대기칸 번호다.
public class BagItem
{
    // 저장된 아이템 번호(1부터)
    public int Uid { get; }
    public string ItemId { get; }
    // 등급 번호(Grade/grades.json 배열 순서)
    public int Exp { get; set; }
    public int Grade { get; set; }
    // 90° 회전 수 0~3
    public int Rotation { get; set; }
    public int X { get; set; }
    public int Y { get; set; }

    public BagItem(int uid, string itemId, int grade, int rotation, int x, int y)
    {
        Uid = uid;
        ItemId = itemId;
        Grade = grade;
        Rotation = rotation;
        X = x;
        Y = y;
    }

    public BagItem Clone() => new(Uid, ItemId, Grade, Rotation, X, Y) { Exp = Exp };
}
