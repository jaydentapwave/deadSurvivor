using UnityEngine;

// 제작용 프리팹 전용. 실제 대원은 MemberView가 전투 시계로 구동한다.
public sealed class MemberMotionPreview : MonoBehaviour
{
    public enum Action { Idle, Walk, Attack }
    public MemberMotionSet Motions;
    public MemberMotionLayers Layers;
    public Action State;
    public bool Mirrored;
    public bool Paused;
    [Min(0)] public int Frame;
    private Action _previous;
    private float _clock;

    private void Update()
    {
        if (_previous != State)
        {
            _previous = State;
            _clock = 0;
        }
        var clip = State == Action.Idle ? Motions.Idle : State == Action.Walk ? Motions.Walk : Motions.Attack;
        if (!clip.IsReady)
        {
            Layers.gameObject.SetActive(false);
            return;
        }
        Layers.gameObject.SetActive(true);
        var pose = Paused ? clip.Frames[Mathf.Clamp(Frame, 0, clip.Frames.Length - 1)] : clip.Loop(_clock);
        Layers.Show(pose, Mirrored);
        if (!Paused)
        {
            _clock += Time.deltaTime;
        }
    }
}
