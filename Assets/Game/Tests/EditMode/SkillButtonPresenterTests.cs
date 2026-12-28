using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class SkillButtonPresenterTests
{
    private sealed class Reload : ISceneReloader { public bool TryReloadActiveScene() => true; }

    [TestCase(LabMode.Command)]
    public void WeaponDisplayIsFixedAndDoesNotDisturbCooldown(LabMode mode)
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
            presenter.LateTick();
            Assert.False(hud.GetComponentsInChildren<Button>(true).Any(b => b.name == "WeaponToggle"));
            Assert.AreSame(weapon, c.CombatModel.MemberStateList[0].AutoWeapons.Single());
            Assert.AreEqual(.43f, weapon.AttackCooldown);
            Assert.IsEmpty(c.CombatModel.MemberStateList[0].SkillSlotList);
        }
        finally
        {
            LabProfile.Switch(LabMode.Main, null, reload);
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
            c.PartyModel, c.MonsterModel, c.CharacterRepository, c.ViewRules, null, input, null, hud);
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

    [TestCase(LabMode.Command)]
    public void PortraitInspectsLiveEquipmentWithoutPausing(LabMode mode)
    {
        var reload = new Reload();
        var scene = EditorSceneManager.OpenScene("Assets/Game/01.Scene/Main.unity");
        var hud = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<UI_BattleHudView>(true)).Single();
        var input = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<UI_CommandInputView>(true)).Single();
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
            var commands = new CommandInputPresenter(c.Command, c.Commands,
                c.ResourceService.LoadJson<CommandRulesData>("Data/Command/command_rules"),
                c.PartyModel, c.MonsterModel, c.CharacterRepository, c.ViewRules, null, input, null, hud);
            commands.Initialize();
            presenter.Initialize();
            hud.gameObject.SetActive(true);
            presenter.LateTick();

            c.BagModel.Reset(c.PartyModel.MemberList.Count);
            var sword = new BagItem(c.BagModel.TakeUid(), "sword", 2, 0, 1, 1);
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
            Assert.AreEqual(0, c.Commands.SelectedMember.CurrentValue);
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
            Assert.AreEqual(0, c.Commands.SelectedMember.CurrentValue);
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
            StageSelection.Clear();
        }
    }

    [Test]
    public void ExpeditionWeaponIconsStaySteadyDuringAttacksWithoutSkillInput()
    {
        var reload = new Reload();
        var scene = EditorSceneManager.OpenScene("Assets/Game/01.Scene/Main.unity");
        var hud = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<UI_BattleHudView>(true)).Single();
        LabProfile.Switch(LabMode.Command, "stage_1_1", reload);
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
            var weaponIcon = frame.transform.Find("WeaponIcon").GetComponent<Image>();
            var idleColor = weaponIcon.color;
            var weapon = c.CombatModel.MemberStateList[0].AutoWeapons.Single();
            var rim = frame.transform.Find("SkillCooldown").GetComponent<Image>();
            var notice = frame.transform.parent.Find("WeaponSkillNotice");
            Assert.False(rim.raycastTarget);
            Assert.AreEqual(Image.FillMethod.Radial360, rim.fillMethod);
            weapon.Stats = new CombatStats { Haste = .5f };
            weapon.SkillCooldown = weapon.Item.Skill.Cooldown / 3;
            weapon.LastPeriod = .2f;
            foreach (float remaining in new[] { .18f, .09f, 0f })
            {
                weapon.FiredSeconds = remaining;
                presenter.LateTick();
                Assert.AreEqual((Color)CaravanUi.Tile, frame.color);
                Assert.AreEqual(idleColor, weaponIcon.color);
                Assert.AreEqual(Vector3.one, weaponIcon.rectTransform.localScale);
                Assert.AreEqual(.5f, rim.fillAmount, .001f);
                Assert.False(notice.gameObject.activeSelf);
            }
            Assert.False(c.CombatService.TryUseSkill(0, 0, out _));
        }
        finally
        {
            LabProfile.Switch(LabMode.Main, null, reload);
            StageSelection.Clear();
        }
    }

    [Test]
    public void DuplicateWeaponsWaitForReleaseAndShowTheirOwnSkillNotices()
    {
        var reload = new Reload();
        var scene = EditorSceneManager.OpenScene("Assets/Game/01.Scene/Main.unity");
        var hud = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<UI_BattleHudView>(true)).Single();
        LabProfile.Switch(LabMode.Command, "stage_1_1", reload);
        try
        {
            var c = new TestRunContext(files: new F15.ShopTestFiles());
            c.RunService.DepartWithChoices(101, 1);
            using var atlas = new SpriteAtlasService(c.ResourceService);
            var presenter = new SkillButtonPresenter(c.Commands, c.CombatModel, c.CombatService, hud, c.PartyModel, atlas, c.RunModel, c.RunService);
            hud.InitializeH1();
            var card = hud.MemberStatusViews[0];
            var state = c.CombatModel.MemberStateList[0];
            var first = state.AutoWeapons.Single();
            var second = new BattleItemSlot(first.Item);
            state.AutoWeapons.Add(second);
            first.SkillCooldown = 0;
            second.SkillCooldown = second.Item.Skill.Cooldown * .75f;
            presenter.LateTick();
            var rims = card.GetComponentsInChildren<Image>(true).Where(v => v.name == "SkillCooldown").ToArray();
            var notices = card.GetComponentsInChildren<CanvasGroup>(true).Where(v => v.name == "WeaponSkillNotice").ToArray();
            Assert.AreEqual(1f, rims[0].fillAmount);
            Assert.AreEqual(.25f, rims[1].fillAmount, .001f);
            first.SkillCooldown = first.Item.Skill.Cooldown;
            state.PendingActionList.Add(new PendingCombatAction(0, first.Item.Mode, "", false, first, 0, 0, Vector2.zero, null, null));
            presenter.LateTick();
            Assert.AreEqual(1f, rims[0].fillAmount);
            state.CancelPendingActions();
            presenter.LateTick();
            Assert.True(notices.All(n => !n.gameObject.activeSelf));
            Assert.AreEqual(1f, rims[0].fillAmount);

            first.SkillCooldown = first.Item.Skill.Cooldown;
            first.SkillHitCount++;
            presenter.LateTick();
            Assert.AreEqual(0f, rims[0].fillAmount);
            Assert.AreEqual(first.Item.Skill.Name, notices[0].GetComponentInChildren<Text>(true).text);
            Assert.True(notices[0].gameObject.activeSelf);
            Assert.False(notices[1].gameObject.activeSelf);
            card.ShowPassiveStatus(null, "패시브");
            second.SkillHitCount++;
            presenter.LateTick();
            float y = ((RectTransform)notices[0].transform).anchoredPosition.y;
            Assert.Greater(y, 13);
            Assert.Greater(((RectTransform)notices[1].transform).anchoredPosition.y, y + 13);
            c.RunModel.SetTotalBattleSeconds(c.RunModel.TotalBattleSeconds.CurrentValue + 1.3f);
            presenter.LateTick();
            Assert.True(notices.All(n => !n.gameObject.activeSelf));
            second.SkillHitCount++;
            presenter.LateTick();
            c.PartyModel.MemberList[0].Hp = 0;
            presenter.LateTick();
            Assert.True(notices.All(n => !n.gameObject.activeSelf));
            Assert.True(rims.All(r => !r.enabled));
        }
        finally
        {
            LabProfile.Switch(LabMode.Main, null, reload);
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
                c.PartyModel, c.MonsterModel, c.CharacterRepository, c.ViewRules, null, input, null, hud);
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
