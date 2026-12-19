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
    private RectTransform _panel;
    private Font _font;
    private LabMode _selected = LabMode.Command;
    private int _lastVersion = -1;
    private string _message;
    private bool _entrance;

    public LabPresenter(UI_LobbyView lobby, RunModel run, RunService flow, ProgressService progress,
        ISaveFileSystem files, ISceneReloader reloader, CharacterRepository characters, SpriteAtlasService sprites, ResourceService resources)
    {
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
        _font = _lobby.ToMapButton.GetComponentInChildren<Text>(true).font;
        if (LabProfile.Active == LabMode.Main)
            Button(_lobby.transform, "LabEntry", T("lab"), .77f, .82f, .96f, .92f, Open);
        _panel = Box(_lobby.transform.parent, "LabScreen", 0, 0, 1, 1);
        _panel.gameObject.AddComponent<Image>().color = new Color(.08f,.12f,.13f,.99f);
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
        Label(_panel, T("lab"), .14f,.82f,.86f,.98f);
        Button(_panel,"Command",T("command"),.18f,.69f,.49f,.81f,() => Select(LabMode.Command));
        Button(_panel,"Auto",T("auto"),.51f,.69f,.82f,.81f,() => Select(LabMode.Auto));
        bool readable = Store().TryPreview(out var stored);
        if (readable)
        {
            var data = _progress.LabSnapshot(stored, _catalog);
            var lines = data.heroes.Select(hero => T("hero", _characters.Get(hero.characterId).Name, hero.level)
                + "   " + string.Join(" · ", hero.passives.Select(p => T(p.id + ".name") + " " + T("newRank",p.rank))));
            Label(_panel,T(_selected == LabMode.Command ? "command" : "auto")+"   "+T("stones",data.soulStones)
                +"\n"+string.Join("\n",lines),.12f,.32f,.88f,.68f);
        }
        Label(_panel,readable ? _message : T("saveError"),.1f,.25f,.9f,.32f);
        Button(_panel,"ClearBag",T("clearBag"),.18f,.15f,.49f,.25f,()=>Confirm("clearBag")).interactable = readable;
        Button(_panel,"Reset",T("reset"),.51f,.15f,.82f,.25f,()=>Confirm("reset")).interactable = readable;
        Button(_panel,"Back",T("back"),.18f,.02f,.49f,.13f,()=> { _entrance=false; _panel.gameObject.SetActive(false); });
        Button(_panel,"Depart",T(_selected == LabMode.Auto ? "pending" : "depart"),.51f,.02f,.82f,.13f,()=>Write("depart"))
            .interactable = readable && _selected == LabMode.Command;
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
        if (_entrance) return;
        if (_run.Phase.CurrentValue != RunPhase.SkillChoice) { _panel.gameObject.SetActive(false); return; }
        if (_lastVersion == _flow.LabScreenVersion && _panel.gameObject.activeSelf) return;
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
        Label(_panel,T("choose",character.Name),.08f,.72f,.92f,.95f);
        int version = _lastVersion;
        for (int i=0;i<_flow.Choices.Length;i++)
        {
            var skill = _flow.Choices[i];
            int rank = hero.passives.FirstOrDefault(p=>p.id==skill.id)?.rank ?? 0;
            string caption = T(skill.id+".name")+"\n"+(rank==0 ? T("newRank",1) : T("upgrade",rank,rank+1))
                +"\n"+T(skill.id+".effect",skill.values[rank]);
            float x=.04f+i*.31f;
            Button(_panel,"Choice"+i,caption,x,.12f,x+.29f,.55f,()=>_flow.ChooseLab(hero.characterId,skill.id,version));
            var portrait = Box(_panel,"Portrait",x+.08f,.56f,x+.21f,.71f).gameObject.AddComponent<Image>();
            portrait.sprite = _sprites.Get(character.Sprite+SpriteAtlasService.FrontSuffix);
            portrait.preserveAspect = true;
        }
    }

    private void Clear()
    {
        _panel.gameObject.SetActive(true);
        _panel.SetAsLastSibling();
        foreach (Transform child in _panel) { child.gameObject.SetActive(false); UnityEngine.Object.Destroy(child.gameObject); }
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

    private void Label(Transform parent,string value,float x,float y,float right,float top)
    {
        var label=Box(parent,"Label",x,y,right,top).gameObject.AddComponent<Text>();
        label.font=_font;
        label.alignment=TextAnchor.MiddleCenter;
        label.resizeTextForBestFit=true;
        label.resizeTextMinSize=10;
        label.resizeTextMaxSize=24;
        label.text=value;
        label.raycastTarget=false;
    }

    private Button Button(Transform parent,string name,string value,float x,float y,float right,float top,Action action)
    {
        var box=Box(parent,name,x,y,right,top);
        var image=box.gameObject.AddComponent<Image>();
        image.color=new Color(.24f,.32f,.34f);
        var button=box.gameObject.AddComponent<Button>();
        button.targetGraphic=image;
        Label(box,value,.04f,.04f,.96f,.96f);
        button.onClick.AddListener(()=>action());
        return button;
    }
}
#endif
