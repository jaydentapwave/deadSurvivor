using System.Collections.Generic;
using UnityEngine;

// 몬스터 그림을 풀에서 꺼내 몸 그림을 넣고 등록부에 올린다. 돌려줄 때는 등록부에서 빼고 풀로.
// 몸은 데이터 그림 키가 있으면 아틀라스 그림(그림 넣기 기획서 C·E절), 비었거나 그림이 없으면 F1 마름모(색·크기 = 데이터) — 종류마다 한 번 정해 캐시.
// 예고 그림: 그림이 있는 돌진형 = <key>_telegraph, 자폭형 = <key>_inflate(아트 기준서 3.10). 다른 몬스터·마름모는 없음.
// 예고 표시는 효과 캐시가 데이터 크기로 그린 고리·길을 재사용한다.
public class MonsterViewFactory
{
    private const string PoolKey = "MonsterView";
    private const string PrefabPath = "Prefab/MonsterView";
    private static readonly Vector2 FootPivot = new(0.5f, 0f);

    private readonly PoolManager _poolManager;
    private readonly ResourceService _resourceService;
    private readonly MonsterViewRegistry _monsterViewRegistry;
    private readonly PlaceholderSpriteFactory _placeholderSpriteFactory;
    private readonly SpriteAtlasService _spriteAtlasService;
    private readonly RunRulesData _runRules;
    private readonly EffectSpriteCache _effectSpriteCache;

    private readonly Dictionary<string, (Sprite sprite, Sprite warningSprite, bool hasArt)> _bodySpriteDict = new();
    private readonly Dictionary<string, float> _headHeightDict = new();
    private readonly Dictionary<string, (Sprite[] body, Sprite[] warning)> _directionDict = new();
    private MonsterView _prefab;
    private Sprite _dashLineSprite;
    private Sprite _blastAreaSprite;

    public MonsterViewFactory(PoolManager poolManager, ResourceService resourceService, MonsterViewRegistry monsterViewRegistry,
        PlaceholderSpriteFactory placeholderSpriteFactory, SpriteAtlasService spriteAtlasService, RunRulesData runRules, EffectSpriteCache effectSpriteCache)
    {
        _poolManager = poolManager;
        _resourceService = resourceService;
        _monsterViewRegistry = monsterViewRegistry;
        _placeholderSpriteFactory = placeholderSpriteFactory;
        _spriteAtlasService = spriteAtlasService;
        _runRules = runRules;
        _effectSpriteCache = effectSpriteCache;
    }

    public MonsterView Create(Monster monster, Transform parent)
    {
        if (_prefab == null)
        {
            _prefab = _resourceService.Load<MonsterView>(PrefabPath);
            _dashLineSprite = _spriteAtlasService.Get("dash_line_1");
            _blastAreaSprite = _spriteAtlasService.Get("ground_blast_1");
        }

        var data = monster.Data;
        var dashLength = data.Behavior == MonsterBehavior.Charge ? data.Charge.DashSpeed * data.Charge.DashSeconds : 0f;
        var blastRadius = data.Behavior == MonsterBehavior.Bomb ? data.Bomb.BlastRadius : 0f;
        var view = _poolManager.Get(PoolKey, _prefab, parent);
        var body = GetBodySprite(data);
        view.Initialize(body.sprite, body.warningSprite, body.hasArt, _dashLineSprite, _blastAreaSprite, dashLength, blastRadius, _runRules.UnitScale);
        view.BodyRenderer.transform.localScale = Vector3.one * data.ViewScale;
        view.BodyRenderer.color = ColorUtility.TryParseHtmlString(data.Tint, out var tint) ? tint : Color.white;
        view.InitializeEffects(_effectSpriteCache);
        if (data.Behavior == MonsterBehavior.Charge)
        {
            view.InitializeDash(data.Charge.DashHitRadius, data.Charge.WindupSeconds, _spriteAtlasService.H1?.Material);
        }
        if (body.hasArt)
        {
            if (!_directionDict.TryGetValue(data.Id, out var directions))
            {
                var warningKey = data.Behavior == MonsterBehavior.Charge ? data.Sprite + SpriteAtlasService.TelegraphSuffix
                    : data.Behavior == MonsterBehavior.Bomb ? data.Sprite + SpriteAtlasService.InflateSuffix : null;
                directions = (_spriteAtlasService.GetDirections(data.Sprite, true), warningKey == null ? new Sprite[5]
                    : _spriteAtlasService.GetDirections(warningKey, true));
                _directionDict.Add(data.Id, directions);
            }
            view.InitializeDirections(directions.body, directions.warning);
        }
        var dq = _spriteAtlasService.DQ.Get(data.Sprite);
        var forest = _spriteAtlasService.Forest;
        var skin = forest?.Monster(data.Id, monster.Id);
        if (dq != null)
        {
            view.InitializeDQ(dq);
            if (skin != null)
            {
                view.InitializeH1(skin, forest.EnemyLighting, forest.EnemyMotion(skin));
            }
            else if (data.Sprite == "slime" && _spriteAtlasService.H1 is H1SpriteLibrary h1)
            {
                view.InitializeH1(h1.Slime, h1.Material);
            }
            view.ApplyDQAnimation(0, false);
        }
        view.InitializeShadow(_spriteAtlasService.Get("shadow"),
            skin != null ? skin.rect.width * .84f :
            view.BodyRenderer.sprite == _spriteAtlasService.H1?.Slime ? 195 : _spriteAtlasService.GetVisibleWidth(body.sprite));
        _monsterViewRegistry.Register(monster.Id, view);
        return view;
    }

    public MonsterView Detach(int monsterId)
    {
        if (!_monsterViewRegistry.TryGet(monsterId, out var view))
        {
            return null;
        }
        _monsterViewRegistry.Unregister(monsterId);
        return view;
    }

    public void ReleaseDetached(MonsterView view) => _poolManager.Release(PoolKey, view);

    public void Release(int monsterId)
    {
        if (!_monsterViewRegistry.TryGet(monsterId, out var view))
        {
            GameLogger.LogWarning($"[MonsterViewFactory] No view for monster {monsterId}");
            return;
        }

        _monsterViewRegistry.Unregister(monsterId);
        _poolManager.Release(PoolKey, view);
    }

    // 발(피벗)에서 몸 그림 윗변까지 높이(월드 유닛). 촘촘한 메시 꼭짓점의 가장 높은 y = 불투명 픽셀 윗줄(+ 메시 여유)
    public float GetHeadHeight(MonsterData data, int instanceId = 0)
    {
        var sprite = _spriteAtlasService.Forest?.Monster(data.Id, instanceId);
        if (sprite != null)
        {
            return sprite.bounds.max.y * data.ViewScale;
        }
        if (_headHeightDict.TryGetValue(data.Id, out var height))
        {
            return height;
        }

        height = 0f;
        foreach (var vertex in GetBodySprite(data).sprite.vertices)
        {
            height = Mathf.Max(height, vertex.y);
        }

        height *= data.ViewScale;
        _headHeightDict.Add(data.Id, height);
        return height;
    }

    // 그림: 키 이름 그대로(배율 1). 마름모: 지름 = 반지름 × 2(바닥 단위) × unitScale × PPU(F1 임시 적과 같은 식)
    private (Sprite sprite, Sprite warningSprite, bool hasArt) GetBodySprite(MonsterData data)
    {
        if (_bodySpriteDict.TryGetValue(data.Id, out var body))
        {
            return body;
        }

        var art = string.IsNullOrEmpty(data.Sprite) ? null : _spriteAtlasService.Get(data.Sprite);
        if (art != null)
        {
            body = (art, GetWarningSprite(data), true);
        }
        else
        {
            var pixels = Mathf.Max(1, Mathf.RoundToInt(data.Radius * 2f * _runRules.UnitScale * Const.PixelsPerUnit));
            body = (_placeholderSpriteFactory.CreateDiamond(pixels, pixels, _placeholderSpriteFactory.ParseColor(data.Color), FootPivot),
                null, false);
        }

        _bodySpriteDict.Add(data.Id, body);
        return body;
    }

    private Sprite GetWarningSprite(MonsterData data)
    {
        switch (data.Behavior)
        {
            case MonsterBehavior.Charge:
                return _spriteAtlasService.Get(data.Sprite + SpriteAtlasService.TelegraphSuffix);
            case MonsterBehavior.Bomb:
                return _spriteAtlasService.Get(data.Sprite + SpriteAtlasService.InflateSuffix);
            default:
                return null;
        }
    }
}
