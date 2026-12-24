using UnityEngine;

// 전장별로 바람을 전달한다. 재질을 공유해도 다른 전장의 시계나 강도에 영향을 주지 않는다.
[DisallowMultipleComponent]
public sealed class EclipseMeadowWind : MonoBehaviour
{
    public Transform Rotor;
    public Renderer[] WindLayers;
    [Range(0f, 1.5f)] public float Strength = 1f;
    [Range(0f, 2f)] public float Speed = 1f;
    [Range(0f, 1.5f)] public float CloudShadow = 1f;
    [Range(0f, 2f)] public float MillSpeed = 1f;
    public bool Paused;

    private static readonly int WindId = Shader.PropertyToID("_Wind");
    private MaterialPropertyBlock _block;
    private float _seconds;
    private float _degrees;

    private void OnEnable()
    {
        Apply();
    }

    private void Update()
    {
        if (!Paused)
        {
            var dt = Time.deltaTime * Speed;
            _degrees += Strength * MillSpeed * (Angle(_seconds + dt) - Angle(_seconds));
            _seconds = (_seconds + dt) % 12f;
            _degrees %= 360f;
        }
        Apply();
    }

    // 한 주기 12초에 한 바퀴. 돌풍에 따라 속도만 부드럽게 달라진다.
    private static float Angle(float seconds)
    {
        var phase = seconds * Mathf.PI / 6f;
        return seconds * 30f + 8f * Mathf.Sin(phase) + 2f * Mathf.Sin(phase * 3f);
    }

    public void Sample(float seconds)
    {
        _seconds = Mathf.Repeat(seconds, 12f);
        _degrees = Angle(seconds) * Strength * MillSpeed % 360f;
        Apply();
    }

    private void Apply()
    {
        if (Rotor == null || WindLayers == null)
        {
            return;
        }
        Rotor.localRotation = Quaternion.Euler(0f, 0f, -_degrees);
        _block ??= new MaterialPropertyBlock();
        _block.SetVector(WindId, new Vector4(_seconds * Mathf.PI / 6f, Strength, CloudShadow, 0f));
        foreach (var layer in WindLayers)
        {
            layer.SetPropertyBlock(_block);
        }
    }
}
