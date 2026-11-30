using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class SideEntryMathTests
{
    [TestCase("left", 1, 1, 1)]
    [TestCase("right", 2, 1, 2)]
    [TestCase("both", 3, 1, 3)]
    [TestCase("both", 3, .5f, 2)]
    [TestCase("right", 3, 0, 0)]
    public void EntryIntervalAndScales(string side, int count, float scale, int expected)
    {
        var c = new TestRunContext();
        c.BeginWaveOnly(1, 101);
        var entry = new ZoneEnemy { monster = "slime", side = side, count = count, hpScale = 4, damageScale = 2 };
        var wave = new ZoneWave { enemies = new[] { entry } };
        c.MonsterService.BeginWave(wave, scale);
        Assert.AreEqual(expected, c.MonsterModel.SpawnTarget);
        for (int step = 1; step <= 40; step++)
        {
            c.MonsterService.TickSpawn(c.RunRules.SimStep);
            Assert.AreEqual(Mathf.Min(expected, 1 + (step - 1) / 18), c.MonsterModel.SpawnedCount);
        }
        int index = 0;
        foreach (var m in c.MonsterModel.MonsterList)
        {
            bool right = side == "right" || side == "both" && index % 2 == 0;
            Assert.AreEqual(right, m.Position.x > c.PartyModel.Center.x);
            Assert.AreEqual(m.Data.Hp * 4, m.MaxHp);
            Assert.AreEqual(m.Data.Damage * 2, m.Damage);
            Assert.That(m.Position.y * c.RunRules.UnitScale, Is.InRange(c.Stage.laneZMin + .8f, c.Stage.laneZMax - .8f));
            index++;
        }
    }

    [Test]
    public void SameSeedSameEntry()
    {
        Vector2[] Positions(int seed)
        {
            var c = new TestRunContext();
            c.Stage.zones[0].waves[1] = new ZoneWave { enemies = new[]
            {
                new ZoneEnemy { monster = "slime", count = 2, side = "both", hpScale = 1, damageScale = 1 },
                new ZoneEnemy { monster = "mushroom", count = 1, side = "right", hpScale = 1, damageScale = 1 }
            } };
            var wave = c.BeginWaveOnly(2, seed);
            c.SpawnWholeWave(wave);
            CollectionAssert.AreEqual(new[] { "slime", "slime", "mushroom" }, c.MonsterModel.MonsterList.Select(m => m.Data.Id));
            return c.MonsterModel.MonsterList.Select(m => m.Position).ToArray();
        }
        CollectionAssert.AreEqual(Positions(7), Positions(7));
        Assert.AreNotEqual(Positions(9)[0].y, Positions(7)[0].y);
    }
}
