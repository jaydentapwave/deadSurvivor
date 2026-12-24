using System.Collections.Generic;
using UnityEngine;

public class MonsterSpawnService
{
    private const float BottomEntryDepthMeters = 3f;
    private readonly MonsterModel _monsterModel;
    private readonly PartyModel _partyModel;
    private readonly MonsterRepository _monsterRepository;
    private readonly Rect _lane;
    private readonly RunRulesData _runRules;

    private readonly Queue<(ZoneEnemy enemy, string side)> _entries = new();
    private int _stepsUntilEntry;
    private int _entrySteps;
    private System.Random _positionRandom = new(0);

    private int _nextMonsterId;
    private ZoneData _autoZone;

    public MonsterSpawnService(MonsterModel monsterModel, PartyModel partyModel, MonsterRepository monsterRepository,
        RunRulesData runRules, StageData stage)
    {
        _monsterModel = monsterModel;
        _partyModel = partyModel;
        _monsterRepository = monsterRepository;
        _runRules = runRules;
        _lane = StageLaneMath.FloorBounds(stage, runRules.UnitScale, monsterRepository.SpawnRules.FieldEdgeMargin);
    }

    public void BeginRun(int seed)
    {
        var seedRandom = new System.Random(seed);
        _positionRandom = new System.Random(seedRandom.Next());
    }

    public void BeginWave(ZoneWave wave, float enemyCountScale, ZoneData autoZone = null, float entryInterval = 0)
    {
        _autoZone = autoZone;
        _entrySteps = _runRules.IntervalSteps(entryInterval > 0 ? entryInterval : _monsterRepository.SpawnRules.EntryInterval);
        _entries.Clear();
        foreach (var enemy in wave.enemies)
        {
            int count = Mathf.RoundToInt(enemy.count * enemyCountScale);
            for (int i = 0; i < count; i++)
            {
                _entries.Enqueue((enemy, SideEntryMath.Side(enemy.side, i)));
            }
        }
        _stepsUntilEntry = 0;
        _monsterModel.SpawnedCount = 0;
        _monsterModel.SpawnTarget = _entries.Count;
    }

#if UNITY_EDITOR
    internal void CheatSpawnRemaining()
    {
        while (_entries.Count > 0)
        {
            _stepsUntilEntry = 0;
            Tick(0f);
        }
    }
#endif

    public void Tick(float dt)
    {
        if (_entries.Count == 0 || --_stepsUntilEntry > 0)
        {
            return;
        }

        var entry = _entries.Dequeue();
        var enemy = entry.enemy;
        float damageScale = LabProfile.Active == LabMode.Command && enemy.commandDamageScale > 0f
            ? enemy.commandDamageScale : enemy.damageScale;
        SpawnNow(_monsterRepository.Get(enemy.monster), entry.side, enemy.hpScale, damageScale);
        _stepsUntilEntry = _entrySteps;
    }

    public void SpawnNow(MonsterData data, string side, float hpScale, float damageScale)
    {
        float margin = _monsterRepository.SpawnRules.EntryDepthMargin / _runRules.UnitScale;
        float z = Mathf.Lerp(_lane.yMin + margin, _lane.yMax - margin, NextPositionRoll());
        var position = ResolveSideEntry(side, z, out bool constrained);
        var monster = AddMonster(data, position, hpScale, damageScale);
        monster.PlacementBoundaryConstrained = constrained;
        monster.IsEnteringFromBottom = side == "bottom";
        _monsterModel.SpawnedCount++;
    }

    public Vector2 ResolveSideEntry(string side, float z) => ResolveSideEntry(side, z, out _);

    public Vector2 ResolveSideEntry(string side, float z, out bool constrained)
    {
        if (side == "bottom")
        {
            // 좌우 등장과 같은 난수 한 번으로 기준점 주변의 가로 위치를 고른다.
            float anchor = _autoZone != null ? _autoZone.Anchor / _runRules.UnitScale : _partyModel.Center.x;
            float desiredX = anchor + (z - _lane.center.y);
            float entryX = Mathf.Clamp(desiredX, _lane.xMin, _lane.xMax);
            constrained = entryX != desiredX;
            return new Vector2(entryX, _lane.yMin - BottomEntryDepthMeters / _runRules.UnitScale);
        }
        var direction = side == "right" ? Vector2.right : Vector2.left;
        var margin = _monsterRepository.SpawnRules.SpawnMargin;
        if (_autoZone != null)
        {
            // 시험판 자동 전투의 등장 위치는 화면비에 관계없이 같은 구역 양 끝이다.
            float x = side == "right" ? (_autoZone.x + _autoZone.length) / _runRules.UnitScale + margin
                : _autoZone.x / _runRules.UnitScale - margin;
            var entry = StageLaneMath.ClampToLane(new Vector2(x, z), _lane);
            constrained = entry.x != x;
            return entry;
        }
        var model = _monsterModel;
        if (model.PlacementFrame.Height == 0)
        {
            throw new System.InvalidOperationException("[MonsterSpawnService] Perspective placement must be initialized before spawn.");
        }
        var scale = model.PlacementScale;
        var viewCenter = model.GetViewCenter(_partyModel.Center);
        var center = new Vector2(_partyModel.Center.x, z) * scale;
        var focus = IsoProjection.FloorToWorld(viewCenter, scale, model.PlacementTerrain);
        var old = model.PlacementFrame;
        var frame = new PerspectiveFrame(old.Position + focus - model.PlacementFocus, old.Rotation,
            old.FieldOfView, old.Aspect, old.Height, old.Near, old.Far);
        return PerspectivePlacementMath.Resolve(frame, model.PlacementTerrain, center, direction,
            0, _lane.xMin * scale, _lane.xMax * scale, _lane.yMin * scale, _lane.yMax * scale, margin * scale, out constrained) / scale;
    }

    private Monster AddMonster(MonsterData data, Vector2 position, float hpScale, float damageScale)
    {
        var monster = new Monster(++_nextMonsterId, data, position, data.Hp * hpScale, data.Damage * damageScale,
            _monsterRepository.SpawnRules.InitialAttackDelay);
        monster.PlacementVersion++;
        _monsterModel.Add(monster);
        return monster;
    }

    private float NextPositionRoll() => (float)_positionRandom.NextDouble();
}
