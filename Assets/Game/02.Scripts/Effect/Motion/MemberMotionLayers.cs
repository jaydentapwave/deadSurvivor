using UnityEngine;

// 몸은 전신 한 장이다. 장비 스프라이트와 장비 자체의 보정 Transform은 프레임 재생이 건드리지 않는다.
[DisallowMultipleComponent]
public sealed class MemberMotionLayers : MonoBehaviour
{
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private Transform weaponPivot;
    [SerializeField] private SpriteRenderer weapon;
    [SerializeField] private SpriteRenderer foreground;
    public SpriteRenderer Weapon => weapon;

    public static MemberMotionLayers Create(SpriteRenderer target)
    {
        var layers = target.gameObject.AddComponent<MemberMotionLayers>();
        layers.body = target;
        layers.weaponPivot = Child(target.transform, "WeaponPivot");
        layers.weapon = Child(layers.weaponPivot, "Weapon").gameObject.AddComponent<SpriteRenderer>();
        layers.foreground = Child(target.transform, "Foreground").gameObject.AddComponent<SpriteRenderer>();
        return layers;
    }

    private static Transform Child(Transform parent, string childName)
    {
        var child = new GameObject(childName) { layer = parent.gameObject.layer };
        child.transform.SetParent(parent, false);
        return child.transform;
    }

    public void Show(MemberMotionSet.Pose pose, bool flipped, float weaponTurn = 0f)
    {
        body.sprite = pose.Body;
        body.flipX = flipped;
        var sign = flipped ? -1 : 1;
        var grip = pose.GripPixels / pose.Body.pixelsPerUnit;
        weaponPivot.localPosition = new Vector3(sign * grip.x, grip.y, 0);
        weaponPivot.localRotation = Quaternion.Euler(0, 0, sign * (pose.Angle + weaponTurn));
        weaponPivot.localScale = new Vector3(sign, 1, 1);
        weapon.sortingLayerID = body.sortingLayerID;
        weapon.sortingOrder = body.sortingOrder + (pose.InFront ? 1 : -1);
        weapon.enabled = !pose.HideWeapon;
        foreground.sprite = pose.Foreground;
        foreground.enabled = pose.Foreground != null && weapon.enabled && weapon.sprite != null;
        foreground.flipX = flipped;
        foreground.sortingLayerID = body.sortingLayerID;
        foreground.sortingOrder = body.sortingOrder + 2;
    }

    public void SetTint(Color color)
    {
        body.color = weapon.color = foreground.color = color;
    }

    public void Hide()
    {
        weapon.enabled = false;
        foreground.enabled = false;
    }
}
