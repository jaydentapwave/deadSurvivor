using System;
using System.Linq;
using System.Collections.Generic;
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

    private ItemRepository _items;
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
        _catalog = new LabCatalog(_resources);
        _items = _progress.ExpeditionItems;
        _preview = new SaveService(_files, LabProfile.Directory(SaveService.DefaultDirectory(), LabMode.Command));
        DrawEntry();
    }

    private string T(string key, params object[] args) => _catalog.Text(key, args);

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

        Board(.068f, .105f, .478f, .836f);
        Board(.49f, .105f, .932f, .836f);
        Heading(T("out.team"), .09f, .716f, .265f, .829f, 21, Cream);
        Heading(T("out.stage"), .51f, .716f, .912f, .829f, 21, Cream);
        bool readable = _preview.TryPreview(out var stored);
        bool armed = false;
        if (readable)
        {
            var data = _progress.LabSnapshot(stored, _catalog);
            armed = data.choice.NeedsRecovery || _progress.HasFreeAttacker(data);
            Heading(T("stones", data.soulStones), .268f, .719f, .455f, .82f, 16, Gold);
            DrawTeam(data);
        }
        else
        {
            Label(_panel, T("saveError"), .09f, .30f, .45f, .6f).color = Coral;
        }

        Heading(T("out.stageName"), .51f, .57f, .912f, .705f, 27, Gold);
        Label(_panel, T("out.guide"), .54f, .36f, .882f, .56f).resizeTextMaxSize = 16;
        var depart = Button(_panel, "Depart", T("out.start"), .53f, .155f, .892f, .32f, OnDepartClicked);
        Action(depart, Gold, Ink);
        depart.interactable = readable && armed;
        depart.GetComponentInChildren<Text>().resizeTextMaxSize = 24;
        if (readable && !armed)
        {
            message = T("free.noAttack");
        }
        var footer = Box(_panel, "SaveNotice", .491f, .01f, .931f, .095f);
        Panel(footer.gameObject.AddComponent<Image>(), new Color32(28, 30, 24, 225));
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
        Panel(board.gameObject.AddComponent<Image>(), new Color32(28, 38, 32, 243));
        Trim(board, true);
    }

    private Text Heading(string value, float left, float bottom, float right, float top, int size, Color color)
    {
        var label = Label(_panel, value, left, bottom, right, top);
        label.font = UiTypography.Display;
        label.resizeTextMaxSize = size;
        label.color = color;
        return label;
    }

    private void DrawTeam(SaveData data)
    {
        for (int i = 0; i < data.heroes.Count; i++)
        {
            var hero = data.heroes[i];
            float left = .088f + i % 2 * .19f;
            float y = .428f - i / 2 * .284f;
            var card = Button(_panel, "Member" + i, null, left, y, left + .18f, y + .267f,
                () => ShowDetails(hero));
            var window = Box(card.transform, "Window", .03f, .414f, .97f, .964f);
            var portrait = Box(window, "Portrait", 0, 0, 1, 1);
            var face = portrait.gameObject.AddComponent<RawImage>();
            var art = ForestCastArt.PartyArt(_resources, hero.characterId);
            if (art != null)
            {
                face.texture = art.texture;
                float height = art.rect.width / art.texture.height;
                face.uvRect = new Rect(0, 1 - height, 1, height);
            }
            else
            {
                face.texture = SeolhwaMotionLibrary.LoadPortrait(_resources, hero.characterId);
            }
            Trim(card.transform);
            face.raycastTarget = false;
            var fit = portrait.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = 1;
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            var name = Label(card.transform, HeroName(hero), .02f, .196f, .98f, .40f);
            name.resizeTextMaxSize = 13;
            name.font = UiTypography.Strong;
            var items = hero.items.Select(item => item.ToBagItem()).ToList();
            int index = _items.Anchor(items).slot;
            string weapon = index < 0 ? T("free.unarmed") : _items.Get(items[index].ItemId).Name;
            var summary = Label(card.transform, weapon, .02f, .006f, .98f, .196f);
            summary.resizeTextMaxSize = 12;
            summary.color = Gold;
        }
    }

    private string HeroName(HeroSaveData hero) => T("hero", _characters.Get(hero.characterId).Name, hero.level);

    private void ShowDetails(HeroSaveData hero)
    {
        Clear();
        Board(.075f, .07f, .925f, .94f);
        var body = ForestCastArt.PartyArt(_resources, hero.characterId);
        if (body != null)
        {
            var heroImage = Box(_panel, "Hero", .115f, .687f, .25f, .91f).gameObject.AddComponent<Image>();
            heroImage.raycastTarget = false;
            heroImage.preserveAspect = true;
            heroImage.sprite = body;
        }
        Heading(HeroName(hero), .25f, .817f, .75f, .922f, 26, Gold);
        var growth = _catalog.Rules.GrowthFor(hero.characterId);
        string progress = _catalog.HasLearnablePassive(hero)
            ? T("free.growth", hero.exp, _catalog.Rules.expPerLevel, growth.NextSkillLevel(hero.level))
            : T("free.learnedAll", hero.exp, _catalog.Rules.expPerLevel);
        Heading(progress, .1f, .75f, .9f, .817f, 15, Cream);
        var stats = HeroStatMath.Expedition(_catalog.Rules, hero.level);
        Heading(T("out.baseStats", stats.hp, stats.atk, stats.def * 100f),
            .1f, .675f, .9f, .75f, 17, Gold);
        Heading(T("out.bag"), .1f, .565f, .49f, .67f, 18, Mint);
        Heading(T("out.passives"), .51f, .565f, .9f, .67f, 18, Mint);
        var equipment = hero.items.OrderBy(i => i.y).ThenBy(i => i.x)
            .Select(item => _items.Get(item.itemId).Name);
        var skills = hero.passives.Select(p => T(p.id + ".name") + " " + T("newRank", p.rank) + (hero.activeCards.Contains(p.id) ? " · 장착" : " · 보관"));
        DetailList(equipment, .105f, .485f);
        DetailList(skills, .515f, .895f);
        if (hero.passives.Count > 0)
            Button(_panel, "EditCards", "장착 변경", .67f, .095f, .89f, .215f,
                () => DrawCards(hero, new List<string>(hero.activeCards)));
        Button(_panel, "CloseDetails", T("back"), .35f, .095f, .65f, .215f, () => DrawEntry());
    }

    private void DrawCards(HeroSaveData hero, List<string> draft, string focus = null, string error = null)
    {
        Clear();
        Board(.04f, .035f, .96f, .965f);
        Heading(HeroName(hero) + " · 패시브 정비", .1f, .85f, .9f, .94f, 24, Gold);
        var invalid = draft.Where(id => !_catalog.MeetsRequirements(id, draft)).ToList();
        for (int i = 0; i < hero.passives.Count; i++)
        {
            var rank = hero.passives[i];
            bool selected = draft.Contains(rank.id);
            bool valid = !invalid.Contains(rank.id);
            float x = .07f + i % 4 * .218f;
            float y = .72f - i / 4 * .122f;
            var card = Button(_panel, "Card_" + rank.id, null, x, y, x + .205f, y + .11f, () =>
            {
                if (!draft.Remove(rank.id) && draft.Count < 3) draft.Add(rank.id);
                DrawCards(hero, draft, rank.id);
            });
            var name = Label(card.transform, T(rank.id + ".name"), .03f, .46f, .97f, .96f);
            Action(card, selected ? Teal : Ink, valid ? Mint : Coral);
            name.font = UiTypography.Strong;
            name.resizeTextMaxSize = 18;
            var state = Label(card.transform, (selected ? "장착" : "보관") + " · " + rank.rank + "단계",
                .02f, .04f, .98f, .46f);
            state.color = valid ? Cream : Coral;
            state.resizeTextMaxSize = 14;
        }
        var selectedId = focus ?? draft.FirstOrDefault() ?? hero.passives.First().id;
        var current = hero.passives.First(p => p.id == selectedId);
        var skill = _catalog.Cards[selectedId];
        string effect = _catalog.Text(selectedId + ".effect", skill.values[current.rank - 1]);
        Heading(T(selectedId + ".name") + " · " + effect, .065f, .255f, .935f, .337f, 16, Cream);
        string Need(string id) => T(id + ".name") + "에 " +
            string.Join(" 또는 ", _catalog.Cards[id].requires.Select(dep => T(dep + ".name"))) + " 장착 필요";
        string hint = invalid.Count > 0 ? string.Join(" · ", invalid.Select(Need)) :
            skill.requires.Length > 0 ? Need(selectedId) : "장착한 카드를 눌러 자리를 비운 뒤 보관 카드를 선택하세요.";
        Heading(error ?? $"장착 {draft.Count}/3 · {hint}", .065f, .186f, .935f, .254f, 14, invalid.Count > 0 ? Coral : Mint);
        Button(_panel, "CancelCards", T("cancel"), .22f, .065f, .48f, .17f, () => ShowDetails(hero));
        var confirm = Button(_panel,"SaveCards","장착 확정",.52f,.065f,.78f,.17f,() =>
        {
            if (_preview.TryPreview(out var stored) && _preview.CanSave)
            {
                var saved = _progress.LabSnapshot(stored, _catalog);
                var owner = saved.heroes.First(h => h.characterId == hero.characterId);
                if (_catalog.ValidLoadout(owner, draft) && owner.activeCards.SequenceEqual(hero.activeCards))
                {
                    owner.activeCards = new List<string>(draft);
                    if (_preview.TrySave(saved, out _) == SaveResult.Saved) { ShowDetails(owner); return; }
                }
            }
            DrawCards(hero, draft, selectedId, T("saveError"));
        });
        confirm.interactable = _catalog.ValidLoadout(hero, draft);
    }

    private void DetailList(System.Collections.Generic.IEnumerable<string> entries, float left, float right)
    {
        var inset = Box(_panel, "List", left, .235f, right, .56f);
        Panel(inset.gameObject.AddComponent<Image>(), Ink);
        string text = string.Join("  ·  ", entries);
        var label = Label(_panel, text.Length == 0 ? T("out.empty") : text, left + .012f, .255f, right - .012f, .525f);
        label.alignment = TextAnchor.UpperCenter;
        label.resizeTextMaxSize = 15;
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
        FinishTransition(LabProfile.Switch(LabMode.Command, _catalog.Rules.stageId, SceneReloader.ToMain));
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
        Label(_panel, T("out.confirm"), .15f, .45f, .85f, .55f).resizeTextMaxSize = 14;
        Button(_panel, "Cancel", T("cancel"), .18f, .29f, .49f, .415f, () => DrawEntry());
        Button(_panel, "Confirm", T("confirm"), .51f, .29f, .82f, .415f, () =>
        {
            var result = _progress.WriteLabProfile(_preview, _catalog, action);
            DrawEntry(result == SaveResult.Saved ? null : T("saveError"));
        });
    }
#endif
}
