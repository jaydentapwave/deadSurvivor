using System;

[Serializable]
public class MonsterBossData
{
    public string kind;
    public MonsterPatternData[] patterns;
}

[Serializable]
public class MonsterPatternData
{
    public string type, monster;
    public float interval, windup, hpScale, damageScale;
    public int count, maxAlive;
}
