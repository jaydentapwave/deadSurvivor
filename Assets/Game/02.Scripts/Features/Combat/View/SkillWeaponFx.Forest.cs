using UnityEngine;

// Forest basics share the skill mesh, palette and camera plane. They use only the
// projectile's live floor position and damage/healing already accepted by combat.
public static partial class SkillWeaponFx
{
    // Only advance the drawing clock. The simulation still owns contact and cooldowns.
    internal const float ForestEffectSpeed = 1.4f;

    // Vertex colors for the warm fringe in the linear combat view.
    private static readonly Color FlameEdge = new Color32(255, 27, 3, 255);
    private static readonly Color Honey = new Color32(255, 125, 12, 255);

    internal static void ForestFlight(SkillFxCanvas c, ProjectileState shot, Vector2 center,
        Vector2 projectedStep, Vector2 target, float unit, float back = 0, bool effectsOnly = false, Vector2? weaponOffset = null)
    {
        string id = shot.Action.Weapon?.Item.Id ?? shot.SkillId;
        Vector2 d = Dir(projectedStep);
        float traveled = shot.Traveled - back;
        float age = traveled / Mathf.Max(.001f, shot.Speed);
        if (IsArrow(id))
        {
            bool skill = shot.Action.Weapon == null;
            var offset = ArrowOffset(id, projectedStep, traveled, shot.LaunchDistance, unit, skill, shot.AimAngle, out var facing, effectsOnly, weaponOffset);
            DrawArrow(c, id, center + offset, facing, age, skill);
            return;
        }
        float u = Mathf.Clamp01(traveled / Mathf.Max(.001f, shot.LaunchDistance));
        if (id == "firestaff")
        {
            if (effectsOnly || weaponOffset.HasValue)
            {
                var ember = center + (weaponOffset ?? HandOffset(d, unit)) * (1 - u)
                    + Vector2.up * (unit * u * (.82f * (1 - u) - 20f / Const.PixelsPerUnit));
                var ray = Dir(target - ember);
                float trail = effectsOnly ? 1 : Mathf.SmoothStep(0, 1, traveled / 58f);
                c.Glow(ember, .095f + .07f * trail, Fade(FlameEdge, .64f));
                Shard(c, ember - ray * (.079f * trail), ray, .17f * trail, .055f, Fire);
                Shard(c, ember - ray * (.028f * trail), ray, .094f * trail, .038f, Gold);
                c.Disc(ember, .031f, Pearl);
            }
            var axes = new Vector2(.43f, .115f) * (.45f + u);
            c.Glow(target, axes, Fade(Fire, .32f + .42f * u));
            c.Glow(target, axes * .45f, Fade(Gold, .32f + .6f * u));
            Crescent(c, target, axes * .63f, 290 + u * 180, 141, .016f, Fade(Gold, .85f));
            Crescent(c, target, axes * .63f, 104 + u * 180, 103, .012f, Fade(Pearl, .8f));
            return;
        }

        // The old fixed muzzle offset could unwind faster than a shot moved.
        // Limit the forward correction to a fraction of actual projected travel.
        float lift = id == "throwingknife" ? .19f : 0;
        float remaining = Mathf.Max(0, shot.LaunchDistance - traveled);
        Vector2 p;
        if (weaponOffset.HasValue)
        {
            p = center + (weaponOffset.Value + Vector2.up * (unit * lift * 4 * u)) * (1 - u);
            d = Dir(projectedStep * shot.LaunchDistance - weaponOffset.Value);
        }
        else
        {
            p = center + (effectsOnly
                ? HandOffset(d, unit) * (1 - u)
                : ForestLaunchOffset(projectedStep, shot.Speed, age, remaining, unit, lift));
        }
        switch (id)
        {
            case "throwingknife":
                Vector2 blade = Unit(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + u * 360);
                var grip = p - blade * .05f;
                c.Line(grip, grip - blade * .115f, .04f, Rock);
                Shard(c, p + blade * .04f, blade, .14f, .048f, Steel);
                c.Line(grip - Normal(blade) * .078f, grip + Normal(blade) * .078f, .026f, Gold);
                c.Line(p + blade * .16f, p - Normal(blade) * .031f, .012f, Pearl);
                c.Arc(p, .175f, 360 * u, 84, .014f, Fade(Pearl, .72f));
                break;
            case "meteorstaff":
                var fall = new Vector2(.48f, 1.22f) * (unit * (1 - u * u));
                if (weaponOffset.HasValue)
                {
                    fall = (weaponOffset.Value + Vector2.up * (unit * 3.2f * u)) * (1 - u);
                }
                var stone = center + fall;
                Shard(c, stone + fall.normalized * .18f, fall.normalized, .32f, .086f, Fire);
                Shard(c, stone + fall.normalized * .11f, fall.normalized, .22f, .052f, Gold);
                c.Disc(stone, .115f, Ember);
                c.Disc(stone + Vector2.up * .02f, .076f, Fire);
                Shard(c, stone, Unit(55), .07f, .034f, Pearl);
                break;
            case "starorb":
                Shard(c, p - d * .12f, d, .21f, .032f, Violet);
                Star(c, p, 4, .15f, age * 410, Violet);
                Star(c, p, 4, .10f, age * 410, Pearl);
                break;
            case "stormtome":
                Crescent(c, p, new Vector2(.23f, .066f), age * 830, 253, .022f, Steel);
                Crescent(c, p + Vector2.up * .11f, new Vector2(.17f, .051f), 180 + age * 830, 225, .016f, Pearl);
                goto case "wand";
            case "wand":
                Vector2 last = p;
                for (int j = 1; j <= 5; j++)
                {
                    var next = p - d * (j * .084f) + Normal(d) * (.037f * Mathf.Sin(21 * age + j * 2.57f));
                    c.Line(last, next, .037f, id == "wand" ? Blue : Violet);
                    c.Line(last, next, .015f, Pearl);
                    last = next;
                }
                Star(c, p, 4, .09f, 25, Pearl);
                break;
        }
    }

    private static Vector2 HandOffset(Vector2 aim, float unit) =>
        (aim * .33f + Vector2.up * .14f) * unit;

    internal static void ForestHandRelease(SkillFxCanvas c, string id, string mode, Vector2 body,
        Vector2 target, float unit, float age, Vector2? weaponTip = null)
    {
        bool melee = mode == "melee";
        bool heal = mode == "heal";
        float t = Mathf.Clamp01(age / (melee ? .14f : .11f));
        if (t >= 1)
        {
            return;
        }
        Vector2 d = heal ? Vector2.up : Dir(target - body);
        Vector2 palm = weaponTip ?? (body + HandOffset(d, unit));
        float fade = 1 - t * t;
        Color accent = heal ? Mint : id switch
        {
            "firestaff" or "meteorstaff" => Fire,
            "wand" or "spear" or "throwingknife" => Steel,
            "starorb" or "stormtome" => Violet,
            _ => Gold
        };
        c.Glow(palm, .14f * fade, Fade(accent, .52f * fade));
        Star(c, palm, 4, .083f * fade, 18 + t * 30, Fade(Pearl, fade));
        if (melee)
        {
            if (weaponTip.HasValue)
            {
                // The blade already reaches the target in A.
                return;
            }
            // Sweep towards the same end point as the visible weapon, below the hit flash.
            float bend = id switch { "spear" => 0, "axe" or "greatsword" => .36f, _ => -.24f };
            Vector2 side = Normal(d) * Mathf.Sign(d.x);
            Vector2 control = (palm + target) * .5f + side * bend;
            Vector2 start = Vector2.Lerp(palm, control, t);
            float width = (id == "spear" ? .023f : .041f) * fade;
            c.LightStroke(start, Vector2.Lerp(control, target, t), target, width,
                Fade(Pearl, fade), Fade(accent, .49f * fade));
        }
        else
        {
            Vector2 side = Normal(d);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector2 ray = Dir(d + side * (sign * .68f));
                Shard(c, palm + ray * (.045f + .16f * t), ray, .052f * fade, .012f * fade, Fade(accent, fade));
            }
        }
    }

    internal static bool IsArrow(string id) => id is "shortbow" or "longbow" or "crossbow" or "repeater";

    // One quadratic for both the point and its tangent. The arc lies across the projected
    // path so it can never send a shot backwards, even towards the top of the screen.
    internal static Vector2 ArrowOffset(string id, Vector2 step, float traveled, float range,
        float unit, bool skill, float spread, out Vector2 facing, bool effectsOnly = false, Vector2? weaponOffset = null)
    {
        Vector2 d = Dir(step);
        if (traveled >= range || range <= 0)
        {
            facing = d;
            return Vector2.zero;
        }
        Vector2 path = step * range;
        float length = path.magnitude;
        float t = traveled / range;
        float reach = id is "crossbow" or "repeater" ? 69 : 46;
        Vector2 start = skill ? d * .18f + Vector2.up * (.28f - unit * 20 / Const.PixelsPerUnit)
            : new Vector2(Mathf.Sign(d.x) * reach, 56 - 20) * (unit / Const.PixelsPerUnit);
        if (effectsOnly && !skill)
        {
            start = HandOffset(d, unit);
        }
        // Keep a short shot between the archer and its target even at point blank range.
        start = weaponOffset ?? Vector2.ClampMagnitude(start, length * .65f);
        float rise = id == "longbow" ? .24f : id == "shortbow" ? .105f : 0;
        Vector2 arc = (Vector2.up - d * d.y) * rise + Normal(d) * Mathf.Clamp(spread, -.16f, .16f);
        arc *= 4 * Mathf.Min(unit, length * .4f);
        facing = Dir(path - start + arc * (1 - 2 * t));
        return (start + arc * t) * (1 - t);
    }

    private static void DrawArrow(SkillFxCanvas c, string id, Vector2 tip, Vector2 d, float age, bool skill)
    {
        float length = id switch { "longbow" => .405f, "crossbow" => .25f, "repeater" => .205f, _ => .335f };
        float size = skill ? .82f : 1f;
        Vector2 n = Normal(d);
        Vector2 tail = tip - d * (length * size);
        Color accent = skill ? Tint(id) : Gold;
        Color shade = skill ? Forest : Ember;
        Color outline = new Color32(22, 13, 14, 255);
        float trail = Mathf.Min(age * 2.6f, skill ? .25f : .34f);
        if (trail > .01f)
        {
            c.LightStroke(tail - d * trail, tail - d * (trail * .18f), tail + d * .064f,
                .011f * size, Fade(accent, .72f), Fade(accent, .19f));
        }

        // Split vanes, lacquered shaft and two faces of a swept metal point.
        Vector2 neck = tip - d * (.065f * size);
        c.Line(tail, neck, .023f * size, outline);
        c.Line(tail, neck, .011f * size, accent);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Vector2 edge = tail + n * (.033f * size * sign);
            Vector2 front = tail + d * (.093f * size);
            c.Quad(tail + d * .024f, edge, edge + d * (.044f * size), front, sign > 0 ? accent : shade);
            c.Line(edge + d * (.044f * size), front, .006f, Pearl);
        }
        c.Glow(neck, .074f * size, Fade(accent, .26f));
        Vector2 barb = tip - d * (.103f * size);
        Vector2 flank = n * (.037f * size);
        c.Triangle(tip, barb + flank, neck, Pearl);
        c.Triangle(tip, neck, barb - flank, skill ? Mint : Steel);
        c.Line(barb - flank, neck, .009f * size, outline);
        c.Line(neck, tip, .008f * size, accent);
    }

    internal static Vector2 ForestLaunchOffset(Vector2 step, float speed, float age, float remaining, float unit, float lift)
    {
        const float release = .42f;
        float duration = Mathf.Min(release, age + remaining / Mathf.Max(.001f, speed));
        float progress = Mathf.Clamp01(age / Mathf.Max(.001f, duration));
        Vector2 d = Dir(step);
        Vector2 up = Vector2.up - d * d.y;
        float lead = Mathf.Min(unit, step.magnitude * speed * duration * .3f);
        float height = .74f * (1 - progress) + lift * Mathf.Sin(progress * Mathf.PI);
        return d * (lead * (1 - progress)) + up * (height * unit);
    }

    internal static void ForestContact(SkillFxCanvas c, SkillCue cue, Vector2 foot, Vector2 p, Vector2 direction)
    {
        string id = cue.Id;
        float age = cue.Age * ForestEffectSpeed;
        if (age >= cue.Duration)
        {
            return;
        }
        if (cue.Kind == SkillCueKind.Heal)
        {
            ForestHeal(c, id, foot, age / cue.Duration);
            return;
        }
        var d = Dir(direction);
        float side = Mathf.Sign(d.x);
        if (id == "sword" || id == "shortbow")
        {
            ForestStrike(c, foot, p, d, age, id == "sword");
            return;
        }
        if (id == "firestaff")
        {
            // The ground flame belongs to the burst. Only sparks follow individual hits.
            ForestSparks(c, p, Vector2.up, age / cue.Duration, .43f, 5, true);
            return;
        }
        float force = id switch
        {
            "greatsword" or "meteorstaff" => 1.27f,
            "axe" or "mace" => 1.15f,
            "repeater" => .69f,
            _ => .92f
        };
        var accent = id switch
        {
            "spear" or "crossbow" or "throwingknife" => Steel,
            "meteorstaff" => Fire,
            "wand" => Blue,
            "starorb" or "stormtome" => Violet,
            _ => Gold
        };
        float flash = 1 - Mathf.InverseLerp(ForestWeaponRack.Hold(id) * .73f, .15f, age);
        float t = Mathf.Clamp01(age / cue.Duration);
        float a = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        if (flash > 0)
        {
            if (id is "axe" or "greatsword" or "spear" or "throwingknife")
            {
                float slope = id switch
                {
                    "axe" => -1.22f, "greatsword" => -.83f, "throwingknife" => .26f, _ => 0
                };
                var edge = id == "spear" ? d : Dir(new Vector2(side, slope));
                float width = id == "spear" ? .027f : .054f * force;
                Shard(c, p, edge, .40f * force, width * flash, accent);
                Shard(c, p, edge, .38f * force, width * flash * .54f, Pearl);
            }
            if (id is "stormtome" or "wand")
            {
                var from = p + (id == "stormtome" ? new Vector2(.12f, .79f) : -d * .46f);
                for (int i = 1; i <= 5; i++)
                {
                    var to = Vector2.Lerp(from, p, 1f / (6 - i));
                    if (i < 5)
                    {
                        to.x += i % 2 == 0 ? -.09f : .09f;
                    }
                    c.Line(from, to, .038f * flash, accent);
                    c.Line(from, to, .016f * flash, Pearl);
                    from = to;
                }
            }
            Star(c, p, 7, force * .246f * flash, a, accent);
            Star(c, p, 7, force * .179f * flash, a, Pearl);
        }
        float reach = 1 - (1 - t) * (1 - t);
        if (id is "meteorstaff" or "mace")
        {
            var axes = new Vector2(.47f, .117f) * (force * reach);
            Crescent(c, foot, axes, 4, 171, .032f * (1 - t), accent);
            Crescent(c, foot, axes, 184, 171, .023f * (1 - t), Pearl);
            if (id != "mace")
            {
                for (int i = -2; i <= 2; i++)
                {
                    var ember = foot + new Vector2(i * .067f, .15f + reach * .23f);
                    var up = Unit(90 - 11 * i);
                    Shard(c, ember, up, (.34f - Mathf.Abs(i) * .065f) * (1 - t), .055f * (1 - t), Fire);
                    Shard(c, ember, up, .17f * (1 - t), .027f * (1 - t), Gold);
                }
            }
        }
        for (int i = 0; i < (force > 1 ? 11 : 7); i++)
        {
            var ray = Unit(a + i * 137.5f);
            var q = p + ray * (force * (.07f + reach * (.22f + .069f * (i % 4))));
            q.y = Mathf.Max(foot.y, q.y - t * t * .15f);
            Color tint = Fade(i % 2 == 0 ? accent : Pearl, 1 - t * t);
            if (id == "starorb")
            {
                Star(c, q, 4, .071f * (1 - t), i * 54, tint);
            }
            else
            {
                Shard(c, q, ray, .09f * force * (1 - t), .015f * (1 - t), tint);
            }
        }
        if (force > 1 && t > .22f)
        {
            for (int i = 0; i < 5; i++)
            {
                var dust = foot + new Vector2(side * (.07f + .095f * i) * reach, .055f * Mathf.Sin(t * Mathf.PI));
                Shard(c, dust, Vector2.right, .075f * (1 - t), .041f * (1 - t), Fade(Gold, .58f));
            }
        }
    }

    private static void ForestStrike(SkillFxCanvas c, Vector2 foot, Vector2 p, Vector2 direction, float age, bool sword)
    {
        float t = age / (sword ? .22f : .18f);
        if (t >= 1)
        {
            return;
        }
        float sign = Mathf.Sign(direction.x);
        Vector2 axis = sword ? Dir(new Vector2(sign, .86f)) : direction;
        float scale = sword ? 1 : .72f;
        float heat = 1 - t * t;
        c.Glow(foot, new Vector2(.59f, .145f) * scale, Fade(Fire, .54f * heat));
        c.Glow(foot, new Vector2(.34f, .065f) * scale, Fade(Gold, .65f * (1 - t)));

        float flash = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.18f, .51f, t));
        if (flash > 0)
        {
            float travel = 1 - Mathf.Pow(1 - Mathf.Clamp01(t / .4f), 2);
            Vector2 focus = p + axis * (scale * .36f * travel);
            Vector2 start = p + axis * (scale * Mathf.Lerp(-.44f, .15f, travel));
            Vector2 end = p + axis * (scale * Mathf.Lerp(.24f, .72f, travel));
            Vector2 bend = (start + end) * .5f;
            if (sword)
            {
                bend -= Normal(axis) * (sign * .095f);
            }
            c.Glow(p, scale * .46f, Fade(Fire, .52f * flash));
            c.Glow(focus, scale * .26f, Fade(Gold, .87f * flash));
            c.LightStroke(start, bend, end, scale * .083f * flash, Fade(Pearl, flash), Fade(Fire, .46f * flash));
            c.LightStroke(start, bend, end, scale * .027f, Fade(Color.white, flash), Fade(Pearl, .83f * flash));
            c.Glow(focus, scale * .11f, Fade(Color.white, flash));
            if (sword)
            {
                var offset = Normal(axis) * sign;
                var arc = new Vector2(.34f, .32f) * (.68f + travel * .52f);
                Crescent(c, p, arc, sign > 0 ? -44 : 107, 117, .014f, Fade(Gold, .84f * flash));
                c.LightStroke(start + offset * .12f, bend + offset * .016f, end - offset * .033f,
                    .012f, Fade(Pearl, flash), Fade(Gold, .51f * flash));
            }
        }
        ForestSparks(c, p, axis, t, .62f * scale, sword ? 9 : 6, false);
    }

    private static void ForestSparks(SkillFxCanvas c, Vector2 p, Vector2 axis, float t, float reach, int count, bool embers)
    {
        float angle = Mathf.Atan2(axis.y, axis.x) * Mathf.Rad2Deg;
        for (int i = 0; i < count; i++)
        {
            float u = t * (1 + .115f * (i % 4));
            if (u >= 1)
            {
                continue;
            }
            float spread = (i * 47 % 109) - 54;
            var ray = Unit(angle + (i == 0 && !embers ? 158 : spread));
            float distance = reach * (.5f + .5f * ((i * 7 + 4) % 11) / 10f);
            var q = p + ray * (distance * (.12f + .88f * u * (2 - u)));
            q.y += embers ? u * .25f : -u * u * .15f;
            float fade = 1 - u * u;
            var color = embers ? FlameEdge : Honey;
            c.Glow(q, .074f * fade, Fade(color, .76f * fade));
            Shard(c, q, ray, (.015f + .085f * (1 - u) * (1 - u)) * fade,
                .013f * fade, Fade(i % 3 == 0 ? color : Pearl, fade));
        }
    }

    internal static void ForestFireBurst(SkillFxCanvas c, Vector2 foot, float radius, float aspect, float t)
    {
        t *= ForestEffectSpeed;
        if (t >= 1)
        {
            return;
        }
        var axes = new Vector2(radius, radius * aspect);
        float heat = 1 - t * t;
        c.Glow(foot, axes * 1.16f, Fade(FlameEdge, .77f * heat));
        c.Glow(foot, axes * .74f, Fade(Honey, .92f * heat));
        c.Glow(foot, axes * .38f, Fade(Pearl, heat));
        var ring = axes * (.44f + .54f * t);
        Crescent(c, foot, ring, 14 + t * 60, 134, .026f, Fade(Gold, heat));
        Crescent(c, foot, ring, 195 + t * 47, 118, .019f, Fade(Pearl, heat));

        // Shorter outer tongues ignite after the center, then curl away from it.
        for (int i = -2; i <= 2; i++)
        {
            int layer = Mathf.Abs(i);
            float delay = layer * .105f + (i > 0 ? .042f : 0);
            float u = Mathf.InverseLerp(delay, .85f + delay * .45f, t);
            if (u <= 0 || u >= 1)
            {
                continue;
            }
            float fade = Mathf.SmoothStep(0, 1, u * 6) * (1 - u * u);
            float height = (.9f - .2f * layer + .095f * Mathf.Sin(i * 4)) * Mathf.SmoothStep(.18f, 1, u * 2.6f);
            var root = foot + new Vector2(i * radius * .135f, .24f * Mathf.Pow(u, 5));
            var tip = root + new Vector2(.13f * i * u + .14f * Mathf.Sin(8 * u + i * 2), height);
            var bend = root + new Vector2(-.17f * Mathf.Cos(7 * u + i * 3), height * .59f);
            float width = (.145f - .025f * layer) * fade;
            c.Glow(root + Vector2.up * (height * .32f), new Vector2(.27f, height * .72f), Fade(FlameEdge, .56f * fade));
            c.LightStroke(root, bend, tip, width, Fade(Honey, fade), Fade(FlameEdge, .79f * fade));
            Petal(c, root, bend, tip, width * .77f, Fade(FlameEdge, .78f * fade), Fade(Honey, fade));
            c.LightStroke(root, Vector2.Lerp(root, bend, .7f), Vector2.Lerp(bend, tip, .32f),
                width * .54f, Fade(Pearl, fade), Fade(Gold, .86f * fade));
        }
        var baseLight = foot + Vector2.up * .072f;
        c.Glow(baseLight, new Vector2(.45f, .24f), Fade(Honey, heat));
        c.Glow(baseLight, new Vector2(.28f, .14f), Fade(Pearl, heat));
        ForestSparks(c, foot, Vector2.up, t, 1.06f, 12, true);
    }

    private static void ForestHeal(SkillFxCanvas c, string id, Vector2 foot, float t)
    {
        var tint = id switch
        {
            "lighthammer" or "harp" => Gold, "chalice" => Blue, "relic" => Leaf, _ => Mint
        };
        float fade = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.36f, 1, t));
        var axes = new Vector2(.37f, .086f) * (.45f + .55f * (1 - (1 - t) * (1 - t)));
        Crescent(c, foot, axes, 0, 360, .026f, Fade(tint, fade));
        if (id == "lighthammer")
        {
            Star(c, foot + Vector2.up * .78f, 4, .19f * fade, 0, Fade(Pearl, fade));
        }
        for (int i = 0; i < 6; i++)
        {
            float sign = i % 2 == 0 ? -1 : 1;
            var q = foot + new Vector2(sign * (.28f + .036f * Mathf.Sin(i + t * 9)), .06f + (i / 2) * .16f + .36f * t);
            var color = Fade(tint, fade);
            if (i < 2)
            {
                c.Line(q - Vector2.right * .052f, q + Vector2.right * .052f, .032f, Fade(Mint, fade));
                c.Line(q - Vector2.up * .052f, q + Vector2.up * .052f, .032f, Fade(Pearl, fade));
            }
            else if (id == "harp")
            {
                c.Disc(q, .024f, color);
                c.Line(q + Vector2.right * .017f, q + new Vector2(.017f, .079f), .012f, color);
                c.Line(q + new Vector2(.017f, .079f), q + new Vector2(.053f, .060f), .017f, color);
            }
            else if (id == "censer")
            {
                c.Arc(q, .049f, t * 170 + i * 41, 179, .015f, color);
            }
            else if (id == "relic")
            {
                Shard(c, q, Dir(new Vector2(sign, 1)), .082f, .023f, color);
                Shard(c, q - Vector2.up * .035f, Dir(new Vector2(sign, .4f)), .068f, .015f, Fade(Pearl, fade));
            }
            else if (id == "chalice")
            {
                Shard(c, q, Vector2.up, .061f, .028f, color);
                c.Disc(q - Vector2.up * .012f, .02f, Fade(Pearl, fade));
            }
            else
            {
                Star(c, q, 4, .05f, 0, color);
            }
        }
    }
}
