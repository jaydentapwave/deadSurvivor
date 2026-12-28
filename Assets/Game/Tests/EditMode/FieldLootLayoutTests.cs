using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

internal sealed class FieldLootLayoutTests : ClasslessFixture
{
    [Test]
    public void FieldRewardsStayInOneRowAsThePlayerDistributesThem()
    {
        var view = ZoneMapPresenterTests.SceneView<UI_ShopView>();
        view.InitializeInspection();
        view.SetCaravan(null);
        string[] names = { "번개 완드", "철제 방패", "단궁", "투척 단검", "장검", "장궁" };
        var offers = names.Select(name => new ShopSlotDisplay
        {
            Label = name, PriceLabel = "일반", Role = "무기", Color = Color.white
        }).ToArray();
        string[] members = { "브루노", "레나", "미라", "볼트" };

        float threeCardWidth = 0;
        for (int count = offers.Length; count >= 0; count--)
        {
            view.UpdateUI(0, offers, members, 0, "", "", false, false, c.ProgressService.Lab);
            var cards = view.Slots.Where(slot => slot.gameObject.activeSelf).ToArray();
            Assert.AreEqual(count, cards.Length);
            Assert.AreEqual($"남은 장비 {count}", view.WalletText);
            if (count == 0) break;

            var row = cards.Select(card => (RectTransform)card.transform).ToArray();
            var next = (RectTransform)view.Leave.transform;
            Assert.Less(row[^1].anchorMax.x, next.anchorMin.x);
            Assert.GreaterOrEqual(row[0].anchorMin.x, .263f);
            Assert.LessOrEqual(row[^1].anchorMax.x, .594f);
            Assert.Less(row[0].anchorMin.y, next.anchorMin.y);
            Assert.Greater(row[0].anchorMax.y, next.anchorMax.y);
            Assert.Less(next.anchorMax.y, .5f);
            Assert.AreEqual(.263f + .594f, row[0].anchorMin.x + row[^1].anchorMax.x, .001f);
            if (count == 3) threeCardWidth = row[0].anchorMax.x - row[0].anchorMin.x;
            for (int i = 0; i < count; i++)
            {
                var label = cards[i].GetComponentsInChildren<Text>(true).Single();
                Assert.AreEqual(names[offers.Length - count + i], label.text);
                Assert.AreEqual(row[0].anchorMin.y, row[i].anchorMin.y);
                if (i > 0) Assert.Less(row[i - 1].anchorMax.x, row[i].anchorMin.x);
                if (count <= 3) Assert.AreEqual(threeCardWidth, row[i].anchorMax.x - row[i].anchorMin.x, .001f);
            }
            offers[offers.Length - count].Sold = true;
        }

        Assert.IsNull(view.Waiting);
        Assert.IsNull(view.transform.Find("ShopFeedback"));
        Assert.AreEqual(1f, view.Leave.image.color.a);
        Assert.AreEqual("fl_finish", view.Leave.image.sprite.name);
        Assert.IsTrue(view.Leave.image.raycastTarget);
    }
}
