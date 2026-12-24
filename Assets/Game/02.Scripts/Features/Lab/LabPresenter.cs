#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using VContainer.Unity;

public sealed class LabPresenter : IInitializable, ITickable
{
    private readonly UI_LobbyView _lobby;
    private readonly RunModel _run;
    private readonly RunService _flow;
    private readonly ProgressService _progress;
    private readonly ISaveFileSystem _files;
    private readonly ISceneReloader _reloader;
    private readonly CharacterRepository _characters;
    private readonly SpriteAtlasService _sprites;
    private LabCatalog _catalog;
    private LabRuleSet _rules;
    private readonly ResourceService _resources;
    private RectTransform _panel;
    private RawImage _scenery;
    private RawImage _backdrop;
    private readonly UI_BattleHudView _hud;
    private LabMode _selected = LabMode.Command;
    private int _lastVersion = -1;
    private Vector2 _lastPanelSize;
    private string _message;
    private bool _entrance;

    public LabPresenter(UI_LobbyView lobby, RunModel run, RunService flow, ProgressService progress,
        ISaveFileSystem files, ISceneReloader reloader, CharacterRepository characters, SpriteAtlasService sprites, ResourceService resources, UI_BattleHudView hud)
    {
        _resources = resources;
        _hud = hud;
        _lobby = lobby;
        _run = run;
        _flow = flow;
        _progress = progress;
        _files = files;
        _reloader = reloader;
        _characters = characters;
        _sprites = sprites;
        _catalog = new LabCatalog(resources);
    }

    public void Initialize()
    {
        if (LabProfile.Active == LabMode.Main)
            Button(_lobby.transform, "LabEntry", T("lab"), .77f, .82f, .96f, .92f, Open);
        var canvas = _lobby.GetComponentInParent<Canvas>().rootCanvas.transform;
        _backdrop = Box(canvas, "LabBackdrop", 0, 0, 1, 1).gameObject.AddComponent<RawImage>();
        _backdrop.color = CaravanUi.Ink;
        _backdrop.raycastTarget = false;
        _backdrop.transform.SetAsFirstSibling();
        _backdrop.gameObject.SetActive(false);
        _panel = Box(_lobby.transform.parent, "LabScreen", 0, 0, 1, 1);
        _scenery = _panel.gameObject.AddComponent<RawImage>();
        _scenery.color = new Color32(105, 115, 147, 255);
        _panel.gameObject.SetActive(false);
        if (LabProfile.Returning != LabMode.Main)
        {
            _selected = LabProfile.Returning;
            SetRules(LabProfile.ReturningRules);
            LabProfile.Returning = LabMode.Main;
            Open();
        }
    }

    public void Open()
    {
        _entrance = true;
        DrawEntry();
    }

    private string T(string key, params object[] args) => _catalog.Text(key, args);
    private SaveService Store() => new(_files, LabProfile.Directory(SaveService.DefaultDirectory(), _selected, _rules));

    private void SetRules(LabRuleSet rules)
    {
        _rules = rules;
        _catalog = new LabCatalog(_resources, rules);
    }

    private void DrawEntry()
    {
        Clear();
        FontNoticeUi.Attach(_panel);
        var banner = Label(_panel, T("lab"), .18f,.90f,.82f,.995f);
        banner.font = UiTypography.Display;
        banner.resizeTextMaxSize = 29;
        banner.color = CaravanUi.Gold;
        foreach (LabRuleSet rules in Enum.GetValues(typeof(LabRuleSet)))
        {
            float x = rules == LabRuleSet.Free ? .18f : .51f;
            var tab = Button(_panel, rules.ToString(), T(rules == LabRuleSet.Free ? "freeRules" : "legacyRules"),
                x, .79f, x + .31f, .89f, () => { SetRules(rules); _message = ""; DrawEntry(); });
            if (rules == _rules) CaravanUi.Action(tab, CaravanUi.Teal, CaravanUi.Mint);
        }
        var command = Button(_panel,"Command",T("command"),.18f,.675f,.49f,.78f,() => Select(LabMode.Command));
        var auto = Button(_panel,"Auto",T("auto"),.51f,.675f,.82f,.78f,() => Select(LabMode.Auto));
        var selected = _selected == LabMode.Command ? command : auto;
        CaravanUi.Action(selected, CaravanUi.Teal, CaravanUi.Mint);
        var selectedLabel = selected.GetComponentInChildren<Text>();
        selectedLabel.text = "✓ " + selectedLabel.text;
        bool readable = Store().TryPreview(out var stored);
        bool armed = true;
        if (readable)
        {
            var data = _progress.LabSnapshot(stored, _catalog);
            var wallet = Label(_panel, T("stones", data.soulStones), .19f,.605f,.81f,.675f);
            wallet.color = CaravanUi.Gold;
            wallet.font = UiTypography.Strong;
            wallet.resizeTextMaxSize = 16;
            armed = !_catalog.Free || _progress.HasFreeAttacker(data);
            DrawTeam(data);
        }
        Label(_panel,!readable ? T("saveError") : !armed ? T("free.noAttack") : _message,.1f,.25f,.9f,.32f);
        Button(_panel,"ClearBag",T("clearBag"),.18f,.15f,.49f,.25f,()=>Confirm("clearBag")).interactable = readable;
        Button(_panel,"Reset",T("reset"),.51f,.15f,.82f,.25f,()=>Confirm("reset")).interactable = readable;
        Button(_panel,"Back",T("back"),.18f,.02f,.49f,.13f,()=> { _entrance=false; _panel.gameObject.SetActive(false); });
        Button(_panel,"Depart",T("depart"),.51f,.02f,.82f,.13f,()=>Write("depart"))
            .interactable = readable && armed;
    }

    private void DrawTeam(SaveData data)
    {
        bool showSkills = _catalog.Free || data.heroes.Any(hero => hero.passives.Count > 0);
        for (int i = 0; i < data.heroes.Count; i++)
        {
            var hero = data.heroes[i];
            float left = .18f + i * .16f;
            float top = .605f - i * .077f;
            var card = showSkills
                ? Box(_panel, "Member", .18f, top - .074f, .82f, top)
                : Box(_panel, "Member", left + .004f, .306f, left + .156f, .60f);
            CaravanUi.Layer(card, "Card", CaravanUi.Slate);
            var window = showSkills ? Box(card, "Window", .01f, .08f, .07f, .92f) :
                Box(card, "Window", .1f, .32f, .9f, .94f);
            var face = Box(window, "Portrait", 0, 0, 1, 1).gameObject.AddComponent<RawImage>();
            face.texture = SeolhwaMotionLibrary.LoadPortrait(_resources, hero.characterId);
            face.raycastTarget = false;
            var fit = face.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = 1;
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            var name = T("hero", _characters.Get(hero.characterId).Name, hero.level);
            if (_catalog.Free)
            {
                long nextLevel = _catalog.Rules.GrowthFor(hero.characterId).NextSkillLevel(hero.level);
                Label(card, name, .08f, .06f, .29f, .94f).resizeTextMaxSize = 14;
                var growth = _catalog.HasLearnablePassive(hero)
                    ? T("free.growth", hero.exp, _catalog.Rules.expPerLevel, nextLevel)
                    : T("free.learnedAll", hero.exp, _catalog.Rules.expPerLevel);
                var skills = string.Join(" · ", hero.passives.Select(p => T(p.id + ".name") + " " + T("newRank", p.rank)));
                Label(card, growth, .30f, skills.Length == 0 ? .06f : .50f, .99f, .96f).resizeTextMaxSize = 14;
                if (skills.Length > 0)
                {
                    Label(card, skills, .30f, .02f, .99f, .49f).resizeTextMaxSize = 12;
                }
            }
            else if (showSkills)
            {
                var skills = string.Join(" · ", hero.passives.Select(p => T(p.id + ".name") + " " + T("newRank",p.rank)));
                var line = Label(card, name + "    " + skills, .08f, .02f, .99f, .98f);
                line.alignment = TextAnchor.MiddleLeft;
                line.resizeTextMaxSize = 13;
            }
            else
            {
                Label(card, name, .03f, .015f, .97f, .315f).resizeTextMaxSize = 12;
            }
        }
    }

    private void Select(LabMode mode) { _selected = mode; _message = ""; DrawEntry(); }

    private void Confirm(string action)
    {
        Clear();
        Label(_panel,T("ask",T(action)),.12f,.48f,.88f,.7f);
        Button(_panel,"Cancel",T("cancel"),.18f,.29f,.49f,.44f,DrawEntry);
        Button(_panel,"Confirm",T("confirm"),.51f,.29f,.82f,.44f,()=>Write(action));
    }

    private void Write(string action)
    {
        var file = Store();
        if (_progress.WriteLabProfile(file, _catalog, action) != SaveResult.Saved ||
            (action == "depart" && !LabProfile.Switch(_selected,_catalog.Rules.stageId,_reloader,_rules)))
            _message = T("saveError");
        else _message = "";
        DrawEntry();
    }

    public void Tick()
    {
        var phase = _run.Phase.CurrentValue;
        bool cover = _entrance || (LabProfile.Active != LabMode.Main &&
            phase is RunPhase.SkillChoice or RunPhase.Shop or RunPhase.Result or RunPhase.Map or RunPhase.Prep);
        if (cover && _backdrop.texture == null)
        {
            _backdrop.texture = _resources.Load<Texture2D>("Art/H1/meadow");
            _backdrop.color = new Color32(120, 134, 154, 255);
        }
        if (_backdrop.gameObject.activeSelf != cover) _backdrop.gameObject.SetActive(cover);
        if (_entrance) return;
        if (_run.Phase.CurrentValue != RunPhase.SkillChoice) { _panel.gameObject.SetActive(false); return; }
        var panelSize = _panel.rect.size;
        if (_lastVersion == _flow.LabScreenVersion && _panel.gameObject.activeSelf && panelSize == _lastPanelSize) return;
        _lastPanelSize = panelSize;
        _lastVersion = _flow.LabScreenVersion;
        Clear();
        if (_flow.LabWriteFailed)
        {
            Label(_panel,T("saveError"),.12f,.5f,.88f,.68f);
            Button(_panel,"Retry",T("retry"),.3f,.28f,.7f,.43f,_flow.RetryLab);
            return;
        }
        var hero = _flow.ChoosingHero;
        var character = _characters.Get(hero.characterId);
        var portrait = Box(_panel, "Portrait", .27f, .84f, .36f, .96f).gameObject.AddComponent<Image>();
        int member = Array.FindIndex(_catalog.Rules.startExp, entry => entry.characterId == character.Id);
        portrait.sprite = _hud.MemberStatusViews[member].DisplayedPortrait ?? _sprites.LoadH1().Get(character.Id)?.Portrait ?? _sprites.Get(character.Sprite+SpriteAtlasService.FrontSuffix);
        portrait.preserveAspect = true;
        portrait.raycastTarget = false;
        string title = T("choose", character.Name);
        if (_catalog.Free)
            title = _flow.LearningLevel > 0 ? T("free.learn", character.Name, _flow.LearningLevel) : T("free.resume", character.Name);
        var heading = Label(_panel,title,.39f,.83f,.75f,.97f);
        heading.alignment = TextAnchor.MiddleLeft;
        heading.font = UiTypography.Display;
        int version = _lastVersion;
        var sheet = _catalog.Free ? null : _resources.Load<Texture2D>($"PassiveIcons/passives_{hero.characterId}");
        for (int i = 0; i < _flow.Choices.Length; i++)
        {
            var skill = _flow.Choices[i];
            int rank = hero.passives.FirstOrDefault(p => p.id == skill.id)?.rank ?? 0;
            float x = .035f + i * .315f;
            var card = Button(_panel, "Choice" + i, null, x, .08f, x + .30f, .79f,
                () => _flow.ChooseLab(hero.characterId, skill.id, version));
            DrawChoice(card, _catalog.Free ? _resources.Load<Texture2D>($"PassiveIcons/passives_{skill.iconSheet}") : sheet, _catalog, skill, rank);
            if (_catalog.Free) FixedLabel(card.transform, _flow.CardContext(skill), .38f, .57f, 13, CaravanUi.Gold, UiTypography.Strong, "Application");
        }
    }

    internal static void DrawChoice(Button card, Texture2D sheet, LabCatalog catalog, LabPassive skill, int rank)
    {
        var parent = card.transform;
        var plate = CaravanUi.Layer(parent, "SkillTitle", CaravanUi.Teal).rectTransform;
        plate.anchorMin = new Vector2(.055f, .835f);
        plate.anchorMax = new Vector2(.945f, .95f);
        card.targetGraphic = CaravanUi.Layer(parent, "Face", new Color32(26, 37, 60, 255), 6);
        CaravanUi.Layer(parent, "Frame", CaravanUi.Gold, 5);
        foreach (float x in new[] { 5.5f, -5.5f })
        {
            foreach (float y in new[] { 5.5f, -5.5f })
            {
                var corner = Box(parent, "Corner", 0, 0, 0, 0);
                corner.anchorMin = corner.anchorMax = new Vector2(x > 0 ? 0 : 1, y > 0 ? 0 : 1);
                corner.anchoredPosition = new Vector2(x, y);
                corner.sizeDelta = Vector2.one * 4;
                corner.localRotation = Quaternion.Euler(0, 0, 45);
                var gem = corner.gameObject.AddComponent<Image>();
                gem.color = CaravanUi.Gold;
                gem.raycastTarget = false;
            }
        }

        // 시트는 위쪽 왼쪽부터 3열 2행. 추첨한 자리와 무관하게 대원별 고정 순번을 쓴다.
        var slot = Box(parent, "Artwork", .06f, catalog.Free ? .58f : .375f, .94f, .835f);
        var icon = Box(slot, "SkillIcon", 0, 0, 1, 1).gameObject.AddComponent<RawImage>();
        int cell = skill.order - 1;
        icon.texture = sheet;
        icon.uvRect = new Rect(cell % 3 / 3f, (1 - cell / 3) * .5f, 1f / 3f, .5f);
        icon.raycastTarget = false;
        var fit = icon.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectRatio = 1;
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

        string level = rank == 0 ? catalog.Text("newRank", 1) : catalog.Text("upgrade", rank, rank + 1);
        float lineEnd = rank == 0 ? .31f : .20f;
        foreach (float start in new[] { .12f, 1f - lineEnd })
        {
            var line = Box(parent, "Divider", start, .335f, start + lineEnd - .12f, .335f);
            line.sizeDelta = Vector2.up;
            var bar = line.gameObject.AddComponent<Image>();
            bar.raycastTarget = false;
            bar.color = CaravanUi.Gold;
        }
        string effect = catalog.Effect(skill, rank, amount =>
            $"<color=#{ColorUtility.ToHtmlStringRGB(CaravanUi.Mint)}>{amount.Replace(" → ", "\u00a0→\u00a0")}</color>");
        FixedLabel(parent, catalog.Text(skill.id + ".name"), .835f, .95f, 19, CaravanUi.Cream, UiTypography.Display);
        FixedLabel(parent, level, .295f, .375f, 14, CaravanUi.Mint, UiTypography.Strong);
        FixedLabel(parent, effect, .045f, .29f, 13, CaravanUi.Cream, UiTypography.Body);
    }

    private void Clear()
    {
        _panel.gameObject.SetActive(true);
        _panel.SetAsLastSibling();
        _scenery.texture = _resources.Load<Texture2D>(_entrance ? "Art/H1/Caravan" : "Art/H1/meadow");
        foreach (Transform child in _panel) { child.gameObject.SetActive(false); UnityEngine.Object.Destroy(child.gameObject); }
        var board = CaravanUi.Layer(_panel, "Panel", new Color32(21, 29, 49, 235)).rectTransform;
        board.anchorMin = _entrance ? new Vector2(.155f, .006f) : new Vector2(.24f, .83f);
        board.anchorMax = _entrance ? new Vector2(.845f, .99f) : new Vector2(.76f, .97f);
    }

    private static RectTransform Box(Transform parent,string name,float left,float bottom,float right,float top)
    {
        var rect=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        rect.SetParent(parent,false);
        rect.anchorMin=new Vector2(left,bottom);
        rect.anchorMax=new Vector2(right,top);
        rect.offsetMin=rect.offsetMax=Vector2.zero;
        return rect;
    }

    private static void FixedLabel(Transform parent, string value, float bottom, float top, int size, Color color, Font font, string fieldName = "Label")
    {
        var label = Label(parent, "", .08f, bottom, .92f, top);
        label.name = fieldName;
        label.font = font;
        label.resizeTextForBestFit = false;
        label.fontSize = size;
        label.color = color;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        do
        {
            label.text = WrapWords(label, value);
            if (label.preferredHeight <= label.rectTransform.rect.height || label.fontSize <= 10)
            {
                break;
            }
            label.fontSize--;
        } while (true);
    }

    private static string WrapWords(Text label, string value)
    {
        var settings = label.GetGenerationSettings(Vector2.zero);
        float width = label.rectTransform.rect.width * label.pixelsPerUnit;
        var lines = new System.Collections.Generic.List<string>();
        string line = "";
        foreach (string word in value.Replace("한 번", "한\u00a0번").Split(' '))
        {
            string candidate = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && label.cachedTextGeneratorForLayout.GetPreferredWidth(candidate, settings) > width)
            {
                lines.Add(line);
                line = word;
            }
            else line = candidate;
        }
        lines.Add(line);
        return string.Join("\n", lines);
    }

    private static Text Label(Transform parent,string value,float x,float y,float right,float top)
    {
        var label=Box(parent,"Label",x,y,right,top).gameObject.AddComponent<Text>();
        label.font = UiTypography.Body;
        label.color = CaravanUi.Cream;
        label.alignment=TextAnchor.MiddleCenter;
        label.resizeTextForBestFit=true;
        label.resizeTextMinSize=10;
        label.resizeTextMaxSize=24;
        label.text=value;
        label.raycastTarget=false;
        return label;
    }

    private Button Button(Transform parent,string name,string value,float x,float y,float right,float top,Action action)
    {
        var box=Box(parent,name,x,y,right,top);
        var image=box.gameObject.AddComponent<Image>();
        CaravanUi.Panel(image, value == null ? CaravanUi.Slate : CaravanUi.Tile);
        var button=box.gameObject.AddComponent<Button>();
        button.targetGraphic=image;
        if (value != null)
        {
            var label = Label(box,value,.04f,.04f,.96f,.96f);
            label.font = UiTypography.Display;
            label.resizeTextMaxSize = 18;
            if (name == "Depart" || name == "Retry" || name == "LabEntry")
                CaravanUi.Action(button, CaravanUi.Gold, CaravanUi.Ink);
            if (name == "Reset" || name == "ClearBag" || name == "Confirm")
                label.color = CaravanUi.Coral;
        }
        button.onClick.AddListener(()=>action());
        return button;
    }
}
#endif
