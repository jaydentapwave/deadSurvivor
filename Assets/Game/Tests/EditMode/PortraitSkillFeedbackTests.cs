using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public class PortraitSkillFeedbackTests
{
    private sealed class Reload : ISceneReloader
    {
        public bool TryReloadActiveScene() => true;
    }

    [Test]
    public void PortraitShowsNoTargetOnItsCardAndClipsHealingToRemainingHp()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Game/01.Scene/Main.unity");
        var hud = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<UI_BattleHudView>(true)).Single();
        var reload = new Reload();
        LabProfile.Switch(LabMode.Auto, "stage_1_1", reload);
        try
        {
            hud.InitializeH1();
            var card = hud.MemberStatusViews[1];
            var skill = card.SkillButtonViews[0];
            var noTargetText = new LabCatalog(new ResourceService()).Text("skillNoTarget");
            skill.OnSkillQueued();
            skill.UpdateUI(null, null, false, true, 0, 0, true, true, SkillRejectReason.NoTarget, noTargetText: noTargetText);
            Assert.That(skill.GetComponentInChildren<Text>(true).text, Is.EqualTo(noTargetText));
            Assert.That(skill.Button.interactable, Is.True);

            skill.OnSkillQueued();
            skill.UpdateUI(null, null, false, true, 3, .6f, true, true, SkillRejectReason.None, .2f, .4f);
            Assert.That(skill.GetComponentInChildren<Text>(true).text, Is.EqualTo("3"));
            Assert.That(skill.transform.Find("InputRim").GetComponent<Image>().enabled, Is.True);
            var refund = skill.GetComponentsInChildren<Image>(true).Single(image => image.name == "CooldownRefund");
            Assert.That(refund.rectTransform.anchorMin.x, Is.EqualTo(.2f).Within(.001f));
            Assert.That(refund.rectTransform.anchorMax.x, Is.EqualTo(.4f).Within(.001f));

            card.UpdateUI("", 62f, 100f, true, null, healFrom: .42f, healTo: .7f, healAlpha: 1);
            var heal = card.GetComponentsInChildren<Image>(true).Single(image => image.name == "HealGain");
            Assert.That(heal.enabled, Is.True);
            Assert.That(heal.rectTransform.anchorMin.x, Is.EqualTo(.42f).Within(.001f));
            Assert.That(heal.rectTransform.anchorMax.x, Is.EqualTo(.62f).Within(.001f));
            card.UpdateUI("", 35f, 100f, true, null, healFrom: .42f, healTo: .7f, healAlpha: 1);
            Assert.That(heal.enabled, Is.False);
        }
        finally
        {
            LabProfile.Switch(LabMode.Main, null, reload);
            LabProfile.Returning = LabMode.Main;
            StageSelection.Clear();
        }
    }
}
