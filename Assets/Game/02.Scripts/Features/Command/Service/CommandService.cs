using UnityEngine;

public sealed class CommandService
{
    private readonly LabPassiveCombatRules _passives;
    private readonly CommandModel _commands;
    private readonly PartyModel _party;
    private readonly MonsterModel _monsters;
    private readonly ZoneTravelModel _travel;
    private readonly RunModel _run;
    private readonly ZoneTravelService _zoneTravel;
    private readonly CommandRulesData _rules;
    private readonly float _scale;
    private readonly CombatModel _combat;
    private readonly CharacterRepository _characters;
    private readonly CombatRulesData _combatRules;
    private ZoneData _travelTarget;

    public CommandService(CommandModel commands, PartyModel party, MonsterModel monsters, ZoneTravelModel travel,
        RunModel run, ZoneTravelService zoneTravel, CommandRulesData rules, RunRulesData runRules, CombatModel combat, CharacterRepository characters, CombatRulesRepository combatRules, LabPassiveCombatRules passives = null)
    {
        _passives = passives;
        _commands = commands; _party = party; _monsters = monsters; _travel = travel; _run = run;
        _zoneTravel = zoneTravel; _rules = rules; _scale = runRules.UnitScale; _combat = combat; _characters = characters; _combatRules = combatRules.Rules;
    }

    public Rect FloorBounds => _zoneTravel.FloorBounds;

    private LabRules _autoRules;
    private float _decisionClock;
    public bool CanDraw => LabProfile.Active != LabMode.Auto && CanCommand;
    private bool CanCommand => _run.Phase.CurrentValue == RunPhase.Battle && !_travel.IsTraveling;
    public void Select(int member)
    {
        if (LabProfile.Active != LabMode.Auto && _run.Phase.CurrentValue == RunPhase.Battle && _party.MemberList[member].IsAlive) _commands.Select(member);
    }
    public bool TrySetCommand(int member, MemberCommand command)
    {
        if (!CanDraw) return false;
        return Assign(member, command);
    }

    private bool Assign(int member, MemberCommand command)
    {
        if (!CanCommand || !_party.MemberList[member].IsAlive) return false;
        _commands.Set(member, command);
        return true;
    }

    public void ResetForRun(LabRules autoRules = null)
    {
        _autoRules = autoRules;
        _decisionClock = 0;
        _travelTarget = null;
        ClearAll(CommandEndReason.Reset);
        _commands.Select(-1);
    }

    private void ClearAll(CommandEndReason reason)
    {
        for (int i = 0; i < _party.MemberList.Count; i++) Clear(i, reason);
    }
    private void Clear(int i, CommandEndReason reason) => _commands.Set(i, new MemberCommand(CommandKind.None, reason: reason));

    public void ClearDowned()
    {
        for (int i = 0; i < _party.MemberList.Count; i++)
        {
            var command = _commands[i];
            if (!_party.MemberList[i].IsAlive)
            {
                Clear(i, CommandEndReason.MemberDown);
                if (_commands.SelectedMember.CurrentValue == i) _commands.Select(-1);
            }
            else if ((command.Kind == CommandKind.Heal || command.Kind == CommandKind.Guard) &&
                !_party.MemberList[command.TargetMember].IsAlive) Clear(i, CommandEndReason.AllyDown);
        }
    }

    public void Step(float dt)
    {
        System.Array.Fill(_commands.HasMovedThisStep, _travel.IsTraveling);
        if (_travel.IsTraveling)
        {
            if (_travelTarget != _travel.Target.CurrentValue) ClearAll(CommandEndReason.Travel);
            _travelTarget = _travel.Target.CurrentValue;
            return;
        }
        _travelTarget = null;
        ClearDowned();
        if (_autoRules != null)
        {
            _decisionClock += dt;
            if (_decisionClock >= _autoRules.autoDecisionSeconds)
            {
                _decisionClock -= _autoRules.autoDecisionSeconds;
                var candidates = AutoBattleRule.Candidates(_monsters.MonsterList, _party, FloorBounds,
                    _travel.CurrentZone.CurrentValue.Anchor / _scale, _autoRules.autoCombatHalfWidthMeters / _scale);
                for (int i = 0; i < _party.MemberList.Count; i++)
                {
                    var choice = AutoBattleRule.Choose(i, _commands[i], _party, _monsters.MonsterList,
                        candidates, _autoRules, _scale);
                    if (choice.Kind != CommandKind.None) Assign(i, choice);
                    else if (_commands[i].Kind != CommandKind.None) Clear(i, CommandEndReason.TargetGone);
                }
            }
        }
        for (int i = 0; i < _party.MemberList.Count; i++)
        {
            var command = _commands[i];
            if (command.Kind == CommandKind.None) continue;
            if (!TryTarget(command, out var target)) { Clear(i, CommandEndReason.TargetGone); continue; }
            var member = _party.MemberList[i];
            var previous = member.Position;
            member.Position = CommandMoveMath.StepToward(member.Position, target, Stop(i), _rules.moveSpeed * dt / _scale, FloorBounds);
            _commands.HasMovedThisStep[i] = !previous.Equals(member.Position);
        }
    }

    public bool TryTarget(MemberCommand command, out Vector2 target)
    {
        target = command.DestinationFloor;
        switch (command.Kind)
        {
            case CommandKind.Move: return true;
            case CommandKind.Guard:
            case CommandKind.Heal: target = _party.MemberList[command.TargetMember].Position; return true;
            case CommandKind.Attack:
                var enemy = command.FindTarget(_monsters.MonsterList);
                if (enemy == null) return false;
                target = enemy.Position;
                return true;
            default: return false;
        }
    }

    public bool IsEngaged(int i) => TryTarget(_commands[i], out var target) &&
        CommandMoveMath.IsEngaged(_party.MemberList[i].Position, target, Stop(i));

    private float Stop(int i)
    {
        var kind = _commands[i].Kind;
        var attack = _combat.MemberStateList.Count > i ? _combat.MemberStateList[i].BasicAttack : null;
        attack ??= _characters.Get(_party.MemberList[i].CharacterId).BasicAttack;
        float range = float.PositiveInfinity;
        if (attack != null && (kind == CommandKind.Attack || kind == CommandKind.Heal)
            && (attack.Mode == "heal") == (kind == CommandKind.Heal))
            range = BasicAttackMath.Range(attack, _combat.MemberStateList[i].Stats, _combatRules.RangeUnit);
        if (kind == CommandKind.Attack && _passives?.Sniper(_party.MemberList[i]) > 0)
            return _passives.Range(_party.MemberList[i], range);
        return CommandMoveMath.StopDistance(kind, range, _rules, _scale);
    }
}
