using System;

[Serializable]
public sealed class ShopRulesData
{
    public string id;
    public int slotCount;
    public int[] gradeWeights;
    public int[] bonusGradeWeights;
    public int[] buyPrices;
    public float sellRatio;
    public int soulStonesPerKill;
    public int soulStonesPerBossKill;
}
