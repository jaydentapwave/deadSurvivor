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
    public void ExpeditionPortraitHidesManualSkillsAndClipsHealingToRemainingHp()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Game/01.Scene/Main.unity");
        var hud = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<UI_BattleHudView>(true)).Single();
        var reload = new Reload();
        LabProfile.Switch(LabMode.Command, "stage_1_1", reload);
        try
        {
            hud.InitializeH1();
            var card = hud.MemberStatusViews[1];
            Assert.True(card.SkillButtonViews.All(button => !button.gameObject.activeSelf));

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
            StageSelection.Clear();
        }
    }
}
