using UnityEngine;

// 전신·손·전경은 원본의 같은 자세를 쓴다. 각도는 발 피벗을 기준으로 한 전신과 손잡이에만 더한다.
public readonly struct SkillAttackGesture
{
    private readonly float _chamber;
    private readonly float _release;
    private readonly float _hold;
    private readonly Vector2 _wind;
    private readonly Vector2 _strike;
    private readonly Vector2 _follow;
    private readonly Vector2 _steps;
    public const float ImpactHoldSeconds = .05f;
    public Vector2 ImpactStep => new(_steps.y, 0f);
    private Vector2 WindStep => new(_steps.x, -.09f);

    private SkillAttackGesture(float chamber, float release, float hold, Vector2 wind, Vector2 strike, Vector2 follow, Vector2 steps)
    {
        _chamber = chamber;
        _release = release;
        _hold = hold;
        var emphasis = new Vector2(1.65f, 1.18f);
        _wind = Vector2.Scale(wind, emphasis);
        _strike = Vector2.Scale(strike, emphasis);
        _follow = Vector2.Scale(follow, emphasis);
        _steps = steps;
    }

    public static SkillAttackGesture For(string itemId) => itemId switch
    {
        // 검은 어깨 뒤로 넘어갔다가 전방을 크게 가르고 아래로 빠진다.
        "sword" => new(.40f, .76f, .15f, new(6f, 50f), new(-8f, -11f), new(-5f, -21f), new(-0.28f, 0.55f)),
        "axe" => new(.46f, .70f, .06f, new(8f, 62f), new(-11f, -28f), new(-7f, -64f), new(-0.34f, 0.44f)),
        "greatsword" => new(.39f, .86f, .25f, new(3f, 17f), new(-12f, -52f), new(-6f, -22f), new(-0.3f, 0.48f)),
        "spear" => new(.38f, .83f, .30f, new(9f, 0f), new(-10f, 0f), new(-3f, 0f), new(-0.38f, 0.72f)),
        "mace" => new(.42f, .79f, .28f, new(7f, 34f), new(-13f, -64f), new(-6f, -28f), new(-0.24f, 0.42f)),
        // 시위·화살이 손 그림에 있다. 활의 각도는 손과 함께 유지한다.
        "shortbow" => new(.77f, .92f, .18f, new(10f, 0f), new(4f, 0f), new(9f, 0f), new(0.18f, -0.33f)),
        "longbow" => new(.82f, .94f, .30f, new(4f, 0f), new(1f, 0f), new(7f, 0f), new(0.2f, -0.4f)),
        "crossbow" => new(.50f, .88f, .08f, new(-4f, 7f), new(8f, 6f), new(4f, 11f), new(0.24f, -0.43f)),
        "repeater" => new(.64f, .78f, .09f, new(-5f, 2f), new(6f, 11f), new(-1f, -5f), new(0.18f, -0.36f)),
        "throwingknife" => new(.37f, .87f, .12f, new(5f, 44f), new(-7f, -39f), new(-4f, -59f), new(-0.24f, 0.49f)),
        "firestaff" => new(.42f, .84f, .24f, new(7f, 28f), new(-9f, -12f), new(-4f, -16f), new(-0.28f, 0.48f)),
        "wand" => new(.47f, .91f, .07f, new(2f, 32f), new(-3f, -30f), new(3f, -9f), new(-0.16f, 0.3f)),
        "meteorstaff" => new(.38f, .81f, .29f, new(7f, 9f), new(-9f, -40f), new(-7f, -23f), new(-0.33f, 0.5f)),
        "starorb" => new(.55f, .72f, .35f, new(-2f, 10f), new(5f, 33f), new(4f, 49f), new(-0.22f, 0.27f)),
        "stormtome" => new(.49f, .78f, .24f, new(6f, -16f), new(-6f, 32f), new(2f, 13f), new(-0.25f, 0.38f)),
        "relic" => new(.40f, .66f, .32f, new(-4f, 19f), new(2f, 25f), new(4f, 15f), new(-0.21f, 0.31f)),
        "censer" => new(.46f, .66f, .12f, new(6f, 46f), new(-5f, -38f), new(-2f, -54f), new(-0.29f, 0.36f)),
        "chalice" => new(.39f, .72f, .37f, new(2f, 14f), new(4f, 51f), new(1f, 43f), new(-0.2f, 0.25f)),
        "harp" => new(.59f, .83f, .18f, new(3f, -8f), new(-2f, 18f), new(3f, 4f), new(-0.17f, 0.26f)),
        "lighthammer" => new(.38f, .82f, .25f, new(6f, 31f), new(-8f, -42f), new(-3f, -20f), new(-0.24f, 0.46f)),
        _ => default
    };

    public MemberMotionSet.Pose StrikeTrailPose(MemberMotionSet set, float snap, out Vector2 angles, out Vector2 step)
    {
        angles = Vector2.Lerp(_wind, _strike, snap);
        step = Vector2.Lerp(WindStep, ImpactStep, snap);
        return set.ImpactIndex == 0 ? set.Impact : set.Attack.Segment(0, set.ImpactIndex, Mathf.Lerp(_chamber, 1f, snap));
    }

    public bool Enabled => _hold > 0f;
    public Vector2 ImpactAngles => _strike;

    public MemberMotionSet.Pose Sample(MemberMotionSet set, MemberAttackMotion attack, out Vector2 angles)
        => Sample(set, attack, out angles, out _);

    public MemberMotionSet.Pose Sample(MemberMotionSet set, MemberAttackMotion attack, out Vector2 angles, out Vector2 step)
    {
        if (attack.HasHit)
        {
            var t = Mathf.InverseLerp(attack.HitSeconds, attack.Duration, attack.Elapsed);
            var hold = Mathf.Max(_hold, Mathf.InverseLerp(attack.HitSeconds, attack.Duration, attack.HitSeconds + ImpactHoldSeconds));
            var release = Mathf.InverseLerp(hold, 1f, t);
            step = ImpactStep * (1f - Mathf.SmoothStep(0f, 1f, release));
            angles = release < .30f
                ? Vector2.Lerp(_strike, _follow, release / .30f)
                : Vector2.Lerp(_follow, Vector2.zero, (release - .30f) / .70f);
            return set.Attack.Segment(set.ImpactIndex, set.Attack.Frames.Length, release);
        }

        var start = Mathf.InverseLerp(0f, attack.HitSeconds, attack.SkillJoinedAt);
        var progress = Mathf.InverseLerp(attack.SkillJoinedAt, attack.HitSeconds, attack.Elapsed);
        float frame;
        if (attack.SkillJoinedAt > 0f && (start >= _chamber || attack.HitSeconds - attack.SkillJoinedAt < .08f))
        {
            // 이미 내밀고 있는 팔을 뒤로 되감지 않고 원래 판정까지 곧바로 잇는다.
            frame = Mathf.Lerp(start, 1f, progress);
            angles = Vector2.Lerp(Vector2.zero, _strike, progress);
            step = ImpactStep * progress;
        }
        else
        {
            var lift = Mathf.SmoothStep(0f, 1f, progress / .43f);
            var snap = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_release, 1f, progress));
            frame = Mathf.Lerp(Mathf.Lerp(start, _chamber, lift), 1f, snap);
            angles = Vector2.Lerp(_wind * lift, _strike, snap);
            step = Vector2.Lerp(WindStep * lift, ImpactStep, snap);
        }
        return set.ImpactIndex == 0 ? set.Impact : set.Attack.Segment(0, set.ImpactIndex, frame);
    }
}
