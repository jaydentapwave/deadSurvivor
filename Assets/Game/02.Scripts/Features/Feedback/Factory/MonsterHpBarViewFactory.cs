using UnityEngine;

// 테두리와 채움은 같은 점 샘플링 텍스처를 공유한다. 장면당 한 번 만들고 막대 두 장만 풀에서 재사용한다.
public class MonsterHpBarViewFactory : System.IDisposable
{
    private const string PoolKey = "MonsterHpBarView";
    private const int SidePx = 3;
    private const int RimPx = 2;

    private readonly PoolManager _poolManager;
    private readonly MonsterHpBarViewRegistry _monsterHpBarViewRegistry;
    private readonly MonsterHpBarView _prefab;
    private readonly Transform _parent;
    private readonly Texture2D _texture;
    private readonly Sprite _frame;
    private readonly Sprite _fill;
    private readonly Vector2 _fillSize;

    public MonsterHpBarViewFactory(PoolManager poolManager, PlaceholderSpriteFactory placeholderSpriteFactory,
        FeedbackRulesRepository feedbackRulesRepository, MonsterHpBarViewRegistry monsterHpBarViewRegistry,
        MonsterHpBarView prefab, Transform parent)
    {
        _poolManager = poolManager;
        _monsterHpBarViewRegistry = monsterHpBarViewRegistry;
        _prefab = prefab;
        _parent = parent;
        var rules = feedbackRulesRepository.Rules.MonsterHp;
        _fillSize = new Vector2(rules.WidthPx - 2 * SidePx, rules.HeightPx - 2 * RimPx) / Const.PixelsPerUnit;
        _texture = CreateTexture(placeholderSpriteFactory.ParseColor(rules.BackColor),
            placeholderSpriteFactory.ParseColor(rules.FillColor));
        var pivot = new Vector2(0, .5f);
        _frame = Sprite.Create(_texture, new Rect(0, 0, 7, 8), pivot, Const.PixelsPerUnit, 0,
            SpriteMeshType.FullRect, new Vector4(SidePx, RimPx, SidePx, RimPx));
        _fill = Sprite.Create(_texture, new Rect(7, 2, 1, 4), pivot, Const.PixelsPerUnit, 0, SpriteMeshType.FullRect);
    }

    // 왼쪽 7열은 가운데 한 칸만 가로로 늘어나는 틀, 마지막 열은 빛·본색·그늘이 있는 체력이다.
    private static Texture2D CreateTexture(Color track, Color red)
    {
        Color32 clear = Color.clear;
        Color32 ink = new(29, 19, 24, 255);
        Color32 brass = new(193, 133, 70, 255);
        Color32 glint = new(255, 215, 138, 255);
        Color32 edge = new(101, 67, 48, 255);
        Color32 light = Color.Lerp(red, new Color32(255, 183, 125, 255), .59f);
        Color32 body = Color.Lerp(red, new Color32(255, 87, 52, 255), .48f);
        Color32 shade = Color.Lerp(red, ink, .35f);
        var texture = new Texture2D(8, 8, TextureFormat.RGBA32, false)
        {
            name = "MonsterHpBar",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        // Unity 픽셀 배열은 맨 아래 줄부터 채운다.
        texture.SetPixels32(new Color32[]
        {
            clear, clear, ink,   ink,   ink,   clear, clear, clear,
            clear, ink,   edge,  edge,  edge,  ink,   clear, clear,
            ink,   edge,  ink,   track, ink,   edge,  ink,   shade,
            ink,   brass, ink,   track, ink,   brass, ink,   red,
            ink,   glint, ink,   track, ink,   glint, ink,   body,
            ink,   brass, ink,   track, ink,   brass, ink,   light,
            clear, ink,   brass, edge,  brass, ink,   clear, clear,
            clear, clear, ink,   ink,   ink,   clear, clear, clear
        });
        texture.Apply(false, true);
        return texture;
    }

    public MonsterHpBarView Create(int monsterId)
    {
        var view = _poolManager.Get(PoolKey, _prefab, _parent);
        view.Initialize(_frame, _fill, _fillSize);
        _monsterHpBarViewRegistry.Register(monsterId, view);
        return view;
    }

    public void Release(int monsterId)
    {
        if (!_monsterHpBarViewRegistry.TryGet(monsterId, out var view))
        {
            GameLogger.LogWarning($"[MonsterHpBarViewFactory] No bar for monster {monsterId}");
            return;
        }

        _monsterHpBarViewRegistry.Unregister(monsterId);
        _poolManager.Release(PoolKey, view);
    }

    public void Dispose()
    {
        if (Application.isPlaying)
        {
            Object.Destroy(_frame);
            Object.Destroy(_fill);
            Object.Destroy(_texture);
        }
        else
        {
            Object.DestroyImmediate(_frame);
            Object.DestroyImmediate(_fill);
            Object.DestroyImmediate(_texture);
        }
    }
}
