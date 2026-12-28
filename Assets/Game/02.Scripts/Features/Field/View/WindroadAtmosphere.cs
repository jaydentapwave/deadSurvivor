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

    public void Sample(float time)
    {
        if (_last == time) return;
        _last = time;
        _used = 0;
        float q = time * 2 * PI;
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
