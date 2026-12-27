using System;
using System.Collections.Generic;
using System.Linq;

[Serializable]
public sealed class LabRules
{
    public string stageId;
    public int zoneExp, expPerLevel, startSoulStones, choiceCount, maxRank, shopWeaponSlots, shopSupportSlots;
    public float weaponGradeStep;
    public float autoDecisionSeconds;
    public float commandDetectionMultiplier;
    public StartExperience[] startExp;
    public string[] heroOrder;
    public Stats baseStats, growth;
    [Serializable] public sealed class Stats { public int hp; public float atk, defense; }
    public ZoneBattle[] battles;

    [Serializable]
    public sealed class ZoneBattle
    {
        public string id;
        public float waveGapSeconds, entryInterval;
        public ZoneWave[] waves;
    }

    [Serializable]
    public sealed class StartExperience
    {
        public string characterId;
        public int exp, firstSkillLevel, skillInterval;

        public long NextSkillLevel(int level) => level < firstSkillLevel ? firstSkillLevel :
            (long)level + skillInterval - (level - firstSkillLevel) % skillInterval;
    }
    public StartExperience GrowthFor(string id) => Array.Find(startExp, row => row.characterId == id);
}

// 패시브 행은 단계당 점수, 무기 행은 전체 100 중 반영할 비율이다.
[Serializable]
public struct HeroAttributes
{
    public int str, dex, @int, wis, vit;

    internal bool ValidTotal(int expected) =>
        str >= 0 && dex >= 0 && @int >= 0 && wis >= 0 && vit >= 0 &&
        (long)str + dex + @int + wis + vit == expected;

    internal void Add(HeroAttributes gain, int rank)
    {
        str += gain.str * rank;
        dex += gain.dex * rank;
        @int += gain.@int * rank;
        wis += gain.wis * rank;
        vit += gain.vit * rank;
    }

    internal float BonusPercent(HeroAttributes weights) =>
        (str * weights.str + dex * weights.dex + @int * weights.@int + wis * weights.wis + vit * weights.vit) / 100f;
}

[Serializable]
public sealed class LabPassive
{
    public string id, characterId, kind, slot, iconSheet;
    public HeroAttributes gain;
    public string[] tags;
    public int order, everyCount;
    public float threshold, seconds, radiusMeters, retriggerSeconds;
    public float[] values;
}

public sealed class LabCatalog
{
    [Serializable] private sealed class Passives { public LabPassive[] entries; }
    [Serializable] private sealed class Texts { public TextEntry[] entries; }
    [Serializable] private sealed class TextEntry { public string key, ko; }

    public readonly LabRules Rules;
    public readonly LabPassive[] PassivesByOrder;
    private readonly Dictionary<string, string> _texts;

    public LabCatalog(ResourceService resources)
    {
        Rules = resources.LoadJson<LabRules>("Data/Lab/classless_rules");
        PassivesByOrder = resources.LoadJson<Passives>("Data/Lab/classless_passives").entries.OrderBy(p => p.order).ToArray();
        _texts = resources.LoadJson<Texts>("Data/Localization/lab_texts").entries.ToDictionary(t => t.key, t => t.ko);
    }

    public string Text(string key, params object[] values) => string.Format(_texts[key], values);

    internal string AttributeText(HeroAttributes stats, string format)
    {
        var parts = new List<string>(5);
        void Append(string key, int points)
        {
            if (points > 0 || format == "stats.total")
            {
                parts.Add(Text(format, Text(key), points));
            }
        }
        Append("stats.str", stats.str);
        Append("stats.dex", stats.dex);
        Append("stats.int", stats.@int);
        Append("stats.wis", stats.wis);
        Append("stats.vit", stats.vit);
        return string.Join("  ", parts);
    }

    public string Effect(LabPassive skill, int ownedRank, Func<string, string> formatAmount = null)
    {
        string key = _texts.ContainsKey(skill.kind + ".amount") ? skill.kind + ".amount" : "percent.amount";
        string amount = Text(key, skill.values[ownedRank]);
        if (ownedRank > 0) amount = Text("rankChange", Text(key, skill.values[ownedRank - 1]), amount);
        return Text(skill.id + ".effect", formatAmount?.Invoke(amount) ?? amount, skill.everyCount, skill.seconds, skill.radiusMeters, skill.threshold, skill.retriggerSeconds);
    }

    internal bool HasLearnablePassive(HeroSaveData hero) => PassivesByOrder.Any(p =>
        !hero.passives.Any(rank => rank.id == p.id && rank.rank >= Rules.maxRank));

    public void RestoreRanks(HeroSaveData hero, List<PassiveRank> stored, List<string> warnings)
    {
        foreach (var group in (stored ?? new List<PassiveRank>()).Where(p => p != null &&
            PassivesByOrder.Any(row => row.id == p.id)).GroupBy(p => p.id))
            hero.passives.Add(new PassiveRank { id = group.Key, rank = (int)Math.Min(Rules.maxRank, group.Sum(p => (long)Math.Clamp(p.rank, 1, Rules.maxRank))) });
    }
}
