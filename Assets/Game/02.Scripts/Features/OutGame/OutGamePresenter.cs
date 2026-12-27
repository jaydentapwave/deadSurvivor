using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using VContainer.Unity;
using static ExpeditionUi;
using static CaravanUi;

public sealed class OutGamePresenter : IInitializable
{
    private readonly RectTransform _panel;
    private readonly ResourceService _resources;
    private readonly ProgressService _progress;
    private readonly CharacterRepository _characters;
    private readonly ISaveFileSystem _files;
    private LabCatalog _catalog;
    private SaveService _preview;
    private bool _leaving;

    public LabMode Mode { get; private set; } = LabMode.Auto;
    public LabRuleSet Rules { get; private set; } = LabRuleSet.Free;
    internal string PreviewDirectory => _preview.FirstAccessDirectory;

    public OutGamePresenter(RectTransform panel, ResourceService resources, ProgressService progress,
        CharacterRepository characters, ISaveFileSystem files)
    {
        _panel = panel;
        _resources = resources;
        _progress = progress;
        _characters = characters;
        _files = files;
    }

    public void Initialize()
    {
        if (LabProfile.Returning != LabMode.Main)
        {
            Mode = LabProfile.Returning;
            Rules = LabProfile.ReturningRules;
            LabProfile.Returning = LabMode.Main;
        }
        Select(Rules, Mode);
    }

    private void Select(LabRuleSet rules, LabMode mode)
    {
        if (_catalog == null || Rules != rules)
        {
            _catalog = new LabCatalog(_resources, rules);
        }
        Rules = rules;
        Mode = mode;
        _preview = new SaveService(_files, LabProfile.Directory(SaveService.DefaultDirectory(), Mode, Rules));
        DrawEntry();
    }

    private string T(string key, params object[] args) => _catalog.Text(key, args);
    private string RuleName => T(Rules == LabRuleSet.Free ? "freeRules" : "legacyRules");
    private string ModeName => T(Mode == LabMode.Auto ? "out.auto" : "out.command");

    private void Clear()
    {
        foreach (Transform child in _panel)
        {
            child.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(child.gameObject);
        }
    }

    private void DrawEntry(string message = null)
    {
        Clear();
        FontNoticeUi.Attach(_panel);
        var title = Heading(T("out.title"), .25f, .847f, .75f, .993f, 34, Gold);
        var shadow = title.gameObject.AddComponent<Outline>();
        shadow.effectColor = Ink;
        shadow.effectDistance = new Vector2(1, -2);
        Button(_panel, "Back", T("out.camp"), .775f, .87f, .951f, .974f, OnCampClicked);

        Board(.068f, .105f, .478f, .836f);
        Board(.49f, .105f, .932f, .836f);
        Heading(T("out.team"), .09f, .716f, .265f, .829f, 21, Cream);
        Heading(T("out.stage"), .51f, .716f, .912f, .829f, 21, Cream);
        bool readable = _preview.TryPreview(out var stored);
        bool armed = false;
        if (readable)
        {
            var data = _progress.LabSnapshot(stored, _catalog);
            armed = !_catalog.Free || _progress.HasFreeAttacker(data);
            Heading(T("stones", data.soulStones), .268f, .719f, .455f, .82f, 16, Gold);
            DrawTeam(data);
        }
        else
        {
            Label(_panel, T("saveError"), .09f, .30f, .45f, .6f).color = Coral;
        }

        Option("Free", T("freeRules"), Rules == LabRuleSet.Free, .51f, .59f, .706f, .71f,
            () => Select(LabRuleSet.Free, Mode));
        Option("Legacy", T("legacyRules"), Rules == LabRuleSet.Legacy, .716f, .59f, .912f, .71f,
            () => Select(LabRuleSet.Legacy, Mode));
        ModeButton(LabMode.Auto, .443f, "out.auto", "out.autoHint");
        ModeButton(LabMode.Command, .31f, "out.command", "out.commandHint");
        var depart = Button(_panel, "Depart", T("depart"), .51f, .137f, .912f, .285f, OnDepartClicked);
        depart.interactable = readable && armed;
        depart.GetComponentInChildren<Text>().resizeTextMaxSize = 24;
        if (readable && !armed)
        {
            message = T("free.noAttack");
        }
        var footer = Box(_panel, "SaveNotice", .491f, .01f, .931f, .095f);
        Panel(footer.gameObject.AddComponent<Image>(), new Color32(19, 26, 44, 205));
        var status = Label(footer, message ?? T("out.save"), .02f, .02f, .98f, .98f);
        status.resizeTextMaxSize = 12;
        status.color = message == null ? Cream : Coral;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        AddProfileTools(readable);
#endif
    }

    private void Board(float left, float bottom, float right, float top)
    {
        var board = Box(_panel, "Board", left, bottom, right, top);
        Panel(board.gameObject.AddComponent<Image>(), new Color32(21, 29, 49, 245));
    }

    private Text Heading(string value, float left, float bottom, float right, float top, int size, Color color)
    {
        var label = Label(_panel, value, left, bottom, right, top);
        label.font = UiTypography.Display;
        label.resizeTextMaxSize = size;
        label.color = color;
        return label;
    }

    private Button Option(string id, string caption, bool selected, float left, float bottom,
        float right, float top, Action clicked)
    {
        var button = Button(_panel, id, selected ? "✓ " + caption : caption, left, bottom, right, top, clicked);
        if (selected)
        {
            Action(button, Teal, Mint);
        }
        return button;
    }

    private void ModeButton(LabMode mode, float y, string caption, string hint)
    {
        var option = Option(mode.ToString(), T(caption), Mode == mode, .51f, y, .912f, y + .12f,
            () => Select(Rules, mode));
        var heading = option.GetComponentInChildren<Text>();
        heading.rectTransform.anchorMin = new Vector2(.04f, .42f);
        heading.resizeTextMaxSize = 17;
        var explanation = Label(option.transform, T(hint), .035f, .045f, .965f, .45f);
        explanation.resizeTextMaxSize = 11;
    }

    private void DrawTeam(SaveData data)
    {
        for (int i = 0; i < data.heroes.Count; i++)
        {
            var hero = data.heroes[i];
            float left = .088f + i % 2 * .19f;
            float y = .428f - i / 2 * .284f;
            var card = Button(_panel, "Member" + i, null, left, y, left + .18f, y + .267f,
                () => ShowDetails(data));
            var window = Box(card.transform, "Window", .03f, .286f, .97f, .954f);
            var portrait = Box(window, "Portrait", 0, 0, 1, 1);
            var face = portrait.gameObject.AddComponent<RawImage>();
            face.texture = SeolhwaMotionLibrary.LoadPortrait(_resources, hero.characterId);
            face.raycastTarget = false;
            var fit = portrait.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = 1;
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            var name = Label(card.transform, HeroName(hero), .02f, .012f, .98f, .278f);
            name.resizeTextMaxSize = 13;
            name.font = UiTypography.Strong;
        }
    }

    private string HeroName(HeroSaveData hero) => T("hero", _characters.Get(hero.characterId).Name, hero.level);

    private void ShowDetails(SaveData data)
    {
        Clear();
        Board(.09f, .06f, .91f, .94f);
        Heading(T("out.details"), .25f, .79f, .75f, .93f, 25, Gold);
        for (int i = 0; i < data.heroes.Count; i++)
        {
            var hero = data.heroes[i];
            float y = .64f - i * .145f;
            Heading(HeroName(hero), .115f, y, .33f, y + .135f, 15, Mint);
            var skills = string.Join(" · ", hero.passives.Select(p => T(p.id + ".name") + " " + T("newRank", p.rank)));
            if (_catalog.Free)
            {
                long next = _catalog.Rules.GrowthFor(hero.characterId).NextSkillLevel(hero.level);
                var growth = _catalog.HasLearnablePassive(hero)
                    ? T("free.growth", hero.exp, _catalog.Rules.expPerLevel, next)
                    : T("free.learnedAll", hero.exp, _catalog.Rules.expPerLevel);
                skills = (growth + "\n" + skills).TrimEnd();
            }
            var line = Label(_panel, skills.Length == 0 ? T("noneChosen") : skills, .35f, y, .885f, y + .135f);
            line.resizeTextMaxSize = 13;
            line.alignment = TextAnchor.MiddleLeft;
        }
        Button(_panel, "CloseDetails", T("back"), .35f, .079f, .65f, .195f, () => DrawEntry());
    }

    private void OnCampClicked()
    {
        if (!_leaving)
        {
            FinishTransition(SceneReloader.ToMain.TryReloadActiveScene());
        }
    }

    private void OnDepartClicked()
    {
        if (_leaving)
        {
            return;
        }
        if (!SceneReloader.ToMain.IsInBuild)
        {
            DrawEntry(T("out.sceneError"));
            return;
        }
        if (_progress.WriteLabProfile(_preview, _catalog, "depart") != SaveResult.Saved)
        {
            DrawEntry(T("saveError"));
            return;
        }
        FinishTransition(LabProfile.Switch(Mode, _catalog.Rules.stageId, SceneReloader.ToMain, Rules));
    }

    private void FinishTransition(bool loading)
    {
        _leaving = loading;
        if (loading)
        {
            _panel.gameObject.SetActive(false);
        }
        else
        {
            DrawEntry(T("out.sceneError"));
        }
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void AddProfileTools(bool readable)
    {
        Button(_panel, "ClearBag", T("clearBag"), .088f, .009f, .268f, .096f,
            () => Confirm("clearBag")).interactable = readable;
        Button(_panel, "Reset", T("reset"), .278f, .009f, .458f, .096f,
            () => Confirm("reset")).interactable = readable;
    }

    private void Confirm(string action)
    {
        Clear();
        Board(.13f, .24f, .87f, .76f);
        Heading(T("ask", T(action)), .15f, .55f, .85f, .72f, 23, Gold);
        Label(_panel, T("out.confirm", RuleName, ModeName), .15f, .45f, .85f, .55f).resizeTextMaxSize = 14;
        Button(_panel, "Cancel", T("cancel"), .18f, .29f, .49f, .415f, () => DrawEntry());
        Button(_panel, "Confirm", T("confirm"), .51f, .29f, .82f, .415f, () =>
        {
            var result = _progress.WriteLabProfile(_preview, _catalog, action);
            DrawEntry(result == SaveResult.Saved ? null : T("saveError"));
        });
    }
#endif
}
