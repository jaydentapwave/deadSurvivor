using System;
using System.Collections.Generic;
using System.Linq;

[Serializable]
public sealed class LabRules
{
    public string stageId;
    public int zoneExp, expPerLevel, startSoulStones, choiceCount, maxRank, shopWeaponSlots, shopSupportSlots;
    public float weaponGradeStep;
    public float autoDecisionSeconds, autoHealRatio, autoClusterMeters, autoCombatHalfWidthMeters;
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

[Serializable]
public sealed class LabPassive
{
    public string id, characterId, kind, slot, iconSheet;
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

    public bool Free { get; }
    public LabCatalog(ResourceService resources) : this(resources, LabProfile.Rules) { }

    public LabCatalog(ResourceService resources, LabRuleSet rules)
    {
        Free = rules == LabRuleSet.Free;
        Rules = resources.LoadJson<LabRules>(Free ? "Data/Lab/classless_rules" : "Data/Lab/lab_rules");
        PassivesByOrder = resources.LoadJson<Passives>(Free ? "Data/Lab/classless_passives" : "Data/Lab/passives").entries.OrderBy(p => p.order).ToArray();
        _texts = resources.LoadJson<Texts>("Data/Localization/lab_texts").entries.ToDictionary(t => t.key, t => t.ko);
    }

    public string Text(string key, params object[] values) => string.Format(_texts[key], values);
    public string Effect(LabPassive skill, int ownedRank, Func<string, string> formatAmount = null)
    {
        string key = _texts.ContainsKey(skill.kind + ".amount") ? skill.kind + ".amount" : "percent.amount";
        string amount = Text(key, skill.values[ownedRank]);
        if (ownedRank > 0) amount = Text("rankChange", Text(key, skill.values[ownedRank - 1]), amount);
        return Text(skill.id + ".effect", formatAmount?.Invoke(amount) ?? amount, skill.everyCount, skill.seconds, skill.radiusMeters, skill.threshold, skill.retriggerSeconds);
    }

    internal bool HasLearnablePassive(HeroSaveData hero) => PassivesByOrder.Any(p =>
        !hero.passives.Any(rank => rank.id == p.id && rank.rank >= Rules.maxRank));

    public int Pending(HeroSaveData hero)
    {
        int taken = hero.passives.Sum(p => p.rank);
        int capacity = PassivesByOrder.Count(p => p.characterId == hero.characterId) * Rules.maxRank;
        return Math.Max(0, Math.Min(hero.level - 1, capacity) - taken);
    }

    public LabPassive[] Roll(int seed, HeroSaveData hero)
    {
        var available = PassivesByOrder.Where(p => p.characterId == hero.characterId &&
            !hero.passives.Any(rank => rank.id == p.id && rank.rank == Rules.maxRank)).ToArray();
        int owner = Array.FindIndex(Rules.startExp, entry => entry.characterId == hero.characterId);
        int draws = hero.passives.Sum(p => p.rank);
        var random = new Random(unchecked((seed * 16777619 ^ owner) * 16777619 ^ draws));
        int count = Math.Min(Rules.choiceCount, available.Length);
        for (int i = 0; i < count; ++i)
        {
            int j = random.Next(i, available.Length);
            (available[i], available[j]) = (available[j], available[i]);
        }
        return available.Take(count).ToArray();
    }

    public void RestoreRanks(HeroSaveData hero, List<PassiveRank> stored, List<string> warnings)
    {
        if (Free)
        {
            foreach (var group in (stored ?? new List<PassiveRank>()).Where(p => p != null &&
                PassivesByOrder.Any(row => row.id == p.id)).GroupBy(p => p.id))
                hero.passives.Add(new PassiveRank { id = group.Key, rank = (int)Math.Min(Rules.maxRank, group.Sum(p => (long)Math.Clamp(p.rank, 1, Rules.maxRank))) });
            return;
        }
        int budget = hero.level - 1;
        foreach (var entry in stored ?? new List<PassiveRank>())
        {
            if (entry == null || !PassivesByOrder.Any(p => p.id == entry.id && p.characterId == hero.characterId) ||
                hero.passives.Any(p => p.id == entry.id) || budget == 0)
            {
                warnings.Add(hero.characterId + " 스킬 복구");
                continue;
            }
            int rank = Math.Min(budget, Math.Clamp(entry.rank, 1, Rules.maxRank));
            if (entry.rank != rank) warnings.Add(entry.id + " 단계 복구");
            hero.passives.Add(new PassiveRank { id = entry.id, rank = rank });
            budget -= rank;
        }
    }
}
