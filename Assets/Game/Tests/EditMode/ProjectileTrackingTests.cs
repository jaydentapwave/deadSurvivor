using NUnit.Framework;
using UnityEngine;

// 사용자 플레이 의견(2026-12-01) "궁수가 쏘는 화살이 전혀 맞지 않는다": 걷는 적에게 쏜 화살이 맞아야 한다
public class ProjectileTrackingTests
{
    private const float StepSeconds = 1f / 60f;

    [TestCase(55f)]
    [TestCase(85f)]
    [TestCase(135f)]
    public void BowShotHitsTargetWalkingAcross(float monsterSpeed)
    {
        var bow = CombatTestItems.Action("t_bow_track", "projectile", 10, 1, 7, role: "궁수");
        var context = new TestRunContext(CombatTestItems.CreateRepository(bow), disableBasicAttack: true);
        var owner = context.SetupPartyByRole(bow.Id);
        var member = context.PartyModel.MemberList[owner];
        var target = context.AddMonster(1, member.Position + new Vector2(250f, -60f), 1000f);
        context.UseSkill(owner);
        Assert.IsTrue(WalkUntilHit(context, target, Vector2.up * monsterSpeed), $"speed {monsterSpeed}");
    }

    [Test]
    public void ArcherBasicAttackHitsTargetWalkingAway()
    {
        var context = new TestRunContext();
        var characterList = context.CharacterRepository.CharacterDataList;
        var equipped = new string[characterList.Count][];
        for (var i = 0; i < equipped.Length; i++)
        {
            equipped[i] = System.Array.Empty<string>();
        }

        context.SetupParty(equipped);
        PartyMember member = null;
        foreach (var partyMember in context.PartyModel.MemberList)
        {
            if (partyMember.CharacterId == "lena")
            {
                member = partyMember;
            }
            else
            {
                // 궁수 화살만 보도록 다른 대원은 쓰러진 상태로 둔다
                partyMember.Hp = 0f;
            }
        }

        Assert.IsNotNull(member);
        var target = context.AddMonster(1, member.Position + new Vector2(200f, 40f), 1000f);
        Assert.IsTrue(WalkUntilHit(context, target, new Vector2(30f, -60f)));
    }

    // 표적을 velocity로 걸리며 전투 걸음을 돌린다. 2초 안에 HP가 줄면 true
    private static bool WalkUntilHit(TestRunContext context, Monster target, Vector2 velocity)
    {
        for (var step = 0; step < 120; step++)
        {
            target.Position += velocity * StepSeconds;
            context.CombatService.Step(StepSeconds);
            if (target.Hp < 1000f)
            {
                return true;
            }
        }

        return false;
    }
}
