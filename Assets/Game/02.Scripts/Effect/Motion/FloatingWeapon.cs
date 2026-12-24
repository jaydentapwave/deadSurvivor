using UnityEngine;

// 전투에서 쓰는 준비·발동 시계만 읽는다. 모드를 바꿔도 현재 공격의 같은 시점에서 보인다.
internal sealed class FloatingWeapon
{
    private readonly SpriteRenderer _body, _weapon, _trail;
    private readonly int _index;

    public FloatingWeapon(SpriteRenderer body, int index)
    {
        _body = body;
        _index = index;
        _weapon = Create("FloatingWeapon" + index);
        _trail = Create("WeaponEcho" + index);
        _trail.color = new Color(.6f, .94f, 1f, .34f);
    }

    private SpriteRenderer Create(string name)
    {
        var child = new GameObject(name) { layer = _body.gameObject.layer };
        child.transform.SetParent(_body.transform, false);
        var sprite = child.AddComponent<SpriteRenderer>();
        sprite.sharedMaterial = _body.sharedMaterial;
        return sprite;
    }

    public void Hide()
    {
        _weapon.enabled = _trail.enabled = false;
        _weapon.sprite = _trail.sprite = null;
    }

    public void Show(MemberCombatState state, SeolhwaMotionLibrary art, bool flipped, float clock,
        ViewRulesData projection, Vector2 floor)
    {
        var slot = state.AutoWeapons[_index + 1];
        var sprite = art.Weapon(slot.Item.Id);
        if (sprite == null)
        {
            Hide();
            return;
        }

        // 다른 무기의 타격에는 움직이지 않는다. 취소된 치유에도 잔상이 남지 않는다.
        float windup = 0;
        var targetOffset = slot.ReleaseOffset;
        foreach (var action in state.PendingActionList)
        {
            if (action.Weapon == slot && state.AttackMotion.IsPreparing)
            {
                targetOffset = action.Target != null ? action.Target.Position - floor : Vector2.zero;
                windup = Mathf.Clamp01(state.AttackMotion.Elapsed / state.AttackMotion.HitSeconds);
                break;
            }
        }
        float release = Mathf.SmoothStep(0f, 1f, slot.FiredSeconds / .14f);
        float strike = Mathf.Max(release, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.35f, 1f, windup)));
        float pull = Mathf.Sin(windup * Mathf.PI);
        float offset = _index - (state.AutoWeapons.Count - 2) * .5f;
        float wave = Mathf.Sin(clock * 3f + _index * 1.9f);
        var idle = new Vector2(-.86f + offset * .63f, 1.31f + offset * .38f + wave * .085f);
        float tilt = 24f - offset * 24f + wave * 5f;
        var end = Strike(slot.Item.Id, offset, out float turn, out float arc);
        var start = idle + new Vector2(-.2f, .18f) * pull;
        float sign = flipped ? -1f : 1f;
        if (strike > 0f && targetOffset != Vector2.zero)
        {
            var target = TargetInBodySpace(projection, floor, targetOffset);
            target.x *= sign;
            if (slot.Basic?.Mode == "melee")
            {
                // 창은 뒤쪽에서 적을 향해 찌르고, 무거운 날은 위에서 내려찍는다.
                // 끝에서 손잡이까지의 길이는 장비 시트의 피벗과 타격 시 크기를 기준으로 한다.
                var origin = slot.Item.Id == "spear" ? new Vector2(-.95f, 1.18f) : new Vector2(.22f, 2.05f);
                var axis = (target - origin).normalized;
                float length = slot.Item.Id == "spear" ? 1.06f : .84f;
                end = target - axis * length;
                turn = Mathf.Atan2(axis.y, axis.x) * Mathf.Rad2Deg - 90f;
            }
            else
            {
                var aim = target - end;
                turn += Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            }
        }
        int order = _body.sortingOrder + (strike > .42f ? 3 : -3) + _index;
        Draw(_weapon, sprite, order, sign, start, end, tilt, turn, arc, strike);
        _trail.enabled = release > .45f;
        if (_trail.enabled)
        {
            Draw(_trail, sprite, order - 1, sign, start, end, tilt, turn, arc, strike * .79f);
        }
    }

    private Vector2 TargetInBodySpace(ViewRulesData projection, Vector2 floor, Vector2 offset)
    {
        if (projection == null || !projection.HasFrame)
        {
            return offset;
        }
        var frame = projection.Frame;
        var target = IsoProjection.FloorToWorld(floor + offset, projection.WorldScale, projection.VisualTerrain);
        var center = target + TiltedViewMath.UprightOffset(24f / Const.PixelsPerUnit, projection.TiltDegrees);
        var body = _body.transform;
        var pixels = (Vector2)(frame.Project(center) - frame.Project(body.position));
        return body.InverseTransformVector(frame.PixelOffset(body.position, pixels));
    }

    // 그림의 손잡이를 기준으로, 오른쪽을 보는 자세에서 무기 끝의 궤적을 정한다.
    private static Vector2 Strike(string id, float lane, out float turn, out float arc)
    {
        float y = lane * .24f;
        switch (id)
        {
            case "spear":
                turn = -90; arc = .12f;
                return new Vector2(1.34f, .87f + y);
            case "greatsword":
            case "mace":
            case "axe":
                turn = -141; arc = .92f;
                return new Vector2(.89f, 1.03f + y);
            case "sword":
                turn = -105; arc = .4f;
                return new Vector2(1.07f, .77f + y);
            case "throwingknife":
                turn = -42; arc = .32f;
                return new Vector2(1.45f, 1.1f + y);
            case "shortbow":
            case "longbow":
            case "crossbow":
            case "repeater":
                turn = -5; arc = .23f;
                return new Vector2(.48f + lane * .3f, 1.61f + y);
            case "relic":
            case "censer":
            case "chalice":
            case "harp":
            case "lighthammer":
                turn = -15; arc = .18f;
                return new Vector2(lane * .86f, 1.94f + y);
            default:
                turn = -63; arc = .42f;
                return new Vector2(.63f + lane * .42f, 1.6f + y);
        }
    }

    private void Draw(SpriteRenderer renderer, Sprite sprite, int order, float sign, Vector2 start,
        Vector2 end, float tilt, float turn, float arc, float progress)
    {
        var pos = Vector2.Lerp(start, end, progress);
        pos.y += arc * 4f * progress * (1f - progress);
        float scale = .7f + .24f * progress;
        var pivot = renderer.transform;
        pivot.localPosition = new Vector3(sign * pos.x, pos.y, 0);
        pivot.localRotation = Quaternion.Euler(0f, 0f, sign * Mathf.Lerp(tilt, turn, progress));
        pivot.localScale = new Vector3(sign * scale, scale, 1f);
        renderer.sortingLayerID = _body.sortingLayerID;
        renderer.sortingOrder = order;
        renderer.sprite = sprite;
        renderer.enabled = true;
    }
}
