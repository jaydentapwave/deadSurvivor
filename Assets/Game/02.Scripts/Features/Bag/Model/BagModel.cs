using System;
using System.Collections.Generic;
using R3;

// 출전 대원의 가방(기획서 A1). 대기품은 장착 목록에서 제외한다. 바뀔 때마다 BagService가 Version을 1 올린다.
// 미리보기·자동 장착 계획은 CreateCopy로 만든 복사본에 같은 규칙을 적용해 본다
public class BagModel : IDisposable
{
    public const int WaitingCapacity = 10;
    public const int WaitingMember = -1;
    // 공용 아이템의 X는 보관 칸 번호다. 항목을 빼도 다른 칸은 움직이지 않는다.
    private readonly List<BagItem> _waiting = new();
    public IReadOnlyList<BagItem> Waiting => _waiting;
    internal void AddWaiting(BagItem item) => _waiting.Add(item);
    internal void RemoveWaiting(BagItem item) => _waiting.Remove(item);
    internal void ClearWaiting()
    {
        _waiting.Clear();
        IncrementVersion();
    }
    public BagItem WaitingAt(int index) => _waiting.Find(w => w.X == index);
    private readonly List<List<BagItem>> _bagList = new();
    private readonly ReactiveProperty<int> _version = new(0);

    public ReadOnlyReactiveProperty<int> Version => _version;
    public int MemberCount => _bagList.Count;
    public int NextUid { get; private set; } = 1;

    // 대원 가방 목록. 순서 번호 = 장착 목록 순서 = F3 아이템 칸 번호(A2)
    public IReadOnlyList<BagItem> GetBag(int member) => _bagList[member];

    // 그 Uid의 아이템. member = 가방 주인. 찾지 못하면 null
    public BagItem FindItem(int uid, out int member)
    {
        for (var i = 0; i < _bagList.Count; i++)
        {
            foreach (var item in _bagList[i])
            {
                if (item.Uid == uid)
                {
                    member = i;
                    return item;
                }
            }
        }

        member = -1;
        return null;
    }

    public BagItem FindGear(int uid, out int owner) =>
        FindItem(uid, out owner) ?? _waiting.Find(w => w.Uid == uid);

    // 대원 수만큼 빈 가방을 만들고 다음 번호를 설정한다
    public void Reset(int memberCount, int nextUid = 1)
    {
        _waiting.Clear();
        _bagList.Clear();
        for (var i = 0; i < memberCount; i++)
        {
            AddBag();
        }

        NextUid = nextUid;
    }

    public void AddBag() => _bagList.Add(new List<BagItem>());

    public int TakeUid() => NextUid++;

    public void AddToBag(int member, BagItem item) => _bagList[member].Add(item);


    // 대원의 가방에서 뺀다
    public void RemoveItem(BagItem item)
    {
        foreach (var bag in _bagList)
        {
            if (bag.Remove(item))
            {
                return;
            }
        }

    }

    public void IncrementVersion() => _version.Value++;

    // 아이템까지 깊은 복사(Version은 0부터). 쓴 쪽이 Dispose한다
    public BagModel CreateCopy()
    {
        var copy = new BagModel();
        foreach (var bag in _bagList)
        {
            var bagCopy = new List<BagItem>(bag.Count);
            foreach (var item in bag)
            {
                bagCopy.Add(item.Clone());
            }

            copy._bagList.Add(bagCopy);
        }

        foreach (var item in Waiting) copy.AddWaiting(item.Clone());
        copy.NextUid = NextUid;
        return copy;
    }

    public void Dispose() => _version.Dispose();
}
