using UnityEngine;

// 구역 웨이브의 등장·처치·몬스터 행동과 적 투사체를 진행한다.
public class MonsterService
{
    internal LabPassiveCombatRules Passives;
    private readonly CombatRulesData _rules;
    private readonly MonsterModel _monsterModel;
    private readonly MonsterSpawnService _monsterSpawnService;
    private readonly MonsterBehaviorService _monsterBehaviorService;
    private readonly EnemyShotService _enemyShotService;
    private readonly CombatFeedbackModel _combatFeedbackModel;

    // 살아 있는 몬스터 수. 적 투사체는 세지 않는다.
    public int AliveCount
    {
        get
        {
            var count = 0;
            foreach (var monster in _monsterModel.MonsterList)
            {
                if (monster.IsAlive)
                {
                    count++;
                }
            }

            return count;
        }
    }

    public MonsterService(MonsterModel monsterModel, MonsterSpawnService monsterSpawnService,
        MonsterBehaviorService monsterBehaviorService, EnemyShotService enemyShotService,
        CombatFeedbackModel combatFeedbackModel, CombatRulesRepository combatRules)
    {
        _rules = combatRules.Rules;
        _monsterModel = monsterModel;
        _monsterSpawnService = monsterSpawnService;

        _monsterBehaviorService = monsterBehaviorService;
        _enemyShotService = enemyShotService;
        _combatFeedbackModel = combatFeedbackModel;
    }

    public void SetPlacementProjection(PerspectiveFrame frame, Vector3 focus, TerrainHeightGrid terrain, float scale)
    {
        _monsterModel.PlacementFrame = frame;
        _monsterModel.PlacementFocus = focus;
        _monsterModel.PlacementTerrain = terrain;
        _monsterModel.PlacementScale = scale;
    }

    // 몬스터 번호는 판이 바뀌어도 이어서 늘린다(같은 프레임에 로비 → 출발하면 지난 판 적의 View가 등록부에 남아 있을 수 있다)
    public void BeginRun(int seed)
    {
        _monsterSpawnService.BeginRun(seed);
        _monsterModel.ResetPatterns();
        _monsterModel.Clear();
    }

    public void BeginWave(ZoneWave waveData, float enemyCountScale, float entryInterval = 0)
    {
        _monsterModel.Clear();
        _monsterSpawnService.BeginWave(waveData, enemyCountScale, entryInterval);
    }

    // 몬스터·적 투사체를 비운다. 이번 웨이브 셈은 남긴다(웨이브 끝 기록이 읽는다)
    public void ClearMonsters() => _monsterModel.Clear();

#if UNITY_EDITOR
    internal void CheatDefeatWave()
    {
        _monsterSpawnService.CheatSpawnRemaining();
        foreach (var monster in _monsterModel.MonsterList)
        {
            monster.Hp = 0;
        }
    }
#endif

    public int EnemiesRemaining => _monsterModel.SpawnTarget - _monsterModel.SpawnedCount + AliveCount;
    public bool WaveCleared => _monsterModel.SpawnTarget > 0 && EnemiesRemaining == 0;
    public void TickSpawn(float dt) => _monsterSpawnService.Tick(dt);

    // 산 몬스터와 적 투사체를 진행한 뒤 폭발한 몬스터와 끝난 투사체를 정리한다.
    // 여기서 빠지는 몬스터는 처치 수에 들지 않는다(무기로 쓰러진 적은 ④ RemoveDead에서 이미 빠졌다)
    public void TickMove(float deltaSeconds)
    {
        _monsterBehaviorService.Tick(deltaSeconds);
        _enemyShotService.Tick(deltaSeconds);
        if (LabProfile.Free && Passives != null)
            foreach (var monster in _monsterModel.MonsterList)
                if (!monster.IsAlive && monster.BurningOwners > 0) Passives.Died(monster);
        _monsterModel.RemoveDead();
        _monsterModel.RemoveDeadShots();
    }

    // 무기·파동·폭발이 적에게 주는 피해(F3가 부르는 곳). 이미 쓰러진 적은 무시하고 기록도 남기지 않는다.
    // 끝에 피드백 기록 한 줄(F6 A절: 준 값, 맞은 순간의 바닥 좌표, 숫자 자리를 정할 반지름)
    public void Taunt(Monster monster, int member, float seconds)
    {
        if (!monster.CanBeTargeted) return;
        monster.AggroMember = member;
        monster.TauntSeconds = seconds;
    }

    public void ApplyDamage(Monster monster, float amount, int sourceMember, bool isTaunt,
        string skillId = null, string characterId = null, Vector2 direction = default)
    {
        if (!monster.CanBeTargeted || amount <= 0f)
        {
            return;
        }

        if (sourceMember >= 0)
        {
            if (isTaunt) Taunt(monster, sourceMember, _rules.TauntSeconds);
            else if (monster.TauntSeconds <= 0f) monster.AggroMember = sourceMember;
        }
        monster.Hp -= amount;
        if (!monster.IsAlive && LabProfile.Free) Passives?.Died(monster);
        _combatFeedbackModel.AddMonsterHit(monster.Id, amount, monster.Position, monster.Data, skillId, characterId, direction);
    }

    // 적 반지름(투사체 명중). 몬스터 종류별 값(F4)
    public float GetRadius(Monster monster) => monster.Data.Radius;

    // 쓰러진 적을 목록에서 빼고 뺀 수(처치 수)를 돌려준다
    public int RemoveDead(out int bosses) => _monsterModel.RemoveDead(out bosses);
    public int RemoveDead() => _monsterModel.RemoveDead();
}
