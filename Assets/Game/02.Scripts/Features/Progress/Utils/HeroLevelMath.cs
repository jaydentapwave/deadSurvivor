public static class HeroLevelMath
{
    public static void AddExperience(HeroSaveData hero, int amount, HeroLevelData rules)
    {
        long exp = (long)hero.exp + amount;
        while (hero.level < rules.maxLevel && exp >= rules.expToNext[hero.level - 1])
        {
            exp -= rules.expToNext[hero.level - 1];
            hero.level++;
        }

        hero.exp = hero.level == rules.maxLevel ? 0 : (int)exp;
    }
}
