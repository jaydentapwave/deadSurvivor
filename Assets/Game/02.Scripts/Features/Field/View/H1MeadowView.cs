using UnityEngine;

// Plate coordinates match the approved canvas, including the wheel's 1344 x 756 stage.
public sealed class H1MeadowView
{
    private readonly Camera _camera;
    private readonly Transform _plane;
    private readonly SpriteRenderer _plate, _props;
    private readonly H1SpriteLibrary _art;
    private readonly WindroadAtmosphere _air;
    private readonly ForestCastArt _forest;
    private Vector2 _size;
    private string _key;
    private Sprite[] _clip;
    private H1SpriteLibrary.ForestPropLayer[] _layers;
    private readonly System.Collections.Generic.List<SpriteRenderer> _forestRenderers = new();

    public H1MeadowView(Camera camera, H1SpriteLibrary art, ForestCastArt forest = null)
    {
        _camera = camera;
        _forest = forest;
        _art = art;
        _plane = new GameObject("H1 Meadow").transform;
        _plane.SetParent(camera.transform, false);
        _plate = Layer("Plate", -1000);
        _props = Layer("Windroad props", -999);
        _air = new WindroadAtmosphere(_plane, art);
        UpdateView(.5f, null, 0);
    }

    private SpriteRenderer Layer(string name, int order)
    {
        var child = new GameObject(name, typeof(SpriteRenderer));
        child.transform.SetParent(_plane, false);
        child.layer = HD2DBackgroundRig.BackgroundLayer;
        var renderer = child.GetComponent<SpriteRenderer>();
        renderer.sharedMaterial = _art.Material;
        renderer.sortingOrder = order;
        return renderer;
    }

    public static string PlateKey(string zone) => zone switch
    {
        "z2" => "B", "z3" => "C", "z4" => "D", "d1" => "A", _ => "A2"
    };

    private void SetZone(string key, string zone)
    {
        _key = key;
        var forest = _forest != null;
        _props.enabled = !forest;
        _plate.drawMode = forest ? SpriteDrawMode.Sliced : SpriteDrawMode.Simple;
        if (forest)
        {
            _plate.sprite = _forest.RoadForZone(zone);
            _plate.transform.localScale = Vector3.one;
            _size = _plate.size = new Vector2(_plate.sprite.rect.width, 1320);
            SetForestProps();
            _air.SetZone(zone ?? "z1", _size);
            return;
        }
        _plate.sprite = _art.WindroadSprite(key + "-plate");
        _clip = _art.WindroadClip(key);
        var pixels = _plate.sprite.rect.size;
        _size = key == "D" ? new Vector2(1344, 756) : pixels;
        _plate.transform.localScale = new Vector3(_size.x / pixels.x, _size.y / pixels.y, 1);
        // Top-left of each transparent prop sheet in the source plate.
        Vector2 corner = key switch
        {
            "A" => new Vector2(1050, 0), "B" => new Vector2(110, 152),
            "C" => new Vector2(1160, 124), "D" => new Vector2(495, 236),
            _ => new Vector2(1080, 150)
        };
        var center = corner + _clip[0].rect.size;
        _props.transform.localPosition = new Vector3(center.x - _size.x / 2, _size.y / 2 - center.y);
        _props.transform.localScale = new Vector3(2, 2, 1);
        _air.SetZone(key, _size);
    }

    private void SetForestProps()
    {
        _layers = _art.ForestProps(_plate.sprite.name);
        while (_forestRenderers.Count < _layers.Length)
            _forestRenderers.Add(Layer("Forest prop " + _forestRenderers.Count, -999));

        for (int i = 0; i < _forestRenderers.Count; i++)
        {
            var renderer = _forestRenderers[i];
            renderer.enabled = i < _layers.Length;
            renderer.sprite = null;
            if (!renderer.enabled) continue;
            // 소품은 늘어나는 전투로 위에 있어 배경의 좌상단을 따라간다.
            var layer = _layers[i];
            renderer.transform.localPosition = new Vector3(layer.x - _size.x / 2, _size.y / 2 - layer.y);
        }
    }

    public void UpdateView(float progress, string zone, float seconds, bool loot = false)
    {
        var key = PlateKey(zone);
        if (key != _key) SetZone(key, zone);
        float time = Mathf.Repeat(seconds, 16);
        if (_props.enabled)
        {
            _props.sprite = _clip[Mathf.Min(255, (int)(time * 16))];
        }
        else if (_layers != null)
        {
            for (int i = 0; i < _layers.Length; i++)
            {
                var sprite = _layers[i].Sample(time);
                if (_forestRenderers[i].sprite != sprite) _forestRenderers[i].sprite = sprite;
            }
        }
        _air.Sample(time / 16);
        float depth = _camera.farClipPlane - 1;
        float height = 2 * depth * Mathf.Tan(.5f * _camera.fieldOfView * Mathf.Deg2Rad);
        float width = height * _camera.aspect;
        float scale = Mathf.Max(height / _size.y, width / _size.x) * 1.06f;
        bool forest = _forest != null;
        if (forest)
        {
            scale = Mathf.Max(scale, height / _plate.sprite.rect.height);
        }
        float travel = Mathf.Min(_size.x * scale - width, width * .16f);
        float top = key == "A" ? (height - _size.y * scale) * .5f : 0;
        if (forest)
        {
            // Put the rear edge of the road above the back row of the battle formation.
            top = height * .04f + (_plate.sprite.border.w - _size.y * .5f) * scale;
        }
        if (loot)
        {
            // 하단에 땅이 이어지도록 여유 폭을 확보하고 소품과 전장을 함께 올린다.
            scale = Mathf.Max(scale, height * 1.23f / _size.y);
            top = height * .105f;
        }
        _plane.localScale = Vector3.one * scale;
        _plane.localPosition = new Vector3((.5f - progress) * travel, top, depth);
    }

    public void Dispose()
    {
        if (_plane == null) return;
        if (Application.isPlaying) Object.Destroy(_plane.gameObject);
        else Object.DestroyImmediate(_plane.gameObject);
    }
}
