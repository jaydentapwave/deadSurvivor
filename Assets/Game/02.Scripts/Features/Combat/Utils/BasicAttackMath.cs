public static class BasicAttackMath
{
    public static float Range(BasicAttackData attack, CombatStats stats, float unit) =>
        attack.Range * unit * (1f + stats.Range);

    public static float Period(BasicAttackData attack, CombatStats stats) => attack.Interval / (1f + stats.Haste);

    public static float Power(BasicAttackData attack, CharacterData character, CombatStats stats, int level = 1) =>
        attack.Mode == "heal" ? attack.Power : attack.Power * HeroStatMath.Resolve(character, level).atk * (1f + stats.Attack);
}
