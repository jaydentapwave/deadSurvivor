using NUnit.Framework;

public class SideFacingMathTests
{
    [TestCase(false, 0, false)] [TestCase(true, 1, false)]
    [TestCase(false, -1, true)] [TestCase(true, .1f, true)] [TestCase(false, -.1f, false)]
    public void HorizontalMoveAndThreshold(bool previous, float dx, bool expected)
    {
        var facing = SideFacingMath.Facing(new SpriteFacing(FacingDirection.Right, previous), dx, .1f);
        Assert.AreEqual(FacingDirection.Right, facing.Direction);
        Assert.AreEqual(expected, facing.IsFlipped);
    }
}
