using UnityEngine;

public enum SkillCueKind { Cast, Release, Impact, Taunt, Heal, Chain, Passive }

// 전투가 확정한 연출 정보. 좌표와 반경은 전투 바닥 단위, 시간은 전투 시계의 초.
public sealed class SkillCue
{
    public SkillCueKind Kind;
    public bool IsBasicWeapon;
    public string Id;
    public Vector2 From, To;
    public float Radius, Age, Duration;
    public int Index;
    public PartyMember Member;
    public Monster Target;
    public BattleItemSlot Slot;

    public float AreaTauntRadius, HalfAngle;
    public float HealthBefore, HealthAfter;
    public float Amount, RefundEndRatio;
    public string WeaponId;
}
