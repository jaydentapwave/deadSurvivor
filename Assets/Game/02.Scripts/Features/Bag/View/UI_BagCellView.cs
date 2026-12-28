using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 가방 칸 하나(기획서 C절 V3). 그리기와 입력 사실 보고만 한다: 누름(칸의 Uid, 빈 칸 −1), 드래그 없이 떼면 탭, 드래그 중·드래그 놓기는 손가락 밑 대상
public class UI_BagCellView : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] private Sprite[] cellArt;
    [SerializeField] private Image background;
    [SerializeField] private Image border;
    [SerializeField] private Text labelText;
    [SerializeField] private Color emptyColor = new(0.55f, 0.45f, 0.32f, 0.6f);
    [SerializeField] private Color itemColor = new(0.85f, 0.76f, 0.58f, 1f);
    [SerializeField] private Color pickedColor = new(1f, 0.93f, 0.6f, 1f);
    [SerializeField] private Color validColor = new(0.35f, 0.8f, 0.35f, 1f);
    [SerializeField] private Color invalidColor = new(0.85f, 0.3f, 0.25f, 1f);
    [SerializeField] private Color downTint = new(0.45f, 0.45f, 0.45f, 1f);

    private UI_BagView _owner;
    private int _uid = -1;
    private UI_ItemIconView _iconView;

    private BagCellDisplay _display;
    private BagCellDisplay _pressed;
    private UI_ItemIconView _ghost;
    private Sprite _gradeBorder;
    [SerializeField] private RectTransform anchorFlag;
    private bool _canDrag;
    private bool _lootCell;

    public int Uid => _uid;
    public BagCellMark Mark => _display.Mark;
    public Graphic Background => background;

    public BagTarget Target { get; private set; }

    public void Bind(UI_BagView owner, int member, int x, int y)
    {
        _owner = owner;
        _lootCell = LabProfile.Free && owner.GetComponentInParent<UI_ShopView>(true) != null;
        background.raycastPadding = Vector4.one * -2f;
        Target = BagTarget.Cell(member, x, y);
    }

    public void UpdateUI(BagCellDisplay display, bool isDown, bool caravan = false)
    {
        // 비활성 정비 화면도 Presenter가 먼저 갱신하므로 Awake에 기대지 않는다.
        if (_iconView == null)
        {
            _iconView = ItemIconUtils.Create(transform);
            _gradeBorder = border.sprite;
            _iconView.JoinBagCells = _lootCell;
        }

        if (_canDrag && !display.IsPicked) EndDrag();
        _display = display;
        _uid = display.Uid;
        var hasItem = display.Uid >= 0;
        var preview = display.Mark != BagCellMark.None;
        if (_lootCell)
        {
            if (hasItem)
            {
                background.sprite = null;
                background.color = display.IsPicked ? CaravanUi.Teal : new Color32(66, 49, 47, 255);
            }
            else ForestLootUi.Skin(background, _owner.ActiveLootBag ? "lit" : "cell");
            if (isDown) background.color *= downTint;
        }
        else if (caravan)
        {
            Color fill = display.IsPicked ? CaravanUi.Teal : hasItem ? CaravanUi.Tile : CaravanUi.Slate;
            CaravanUi.Panel(background, isDown ? fill * downTint : fill);
        }
        else
        {
            background.sprite = cellArt[(int)BagCellArt.Resolve(display)];
            background.color = isDown ? downTint : Color.white;
        }
        border.gameObject.SetActive(hasItem || preview);
        border.sprite = preview ? null : _gradeBorder;
        border.color = display.Mark switch
        {
            BagCellMark.Valid => caravan ? CaravanUi.Mint : validColor,
            BagCellMark.ConditionMissing => Color.yellow,
            BagCellMark.Merge => CaravanUi.Gold,
            BagCellMark.Invalid => invalidColor,
            _ => isDown ? display.GradeColor * downTint : display.GradeColor
        };
        if (_lootCell) StyleLootCell(display, hasItem, preview);
        labelText.text = display.Label;
        labelText.enabled = display.Icon == null;
        ShowAnchorFlag(display.IsAnchor);
        _iconView.UpdateUI(display.Icon, display.Rotation, display.IconUv,
            isDown ? downTint : Color.white);
    }

    private void StyleLootCell(BagCellDisplay display, bool hasItem, bool preview)
    {
        // 등급 선은 직사각형 장비의 바깥에만 남기고 안쪽 칸은 이어 붙인다.
        var rect = background.rectTransform;
        if (!hasItem && !preview)
        {
            rect.offsetMin = Vector2.one * .48f;
            rect.offsetMax = -rect.offsetMin;
            return;
        }
        border.transform.SetAsFirstSibling();
        border.sprite = null;
        border.rectTransform.offsetMin = border.rectTransform.offsetMax = Vector2.zero;
        if (display.Mark == BagCellMark.Valid) border.color = new Color32(129, 240, 195, 255);
        if (preview)
        {
            background.sprite = null;
            background.color = Color.Lerp(new Color32(19, 22, 28, 255), border.color, .31f);
        }
        else border.color = Color.Lerp(border.color, new Color32(118, 82, 57, 255), .38f);
        var uv = display.IconUv;
        rect.offsetMin = new Vector2(!hasItem || uv.xMin <= .001f ? .65f : 0,
            !hasItem || uv.yMin <= .001f ? .65f : 0);
        rect.offsetMax = new Vector2(!hasItem || uv.xMax >= .999f ? -.65f : 0,
            !hasItem || uv.yMax >= .999f ? -.65f : 0);
    }

    private void ShowAnchorFlag(bool visible)
    {
        if (visible && anchorFlag == null)
        {
            var badge = new GameObject("AnchorFlag", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            anchorFlag = badge.rectTransform;
            anchorFlag.SetParent(transform, false);
            anchorFlag.anchorMin = anchorFlag.anchorMax = anchorFlag.pivot = new Vector2(0, 1);
            anchorFlag.anchoredPosition = new Vector2(1, -1);
            anchorFlag.sizeDelta = _lootCell ? new Vector2(6, 7) : new Vector2(11, 12);
            badge.color = CaravanUi.Ink;
            badge.raycastTarget = false;
            Stripe("Pole", .2f, .12f, .35f, .88f, CaravanUi.Cream);
            Stripe("Cloth", .34f, .51f, .86f, .86f, CaravanUi.Gold);
        }
        if (anchorFlag == null) return;
        if (visible) anchorFlag.SetAsLastSibling();
        anchorFlag.gameObject.SetActive(visible);

        void Stripe(string id, float left, float bottom, float right, float top, Color color)
        {
            var image = new GameObject(id, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var rect = image.rectTransform;
            rect.SetParent(anchorFlag, false);
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            image.color = color;
            image.raycastTarget = false;
        }
    }

    // 빈 칸이면 −1(Presenter가 이번 누름의 뜻을 새로 정한다)
    public void OnPointerDown(PointerEventData eventData)
    {
        _pressed = _display;
        _owner.ReportPressed(_uid);
        _canDrag = _uid >= 0 && _display.IsPicked;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (_pressed.Uid < 0 || _pressed.Uid != _uid) return;
        _owner.ReportDragStarted(_uid);
        _canDrag = _display.IsPicked;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!_canDrag) return;
        if (_pressed.Icon != null)
        {
            var canvas = background.canvas.rootCanvas;
            var parent = (RectTransform)canvas.transform;
            if (_ghost == null)
            {
                _ghost = ItemIconUtils.Create(parent);
                var size = ItemIconUtils.GetSize(_pressed.Icon, _pressed.Rotation);
                var rect = _ghost.rectTransform;
                rect.anchorMin = rect.anchorMax = parent.pivot;
                rect.pivot = new Vector2((_pressed.Offset.x + .5f) / size.x, 1 - (_pressed.Offset.y + .5f) / size.y);
                var cellSize = ((RectTransform)transform).rect.size;
                if (Target.Member == BagModel.WaitingMember) cellSize = Vector2.one * 22f;
                rect.sizeDelta = Vector2.Scale(cellSize, size)
                    * (transform.lossyScale.x / parent.lossyScale.x);
                _ghost.UpdateUI(_pressed.Icon, _pressed.Rotation, new Rect(0, 0, 1, 1), Color.white);
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position, eventData.pressEventCamera, out var point);
            _ghost.rectTransform.anchoredPosition = point;
        }
        _owner.ReportDragged(BagPointerUtils.FindTarget(eventData, _pressed.Offset));
    }

    private void OnApplicationFocus(bool focused) { if (!focused) CancelPointer(); }
    private void OnRectTransformDimensionsChange() => CancelPointer();
    private void CancelPointer()
    {
        if (!_canDrag) return;
        EndDrag();
        _pressed.Uid = -1;
        _owner?.ReportDragged(null);
    }
    private void OnDisable() => EndDrag();

    private void EndDrag()
    {
        _canDrag = false;
        if (_ghost == null) return;
        _ghost.gameObject.SetActive(false);
        Destroy(_ghost.gameObject);
        _ghost = null;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (_pressed.Uid == -1 && _uid >= 0) return;
        if (eventData.dragging)
        {
            if (_canDrag) _owner.ReportDropped(BagPointerUtils.FindTarget(eventData, _pressed.Offset));
            EndDrag();
            return;
        }

        _owner.ReportTapped(Target);
    }
}

public enum BagCellMark
{
    None,
    // 미리보기 가능(초록)
    Valid,
    // 미리보기 불가(빨강)
    Invalid,
    ConditionMissing,
    Merge,
}

// 칸 하나의 표시 값. IconUv는 회전한 전체 그림에서 이 칸의 영역, Label은 그림이 없을 때 첫 칸만.
public struct BagCellDisplay
{
    internal static void MarkAnchor(ItemRepository items, System.Collections.Generic.IReadOnlyList<BagItem> bag, System.Collections.Generic.IList<BagCellDisplay> cells)
    {
        var (slot, index) = items.Anchor(bag);
        if (slot < 0) return;
        var cell = cells[index];
        cell.IsAnchor = true;
        cells[index] = cell;
    }
    public int Uid;
    public Vector2Int Offset;
    public string Label;
    public bool IsAnchor;
    public Color GradeColor;
    public BagCellMark Mark;
    public bool IsPicked;
    public Sprite Icon;
    public Rect IconUv;
    public int Rotation;
}
