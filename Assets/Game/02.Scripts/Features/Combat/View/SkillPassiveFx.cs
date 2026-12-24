using UnityEngine;

public static class SkillPassiveFx
{
    private static readonly Color Gold = new Color32(255, 204, 105, 255);
    private static readonly Color Leaf = new Color32(182, 236, 137, 255);
    private static readonly Color Ember = new Color32(255, 151, 79, 255);
    private static readonly Color Violet = new Color32(204, 175, 255, 255);
    private static readonly Color Mint = new Color32(142, 247, 205, 255);
    private static readonly Color Ivory = new Color32(255, 248, 213, 255);
    private static readonly Color Bronze = new Color32(138, 78, 55, 255);
    private static readonly Color Pine = new Color32(49, 89, 66, 255);
    private static readonly Color Amethyst = new Color32(113, 84, 167, 255);

    public static void Draw(SkillFxCanvas canvas, SkillCue cue, Vector2 from, Vector2 to, float radius)
    {
        float t = Mathf.Clamp01(cue.Age / Mathf.Max(.001f, cue.Duration));
        float strike = 1f - (1f - t) * (1f - t);
        float fadeSeconds = Mathf.Min(.16f, cue.Duration * .54f);
        float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((cue.Duration - cue.Age) / Mathf.Max(.001f, fadeSeconds)));
        Vector2 chest = to + Vector2.up * .39f;
        Vector2 weapon = to + new Vector2(.23f, .50f);
        Vector2 direction = to - from;
        direction = direction.sqrMagnitude < .0001f ? Vector2.right : direction.normalized;
        Vector2 side = Vector2.Perpendicular(direction);
        Color gold = Tint(Gold, alpha);
        Color leaf = Tint(Leaf, alpha);
        Color fire = Tint(Ember, alpha);
        Color violet = Tint(Violet, alpha);
        Color mint = Tint(Mint, alpha);
        Color core = Tint(Ivory, alpha);

        switch (cue.Id)
        {
            case "counter":
                Vector2 slash = chest + direction * (.28f - .43f * strike);
                Vector2 cut = slash - direction * .25f + side * .15f;
                canvas.Quad(slash + direction * .16f, slash + side * .065f, cut,
                    slash - direction * .08f - side * .045f, gold);
                canvas.Line(slash + direction * .13f, cut, .018f, core);
                Facet(canvas, chest + side * (.10f + .13f * strike), side, .07f, .025f, gold, core);
                break;
            case "sweepingStrike":
                float reach = Mathf.Max(.45f, radius);
                GroundArc(canvas, from + Vector2.up * .08f, reach, -65f + 225f * t, 220f, .029f, gold);
                GroundArc(canvas, from + Vector2.up * .08f, reach * .91f, 45f + 225f * t, 70f, .017f, core);
                Vector2 rim = from + Vector2.up * .08f + Vector2.Scale(Unit(155f + 225f * t), new Vector2(reach, reach * .40f));
                Facet(canvas, rim, Unit(245f + 225f * t), .09f, .027f, gold, core);
                break;
            case "intercept":
                Link(canvas, from, to, t, gold);
                Shield(canvas, chest, .14f, strike, gold);
                break;
            case "ironWall":
                Vector2 shoulder = chest + new Vector2(-.20f, .05f);
                for (int plate = -1; plate <= 1; plate++)
                {
                    Vector2 platePos = shoulder + new Vector2(plate * (.064f + .09f * (1f - strike)), .05f * (1 - Mathf.Abs(plate)));
                    Facet(canvas, platePos, Vector2.up, .134f, .042f, Tint(Bronze, alpha), gold);
                }
                break;
            case "defiance":
                Shield(canvas, chest, .32f, t, gold);
                Vector2 notch = chest + Vector2.left * (.025f + .08f * (1f - strike));
                canvas.Line(notch + new Vector2(.08f, .14f), notch, .029f, core);
                canvas.Line(notch, notch + new Vector2(.08f, -.12f), .021f, gold);
                Star(canvas, chest, .14f * (1f - t), core);
                break;
            case "battleCry":
                Star(canvas, weapon, .13f + .07f * (1f - t), gold);
                canvas.Arc(weapon, .16f + .12f * t, 25f, 75f, .022f, core);
                canvas.Arc(weapon, .21f + .15f * strike, 36f, 51f, .020f, gold);
                break;
            case "piercingArrow":
                Vector2 pass = from + Vector2.up * .39f;
                canvas.Line(pass - direction * .18f, pass + direction * (.22f + .32f * t), .022f, leaf);
                canvas.Line(pass - side * (.046f + .055f * strike), pass - side * (.115f + .08f * strike) - direction * .06f, .020f, leaf);
                canvas.Line(pass + side * (.046f + .055f * strike), pass + side * (.115f + .08f * strike) - direction * .06f, .020f, leaf);
                break;
            case "splitArrow":
                Vector2 quill = from + Vector2.up * .30f + direction * .15f;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector2 feather = quill + sign * side * (.035f + .09f * strike);
                    Facet(canvas, feather, (direction + sign * side * .5f).normalized, .105f, .026f, leaf, core);
                }
                break;
            case "weakSpot":
                Star(canvas, chest, .14f + .13f * t, leaf);
                Star(canvas, chest, .09f, core);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 ray = Unit(45f + i * 90f);
                    canvas.Line(chest + ray * (.13f + .07f * strike), chest + ray * (.15f + .12f * strike), .021f, leaf);
                }
                break;
            case "markPrey":
                Vector2 mark = chest + new Vector2(.34f, .05f);
                float lockRadius = .095f + .065f * Mathf.Clamp01(1f - cue.Age * 6f);
                canvas.Disc(mark, lockRadius * .98f, Tint(Pine, .66f * alpha));
                for (int i = 0; i < 4; i++)
                {
                    float bearing = i * 90f + Mathf.Clamp01(1f - cue.Age * 6f) * 24f;
                    canvas.Arc(mark, lockRadius, bearing + 12f, 63f, .018f, leaf);
                    Vector2 ray = Unit(bearing);
                    canvas.Line(mark + ray * (lockRadius * .67f), mark + ray * (lockRadius + .024f), .018f, core);
                }
                canvas.Disc(mark, .017f, core);
                break;
            case "huntMomentum":
                for (int i = 0; i < 2; i++)
                    canvas.Arc(weapon, .14f + .08f * i, 135f * t + 160f * i, 125f, .027f, leaf);
                Facet(canvas, weapon + Unit(135f * t + 125f) * .14f, Unit(135f * t + 197f), .065f, .026f, leaf, core);
                break;
            case "sniperStance":
                Vector2 rest = to + Vector2.up * .06f;
                Vector2 spread = new Vector2(.19f + .17f * (1f - t), .10f * (1f - t));
                canvas.Line(rest - spread, rest + spread, .012f, leaf);
                canvas.Disc(rest - spread, .033f, core);
                canvas.Disc(rest + spread, .033f, core);
                float align = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, .7f, t));
                canvas.Line(rest + Vector2.up * (.067f * align), rest - Vector2.up * (.067f * align), .019f, core);
                break;
            case "spreadingEmber":
                float flight = Mathf.Clamp01(t / .72f);
                Vector2 spark = EmberPath(from, to, flight);
                Vector2 sparkTail = EmberPath(from, to, Mathf.Max(0f, flight - .15f));
                canvas.Line(sparkTail, spark, .027f, fire);
                canvas.Disc(spark, .032f, core);
                if (flight >= 1f)
                    Flame(canvas, spark + Vector2.up * (.05f * strike), .105f, fire, core);
                break;
            case "burn":
                Vector2 coal = chest + Vector2.up * (.06f + .08f * t);
                canvas.Glow(coal, .105f * (1f - .4f * strike), Tint(Ember, .43f * alpha));
                Flame(canvas, coal, .13f * (1f - .5f * t), fire, core);
                canvas.Disc(coal + new Vector2(.04f * strike, .09f + .09f * t), .020f * (1f - .55f * t), fire);
                break;
            case "finalFlame":
                Vector2 crater = to + Vector2.up * .15f;
                canvas.Glow(crater, .21f * (1f - t), Tint(Ember, .55f * alpha));
                for (int i = 0; i < 6; i++)
                {
                    Vector2 ray = Unit(15f + i * 60f);
                    Vector2 tip = crater + Vector2.Scale(ray, new Vector2(1f, .55f))
                        * Mathf.Lerp(.10f, Mathf.Max(.43f, radius), strike);
                    tip.y += Mathf.Sin(t * Mathf.PI) * (.12f + .07f * (i % 2));
                    Facet(canvas, tip, ray, .11f * (1f - .5f * t), .037f, fire, core);
                }
                break;
            case "chainSpell":
                float rewind = -30f + 225f * strike;
                canvas.Arc(weapon, .14f, rewind - 200f, 200f, .024f, violet);
                Vector2 hand = weapon + Unit(rewind) * .14f;
                Facet(canvas, hand, Unit(rewind + 90f), .056f, .033f, violet, core);
                canvas.Line(weapon, weapon + Unit(rewind) * .082f, .017f, core);
                break;
            case "manaSurge":
                for (int i = 0; i < cue.Index; i++)
                {
                    float offset = i - (cue.Index - 1) * .5f;
                    Vector2 bead = chest + new Vector2(offset * .111f, .285f - .014f * offset * offset);
                    Facet(canvas, bead, Vector2.up, .061f, .039f, Tint(Amethyst, alpha), violet);
                    if (i == cue.Index - 1)
                        canvas.Disc(bead, .017f, core);
                }
                if (cue.Index == 0)
                    Star(canvas, chest + Vector2.up * .28f, .07f * (1f - t), core);
                break;
            case "manaBarrier":
                Vector2 crystal = chest + Vector2.right * .23f;
                float gap = .09f * (1f - t);
                canvas.Triangle(crystal + new Vector2(-gap, .18f), crystal + new Vector2(-gap - .11f, 0f),
                    crystal + new Vector2(-gap, -.18f), violet);
                canvas.Triangle(crystal + new Vector2(gap, .18f), crystal + new Vector2(gap + .09f, .02f),
                    crystal + new Vector2(gap, -.18f), core);
                canvas.Line(crystal + new Vector2(-gap - .11f, 0f), crystal + new Vector2(-gap, -.075f), .014f, core);
                canvas.Line(crystal + new Vector2(gap, -.075f), crystal + new Vector2(gap + .09f, .02f), .014f, violet);
                break;
            case "sharedLight":
                Vector2 source = from + Vector2.up * .36f;
                Vector2 previous = source;
                float path = Mathf.Clamp01(t / .68f);
                for (int i = 1; i <= 8; i++)
                {
                    float u = i * path / 8f;
                    Vector2 point = Vector2.Lerp(source, chest, u) + Vector2.up * (.56f * u * (1f - u));
                    canvas.Line(previous, point, .019f, mint);
                    previous = point;
                }
                Star(canvas, previous, .065f + path * .035f, core);
                break;
            case "firstAid":
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector2 root = to + Vector2.up * .10f;
                    Vector2 petalTip = root + new Vector2(i * (.18f + .13f * t), .25f + .13f * t);
                    canvas.Quad(root, root + new Vector2(i * .14f, .07f), petalTip, root + new Vector2(i * .09f, .18f), mint);
                    Vector2 inner = root + new Vector2(i * (.085f + .045f * strike), .27f + .13f * strike);
                    Facet(canvas, Vector2.Lerp(root, inner, .60f), (inner - root).normalized, .115f, .035f, mint, core);
                }
                break;
            case "retribution":
                Vector2 muzzle = from + Vector2.up * .30f + direction * .13f;
                Star(canvas, muzzle, .11f * (1f - t), gold);
                canvas.Line(muzzle - side * .08f - direction * .06f, muzzle - direction * .02f, .018f, gold);
                canvas.Line(muzzle + side * .08f - direction * .06f, muzzle - direction * .02f, .018f, gold);
                break;
            case "overflow":
                Shield(canvas, chest + Vector2.right * .22f, .17f, t, mint);
                Vector2 shell = chest + Vector2.right * .22f;
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 mote = shell + new Vector2(i * (.055f + .045f * (1f - strike)), .17f * (1f - strike));
                    Facet(canvas, mote, Vector2.up, .056f, .024f, mint, core);
                }
                break;
            case "blessing":
                Vector2 charm = weapon + Vector2.up * (.09f * (1f - strike));
                canvas.Ring(charm, .083f, .015f, mint);
                Star(canvas, charm, .12f * (1f - .30f * strike), core);
                break;
            case "protectionPrayer":
                Shield(canvas, chest, .30f, t, mint);
                Vector2 crest = chest + Vector2.up * .045f;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector2 sprig = new Vector2(sign * .62f, .78f);
                    Facet(canvas, crest + sprig * .045f, sprig, .075f, .025f, mint, core);
                }
                break;
        }
    }

    public static void Projectile(SkillFxCanvas canvas, ProjectileState projectile, string id, Vector2 position, Vector2 direction)
    {
        Vector2 side = Vector2.Perpendicular(direction);
        switch (id)
        {
            case "retribution":
                Facet(canvas, position, direction, .20f, .047f, Gold, Ivory);
                Vector2 heel = position - direction * .09f;
                canvas.Quad(heel, heel - direction * .12f + side * .075f,
                    heel - direction * .09f, heel - direction * .12f - side * .075f, Gold);
                canvas.Line(heel, heel - direction * .21f, .020f, Ivory);
                break;
            case "splitArrow":
                Vector2 quill = position - direction * .10f;
                canvas.Triangle(quill, quill - direction * .13f + side * .075f, quill - direction * .09f, Leaf);
                canvas.Triangle(quill, quill - direction * .13f - side * .075f, quill - direction * .09f, Ivory);
                canvas.Line(quill - direction * .06f, quill - direction * .17f, .017f, Pine);
                break;
            case "piercingArrow":
                float trail = projectile.HitMonsterIdSet.Count > 0 ? .48f : .29f;
                canvas.Triangle(position - direction * trail, position + side * .020f, position - side * .020f, Leaf);
                canvas.Line(position - direction * trail * .76f, position - direction * .07f, .012f, Ivory);
                break;
        }
    }

    private static Vector2 EmberPath(Vector2 from, Vector2 to, float t) =>
        Vector2.Lerp(from, to, t) + Vector2.up * (.37f + .72f * t * (1f - t));

    // Two faces keep small crests, cinders and fletching readable against both grass and clothing.
    private static void Facet(SkillFxCanvas canvas, Vector2 center, Vector2 axis, float length, float width, Color baseColor, Color glint)
    {
        Vector2 tip = center + axis * length;
        Vector2 tail = center - axis * length * .78f;
        Vector2 shoulder = center - axis * length * .12f;
        Vector2 side = Vector2.Perpendicular(axis) * width;
        canvas.Triangle(tip, shoulder + side, tail, baseColor);
        canvas.Triangle(tip, tail, shoulder - side, glint);
    }

    private static void GroundArc(SkillFxCanvas canvas, Vector2 center, float radius, float start, float sweep, float width, Color color)
    {
        Vector2 axes = new Vector2(radius, radius * .40f);
        Vector2 previous = center + Vector2.Scale(axes, Unit(start));
        int steps = Mathf.CeilToInt(sweep / 12f);
        for (int i = 1; i <= steps; i++)
        {
            Vector2 next = center + Vector2.Scale(axes, Unit(start + sweep * i / steps));
            canvas.Line(previous, next, width, color);
            previous = next;
        }
    }

    private static void Link(SkillFxCanvas canvas, Vector2 from, Vector2 to, float t, Color color)
    {
        Vector2 height = Vector2.up * .36f;
        from += height;
        to += height;
        Vector2 bend = (from + to) * .5f + Vector2.up * .10f;
        canvas.Line(from, bend, .020f, color);
        canvas.Line(bend, to, .020f, color);
        Vector2 point = t < .5f ? Vector2.Lerp(from, bend, t * 2f) : Vector2.Lerp(bend, to, t * 2f - 1f);
        canvas.Disc(point, .045f, color);
    }

    private static void Shield(SkillFxCanvas canvas, Vector2 center, float size, float t, Color color)
    {
        float gap = .40f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 2f)));
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Vector2 top = center + new Vector2(sign * gap, .83f) * size;
            Vector2 rim = center + new Vector2(sign * (.77f + gap), .51f) * size;
            Vector2 edge = center + new Vector2(sign * (.62f + gap), -.30f) * size;
            Vector2 basePoint = center + new Vector2(sign * gap, -.85f) * size;
            canvas.Line(top, rim, .030f, color);
            canvas.Line(rim, edge, .030f, color);
            canvas.Line(edge, basePoint, .030f, color);
        }
    }

    private static void Flame(SkillFxCanvas canvas, Vector2 p, float size, Color fire, Color core)
    {
        canvas.Quad(p - Vector2.up * size * .4f, p + Vector2.right * size * .55f,
            p + new Vector2(.3f, 1.15f) * size, p - Vector2.right * size * .42f, fire);
        canvas.Disc(p, size * .24f, core);
    }

    private static void Star(SkillFxCanvas canvas, Vector2 p, float size, Color color)
    {
        canvas.Quad(p + Vector2.up * size, p + Vector2.right * size * .20f,
            p - Vector2.up * size, p - Vector2.right * size * .20f, color);
        canvas.Quad(p + Vector2.right * size * .85f, p - Vector2.up * size * .18f,
            p - Vector2.right * size * .85f, p + Vector2.up * size * .18f, color);
    }

    private static Vector2 Unit(float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
    }

    private static Color Tint(Color color, float alpha)
    {
        color.a *= alpha;
        return color;
    }
}
