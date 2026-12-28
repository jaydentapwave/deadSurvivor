using NUnit.Framework;
using WindStudy;

public sealed class CloverWardrobeTests
{
    [TestCase(null)]
    [TestCase("123")]
    [TestCase("0000111122223334")]
    [TestCase("0000111122223333 ")]
    public void InvalidPreferenceUsesDefault(string data)
    {
        Assert.AreEqual(CloverWardrobe.DefaultLook, new CloverWardrobe(data).Draft);
    }

    [Test]
    public void AllCombinationsAreIndependent()
    {
        for (int i = 0; i < 256; i++)
        {
            var model = new CloverWardrobe(null);
            for (int slot = 0; slot < 4; slot++)
            {
                int value = (i >> (slot * 2)) & 3;
                for (int n = 0; n < value; n++)
                {
                    model.Cycle(0, slot, 1);
                }
            }
            var restored = new CloverWardrobe(model.Draft);
            for (int slot = 0; slot < 4; slot++)
            {
                Assert.AreEqual((i >> (slot * 2)) & 3, restored.Get(0, slot));
            }
            Assert.AreEqual("111122223333", restored.Draft.Substring(4));
        }
    }

    [Test]
    public void CancelAndResetAreScoped()
    {
        var model = new CloverWardrobe(null);
        model.Cycle(0, 0, -1);
        model.Cycle(3, 3, 1);
        Assert.AreEqual("3000111122223330", model.Draft);
        model.Apply();
        model.ResetHero(0);
        Assert.AreEqual("0000111122223330", model.Draft);
        model.Cancel();
        Assert.AreEqual("3000111122223330", model.Draft);
    }
}
