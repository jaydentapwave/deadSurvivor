using UnityEngine;

// 강한 적·공격 중인 적의 HP 막대(바탕·채움 두 장, 정렬 55, F6 기획서 E절). 풀에서 꺼낸다.
public class MonsterHpBarView : MonoBehaviour
{
    [SerializeField] private SpriteRenderer backRenderer;
    [SerializeField] private SpriteRenderer fillRenderer;

    public void Initialize(Sprite frame, Sprite fill, Vector2 fillSize)
    {
        var offset = new Vector2(-fillSize.x * .5f, 0);
        UiBarUtils.Initialize(backRenderer, fillRenderer, frame, fill, fillSize, offset, Color.white, Color.white);
        fillRenderer.transform.localScale = Vector3.one;
    }

    public void UpdateView(Vector3 worldPosition, float hpRatio)
    {
        transform.localPosition = worldPosition;
        fillRenderer.transform.localScale = new Vector3(Mathf.Clamp01(hpRatio), 1f, 1f);
    }
}
