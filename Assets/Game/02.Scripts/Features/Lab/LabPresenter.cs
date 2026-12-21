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
    private readonly LabCatalog _catalog;
    private readonly ResourceService _resources;
    private RectTransform _panel;
    private RawImage _scenery;
    private RawImage _backdrop;
    private readonly UI_BattleHudView _hud;
    private LabMode _selected = LabMode.Command;
    private int _lastVersion = -1;
    private float _lastCardWidth;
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
    private SaveService Store() => new(_files, LabProfile.Directory(SaveService.DefaultDirectory(), _selected));

    private void DrawEntry()
    {
        Clear();
        FontNoticeUi.Attach(_panel);
        var banner = Label(_panel, T("lab"), .18f,.82f,.82f,.965f);
        banner.font = UiTypography.Display;
        banner.resizeTextMaxSize = 29;
        banner.color = CaravanUi.Gold;
        var command = Button(_panel,"Command",T("command"),.18f,.69f,.49f,.81f,() => Select(LabMode.Command));
        var auto = Button(_panel,"Auto",T("auto"),.51f,.69f,.82f,.81f,() => Select(LabMode.Auto));
        var selected = _selected == LabMode.Command ? command : auto;
        CaravanUi.Action(selected, CaravanUi.Teal, CaravanUi.Mint);
        var selectedLabel = selected.GetComponentInChildren<Text>();
        selectedLabel.text = "✓ " + selectedLabel.text;
        bool readable = Store().TryPreview(out var stored);
        if (readable)
        {
            var data = _progress.LabSnapshot(stored, _catalog);
            var wallet = Label(_panel, T("stones", data.soulStones), .19f,.605f,.81f,.675f);
            wallet.color = CaravanUi.Gold;
            wallet.font = UiTypography.Strong;
            wallet.resizeTextMaxSize = 16;
            DrawTeam(data);
        }
        Label(_panel,readable ? _message : T("saveError"),.1f,.25f,.9f,.32f);
        Button(_panel,"ClearBag",T("clearBag"),.18f,.15f,.49f,.25f,()=>Confirm("clearBag")).interactable = readable;
        Button(_panel,"Reset",T("reset"),.51f,.15f,.82f,.25f,()=>Confirm("reset")).interactable = readable;
        Button(_panel,"Back",T("back"),.18f,.02f,.49f,.13f,()=> { _entrance=false; _panel.gameObject.SetActive(false); });
        Button(_panel,"Depart",T("depart"),.51f,.02f,.82f,.13f,()=>Write("depart"))
            .interactable = readable;
    }

    private void DrawTeam(SaveData data)
    {
        bool showSkills = data.heroes.Any(hero => hero.passives.Count > 0);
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
            if (showSkills)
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
            (action == "depart" && !LabProfile.Switch(_selected,_catalog.Rules.stageId,_reloader)))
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
        float width = _panel.rect.width;
        if (_lastVersion == _flow.LabScreenVersion && _panel.gameObject.activeSelf && Mathf.Approximately(width, _lastCardWidth)) return;
        _lastCardWidth = width;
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
        var portrait = Box(_panel, "Portrait", .26f, .8f, .38f, .97f).gameObject.AddComponent<Image>();
        int member = Array.FindIndex(_catalog.Rules.startExp, entry => entry.characterId == character.Id);
        portrait.sprite = _hud.MemberStatusViews[member].DisplayedPortrait ?? _sprites.LoadH1().Get(character.Id)?.Portrait ?? _sprites.Get(character.Sprite+SpriteAtlasService.FrontSuffix);
        portrait.preserveAspect = true;
        portrait.raycastTarget = false;
        var heading = Label(_panel,T("choose",character.Name),.39f,.79f,.87f,.975f);
        heading.alignment = TextAnchor.MiddleLeft;
        heading.font = UiTypography.Display;
        int version = _lastVersion;
        for (int i=0;i<_flow.Choices.Length;i++)
        {
            var skill = _flow.Choices[i];
            int rank = hero.passives.FirstOrDefault(p=>p.id==skill.id)?.rank ?? 0;
            float x = .035f + i * .315f;
            var card = Button(_panel, "Choice"+i, null, x,.08f,x+.30f,.76f,
                ()=>_flow.ChooseLab(hero.characterId,skill.id,version));
            var parent = card.transform;
            var plate = CaravanUi.Layer(parent, "SkillTitle", CaravanUi.Teal).rectTransform;
            plate.anchorMin = new Vector2(.035f,.695f);
            plate.anchorMax = new Vector2(.965f,.965f);
            FixedLabel(parent, T(skill.id+".name"), .695f,.965f,20, CaravanUi.Cream, UiTypography.Display);
            FixedLabel(parent, rank==0 ? T("newRank",1) : T("upgrade",rank,rank+1), .55f,.69f,14, CaravanUi.Mint, UiTypography.Strong);
            FixedLabel(parent, _catalog.Effect(skill, rank), .05f,.55f,13, CaravanUi.Cream, UiTypography.Body);
        }
    }

    private void Clear()
    {
        _panel.gameObject.SetActive(true);
        _panel.SetAsLastSibling();
        _scenery.texture = _resources.Load<Texture2D>(_entrance ? "Art/H1/Caravan" : "Art/H1/meadow");
        foreach (Transform child in _panel) { child.gameObject.SetActive(false); UnityEngine.Object.Destroy(child.gameObject); }
        var board = CaravanUi.Layer(_panel, "Panel", new Color32(21, 29, 49, 235)).rectTransform;
        board.anchorMin = _entrance ? new Vector2(.155f, .006f) : new Vector2(.24f, .78f);
        board.anchorMax = _entrance ? new Vector2(.845f, .99f) : new Vector2(.76f, .99f);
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

    private void FixedLabel(Transform parent, string value, float bottom, float top, int size, Color color, Font font)
    {
        var label = Label(parent, "", .045f,bottom,.955f,top);
        label.font = font;
        label.resizeTextForBestFit = false;
        label.fontSize = size;
        label.color = color;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        Canvas.ForceUpdateCanvases();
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
        label.text = string.Join("\n", lines);
    }

    private Text Label(Transform parent,string value,float x,float y,float right,float top)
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
