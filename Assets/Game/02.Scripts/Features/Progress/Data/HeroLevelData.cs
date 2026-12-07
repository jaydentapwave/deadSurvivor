using System;

[Serializable]
public sealed class HeroLevelData
{
    public int maxLevel;
    public int[] expToNext;
    public int expPerKill;
}

[Serializable]
public sealed class HeroLevelGain
{
    public int hp;
    public float atk;
    public float def;
}
