using UnityEngine;

public sealed class UI_ShopMemberTabView : MonoBehaviour
{
    public int Member => transform.GetSiblingIndex();
}
