using System.Linq;
using NUnit.Framework;

// 데이터 파일이 게임 형식으로 읽히는지(기획서 데이터 스키마)
public class DataLoadTests
{
    [Test]
    public void CharactersLoadInOrderWithStartItems()
    {
        var context = new TestRunContext();
        var characters = context.CharacterRepository.CharacterDataList;

        CollectionAssert.AreEqual(new[] { "bruno", "lena", "mira", "bolt" }, characters.Select(c => c.Id).ToArray());
        CollectionAssert.AreEqual(new[] { "브루노", "레나", "미라", "볼트" }, characters.Select(c => c.Name).ToArray());
        CollectionAssert.AreEqual(new[] { 400, 110, 140, 120 }, characters.Select(c => c.Hp).ToArray());
        CollectionAssert.AreEqual(new[] { "근접", "원거리", "원거리", "회복" }, characters.Select(c => c.SquadRole));
        foreach (var character in characters)
        {
            Assert.IsNotNull(context.ItemRepository.Get(character.StartItem), character.Id);
        }

        Assert.AreEqual("화염 지팡이", context.ItemRepository.Get("firestaff").Name);
    }

    [Test]
    public void RunRulesAndPlaceholderCombatLoad()
    {
        var context = new TestRunContext();

        Assert.AreEqual(1f / 30f, context.RunRules.SimStep, 1e-6f);
        CollectionAssert.AreEqual(new[] { 1f, 2f }, context.RunRules.SpeedOptions.ToArray());
        Assert.GreaterOrEqual(context.RunRules.SquadMinSize, 2);
        Assert.GreaterOrEqual(context.RunRules.SquadMaxSize, context.RunRules.SquadMinSize);
        Assert.AreEqual(64, context.RunRules.FieldCells);
        Assert.AreEqual(0.6f, context.MonsterRepository.SpawnRules.EntryInterval);
        Assert.AreEqual(2f, context.RunRules.WaveGapSeconds);
        Assert.AreEqual(70f, context.MonsterRepository.SpawnRules.SpawnMargin);
    }
}
