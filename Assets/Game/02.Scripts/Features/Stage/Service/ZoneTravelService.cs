using System;
using UnityEngine;

public sealed class ZoneTravelService
{
    private readonly ZoneMapModel _map;
    private readonly StageData _stage;
    private readonly ZoneTravelModel _travel;
    private readonly PartyModel _party;
    private readonly RunRulesData _rules;
    private readonly RunModel _run;
    private readonly EventBus _events;

    public ZoneTravelService(StageData stage, ZoneTravelModel travel, PartyModel party, RunRulesData rules,
        RunModel run, EventBus events, ZoneMapModel map)
    {
        _map = map;
        _stage = stage;
        _travel = travel;
        _party = party;
        _rules = rules;
        _run = run;
        _events = events;
    }

    public Rect FloorBounds
    {
        get
        {
            var zone = _travel.CurrentZone.CurrentValue;
            return Rect.MinMaxRect(zone.x / _rules.UnitScale, _stage.laneZMin / _rules.UnitScale,
                (zone.x + zone.length) / _rules.UnitScale, _stage.laneZMax / _rules.UnitScale);
        }
    }

    public Vector2 Spot(ZoneData zone, int i)
    {
        var spot = _stage.partySpots[i];
        return new Vector2(zone.Anchor + spot.x, _stage.LaneCenterZ + spot.z) / _rules.UnitScale;
    }

    public void ResetForStage()
    {
        var zone = Array.Find(_stage.zones, z => z.id == _stage.startZone);
        SetAnchor(zone.Anchor);
        for (int i = 0; i < _party.MemberList.Count; i++)
        {
            _party.MemberList[i].Position = Spot(zone, i);
        }

        Enter(zone);
    }

    public bool TryBeginTravel(string zoneId)
    {
        if (_run.Phase.CurrentValue != RunPhase.Battle || _travel.IsTraveling)
        {
            return false;
        }

        var from = _travel.CurrentZone.CurrentValue;
        if (_map.State(zoneId) != ZoneState.Open || from.id == zoneId)
        {
            GameLogger.LogWarning($"[ZoneTravelService] Zone unavailable from {from.id} to {zoneId}");
            return false;
        }
        var to = Array.Find(_stage.zones, z => z.id == zoneId);
        if (!ZoneLinkMath.IsAdjacent(from, to))
        {
            SetAnchor(to.Anchor);
            for (int i = 0; i < _party.MemberList.Count; i++)
            {
                _party.MemberList[i].Position = Spot(to, i);
            }

            Enter(to);
            return true;
        }
        _travel.Begin(to);
        _events.Publish(new GameEvent.ZoneTravelStarted { From = from.id, To = zoneId });
        return true;
    }

    public void Step(float dt)
    {
        var target = _travel.Target.CurrentValue;
        if (target == null)
        {
            return;
        }

        float distance = _rules.ZoneTravelSpeed * dt;
        SetAnchor(Mathf.MoveTowards(_travel.AnchorX.CurrentValue, target.Anchor, distance));
        bool arrived = _travel.AnchorX.CurrentValue == target.Anchor;
        for (int i = 0; i < _party.MemberList.Count; i++)
        {
            var member = _party.MemberList[i];
            if (!member.IsAlive)
            {
                continue;
            }

            var spot = Spot(target, i);
            member.Position = Vector2.MoveTowards(member.Position, spot, distance / _rules.UnitScale);
            arrived &= member.Position.Equals(spot);
        }
        if (!arrived)
        {
            return;
        }

        for (int i = 0; i < _party.MemberList.Count; i++)
        {
            if (!_party.MemberList[i].IsAlive)
            {
                _party.MemberList[i].Position = Spot(target, i);
            }
        }

        Enter(target);
    }

    private void Enter(ZoneData zone)
    {
        _travel.Enter(zone);
        _events.Publish(new GameEvent.ZoneEntered { Zone = zone.id });
    }

    private void SetAnchor(float x)
    {
        _party.SetCenter(new Vector2(x, _stage.LaneCenterZ) / _rules.UnitScale);
        _travel.SetAnchor(x);
    }
}
