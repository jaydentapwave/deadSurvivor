using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine.UI;

public class SkillButtonPresenterTests
{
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
        var presenter = new SkillButtonPresenter(c.Commands, c.CombatModel, c.CombatService, hud, c.PartyModel, atlas, c.RunModel);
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
