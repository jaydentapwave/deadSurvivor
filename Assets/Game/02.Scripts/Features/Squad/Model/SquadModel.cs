using System;
using System.Collections.Generic;
using R3;

public sealed class SquadModel : IDisposable
{
    private readonly ReactiveProperty<IReadOnlyList<string>> _selected = new(Array.Empty<string>());
    public ReadOnlyReactiveProperty<IReadOnlyList<string>> Selected => _selected;
    public BagModel Bags { get; } = new();
    public string StageId { get; internal set; }
    public string Message { get; private set; }
    internal void Update(IReadOnlyList<string> selected, string message)
    {
        Message = message;
        _selected.Value = selected;
    }
    public void Dispose()
    {
        Bags.Dispose();
        _selected.Dispose();
    }
}
