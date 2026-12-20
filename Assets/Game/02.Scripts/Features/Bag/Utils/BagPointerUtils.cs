using UnityEngine;
using UnityEngine.EventSystems;

// 포인터가 가리키는 배낭 칸에서 잡은 칸의 차이를 빼 놓기 원점을 구한다.
public static class BagPointerUtils
{
    public static BagTarget Origin(BagTarget cell, Vector2Int offset) =>
        BagTarget.Cell(cell.Member, cell.X - offset.x, cell.Y - offset.y);

    public static BagTarget? FindTarget(PointerEventData eventData, Vector2Int offset)
    {
        var cell = eventData.pointerCurrentRaycast.gameObject?.GetComponentInParent<UI_BagCellView>();
        return cell == null ? null : Origin(cell.Target, offset);
    }
}
