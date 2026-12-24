using UnityEngine;
using System.Linq;
using System.Collections.Generic;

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

    private LabRules _labRules;
    private readonly HashSet<int> _manualMembers = new();
    internal bool FreeCanAttack(int i) => _combat.MemberStateList[i].AutoWeapons.Any(w => w.Basic.Mode != "heal");
    internal bool FreeCanHeal(int i) => _combat.MemberStateList[i].AutoWeapons.Any(w => w.Basic.Mode == "heal");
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
        if (LabProfile.Free && command.Kind == CommandKind.Attack && !FreeCanAttack(member)) return false;
        if (!Assign(member, command)) return false;
        if (LabProfile.Free) _manualMembers.Add(member);
        return true;
    }

    private bool Assign(int member, MemberCommand command)
    {
        if (!CanCommand || !_party.MemberList[member].IsAlive) return false;
        _commands.Set(member, command);
        return true;
    }

    public void ResetForRun(LabRules labRules = null)
    {
        _manualMembers.Clear();
        _labRules = labRules;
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
        if (_labRules != null && CanCommand)
        {
            _decisionClock += dt;
            if (_decisionClock >= _labRules.autoDecisionSeconds)
            {
                _decisionClock -= _labRules.autoDecisionSeconds;
                DecideTargets();
                // 짧은 스킬이 판단 사이에 끝나도 모든 동료가 한 번은 표적을 읽는다.
                foreach (var state in _combat.MemberStateList)
                {
                    state.PendingAssistTarget = default;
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

    private void DecideTargets()
    {
        bool auto = LabProfile.Active == LabMode.Auto;
        var monsters = _monsters.MonsterList;
        var candidates = auto ? AutoBattleRule.Candidates(monsters, _party, FloorBounds,
            _travel.CurrentZone.CurrentValue.Anchor / _scale, _labRules.autoCombatHalfWidthMeters / _scale) : null;
        for (int i = 0; i < _party.MemberList.Count; i++)
        {
            var member = _party.MemberList[i];
            var current = _commands[i];
            if (LabProfile.Free)
            {
                if (!member.IsAlive || (!auto && _manualMembers.Contains(i) && current.Kind != CommandKind.None)) continue;
                _manualMembers.Remove(i);
                var anchor = _combat.MemberStateList[i].BasicAttack;
                if (anchor == null || anchor.Mode == "heal")
                {
                    var allies = Enumerable.Range(0, _party.MemberList.Count).Where(n => _party.MemberList[n].IsAlive);
                    int patient = anchor == null ? -1 : allies.Where(n => _party.MemberList[n].Hp < _party.MemberList[n].MaxHp)
                        .OrderBy(n => _party.MemberList[n].Hp / _party.MemberList[n].MaxHp).DefaultIfEmpty(-1).First();
                    if (patient >= 0) Assign(i, new MemberCommand(CommandKind.Heal, ally: patient));
                    else
                    {
                        int escort = allies.Where(n => n != i).OrderByDescending(FreeCanAttack).DefaultIfEmpty(-1).First();
                        if (escort >= 0) Assign(i, new MemberCommand(CommandKind.Guard, ally: escort));
                        else Clear(i, CommandEndReason.TargetGone);
                    }
                    continue;
                }
                var target = current.Kind == CommandKind.Attack ? current.FindTarget(monsters) : null;
                if (target == null) target = auto ? candidates.OrderBy(m => (m.Position - member.Position).sqrMagnitude)
                    .ThenBy(m => m.Id).FirstOrDefault() : FindSupportOrNearbyTarget(i, _combat.MemberStateList[i], false);
                if (target != null) Assign(i, new MemberCommand(CommandKind.Attack, monsterId: target.Id, version: target.PlacementVersion));
                continue;
            }
            if (!member.IsAlive || (current.Kind == CommandKind.Attack && current.FindTarget(monsters) != null))
            {
                continue;
            }
            // 반자동은 수동 명령을 끝까지 수행한다. 도착한 Move만 대기 상태로 본다.
            if (!auto && current.Kind != CommandKind.None &&
                !(current.Kind == CommandKind.Move && member.Position.Equals(current.DestinationFloor)))
            {
                continue;
            }
            var state = _combat.MemberStateList[i];
            if (state.BasicAttack != null && state.BasicAttack.Mode != "heal")
            {
                var target = FindSupportOrNearbyTarget(i, state, auto);
                if (target != null)
                {
                    Assign(i, new MemberCommand(CommandKind.Attack, monsterId: target.Id, version: target.PlacementVersion));
                    continue;
                }
            }
            if (auto)
            {
                var choice = AutoBattleRule.Choose(i, current, _party, monsters, candidates, _labRules, _scale);
                if (choice.Kind != CommandKind.None)
                {
                    Assign(i, choice);
                }
                else if (current.Kind != CommandKind.None)
                {
                    Clear(i, CommandEndReason.TargetGone);
                }
            }
        }
    }

    private float WeaponUnit => LabProfile.Free ? 1f / _scale : _combatRules.RangeUnit;

    private float BasicRange(int index, MemberCombatState state)
    {
        float range = state.WeaponRange(WeaponUnit);
        return _passives?.Range(_party.MemberList[index], range) ?? range;
    }

    // 바닥 좌표 기준. 합류나 추적 중인 표적이 아닌 최초 탐지 경계만 표시한다.
    public bool TryGetRanges(int index, out float reach, out float detection, out Rect area, out bool heals)
    {
        reach = detection = 0;
        area = default;
        heals = false;
        if (!CanCommand || _labRules == null || index < 0 || index >= _combat.MemberStateList.Count ||
            index >= _party.MemberList.Count || !_party.MemberList[index].IsAlive)
        {
            return false;
        }
        var state = _combat.MemberStateList[index];
        if (state.BasicAttack == null)
        {
            return false;
        }
        reach = BasicRange(index, state);
        heals = state.BasicAttack.Mode == "heal";
        if (heals)
        {
            return true;
        }
        if (LabProfile.Active == LabMode.Auto)
        {
            area = AutoBattleRule.DetectionBounds(FloorBounds, _travel.CurrentZone.CurrentValue.Anchor / _scale,
                _labRules.autoCombatHalfWidthMeters / _scale);
        }
        else
        {
            detection = reach * _labRules.commandDetectionMultiplier;
        }
        return true;
    }

    private Monster FindSupportOrNearbyTarget(int index, MemberCombatState state, bool auto)
    {
        var member = _party.MemberList[index];
        Monster nearby = null;
        if (!auto)
        {
            float range = BasicRange(index, state);
            nearby = CombatTargetRule.AttackTarget(member, _commands[index], _monsters.MonsterList, _party,
                range * _labRules.commandDetectionMultiplier, skill: false, canAttackNearby: true);
            float stopRange = member.CharacterId == "bruno" ? state.WeaponRange(WeaponUnit, true) : range;
            if (nearby != null && Vector2.Distance(member.Position, nearby.Position) <= stopRange)
            {
                // 이미 제자리에서 공격할 수 있으면 이동 명령으로 바꾸지 않는다.
                return null;
            }
        }

        Monster shared = null;
        float closest = float.PositiveInfinity;
        for (int i = 0; i < _party.MemberList.Count; i++)
        {
            var ally = _combat.MemberStateList[i];
            if (i == index || !_party.MemberList[i].IsAlive)
            {
                continue;
            }
            var target = ally.PendingAssistTarget.Kind == CommandKind.Attack
                ? ally.PendingAssistTarget.FindTarget(_monsters.MonsterList) : null;
            if (target == null && ally.BasicAttackCooldown > 0 && ally.LastBasicTarget.Kind == CommandKind.Attack)
            {
                target = ally.LastBasicTarget.FindTarget(_monsters.MonsterList);
            }
            if (target == null)
            {
                continue;
            }
            float distance = (target.Position - member.Position).sqrMagnitude;
            if (distance < closest)
            {
                shared = target;
                closest = distance;
            }
        }
        if (auto || shared != null || nearby != null) return shared ?? nearby;
        // 치유 대원은 공격 표적을 공유하지 못해 떨어져 있으면 교착될 수 있다.
        foreach (var enemy in _monsters.MonsterList)
        {
            if (!enemy.CanBeTargeted) continue;
            var target = MonsterTargetRule.Pick(enemy, _party);
            if (target == null || (LabProfile.Free ? FreeCanAttack(_party.MemberList.ToList().IndexOf(target)) : target.CharacterId != "bolt")) continue;
            float distance = Vector2.Distance(enemy.Position, target.Position);
            if (enemy.Behavior is MonsterBehavior.Contact or MonsterBehavior.Armored &&
                ContactBehavior.InReach(enemy, distance)) return enemy;
            if (enemy.Behavior == MonsterBehavior.Projectile && distance < enemy.Data.Projectile.Range) return enemy;
            if (enemy.Behavior == MonsterBehavior.Charge && enemy.Phase == MonsterPhase.Windup) return enemy;
        }
        return null;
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
            range = _combat.MemberStateList[i].WeaponRange(WeaponUnit, _party.MemberList[i].CharacterId == "bruno");
        if (LabProfile.Free && !float.IsPositiveInfinity(range)) return range;
        if (kind == CommandKind.Attack && _passives?.Sniper(_party.MemberList[i]) > 0)
            return _passives.Range(_party.MemberList[i], range);
        return CommandMoveMath.StopDistance(kind, range, _rules, _scale);
    }
}
