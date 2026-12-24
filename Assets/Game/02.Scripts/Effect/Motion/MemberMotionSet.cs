using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/Member Motion Set")]
public sealed class MemberMotionSet : ScriptableObject
{
    [Serializable]
    public sealed class Pose
    {
        public Sprite Body;
        [Min(1)] public int Ticks = 1;
        [Tooltip("몸 피벗에서 손까지의 픽셀 거리. 오른쪽과 위가 양수입니다.")]
        public Vector2 GripPixels;
        [Tooltip("위로 선 장비 기준 Z 회전각입니다. 시계 방향은 음수입니다.")]
        public float Angle;
        public bool InFront;
        public bool HideWeapon;
        [Tooltip("손가락처럼 장비 위를 덮는 선택 그림입니다. 몸과 같은 피벗을 사용하세요.")]
        public Sprite Foreground;
    }

    [Serializable]
    public sealed class Clip
    {
        [Min(1)] public int Fps = 20;
        public Pose[] Frames = Array.Empty<Pose>();

        public bool IsReady
        {
            get
            {
                if (Fps < 1 || Frames == null || Frames.Length == 0)
                {
                    return false;
                }
                foreach (var pose in Frames)
                {
                    if (pose == null || pose.Body == null || pose.Ticks < 1)
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        private int CountTicks(int start, int end)
        {
            var ticks = 0;
            for (var i = start; i < end; i++)
            {
                ticks += Frames[i].Ticks;
            }
            return ticks;
        }

        private Pose AtTick(int start, int end, int tick)
        {
            for (var i = start; i < end; i++)
            {
                tick -= Frames[i].Ticks;
                if (tick < 0)
                {
                    return Frames[i];
                }
            }
            return Frames[end - 1];
        }

        public Pose Loop(float seconds)
        {
            var tick = Mathf.FloorToInt(Mathf.Max(0, seconds) * Fps + 1e-5f);
            return AtTick(0, Frames.Length, tick % CountTicks(0, Frames.Length));
        }

        public Pose Segment(int start, int end, float fraction)
        {
            var tick = Mathf.FloorToInt(Mathf.Clamp01(fraction) * CountTicks(start, end));
            return AtTick(start, end, tick);
        }
    }

    public Sprite DefaultWeapon;
    public Clip Idle = new();
    public Clip Walk = new();
    public Clip Attack = new();
    [Tooltip("0부터 세는 타격 프레임 번호입니다. 전투 판정 시각은 기존 전투 모델이 정합니다.")]
    [Min(0)] public int ImpactIndex;

    public bool IsReady => Idle.IsReady && Walk.IsReady && Attack.IsReady
        && ImpactIndex >= 0 && ImpactIndex < Attack.Frames.Length;
    public Pose Impact => Attack.Frames[ImpactIndex];

    public Pose Sample(bool moving, float clock, MemberAttackMotion attack)
    {
        if (!attack.IsPlaying)
        {
            return (moving ? Walk : Idle).Loop(clock);
        }
        if (attack.HasHit)
        {
            return Attack.Segment(ImpactIndex, Attack.Frames.Length,
                Mathf.InverseLerp(attack.HitSeconds, attack.Duration, attack.Elapsed));
        }
        return ImpactIndex == 0 ? Impact : Attack.Segment(0, ImpactIndex,
            Mathf.InverseLerp(0, attack.HitSeconds, attack.Elapsed));
    }
}
