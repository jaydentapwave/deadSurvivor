using System;
using System.Collections.Generic;
using UnityEngine;

// 1-1의 그림만 교체한다. 바닥 좌표와 전투 시계는 기존 모델 소유다.
public sealed class H1SpriteLibrary : IDisposable
{
    private const string Folder = "Art/H1/";
    private readonly Dictionary<string, H1MemberClips> _members = new();
    private readonly List<Sprite> _owned = new();
    public Material Material { get; }
    public Material Shadow { get; }
    public SeolhwaMotionLibrary Seolhwa => _members["bruno"].Motions;
    private readonly Dictionary<string, Sprite> _windroad = new();
    private readonly Dictionary<string, Sprite[]> _windroadClips = new();
    private const string ForestMotion = "Art/ForestMotion/";
    private ForestPropCatalog _propCatalog;
    private readonly Dictionary<string, ForestPropLayer[]> _forestProps = new();

    [Serializable]
    private sealed class ForestPropCatalog
    {
        public ForestPropLayer[] layers = Array.Empty<ForestPropLayer>();
    }

    [Serializable]
    internal sealed class ForestPropLayer
    {
        public string plate, key;
        public int x, y, columns, rows, seconds;
        [NonSerialized] public Sprite[] Frames;

        public Sprite Sample(float time)
        {
            float phase = Mathf.Repeat(time, seconds) / seconds;
            return Frames[Mathf.Min(Frames.Length - 1, (int)(phase * Frames.Length))];
        }
    }

    // 한 구역에 처음 진입할 때만 그 구역의 소품을 자른다. 수명은 대원 시트와 같다.
    internal ForestPropLayer[] ForestProps(string plate)
    {
        if (_forestProps.TryGetValue(plate, out var layers)) return layers;
        _propCatalog ??= _resources.LoadJson<ForestPropCatalog>(ForestMotion + "props");
        layers = Array.FindAll(_propCatalog.layers, item => item.plate == plate);
        foreach (var layer in layers)
        {
            var name = "prop_" + layer.key;
            var sheet = _resources.Load<Texture2D>(ForestMotion + name);
            int w = sheet.width / layer.columns, h = sheet.height / layer.rows;
            layer.Frames = new Sprite[layer.columns * layer.rows];
            for (int i = 0; i < layer.Frames.Length; i++)
            {
                var rect = new Rect(i % layer.columns * w, sheet.height - (i / layer.columns + 1) * h, w, h);
                // 좌상단 피벗. 시트 1픽셀이 원본 배경 2픽셀에 대응한다.
                layer.Frames[i] = Slice(sheet, rect, Vector2.up, .5f, name);
            }
        }
        _forestProps.Add(plate, layers);
        return layers;
    }

    public Sprite WindroadSprite(string key)
    {
        if (_windroad.TryGetValue(key, out var sprite)) return sprite;
        var texture = _resources.Load<Texture2D>(Folder + "Windroad/" + key);
        sprite = Slice(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f, 1, key);
        _windroad.Add(key, sprite);
        return sprite;
    }

    public Sprite[] WindroadClip(string key)
    {
        if (_windroadClips.TryGetValue(key, out var frames)) return frames;
        frames = new Sprite[256];
        for (int sheet = 0; sheet < 8; sheet++)
        {
            var texture = _resources.Load<Texture2D>(Folder + "Windroad/" + key + "-" + sheet);
            int w = texture.width / 8, h = texture.height / 4;
            for (int i = 0; i < 32; i++)
            {
                var cell = new Rect(i % 8 * w, (3 - i / 8) * h, w, h);
                frames[sheet * 32 + i] = Slice(texture, cell, Vector2.one * .5f, 1, key);
            }
        }
        _windroadClips.Add(key, frames);
        return frames;
    }
    private readonly ResourceService _resources;
    private Sprite _caravan;

    public Sprite Caravan
    {
        get
        {
            if (_caravan == null)
            {
                var texture = _resources.Load<Texture2D>(Folder + "Caravan");
                _caravan = Slice(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f, 100, "caravan");
            }
            return _caravan;
        }
    }
    public Sprite Slime { get; }

    public H1SpriteLibrary(ResourceService resources)
    {
        _resources = resources;
        Material = resources.Load<Material>(Folder + "H1Sprite");
        Shadow = resources.Load<Material>(Folder + "H1Shadow");
        var slime = resources.Load<Texture2D>(Folder + "slime");
        Slime = Slice(slime, new Rect(0, 0, slime.width, slime.height), new Vector2(.5f, .04f), 210, "slime");

        foreach (var id in new[] { "bruno", "lena", "mira", "bolt" })
        {
            var motions = new SeolhwaMotionLibrary(resources, id);
            var data = resources.LoadJson<H1MemberClips.Data>(Folder + id);
            var sheet = resources.Load<Texture2D>(Folder + id);
            var frames = new Sprite[data.count];
            // 544×352 원본을 절반으로 포장. 왼쪽 위 기준 발 (220,327)은 모든 동작에서 같다.
            var pivot = new Vector2(220f / 544, 25f / 352);
            for (var j = 0; j < frames.Length; j++)
            {
                var cell = new Rect(j % 6 * 272, sheet.height - (1 + j / 6) * 176, 272, 176);
                frames[j] = Slice(sheet, cell, pivot, 88, id + "_" + j);
            }
            // 네 시트의 스프라이트는 함께 생성·해제한다. 다른 대원의 무기도 원본 그림을 공유한다.
            foreach (var existing in _members.Values)
            {
                existing.Motions.ShareWeaponsWith(motions);
            }
            _members.Add(id, new H1MemberClips(data, frames, motions));
        }
    }

    public H1MemberClips Get(string id) => _members.TryGetValue(id, out var clips) ? clips : null;

    private Sprite Slice(Texture2D sheet, Rect cell, Vector2 pivot, float ppu, string suffix)
    {
        var sprite = Sprite.Create(sheet, cell, pivot, ppu, 0, SpriteMeshType.FullRect);
        sprite.name = "h1_" + suffix;
        _owned.Add(sprite);
        return sprite;
    }

    public void Dispose()
    {
        foreach (var clips in _members.Values)
        {
            clips.Motions.Dispose();
        }
        _members.Clear();
        foreach (var sprite in _owned)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(sprite);
            else UnityEngine.Object.DestroyImmediate(sprite);
        }
        _owned.Clear();
        _forestProps.Clear();
        _propCatalog = null;
    }
}

public sealed class H1MemberClips
{
    [Serializable]
    public class Data
    {
        public int fps, hit, count;
        public int[] idle, walk, attack;
    }

    private readonly Data _data;
    private readonly Sprite[] _frames;
    public SeolhwaMotionLibrary Motions { get; }
    public Sprite Portrait => Motions.Portrait;
    public Sprite Rest => _frames[_data.idle[0]];
    public Sprite Impact => _frames[_data.attack[_data.hit]];

    public H1MemberClips(Data data, Sprite[] frames, SeolhwaMotionLibrary motions)
    {
        _data = data;
        _frames = frames;
        Motions = motions;
    }

    public Sprite Sample(bool moving, float clock, MemberAttackMotion attack)
    {
        if (!attack.IsPlaying)
        {
            var loop = moving ? _data.walk : _data.idle;
            return _frames[loop[Mathf.FloorToInt(clock * _data.fps) % loop.Length]];
        }

        // 준비·회복을 따로 맞춘다. 배속이나 짧은 공격 주기에서도 타격 전에는 타격 그림이 나오지 않는다.
        var start = attack.HasHit ? _data.hit : 0;
        var end = attack.HasHit ? _data.attack.Length : _data.hit;
        var fraction = attack.HasHit
            ? Mathf.InverseLerp(attack.HitSeconds, attack.Duration, attack.Elapsed)
            : Mathf.InverseLerp(0, attack.HitSeconds, attack.Elapsed);
        int frame = Mathf.Min(end - 1, start + Mathf.FloorToInt(fraction * (end - start)));
        return _frames[_data.attack[frame]];
    }
}
