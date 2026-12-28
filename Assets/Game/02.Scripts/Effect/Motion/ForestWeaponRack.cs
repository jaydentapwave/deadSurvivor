using System.Collections.Generic;
using UnityEngine;

// Only the sprite moves. Keep the character's hand, floor and combat clocks untouched.
internal sealed class ForestWeaponRack
{
    private readonly List<Arm> _armList = new();
    private readonly SpriteRenderer _body;
    private readonly SpriteAtlasService _atlas;

    internal ForestWeaponRack(SpriteRenderer body, SpriteAtlasService atlas)
    {
        _body = body;
        _atlas = atlas;
    }

    internal Vector3? AnchorWorld(BattleItemSlot slot)
    {
        foreach (var arm in _armList)
        {
            if (arm.Slot == slot)
            {
                return arm.AnchorWorld;
            }
        }
        return null;
    }

    internal void Show(MemberCombatState state, Vector2 floor, ViewRulesData view, bool flipped, float clock)
    {
        int count = state?.AutoWeapons.Count ?? 0;
        while (_armList.Count < count)
        {
            var child = new GameObject("ForestWeapon" + _armList.Count) { layer = _body.gameObject.layer };
            child.transform.SetParent(_body.transform, false);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sharedMaterial = _atlas.Forest.Lighting;
            _armList.Add(new Arm(renderer));
        }
        for (int i = 0; i < _armList.Count; i++)
        {
            var arm = _armList[i];
            if (i >= count)
            {
                arm.Hide();
                continue;
            }

            var slot = state.DisplayWeapon(i);
            if (arm.Slot != slot)
            {
                arm.Bind(slot, _atlas.Get(slot.Item.Icon));
            }
            float windup = 0;
            Vector2 offset = arm.AimOffset;
            if (state.AttackMotion.IsPreparing)
            {
                foreach (var pending in state.PendingActionList)
                {
                    if (pending.Weapon == slot || pending.Slot == slot)
                    {
                        windup = Mathf.Clamp01(state.AttackMotion.Elapsed / Mathf.Max(.001f, state.AttackMotion.HitSeconds));
                        offset = pending.Target != null ? pending.Target.Position - floor : Vector2.zero;
                        if (pending.Slot == slot)
                        {
                            arm.SkillAim = offset;
                        }
                        break;
                    }
                }
            }
            Vector2 target = Vector2.zero;
            if (offset != Vector2.zero && view.HasFrame)
            {
                var world = IsoProjection.FloorToWorldSnapped(floor + offset, view.WorldScale, view.SinTilt, view.VisualTerrain);
                var center = world + TiltedViewMath.UprightOffset(20f / Const.PixelsPerUnit, view.TiltDegrees);
                var frame = view.Frame;
                var origin = _body.transform.position;
                var pixels = (Vector2)(frame.Project(center) - frame.Project(origin));
                target = _body.transform.InverseTransformVector(frame.PixelOffset(origin, pixels));
                target *= Const.PixelsPerUnit;
            }
            // Keep the release clock running under B so returning to A cannot replay the swing.
            arm.Draw(i, count, clock, windup, target, flipped, _body, view.ForestEffectsOnly);
        }
    }

    // Anchor in source pixels from the top left. On axes and hammers the head is the contact point.
    internal static Vector2 Anchor(string id, Vector2 size) => id switch
    {
        "sword" => new Vector2(8, 2),
        "greatsword" => new Vector2(12, 1),
        "axe" => new Vector2(27, 16),
        "mace" => new Vector2(8, 9),
        "spear" => new Vector2(8, 1),
        "lighthammer" => new Vector2(22, 11),
        "firestaff" => new Vector2(8, 7),
        "meteorstaff" => new Vector2(8, 6),
        "wand" => new Vector2(8, 7),
        "crossbow" => new Vector2(16, 1),
        "repeater" => new Vector2(16, 3),
        _ => size * .5f
    };

    internal static float Hold(string id) => id switch
    {
        "sword" => .044f, "axe" => .072f, "spear" => .034f, "mace" => .078f, "greatsword" => .086f,
        "shortbow" => .028f, "longbow" => .042f, "crossbow" => .049f, "repeater" => .022f, "throwingknife" => .031f,
        "starorb" => .045f, "wand" => .038f, "stormtome" => .053f, "meteorstaff" => .084f, "firestaff" => .042f,
        _ => .05f
    };

    private sealed class Arm
    {
        private readonly SpriteRenderer _renderer;
        private int _seen;
        private int _seenSkill;
        private bool _skillPose;
        internal Vector2 SkillAim { get; set; }
        internal Vector2 AimOffset => SkillAim != Vector2.zero && _seen == Slot.AttackCount
            && (_skillPose || _seenSkill != Slot.SkillHitCount) ? SkillAim : Slot.ReleaseOffset;
        internal Vector3 AnchorWorld => _renderer.transform.TransformPoint(_pivotToAnchor / _renderer.sprite.pixelsPerUnit);
        private float _releasedAt;
        private Vector2 _pivotToAnchor;
        private float _sign;
        internal BattleItemSlot Slot { get; private set; }

        internal Arm(SpriteRenderer renderer) => _renderer = renderer;

        internal void Hide()
        {
            _renderer.enabled = false;
            Slot = null;
        }

        internal void Bind(BattleItemSlot slot, Sprite sprite)
        {
            Slot = slot;
            _seen = slot.AttackCount;
            _seenSkill = slot.SkillHitCount;
            SkillAim = default;
            _skillPose = false;
            _releasedAt = float.NegativeInfinity;
            _renderer.sprite = sprite;
            var size = sprite.rect.size;
            var point = Anchor(slot.Item.Id, size);
            _pivotToAnchor = new Vector2(point.x, size.y - point.y) - sprite.pivot;
        }

        internal void Draw(int index, int count, float clock, float windup, Vector2 target, bool flipped, SpriteRenderer body, bool effectsOnly)
        {
            string id = Slot.Item.Id;
            if (_seen != Slot.AttackCount || _seenSkill != Slot.SkillHitCount)
            {
                _skillPose = _seen == Slot.AttackCount;
                _seen = Slot.AttackCount;
                _seenSkill = Slot.SkillHitCount;
                _releasedAt = clock;
            }
            float age = clock - _releasedAt;
            float recovery = Mathf.Max(0, age - Hold(id)) * SkillWeaponFx.ForestEffectSpeed;
            float strike = windup > 0 ? Mathf.SmoothStep(0, 1, windup) : 1 - Mathf.SmoothStep(0, 1, recovery / .27f);
            float pull = Mathf.Sin(windup * Mathf.PI);
            float kick = windup > 0 ? 0 : Mathf.Sin(Mathf.PI * Mathf.Clamp01(recovery / .14f));
            float lane = index % 4 - (Mathf.Min(4, count - index / 4 * 4) - 1) * .5f;
            float phase = clock * 3.6f + index * 2;
            float spacing = count < 4 ? 37 : 31;
            var center = new Vector2(lane * spacing + Mathf.Cos(phase) * 2,
                96 + Mathf.Sin(phase) * 2 - Mathf.Abs(lane) * 4 + index / 4 * 39);
            float rest = id switch
            {
                "axe" or "lighthammer" => 31,
                "relic" or "censer" or "harp" or "chalice" or "stormtome" or "starorb" => 0,
                _ => -18 - lane * 12
            };
            rest += Mathf.Sin(phase) * 4;
            float scale = Mathf.Min(count > 3 ? .8f : 1f, 46f / _renderer.sprite.rect.height);
            bool melee = Slot.Basic.Mode == "melee";
            bool heal = Slot.Basic.Mode == "heal";
            // Mirror around the actor, not the offset anchor. Retain the release side on return.
            if (windup > 0 || age == 0 || strike <= 0)
            {
                _sign = Mathf.Abs(target.x) > 2 && (windup > 0 || age == 0) ? Mathf.Sign(target.x) : flipped ? -1 : 1;
            }
            target.x *= _sign;
            var end = new Vector2(46, 56 + lane * 8);
            float turn = -65;
            var arc = new Vector2(18, 17);
            if (melee)
            {
                end = target;
                (turn, arc) = id switch
                {
                    "sword" => (-76 + kick * 36, new Vector2(16, -17)),
                    "axe" => (-61 - kick * 17, new Vector2(21, 35)),
                    "spear" => (-90, new Vector2(14, -14)),
                    "mace" => (-137 - kick * 16, new Vector2(27, 42)),
                    _ => (-123 - kick * 16, new Vector2(18, 40))
                };
                end += new Vector2(9, id == "sword" ? 14 : id == "spear" ? 0 : -9) * kick;
            }
            else if (heal)
            {
                end = new Vector2(-39 + lane * 14, id == "lighthammer" ? 78 : 97);
                (turn, arc) = id switch
                {
                    "lighthammer" => (166, new Vector2(7, 38)),
                    "chalice" => (68, new Vector2(3, 15)),
                    "harp" => (-12 + 21 * kick, new Vector2(0, 9)),
                    "censer" => (-27, new Vector2(22, -9)),
                    _ => (0, new Vector2(0, 25))
                };
            }
            else
            {
                float angle = Mathf.Atan2(target.y - end.y, Mathf.Max(12f, target.x - end.x)) * Mathf.Rad2Deg;
                switch (id)
                {
                    case "shortbow": case "longbow":
                        turn = Mathf.Clamp(angle + (id == "longbow" ? 34 : 18), -40, 45);
                        arc = new Vector2(-3, 5);
                        break;
                    case "crossbow": case "repeater":
                        end.x += 23;
                        turn = Mathf.Clamp(angle, -32, 32) - 90;
                        end.x -= kick * (id == "crossbow" ? 10 : 5);
                        break;
                    case "throwingknife":
                        turn = -95;
                        break;
                    case "starorb": case "stormtome":
                        end.y += id == "stormtome" ? 42 : 22;
                        turn = -19 + kick * 14;
                        break;
                    case "meteorstaff":
                        end = new Vector2(53, 97);
                        turn = -22;
                        break;
                    default:
                        end.x += 20;
                        turn = -71 + kick * 12;
                        break;
                }
            }

            // Do not place the muzzle beyond a nearby target. Shorten the weapon pose
            // itself so even the shortest shot can leave the visible sprite.
            if (!melee && !heal && target.x > 0)
            {
                end.x = Mathf.Min(end.x, target.x * .65f);
            }

            // Work in actor texels. Solve sprite pivot from the desired tip after rotation and scaling.
            float size = Mathf.Lerp(scale, Mathf.Min(1.13f, 59f / _renderer.sprite.rect.height), strike);
            float angleZ = Mathf.Lerp(rest, turn, strike);
            float blend = 4 * strike * (1 - strike);
            var anchor = Vector2.Lerp(center + Rotate(_pivotToAnchor * scale, rest), end, strike);
            anchor += arc * pull + Vector2.up * (blend * (windup > 0 ? 7 : 30));
            var pivot = anchor - Rotate(_pivotToAnchor * size, angleZ);
            var tr = _renderer.transform;
            tr.localPosition = new Vector3(pivot.x * _sign, pivot.y, 0) / Const.PixelsPerUnit;
            tr.localRotation = Quaternion.Euler(0, 0, angleZ * _sign);
            tr.localScale = new Vector3(_sign, 1, 1) * (size * _renderer.sprite.pixelsPerUnit / Const.PixelsPerUnit);
            _renderer.sortingLayerID = body.sortingLayerID;
            _renderer.sortingOrder = body.sortingOrder + (strike > .45f ? 3 : -2) + index;
            _renderer.enabled = !effectsOnly && (id != "throwingknife" || windup > 0 || age >= .23f);
        }

        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector2(v.x * Mathf.Cos(a) - v.y * Mathf.Sin(a), v.y * Mathf.Cos(a) + v.x * Mathf.Sin(a));
        }
    }
}
