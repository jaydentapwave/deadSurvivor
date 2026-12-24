using UnityEngine;

public static class SkillPassiveFx
{
    private static readonly Color Gold = new Color32(255, 204, 105, 255);
    private static readonly Color Leaf = new Color32(182, 236, 137, 255);
    private static readonly Color Ember = new Color32(255, 151, 79, 255);
    private static readonly Color Violet = new Color32(204, 175, 255, 255);
    private static readonly Color Mint = new Color32(142, 247, 205, 255);
    private static readonly Color Ivory = new Color32(255, 248, 213, 255);

    public static void Draw(SkillFxCanvas canvas, SkillCue cue, Vector2 from, Vector2 to, float radius)
    {
        float t = Mathf.Clamp01(cue.Age / Mathf.Max(.001f, cue.Duration));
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
                Vector2 slash = chest - direction * (.24f - .36f * t);
                canvas.Triangle(slash - side * .12f, slash + side * .08f, slash + direction * .34f + side * .17f, gold);
                canvas.Line(slash, slash + direction * .36f + side * .17f, .025f, core);
                break;
            case "sweepingStrike":
                float reach = Mathf.Max(.45f, radius);
                GroundArc(canvas, from + Vector2.up * .08f, reach, -65f + 225f * t, 220f, .029f, gold);
                GroundArc(canvas, from + Vector2.up * .08f, reach * .91f, 45f + 225f * t, 70f, .017f, core);
                break;
            case "intercept":
                Link(canvas, from, to, t, gold);
                break;
            case "ironWall":
                Shield(canvas, chest + new Vector2(-.20f, .05f), .15f, t, gold);
                break;
            case "defiance":
                Shield(canvas, chest, .32f, t, gold);
                Star(canvas, chest, .14f * (1f - t), core);
                break;
            case "battleCry":
                Star(canvas, weapon, .13f + .07f * (1f - t), gold);
                canvas.Arc(weapon, .16f + .12f * t, 25f, 75f, .022f, core);
                break;
            case "piercingArrow":
                Vector2 pass = from + Vector2.up * .39f;
                canvas.Line(pass - direction * .18f, pass + direction * (.22f + .32f * t), .022f, leaf);
                break;
            case "splitArrow":
                Vector2 quill = from + Vector2.up * .30f + direction * .15f;
                canvas.Line(quill, quill - direction * .15f + side * .08f, .032f, leaf);
                canvas.Line(quill, quill - direction * .15f - side * .08f, .032f, core);
                break;
            case "weakSpot":
                Star(canvas, chest, .14f + .13f * t, leaf);
                Star(canvas, chest, .09f, core);
                break;
            case "markPrey":
                Vector2 mark = chest + new Vector2(.34f, .05f);
                float lockRadius = .095f + .065f * Mathf.Clamp01(1f - cue.Age * 6f);
                for (int i = 0; i < 4; i++)
                    canvas.Arc(mark, lockRadius, i * 90f + 12f, 63f, .024f, leaf);
                canvas.Disc(mark, .024f, core);
                break;
            case "huntMomentum":
                for (int i = 0; i < 2; i++)
                    canvas.Arc(weapon, .14f + .08f * i, 135f * t + 160f * i, 125f, .027f, leaf);
                break;
            case "sniperStance":
                Vector2 rest = to + Vector2.up * .06f;
                Vector2 spread = new Vector2(.19f + .17f * (1f - t), .10f * (1f - t));
                canvas.Line(rest - spread, rest + spread, .012f, leaf);
                canvas.Disc(rest - spread, .033f, core);
                canvas.Disc(rest + spread, .033f, core);
                break;
            case "spreadingEmber":
                Vector2 spark = Vector2.Lerp(from, to, t) + Vector2.up * (.37f + Mathf.Sin(Mathf.PI * t) * .18f);
                canvas.Triangle(spark + side * .04f, spark - side * .04f, spark - direction * .16f, fire);
                canvas.Disc(spark, .045f, core);
                break;
            case "burn":
                Flame(canvas, chest + Vector2.up * (.06f + .12f * t), .15f * (1f - .5f * t), fire, core);
                break;
            case "finalFlame":
                for (int i = 0; i < 6; i++)
                {
                    Vector2 ray = Unit(15f + i * 60f);
                    Vector2 tip = to + Vector2.up * .15f + ray * Mathf.Lerp(.10f, Mathf.Max(.43f, radius), t);
                    canvas.Triangle(tip, tip - ray * .13f + Vector2.Perpendicular(ray) * .036f,
                        tip - ray * .13f - Vector2.Perpendicular(ray) * .036f, fire);
                }
                break;
            case "chainSpell":
                // The portrait also flashes the cooldown when time is actually refunded.
                canvas.Arc(weapon, .12f, -90f + 120f * t, 200f, .025f, violet);
                Star(canvas, weapon, .075f, core);
                break;
            case "manaSurge":
                for (int i = 0; i < cue.Index; i++)
                    Star(canvas, chest + new Vector2((i - (cue.Index - 1) * .5f) * .105f, .28f), .055f, violet);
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
                break;
            case "sharedLight":
                Link(canvas, from, to, t, mint);
                Star(canvas, chest, .09f, core);
                break;
            case "firstAid":
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector2 root = to + Vector2.up * .10f;
                    Vector2 petalTip = root + new Vector2(i * (.18f + .13f * t), .25f + .13f * t);
                    canvas.Quad(root, root + new Vector2(i * .14f, .07f), petalTip, root + new Vector2(i * .09f, .18f), mint);
                }
                break;
            case "retribution":
                Vector2 muzzle = from + Vector2.up * .30f + direction * .13f;
                Star(canvas, muzzle, .11f * (1f - t), gold);
                break;
            case "overflow":
                Shield(canvas, chest + Vector2.right * .22f, .17f, t, mint);
                canvas.Disc(chest + Vector2.right * .22f, .04f * (1f - t), core);
                break;
            case "blessing":
                Star(canvas, weapon, .12f, mint);
                Star(canvas, weapon, .06f, core);
                break;
            case "protectionPrayer":
                Shield(canvas, chest, .30f, t, mint);
                break;
        }
    }

    public static void Projectile(SkillFxCanvas canvas, ProjectileState projectile, string id, Vector2 position, Vector2 direction)
    {
        Vector2 side = Vector2.Perpendicular(direction);
        switch (id)
        {
            case "retribution":
                Vector2 tip = position + direction * .15f;
                Vector2 heel = position - direction * .16f;
                canvas.Triangle(tip, heel + side * .055f, heel - side * .055f, Gold);
                canvas.Line(heel - direction * .10f, tip, .018f, Ivory);
                break;
            case "splitArrow":
                Vector2 quill = position - direction * .10f;
                canvas.Triangle(quill, quill - direction * .13f + side * .075f, quill - direction * .09f, Leaf);
                canvas.Triangle(quill, quill - direction * .13f - side * .075f, quill - direction * .09f, Ivory);
                break;
            case "piercingArrow":
                canvas.Triangle(position - direction * .45f, position + side * .018f, position - side * .018f, Leaf);
                break;
        }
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
