using System;
using UnityEngine;
using Object = UnityEngine.Object;

// Shared by all views of an appearance. The owner releases runtime sprites on zone exit.
public abstract class ForestMotionSheet : IDisposable
{
    public const int Columns = 8;
    private readonly Sprite[] _frames;

    protected ForestMotionSheet(Texture2D sheet, string name, int width, int height, int rows, int count)
    {
        if (sheet == null || sheet.width != width * Columns || sheet.height != height * rows)
        {
            throw new ArgumentException($"Invalid forest motion sheet: {name}");
        }
        _frames = new Sprite[count];
        for (int i = 0; i < count; i++)
        {
            var cell = new Rect(i % Columns * width, (rows - 1 - i / Columns) * height, width, height);
            var pivot = new Vector2(.5f, 6f / height);
            var frame = Sprite.Create(sheet, cell, pivot, Const.PixelsPerUnit, 0, SpriteMeshType.FullRect);
            frame.name = $"{name}_{i:00}";
            _frames[i] = frame;
        }
    }

    public Sprite this[int index] => _frames[index];

    public void Dispose()
    {
        foreach (var sprite in _frames)
        {
            if (Application.isPlaying)
            {
                Object.Destroy(sprite);
            }
            else
            {
                Object.DestroyImmediate(sprite);
            }
        }
    }
}

// Index ranges and durations match forest-rig-1228/motion.cjs. Retiming the two
// halves separately keeps the actual damage event authoritative at any speed.
public sealed class ForestMemberMotion : ForestMotionSheet
{
    public const int Width = 96;
    public const int Height = 88;
    public const int Rows = 7;
    public const int Impact = 25;
    public const int Down = 38;
    public const int Rise = 46;
    public const float WalkPeriod = .48f;
    public const float ReactionSeconds = .18f;
    public const float RiseSeconds = .28f;
    private readonly float _stagger;

    private static readonly int[] IdleEnds = { 250, 500, 740, 980, 1220, 1460, 1550, 2000 };
    private static readonly int[] WindupEnds = { 50, 105, 150, 182, 215 };
    private static readonly int[] StrikeEnds = { 76, 127, 179, 235, 290, 335, 385 };
    private static readonly int[] HitEnds = { 22, 49, 81, 115, 150, 180 };
    private static readonly int[] FallEnds = { 45, 90, 140, 190, 245, 305, 370, 460 };
    private static readonly int[] RiseEnds = { 45, 85, 125, 160, 195, 225, 255, 280 };

    public ForestMemberMotion(Texture2D sheet, string name, float stagger)
        : base(sheet, name, Width, Height, Rows, 54)
    {
        _stagger = stagger;
    }

    private static int Frame(int first, int[] ends, float progress)
    {
        float ms = progress * ends[ends.Length - 1];
        int i = 0;
        while (i < ends.Length - 1 && ms >= ends[i]) i++;
        return first + i;
    }

    public int Sample(bool down, float fall, float rise, float reaction, bool moving, float walk,
        float idle, MemberAttackMotion attack)
    {
        if (down) return Frame(Down, FallEnds, fall);
        if (attack.IsPlaying)
        {
            return attack.HasHit
                ? Frame(Impact, StrikeEnds, Mathf.InverseLerp(attack.HitSeconds, attack.Duration, attack.Elapsed))
                : Frame(20, WindupEnds, Mathf.InverseLerp(0, attack.HitSeconds, attack.Elapsed));
        }
        if (rise > 0) return Frame(Rise, RiseEnds, 1 - rise / RiseSeconds);
        if (reaction > 0) return Frame(32, HitEnds, 1 - reaction / ReactionSeconds);
        if (moving) return 8 + Mathf.FloorToInt(Mathf.Repeat(walk / WalkPeriod, 1) * 12) % 12;
        return IdleFrame(idle);
    }

    public int IdleFrame(float idle)
    {
        return Frame(0, IdleEnds, Mathf.Repeat(idle + _stagger, 2) / 2);
    }
}

public sealed class ForestEnemyMotion : ForestMotionSheet
{
    public const int Rows = 4;
    private readonly float _strideSeconds;

    public ForestEnemyMotion(Texture2D texture, string name)
        : base(texture, name, 128, 80, Rows, 32)
    {
        _strideSeconds = name switch
        {
            "fp_pangolin" => .72f,
            "fp_toad" => .64f,
            "fp_rail" => .36f,
            "fp_ant" => .32f,
            _ => .48f
        };
    }

    private static int Phase(float ratio, int count) => Mathf.Clamp((int)(ratio * count), 0, count - 1);

    public int Sample(MonsterPhase phase, float clock, float windup, bool moving, float walk,
        float shotTime, float impact, float duration, float hitRemaining, float fall)
    {
        if (fall >= 0) return 24 + Phase(fall, 8);
        if (duration > 0)
        {
            return shotTime < impact
                ? 12 + Phase(Mathf.InverseLerp(0, impact, shotTime), 3)
                : 15 + Phase(Mathf.InverseLerp(impact, duration, shotTime), 5);
        }
        if (phase == MonsterPhase.Windup) return 12 + Phase(clock / Mathf.Max(.001f, windup), 3);
        if (phase == MonsterPhase.Dash) return 15 + Phase(Mathf.Repeat(clock * 7, 1), 2);
        if (phase == MonsterPhase.Fuse) return 12 + Phase(Mathf.Repeat(clock * 4, 1), 3);
        if (hitRemaining > 0) return 20 + Phase(1 - hitRemaining / ForestMemberMotion.ReactionSeconds, 4);
        if (moving) return 4 + Phase(Mathf.Repeat(walk / _strideSeconds, 1), 8);
        return Phase(Mathf.Repeat(clock / 1.2f, 1), 4);
    }
}
