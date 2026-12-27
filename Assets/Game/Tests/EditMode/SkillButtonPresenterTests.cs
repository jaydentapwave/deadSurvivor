using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class SkillButtonPresenterTests
{
    private sealed class Reload : ISceneReloader { public bool TryReloadActiveScene() => true; }

    [TestCase(LabMode.Auto)]
    [TestCase(LabMode.Command)]
    public void ToggleOnlyChangesWeaponPresentation(LabMode mode)
    {
        var reload = new Reload();
        var scene = EditorSceneManager.OpenScene("Assets/Game/01.Scene/Main.unity");
        var hud = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<UI_BattleHudView>(true)).Single();
        LabProfile.Switch(mode, "stage_1_1", reload);
        try
        {
            var c = new TestRunContext(files: new F15.ShopTestFiles());
            c.RunService.DepartWithChoices(101, 1);
            using var atlas = new SpriteAtlasService(c.ResourceService);
            atlas.LoadH1();
            using var presenter = new BattleHudPresenter(c.RunModel, c.RunService, c.RunRules, c.PartyModel,
                c.CharacterRepository, atlas, hud, c.Commands, c.CombatModel, c.BagModel,
                c.ItemRepository, c.GradeRepository, c.BagRulesRepository);
            presenter.Initialize();
            presenter.LateTick();
            var weapon = c.CombatModel.MemberStateList[0].AutoWeapons.Single();
            weapon.AttackCooldown = .43f;
            foreach (var floating in new[] { false, true })
            {
                hud.WeaponToggle.onClick.Invoke();
                presenter.LateTick();
                Assert.AreEqual(floating, c.RunModel.FloatingWeapons);
                StringAssert.Contains(floating ? "B" : "A", hud.WeaponToggle.GetComponentInChildren<Text>(true).text);
                Assert.AreSame(weapon, c.CombatModel.MemberStateList[0].AutoWeapons.Single());
                Assert.AreEqual(.43f, weapon.AttackCooldown);
                Assert.IsEmpty(c.CombatModel.MemberStateList[0].SkillSlotList);
            }
        }
        finally
        {
            LabProfile.Switch(LabMode.Main, null, reload);
            LabProfile.Returning = LabMode.Main;
            StageSelection.Clear();
        }
    }

    [Test]
    public void CampaignCardSelectsMemberWithoutOpeningLabInventory()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Game/01.Scene/Main.unity");
        var hud = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<UI_BattleHudView>(true)).Single();
        var input = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<UI_CommandInputView>(true)).Single();
        var c = new TestRunContext();
        c.RunService.StartRun(1, 0);
        using var atlas = new SpriteAtlasService(c.ResourceService);
        atlas.LoadH1();
        using var presenter = new BattleHudPresenter(c.RunModel, c.RunService, c.RunRules, c.PartyModel,
            c.CharacterRepository, atlas, hud, c.Commands, c.CombatModel, c.BagModel,
            c.ItemRepository, c.GradeRepository, c.BagRulesRepository);
        var commands = new CommandInputPresenter(c.Command, c.Commands,
            c.ResourceService.LoadJson<CommandRulesData>("Data/Command/command_rules"),
            c.PartyModel, c.MonsterModel, c.CharacterRepository, c.ViewRules, null, input, null, hud, c.RunService);
        commands.Initialize();
        presenter.Initialize();
        presenter.LateTick();

        Assert.AreEqual(RunPhase.Battle, c.RunModel.Phase.CurrentValue);
        Assert.Greater(c.BagModel.MemberCount, 1);
        hud.MemberStatusViews[1].CardButton.onClick.Invoke();
        presenter.LateTick();
        Assert.AreEqual(1, c.Commands.SelectedMember.CurrentValue);
        Assert.IsNull(hud.transform.Find("PortraitInventory"));
    }

    [TestCase(LabMode.Auto, LabRuleSet.Legacy)]
    [TestCase(LabMode.Command, LabRuleSet.Legacy)]
    [TestCase(LabMode.Auto, LabRuleSet.Free)]
    [TestCase(LabMode.Command, LabRuleSet.Free)]
    public void PortraitInspectsLiveEquipmentWithoutPausing(LabMode mode, LabRuleSet rules)
    {
        var reload = new Reload();
        var scene = EditorSceneManager.OpenScene("Assets/Game/01.Scene/Main.unity");
        var hud = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<UI_BattleHudView>(true)).Single();
        var input = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<UI_CommandInputView>(true)).Single();
        LabProfile.Switch(mode, "stage_1_1", reload, rules);
        try
        {
            var c = new TestRunContext(files: new F15.ShopTestFiles());
            c.RunService.DepartWithChoices(101, 1);
            using var atlas = new SpriteAtlasService(c.ResourceService);
            atlas.LoadH1();
            using var presenter = new BattleHudPresenter(c.RunModel, c.RunService, c.RunRules, c.PartyModel,
                c.CharacterRepository, atlas, hud, c.Commands, c.CombatModel, c.BagModel,
                c.ItemRepository, c.GradeRepository, c.BagRulesRepository);
            var commands = new CommandInputPresenter(c.Command, c.Commands,
                c.ResourceService.LoadJson<CommandRulesData>("Data/Command/command_rules"),
                c.PartyModel, c.MonsterModel, c.CharacterRepository, c.ViewRules, null, input, null, hud, c.RunService);
            commands.Initialize();
            presenter.Initialize();
            hud.gameObject.SetActive(true);
            presenter.LateTick();

            c.BagModel.Reset(c.PartyModel.MemberList.Count);
            var sword = new BagItem(c.BagModel.TakeUid(), "sword", 2, 1, 1, 1);
            c.BagModel.AddToBag(0, sword);
            c.BagModel.IncrementVersion();
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            void Click(int member) => ExecuteEvents.ExecuteHierarchy(hud.MemberStatusViews[member].CardButton.targetGraphic.gameObject,
                pointer, ExecuteEvents.pointerClickHandler);
            Click(0);
            var panel = hud.transform.Find("PortraitInventory");
            Assert.IsTrue(panel.gameObject.activeSelf);
            Assert.IsTrue(panel.GetComponent<Image>().raycastTarget);
            Assert.AreEqual(16, panel.Find("Grid").childCount);
            Assert.AreEqual(3, panel.GetComponentsInChildren<UI_ItemIconView>().Count(icon => icon.enabled));
            ColorUtility.TryParseHtmlString(c.GradeRepository.Get(2).Color, out var grade);
            foreach (int cell in new[] { 5, 9, 13 })
            {
                Assert.AreEqual(grade, panel.Find($"Grid/Cell{cell}").GetComponent<Image>().color);
            }
            Assert.AreEqual(mode == LabMode.Auto ? -1 : 0, c.Commands.SelectedMember.CurrentValue);
            Assert.IsFalse(c.RunModel.IsPaused.CurrentValue);
            c.BagModel.RemoveItem(sword);
            c.BagModel.IncrementVersion();
            presenter.LateTick();
            Assert.IsFalse(panel.GetComponentsInChildren<UI_ItemIconView>().Any(icon => icon.enabled));

            c.PartyModel.MemberList[1].Hp = 0;
            presenter.LateTick();
            Click(1);
            var name = c.CharacterRepository.Get(c.PartyModel.MemberList[1].CharacterId).Name;
            Assert.AreEqual(c.RunService.Lab.Text("portraitInventory.title", name), panel.Find("Title").GetComponent<Text>().text);
            Assert.AreEqual(mode == LabMode.Auto ? -1 : 0, c.Commands.SelectedMember.CurrentValue);
            Click(1);
            Assert.IsFalse(panel.gameObject.activeSelf);
            Click(0);
            panel.Find("Close").GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(panel.gameObject.activeSelf);
            Click(0);
            c.RunModel.SetPhase(RunPhase.Prep);
            Assert.IsFalse(panel.gameObject.activeSelf);
        }
        finally
        {
            LabProfile.Switch(LabMode.Main, null, reload);
            LabProfile.Returning = LabMode.Main;
            StageSelection.Clear();
        }
    }

    [Test]
    public void AutoPortraitShowsFiringWeaponsWithoutSkillInput()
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
                Assert.True(card.SkillButtonViews.All(button => !button.gameObject.activeSelf));
                var icon = card.transform.Find("WeaponFrame/WeaponIcon").GetComponent<Image>();
                Assert.IsNotNull(icon.sprite);
                Assert.Greater(icon.transform.parent.GetSiblingIndex(), card.transform.Find("Card").GetSiblingIndex());
                Assert.False(icon.raycastTarget);
                Assert.False(card.BattleItemViews[0].transform.parent.gameObject.activeSelf);
            }
            var frame = hud.MemberStatusViews[0].transform.Find("WeaponFrame").GetComponent<Image>();
            var weapon = c.CombatModel.MemberStateList[0].AutoWeapons.Single();
            weapon.FiredSeconds = .2f;
            presenter.LateTick();
            Assert.AreEqual((Color)CaravanUi.Gold, frame.color);
            weapon.FiredSeconds = 0f;
            presenter.LateTick();
            Assert.AreEqual((Color)CaravanUi.Tile, frame.color);
            Assert.False(c.CombatService.TryUseSkill(0, 0, out _));
        }
        finally
        {
            LabProfile.Switch(LabMode.Main, null, reload);
            LabProfile.Returning = LabMode.Main;
            StageSelection.Clear();
        }
    }

    [Test]
    public void CommandPortraitAndWeaponRowSelectWithoutCasting()
    {
        var reload = new Reload();
        var scene = EditorSceneManager.OpenScene("Assets/Game/01.Scene/Main.unity");
        var hud = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<UI_BattleHudView>(true)).Single();
        var input = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<UI_CommandInputView>(true)).Single();
        LabProfile.Switch(LabMode.Command, "stage_1_1", reload);
        try
        {
            var c = new TestRunContext(files: new F15.ShopTestFiles());
            c.RunService.DepartWithChoices(101, 1);
            using var atlas = new SpriteAtlasService(c.ResourceService);
            var skills = new SkillButtonPresenter(c.Commands, c.CombatModel, c.CombatService, hud,
                c.PartyModel, atlas, c.RunModel, c.RunService);
            var commands = new CommandInputPresenter(c.Command, c.Commands,
                c.ResourceService.LoadJson<CommandRulesData>("Data/Command/command_rules"),
                c.PartyModel, c.MonsterModel, c.CharacterRepository, c.ViewRules, null, input, null, hud, c.RunService);
            commands.Initialize();
            skills.Initialize();
            hud.gameObject.SetActive(true);
            hud.InitializeH1();
            skills.LateTick();
            foreach (var card in hud.MemberStatusViews)
            {
                card.UpdateUI("", 100, 100, true, null);
                Assert.IsTrue(card.CardButton.interactable);
                Assert.IsTrue(card.CardButton.targetGraphic.raycastTarget);
                Assert.IsFalse(card.BattleItemViews[0].transform.parent.gameObject.activeSelf);
                Assert.True(card.SkillButtonViews.All(button => !button.gameObject.activeSelf));
            }

            var selected = hud.MemberStatusViews[1];
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.ExecuteHierarchy(selected.CardButton.targetGraphic.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            Assert.AreEqual(1, c.Commands.SelectedMember.CurrentValue);
            Assert.IsEmpty(c.CombatModel.MemberStateList[1].SkillSlotList);
            selected.UpdateUI("", 100, 100, true, null, isSelected: true);
            var highlight = selected.transform.Find("SelectedPortrait").GetComponent<Image>();
            Assert.IsTrue(highlight.enabled);
            Assert.AreEqual((Color)CaravanUi.Mint, highlight.color);

            var other = hud.MemberStatusViews[0].transform.Find("WeaponFrame/WeaponIcon");
            Assert.IsFalse(other.GetComponent<Image>().raycastTarget);
            ExecuteEvents.ExecuteHierarchy(other.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            Assert.AreEqual(0, c.Commands.SelectedMember.CurrentValue);
            Assert.IsEmpty(c.CombatModel.MemberStateList[0].SkillSlotList);
            Assert.IsTrue(c.Command.CanDraw);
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
