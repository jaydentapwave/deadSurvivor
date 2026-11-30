public static class BasicAttackMath
{
    public static float Range(BasicAttackData attack, CombatStats stats, float unit) =>
        attack.Range * unit * (1f + stats.Range);

    public static float Period(BasicAttackData attack, CombatStats stats) => attack.Interval / (1f + stats.Haste);

    public static float Power(BasicAttackData attack, CharacterData character, CombatStats stats) =>
        attack.Mode == "heal" ? attack.Power : attack.Power * character.Atk * (1f + stats.Attack);
}
