using UnityEngine;
using UnityEngine.EventSystems;

// 정비 화면 입력의 대상 찾기(기획서 C절): 이벤트 레이캐스트가 맞힌 오브젝트에서 가방 칸 또는 상점의 대원 탭을 찾는다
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
