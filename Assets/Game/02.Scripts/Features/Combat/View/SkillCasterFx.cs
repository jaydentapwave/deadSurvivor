using UnityEngine;

// Per-caster light, gathered at the feet and released with the actual attack frame.
public static class SkillCasterFx
{
    private static readonly Color Bruno = new Color32(255, 164, 85, 255);
    private static readonly Color Lena = new Color32(151, 237, 108, 255);
    private static readonly Color Mira = new Color32(195, 145, 255, 255);
    private static readonly Color Bolt = new Color32(132, 255, 213, 255);
    private static readonly Color Dust = new Color32(225, 198, 146, 255);

    public static void Draw(SkillFxCanvas canvas, SkillCue cue, Vector2 foot, Vector2 target, float groundAspect,
        bool forestWeapons = false, Vector2? weaponTip = null)
    {
        if (cue.Member == null) return;
        var tint = cue.Member.CharacterId switch
        {
            "bruno" => Bruno,
            "lena" => Lena,
            "mira" => Mira,
            "bolt" => Bolt,
            _ => Color.clear
        };
        if (tint.a == 0) return;

        var aim = target - foot;
        aim = aim.sqrMagnitude > .000001f ? aim.normalized : Vector2.right;
        var muzzle = weaponTip ?? (foot + Vector2.up * .28f + aim * .18f);

        if (cue.Kind == SkillCueKind.Cast && cue.Duration >= .08f)
        {
            float t = Mathf.Clamp01(cue.Age / cue.Duration);
            Gather(canvas, foot, muzzle, aim, groundAspect, t, tint);
        }
        else if (cue.Kind == SkillCueKind.Release)
        {
            float age = cue.Age * (forestWeapons ? SkillWeaponFx.ForestEffectSpeed : 1);
            if (age < .25f)
            {
                Step(canvas, foot, aim, groundAspect, age / .25f, tint);
            }
        }
    }

    private static void Gather(SkillFxCanvas canvas, Vector2 foot, Vector2 muzzle, Vector2 aim,
        float groundAspect, float t, Color tint)
    {
        float eased = t * t * (3f - 2f * t);
        float strength = .38f + .62f * eased;
        float spread = Mathf.Lerp(.62f, .18f, eased);
        canvas.Glow(foot, new Vector2(.46f, .08f + groundAspect * .14f), Alpha(tint, .46f * strength));

        // Short tapered streams converge on the foot, leaving the space above the ankle clear.
        for (int i = 0; i < 5; i++)
        {
            float theta = (20f + 72f * i + 22f * eased) * Mathf.Deg2Rad;
            var ray = new Vector2(Mathf.Cos(theta), Mathf.Sin(theta) * groundAspect);
            var side = Vector2.Perpendicular(ray).normalized * .015f;
            var tip = foot + ray * (spread * .39f);
            var mid = foot + ray * (spread * .76f);
            canvas.Quad(foot + ray * spread, mid + side, tip, mid - side, Alpha(tint, strength * .74f));
        }

        var flank = foot + Vector2.up * .32f - Vector2.right * (Mathf.Sign(aim.x) * .13f);
        canvas.Glow(flank, new Vector2(.21f, .38f), Alpha(tint, .27f * strength));
        var tangent = Vector2.Perpendicular(aim);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            var start = muzzle - aim * .13f + tangent * (sign * .23f);
            var point = Vector2.Lerp(start, muzzle, eased);
            var trail = (start - muzzle).normalized;
            canvas.Triangle(point, point + trail * .10f + aim * .014f,
                point + trail * .10f - aim * .014f, Alpha(tint, .80f * strength));
        }
    }

    private static void Step(SkillFxCanvas canvas, Vector2 foot, Vector2 aim, float groundAspect, float t, Color tint)
    {
        float push = 1f - (1f - t) * (1f - t);
        float fade = 1f - t;
        var floorAim = new Vector2(aim.x, aim.y * groundAspect);
        var heel = foot - floorAim * .07f;
        var reflectedLight = foot + Vector2.up * .24f + floorAim * .12f;
        canvas.Glow(reflectedLight, new Vector2(.26f, .32f), Alpha(tint, .39f * fade * fade));
        canvas.Glow(heel, new Vector2(.25f + .20f * push, .07f), Alpha(tint, .36f * fade));

        // Two low dust plumes kick back from the heel. Each sheds one heavier chip.
        var side = Vector2.Perpendicular(aim);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            var kick = -aim + side * (sign * .81f);
            kick.y *= groundAspect;
            var dust = heel + kick * (.07f + push * .31f) + Vector2.up * (.07f * Mathf.Sin(Mathf.PI * t));
            canvas.Glow(dust, new Vector2(.09f + .09f * t, .047f + .065f * t), Alpha(Dust, .58f * fade));
            var chip = dust + kick * (.08f + push * .10f) + Vector2.up * (.11f * Mathf.Sin(Mathf.PI * t));
            float size = .029f * fade;
            canvas.Triangle(chip + Vector2.up * size, chip + new Vector2(size, -size * .5f),
                chip - new Vector2(size, size * .4f), Alpha(Dust, .92f * fade));
        }
    }

    private static Color Alpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
