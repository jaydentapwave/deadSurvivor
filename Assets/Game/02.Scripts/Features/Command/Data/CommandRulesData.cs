using System;

[Serializable]
public sealed class CommandRulesData
{
    public float pickRadius, targetRadius, minDragFraction, memberPickHeight, monsterPickHeight;
    public float moveSpeed, engageRatio, fallbackEngageMeters, guardMeters, markerSeconds;
    public AllyCommand[] allyCommands;

    [Serializable]
    public struct AllyCommand
    {
        public string role, command;
    }

    public CommandKind ForAlly(string role)
    {
        foreach (var entry in allyCommands)
            if (entry.role == role && entry.command == "heal") return CommandKind.Heal;
        return CommandKind.Guard;
    }
}
