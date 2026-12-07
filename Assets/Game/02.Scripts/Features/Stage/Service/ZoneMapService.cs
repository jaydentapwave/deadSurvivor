using System;

public sealed class ZoneMapService
{
    private readonly StageData _stage;
    private readonly ZoneMapModel _map;
    private readonly ZoneTravelModel _travel;

    public ZoneMapService(StageData stage, ZoneMapModel map, ZoneTravelModel travel)
    {
        _stage = stage;
        _map = map;
        _travel = travel;
    }

    public void ResetForStage()
    {
        _map.Clear();
        _map.Set(_stage.startZone, ZoneState.Open);
        _map.Select(null);
    }

    public void MarkCleared(ZoneData zone)
    {
        _map.Set(zone.id, ZoneState.Cleared);
        foreach (var link in zone.links)
        {
            if (_map.State(link) == ZoneState.Locked)
            {
                _map.Set(link, ZoneState.Open);
            }
        }

        SelectDefault();
    }

    public void SelectDefault()
    {
        ZoneData selected = null;
        foreach (var zone in _stage.zones)
        {
            if (!CanDepart(zone.id))
            {
                continue;
            }

            if (selected == null || (zone.kind == "deadend" && selected.kind != "deadend") ||
                            ((zone.kind == "deadend") == (selected.kind == "deadend") && zone.order < selected.order))
            {
                selected = zone;
            }
        }
        _map.Select(selected?.id);
    }

    public bool CanDepart(string id) => _map.State(id) == ZoneState.Open && _travel.CurrentZone.CurrentValue?.id != id;
    public void Select(string id)
    {
        if (Array.Exists(_stage.zones, z => z.id == id))
        {
            _map.Select(id);
        }
    }
}
