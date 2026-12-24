using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public class SkillButtonPresenterTests
{
    private sealed class Reload : ISceneReloader { public bool TryReloadActiveScene() => true; }

    [Test]
    public void AutoPortraitTracksTheEquippedSkillAndBlocksUnavailableInput()
    {
        var reload = new Reload();
        var scene = EditorSceneManager.OpenScene("Assets/Game/01.Scene/Main.unity");
        var hud = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<UI_BattleHudView>(true)).Single();
        LabProfile.Switch(LabMode.Auto, "stage_1_1", reload);
        try
        {
            var c = new TestRunContext(files: new F15.ShopTestFiles());
            c.RunService.DepartWithChoices(101, 1);
            using var atlas = new SpriteAtlasService(c.ResourceService);
            var presenter = new SkillButtonPresenter(c.Commands, c.CombatModel, c.CombatService, hud, c.PartyModel, atlas, c.RunModel, c.RunService);
            presenter.Initialize();
            hud.InitializeH1();
            presenter.LateTick();
            foreach (var card in hud.MemberStatusViews)
            {
                var skill = card.SkillButtonViews[0];
                Assert.IsTrue(skill.gameObject.activeSelf);
                Assert.AreEqual(((RectTransform)card.transform).rect.size, ((RectTransform)skill.transform).rect.size);
                Assert.IsFalse(card.BattleItemViews[0].transform.parent.gameObject.activeSelf);
            }

            var text = c.RunService.Lab;
            var healer = hud.MemberStatusViews[3].SkillButtonViews[0];
            var action = healer.transform.Find("SkillAction/ActionLabel").GetComponent<Text>();
            Assert.AreEqual(text.Text("skillNoTarget"), action.text);
            Assert.IsFalse(action.raycastTarget);
            Assert.IsTrue(healer.Button.interactable);
            c.PartyModel.MemberList[3].Hp -= 1;
            presenter.LateTick();
            Assert.AreEqual(text.Text("skillUse"), action.text);
            Assert.IsNotNull(healer.transform.Find("SkillAction/SkillWeapon").GetComponent<Image>().sprite);
            c.PartyModel.MemberList[3].Hp = c.PartyModel.MemberList[3].MaxHp;

            var view = hud.MemberStatusViews[1].SkillButtonViews[0];
            var rim = view.transform.Find("Icon").GetComponent<Image>();
            var slot = c.CombatModel.MemberStateList[1].SkillSlotList[0];
            void CheckReady(bool ready)
            {
                presenter.LateTick();
                Assert.AreEqual(ready, view.Button.interactable);
                Assert.AreEqual(ready, rim.enabled);
            }

            CheckReady(true);
            view.Button.onClick.Invoke();
            Assert.IsTrue(slot.IsSkillQueued);
            CheckReady(false);
            slot.IsSkillQueued = false;
            slot.LastPeriod = 5;
            slot.SkillCooldown = 3.5f;
            CheckReady(false);
            Assert.AreEqual("4", view.GetComponentInChildren<Text>(true).text);
            Assert.AreEqual(.7f, view.Fill, .001f);
            var state = view.transform.Find("SkillAction/ActionLabel").GetComponent<Text>();
            Assert.AreEqual(text.Text("skillCasting"), state.text);
            Assert.IsFalse(view.ShowingSkillName);
            slot.SkillHitCount++;
            CheckReady(false);
            Assert.AreEqual(text.Text("skillFired"), state.text);
            Assert.IsTrue(view.ShowingSkillName);
            Assert.AreEqual(slot.Item.Skill.Name, view.transform.Find("SkillNotice/SkillName").GetComponent<Text>().text);
            Assert.IsFalse(healer.ShowingSkillName);
            slot.SkillCooldown = 0;
            CheckReady(true);
            Assert.IsEmpty(view.GetComponentInChildren<Text>(true).text);
            Assert.IsFalse(view.ShowingSkillName);
            c.RunModel.SetPaused(true);
            CheckReady(false);
            c.RunModel.SetPaused(false);
            c.TravelModel.Begin(c.Stage.zones[1]);
            CheckReady(false);
            c.TravelModel.Enter(c.Stage.zones[1]);
            CheckReady(true);
            c.PartyModel.MemberList[1].Hp = 0;
            CheckReady(false);
            c.CombatModel.MemberStateList[1].SkillSlotList.Clear();
            presenter.LateTick();
            Assert.IsFalse(view.gameObject.activeSelf);
        }
        finally
        {
            LabProfile.Switch(LabMode.Main, null, reload);
            LabProfile.Returning = LabMode.Main;
            StageSelection.Clear();
        }
    }

    [TestCase(-1)]
    [TestCase(0)]
    [TestCase(2)]
    public void OnlySelectedCardsEquippedSkillsAppear(int selected)
    {
        var scene = EditorSceneManager.OpenScene("Assets/Game/01.Scene/Main.unity");
        var hud = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<UI_BattleHudView>(true)).Single();
        var c = new TestRunContext();
        c.RunService.StartRun(1, 0);
        using var atlas = new SpriteAtlasService(c.ResourceService);
        var presenter = new SkillButtonPresenter(c.Commands, c.CombatModel, c.CombatService, hud, c.PartyModel, atlas, c.RunModel, c.RunService);
        presenter.Initialize();
        if (selected >= 0) c.Command.Select(selected);
        presenter.LateTick();
        for (int i = 0; i < hud.MemberStatusViews.Count; i++)
        {
            Assert.AreEqual(i == selected, hud.MemberStatusViews[i].SkillButtonViews[0].gameObject.activeSelf);
            Assert.IsFalse(hud.MemberStatusViews[i].SkillButtonViews[1].gameObject.activeSelf);
        }
        if (selected < 0) return;
        var view = hud.MemberStatusViews[selected].SkillButtonViews[0];
        view.Button.onClick.Invoke();
        var slot = c.CombatModel.MemberStateList[selected].SkillSlotList[0];
        Assert.IsTrue(slot.IsSkillQueued);
        slot.LastPeriod = 5;
        slot.SkillCooldown = 2.5f;
        presenter.LateTick();
        Assert.AreEqual(.5f, view.Fill);
        Assert.AreEqual("3", view.GetComponentInChildren<Text>(true).text);
        c.PartyModel.MemberList[selected].Hp = 0;
        presenter.LateTick();
        Assert.IsFalse(view.Button.interactable);
    }
}
