using System;
using System.Collections.Generic;
using System.Linq;

public static class ShopRollMath
{
    public static int WeightedGrade(int value, int[] weights)
    {
        for (int i = 0; i < weights.Length; i++)
        {
            if (value < weights[i])
            {
                return i;
            }

            value -= weights[i];
        }

        throw new ArgumentOutOfRangeException(nameof(value));
    }

    public static List<ShopSlot> Roll(int seed, ShopRulesData rules, int bonus, IEnumerable<string> roles, IEnumerable<ItemData> catalog, HashSet<string> legendary, int? slotCount = null)
    {
        var random = new Random(unchecked(seed * 31 + 17));
        var pool = catalog.Where(i => !legendary.Contains(i.Id)).OrderBy(i => i.Id, StringComparer.Ordinal).ToList();
        var slots = new List<ShopSlot>();
        void Pick(List<ItemData> eligible)
        {
            var item = eligible[random.Next(eligible.Count)];
            pool.Remove(item);
            slots.Add(new ShopSlot { ItemId = item.Id });
        }

        void Grade(ShopSlot slot, int[] weights)
        {
            slot.Grade = WeightedGrade(random.Next(weights.Sum()), weights);
            slot.Price = rules.buyPrices[slot.Grade];
        }

        foreach (string role in roles)
        {
            var eligible = pool.Where(i => i.Role == role).ToList();
            if (eligible.Count > 0 && slots.Count < (slotCount ?? rules.slotCount))
            {
                Pick(eligible);
            }
        }

        while (slots.Count < (slotCount ?? rules.slotCount) && pool.Count > 0)
        {
            Pick(pool);
        }

        foreach (var slot in slots)
        {
            Grade(slot, rules.gradeWeights);
        }

        for (int i = 0; i < bonus && pool.Count > 0; i++)
        {
            Pick(pool);
            var slot = slots[slots.Count - 1];
            slot.Bonus = true;
            Grade(slot, rules.bonusGradeWeights);
        }

        return slots;
    }
}
