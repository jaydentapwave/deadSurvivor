using UnityEngine.UI;

// 카드의 글자 사이 빈 부분도 포인터를 받는다.
[UnityEngine.RequireComponent(typeof(UnityEngine.CanvasRenderer))]
public class UI_CommandHitArea : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper vh) => vh.Clear();
}
