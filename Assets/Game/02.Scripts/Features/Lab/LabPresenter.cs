using static ExpeditionUi;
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
    private readonly CharacterRepository _characters;
    private readonly SpriteAtlasService _sprites;
    private readonly LabCatalog _catalog;
    private readonly ResourceService _resources;
    private RectTransform _panel;
    private RawImage _scenery;
    private RawImage _backdrop;
    private readonly UI_BattleHudView _hud;
    private int _lastVersion = -1;
    private Vector2 _lastPanelSize;

    public LabPresenter(UI_LobbyView lobby, RunModel run, RunService flow,
        CharacterRepository characters, SpriteAtlasService sprites, ResourceService resources, UI_BattleHudView hud)
    {
        _resources = resources;
        _hud = hud;
        _lobby = lobby;
        _run = run;
        _flow = flow;
        _characters = characters;
        _sprites = sprites;
        _catalog = new LabCatalog(resources);
    }

    public void Initialize()
    {
        if (LabProfile.Active == LabMode.Main)
        {
            Button(_lobby.transform, "LabEntry", T("lab"), .77f, .82f, .96f, .92f, OnEntryClicked);
            return;
        }
        var canvas = _lobby.GetComponentInParent<Canvas>().rootCanvas.transform;
        _backdrop = Box(canvas, "LabBackdrop", 0, 0, 1, 1).gameObject.AddComponent<RawImage>();
        _backdrop.color = CaravanUi.Ink;
        _backdrop.raycastTarget = false;
        _backdrop.transform.SetAsFirstSibling();
        _backdrop.gameObject.SetActive(false);
        _panel = Box(_lobby.transform.parent, "LabScreen", 0, 0, 1, 1);
        _scenery = _panel.gameObject.AddComponent<RawImage>();
        _scenery.color = new Color32(169, 165, 148, 255);
        _panel.gameObject.SetActive(false);
    }

    private string T(string key, params object[] args) => _catalog.Text(key, args);

    private void OnEntryClicked()
    {
        if (SceneReloader.ToOutGame.TryReloadActiveScene())
        {
            _lobby.gameObject.SetActive(false);
        }
    }

    public void Tick()
    {
        var phase = _run.Phase.CurrentValue;
        if (_panel == null)
        {
            return;
        }
        bool cover = phase is RunPhase.SkillChoice or RunPhase.Result or RunPhase.Map or RunPhase.Prep
            || (phase == RunPhase.Shop && !LabProfile.Free);
        if (cover && _backdrop.texture == null)
        {
            _backdrop.texture = _sprites.Forest?.Road.texture ?? _resources.Load<Texture2D>("Art/H1/meadow");
            _backdrop.color = new Color32(168, 164, 151, 255);
        }
        if (_backdrop.gameObject.activeSelf != cover) _backdrop.gameObject.SetActive(cover);
        if (_run.Phase.CurrentValue != RunPhase.SkillChoice) { _panel.gameObject.SetActive(false); return; }
        var panelSize = _panel.rect.size;
        if (panelSize.x <= 0 || panelSize.y <= 0 ||
            (_lastVersion == _flow.LabScreenVersion && _panel.gameObject.activeSelf && panelSize == _lastPanelSize))
        {
            return;
        }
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
        int member = Array.FindIndex(_catalog.Rules.startExp, entry => entry.characterId == character.Id);
        var portrait = _hud.MemberStatusViews[member].DisplayedPortrait
            ?? _sprites.LoadH1().Get(character.Id)?.Portrait
            ?? _sprites.Get(character.Sprite + SpriteAtlasService.FrontSuffix);
        DrawHeader(portrait, character.Name, _flow.LearningLevel > 0 ? _flow.LearningLevel : hero.level);

        // 16:9 시안의 카드 비율을 유지하고 넓은 화면에서는 가운데에 모은다.
        float width = Mathf.Min(panelSize.x * .192f, panelSize.y * .342f);
        float w = width / panelSize.x;
        float h = width * 708f / 400f / panelSize.y;
        var choices = _flow.Choices;
        int version = _lastVersion;
        for (int i = 0; i < choices.Length; i++)
        {
            var skill = choices[i];
            int rank = hero.passives.FirstOrDefault(p => p.id == skill.id)?.rank ?? 0;
            float center = .5f + (i - (choices.Length - 1) * .5f) * w * 1.128f;
            var card = Button(_panel, "Choice" + i, null, center - w * .5f, .48f - h * .5f,
                center + w * .5f, .48f + h * .5f, () => _flow.ChooseLab(hero.characterId, skill.id, version));
            DrawChoice(card, skill, rank, _flow.CardWeapon(skill));
        }
    }

    private RawImage Picture(Transform parent, string name, string asset, float l, float b, float r, float t)
    {
        var picture = Box(parent, name, l, b, r, t).gameObject.AddComponent<RawImage>();
        picture.texture = _resources.Load<Texture2D>("Art/PassiveCards/pc_" + asset);
        picture.raycastTarget = false;
        return picture;
    }

    private void DrawHeader(Sprite face, string name, int level)
    {
        var heading = Box(_panel, "Heading", 0, .82f, 1, 1);
        float height = heading.rect.height;
        float unit = height / heading.rect.width;
        Picture(heading, "Leaves", "heading", .5f - 1.8f * unit, .25f, .5f + 1.8f * unit, .75f);
        Caption(heading, "Title", T("card.title"), .33f, .1f, .67f, .9f, height * .255f, UiTypography.Strong, CaravanUi.Cream);
        var medallion = Picture(heading, "Medallion", "portrait", .043f, .225f, .043f + .55f * unit, .775f);
        medallion.gameObject.AddComponent<Mask>();
        var portrait = Box(medallion.transform, "Portrait", .11f, .1f, .89f, .88f).gameObject.AddComponent<Image>();
        portrait.sprite = face;
        portrait.preserveAspect = true;
        portrait.raycastTarget = false;
        float left = .048f + .58f * unit;
        Caption(heading, "Hero", name, left, .46f, .32f, .78f, height * .15f, UiTypography.Strong, CaravanUi.Cream, TextAnchor.MiddleLeft);
        Caption(heading, "Level", T("card.level", level), left, .22f, .32f, .46f, height * .12f, UiTypography.Body, CaravanUi.Gold, TextAnchor.MiddleLeft);
    }

    private static (string highlight, string ribbon) Palette(string id) => id switch
    {
        "bleed" or "execute" => ("FF8995", "8b203c"),
        "siphon" or "instinct" or "bash" => ("82F4D8", "135347"),
        "steel" => ("8DDCFF", "154e77"),
        "slaughter" => ("FF9AEA", "742268"),
        "heavy" => ("FF966E", "722736"),
        "ignite" or "spread" or "detonate" => ("FFA369", "872f18"),
        _ => ("FFCE6D", "772f17")
    };

    internal static string CardEffect(LabCatalog catalog, LabPassive skill, int rank)
    {
        string Amount(int multiplier)
        {
            float next = skill.values[rank] * multiplier;
            return rank == 0 ? next.ToString("0.##") :
                catalog.Text("rankChange", skill.values[rank - 1] * multiplier, next);
        }
        return catalog.Text("card." + skill.id, Amount(1), Palette(skill.id).highlight, Amount(3));
    }

    private void DrawChoice(Button card, LabPassive skill, int rank, ItemData weapon)
    {
        var root = (RectTransform)card.transform;
        float w = root.rect.width;
        card.image.color = Color.clear;
        var frame = Picture(root, "Frame", "frame_" + skill.id, 0, 0, 1, 1);
        card.targetGraphic = frame;
        var shadow = frame.gameObject.AddComponent<Shadow>();
        shadow.effectDistance = new Vector2(0, -w * .025f);
        shadow.effectColor = new Color(0, 0, 0, .65f);
        var art = Box(root, "Artwork", .12f, .48f, .88f, .909f);
        Picture(art, "SkillIcon", "art_" + skill.id, 0, 0, 1, 1);
        float flag = skill.id switch { "spread" => .4f, "execute" or "blastRadius" => .06f, _ => .09f };
        Picture(root, "Ribbon", "flag_" + Palette(skill.id).ribbon, flag, .865f, flag + .18f, .99f);
        Caption(root, "Rank", T("newRank", rank + 1), flag, .91f, flag + .18f, .986f, w * .051f, UiTypography.Strong, CaravanUi.Cream);
        Caption(root, "Name", T(skill.id + ".name"), .04f, .335f, .96f, .425f, w * .098f, UiTypography.Strong, CaravanUi.Cream);
        Caption(root, "Effect", CardEffect(_catalog, skill, rank), .044f, .178f, .956f, .325f, w * .063f, UiTypography.Body, CaravanUi.Cream);
        var label = Caption(root, "Application", weapon.Name, .22f, .048f, .9f, .135f, w * .067f, UiTypography.Strong, CaravanUi.Gold);
        float start = .5f - (label.preferredWidth / w + .15f) * .5f;
        label.rectTransform.anchorMin = new Vector2(start + .15f, .048f);
        label.alignment = TextAnchor.MiddleLeft;
        var icon = Box(root, "Weapon", start, .057f, start + .12f, .126f).gameObject.AddComponent<Image>();
        icon.sprite = _sprites.Get(weapon.Icon);
        icon.preserveAspect = true;
        icon.raycastTarget = false;
    }

    private void Clear()
    {
        _panel.gameObject.SetActive(true);
        _panel.SetAsLastSibling();
        _scenery.texture = _sprites.Forest?.Road.texture ?? _resources.Load<Texture2D>("Art/H1/meadow");
        foreach (Transform child in _panel)
        {
            child.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(child.gameObject);
        }
        Picture(_panel, "Shade", "shade", 0, 0, 1, 1);
    }

    private static Text Caption(Transform parent, string key, string value, float l, float b, float r, float t,
        float size, Font font, Color color, TextAnchor alignment = TextAnchor.MiddleCenter)
    {
        var text = Label(parent, value, l, b, r, t);
        text.name = key;
        text.font = font;
        text.color = color;
        text.alignment = alignment;
        text.resizeTextForBestFit = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.fontSize = Mathf.RoundToInt(size);
        var rect = text.rectTransform.rect;
        while (text.fontSize > 4 && (text.preferredWidth > rect.width || text.preferredHeight > rect.height))
        {
            text.fontSize--;
        }
        return text;
    }
}
