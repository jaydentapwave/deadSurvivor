using System.Globalization;

internal static class ItemEffectText
{
    internal static string GetModeText(ItemMode mode)
    {
        switch (mode)
        {
            case ItemMode.Melee:
                return "근접";
            case ItemMode.Sweep:
                return "휘두르기";
            case ItemMode.Projectile:
                return "투사체";
            case ItemMode.Explosion:
                return "폭발";
            case ItemMode.Chain:
                return "연쇄";
            case ItemMode.Heal:
                return "회복";
            case ItemMode.HealArea:
                return "범위 회복";
            default:
                return "지속 효과";
        }
    }

    internal static string GetTargetText(ItemBonusTarget target)
    {
        switch (target)
        {
            case ItemBonusTarget.Any:
                return "발동 아이템";
            case ItemBonusTarget.Attack:
                return "공격 발동";
            case ItemBonusTarget.Melee:
                return "근접";
            case ItemBonusTarget.Sweep:
                return "휘두르기";
            case ItemBonusTarget.Projectile:
                return "투사체";
            case ItemBonusTarget.Explosion:
                return "폭발";
            case ItemBonusTarget.Chain:
                return "연쇄";
            case ItemBonusTarget.Heal:
                return "회복";
            default:
                return "범위 회복";
        }
    }

    // 비율 효과(공격·방어·가속·사거리·반경)는 %, 그 밖은 값
    internal static string GetEffectText(ItemEffectKind kind, float value)
    {
        switch (kind)
        {
            case ItemEffectKind.Attack:
                return $"공격 +{P(value)}";
            case ItemEffectKind.Def:
                return $"방어 +{P(value)}";
            case ItemEffectKind.Hp:
                return $"최대 HP +{F(value)}";
            case ItemEffectKind.Heal:
                return $"자기 회복 {F(value)}";
            case ItemEffectKind.Haste:
                return $"가속 +{P(value)}";
            case ItemEffectKind.Range:
                return $"사거리 +{P(value)}";
            case ItemEffectKind.Radius:
                return $"폭발 반경 +{P(value)}";
            case ItemEffectKind.Shield:
                return $"보호막 {F(value)}";
            case ItemEffectKind.StartShield:
                return $"시작 보호막 {F(value)}";
            case ItemEffectKind.Pierce:
                return $"관통 {F(value)}";
            case ItemEffectKind.ExtraShots:
                return $"갈래 {F(value)}";
            case ItemEffectKind.Chain:
                return $"추가 연쇄 {F(value)}";
            case ItemEffectKind.Pulse:
                return $"파동 {F(value)}";
            case ItemEffectKind.Share:
                return "회복 나눔";
            default:
                return "";
        }
    }

    private static string P(float value) => (value * 100f).ToString("0.#", CultureInfo.InvariantCulture) + "%";

    private static string F(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
