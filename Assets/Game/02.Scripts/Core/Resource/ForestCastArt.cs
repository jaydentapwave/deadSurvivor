using System.Collections.Generic;
using UnityEngine;

// Visual slots only. The combat IDs, save keys and authored encounter tables stay intact.
public sealed class ForestCastArt : System.IDisposable
{
    private readonly Dictionary<string, Sprite> _portraits = new();
    private readonly Dictionary<string, Sprite> _members = new();
    private readonly Dictionary<string, Sprite> _foes = new();
    private readonly Sprite _mantis;
    private readonly ResourceService _resources;
    private readonly Dictionary<Sprite, ForestEnemyMotion> _enemyMotions = new();
    public Material EnemyLighting { get; }
    private readonly Dictionary<string, ForestMemberMotion> _motions = new();
    public Material MemberLighting { get; }
    public Material Lighting { get; }
    public Sprite Road { get; }

    // 출정 화면에서는 전투용 모션과 머티리얼을 불러오지 않고 같은 대원 원화만 쓴다.
    public static Sprite PartyArt(ResourceService resources, string id)
    {
        string key = id switch
        {
            "bruno" => "porter",
            "lena" => "guide",
            "mira" => "gatherer",
            "bolt" => "courier",
            _ => null
        };
        return key == null ? null : resources.Load<Sprite>("Art/ForestCast/fp_" + key);
    }

    public ForestCastArt(ResourceService resources, bool useSol = false)
    {
        _resources = resources;
        Sprite Load(string key) => resources.Load<Sprite>("Art/ForestCast/fp_" + key);
        Lighting = new Material(resources.Load<Shader>("Art/ForestCast/ForestActor"));
        MemberLighting = new Material(Lighting);
        MemberLighting.SetFloat("_FrameRows", ForestMemberMotion.Rows);
        EnemyLighting = new Material(Lighting);
        EnemyLighting.SetFloat("_FrameRows", ForestEnemyMotion.Rows);
        EnemyLighting.SetFloat("_BodyHeight", 48);
        Road = Load("road");
        foreach (string id in new[] { "bruno", "lena", "mira", "bolt" })
        {
            _members.Add(id, useSol && id == "bruno" ? Load("sol") : PartyArt(resources, id));
        }
        _foes.Add("slime", Load("marten"));
        _foes.Add("mushroom", Load("toad"));
        _foes.Add("rock", Load("pangolin"));
        _foes.Add("boar", Load("rail"));
        _foes.Add("puffer", Load("ant"));
        _mantis = Load("mantis");
        foreach (var pair in _members)
        {
            var body = pair.Value;
            var key = body.name.Substring("fp_".Length);
            var sheet = resources.Load<Texture2D>("Art/ForestMotion/motion_" + key);
            _motions.Add(pair.Key, new ForestMemberMotion(sheet, body.name, .37f * _motions.Count));
            var rect = body.rect;
            rect.yMin = rect.yMax - rect.width;
            var portrait = Sprite.Create(body.texture, rect, Vector2.one * .5f, body.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            portrait.name = body.name + "_portrait";
            _portraits.Add(pair.Key, portrait);
        }
    }

    // The preview and the battlefield share a plate. The branch shares the
    // rocky_grove data key with z3, but has a different landmark and floor.
    public Sprite RoadForZone(string zone) => RoadForZone(_resources, zone, Road);

    internal static Sprite RoadForZone(ResourceService resources, string zone, Sprite fallback = null)
    {
        string key = zone switch
        {
            "z2" => "brook",
            "z3" => "shrine",
            "z4" => "camp",
            "d1" => "mine",
            _ => null
        };
        if (key == null) return fallback != null ? fallback : resources.Load<Sprite>("Art/ForestCast/fp_road");
        return resources.Load<Sprite>("Art/ForestCast/fp_road_" + key);
    }

    public ForestMemberMotion Motion(string id) => _motions.TryGetValue(id, out var motion) ? motion : null;
    public Sprite Member(string id) => _members.TryGetValue(id, out var body) ? body : null;
    public Sprite Portrait(string id) => _portraits.TryGetValue(id, out var face) ? face : null;

    public Sprite Monster(string id, int instanceId)
    {
        // One contact variant per three spawn IDs, without consuming a simulation random draw.
        if (id == "slime" && instanceId % 3 == 0)
        {
            return _mantis;
        }
        return _foes.TryGetValue(id, out var body) ? body : null;
    }

    public ForestEnemyMotion EnemyMotion(Sprite body)
    {
        if (!_enemyMotions.TryGetValue(body, out var motion))
        {
            var key = body.name.Substring("fp_".Length);
            motion = new ForestEnemyMotion(_resources.Load<Texture2D>("Art/ForestMotion/foe_" + key), body.name);
            _enemyMotions.Add(body, motion);
        }
        return motion;
    }

    public void Dispose()
    {
        foreach (var portrait in _portraits.Values)
        {
            if (Application.isPlaying)
            {
                Object.Destroy(portrait);
            }
            else
            {
                Object.DestroyImmediate(portrait);
            }
        }
        _portraits.Clear();
        foreach (var motion in _motions.Values)
        {
            motion.Dispose();
        }
        _motions.Clear();
        foreach (var motion in _enemyMotions.Values) motion.Dispose();
        _enemyMotions.Clear();
        if (Application.isPlaying)
        {
            Object.Destroy(EnemyLighting);
            Object.Destroy(MemberLighting);
            Object.Destroy(Lighting);
        }
        else
        {
            Object.DestroyImmediate(EnemyLighting);
            Object.DestroyImmediate(MemberLighting);
            Object.DestroyImmediate(Lighting);
        }
    }
}
