using NUnit.Framework;
using UnityEngine;

public class SideCameraMathTests
{
    [TestCase(1920, 1080, 31.897f)] [TestCase(2340, 1080, 31.897f)]
    [TestCase(2520, 1080, 31.897f)] [TestCase(2048, 1536, 42.535f)]
    public void DistanceAndProjectedGround(int width, int height, float expected)
    {
        float aspect = (float)width / height;
        float distance = SideCameraMath.Distance(TiltedCameraRig.DQDistance, 20, aspect);
        Assert.AreEqual(expected, distance, .01f);
        float shift = SideCameraMath.ScreenShift(15, distance, .95f, .41f);
        var rotation = Quaternion.Euler(15, 0, 0);
        var up = rotation * Vector3.up;
        var position = Vector3.up * .95f - rotation * Vector3.forward * distance + up * shift;
        var frame = new PerspectiveFrame(position, rotation, 20, aspect, height);
        Assert.DoesNotThrow(() => new FloorViewBounds(frame, 0));
        Assert.AreEqual(.41f * height, frame.Project(Vector3.zero).y, .5f);
        bool tablet = width == 2048;
        Assert.AreEqual(tablet ? .440f : .103f, shift, .001f);
        float cardHeight = (frame.Project(up * (56f / 48f)).y - frame.Project(Vector3.zero).y) / height;
        Assert.AreEqual(tablet ? .0773f : .1029f, cardHeight, .002f);
        Assert.AreEqual(tablet ? .2768f : .2231f, frame.Project(Vector3.back * 6).y / height, .005f);
        Assert.AreEqual(tablet ? .5114f : .5398f, frame.Project(Vector3.forward * 6).y / height, .005f);
    }

    [TestCase(-2, 40, 5)] [TestCase(44, 40, 35)] [TestCase(20, 40, 20)]
    [TestCase(1, 8, 4)] [TestCase(5, 40, 5)]
    public void FocusStopsAtVisibleEdge(float anchor, float end, float expected)
    {
        Assert.AreEqual(expected, SideCameraMath.FocusX(anchor, 0, end, 5));
    }
}
