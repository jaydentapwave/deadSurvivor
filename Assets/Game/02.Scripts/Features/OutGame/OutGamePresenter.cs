using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VContainer.Unity;
using static ExpeditionUi;
using static CaravanUi;

public sealed class OutGamePresenter : IInitializable, IDisposable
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
    private readonly SpriteAtlasService _atlas;
    public void Dispose() => _atlas.Dispose();
    internal string PreviewDirectory => _preview.FirstAccessDirectory;

    public OutGamePresenter(RectTransform panel, ResourceService resources, ProgressService progress,
        CharacterRepository characters, ISaveFileSystem files)
    {
        _panel = panel;
        _resources = resources;
        _atlas = new SpriteAtlasService(resources);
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
        var road = _resources.Load<Sprite>("Art/ForestCast/fp_road_camp");
        var scene = ForestWindow.Picture(_panel, "Camp", road, 0, 0, 1, 1);
        scene.preserveAspect = false;
        scene.color = new Color(.76f, .76f, .79f);
        ForestWindow.Panel(_panel, "Dusk", "shade");
    }

    private void DrawEntry(string message = null)
    {
        Clear();
        FontNoticeUi.Attach(_panel);
        ForestWindow.Title(_panel, T("out.title"), .906f, .52f);
        Heading(T("out.stageName"), .27f, .75f, .73f, .846f, 15, ForestWindow.Sand);
        bool readable = _preview.TryPreview(out var stored);
        bool armed = false;
        if (readable)
        {
            var data = _progress.LabSnapshot(stored, _catalog);
            armed = data.choice.NeedsRecovery || _progress.HasFreeAttacker(data);
            Heading(T("stones", data.soulStones), .76f, .85f, .963f, .965f, 13, ForestWindow.Sand);
            DrawTeam(data);
        }
        else
        {
            Label(_panel, T("saveError"), .1f, .30f, .9f, .6f).color = Coral;
        }

        var depart = Button(_panel, "Depart", T("out.start"), .374f, .088f, .626f, .21f, OnDepartClicked);
        ForestWindow.Action(depart, "finish", 18);
        depart.interactable = readable && armed;
        if (readable && !armed)
        {
            message = T("free.noAttack");
        }
        if (message != null)
            Heading(message, .09f, .211f, .91f, .269f, 11, Coral);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        AddProfileTools(readable);
#endif
    }

    private void Board(float left, float bottom, float right, float top)
    {
        ForestWindow.Panel(_panel, "Board", "dialog", left, bottom, right, top);
    }

    private Sprite Gear(string itemId)
    {
        var key = _items.Get(itemId).Icon;
        return !string.IsNullOrEmpty(key) && _atlas.TryGet(key, out var icon) ? icon : null;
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
            float step = .82f / data.heroes.Count;
            float left = .09f + step * i;
            var card = Button(_panel, "Member" + i, null, left + .009f, .273f, left + step - .009f, .743f,
                () => ShowDetails(hero));
            ForestLootUi.Skin(card.image, "bag");
            var art = ForestCastArt.PartyArt(_resources, hero.characterId);
            var actor = ForestWindow.Picture(card.transform, "Member", art, .1f, .406f, .9f, .922f);
            if (art == null)
            {
                var fallback = Box(actor.transform, "Face", 0, 0, 1, 1).gameObject.AddComponent<RawImage>();
                fallback.texture = SeolhwaMotionLibrary.LoadPortrait(_resources, hero.characterId);
                fallback.raycastTarget = false;
            }
            var name = Label(card.transform, HeroName(hero), .04f, .254f, .96f, .411f);
            name.font = UiTypography.Strong;
            name.resizeTextMaxSize = 13;
            var items = hero.items.Select(item => item.ToBagItem()).ToList();
            int index = _items.Anchor(items).slot;
            string weapon = index < 0 ? T("free.unarmed") : _items.Get(items[index].ItemId).Name;
            ForestWindow.Panel(card.transform, "Weapon", "back", .092f, .072f, .908f, .243f);
            if (index >= 0)
                ForestWindow.Picture(card.transform, "Icon", Gear(items[index].ItemId), .129f, .09f, .326f, .224f);
            var summary = Label(card.transform, weapon, index >= 0 ? .318f : .12f, .075f, .88f, .238f);
            summary.resizeTextMaxSize = 11;
            summary.color = ForestWindow.Sand;
        }
    }

    private string HeroName(HeroSaveData hero) => T("hero", _characters.Get(hero.characterId).Name, hero.level);

    private void ShowDetails(HeroSaveData hero)
    {
        Clear();
        Board(.079f, .085f, .921f, .915f);
        var body = ForestCastArt.PartyArt(_resources, hero.characterId);
        ForestWindow.Picture(_panel, "Hero", body, .121f, .404f, .343f, .798f);
        Heading(HeroName(hero), .094f, .31f, .37f, .411f, 17, Gold);
        Heading(T("out.details"), .405f, .772f, .867f, .885f, 20, Cream);
        var growth = _catalog.Rules.GrowthFor(hero.characterId);
        string progress = _catalog.HasLearnablePassive(hero)
            ? T("free.growth", hero.exp, _catalog.Rules.expPerLevel, growth.NextSkillLevel(hero.level))
            : T("free.learnedAll", hero.exp, _catalog.Rules.expPerLevel);
        Heading(progress, .377f, .684f, .889f, .765f, 12, ForestWindow.Sand);
        var stats = HeroStatMath.Expedition(_catalog.Rules, hero.level);
        Heading(T("out.baseStats", stats.hp, stats.atk, stats.def * 100f), .371f, .6f, .897f, .686f, 13, Cream);
        Heading(T("out.bag"), .386f, .49f, .609f, .595f, 14, ForestWindow.Jade);
        Heading(T("out.passives"), .625f, .49f, .879f, .595f, 14, ForestWindow.Jade);
        var equipment = hero.items.OrderBy(i => i.y).ThenBy(i => i.x)
            .Select(item => _items.Get(item.itemId).Name);
        var skills = hero.passives.Select(p => T(p.id + ".name") + " " + T("newRank", p.rank) + (hero.activeCards.Contains(p.id) ? " · 장착" : " · 보관"));
        DetailList(equipment, .37f, .615f);
        DetailList(skills, .627f, .889f);
        if (hero.passives.Count > 0)
            ForestWindow.Action(Button(_panel, "EditCards", "장착 변경", .63f, .136f, .884f, .238f,
                () => DrawCards(hero, new List<string>(hero.activeCards))), "equip", 14);
        ForestWindow.Action(Button(_panel, "CloseDetails", T("back"), .131f, .136f, .333f, .238f, () => DrawEntry()), "back", 14);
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
            var name = Label(card.transform, T(rank.id + ".name"), .25f, .46f, .97f, .96f);
            ForestLootUi.Skin(card.image, selected ? "equip" : "back");
            name.color = valid ? Cream : Coral;
            ForestWindow.Panel(card.transform, "Effect", "pc_art_" + rank.id, .025f, .085f, .248f, .915f).preserveAspect = true;
            name.font = UiTypography.Strong;
            name.resizeTextMaxSize = 18;
            var state = Label(card.transform, (selected ? "장착" : "보관") + " · " + rank.rank + "단계",
                .25f, .04f, .98f, .46f);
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
        ForestWindow.Action(Button(_panel, "CancelCards", T("cancel"), .22f, .065f, .48f, .17f, () => ShowDetails(hero)), "back", 14);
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
        ForestWindow.Action(confirm, "finish", 14);
        confirm.interactable = _catalog.ValidLoadout(hero, draft);
    }

    private void DetailList(System.Collections.Generic.IEnumerable<string> entries, float left, float right)
    {
        var inset = ForestWindow.Panel(_panel, "List", "back", left, .261f, right, .488f);
        var text = string.Join("  ·  ", entries);
        var scroll = inset.gameObject.AddComponent<ScrollRect>();
        inset.raycastTarget = true;
        scroll.viewport = Box(inset.transform, "Viewport", .035f, .065f, .965f, .935f);
        scroll.viewport.gameObject.AddComponent<RectMask2D>();
        var label = Label(scroll.viewport, text.Length == 0 ? T("out.empty") : text, 0, 1, 1, 1);
        label.alignment = TextAnchor.UpperCenter;
        label.resizeTextForBestFit = false;
        label.fontSize = 11;
        label.raycastTarget = true;
        label.rectTransform.pivot = Vector2.up;
        label.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = label.rectTransform;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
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
        var clear = Button(_panel, "ClearBag", T("clearBag"), .712f, .016f, .84f, .088f, () => Confirm("clearBag"));
        var reset = Button(_panel, "Reset", T("reset"), .848f, .016f, .983f, .088f, () => Confirm("reset"));
        foreach (var tool in new[] { clear, reset })
        {
            ForestWindow.Action(tool, "back", 10);
            tool.interactable = readable;
        }
    }

    private void Confirm(string action)
    {
        Clear();
        Board(.13f, .24f, .87f, .76f);
        Heading(T("ask", T(action)), .15f, .55f, .85f, .72f, 23, Gold);
        Label(_panel, T("out.confirm"), .15f, .45f, .85f, .55f).resizeTextMaxSize = 14;
        ForestWindow.Action(Button(_panel, "Cancel", T("cancel"), .18f, .29f, .49f, .415f, () => DrawEntry()), "back", 15);
        var accept = Button(_panel, "Confirm", T("confirm"), .51f, .29f, .82f, .415f, () =>
        {
            var result = _progress.WriteLabProfile(_preview, _catalog, action);
            DrawEntry(result == SaveResult.Saved ? null : T("saveError"));
        });
        ForestWindow.Action(accept, "danger", 15);
    }
#endif
}
