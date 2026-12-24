#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;

public static class TestCheatMath
{
    public const int SoulStonePack = 1000;
    public const int SoulStoneCheatCap = 99999;

    public static List<string> ReachableClearedStages(IEnumerable<RegionData> regions, Func<string, bool> hasStage)
        => regions.OrderBy(region => region.order).SelectMany(region => region.stages).TakeWhile(hasStage).ToList();

    public static int SoulStoneGrant(IEnumerable<ShopRulesData> tables)
    {
        long largest = tables.Select(table => (1L + table.slotCount) * table.buyPrices.Max()).DefaultIfEmpty().Max();
        return (int)Math.Min(largest, int.MaxValue);
    }

    public static int AddSoulStones(int current, int grant, int cap)
        => current >= cap ? current : (int)Math.Min(cap, (long)current + grant);
}
#endif
