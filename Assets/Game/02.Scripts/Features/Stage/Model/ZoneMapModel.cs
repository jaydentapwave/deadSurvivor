using R3;
using System;
using System.Collections.Generic;

public sealed class ZoneMapModel : IDisposable
{
    private readonly Dictionary<string, ZoneState> _states = new();
    private readonly ReactiveProperty<string> _selected = new(null);
    public ReadOnlyReactiveProperty<string> Selected => _selected;
    public ZoneState State(string id) => id != null && _states.TryGetValue(id, out var state) ? state : ZoneState.Locked;
    internal void Set(string id, ZoneState state) => _states[id] = state;
    internal void Select(string id) => _selected.Value = id;
    internal void Clear() => _states.Clear();
    public void Dispose() => _selected.Dispose();
}
