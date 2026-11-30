using NUnit.Framework;
using UnityEngine;

public class CommandPickMathTests
{
    private static CommandCapsule Body(float x, int id, bool monster = false) =>
        new(new Vector2(x, 0), new Vector2(x, 20), id, monster);

    [TestCase(1f, 0)] [TestCase(5f, 0)] [TestCase(5.01f, -1)]
    public void PickMemberClosedRadius(float x, int expected) =>
        Assert.AreEqual(expected, CommandPickMath.PickMember(new[] {Body(0,0)}, new Vector2(x,10),5));

    [TestCase(2f, 1)] [TestCase(1f, 0)]
    public void OverlapAndTies(float x, int expected) =>
        Assert.AreEqual(expected, CommandPickMath.PickMember(new[] {Body(0,0), Body(2,1)}, new Vector2(x,10),5));

    [TestCase(9.99f,false,false,CommandPreview.Tap)]
    [TestCase(10f,false,false,CommandPreview.Move)]
    [TestCase(20f,true,false,CommandPreview.Cancel)]
    [TestCase(30f,false,false,CommandPreview.Attack)]
    [TestCase(40f,false,false,CommandPreview.Cancel)]
    [TestCase(50f,false,true,CommandPreview.Heal)]
    [TestCase(50f,false,false,CommandPreview.Guard)]
    [TestCase(60f,false,false,CommandPreview.Attack)]
    public void ResolveRelease(float x, bool ui, bool heal, CommandPreview expected)
    {
        var bodies = new[] { Body(30,7,true), Body(60,8,true), Body(40,0), Body(50,1), Body(60,2) };
        Assert.AreEqual(expected, CommandPickMath.ResolveRelease(bodies, Vector2.zero, new Vector2(x,0),10,2,ui,0,
            heal ? CommandKind.Heal : CommandKind.Guard, out _));
    }

    [TestCase(3,4,3,4)] [TestCase(-1,12,0,10)] [TestCase(15,-2,10,0)] [TestCase(0,10,0,10)]
    public void ClampToZone(int x,int z,int expectedX,int expectedZ) =>
        Assert.AreEqual(new Vector2(expectedX,expectedZ),CommandPickMath.ClampToZone(new Vector2(x,z),new Rect(0,0,10,10)));
}
