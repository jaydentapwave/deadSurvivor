using System.Collections.Generic;
using System.Linq;

public static class SquadRules
{
    public static bool CanDepart(int count, int min, int max) => count >= min && count <= max;

    public static List<string> Restore(IReadOnlyList<string> saved, IReadOnlyList<string> order, int min, int max, out bool repaired)
    {
        max = System.Math.Min(order.Count, max);
        if (saved == null || saved.Count == 0)
        {
            repaired = false;
            return order.Take(max).ToList();
        }
        var valid = order.Where(saved.Contains).ToList();
        repaired = valid.Count != saved.Count || !CanDepart(valid.Count, min, max);
        return CanDepart(valid.Count, min, max) ? valid : order.Take(max).ToList();
    }

    public static string Toggle(List<string> selected, IReadOnlyList<string> order, string id, int min, int max)
    {
        if (!order.Contains(id)) return "";
        if (selected.Contains(id))
        {
            if (selected.Count <= min) return $"최소 {min}명";
            selected.Remove(id);
        }
        else
        {
            max = System.Math.Min(max, order.Count);
            if (selected.Count >= max) return $"최대 {max}명";
            selected.Insert(order.TakeWhile(key => key != id).Count(selected.Contains), id);
        }
        return "";
    }
}
