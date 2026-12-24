using UnityEngine;

// 바닥과 비행 좌표는 표시기에서 투영한다. 여기의 두께와 입자 크기는 화면 좌표다.
public static class SkillWeaponFx
{
    private static readonly Color Pearl = new Color32(255, 250, 225, 255);
    private static readonly Color Gold = new Color32(255, 193, 74, 255);
    private static readonly Color Steel = new Color32(124, 201, 223, 255);
    private static readonly Color Leaf = new Color32(166, 242, 110, 255);
    private static readonly Color Mint = new Color32(100, 248, 192, 255);
    private static readonly Color Blue = new Color32(103, 203, 255, 255);
    private static readonly Color Fire = new Color32(255, 106, 37, 255);
    private static readonly Color Violet = new Color32(199, 148, 255, 255);
    private static readonly Color Ember = new Color32(155, 55, 43, 255);
    private static readonly Color Rock = new Color32(112, 84, 78, 255);

    private static Color Fade(Color c, float alpha) { c.a *= Mathf.Clamp01(alpha); return c; }
    private static Vector2 Unit(float degrees) => new(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
    private static Vector2 Normal(Vector2 v) => new(-v.y, v.x);
    private static Vector2 Dir(Vector2 v) => v.sqrMagnitude > .000001f ? v.normalized : Vector2.right;

    private static Color Tint(string id) => id switch
    {
        "sword" or "axe" or "mace" or "lighthammer" => Gold,
        "spear" or "greatsword" or "throwingknife" => Steel,
        "firestaff" or "meteorstaff" => Fire,
        "starorb" or "harp" => Violet,
        "wand" or "stormtome" or "chalice" or "longbow" => Blue,
        "relic" or "censer" => Mint,
        _ => Leaf
    };

    // 부채 윤곽의 양끝이 가늘어지고 가장자리에 밝은 날이 남는다.
    private static void Crescent(SkillFxCanvas c, Vector2 p, Vector2 axes, float start, float sweep, float width, Color color)
    {
        int steps = Mathf.Max(5, Mathf.CeilToInt(Mathf.Abs(sweep) / 13));
        Vector2 outer = p + Vector2.Scale(Unit(start), axes), inner = outer;
        for (int i = 1; i <= steps; i++)
        {
            float u = i / (float)steps;
            Vector2 spoke = Unit(start + sweep * u);
            Vector2 next = p + Vector2.Scale(spoke, axes);
            Vector2 nextInner = next - spoke * (width * Mathf.Sin(Mathf.PI * u));
            c.Quad(outer, next, nextInner, inner, color);
            outer = next;
            inner = nextInner;
        }
    }

    private static void Shard(SkillFxCanvas c, Vector2 p, Vector2 along, float length, float width, Color color)
    {
        Vector2 edge = Normal(along) * width;
        Vector2 shoulder = p - along * (length * .24f);
        c.Quad(p + along * length, shoulder + edge, p - along * length, shoulder - edge, color);
    }

    private static void Star(SkillFxCanvas c, Vector2 p, int points, float r, float angle, Color color)
    {
        Vector2 prev = p + Unit(angle) * r;
        for (int i = 1; i <= points * 2; i++)
        {
            Vector2 next = p + Unit(angle + i * 180f / points) * (i % 2 == 0 ? r : r * .31f);
            c.Triangle(p, prev, next, color);
            prev = next;
        }
    }

    private static void Sparks(SkillFxCanvas c, Vector2 p, float angle, float fan, int count, float distance, float t, Color color)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 d = Unit(angle + fan * ((i + .5f) / count - .5f));
            float variation = .68f + .32f * Mathf.Abs(Mathf.Sin((i + 3) * 5.37f));
            Vector2 q = p + d * (distance * variation * (.18f + .82f * t));
            Shard(c, q, d, .060f * (1 - t * .7f) * variation, .018f * variation, color);
        }
    }

    public static void Draw(SkillFxCanvas canvas, SkillCue cue, Vector2 from, Vector2 to, float radius, float tauntRadius = 0, float groundAspect = .5f)
    {
        float t = Mathf.Clamp01(cue.Age / Mathf.Max(.001f, cue.Duration));
        float travel = 1 - (1 - t) * (1 - t);
        float alpha = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.26f, 1, t));
        Color tint = Tint(cue.Id);
        Vector2 d = Dir(to - from);
        float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        Vector2 muzzle = from + Vector2.up * .28f + d * .18f;
        switch (cue.Kind)
        {
            case SkillCueKind.Cast:
                Charge(canvas, cue.Id, muzzle, d, t, tint);
                break;
            case SkillCueKind.Release:
                Release(canvas, cue, from, muzzle, d, angle, radius, travel, alpha, groundAspect);
                if (tauntRadius > 0)
                    GroundRipple(canvas, from, tauntRadius, travel, groundAspect, Fade(Gold, .58f * alpha));
                break;
            case SkillCueKind.Taunt:
                Vector2 point = to + Vector2.up * .04f - d * (.09f + .06f * travel);
                Vector2 back = point + d * .115f;
                canvas.Line(back + Normal(d) * .070f, point, .029f, Fade(Gold, alpha));
                canvas.Line(point, back - Normal(d) * .070f, .029f, Fade(Gold, alpha));
                break;
            case SkillCueKind.Heal:
                Heal(canvas, cue.Id, from, to, t, travel, alpha);
                break;
            case SkillCueKind.Chain:
                Chain(canvas, cue.Id, from + Vector2.up * .25f, to + Vector2.up * .25f, cue.Index, t, alpha);
                break;
            case SkillCueKind.Impact:
                Impact(canvas, cue.Id, to, d, angle, radius, t, travel, alpha);
                break;
        }
    }

    private static void Charge(SkillFxCanvas c, string id, Vector2 at, Vector2 d, float t, Color tint)
    {
        float radius = .055f + .052f * t;
        c.Glow(at, radius * 2.1f, Fade(tint, .43f + t * .25f));
        if (id == "shortbow" || id == "repeater")
        {
            for (int i = -1; i <= 1; i++)
            {
                Vector2 p = at + Normal(d) * i * (.065f + .027f * t);
                Shard(c, p, d, radius * .64f, .021f, tint);
                c.Disc(p, .013f, Pearl);
            }
            return;
        }
        if (id == "firestaff" || id == "meteorstaff")
        {
            for (int i = 0; i < 3; i++)
            {
                Vector2 spoke = Unit(120 * i + t * 80);
                Shard(c, at + spoke * (.21f - t * .14f), spoke, .032f, .011f, Gold);
            }
        }
        Star(c, at, id == "starorb" ? 5 : 4, radius, 80 + t * 20, tint);
        Star(c, at, 4, radius * .64f, 90, Pearl);
    }

    private static void GroundRipple(SkillFxCanvas c, Vector2 p, float range, float progress, float aspect, Color color)
    {
        float r = range * (.30f + .70f * progress);
        Vector2 axes = new Vector2(r, r * aspect);
        Vector2 prev = p + Vector2.right * r;
        for (int i = 1; i <= 48; i++)
        {
            Vector2 next = p + Vector2.Scale(Unit(i * 7.5f), axes);
            c.Line(prev, next, .018f, color);
            prev = next;
        }
    }

    private static void Release(SkillFxCanvas c, SkillCue cue, Vector2 from, Vector2 muzzle, Vector2 d, float angle,
        float radius, float e, float alpha, float groundAspect)
    {
        string id = cue.Id;
        Color color = Fade(Tint(id), alpha);
        Color white = Fade(Pearl, alpha);
        Vector2 center = from + Vector2.up * .18f;
        switch (id)
        {
            case "sword":
            case "axe":
                float sweep = id == "axe" ? 340 : Mathf.Clamp(2 * cue.HalfAngle, 45, 180);
                if (id == "sword")
                {
                    float span = Mathf.Clamp(sweep * 1.30f, 96f, 178f);
                    float begin = angle - span * (.59f - .08f * e);
                    float arc = span * (.78f + .19f * e);
                    Vector2 bladeAxes = new Vector2(1.04f, .78f) * radius * (.94f + .06f * e);
                    Color wake = Fade(new Color32(31, 121, 177, 255), .90f * alpha);
                    Crescent(c, center, bladeAxes * .96f, begin - 13, arc * 1.02f, .23f, wake);
                    Crescent(c, center, bladeAxes, begin, arc, .16f, Fade(Steel, alpha));
                    Crescent(c, center, bladeAxes * 1.02f, begin + 2, arc, .066f, white);
                    Crescent(c, center, bladeAxes * .73f, begin - 14, arc * .82f, .033f, Fade(Steel, alpha));
                    Vector2 point = center + Vector2.Scale(Unit(begin + arc), bladeAxes);
                    Star(c, point, 4, .092f * (1 - e * .25f), angle, white);
                    Sparks(c, point, begin + arc + 65f, 91f, 3, .22f, e, color);
                    break;
                }
                float start = angle - sweep * .5f + e * sweep * .19f;
                float length = sweep * (.38f + e * .45f);
                float size = radius * (.76f + .18f * e);
                Vector2 axes = Vector2.one * size;
                Crescent(c, center, axes, start, length, Mathf.Min(.19f, size * .37f), Fade(id == "axe" ? Gold : Steel, .85f * alpha));
                Crescent(c, center, axes * 1.012f, start + 3, length * .97f, .046f, white);
                Crescent(c, center, axes * .78f, start + 8, length * .78f, .016f, color);
                Vector2 tip = center + Unit(start + length) * size;
                Star(c, tip, 4, .063f * (1 - e * .45f), angle, white);
                break;
            case "greatsword":
                Vector2 landing = from + d * radius * .80f;
                Vector2 high = landing + Vector2.up * (.87f - .62f * e) - d * .13f;
                c.Triangle(high + Vector2.left * .063f, high + Vector2.right * .067f, landing, color);
                c.Line(landing, high, .019f, white);
                Sparks(c, landing, angle, Mathf.Min(140, 2 * cue.HalfAngle), 6, .40f, e, color);
                break;
            case "spear":
                Vector2 end = center + d * radius * (.59f + .40f * e);
                c.Triangle(center + Normal(d) * .08f, end, center - Normal(d) * .08f, color);
                c.Line(center + d * .07f, end, .015f, white);
                break;
            case "mace":
            case "lighthammer":
                GroundRipple(c, from, radius, e, groundAspect, color);
                for (int i = 0; i < 7; i++)
                {
                    Vector2 spoke = Unit(i * 360f / 7 + 16);
                    Vector2 outer = from + Vector2.Scale(spoke, new Vector2(1, groundAspect)) * radius * (.60f + .31f * e);
                    Vector2 corner = Vector2.Lerp(from, outer, .56f) + Normal(spoke) * .08f;
                    if (id == "mace")
                    {
                        c.Line(from + spoke * .08f, corner, .032f, Fade(Rock, alpha));
                        c.Line(corner, outer, .017f, color);
                    }
                    else Shard(c, outer, spoke, .07f, .025f, white);
                }
                break;
            case "shortbow": case "crossbow": case "longbow": case "repeater": case "throwingknife": case "starorb":
                int count = Mathf.Max(1, cue.Index);
                for (int i = 0; i < count; i++)
                {
                    float lane = i - (count - 1) * .5f;
                    if (id == "shortbow")
                    {
                        Vector2 ray = Unit(angle + lane * 23f);
                        Vector2 flash = muzzle + d * (.34f + .24f * e) + Normal(d) * lane * .115f;
                        Shard(c, flash, ray, .18f * (1 - .25f * e), .026f, Fade(new Color32(75, 170, 53, 255), alpha));
                        Shard(c, flash + ray * .025f, ray, .15f, .016f, color);
                        Shard(c, flash + ray * .06f, ray, .10f, .008f, white);
                        continue;
                    }
                    Vector2 shot = Unit(angle + lane * 9f);
                    Vector2 startPoint = muzzle + shot * (.07f + e * .12f);
                    Shard(c, startPoint + shot * .10f, shot, .11f * (1 - .42f * e), .020f, color);
                }
                break;
            case "harp":
                for (int i = 0; i < 5; i++)
                    Crescent(c, center + Vector2.up * (i * .033f), new Vector2(radius, radius * .52f) * (.33f + .66f * e), 12, 155, .012f, Fade(Violet, .48f * alpha));
                break;
            case "censer":
                for (int i = 0; i < 5; i++)
                {
                    Vector2 at = from + Unit(i * 72 + 21) * (radius * (.26f + .62f * e));
                    c.Glow(at, .14f + .18f * e, Fade(Mint, .28f * alpha));
                }
                break;
            default:
                Star(c, muzzle, 4, .15f * (1 - .75f * e), angle, color);
                break;
        }
    }

    // 각 꽃잎은 두 개의 굽은 면을 공유한다. 가운데 잎맥만 끝까지 밝게 남긴다.
    private static void Petal(SkillFxCanvas c, Vector2 root, Vector2 bend, Vector2 tip, float width, Color shadow, Color light)
    {
        Vector2 prev = root, left = root, right = root;
        const int steps = 9;
        for (int i = 1; i <= steps; i++)
        {
            float u = i / (float)steps;
            Vector2 a = Vector2.Lerp(root, bend, u);
            Vector2 b = Vector2.Lerp(bend, tip, u);
            Vector2 mid = Vector2.Lerp(a, b, u);
            Vector2 side = Normal(Dir(b - a)) * (width * Mathf.Sin(Mathf.PI * u));
            c.Quad(left, mid + side, mid, prev, shadow);
            c.Quad(prev, mid, mid - side * .69f, right, light);
            prev = mid;
            left = mid + side;
            right = mid - side * .69f;
        }
    }

    private static void Heal(SkillFxCanvas c, string id, Vector2 from, Vector2 to, float t, float e, float alpha)
    {
        Color color = Fade(Tint(id), alpha), white = Fade(Pearl, alpha);
        Vector2 basePoint = to + Vector2.up * .045f;
        if (id == "relic" && (to - from).sqrMagnitude > .01f && t < .56f)
        {
            Vector2 a = from + Vector2.up * .31f;
            Vector2 b = to + Vector2.up * .23f;
            Vector2 prev = a;
            for (int i = 1; i <= 9; i++)
            {
                float u = i / 9f;
                Vector2 next = Vector2.Lerp(a, b, u) + Vector2.up * (.085f * Mathf.Sin(Mathf.PI * u));
                c.Line(prev, next, .016f, Fade(Mint, .60f * (1 - t / .56f)));
                prev = next;
            }
        }
        if (id == "harp")
        {
            Vector2 note = basePoint + new Vector2(.14f, .28f + .24f * e);
            c.Disc(note, .045f, color);
            c.Line(note + Vector2.right * .033f, note + new Vector2(.033f, .18f), .022f, white);
            c.Triangle(note + new Vector2(.025f,.18f), note + new Vector2(.12f,.12f), note + new Vector2(.033f,.10f), color);
            return;
        }
        if (id == "chalice")
        {
            float drop = Mathf.Clamp01(t / .38f);
            if (drop < 1)
            {
                Vector2 at = basePoint + Vector2.up * (.63f * (1 - drop * drop) + .05f);
                c.Glow(at, .12f, color);
                c.Disc(at, .057f, color);
                c.Triangle(at + Vector2.left * .052f, at + Vector2.up * .13f, at + Vector2.right * .052f, color);
                c.Disc(at + new Vector2(-.013f,.011f), .018f, white);
            }
            else
            {
                float splash = (t - .38f) / .62f;
                Sparks(c, basePoint, 90, 145, 6, .38f, splash, color);
                Crescent(c, basePoint, new Vector2(.28f, .065f) * (.55f + splash), 5, 341, .02f, white);
            }
            return;
        }
        bool leaves = id == "censer";
        float size = leaves ? .52f : 1f;
        c.Glow(basePoint + Vector2.up * .12f, .28f * size, Fade(Mint, .36f * alpha));
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Vector2 tip = basePoint + new Vector2(sign * (.20f + .075f * e), .20f + .31f * e) * size;
            Vector2 bend = basePoint + new Vector2(sign * (.31f + .05f * e), .060f + .12f * e) * size;
            Petal(c, basePoint, bend, tip, .061f * size, Fade(Mint, .81f * alpha), white);
            Star(c, tip + Vector2.up * .055f, 4, .040f * size, 90, white);
        }
        Crescent(c, basePoint, new Vector2(.23f, .052f) * (.7f + .4f * e), -165, 150, .018f, color);
    }

    private static void Chain(SkillFxCanvas c, string id, Vector2 from, Vector2 to, int index, float t, float alpha)
    {
        Vector2 axis = to - from;
        Vector2 side = Normal(Dir(axis));
        bool storm = id == "stormtome";
        float width = (storm ? .046f : .036f) / (1 + .21f * index);
        int steps = Mathf.Clamp(Mathf.CeilToInt(axis.magnitude / .11f), 4, 18);
        Vector2 prev = from;
        for (int i = 1; i <= steps; i++)
        {
            float u = i / (float)steps;
            float wave = storm ? Mathf.Sin(u * 17 - t * 9) : Mathf.Sin(i * 71 + index * 17);
            float offset = .075f * Mathf.Sin(Mathf.PI * u) * wave;
            Vector2 next = Vector2.Lerp(from, to, u) + side * offset;
            c.Line(prev, next, width * 1.9f, Fade(Blue, alpha * .53f));
            c.Line(prev, next, width * .67f, Fade(Pearl, alpha));
            prev = next;
        }
        Star(c, to, 4, .085f * (1 - t * .55f), 65, Fade(Blue, alpha));
    }

    // 한 번 퍼진 압력파 위에 비대칭 S곡선의 불길을 겹친다.
    private static void FireBloom(SkillFxCanvas c, Vector2 p, float radius, float t, float e, float alpha)
    {
        Color red = Fade(new Color32(196, 37, 17, 255), alpha);
        Color orange = Fade(new Color32(255, 87, 13, 255), alpha);
        Color gold = Fade(new Color32(255, 191, 41, 255), alpha);
        float width = Mathf.Max(.20f, radius) * (.45f + .55f * e);
        float rise = .69f + .31f * e;
        c.Glow(p + Vector2.up * .11f, Mathf.Min(width, .56f), Fade(Fire, .76f * alpha));
        Crescent(c, p, new Vector2(width, .16f * width), -178, 177, .039f * (1 - t), orange);
        for (int i = -2; i <= 2; i++)
        {
            float lane = i * .43f;
            float sign = i < 0 ? -1 : 1;
            float h = (.65f - .107f * Mathf.Abs(i) + .044f * Mathf.Sin(i * 4f)) * rise;
            float girth = (.119f - .013f * Mathf.Abs(i)) * (1 - .60f * t);
            Vector2 root = p + Vector2.right * lane * width * .34f;
            Vector2 prevLeft = root, prevRight = root, prevCore = root;
            for (int j = 1; j <= 12; j++)
            {
                float u = j / 12f;
                float bend = Mathf.Sin(Mathf.PI * u) * .13f - Mathf.Sin(2 * Mathf.PI * u) * .052f;
                float x = lane * width * u * .59f + sign * (bend + u * u * .052f);
                Vector2 spine = root + new Vector2(x, h * u);
                float w = girth * Mathf.Sin(Mathf.PI * Mathf.Pow(u, .76f));
                Vector2 left = spine - Vector2.right * w, right = spine + Vector2.right * w;
                Vector2 core = spine + Vector2.right * (.28f * w * sign);
                c.Quad(prevLeft, left, core, prevCore, i % 2 == 0 ? red : orange);
                c.Quad(prevCore, core, right, prevRight, i % 2 == 0 ? orange : red);
                prevLeft = left;
                prevRight = right;
                prevCore = core;
            }
            Vector2 tip = root + new Vector2(lane * width * .35f + sign * .10f, h * .66f);
            Petal(c, root, root + new Vector2(sign * .15f, h * .16f), tip, girth * .65f, gold, orange);
            if (i % 2 == 0)
                Shard(c, root + Vector2.up * .085f, Unit(83 - 13 * i), .11f * (1 - .64f * t), .033f, Fade(Pearl, alpha));
            Vector2 ember = root + new Vector2(lane * (width + .20f) * e, h + .06f * e);
            Shard(c, ember, Unit(86 - 25 * i), .036f * (1 - .4f * t), .017f, gold);
        }
        Sparks(c, p, 90, 168, 6, width + .14f, e, red);
    }

    private static void Impact(SkillFxCanvas c, string id, Vector2 at, Vector2 d, float angle, float radius, float t, float e, float alpha)
    {
        Color color = Fade(Tint(id), alpha), white = Fade(Pearl, alpha);
        Vector2 body = at + Vector2.up * .24f;
        switch (id)
        {
            case "firestaff":
                FireBloom(c, at, radius, t, e, alpha);
                break;
            case "meteorstaff":
                float reach = Mathf.Max(.18f, radius) * (.28f + .72f * e);
                c.Glow(at + Vector2.up * .07f, Mathf.Min(.56f, reach), Fade(Fire, (1 - t) * .77f));
                Crescent(c, at, new Vector2(reach, reach * .29f), -172, 164, .045f * (1 - t), Fade(Gold, alpha));
                for (int i = -2; i <= 2; i++)
                {
                    float x = i * .47f;
                    float height = (.50f - .092f * Mathf.Abs(i)) * (.50f + .66f * e);
                    Vector2 root = at + Vector2.right * (x * reach * .40f);
                    Vector2 bend = at + new Vector2(x * reach * 1.27f - .06f, height * .18f);
                    Vector2 tip = at + new Vector2(x * reach + .055f, height);
                    Petal(c, root, bend, tip, .067f * (1 - .66f * t), Fade(Fire, alpha), Fade(Gold, alpha));
                    if (id == "meteorstaff")
                    {
                        Vector2 chip = at + new Vector2(x * reach, .08f + Mathf.Sin(t * Mathf.PI) * (.14f + .026f * i));
                        Shard(c, chip, Unit(i * 31 + e * 70), .060f * (1 - .5f * t), .042f, Fade(Rock, alpha));
                    }
                }
                Sparks(c, at, 90, 145, 6, Mathf.Min(.8f, reach + .19f), e, Fade(Ember, alpha));
                Star(c, at + Vector2.up * .07f, 5, .19f * (1 - e), 90, white);
                break;
            case "lighthammer":
                Vector2 top = at + Vector2.up * (.85f - .26f * e);
                c.Triangle(top + Vector2.left * .08f, top + Vector2.right * .08f, at, Fade(Gold, .65f * alpha));
                c.Line(top, at, .023f, white);
                Star(c, at, 4, .115f, 45, color);
                break;
            case "shortbow": case "repeater":
                Sparks(c, body, angle + 180, 130, 4, .24f, e, color);
                Star(c, body, 4, .078f * (1 - .70f * e), angle, white);
                break;
            case "crossbow": case "longbow":
                Shard(c, body, Normal(d), (id == "longbow" ? .24f : .19f) * (1 - .58f * t), .026f, color);
                Shard(c, body, d, .115f * (1 - .62f * t), .022f, white);
                break;
            default:
                Star(c, body, id == "starorb" ? 5 : 4, .11f * (1 - .63f * t), angle + 30 * e, color);
                Star(c, body, 4, .051f * (1 - t), angle, white);
                break;
        }
    }

    public static void Projectile(SkillFxCanvas c, ProjectileState projectile, string id, Vector2 position, Vector2 direction,
        Vector2? landing = null)
    {
        Vector2 d = Dir(direction);
        Color tint = Tint(id);
        if (id == "meteorstaff" || id == "firestaff")
        {
            if (id == "meteorstaff" && landing.HasValue)
            {
                float remaining = Vector2.Distance(projectile.Position, projectile.TargetPosition);
                float total = remaining + projectile.Traveled;
                float fraction = total > 0 ? remaining / total : 0;
                float height = Mathf.Min(.98f, (position - Vector2.up * .30f - landing.Value).magnitude * .70f);
                position = Vector2.Lerp(landing.Value, position, .28f) + Vector2.up * (height + .26f * fraction);
                d = Dir(landing.Value - position);
            }
            float r = id == "meteorstaff" ? .116f : .080f;
            Vector2 side = Normal(d);
            c.Glow(position, r * 2.45f, Fade(Fire, .69f));
            for (int i = -1; i <= 1; i++)
            {
                Vector2 p = position + side * i * r * .50f;
                Petal(c, p, p - d * r * 1.7f + side * .036f, p - d * r * (i == 0 ? 3.4f : 2.4f),
                    r * .44f, Fire, Gold);
            }
            c.Disc(position, r, Fire);
            if (id == "meteorstaff")
            {
                Shard(c, position, Unit(35), r * .92f, r * .73f, Rock);
                Shard(c, position + side * .024f, d, r * .42f, .014f, Gold);
            }
            else
            {
                c.Disc(position + d * .011f, r * .71f, Gold);
                c.Disc(position + d * .025f, r * .43f, Pearl);
            }
            return;
        }
        float trailWidth = id == "shortbow" ? .014f : .033f;
        float length = id == "longbow" ? .62f : id == "crossbow" ? .40f : .25f;
        c.Triangle(position - d * length, position + Normal(d) * trailWidth, position - Normal(d) * trailWidth, Fade(tint, .58f));
        if (id == "starorb" || id == "throwingknife")
        {
            float spin = projectile.Traveled / Mathf.Max(.001f, projectile.Speed) * 730 + projectile.Id * 67f;
            if (id == "starorb")
            {
                c.Glow(position, .15f, Fade(Violet, .60f));
                Star(c, position, 5, .097f, spin, Violet);
                Star(c, position, 5, .061f, spin, Pearl);
            }
            else
            {
                Vector2 blade = Unit(spin);
                Shard(c, position, blade, .108f, .034f, Steel);
                c.Triangle(position - blade * .05f, position + blade * .108f, position + Normal(blade) * .028f, Pearl);
                c.Line(position - blade * .075f, position - blade * .165f, .025f, Gold);
            }
            return;
        }
        Vector2 flank = Normal(d);
        c.Line(position - d * length * .75f, position, .016f, Pearl);
        Shard(c, position + d * .04f, d, .061f, .028f, tint);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Vector2 tail = position - d * length * .60f;
            c.Triangle(tail + d * .054f, tail - d * .068f + flank * sign * (id == "shortbow" ? .025f : .044f), tail - d * .042f, tint);
        }
    }
}
