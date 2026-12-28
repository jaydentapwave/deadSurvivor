using System.Linq;
using NUnit.Framework;

// AC3 — 등급·가방 규칙 규칙 파일 읽기(기획서 데이터 스키마)
public class BagDataLoadTests
{
    [Test]
    public void GradesAreFiveWithMultipliers()
    {
        var repository = new GradeRepository(new ResourceService());

        CollectionAssert.AreEqual(new[] { "common", "uncommon", "rare", "epic", "legendary" },
            repository.GradeDataList.Select(grade => grade.Id));
        CollectionAssert.AreEqual(new[] { "일반", "고급", "희귀", "영웅", "전설" }, repository.GradeDataList.Select(grade => grade.Name));
        CollectionAssert.AreEqual(new[] { 1f, 1.4f, 2f, 3f, 4.5f }, repository.GradeDataList.Select(grade => grade.Mult));
        CollectionAssert.AreEqual(new[] { "#aeb9bd", "#93d57c", "#76b9ef", "#c394f3", "#ffb75b" },
            repository.GradeDataList.Select(grade => grade.Color));
        Assert.AreEqual(4, repository.LastGrade);
    }

    [Test]
    public void BagRulesMatchSchema()
    {
        var rules = new BagRulesRepository(new ResourceService()).Rules;

        Assert.AreEqual(4, rules.BagWidth);
        Assert.AreEqual(4, rules.BagHeight);
        Assert.AreEqual((0, 0), (rules.StartCell.X, rules.StartCell.Y));
        Assert.AreEqual(0.05f, rules.AutoEquip.HpWeight, 1e-6f);
        Assert.AreEqual(0.1f, rules.AutoEquip.ShieldWeight, 1e-6f);
    }

    [TestCase(1, 1, "ring amulet crystal feather whetstone pierce")]
    [TestCase(1, 2, "throwingknife quiver rosary wand bell chalice")]
    [TestCase(2, 1, "gauntlet split")]
    [TestCase(1, 3, "sword mace scope shortbow")]
    [TestCase(1, 4, "firestaff meteorstaff spear longbow")]
    [TestCase(2, 2, "ironshield helmet hat lantern censer orb spellbook scripture relic starorb stormtome lighthammer axe chainmail leather robe vestment crossbow")]
    [TestCase(2, 3, "banner repeater harp")]
    [TestCase(2, 4, "greatsword")]
    public void FixedRectanglesMatchRolePlan(int width, int height, string ids)
    {
        var items = new ItemRepository(new ResourceService(), true);
        var expected = Enumerable.Range(0, width * height).Select(i => (i % width, i / width)).ToArray();
        foreach (var id in ids.Split(' '))
            CollectionAssert.AreEquivalent(expected, items.Get(id).Shape.Select(c => (c.X, c.Y)), id);
    }
}
