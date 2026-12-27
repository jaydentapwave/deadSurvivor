using System;
using System.Collections.Generic;
using UnityEngine;

// 살아 있는 적·적 투사체와 이번 웨이브 셈, 생성·재배치 상태(기획서 데이터 스키마 "실행 중 상태", 저장 안 함).
// 1/30초마다 바뀌는 값이라 R3로 감싸지 않고 Presenter·진입점이 프레임마다 읽는다.
// 쓰는 쪽: MonsterService와 그 아래 생성·재배치·행동·투사체 서비스, CombatService(HP).
public class MonsterModel
{

    private readonly List<Monster> _monsterList = new();
    private readonly List<EnemyShot> _enemyShotList = new();

    public IReadOnlyList<Monster> MonsterList => _monsterList;
    public IReadOnlyList<EnemyShot> EnemyShotList => _enemyShotList;
    // 카메라가 보는 바닥 영역의 반 크기(바닥 단위)
    private readonly StageData _stage;
    private readonly RunRulesData _rules;
    private readonly ViewRulesData _view;

    public MonsterModel(StageData stage, RunRulesData rules, ViewRulesData view)
    {
        _stage = stage;
        _rules = rules;
        _view = view;
    }

    public Vector2 GetViewCenter(Vector2 partyCenter)
    {
        var aspect = PlacementFrame.Aspect;
        float distance = SideCameraMath.Distance(_view.Distance, _view.FitWidthMeters, aspect);
        float halfWidth = distance * SideCameraMath.TanHalfFov * aspect;
        float x = SideCameraMath.FocusX(partyCenter.x * _rules.UnitScale, _stage.xMin, _stage.xMax, halfWidth);
        return new Vector2(x, _stage.LaneCenterZ) / _rules.UnitScale;
    }
    public PerspectiveFrame PlacementFrame { get; set; }
    public Vector3 PlacementFocus { get; set; }
    public TerrainHeightGrid PlacementTerrain { get; set; }
    public float PlacementScale { get; set; }

    // 이번 웨이브의 등장 수는 BeginWave에서 초기화하고 패턴 횟수는 판 동안 누적한다.
    public int SpawnedCount { get; set; }
    public int SpawnTarget { get; set; }
    private readonly Dictionary<string,int> _patternCounts = new();
    public int BossPatternCount(string type) => _patternCounts.TryGetValue(type, out int count) ? count : 0;
    public void RecordPattern(string type) => _patternCounts[type] = BossPatternCount(type) + 1;
    public void ResetPatterns() => _patternCounts.Clear();

    public void Add(Monster monster) => _monsterList.Add(monster);

    public void AddEnemyShot(EnemyShot shot) => _enemyShotList.Add(shot);

    // 쓰러진 적을 빼고 뺀 수를 돌려준다
    public int RemoveDead() => RemoveDead(out _);

    public int RemoveDead(out int bosses)
    {
        int bossCount = 0;
        int total = _monsterList.RemoveAll(monster =>
        {
            if (monster.IsAlive) return false;
            if (monster.Data.Boss != null) bossCount++;
            return true;
        });
        bosses = bossCount;
        return total;
    }

    public void RemoveDeadShots() => _enemyShotList.RemoveAll(shot => !shot.IsAlive);

    // 몬스터와 적 투사체를 비운다(웨이브 끝·판 끝·로비). 셈은 남긴다
    public void Clear()
    {
        _monsterList.Clear();
        _enemyShotList.Clear();
    }
}

public class Monster
{
    public float[] PatternClockList { get; }
    public int ActivePattern { get; set; } = -1;
    public float PatternWindup { get; set; }
    public int AggroMember { get; set; } = -1;
    public float TauntSeconds { get; set; }
    public bool PlacementBoundaryConstrained { get; set; }
    private readonly List<PartyMember> _dashHitMemberList = new();

    public int Id { get; }
    public MonsterData Data { get; }
    public bool IsWaitingForEncounter { get; set; }
    public bool IsEnteringFromBottom { get; set; }
    public bool CanBeTargeted => IsAlive && !IsWaitingForEncounter && !IsEnteringFromBottom;
    public int PlacementVersion { get; set; }
    public MonsterBehavior Behavior => Data.Behavior;
    // 바닥 평면 좌표
    public Vector2 Position { get; set; }
    internal int BurningOwners, BleedingOwners;
    public float Hp { get; set; }
    public float MaxHp { get; }
    // 웨이브 피해 배수를 곱한 피해
    public float Damage { get; }
    public float AttackClock { get; set; }
    public float AttackWindupSeconds { get; }
    public PartyMember WindingUpAt { get; private set; }
    public float AttackWindupElapsed { get; private set; }

    public MonsterPhase Phase { get; set; } = MonsterPhase.Approach;
    public float PhaseClock { get; set; }
    public Vector2 DashDirection { get; set; }
    public Vector2 FlockDirection { get; set; }
    public IReadOnlyList<PartyMember> DashHitMemberList => _dashHitMemberList;
    public bool IsAlive => Hp > 0f;

    public Monster(int id, MonsterData data, Vector2 position, float hp, float damage, float attackClock)
    {
        Id = id;
        Data = data;
        if (data.Boss != null) PatternClockList = Array.ConvertAll(data.Boss.patterns, p => p.interval);
        Position = position;
        Hp = hp;
        MaxHp = hp;
        Damage = damage;
        AttackClock = attackClock;
        // 시험판의 옆 방향 contact_right / shoot_right 클립에서 실제 타격까지의 길이.
        if (LabProfile.Active != LabMode.Main && StageSelection.StageId == "stage_1_1")
            AttackWindupSeconds = data.Id switch { "slime" => .22f, "mushroom" => .23f, _ => 0f };
    }

    public void CancelAttackWindup()
    {
        WindingUpAt = null;
        AttackWindupElapsed = 0f;
    }

    public bool CanReleaseAttack(PartyMember target, float deltaSeconds)
    {
        if (AttackWindupSeconds <= 0f) return AttackClock <= 0f;
        if (WindingUpAt != target)
        {
            CancelAttackWindup();
            // 재공격은 남은 대기 중에 준비해 원래의 타격 간격을 유지한다.
            if (AttackClock <= AttackWindupSeconds + deltaSeconds) WindingUpAt = target;
            return false;
        }
        AttackWindupElapsed += deltaSeconds;
        if (AttackWindupElapsed < AttackWindupSeconds || AttackClock > 0f) return false;
        CancelAttackWindup();
        return true;
    }

    public void AddDashHit(PartyMember member) => _dashHitMemberList.Add(member);

    public void ClearDashHits() => _dashHitMemberList.Clear();
}

// 적 투사체(바닥 평면). 맞히거나 최대 이동에 닿으면 IsAlive = false, 걸음 끝에 목록에서 빠진다
public class EnemyShot
{
    public int Id { get; }
    public Vector2 Position { get; set; }
    public Vector2 Direction { get; }
    public float Speed { get; }
    public float Damage { get; }
    public float Travel { get; set; }
    public float MaxTravel { get; }
    public float HitRadius { get; }
    public string Color { get; }
    public Monster Source { get; set; }
    public string ShotSprite { get; }
    public bool IsAlive { get; set; } = true;

    public EnemyShot(int id, Vector2 position, Vector2 direction, float speed, float damage, float maxTravel, float hitRadius,
        string color, string shotSprite = "")
    {
        ShotSprite = shotSprite;
        Id = id;
        Position = position;
        Direction = direction;
        Speed = speed;
        Damage = damage;
        MaxTravel = maxTravel;
        HitRadius = hitRadius;
        Color = color;
    }
}
