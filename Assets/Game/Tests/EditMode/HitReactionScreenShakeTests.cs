using NUnit.Framework;
using UnityEngine;

public class HitReactionScreenShakeTests
{
    [TestCase(540, 2)]
    [TestCase(1080, 4)]
    [TestCase(1536, 6)]
    public void PerspectiveOffsetReturnsRequestedScreenPixels(int height, int expected)
    {
        var frame = new PerspectiveFrame(new Vector3(0, 8, -30), Quaternion.Euler(18, 0, 0), 20, 16f / 9f, height);
        var anchor = new Vector3(1, 1, 3);
        var pixels = ShakeMath.GetScreenPixels(1, 1, 2, 0, height);
        var difference = frame.Project(anchor + frame.PixelOffset(anchor, pixels)) - frame.Project(anchor);
        Assert.AreEqual(expected, difference.x, .5);
        Assert.AreEqual(expected, difference.y, .5);
    }
}
