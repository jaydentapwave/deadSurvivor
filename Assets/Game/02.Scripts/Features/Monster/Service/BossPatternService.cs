using System.Linq;
using UnityEngine;

public sealed class BossPatternService
{
    private readonly MonsterModel _monsters;
    private readonly MonsterSpawnService _spawn;
    private readonly MonsterRepository _data;
    public BossPatternService(MonsterModel monsters, MonsterSpawnService spawn, MonsterRepository data)
    {
        _monsters = monsters;
        _spawn = spawn;
        _data = data;
    }

    public bool Tick(Monster boss, float dt)
    {
        var patterns = boss.Data.Boss.patterns;
        for (int i = 0; i < patterns.Length; i++)
        {
            boss.PatternClockList[i] -= dt;
        }

        if (boss.ActivePattern < 0)
        {
            if (boss.Phase != MonsterPhase.Approach)
            {
                return false;
            }

            int next = System.Array.FindIndex(boss.PatternClockList, t => t <= 0);
            if (next < 0)
            {
                return false;
            }

            boss.ActivePattern = next;
            boss.PatternWindup = patterns[next].windup;
        }
        else
        {
            boss.PatternWindup -= dt;
        }

        if (boss.PatternWindup > 0)
        {
            return true;
        }

        var pattern = patterns[boss.ActivePattern];
        if (pattern.type == "roar")
        {
            foreach (var monster in _monsters.MonsterList)
            {
                if (!monster.IsAlive)
                {
                    continue;
                }

                monster.AggroMember = -1;
                monster.TauntSeconds = 0;
            }
        }
        else
        {
            int count = Mathf.Min(pattern.count, pattern.maxAlive - _monsters.MonsterList.Count(m => m.IsAlive));
            for (int i = 0; i < count; i++)
            {
                _monsters.SpawnTarget++;
                _spawn.SpawnNow(_data.Get(pattern.monster), SideEntryMath.Side("both", i), pattern.hpScale, pattern.damageScale);
            }
        }
        _monsters.RecordPattern(pattern.type);
        boss.PatternClockList[boss.ActivePattern] = pattern.interval;
        boss.ActivePattern = -1;
        return true;
    }
}
