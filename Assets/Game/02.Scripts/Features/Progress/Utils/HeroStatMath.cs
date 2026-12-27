public static class HeroStatMath
{
    public static (int hp, float atk, float def) Resolve(CharacterData data, int level)
    {
        if (LabProfile.Free) return Expedition(LabProfile.FreeRules, level);
        if (level == 1)
        {
            return (data.Hp, data.Atk, data.Def);
        }

        var gain = data.LevelUp;
        return (data.Hp + gain.hp * (level - 1), data.Atk + gain.atk * (level - 1), data.Def + gain.def * (level - 1));
    }

    internal static (int hp, float atk, float def) Expedition(LabRules rules, int level)
    {
        int n = level - 1;
        return (rules.baseStats.hp + n * rules.growth.hp, rules.baseStats.atk + n * rules.growth.atk,
            rules.baseStats.defense + n * rules.growth.defense);
    }
}
