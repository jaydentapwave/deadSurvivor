using UnityEngine;

// Forest basics share the skill mesh, palette and camera plane. They use only the
// projectile's live floor position and damage/healing already accepted by combat.
public static partial class SkillWeaponFx
{
    internal static void ForestFlight(SkillFxCanvas c, ProjectileState shot, Vector2 center,
        Vector2 direction, Vector2 target, float unit)
    {
        string id = shot.Action.Weapon.Item.Id;
        Vector2 d = Dir(direction);
        float age = shot.Traveled / Mathf.Max(.001f, shot.Speed);
        float distance = shot.IsExplosion ? Vector2.Distance(shot.Position, shot.TargetPosition)
            : shot.Action.Target != null ? Vector2.Distance(shot.Position, shot.Action.Target.Position)
            : Mathf.Max(0, shot.Range - shot.Traveled);
        float u = shot.Traveled / Mathf.Max(.001f, shot.Traveled + distance);
        if (id == "firestaff")
        {
            var axes = new Vector2(.22f, .067f) * (.5f + u);
            Crescent(c, target, axes, 0, 360, .019f, Fade(Fire, .76f));
            Shard(c, target + Vector2.up * .045f, Vector2.up, .09f * u, .036f, Gold);
            return;
        }

        // Lead out from the floating weapon. Fade the offset before contact so
        // a piercing shot continues on its real trajectory.
        float lift = id == "longbow" ? .53f : id == "shortbow" ? .25f : id == "throwingknife" ? .19f : 0;
        float release = (1 - Mathf.SmoothStep(0, 1, age / .16f)) * (1 - u);
        Vector2 p = center + unit * (release * (new Vector2(Mathf.Sign(d.x), .74f))
            + Vector2.up * (lift * Mathf.Sin(u * Mathf.PI)));
        if (lift > 0)
        {
            d = Dir(d + Vector2.up * (lift * Mathf.Cos(u * Mathf.PI)));
        }

        switch (id)
        {
            case "longbow": case "shortbow": case "crossbow": case "repeater":
                float length = id == "longbow" ? .38f : id == "shortbow" ? .29f : id == "crossbow" ? .24f : .18f;
                float width = id == "crossbow" ? .044f : .031f;
                var tail = p - d * length;
                var side = Normal(d) * width;
                c.Line(tail, p, width * .8f, Rock);
                c.Line(tail + side * .21f, p + side * .21f, .01f, Gold);
                c.Triangle(p + d * .05f, p - d * .05f + side, p - d * .05f - side, Pearl);
                c.Triangle(tail + d * .08f, tail - side, tail + side, id == "repeater" ? Gold : Ember);
                break;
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

    internal static void ForestContact(SkillFxCanvas c, SkillCue cue, Vector2 foot, Vector2 p, Vector2 direction)
    {
        string id = cue.Id;
        if (cue.Kind == SkillCueKind.Heal)
        {
            ForestHeal(c, id, foot, Mathf.Clamp01(cue.Age / cue.Duration));
            return;
        }
        var d = Dir(direction);
        float side = Mathf.Sign(d.x);
        float age = cue.Age;
        float force = id switch
        {
            "greatsword" or "meteorstaff" => 1.27f,
            "axe" or "mace" => 1.15f,
            "shortbow" or "repeater" => .69f,
            _ => .92f
        };
        var accent = id switch
        {
            "spear" or "crossbow" or "throwingknife" => Steel,
            "firestaff" or "meteorstaff" => Fire,
            "wand" => Blue,
            "starorb" or "stormtome" => Violet,
            _ => Gold
        };
        float flash = 1 - Mathf.InverseLerp(ForestWeaponRack.Hold(id) * .73f, .15f, age);
        float t = Mathf.Clamp01(age / cue.Duration);
        float a = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        if (flash > 0)
        {
            if (id is "sword" or "axe" or "greatsword" or "spear" or "throwingknife")
            {
                float slope = id switch
                {
                    "sword" => .85f, "axe" => -1.22f, "greatsword" => -.83f, "throwingknife" => .26f, _ => 0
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
        if (id is "firestaff" or "meteorstaff" or "mace")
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
