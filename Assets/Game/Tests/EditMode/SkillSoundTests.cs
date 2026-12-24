using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class SkillSoundTests
{
    [TestCase("sword axe greatsword spear mace", "Bruno")]
    [TestCase("shortbow crossbow longbow repeater throwingknife", "Lena")]
    [TestCase("firestaff wand meteorstaff starorb stormtome", "Mira")]
    [TestCase("relic censer chalice harp lighthammer", "Bolt")]
    public void EachWeaponHasDistinctTuningForAllThreeBeats(string weaponIds, string expectedHero)
    {
        var pitches = new HashSet<float>();
        var gains = new HashSet<float>();
        foreach (var id in weaponIds.Split(' '))
        {
            foreach (var kind in new[] { SkillCueKind.Cast, SkillCueKind.Release, SkillCueKind.Impact })
            {
                var cue = new SkillCue { Id = id, Kind = kind };
                Assert.IsTrue(SkillSoundPresenter.TryGetSound(cue, out var hero, out var beat, out var pitch, out var gain));
                Assert.AreEqual(expectedHero, hero.ToString());
                Assert.AreEqual(kind.ToString(), beat.ToString());
                if (kind == SkillCueKind.Release)
                {
                    Assert.IsTrue(pitches.Add(pitch), id);
                    Assert.IsTrue(gains.Add(gain), id);
                }
            }
        }
    }

    [Test]
    public void EveryPassiveUsesItsOwnersQuietChannelEvenWhenReceivedByAnotherHero()
    {
        var catalog = new LabCatalog(new ResourceService());
        foreach (var passive in catalog.PassivesByOrder)
        {
            var cue = new SkillCue { Kind = SkillCueKind.Passive, Id = passive.id };
            Assert.IsTrue(SkillSoundPresenter.TryGetSound(cue, out var hero, out var beat, out _, out _), passive.id);
            Assert.AreEqual(passive.characterId, hero.ToString().ToLowerInvariant());
            Assert.AreEqual(SkillSoundPresenter.Beat.Passive, beat);
        }
    }

    [Test]
    public void CastNotificationSurvivesExpirationWithinOneRenderFrame()
    {
        var model = new CombatModel();
        int notifications = 0;
        model.SkillCueAdded += cue => notifications++;
        model.Cue(SkillCueKind.Cast, "sword", Vector2.zero, Vector2.right, duration: .02f);
        model.StepCues(.04f);
        Assert.IsEmpty(model.SkillCues);
        Assert.AreEqual(1, notifications);
    }

    [TestCase(SkillCueKind.Chain, "wand", true)]
    [TestCase(SkillCueKind.Heal, "relic", true)]
    [TestCase(SkillCueKind.Taunt, "sword", false)]
    public void HitCuesUseActualContact(SkillCueKind kind, string id, bool audible)
    {
        var cue = new SkillCue { Kind = kind, Id = id };
        Assert.AreEqual(audible, SkillSoundPresenter.TryGetSound(cue, out _, out var beat, out _, out _));
        if (audible)
        {
            Assert.AreEqual(SkillSoundPresenter.Beat.Impact, beat);
        }
    }
}
