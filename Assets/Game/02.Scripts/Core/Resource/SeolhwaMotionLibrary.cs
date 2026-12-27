using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// 1-1 대원의 설화 방식 분리 모션. 전투 데이터의 id, 직업, 타격 시계에는 관여하지 않는다.
public sealed class SeolhwaMotionLibrary : IDisposable
{
    private readonly string _prefix;
    private readonly bool _hasBowPose;
    private const float Ppu = 88f;
    private const int PoseCount = 36;
    private readonly List<Object> _ownedList = new();
    private readonly Dictionary<string, Sprite> _weapons = new();
    private readonly MemberMotionSet _standard;
    private readonly MemberMotionSet _alternate;
    public Sprite Portrait { get; }
    public Sprite DownedBody { get; }

    [Serializable]
    private struct Anchor
    {
        public float x, y, angle;
    }

    [Serializable]
    private sealed class Sheet
    {
        public Anchor[] frames;
    }

    private static string Folder(string id) => id == "bruno" ? "Art/Seolhwa/" : "Art/Companions/" + id + "/";

    // 원정 준비에서는 전투용 동작과 무기 시트를 읽지 않는다.
    public static Texture2D LoadPortrait(ResourceService resources, string id) =>
        resources.Load<Texture2D>(Folder(id) + "portrait");

    public SeolhwaMotionLibrary(ResourceService resources, string id = "bruno")
    {
        _hasBowPose = id == "lena";
        var names = id switch
        {
            "bruno" => new[] { "spear", "sword", "axe", "greatsword", "mace" },
            "lena" => new[] { "shortbow", "longbow", "crossbow", "repeater", "throwingknife" },
            "mira" => new[] { "firestaff", "meteorstaff", "wand", "starorb", "stormtome" },
            "bolt" => new[] { "relic", "lighthammer", "censer", "chalice", "harp" },
            _ => throw new ArgumentException("Unknown 1-1 character", nameof(id))
        };
        _prefix = id == "bruno" ? "seolhwa_" : "h1_" + id + "_";
        var folder = Folder(id);
        var data = resources.LoadJson<Sheet>(folder + "poses");
        var body = resources.Load<Texture2D>(folder + "body");
        var hands = resources.Load<Texture2D>(folder + "hands");
        var gear = resources.Load<Texture2D>(folder + "gear");
        var face = LoadPortrait(resources, id);
        var count = id is "bruno" or "lena" ? PoseCount * 2 : PoseCount;
        var rows = (count + 7) / 8;
        if (data.frames.Length != count || body.width != 2048 || body.height != rows * 176
            || hands.width != 1536 || hands.height != rows * 144 || gear.width != 640 || gear.height != 192)
        {
            throw new InvalidOperationException($"Motion sheet dimensions do not match anchors for {id}.");
        }
        Portrait = Slice(face, new Rect(0, 0, face.width, face.height), Vector2.one * .5f, "face");
        for (var i = 0; i < names.Length; i++)
        {
            var cell = new Rect(i * 128, 0, 128, 192);
            _weapons.Add(names[i], Slice(gear, cell, new Vector2(.5f, 58f / 192), names[i]));
        }

        // 설화의 원본은 창이 먼저다. 레나는 활을 들 때만 시위와 화살이 보인다.
        var first = Build(0, body, hands, data.frames, _weapons[names[0]]);
        if (id == "bruno")
        {
            _standard = Build(PoseCount, body, hands, data.frames, _weapons["sword"]);
            _alternate = first;
        }
        else
        {
            // 손과 소매를 포함하고 무기와 시위를 뺀 쓰러짐 전용 자세다.
            var down = resources.Load<Texture2D>(folder + "down");
            DownedBody = Slice(down, new Rect(0, 0, 256, 176), new Vector2(100f / 256, 20f / 176), "down");
            _standard = first;
            if (id == "lena")
            {
                _alternate = Build(PoseCount, body, hands, data.frames, _weapons["crossbow"]);
            }
        }
    }

    internal void ShareWeaponsWith(SeolhwaMotionLibrary other)
    {
        foreach (var pair in other._weapons) _weapons.TryAdd(pair.Key, pair.Value);
        foreach (var pair in _weapons) other._weapons.TryAdd(pair.Key, pair.Value);
    }

    public MemberMotionSet Motions(string primary)
    {
        if (_alternate == null || primary == null) return _standard;
        bool useAlternate = _hasBowPose
            ? primary is not ("shortbow" or "longbow")
            : primary == "spear";
        return useAlternate ? _alternate : _standard;
    }

    public Sprite Weapon(string id) => id != null && _weapons.TryGetValue(id, out var sprite) ? sprite : null;

    private Sprite Slice(Texture2D texture, Rect rect, Vector2 pivot, string suffix)
    {
        var sprite = Sprite.Create(texture, rect, pivot, Ppu, 0, SpriteMeshType.FullRect);
        sprite.name = _prefix + suffix;
        _ownedList.Add(sprite);
        return sprite;
    }

    private MemberMotionSet Build(int first, Texture2D body, Texture2D hands, Anchor[] data, Sprite weapon)
    {
        var set = ScriptableObject.CreateInstance<MemberMotionSet>();
        _ownedList.Add(set);
        set.DefaultWeapon = weapon;
        set.Idle = MakeClip(first, 8, 4);
        set.Walk = MakeClip(first + 8, 12, 20);
        set.Attack = MakeClip(first + 20, 16, 20);
        set.ImpactIndex = 8;
        return set;

        MemberMotionSet.Clip MakeClip(int start, int count, int fps)
        {
            var poses = new MemberMotionSet.Pose[count];
            for (var i = 0; i < count; i++)
            {
                var frame = start + i;
                var x = frame % 8;
                var y = body.height / 176 - 1 - frame / 8;
                var key = data[frame];
                poses[i] = new MemberMotionSet.Pose
                {
                    Body = Slice(body, new Rect(x * 256, y * 176, 256, 176),
                        new Vector2(100f / 256, 20f / 176), "body_" + frame),
                    Foreground = Slice(hands, new Rect(x * 192, y * 144, 192, 144),
                        new Vector2(68f / 192, 8f / 144), "hands_" + frame),
                    InFront = true,
                    GripPixels = new Vector2(key.x, key.y),
                    Angle = key.angle
                };
            }
            return new MemberMotionSet.Clip { Fps = fps, Frames = poses };
        }
    }

    public void Dispose()
    {
        foreach (var item in _ownedList)
        {
            if (Application.isPlaying)
            {
                Object.Destroy(item);
            }
            else
            {
                Object.DestroyImmediate(item);
            }
        }
        _ownedList.Clear();
    }
}
