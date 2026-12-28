using System.Linq;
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

internal sealed class ExpeditionProjectileTrackingTests : ClasslessFixture
{
    private const float Step = 1f / 30f;

    private Monster Launch(string weapon, bool withSkill = false)
    {
        Start();
        c.SetupParty(new[] { weapon });
        c.Travel.ResetForStage();
        var slot = c.CombatModel.MemberStateList[0].AutoWeapons.Single();
        if (!withSkill)
        {
            slot.SkillCooldown = 30;
        }
        var target = c.AddMonster(701, c.PartyModel.MemberList[0].Position + Vector2.right * 220, 1000);
        for (int i = 0; i < 30 && c.CombatModel.ProjectileList.Count == 0; i++)
        {
            c.CombatService.Step(Step);
        }
        Assert.IsNotEmpty(c.CombatModel.ProjectileList);
        slot.AttackCooldown = 30;
        foreach (var shot in c.CombatModel.ProjectileList)
        {
            Assert.AreSame(target, shot.Target);
            Assert.Zero(shot.Traveled);
            Assert.AreEqual(1320f, shot.Speed);
        }
        return target;
    }

    [TestCase("shortbow", 4)]
    [TestCase("throwingknife", 5)]
    public void AllShotsHitOnLaunchDistanceWithoutTurningOrInterception(string weapon, int count)
    {
        var target = Launch(weapon, true);
        var shots = c.CombatModel.ProjectileList.ToArray();
        Assert.AreEqual(count, shots.Length);
        var origin = c.PartyModel.MemberList[0].Position;
        var blocker = c.AddMonster(702, origin + Vector2.right * 100, 1000);
        var aim = target.Position;
        target.Position = origin + Vector2.up * (shots.Max(s => s.Range) + 20);
        c.StepCombat(4, Step);
        Assert.AreEqual(1000, target.Hp);
        foreach (var shot in shots)
        {
            Assert.AreEqual(aim, shot.TargetPosition);
            Assert.AreEqual(176f, shot.Traveled, .001f);
            Assert.Less(Vector2.Distance(origin + shot.Direction * 176f, shot.Position), .001f);
            Assert.Greater(shot.Direction.x, .95f);
        }
        c.CombatService.Step(Step);
        Assert.AreEqual(1000 - shots.Sum(s => s.Damage), target.Hp, .001f);
        c.StepCombat(12, Step);
        Assert.AreEqual(1000 - shots.Sum(s => s.Damage), target.Hp, .001f);
        Assert.AreEqual(1000, blocker.Hp);
        Assert.IsEmpty(c.CombatModel.ProjectileList);
    }

    [Test]
    public void FireballsHitOriginalTargetAndSplashAtFixedPoint()
    {
        var target = Launch("firestaff", true);
        var shots = c.CombatModel.ProjectileList.ToArray();
        Assert.AreEqual(2, shots.Length);
        var aim = target.Position;
        target.Position += Vector2.up * 175;
        var inner = c.AddMonster(702, aim + Vector2.right * 74, 1000);
        var outer = c.AddMonster(703, aim + Vector2.right * 76, 1000);
        var movedNeighbor = c.AddMonster(704, target.Position + Vector2.up, 1000);
        c.StepCombat(4, Step);
        Assert.AreEqual(1000, target.Hp);
        c.CombatService.Step(Step);
        Assert.AreEqual(1000 - shots.Sum(s => s.Damage), target.Hp, .001f);
        Assert.AreEqual(target.Hp, inner.Hp);
        Assert.AreEqual(1000 - shots.Single(s => s.SkillId != null).Damage, outer.Hp, .001f);
        Assert.AreEqual(1000, movedNeighbor.Hp);
        Assert.AreEqual(2, c.CombatModel.BurstList.Count(b => b.Kind == BurstEffectKind.Explosion && b.Position == aim));
    }

    [Test]
    public void WandWaitsForLaunchDistanceEvenWhenTargetMovesCloser()
    {
        var target = Launch("wand");
        var shot = c.CombatModel.ProjectileList.Single();
        target.Position = shot.Position + Vector2.up * 15;
        var chained = c.AddMonster(702, target.Position + Vector2.up * 60, 1000);
        c.StepCombat(4, Step);
        Assert.AreEqual(1000, target.Hp);
        Assert.AreEqual(1000, chained.Hp);
        c.CombatService.Step(Step);
        Assert.AreEqual(1000 - shot.Damage, target.Hp, .001f);
        Assert.AreEqual(target.Hp, chained.Hp);
        Assert.IsEmpty(c.CombatModel.ProjectileList);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void InvalidTargetDoesNotRedirectToAnotherEnemy(bool dead)
    {
        var target = Launch("shortbow");
        var other = c.AddMonster(702, target.Position, 1000);
        target.Hp = dead ? 0 : 1000;
        target.IsEnteringFromBottom = !dead;
        c.StepCombat(5, Step);
        Assert.IsEmpty(c.CombatModel.ProjectileList);
        Assert.AreEqual(1000, other.Hp);
        Assert.AreEqual(dead ? 0 : 1000, target.Hp);
    }
}
