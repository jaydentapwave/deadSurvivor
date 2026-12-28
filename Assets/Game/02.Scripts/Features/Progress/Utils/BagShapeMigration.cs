using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// v1 저장 중 모양 개정 전의 배낭만 변환한다. 원본은 미리보기와 실제 로드가 공유할 수 있다.
internal static class BagShapeMigration
{
    internal const int Revision = 2;

    internal static List<SavedItem> Migrate(int revision, List<SavedItem> source, Dictionary<string, ItemData> items,
        BagRulesData rules, List<SavedItem> overflow, List<string> warnings)
    {
        int width = rules.BagWidth;
        int height = rules.BagHeight;
        if (source == null || source.Count == 0 || width * height > 64)
        {
            return source;
        }

        var cells = new List<Vector2Int>();
        ulong Mask(int x, int y)
        {
            ulong mask = 0;
            foreach (var cell in cells)
            {
                if (x < 0 || y < 0 || x >= width - cell.x || y >= height - cell.y)
                {
                    return 0;
                }
                mask |= 1UL << ((y + cell.y) * width + x + cell.x);
            }
            return mask;
        }

        // 이미 맞는 배치는 유지한다. 구 배치가 손상됐을 때는 정상 항목까지 버리지 않는다.
        ulong current = 0;
        bool fits = true;
        foreach (var item in source)
        {
            if (item?.itemId == null || !items.TryGetValue(item.itemId, out var definition) || item.rotation != 0)
            {
                fits = false;
                break;
            }
            BagRules.GetCells(definition.Shape, 0, cells);
            var mask = Mask(item.x, item.y);
            if (mask == 0 || (mask & current) != 0)
            {
                fits = false;
                break;
            }
            current |= mask;
        }
        if (fits) return source;

        // 손상된 저장의 겹침을 풀 때 보조품이 마지막 공격 무기를 밀어내지 않게 한다.
        bool Attack(SavedItem s) => s?.itemId != null && items.TryGetValue(s.itemId, out var gear)
            && gear.Mode != ItemMode.Passive && !gear.IsHealMode;
        var valid = new List<SavedItem>();
        ulong previous = 0;
        foreach (var item in source.OrderByDescending(Attack))
        {
            ulong mask = 0;
            if (item?.itemId != null && items.TryGetValue(item.itemId, out var definition)
                && item.rotation >= 0 && item.rotation <= 3)
            {
                if (!LegacyCells(revision, item, cells))
                    BagRules.GetCells(definition.Shape, item.rotation, cells);
                mask = Mask(item.x, item.y);
            }
            if (mask == 0 || (previous & mask) != 0)
            {
                warnings.Add($"이전 배낭의 잘못된 장비 {item?.itemId}");
                continue;
            }
            valid.Add(item);
            previous |= mask;
        }
        source = valid.OrderBy(item => source.IndexOf(item)).ToList();

        // 첫 공격 무기는 남긴다. 같은 수를 담을 수 있으면 무기와 원래 위치를 우선한다.
        var order = source.OrderByDescending(Attack).ThenBy(s => items[s.itemId].Mode == ItemMode.Passive)
            .ThenByDescending(s => items[s.itemId].Shape.Count).ToArray();
        var options = new List<(ulong mask, int x, int y)>[order.Length];
        for (int i = 0; i < order.Length; i++)
        {
            var item = order[i];
            options[i] = new();
            BagRules.GetCells(items[item.itemId].Shape, 0, cells);
            for (int pos = -1; pos < width * height; pos++)
            {
                int x = pos < 0 ? item.x : pos % width;
                int y = pos < 0 ? item.y : pos / width;
                if (pos >= 0 && x == item.x && y == item.y) continue;
                ulong mask = Mask(x, y);
                if (mask != 0) options[i].Add((mask, x, y));
            }
        }

        var placed = new Dictionary<SavedItem, SavedItem>();
        var tried = new HashSet<(int, ulong, int)>();
        bool Pack(int index, ulong occupied, int spare)
        {
            if (index == order.Length)
            {
                return true;
            }
            if (!tried.Add((index, occupied, spare)))
            {
                return false;
            }
            var item = order[index];
            foreach (var option in options[index])
            {
                if ((occupied & option.mask) == 0 && Pack(index + 1, occupied | option.mask, spare))
                {
                    var copy = SavedItem.From(item.ToBagItem());
                    copy.rotation = 0;
                    copy.x = option.x;
                    copy.y = option.y;
                    placed.Add(item, copy);
                    return true;
                }
            }
            return spare > 0 && (index != 0 || !Attack(item)) && Pack(index + 1, occupied, spare - 1);
        }

        for (int spare = 0; spare <= order.Length; spare++)
        {
            if (Pack(0, 0, spare))
            {
                break;
            }
        }
        overflow.AddRange(source.Where(s => !placed.ContainsKey(s)));
        return source.Where(placed.ContainsKey).Select(s => placed[s]).ToList();
    }

    // 저장 당시의 점유 칸으로 유효성을 검사한다. '/'는 다음 줄이며 1은 장비가 있던 칸이다.
    private static bool LegacyCells(int revision, SavedItem item, List<Vector2Int> cells)
    {
        string layout = revision == 0 ? item.itemId switch
        {
            "firestaff" or "axe" or "banner" or "lantern" or "censer" => "10/10/11",
            "meteorstaff" or "wand" or "vestment" => "111",
            "quiver" => "11",
            "leather" or "robe" => "10/11",
            _ => null
        } : null;
        layout ??= item.itemId switch
        {
            "pierce" or "rosary" or "helmet" => "11",
            "throwingknife" or "sword" or "scope" or "shortbow" or "spear" or "greatsword" or "longbow" or "repeater" => "111",
            "wand" or "meteorstaff" => "1/1/1",
            "mace" or "chalice" or "harp" => "11/11",
            "gauntlet" or "split" or "bell" => "10/11",
            "hat" or "relic" or "chainmail" or "leather" or "robe" or "vestment" or "crossbow" => "111/010",
            "axe" or "banner" => "11/10/10",
            _ => null
        };
        if (layout == null) return false;
        cells.Clear();
        var rows = layout.Split('/');
        for (int y = 0; y < rows.Length; y++)
        {
            for (int x = 0; x < rows[y].Length; x++)
            {
                if (rows[y][x] == '1') cells.Add(new Vector2Int(x, y));
            }
        }
        for (int turn = 0; turn < item.rotation; turn++)
        {
            int bottom = cells.Max(c => c.y);
            for (int i = 0; i < cells.Count; i++)
            {
                cells[i] = new Vector2Int(bottom - cells[i].y, cells[i].x);
            }
        }
        return true;
    }
}
