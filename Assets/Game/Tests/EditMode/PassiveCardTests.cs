using NUnit.Framework;
using UnityEngine;

internal sealed class PassiveCardTests
{
    [Test]
    public void EveryOfferUsesMatchingArtAndShowsItsNextValue()
    {
        var resources = new ResourceService();
        var catalog = new LabCatalog(resources);
        foreach (var skill in catalog.PassivesByOrder)
        {
            var icon = resources.Load<Texture2D>("Art/PassiveCards/pc_art_" + skill.id);
            var frame = resources.Load<Texture2D>("Art/PassiveCards/pc_frame_" + skill.id);
            Assert.AreEqual(120, icon.width, skill.id);
            Assert.AreEqual(120, icon.height, skill.id);
            Assert.AreEqual(FilterMode.Point, icon.filterMode, skill.id);
            Assert.AreEqual(400, frame.width, skill.id);
            Assert.AreEqual(708, frame.height, skill.id);
            for (int rank = 0; rank < skill.values.Length; rank++)
            {
                string effect = LabPresenter.CardEffect(catalog, skill, rank);
                Assert.AreEqual(2, effect.Split('\n').Length, skill.id);
                string value = skill.values[rank].ToString("0.##");
                string shown = rank == 0 ? value : catalog.Text("rankChange", skill.values[rank - 1], value);
                StringAssert.Contains(shown, effect, skill.id);
                StringAssert.DoesNotContain("{", effect, skill.id);
            }
        }
    }

    [Test]
    public void HeavyStrikeAlsoShowsTheSlowWeaponBonusWhenUpgrading()
    {
        var catalog = new LabCatalog(new ResourceService());
        string effect = LabPresenter.CardEffect(catalog, catalog.Cards["heavy"], 1);
        StringAssert.Contains(catalog.Text("rankChange", 8, 12), effect);
        StringAssert.Contains(catalog.Text("rankChange", 24, 36), effect);
    }
}
