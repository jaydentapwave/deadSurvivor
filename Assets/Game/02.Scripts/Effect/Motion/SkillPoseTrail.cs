using UnityEngine;

// 한 대원에 두 겹만 만들고 다음 스킬에서 다시 쓴다. 각 겹의 몸·손·무기는 같은 원본 자세다.
public sealed class SkillPoseTrail
{
    private const float Lifetime = .18f;
    private readonly SpriteRenderer[] _bodies = new SpriteRenderer[2];
    private readonly MemberMotionLayers[] _layers = new MemberMotionLayers[2];
    private float _remaining;

    public SkillPoseTrail(SpriteRenderer source)
    {
        for (int i = 0; i < _bodies.Length; i++)
        {
            var copy = new GameObject("Skill afterimage " + (i + 1)) { layer = source.gameObject.layer };
            copy.transform.SetParent(source.transform.parent, false);
            var body = copy.AddComponent<SpriteRenderer>();
            _bodies[i] = body;
            _layers[i] = MemberMotionLayers.Create(body);
            copy.SetActive(false);
        }
    }

    public void Show(SpriteRenderer source, SpriteRenderer weapon, MemberMotionSet set,
        SkillAttackGesture gesture, bool flipped, Vector3 basePosition)
    {
        var sign = flipped ? -1f : 1f;
        _remaining = Lifetime;
        for (int i = 0; i < _bodies.Length; i++)
        {
            var body = _bodies[i];
            var pose = gesture.StrikeTrailPose(set, i == 0 ? .05f : .52f, out var angles, out var step);
            body.sortingLayerID = source.sortingLayerID;
            body.sortingOrder = source.sortingOrder - 8 + i * 3;
            body.transform.localPosition = basePosition + new Vector3(sign * step.x, step.y, 0f);
            body.transform.localRotation = Quaternion.Euler(0f, 0f, sign * angles.x);
            body.transform.localScale = source.transform.localScale;
            var layers = _layers[i];
            layers.Weapon.sprite = weapon.sprite;
            layers.Weapon.transform.localScale = weapon.transform.localScale;
            layers.Weapon.transform.localRotation = weapon.transform.localRotation;
            layers.Weapon.transform.localPosition = weapon.transform.localPosition;
            layers.Show(pose, flipped, angles.y);
            body.gameObject.SetActive(true);
        }
        Fade();
    }

    public void Advance(float deltaSeconds)
    {
        if (_remaining <= 0f || deltaSeconds <= 0f) return;
        _remaining = Mathf.Max(0f, _remaining - deltaSeconds);
        if (_remaining > 0f) Fade();
        else Clear();
    }

    private void Fade()
    {
        float fade = _remaining / Lifetime;
        for (int i = 0; i < _bodies.Length; i++)
        {
            var color = new Color(.74f, .9f, 1f, (i == 0 ? .31f : .47f) * fade);
            _layers[i].SetTint(color);
        }
    }

    public void Clear()
    {
        _remaining = 0f;
        foreach (var body in _bodies) body.gameObject.SetActive(false);
    }
}
