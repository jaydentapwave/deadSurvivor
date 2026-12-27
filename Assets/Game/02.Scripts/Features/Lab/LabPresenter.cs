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
    private readonly ItemRepository _items;
    private readonly ResourceService _resources;
    private RectTransform _panel;
    private RawImage _scenery;
    private RawImage _backdrop;
    private readonly UI_BattleHudView _hud;
    private int _lastVersion = -1;
    private Vector2 _lastPanelSize;

    public LabPresenter(UI_LobbyView lobby, RunModel run, RunService flow,
        CharacterRepository characters, SpriteAtlasService sprites, ResourceService resources, UI_BattleHudView hud,
        ItemRepository items)
    {
        _items = items;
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
        _scenery.color = new Color32(105, 115, 147, 255);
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
        bool cover = phase is RunPhase.SkillChoice or RunPhase.Shop or RunPhase.Result or RunPhase.Map or RunPhase.Prep;
        if (cover && _backdrop.texture == null)
        {
            _backdrop.texture = _resources.Load<Texture2D>("Art/H1/meadow");
            _backdrop.color = new Color32(120, 134, 154, 255);
        }
        if (_backdrop.gameObject.activeSelf != cover) _backdrop.gameObject.SetActive(cover);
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
        string title = _flow.LearningLevel > 0 ? T("free.learn", character.Name, _flow.LearningLevel) : T("free.resume", character.Name);
        var heading = Label(_panel,title,.37f,.89f,.75f,.962f);
        heading.alignment = TextAnchor.MiddleLeft;
        heading.font = UiTypography.Display;
        var totals = Label(_panel, _catalog.AttributeText(_items.Attributes(hero), "stats.total"),
            .37f, .836f, .75f, .89f);
        totals.alignment = TextAnchor.MiddleLeft;
        totals.color = CaravanUi.Mint;
        totals.resizeTextMaxSize = 14;
        int version = _lastVersion;
        for (int i = 0; i < _flow.Choices.Length; i++)
        {
            var skill = _flow.Choices[i];
            int rank = hero.passives.FirstOrDefault(p => p.id == skill.id)?.rank ?? 0;
            float x = .035f + i * .315f;
            var card = Button(_panel, "Choice" + i, null, x, .08f, x + .30f, .79f,
                () => _flow.ChooseLab(hero.characterId, skill.id, version));
            DrawChoice(card, _resources.Load<Texture2D>($"PassiveIcons/passives_{skill.iconSheet}"), _catalog, skill, rank);
            FixedLabel(card.transform, _flow.CardContext(skill), .38f, .57f, 13, CaravanUi.Gold, UiTypography.Strong, "Application");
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
        var slot = Box(parent, "Artwork", .06f, .665f, .94f, .835f);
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
        FixedLabel(parent, catalog.AttributeText(skill.gain, "stats.gain"), .575f, .66f, 15,
            CaravanUi.Mint, UiTypography.Strong, "Growth");
        FixedLabel(parent, level, .295f, .375f, 14, CaravanUi.Mint, UiTypography.Strong);
        FixedLabel(parent, effect, .045f, .29f, 13, CaravanUi.Cream, UiTypography.Body);
    }

    private void Clear()
    {
        _panel.gameObject.SetActive(true);
        _panel.SetAsLastSibling();
        _scenery.texture = _resources.Load<Texture2D>("Art/H1/meadow");
        foreach (Transform child in _panel) { child.gameObject.SetActive(false); UnityEngine.Object.Destroy(child.gameObject); }
        var board = CaravanUi.Layer(_panel, "Panel", new Color32(21, 29, 49, 235)).rectTransform;
        board.anchorMin = new Vector2(.24f, .83f);
        board.anchorMax = new Vector2(.76f, .97f);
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
}
