using System;
using R3;

public sealed class ZoneTravelModel : IDisposable
{
    private readonly ReactiveProperty<ZoneData> _zone = new();
    private readonly ReactiveProperty<ZoneData> _target = new();
    private readonly ReactiveProperty<float> _anchor = new();

    public ReadOnlyReactiveProperty<ZoneData> CurrentZone => _zone;
    public ReadOnlyReactiveProperty<ZoneData> Target => _target;
    public ReadOnlyReactiveProperty<float> AnchorX => _anchor;
    public bool IsTraveling => _target.Value != null;

    internal void SetAnchor(float x) => _anchor.Value = x;
    internal void Begin(ZoneData target) => _target.Value = target;
    internal void Enter(ZoneData zone)
    {
        _zone.Value = zone;
        _target.Value = null;
    }

    public void Dispose()
    {
        _zone.Dispose();
        _target.Dispose();
        _anchor.Dispose();
    }
}
