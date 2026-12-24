using System.Collections.Generic;
using UnityEngine;

// 지금 보이는 피해 숫자를 만든 순서로 든다(앞 = 가장 오래된 것). 나이는 숫자와 같은 자리에 둔다
public class DamageNumberViewRegistry
{
    private readonly List<DamageNumberEntry> _entryList = new();

    public IReadOnlyList<DamageNumberEntry> EntryList => _entryList;
    public int Count => _entryList.Count;

    public void Register(DamageNumberEntry entry) => _entryList.Add(entry);

    public void Unregister(int index) => _entryList.RemoveAt(index);
}

public class DamageNumberEntry
{
    public DamageNumberView View { get; }
    // 피격 지점과 몸 높이는 고정하고, 숫자의 시작 자리는 현재 투영에 맞춘다.
    public Vector3 StartPosition { get; internal set; }
    public float HeadHeight { get; }
    public Vector3 AnchorPosition { get; }
    public float Age { get; set; }
    public int MonsterId { get; }
    public bool Emphasized { get; }

    public DamageNumberEntry(DamageNumberView view, Vector3 startPosition, Vector3 anchorPosition, int monsterId = -1, float headHeight = 0f, bool emphasized = false)
    {
        View = view;
        StartPosition = startPosition;
        AnchorPosition = anchorPosition;
        MonsterId = monsterId;
        HeadHeight = headHeight;
        Emphasized = emphasized;
    }
}
