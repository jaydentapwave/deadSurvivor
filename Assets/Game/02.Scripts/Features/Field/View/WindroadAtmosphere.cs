using UnityEngine;
using static UnityEngine.Mathf;

// Fixed renderer pool shared by all five zones. Positions use stage.js canvas coordinates.
internal sealed class WindroadAtmosphere
{
    private readonly SpriteRenderer[] _pool = new SpriteRenderer[81];
    private readonly Sprite _glow, _leaf, _spark, _shade;
    private readonly Vector2[] _seeds = new Vector2[72];
    private Vector2 _size;
    private string _key;
    private int _used, _previous;
    private float _last = -1;

    public WindroadAtmosphere(Transform root, H1SpriteLibrary art)
    {
        _glow = art.WindroadSprite("glow");
        _leaf = art.WindroadSprite("leaf");
        _spark = art.WindroadSprite("spark");
        _shade = art.WindroadSprite("shade");
        for (int i = 0; i < _seeds.Length; i++)
            _seeds[i] = new Vector2(Seed(i + 3.7f), Seed(i + 1.82f));
        for (int i = 0; i < _pool.Length; i++)
        {
            var go = new GameObject("Windroad air", typeof(SpriteRenderer));
            go.layer = HD2DBackgroundRig.BackgroundLayer;
            go.transform.SetParent(root, false);
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sortingOrder = -998;
            renderer.sharedMaterial = art.Material;
            renderer.enabled = false;
            _pool[i] = renderer;
        }
    }

    private static float Seed(float i) => Repeat(Sin(i * 43.92f + 27) * 36251.3f, 1);

    public void SetZone(string key, Vector2 size)
    {
        _size = size;
        _key = key;
        _last = -1;
    }

    private void Draw(Sprite sprite, float x, float y, float w, float h, Color color, float alpha, float angle = 0)
    {
        var renderer = _pool[_used++];
        renderer.enabled = true;
        renderer.sprite = sprite;
        color.a = alpha;
        renderer.color = color;
        var t = renderer.transform;
        t.localPosition = new Vector3(x - _size.x / 2, _size.y / 2 - y);
        t.localScale = new Vector3(w / 64, h / 64, 1);
        t.localRotation = Quaternion.Euler(0, 0, -angle * Rad2Deg);
    }

    private void Glitter(float time, int count, float x, float y, float w, float h)
    {
        for (int i = 0; i < count; i++)
        {
            var seed = _seeds[i];
            float t = Repeat(time * (5 + i % 6) + seed.x, 1);
            float bright = Pow(Sin(t * PI), 4);
            Draw(_spark, x + (seed.x - .5f) * w + 13 * t, y + (seed.y - .5f) * h,
                bright * (6 + seed.y * 24), 1.6f, Color.white, bright * .8f);
        }
    }

    private void ForestLights(float q)
    {
        void Lamp(float x, float y)
        {
            float intensity = .34f + .07f * Sin(q * 19 + x) + .05f * Sin(q * 32 + y);
            Draw(_glow, x, y, 128, 136, new Color(1, .54f, .14f), intensity);
        }

        switch (_key)
        {
            case "z1":
                Lamp(1202, 354);
                Lamp(1101, 482);
                break;
            case "z2":
                Lamp(1201, 355);
                Lamp(813, 268);
                Lamp(1426, 269);
                break;
            case "z3":
                Lamp(1059, 500);
                Lamp(1363, 500);
                foreach (var point in ShrineStones)
                {
                    float pulse = Pow(Max(0, Cos(q * 3 - Abs(point.x - 1197) * .007f)), 4);
                    Draw(_glow, point.x, point.y, 82, 82, new Color(.41f, 1, .84f), pulse * .7f);
                }
                break;
            case "z4":
                Lamp(1102, 480);
                Lamp(1307, 311);
                Draw(_glow, 747, 524, 292, 156, new Color(1, .45f, .1f), .24f + .07f * Sin(q * 28));
                break;
            case "d1":
                Lamp(1102, 481);
                Lamp(1118, 366);
                Lamp(1321, 366);
                for (int i = 0; i < Ore.Length; i++)
                {
                    var point = Ore[i];
                    float pulse = Pow(Max(0, Cos(q * 3 + point.x * .038f)), 21);
                    Draw(_glow, point.x, point.y, 46, 46, new Color(.74f, 1, .91f), pulse);
                }
                break;
            default: return;
        }
        Lamp(409, _key == "z2" ? 559 : 542);
    }

    private static readonly Vector2[] ShrineStones =
    {
        new(431, 326), new(601, 217), new(704, 433), new(991, 380), new(1467, 297), new(1562, 411)
    };
    private static readonly Vector2[] Ore = { new(1178, 458), new(1232, 433), new(1299, 441) };

    public void Sample(float time)
    {
        if (_last == time) return;
        _last = time;
        _used = 0;
        float q = time * 2 * PI;
        ForestLights(q);
        if (_key == "D")
        {
            Glitter(time, 26, 851, 370, 320, 10);
            var light = new Color(1, .84f, .38f);
            for (int i = 0; i < 3; i++)
            {
                int x = i == 0 ? 410 : i == 1 ? 490 : 520;
                Draw(_glow, x, 232, 62, 62, light, .25f + .065f * Sin(11*q+x) + .06f * Sin(17*q));
            }
            for (int i = 0; i < 17; i++)
            {
                float x = 80 + Seed(i)*1170 + Sin(q*2+i)*22;
                float y = 245 + Seed(i*2.8f)*140 + Cos(q*3+i)*14;
                float a = Pow(.5f + .5f * Sin(i+q*(i%3+3)), 2);
                Draw(_glow, x, y, 16, 16, light, a*.55f);
                Draw(_spark, x, y, 3, 3, light, a);
            }
        }
        else
        {
            bool lake = _key == "C";
            bool road = _key == "B";
            float ground = lake || road ? 448 : 480;
            Draw(_shade, _size.x*(.5f+.82f*Cos(q)), (ground+_size.y)/2, 660, _size.y-ground,
                new Color(.27f,.22f,.39f), .095f);
            if (road)
            {
                Glitter(time, 12, 1225, 360, 54, 9);
                for (int i = 0; i < 6; i++)
                {
                    float t = Repeat(time+.23f+.015f*i,1);
                    float x = 630+t*985, y = 156+(i%2==1?1:-1)*i*6+Sin(q*2)*13;
                    float flap = .55f*Sin(q*31+i*.9f);
                    var ink = new Color(.1f,.22f,.28f);
                    Draw(_spark,x-3.5f,y-3.5f*Sin(flap),8,2,ink,.68f*Sin(t*PI),flap);
                    Draw(_spark,x+3.5f,y-3.5f*Sin(flap),8,2,ink,.68f*Sin(t*PI),-flap);
                }
            }
            else
            {
                if (lake)
                {
                    Glitter(time,48,756,378,206,45);
                    Glitter(time,17,965,330,142,24);
                }
                else if (_key == "z2")
                {
                    // FP1 brook under the arch, in the unscaled upper section of the plate.
                    Glitter(time, 14, 1110, 549, 282, 47);
                }
                else if (_key == "A2" || _key == "A")
                {
                    Glitter(time, 12, 591, 438, 95, 11);
                }
                for (int i = 0; i < 15; i++)
                {
                    float t = Repeat(Seed(i+30)+time*(i%2+2),1);
                    float x = (lake?1610:555)-Seed(i+9)*420-t*(260+Seed(i)*305)-24*Sin(q*6+i);
                    float y = 60+Seed(i+4)*80+410*t+17*Sin(q*7+i);
                    var color = lake ? new Color(.43f+.16f*(i%3),.65f,.17f) : new Color(.8f+.08f*(i%3),.33f+.13f*(i%3),.13f);
                    Draw(_leaf,x,y,14,10*(.18f+.82f*Abs(Cos(i+q*6))),color,.9f*Pow(Sin(PI*t),.6f),.4f+q*(i%3+2)+i);
                }
            }
        }
        for (int i = _used; i < _previous; i++) _pool[i].enabled = false;
        _previous = _used;
    }
}
