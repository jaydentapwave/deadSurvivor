using UnityEngine;

// 컷인 진행은 플레이어가 보는 초 단위다. 반환한 프레임 시간에 기존 전투 배속이 적용된다.
public sealed class SkillCutIn
{
    public const float Duration = .56f;
    private const float SlowSeconds = .24f;
    private const float SlowScale = .32f;
    private const float RepeatDelay = 12f;

    public SkillCue Cast { get; private set; }
    public float Elapsed { get; private set; }
    public float FrameScale { get; private set; } = 1f;
    private float _delay;

    public bool TryBegin(SkillCue cue, float rareMultiplier)
    {
        if (_delay > 0 || cue.Kind != SkillCueKind.Cast || cue.Member == null || !cue.Member.IsAlive ||
            cue.Slot == null || cue.Slot.GradeMultiplier < rareMultiplier || cue.Duration <= cue.Age)
        {
            return false;
        }

        Cast = cue;
        Elapsed = 0f;
        _delay = RepeatDelay;
        return true;
    }

    public float Advance(float seconds, bool preparing)
    {
        FrameScale = 1f;
        _delay = Mathf.Max(0f, _delay - seconds);
        if (Cast == null || seconds <= 0f)
        {
            return seconds;
        }

        if (!Cast.Member.IsAlive)
        {
            Cast = null;
            return seconds;
        }

        float slow = preparing ? Mathf.Clamp(SlowSeconds - Elapsed, 0f, seconds) : 0f;
        float effective = seconds - slow * (1f - SlowScale);
        FrameScale = effective / seconds;
        Elapsed += seconds;
        if (Elapsed >= Duration)
        {
            Cast = null;
        }
        return effective;
    }

    public void Cancel(bool resetDelay)
    {
        Cast = null;
        Elapsed = 0f;
        FrameScale = 1f;
        if (resetDelay)
        {
            _delay = 0f;
        }
    }
}
