using System.Linq;
using NUnit.Framework;
using UnityEngine;

public sealed class SkillPassiveTests
{
    private sealed class Reload : ISceneReloader { public bool TryReloadActiveScene() => true; }
    private readonly Reload reload = new();
    private TestRunContext context;

    [SetUp]
    public void SetUp()
    {
        LabProfile.Switch(LabMode.Command, "stage_1_1", reload);
        context = new TestRunContext(files: new F15.ShopTestFiles());
        context.SetupParty(new[]{"sword"}, new[]{"shortbow"}, new[]{"firestaff"}, new[]{"relic"});
        context.Travel.ResetForStage();
    }

    [TearDown]
    public void TearDown()
    {
        LabProfile.Switch(LabMode.Main, null, reload);
        LabProfile.Returning = LabMode.Main;
        StageSelection.Clear();
    }

    private void Learn(params string[] ids)
    {
        foreach (string id in ids)
        {
            var row = context.ProgressService.Lab.PassivesByOrder.Single(p => p.id == id);
            context.Progress.Hero(row.characterId).passives.Add(new PassiveRank { id = id, rank = 1 });
        }
        context.CombatService.BeginPassiveZone(context.ProgressService);
    }

    private SkillCue[] Cues(string id) => context.CombatModel.SkillCues
        .Where(c => c.Kind == SkillCueKind.Passive && c.Id == id).ToArray();

    [Test]
    public void ReappliedMarkKeepsOneCueAndBurnFlashesOnlyOnDamageTicks()
    {
        Learn("markPrey", "burn");
        var enemy = context.AddMonster(32, Vector2.right * 30, 1000);
        var lena = context.Passives.Owner("lena");
        context.Passives.WeaponHit(lena, enemy, 10);
        context.Passives.WeaponHit(lena, enemy, 10);
        Assert.IsEmpty(Cues("markPrey"));
        for (int i = 0; i < 4; i++)
        {
            context.Passives.WeaponHit(lena, enemy, 10);
        }
        Assert.AreSame(enemy, Cues("markPrey").Single().Target);
        Assert.AreEqual(5f, Cues("markPrey").Single().Duration);
        context.Passives.WeaponHit(context.Passives.Owner("mira"), enemy, 10);
        context.Passives.Tick(.5f, (_, _) => Assert.Fail());
        Assert.IsEmpty(Cues("burn"));
        context.Passives.WeaponHit(context.Passives.Owner("mira"), enemy, 10);
        float damage = 0;
        context.Passives.Tick(.5f, (_, hit) => damage += hit);
        Assert.Positive(damage);
        Assert.AreSame(enemy, Cues("burn").Single().Target);
    }

    [Test]
    public void BarrierNamesBothRecipientsAndSurgeCountsRemainingReservations()
    {
        Learn("manaSurge", "manaBarrier");
        var mira = context.Passives.Owner("mira");
        var ally = context.Passives.Owner("bruno");
        ally.Hp = 1;
        context.Passives.LostHealth(ally);
        for (int i = 0; i < 6; i++)
        {
            context.Passives.Fire(mira);
        }
        CollectionAssert.AreEquivalent(new[]{ mira, ally }, Cues("manaBarrier").Select(c => c.Member));
        Assert.AreEqual(3, Cues("manaSurge").Single().Index);
        for (int remaining = 2; remaining >= 0; remaining--)
        {
            context.Passives.ReservePeriod(mira, 1);
            var cue = Cues("manaSurge").Single();
            Assert.AreSame(mira, cue.Member);
            Assert.AreEqual(remaining, cue.Index);
        }
    }

    [Test]
    public void SniperStanceSignalsOnlyWhenStationaryThresholdIsCrossed()
    {
        Learn("sniperStance");
        var lena = context.Passives.Owner("lena");
        context.Passives.Tick(1, null);
        Assert.IsEmpty(Cues("sniperStance"));
        context.Passives.Tick(1, null);
        context.Passives.Tick(3, null);
        Assert.AreSame(lena, Cues("sniperStance").Single().Member);
        lena.Position += Vector2.right;
        context.Passives.Tick(.1f, null);
        context.Passives.Tick(2, null);
        Assert.AreEqual(2, Cues("sniperStance").Length);
    }

    [Test]
    public void InterceptOnlyLinksRecipientsForTransferredDamage()
    {
        Learn("intercept");
        var bruno = context.Passives.Owner("bruno");
        var ally = context.Passives.Owner("bolt");
        ally.Position = bruno.Position + Vector2.right;
        context.PartyService.ApplyDamage(ally, 0);
        Assert.IsEmpty(Cues("intercept"));
        context.PartyService.ApplyDamage(ally, 5);
        var cue = Cues("intercept").Single();
        Assert.AreEqual(ally.Position, cue.From);
        Assert.AreEqual(bruno.Position, cue.To);
        Assert.AreSame(bruno, cue.Member);
    }
}
