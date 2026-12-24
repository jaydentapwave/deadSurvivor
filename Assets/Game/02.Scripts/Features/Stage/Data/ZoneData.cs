using System;

[Serializable]
public class ZoneData
{
    public string id, kind, background;
    public int mapCol, mapRow;
    public int order;
    public float x, length, anchorX;
    // 생략한 구역은 런·생성 규칙의 기본 간격을 사용한다.
    public float waveGapSeconds, entryInterval;
    public string[] links;
    public ZoneReward reward;
    public ZoneWave[] waves;

    public float Anchor => x + (anchorX == 0 ? length * .5f : anchorX);
}

[Serializable]
public struct ZoneReward
{
    public int soulStones, shopBonusSlots;
}

[Serializable]
public class ZoneWave
{
    public ZoneEnemy[] enemies;
}

[Serializable]
public class ZoneEnemy
{
    public string monster, side;
    public int count;
    public float hpScale, damageScale, commandHpScale, commandDamageScale;
}
