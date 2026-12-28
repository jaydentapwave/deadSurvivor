using System.Collections.Generic;
using R3;
using UnityEngine;

// 대원 하나의 4×4 가방(기획서 C절 V3). 칸은 줄 순서(index = y × 폭 + x). 칸의 입력 사실을 모아 Presenter에 올린다
public class UI_BagView : MonoBehaviour
{
    [SerializeField] private UI_BagCellView[] cellViews;

    private readonly Subject<int> _dragStarted = new();
    public Observable<int> DragStarted => _dragStarted;
    public void ReportDragStarted(int uid) => _dragStarted.OnNext(uid);

    private readonly Subject<int> _pressed = new();
    private readonly Subject<BagTarget> _tapped = new();
    private readonly Subject<BagTarget?> _dragged = new();
    private readonly Subject<BagTarget?> _dropped = new();

    // 칸을 누름(아이템 Uid, 빈 칸 −1)
    public Observable<int> Pressed => _pressed;
    // 드래그 없이 뗌(그 칸)
    public Observable<BagTarget> Tapped => _tapped;
    // 드래그 중 손가락 밑 대상(없으면 null)
    public Observable<BagTarget?> Dragged => _dragged;
    // 드래그를 끝내고 뗀 곳의 대상(없으면 null)
    public Observable<BagTarget?> Dropped => _dropped;
    internal bool ActiveLootBag { get; set; }
    public int CellCount => cellViews.Length;
    public UnityEngine.UI.Graphic GetCellGraphic(int index) => cellViews[index].Background;

    internal event System.Action<UI_InventoryClearView> ClearRequested;
    private UI_InventoryClearView _clear;

    public UI_BagView CreateInventory(RectTransform parent, int columns)
    {
        var row = parent.gameObject.AddComponent<UI_BagView>();
        row._clear = new UI_InventoryClearView(parent, dialog => ClearRequested?.Invoke(dialog));
        int count = BagModel.WaitingCapacity;
        row.cellViews = new UI_BagCellView[count];
        for (int i = 0; i < count; i++)
        {
            var cell = Instantiate(cellViews[0], parent, false);
            row.cellViews[i] = cell;
            var rect = (RectTransform)cell.transform;
            int rows = Mathf.CeilToInt((float)count / columns);
            int rowIndex = rows - 1 - i / columns;
            rect.anchorMin = new Vector2((i % columns + .045f) / columns, (rowIndex + .045f) / rows);
            rect.anchorMax = new Vector2((i % columns + .955f) / columns, (rowIndex + .955f) / rows);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        row.Initialize(BagModel.WaitingMember, count);
        return row;
    }

    public void Initialize(int member, int width)
    {
        for (var i = 0; i < cellViews.Length; i++)
        {
            cellViews[i].Bind(this, member, i % width, i / width);
        }
    }

    private void OnDestroy()
    {
        _dragStarted.Dispose();
        _pressed.Dispose();
        _tapped.Dispose();
        _dragged.Dispose();
        _dropped.Dispose();
    }

    public void ReportPressed(int uid) => _pressed.OnNext(uid);

    public void ReportTapped(BagTarget target) => _tapped.OnNext(target);

    public void ReportDragged(BagTarget? target) => _dragged.OnNext(target);

    public void ReportDropped(BagTarget? target) => _dropped.OnNext(target);

    // cellList는 칸 순서. isDown = 쓰러진 대원(어둡게)
    public void UpdateUI(IReadOnlyList<BagCellDisplay> cellList, bool isDown, bool caravan = false)
    {
        bool occupied = false;
        for (var i = 0; i < cellViews.Length && i < cellList.Count; i++)
        {
            cellViews[i].UpdateUI(cellList[i], isDown, caravan);
            occupied |= cellList[i].Uid > 0;
        }
        _clear?.SetAvailable(occupied);
    }
}
