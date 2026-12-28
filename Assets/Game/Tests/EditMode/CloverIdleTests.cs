using NUnit.Framework;
using UnityEngine;
using WindStudy;

public class CloverIdleTests
{
    [Test]
    public void LoopAndBlinksAreStaggered()
    {
        var clock = CloverIdle.Load();
        var counts = new int[4];
        for (int tick = 0; tick < 240; tick++)
        {
            int blinking = 0;
            for (int hero = 0; hero < 4; hero++)
            {
                int cel = clock.Cel(hero, tick);
                if ((cel & 3) != 0)
                {
                    counts[hero]++;
                    blinking++;
                }
                var p = clock.Offset(cel, 1);
                var q = clock.Offset(clock.Cel(hero, tick + 1), 1);
                Assert.LessOrEqual((p - q).sqrMagnitude, 10);
                Assert.AreEqual(cel, clock.Cel(hero, tick + 21600));
            }
            Assert.LessOrEqual(blinking, 1);
        }
        CollectionAssert.AreEqual(new[] { 12, 12, 12, 12 }, counts);
    }

    [Test]
    public void AllWardrobesKeepFeetPlantedDuringBreathingAndBlink()
    {
        var parts = new CloverParts();
        var output = new Texture2D(CloverParts.Width, CloverParts.Height, TextureFormat.RGBA32, false);
        try
        {
            var wardrobe = new CloverWardrobe(null);
            for (int look = 0; look < 256; look++)
            {
                for (int slot = 0; slot < 4; slot++)
                {
                    wardrobe.Cycle(0, slot, ((look >> (slot * 2)) & 3) - wardrobe.Get(0, slot));
                }
                parts.Render(wardrobe, 0, output, 16);
                var boots = output.GetPixels(0, 0, output.width, 80);
                parts.Render(wardrobe, 0, output, 38);
                Assert.IsTrue(System.Linq.Enumerable.SequenceEqual(boots, output.GetPixels(0, 0, output.width, 80)));
            }
            parts.Render(wardrobe, 0, output, 22);
            var blink = output.GetPixels(150, 435, 150, 55);
            parts.Render(wardrobe, 0, output, 24);
            Assert.IsFalse(System.Linq.Enumerable.SequenceEqual(blink, output.GetPixels(150, 435, 150, 55)));
        }
        finally
        {
            Object.DestroyImmediate(output);
        }
    }
}
