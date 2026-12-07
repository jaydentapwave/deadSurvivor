using NUnit.Framework;
using UnityEngine;

public class StageLaneMathTests
{
    [TestCase(4, 2, 4, 2)] [TestCase(25, 1, 19, 1)]
    [TestCase(-9, -4, -9, -4)] [TestCase(-15, 8, -9, 4)]
    public void ClampIncludesEdgesAndCorners(float x, float z, float expectedX, float expectedZ)
    {
        var stage = new StageData { xMin = -20, xMax = 40, laneZMin = -8, laneZMax = 8 };
        var lane = StageLaneMath.FloorBounds(stage, 2, 1);
        Assert.AreEqual(new Vector2(expectedX, expectedZ), StageLaneMath.ClampToLane(new Vector2(x, z), lane));
    }
}
