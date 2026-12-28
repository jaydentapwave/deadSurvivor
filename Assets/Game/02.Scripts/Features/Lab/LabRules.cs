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
    public string[] heroOrder, offerItems;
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
    public string weapon;
    public int family;
    public string[] tags, requires, links;
    public int order, everyCount;
    public float threshold, seconds, radiusMeters, retriggerSeconds;
    public float[] values;
}

public sealed class LabCatalog
{
    [Serializable] private sealed class Passives { public LabPassive[] entries; public Hand[] hands; }
    [Serializable] private sealed class Texts { public TextEntry[] entries; }
    [Serializable] private sealed class TextEntry { public string key, ko; }

    [Serializable] private sealed class Hand { public string path; public string[] cards; }
    internal readonly Dictionary<string, string[]> Hands;
    internal readonly Dictionary<string, LabPassive> Cards;
    public readonly LabRules Rules;
    public readonly LabPassive[] PassivesByOrder;
    private readonly Dictionary<string, string> _texts;

    public LabCatalog(ResourceService resources)
    {
        Rules = resources.LoadJson<LabRules>("Data/Lab/classless_rules");
        var table = resources.LoadJson<Passives>("Data/Lab/classless_passives");
        Hands = table.hands.ToDictionary(h => h.path, h => h.cards);
        Cards = table.entries.ToDictionary(p => p.id);
        PassivesByOrder = table.entries.OrderBy(p => p.order).ToArray();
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

    internal bool ValidLoadout(HeroSaveData hero, IReadOnlyList<string> cards) =>
        cards.Count == Math.Min(3, hero.passives.Count) && cards.Distinct().Count() == cards.Count &&
        cards.All(id => hero.passives.Any(p => p.id == id) && MeetsRequirements(id, cards));

    internal bool MeetsRequirements(string id, IReadOnlyList<string> cards) =>
        Cards[id].requires.Length == 0 || Cards[id].requires.Any(cards.Contains);

    internal bool HasLearnablePassive(HeroSaveData hero) => PassivesByOrder.Any(p =>
        !hero.passives.Any(rank => rank.id == p.id && rank.rank >= Rules.maxRank));

    public void RestoreRanks(HeroSaveData hero, List<PassiveRank> stored, List<string> warnings)
    {
        foreach (var group in (stored ?? new List<PassiveRank>()).Where(p => p != null &&
            PassivesByOrder.Any(row => row.id == p.id)).GroupBy(p => p.id))
            hero.passives.Add(new PassiveRank { id = group.Key, rank = (int)Math.Min(Rules.maxRank, group.Sum(p => (long)Math.Clamp(p.rank, 1, Rules.maxRank))) });
    }
}
