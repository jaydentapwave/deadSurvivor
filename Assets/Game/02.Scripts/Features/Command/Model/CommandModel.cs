using System;
using System.Collections.Generic;
using R3;
using UnityEngine;

// 고정 걸음의 명령은 값으로 읽는다. 선택만 화면 구독에 알린다.
public sealed class CommandModel : IDisposable
{
    public bool[] HasMovedThisStep { get; } = new bool[4];
    private readonly List<MemberCommand> _commands = new();
    private readonly ReactiveProperty<int> _selected = new(-1);
    public ReadOnlyReactiveProperty<int> SelectedMember => _selected;
    public MemberCommand this[int index] => index < _commands.Count ? _commands[index] : default;
    internal void Select(int index) => _selected.Value = index;
#if UNITY_EDITOR
    public int TargetOrderCount { get; private set; }
    public int MoveOrderCount { get; private set; }
    public int LastMoveOwner { get; private set; } = -1;
#endif
    internal void Set(int index, MemberCommand command)
    {
        while (_commands.Count <= index) _commands.Add(default);
        _commands[index] = command;
#if UNITY_EDITOR
        if (command.Kind is CommandKind.Attack or CommandKind.Heal or CommandKind.Guard) TargetOrderCount++;
        if (command.Kind == CommandKind.Move)
        {
            MoveOrderCount++;
            LastMoveOwner = index;
        }
#endif
    }
    public void Dispose() => _selected.Dispose();
}

public readonly struct MemberCommand
{
    public readonly CommandKind Kind;
    public readonly Vector2 DestinationFloor;
    public readonly int TargetMonsterId, TargetPlacementVersion, TargetMember;
    public readonly CommandEndReason EndReason;

    public MemberCommand(CommandKind kind, Vector2 destination = default, int monsterId = -1,
        int version = -1, int ally = -1, CommandEndReason reason = CommandEndReason.None)
    {
        Kind = kind;
        DestinationFloor = destination;
        TargetMonsterId = monsterId;
        TargetPlacementVersion = version;
        TargetMember = ally;
        EndReason = reason;
    }

    public Monster FindTarget(IReadOnlyList<Monster> monsters)
    {
        foreach (var monster in monsters)
            if (monster.Id == TargetMonsterId && monster.PlacementVersion == TargetPlacementVersion && monster.CanBeTargeted)
                return monster;
        return null;
    }
}
