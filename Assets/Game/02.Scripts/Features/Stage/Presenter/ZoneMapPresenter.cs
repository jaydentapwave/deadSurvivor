using System;
using System.Collections.Generic;
using R3;
using UnityEngine;
using VContainer.Unity;

public sealed class ZoneMapPresenter : IInitializable, IDisposable, ILateTickable
{
    private readonly ZoneMapService _service;
    private readonly ZoneMapModel _map;
    private readonly ZoneTravelModel _travel;
    private readonly RunModel _run;
    private readonly RunService _flow;
    private readonly StageData _stage;
    private readonly MonsterRepository _monsters;
    private readonly CharacterRepository _characters;
    private readonly PartyModel _party;
    private readonly UI_ZoneMapView _view;
    private readonly CompositeDisposable _subscriptions = new();
    private Vector2 _size;

    public ZoneMapPresenter(ZoneMapService service, ZoneMapModel map, ZoneTravelModel travel,
        RunModel run, RunService flow, StageData stage, MonsterRepository monsters,
        CharacterRepository characters, PartyModel party, UI_ZoneMapView view)
    {
        _service = service;
        _map = map;
        _travel = travel;
        _run = run;
        _flow = flow;
        _stage = stage;
        _monsters = monsters;
        _characters = characters;
        _party = party;
        _view = view;
    }

    public void Initialize()
    {
        foreach (var cell in _view.Cells)
        {
            cell.Button.OnClickAsObservable().Subscribe(_ => _service.Select(cell.ZoneId)).AddTo(_subscriptions);
        }

        _view.DepartButton.OnClickAsObservable().Subscribe(_ => _flow.Depart(_map.Selected.CurrentValue)).AddTo(_subscriptions);
        _view.PrepButton.OnClickAsObservable().Subscribe(_ => _flow.OpenPrep()).AddTo(_subscriptions);
        _view.AbandonButton.OnClickAsObservable().Subscribe(_ => _flow.Abandon()).AddTo(_subscriptions);
        _run.Phase.Subscribe(_ => Refresh()).AddTo(_subscriptions);
        _map.Selected.Subscribe(_ => Refresh()).AddTo(_subscriptions);
    }

    public void LateTick()
    {
        if (_run.Phase.CurrentValue == RunPhase.Map && _size != ((RectTransform)_view.transform).rect.size)
        {
            Refresh();
        }
    }

    public void Refresh()
    {
        if (_run.Phase.CurrentValue != RunPhase.Map)
        {
            return;
        }

        _size = ((RectTransform)_view.transform).rect.size;
        var zone = Array.Find(_stage.zones, z => z.id == _map.Selected.CurrentValue);
        string preview = "";
        if (zone != null)
        {
            var names = new List<string>();
            foreach (var wave in zone.waves)
            {
                foreach (var entry in wave.enemies)
                {
                    string name = _monsters.Get(entry.monster).Name;
                    if (!names.Contains(name))
                    {
                        names.Add(name);
                    }
                }
            }

            preview = $"{string.Join(", ", names)}\n웨이브 {zone.waves.Length}";
            if (zone.reward.soulStones > 0)
            {
                preview += $"\n영혼석 +{zone.reward.soulStones}";
            }

            if (zone.reward.shopBonusSlots > 0)
            {
                preview += $"\n상점 진열 +{zone.reward.shopBonusSlots}";
            }
        }
        var labels = new string[_party.MemberList.Count];
        var ratios = new float[labels.Length];
        for (int i = 0; i < labels.Length; i++)
        {
            var m = _party.MemberList[i];
            labels[i] = _characters.Get(m.CharacterId).Name + "  " + (m.IsAlive ?
                $"HP {Mathf.CeilToInt(m.Hp)}/{Mathf.CeilToInt(m.MaxHp)}" : "쓰러짐");
            ratios[i] = m.Hp / m.MaxHp;
        }
        _view.UpdateUI(_stage, _map, _travel.CurrentZone.CurrentValue.id, _service.CanDepart(zone?.id),
            preview, zone?.waves.Length ?? 0, labels, ratios);
    }

    public void Dispose() => _subscriptions.Dispose();
}
