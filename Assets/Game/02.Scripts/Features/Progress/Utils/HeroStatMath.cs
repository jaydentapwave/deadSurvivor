public static class HeroStatMath
{
    public static (int hp, float atk, float def) Resolve(CharacterData data, int level)
    {
        if (level == 1)
        {
            return (data.Hp, data.Atk, data.Def);
        }

        var gain = data.LevelUp;
        return (data.Hp + gain.hp * (level - 1), data.Atk + gain.atk * (level - 1), data.Def + gain.def * (level - 1));
    }
}
