using System.Linq;
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Replay after background migration; touches Canvas descendants only.
public static class MainSceneHudUiMigration
{
    public const string EmphasisFontPath = "Assets/Game/03.Resources/Font/NotoSansKR-Regular.ttf";
    public const string BodyFontPath = "Assets/Game/03.Resources/Font/NotoSansKR-Regular.ttf";
    private const string LightFontPath = "Assets/Game/03.Resources/Font/NotoSansKR-Light.ttf";
    private const string ScenePath = "Assets/Game/01.Scene/Main.unity";
    private static readonly Color White = Hex("ececec");
    private static readonly Color Muted = Hex("bebbba");

    [MenuItem("DeadSurvivor/Art/Apply HD2D UI to Main")]
    public static void Apply()
    {
        if (Application.isPlaying)
        {
            throw new InvalidOperationException("HD2D UI migration requires Edit Mode");
        }
        var scene = EditorSceneManager.OpenScene(ScenePath);
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
            {
                ApplyToCanvas(canvas);
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    public static void ApplyToCanvas(Canvas canvas)
    {
        ApplyLobby(canvas.transform);
        ApplyHudTop(canvas.transform);
        ApplyHudBottom(canvas.transform);
        ApplyCommands(Find(canvas.transform, "BattleHudView").GetComponent<UI_BattleHudView>());
        ApplySkills(Find(canvas.transform, "BattleHudView").GetComponent<UI_BattleHudView>());
        ApplyPrep(canvas.transform);
        ApplyBag(canvas.transform);
        ApplyResult(canvas.transform);
        ApplyStage(canvas.transform);
        ApplyShop(canvas.transform);
    }

    private static void ApplyLobby(Transform canvas)
    {
        var root = Find(canvas, "LobbyView");
        TextStyle(root);
        var title = root.Find("Title").GetComponent<Text>();
        title.fontSize = 16;
        Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(300, 24));
        Picture("TitleLine", root, "U5_divider_line", new Vector2(0.5f, 1), new Vector2(0, -38), new Vector2(300, 2)).color = Hex("707070");
        var cards = root.Find("Cards");
        Place((RectTransform)cards, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(460, 220));
        foreach (var view in root.GetComponentsInChildren<UI_CharacterCardView>(true))
        {
            var card = view.transform;
            Art(card.GetComponent<Image>(), "U1_panel_menu");
            Art(card.Find("Color").GetComponent<Image>(), "U8_portrait_L_mask");
            var so = new SerializedObject(view);
            var slot = (LayoutElement)so.FindProperty("portraitSlot").objectReferenceValue;
            slot.preferredHeight = 55;
            var window = (RectTransform)so.FindProperty("portraitWindow").objectReferenceValue;
            Portrait(window, "L", 52);
            var area = so.FindProperty("portraitArea");
            area.rectIntValue = new RectInt(17, 15, 34, 34);
            so.ApplyModifiedPropertiesWithoutUndo();
            card.Find("Name").GetComponent<Text>().fontSize = 12;
            card.Find("Role").GetComponent<Text>().color = Muted;
            var line = Picture("Divider", card, "U5_divider_line", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(90, 3));
            var layout = line.GetComponent<LayoutElement>() ?? line.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 3;
            line.transform.SetSiblingIndex(card.Find("Role").GetSiblingIndex() + 1);
            Picture("Knot", line.transform, "U5_divider_knot", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6, 6));
            RowLabel(card.Find("Hp").GetComponent<Text>(), "HP");
            RowLabel(card.Find("Atk").GetComponent<Text>(), "공격");
            RowLabel(card.Find("Def").GetComponent<Text>(), "방어");
            RowLabel(card.Find("Item").GetComponent<Text>(), "장비");
        }
        var depart = root.Find("DepartButton").GetComponent<Button>();
        ButtonArt(depart, true);
        Place((RectTransform)depart.transform, new Vector2(0.5f, 0), new Vector2(0, 34), new Vector2(140, 44));
    }
    private static void ApplyHudTop(Transform canvas)
    {
        var root = Find(canvas, "BattleHudView");
        var top = root.Find("TopBar");
        TextStyle(top);
        Art(top.GetComponent<Image>(), "U7_bar_fill");
        top.GetComponent<Image>().color = Color.clear;
        ((RectTransform)top).sizeDelta = new Vector2(0, 52);
        Band(top, "U6_band_top", true, false, false);
        Place((RectTransform)top.Find("Wave"), new Vector2(0, 1), new Vector2(28, -35), new Vector2(36, 14));
        var view = root.GetComponent<UI_BattleHudView>();
        Place((RectTransform)top.Find("Kills"), new Vector2(0, 1), new Vector2(93, -36), new Vector2(60, 16));
        top.Find("Kills").GetComponent<Text>().color = Muted;
        foreach (var name in new[] { "Kills" })
        {
            var text = top.Find(name);
            var shadow = text.GetComponent<Shadow>() ?? text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.7f);
            shadow.effectDistance = new Vector2(0, -1f / 3);
        }
        Place((RectTransform)top.Find("Remaining"), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(60, 24));
        top.Find("Remaining").GetComponent<Text>().fontSize = 14;
        var speed = top.Find("SpeedButton").GetComponent<Button>();
        IconButton(speed, "U12_icon_speed", new Vector2(-78, -26));
        var label = speed.GetComponentInChildren<Text>();
        Place(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(12, 0), new Vector2(24, 20));
        var pause = top.Find("PauseButton").GetComponent<Button>();
        var icon = IconButton(pause, "U12_icon_pause", new Vector2(-26, -26));
        pause.GetComponentInChildren<Text>().text = "";
        Ref(view, "pauseIcon", icon);
        Ref(view, "pauseSprite", Sprite("U12_icon_pause"));
        Ref(view, "resumeSprite", Sprite("U12_icon_resume"));
    }
    public static void ApplySkills(UI_BattleHudView hud)
    {
        var center = Vector2.one * .5f;
        foreach (var card in hud.MemberStatusViews)
        {
            var owner = new SerializedObject(card);
            var refs = owner.FindProperty("skillButtonViews");
            refs.arraySize = 2;
            foreach (var name in new[] { "Name", "HpText", "HpBar" })
            {
                var rect = (RectTransform)card.transform.Find(name);
                rect.offsetMax = new Vector2(-48, rect.offsetMax.y);
            }
            for (int k = 0; k < refs.arraySize; k++)
            {
                var root = Rect("SkillButton" + k, card.transform);
                // Logical 44x44 hit rectangle; the HUD canvas scales this with the card.
                Place(root, new Vector2(1, .5f), new Vector2(-14, k == 0 ? 13 : -13), new Vector2(44, 44));
                root.localScale = Vector3.one * .55f;
                var face = root.GetComponent<Image>() ?? root.gameObject.AddComponent<Image>();
                Art(face, "U3_button_normal");
                var button = root.GetComponent<Button>() ?? root.gameObject.AddComponent<Button>();
                button.targetGraphic = face;
                var icon = Picture("Icon", root, "U7_bar_fill", center, Vector2.zero, new Vector2(30, 30));
                icon.preserveAspect = true;
                var fill = Picture("Cooldown", root, "U7_bar_fill", center, Vector2.zero, new Vector2(38, 38));
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Vertical;
                fill.fillAmount = 0;
                fill.color = new Color(0, 0, 0, .7f);
                var labelRect = Rect("Label", root);
                Place(labelRect, center, Vector2.zero, new Vector2(42, 40));
                var label = labelRect.GetComponent<Text>() ?? labelRect.gameObject.AddComponent<Text>();
                label.font = AssetDatabase.LoadAssetAtPath<Font>(BodyFontPath);
                label.fontSize = 16;
                label.alignment = TextAnchor.MiddleCenter;
                label.raycastTarget = false;
                var view = root.GetComponent<UI_SkillButtonView>() ?? root.gameObject.AddComponent<UI_SkillButtonView>();
                Ref(view, "button", button);
                Ref(view, "icon", icon);
                Ref(view, "cooldown", fill);
                Ref(view, "label", label);
                refs.GetArrayElementAtIndex(k).objectReferenceValue = view;
                root.gameObject.SetActive(false);
            }
            owner.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    public static void ApplyCommands(UI_BattleHudView hud)
    {
        var input = CommandLayer<UI_CommandInputView>(hud.transform, "CommandInput", 0);
        input.raycastTarget = true;
        var line = CommandLayer<UI_CommandLineView>(hud.transform, "CommandLine", 1);
        line.raycastTarget = false;
        // 비활성 HUD에서도 첫 입력 프레임의 카드가 전투 중의 균등 배치와 같은 크기를 가진다.
        var row = hud.transform.Find("BottomPanel").GetComponent<HorizontalLayoutGroup>();
        int count = hud.MemberStatusViews.Count;
        float reserved = row.padding.horizontal + (count - 1) * row.spacing;
        for (int i = 0; i < count; i++)
        {
            var member = hud.MemberStatusViews[i];
            var rect = (RectTransform)member.transform;
            float left = i / (float)count;
            float right = (i + 1) / (float)count;
            rect.anchorMin = new Vector2(left, 0);
            rect.anchorMax = new Vector2(right, 1);
            rect.offsetMin = new Vector2(row.padding.left + i * row.spacing - left * reserved, row.padding.bottom);
            rect.offsetMax = new Vector2(row.padding.left + i * row.spacing - right * reserved, -row.padding.top);
            if (!member.TryGetComponent<CanvasRenderer>(out _)) member.gameObject.AddComponent<CanvasRenderer>();
            var hit = member.GetComponent<UI_CommandHitArea>() ?? member.gameObject.AddComponent<UI_CommandHitArea>();
            var button = member.GetComponent<Button>() ?? member.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
        }
    }

    private static T CommandLayer<T>(Transform parent, string name, int index) where T : Graphic
    {
        var child = parent.Find(name);
        if (child == null)
        {
            child = new GameObject(name, typeof(RectTransform)).transform;
            child.SetParent(parent, false);
        }
        child.SetSiblingIndex(index);
        var rect = (RectTransform)child;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var bleed = child.GetComponent<UI_SafeAreaBleed>() ?? child.gameObject.AddComponent<UI_SafeAreaBleed>();
        var so = new SerializedObject(bleed);
        foreach (var side in new[] { "left", "bottom", "right", "top" }) so.FindProperty(side).boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
        if (!child.TryGetComponent<CanvasRenderer>(out _)) child.gameObject.AddComponent<CanvasRenderer>();
        return child.GetComponent<T>() ?? child.gameObject.AddComponent<T>();
    }

    private static void ApplyHudBottom(Transform canvas)
    {
        var root = Find(canvas, "BattleHudView");
        var bottom = root.Find("BottomPanel");
        Ref(root.GetComponent<UI_BattleHudView>(), "bottomPanel", bottom);
        TextStyle(bottom);
        Art(bottom.GetComponent<Image>(), "U7_bar_fill");
        bottom.GetComponent<Image>().color = Color.clear;
        ((RectTransform)bottom).sizeDelta = new Vector2(0, 64);
        var band = Band(bottom, "U6_band_top", false, true, true);
        var ignore = band.GetComponent<LayoutElement>() ?? band.gameObject.AddComponent<LayoutElement>();
        ignore.ignoreLayout = true;
        foreach (var member in bottom.GetComponentsInChildren<UI_MemberStatusView>(true))
        {
            var tr = member.transform;
            var old = tr.GetComponent<UI_ArtSurface>();
            if (old != null)
            {
                Object.DestroyImmediate(old);
            }
            var background = tr.GetComponent<Image>();
            if (background != null)
            {
                Object.DestroyImmediate(background);
            }
            var window = (RectTransform)tr.Find("PortraitWindow");
            Place(window, new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(22, 22));
            Portrait(window, "S", 34);
            Ref(member, "portraitFrame", tr.Find("Frame").GetComponent<Image>());
            Ref(member, "alivePortraitFrame", Sprite("U8_portrait_S_normal"));
            Ref(member, "downedPortraitFrame", Sprite("U8_portrait_S_dead"));
            var so = new SerializedObject(member);
            so.FindProperty("portraitArea").rectIntValue = new RectInt(23, 21, 22, 22);
            so.FindProperty("aliveNameColor").colorValue = White;
            so.FindProperty("downedNameColor").colorValue = Hex("a8acaf");
            so.ApplyModifiedPropertiesWithoutUndo();
            var name = tr.Find("Name").GetComponent<Text>();
            StretchRow(name.rectTransform, 44, -3, 3, 12);
            name.fontSize = 10;
            var hp = tr.Find("HpText").GetComponent<Text>();
            StretchRow(hp.rectTransform, 44, -17, 3, 12);
            hp.alignment = TextAnchor.MiddleLeft;
            hp.fontSize = 10;
            var bar = (RectTransform)tr.Find("HpBar");
            StretchRow(bar, 44, -31, 3, 3);
            Art(bar.GetComponent<Image>(), "U7_bar_track");
            foreach (var image in bar.GetComponentsInChildren<Image>(true))
            {
                if (image.transform == bar)
                {
                    continue;
                }
                Art(image, "U7_bar_fill");
                image.color = image.name == "HpLoss" ? Hex("a4534a") : Hex("568757");
            }
            var items = (RectTransform)tr.Find("Items");
            StretchRow(items, 44, -37, 3, 75);
            var grid = items.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(16, 18);
            grid.spacing = Vector2.one;
            foreach (var item in member.GetComponentsInChildren<UI_BattleItemView>(true))
            {
                var itemSo = new SerializedObject(item);
                var bg = (Image)itemSo.FindProperty("background").objectReferenceValue;
                Art(bg, "U9_cell_filled");
                Ref(item, "normalBackground", Sprite("U9_cell_filled"));
                Ref(item, "disabledBackground", Sprite("U9_cell_empty"));
                itemSo.Update();
                itemSo.FindProperty("readyBarColor").colorValue = Hex("f7ea81");
                itemSo.FindProperty("coolingBarColor").colorValue = Hex("5b7984");
                itemSo.ApplyModifiedPropertiesWithoutUndo();
                foreach (var image in item.GetComponentsInChildren<Image>(true))
                {
                    if (image == bg || image.name == "Icon")
                    {
                        continue;
                    }
                    Art(image, image.name == "Fill" ? "U7_bar_fill" : "U7_bar_track");
                }
                var cooldown = (RectTransform)((GameObject)itemSo.FindProperty("cooldownBar").objectReferenceValue).transform;
                cooldown.sizeDelta = new Vector2(cooldown.sizeDelta.x, 2);
                var icon = (Image)itemSo.FindProperty("iconImage").objectReferenceValue;
                Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(8, 8));
                var label = (Text)itemSo.FindProperty("labelText").objectReferenceValue;
                var state = (Text)itemSo.FindProperty("stateText").objectReferenceValue;
                label.gameObject.SetActive(false);
                state.gameObject.SetActive(false);
            }
        }
    }

    private static void StretchRow(RectTransform rect, float left, float y, float right, float height)
    {
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 1);
        rect.offsetMin = new Vector2(left, y - height);
        rect.offsetMax = new Vector2(-right, y);
    }
    private static void ApplyPrep(Transform canvas)
    {
        var root = Find(canvas, "PrepView");
        TextStyle(root);
        var dim = root.Find("Dim").GetComponent<Image>();
        var alpha = dim.color.a;
        Art(dim, "U7_bar_track");
        dim.color = new Color(1, 1, 1, alpha);
        var box = root.Find("Box");
        Art(box.GetComponent<Image>(), "U7_bar_fill");
        box.GetComponent<Image>().color = Color.clear;
        ((RectTransform)box).sizeDelta = new Vector2(0, 90);
        Band(box, "U6_band_bottom", true, false, true);
        var title = box.Find("Title").GetComponent<Text>();
        title.fontSize = 14;
        Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(210, 22));
        var next = root.GetComponent<UI_PrepView>().BackToMapButton;
        ButtonArt(next, true);
        Place((RectTransform)next.transform, new Vector2(1, 1), new Vector2(-64, -24), new Vector2(110, 44));
        var fills = new RectTransform[4];
        for (var i = 0; i < 4; i++)
        {
            var x = -168 + i * 112;
            var member = box.Find("Member" + (i + 1)).GetComponent<Text>();
            member.fontSize = 9;
            Place(member.rectTransform, new Vector2(0.5f, 1), new Vector2(x - 22, -58), new Vector2(68, 28));
            var track = Picture("MemberHp" + i, box, "U7_bar_track", new Vector2(0.5f, 1), new Vector2(x - 22, -79), new Vector2(68, 3));
            var fill = Picture("Fill", track.transform, "U7_bar_fill", Vector2.zero, Vector2.zero, Vector2.zero);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            fill.color = Hex("568757");
            fills[i] = fill.rectTransform;
        }
        Refs(root.GetComponent<UI_PrepView>(), "memberHpFills", fills);
        for (var i = 0; i < 4; i++)
        {
            var bag = (RectTransform)Find(root, "BagView" + i);
            bag.anchoredPosition = new Vector2(-168 + i * 112, -96);
        }
        var cancelButton = Find(root, "CancelButton").GetComponent<Button>();
        ButtonArt(cancelButton);
        Place((RectTransform)cancelButton.transform, new Vector2(0.5f, 0), new Vector2(0, 116), new Vector2(100, 44));
        Picture("Symbol", cancelButton.transform, "U12_icon_close", new Vector2(0.5f, 0.5f), new Vector2(-35, 0), new Vector2(12, 12));
        cancelButton.GetComponentInChildren<Text>().fontSize = 10;
    }
    private static void ApplyBag(Transform canvas)
    {
        var root = Find(canvas, "PrepView");
        foreach (var bag in root.GetComponentsInChildren<UI_BagView>(true))
        {
            foreach (var image in bag.GetComponentsInChildren<Image>(true))
            {
                Art(image, image.name == "Border" ? "U9_cell_grade" : "U9_cell_empty");
            }
            foreach (var cell in bag.GetComponentsInChildren<UI_BagCellView>(true))
            {
                Refs(cell, "cellArt", new Object[] { Sprite("U9_cell_empty"), Sprite("U9_cell_filled"), Sprite("U9_cell_selected"), Sprite("U9_cell_droppable"), Sprite("U9_cell_blocked") });
            }
        }
        var info = root.GetComponentInChildren<UI_ItemInfoView>(true);
        foreach (var image in info.GetComponentsInChildren<Image>(true))
        {
            Art(image, image.name == "PreviewScroll" ? "U9_cell_empty" : "U1_panel_menu");
        }
        ((RectTransform)info.transform).sizeDelta = new Vector2(180, 110);
        var infoSo = new SerializedObject(info);
        var description = (Text)infoSo.FindProperty("descriptionText").objectReferenceValue;
        var scrollRoot = Rect("DescriptionScroll", info.transform);
        Place(scrollRoot, new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(172, 60));
        var viewportImage = Picture("Viewport", scrollRoot, "U7_bar_fill", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(172, 60));
        viewportImage.raycastTarget = true;
        (viewportImage.GetComponent<Mask>() ?? viewportImage.gameObject.AddComponent<Mask>()).showMaskGraphic = false;
        var content = Rect("Content", viewportImage.transform);
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = Vector2.one;
        content.pivot = new Vector2(0.5f, 1);
        content.anchoredPosition = content.sizeDelta = Vector2.zero;
        var group = content.GetComponent<VerticalLayoutGroup>() ?? content.gameObject.AddComponent<VerticalLayoutGroup>();
        group.childControlWidth = group.childControlHeight = true;
        group.childForceExpandWidth = true;
        group.childForceExpandHeight = false;
        var fitter = content.GetComponent<ContentSizeFitter>() ?? content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        description.transform.SetParent(content, false);
        description.horizontalOverflow = HorizontalWrapMode.Wrap;
        description.verticalOverflow = VerticalWrapMode.Overflow;
        var scroll = scrollRoot.GetComponent<ScrollRect>() ?? scrollRoot.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewportImage.rectTransform;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = false;
        scroll.scrollSensitivity = 12;
        Ref(info, "descriptionScroll", scroll);
        var preview = (RectTransform)Find(info.transform, "PreviewScroll");
        Place(preview, Vector2.zero, new Vector2(111, 24), new Vector2(130, 40));
        var previewText = (Text)infoSo.FindProperty("previewText").objectReferenceValue;
        previewText.rectTransform.offsetMax = new Vector2(-36, previewText.rectTransform.offsetMax.y);
        foreach (var button in info.GetComponentsInChildren<Button>(true))
        {
            Place((RectTransform)button.transform, Vector2.zero, new Vector2(22, 22), new Vector2(44, 44));
            ButtonArt(button, false, true);
        }
        TextStyle(root);
        foreach (var text in info.GetComponentsInChildren<Text>(true))
        {
            if (text.name == "Description" || text.name == "Preview")
            {
                text.fontSize = 10;
            }
        }
        // Reapply token exceptions after the shared font pass.
        root.Find("Box/Title").GetComponent<Text>().fontSize = 14;
    }
    private static void ApplyResult(Transform canvas)
    {
        var root = Find(canvas, "ResultView");
        TextStyle(root);
        var box = root.Find("Box");
        var rect = (RectTransform)box;
        rect.anchorMin = new Vector2(0.5f, 0);
        rect.anchorMax = new Vector2(0.5f, 1);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(300, 0);
        Art(box.GetComponent<Image>(), "U7_bar_fill");
        box.GetComponent<Image>().color = Color.clear;
        var band = Band(box, "U1_panel_menu", true, true, false);
        var bleed = new SerializedObject(band.GetComponent<UI_SafeAreaBleed>());
        bleed.FindProperty("left").boolValue = false;
        bleed.FindProperty("right").boolValue = false;
        bleed.ApplyModifiedPropertiesWithoutUndo();
        var outcome = box.Find("Outcome").GetComponent<Text>();
        Place(outcome.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 85), new Vector2(240, 30));
        outcome.fontSize = 16;
        var divider = Picture("Divider", box, "U5_divider_line", new Vector2(0.5f, 0.5f), new Vector2(0, 62), new Vector2(220, 3));
        Picture("Knot", divider.transform, "U5_divider_knot", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8, 8));
        var names = new[] { "Waves", "Kills", "Time" };
        var labels = new[] { "버틴 웨이브", "처치", "전투 시간" };
        for (var i = 0; i < names.Length; i++)
        {
            var text = box.Find(names[i]).GetComponent<Text>();
            Place(text.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 34 - i * 26), new Vector2(210, 22));
            text.fontSize = 12;
            RowLabel(text, labels[i]);
            text.transform.Find("Caption").GetComponent<Text>().fontSize = 11;
        }
        var lobby = box.Find("ToLobbyButton").GetComponent<Button>();
        ButtonArt(lobby, true);
        Place((RectTransform)lobby.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -75), new Vector2(140, 44));
        var view = root.GetComponent<UI_ResultView>();
        var so = new SerializedObject(view);
        so.FindProperty("winColor").colorValue = Hex("f7ea81");
        so.FindProperty("loseColor").colorValue = Hex("a8acaf");
        so.ApplyModifiedPropertiesWithoutUndo();
        var help = Rect("HelpBand", root);
        help.anchorMin = Vector2.zero;
        help.anchorMax = new Vector2(1, 0);
        help.pivot = new Vector2(0.5f, 0);
        help.anchoredPosition = Vector2.zero;
        help.sizeDelta = new Vector2(0, 24);
        Band(help, "U6_band_bottom", false, true, false);
    }

    [MenuItem("DeadSurvivor/Stage/Apply stage screens")]
    public static void ApplyStageScreens()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Edit Mode required");
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var hud = Object.FindAnyObjectByType<UI_BattleHudView>(FindObjectsInactive.Include);
        ApplyStage(hud.GetComponentInParent<Canvas>(true).transform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void Remove(Transform item)
    {
        if (item != null)
        {
            Object.DestroyImmediate(item.gameObject);
        }
    }

    internal static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    internal static Text StageLabel(string name, Transform parent, string value, int size)
    {
        var rect = Rect(name, parent);
        var text = rect.GetComponent<Text>() ?? rect.gameObject.AddComponent<Text>();
        text.font = AssetDatabase.LoadAssetAtPath<Font>(BodyFontPath);
        text.fontSize = size;
        text.text = value;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = White;
        text.raycastTarget = false;
        return text;
    }

    internal static Button StageButton(string name, Transform parent, string value, bool primary)
    {
        var rect = Rect(name, parent);
        var image = rect.GetComponent<Image>() ?? rect.gameObject.AddComponent<Image>();
        Art(image, primary ? "U3_button_highlight" : "U3_button_normal");
        var button = rect.GetComponent<Button>() ?? rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var label = StageLabel("Label", rect, value, 12);
        Stretch(label.rectTransform, Vector2.zero, Vector2.one);
        return button;
    }

    [MenuItem("DeadSurvivor/Shop/Apply shop and settlement screens")]
    public static void ApplyShopScreens()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Edit Mode required");
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var prep = Object.FindAnyObjectByType<UI_PrepView>(FindObjectsInactive.Include);
        ApplyShop(prep.GetComponentInParent<Canvas>(true).transform);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Main scene save failed");
    }

    private static void ApplyShop(Transform canvas)
    {
        var prep = Find(canvas, "PrepView").GetComponent<UI_PrepView>();
        var oldPanel = prep.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(t => t.name == "StashView");
        Remove(oldPanel);
        var info = (RectTransform)prep.ItemInfoView.transform;
        Stretch(info, new Vector2(.10f, .035f), new Vector2(.66f, .31f));
        Place((RectTransform)prep.CancelButton.transform, new Vector2(.8f, .16f), Vector2.zero, new Vector2(104, 44));

        var result = Find(canvas, "ResultView").GetComponent<UI_ResultView>();
        var box = result.transform.Find("Box");
        Ref(result, "stones", box.Find("Stones").GetComponent<Text>());
        Ref(result, "experience", box.Find("Experience").GetComponent<Text>());
        var level = StageLabel("LevelUp", box, "", 11);
        Place(level.rectTransform, Vector2.one * .5f, new Vector2(0, -63), new Vector2(270, 28));
        Ref(result, "levels", level);
        var retry = StageButton("Retry", box, "다시 저장", true);
        Place((RectTransform)retry.transform, Vector2.one * .5f, new Vector2(-71, -105), new Vector2(126, 44));
        Place((RectTransform)result.ToLobbyButton.transform, Vector2.one * .5f, new Vector2(65, -105), new Vector2(126, 44));
        Ref(result, "retry", retry);
        retry.gameObject.SetActive(false);

        var root = Rect("ShopView", prep.transform.parent);
        Stretch(root, Vector2.zero, Vector2.one);
        var view = root.GetComponent<UI_ShopView>() ?? root.gameObject.AddComponent<UI_ShopView>();
        var panel = root.GetComponent<Image>() ?? root.gameObject.AddComponent<Image>();
        Art(panel, "U1_panel_menu");
        var wallet = StageLabel("Wallet", root, "영혼석 0", 16);
        wallet.alignment = TextAnchor.MiddleLeft;
        Stretch(wallet.rectTransform, new Vector2(.035f, .84f), new Vector2(.50f, .98f));
        Ref(view, "wallet", wallet);
        var buttons = new Button[8];
        var icons = new Image[8];
        var labels = new Text[8];
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i] = StageButton("Offer" + i, root, "", false);
            var card = (RectTransform)buttons[i].transform;
            float left = .026f + i % 2 * .251f;
            float top = .836f - i / 2 * .15f;
            Stretch(card, new Vector2(left, top - .14f), new Vector2(left + .242f, top));
            labels[i] = buttons[i].GetComponentInChildren<Text>(true);
            labels[i].fontSize = 11;
            Stretch(labels[i].rectTransform, new Vector2(.26f, .04f), new Vector2(.97f, .96f));
            var art = Rect("Icon", card);
            Stretch(art, new Vector2(.055f, .22f), new Vector2(.27f, .78f));
            icons[i] = art.GetComponent<Image>() ?? art.gameObject.AddComponent<Image>();
            icons[i].preserveAspect = true;
            icons[i].raycastTarget = false;
        }
        Refs(view, "slots", buttons);
        Refs(view, "icons", icons);
        Refs(view, "slotLabels", labels);
        var tabGroup = Rect("Tabs", root);
        Stretch(tabGroup, new Vector2(.53f, .66f), new Vector2(.975f, .96f));
        var tabs = new Button[4];
        for (int i = 0; i < tabs.Length; i++)
        {
            tabs[i] = StageButton("Member" + i, tabGroup, "", false);
            tabs[i].GetComponentInChildren<Text>(true).fontSize = 11;
            if (!tabs[i].TryGetComponent<UI_ShopMemberTabView>(out _)) tabs[i].gameObject.AddComponent<UI_ShopMemberTabView>();
            float x = (i % 2) * .505f;
            float y = (1 - i / 2) * .515f;
            Stretch((RectTransform)tabs[i].transform, new Vector2(x, y), new Vector2(x + .495f, y + .485f));
        }
        Refs(view, "tabs", tabs);
        var bag = root.Find("Bag")?.GetComponent<UI_BagView>() ?? Object.Instantiate(prep.BagViews[0], root, false);
        bag.name = "Bag";
        var bagRect = (RectTransform)bag.transform;
        Place(bagRect, new Vector2(.75f, .445f), Vector2.zero, bagRect.sizeDelta);
        // 전투 캐릭터가 빈 가방 칸 안에 비치지 않도록 격자 뒤에 불투명 바탕을 둔다.
        var backing = bag.GetComponent<Image>() ?? bag.gameObject.AddComponent<Image>();
        Art(backing, "U7_bar_fill");
        backing.color = new Color32(80, 87, 83, 255);
        backing.raycastTarget = false;
        LayoutBags(view, prep);
        var description = root.Find("Description")?.GetComponent<UI_ItemInfoView>() ?? Object.Instantiate(prep.ItemInfoView, root, false);
        description.name = "Description";
        Stretch((RectTransform)description.transform, new Vector2(.027f, .025f), new Vector2(.511f, .234f));
        Ref(view, "info", description);
        foreach (var action in new[] { ("buy", "구매"), ("sell", "판매"), ("leave", "지도로") })
        {
            var button = StageButton(action.Item1, root, action.Item2, action.Item1 != "leave");
            float x = action.Item1 == "leave" ? .76f : .535f;
            Stretch((RectTransform)button.transform, new Vector2(x, .035f), new Vector2(x + .207f, .19f));
            Ref(view, action.Item1, button);
        }
        root.gameObject.SetActive(false);
    }

    public static void LayoutBags(UI_ShopView view, UI_PrepView prep)
    {
        var root = view.transform;
        var group = (RectTransform)view.Tabs[0].transform.parent;
        Stretch(group, Vector2.zero, Vector2.one);
        var bags = new UI_BagView[4];
        var source = root.Find("Bag").GetComponent<UI_BagView>();
        for (int i = 0; i < bags.Length; i++)
        {
            float x = .635f + i % 2 * .232f;
            float top = .99f - i / 2 * .402f;
            var tab = (RectTransform)view.Tabs[i].transform;
            Stretch(tab, new Vector2(x - .104f, top - .115f), new Vector2(x + .104f, top));
            bags[i] = i == 0 ? source : root.Find("Bag" + i)?.GetComponent<UI_BagView>() ?? Object.Instantiate(source, root, false);
            if (i > 0) bags[i].name = "Bag" + i;
            var rect = (RectTransform)bags[i].transform;
            rect.pivot = new Vector2(.5f, 1f);
            rect.anchorMin = rect.anchorMax = new Vector2(x, top - .12f);
            rect.anchoredPosition = Vector2.zero;
        }
        Refs(view, "bags", bags);

        var prepInfo = (RectTransform)prep.ItemInfoView.transform;
        Stretch(prepInfo, new Vector2(.025f, .24f), new Vector2(.49f, .72f));
        Place((RectTransform)prep.CancelButton.transform, new Vector2(.25f, .13f), Vector2.zero, new Vector2(104, 44));
    }

    private static void ApplyStage(Transform canvas)
    {
        var hud = Find(canvas, "BattleHudView").GetComponent<UI_BattleHudView>();
        var top = hud.transform.Find("TopBar");
        foreach (var name in new[] { "Threat", "Burning", "WaveLine" })
        {
            Remove(top.Find(name));
        }

        for (int i = 0; i < 10; i++)
        {
            Remove(top.Find("Node" + i));
        }

        var zoneHud = top.GetComponent<UI_ZoneHudView>() ?? top.gameObject.AddComponent<UI_ZoneHudView>();
        Remove(top.Find("NextZoneButton"));
        var zoneLabel = StageLabel("ZoneLabel", top, "", 11);
        Place(zoneLabel.rectTransform, new Vector2(.5f, 1), new Vector2(0, -10), new Vector2(105, 18));
        Ref(zoneHud, "zoneLabel", zoneLabel);
        Place((RectTransform)top.Find("Wave"), new Vector2(0, 1), new Vector2(46, -35), new Vector2(84, 18));
        Place((RectTransform)top.Find("Kills"), new Vector2(0, 1), new Vector2(123, -35), new Vector2(65, 18));
        Place((RectTransform)top.Find("Remaining"), new Vector2(.5f, 1), new Vector2(0, -33), new Vector2(95, 24));
        var giveUp = StageButton("AbandonButton", top, "포기", false);
        Place((RectTransform)giveUp.transform, new Vector2(1, 1), new Vector2(-140, -26), new Vector2(60, 44));
        Ref(hud, "abandonButton", giveUp);
        giveUp.gameObject.SetActive(false);
        var prep = Find(canvas, "PrepView").GetComponent<UI_PrepView>();
        var box = prep.transform.Find("Box");
        for (int i = 1; i <= 4; i++)
        {
            Remove(box.Find("Revive" + i));
        }

        prep.BackToMapButton.name = "BackToMapButton";
        prep.BackToMapButton.GetComponentInChildren<Text>(true).text = "맵으로";
        box.Find("Title").GetComponent<Text>().text = "정비";
        var result = Find(canvas, "ResultView").GetComponent<UI_ResultView>();
        box = result.transform.Find("Box");
        int row = 0;
        foreach (var name in new[] { "Waves", "Kills", "Time", "Stones", "Experience" })
        {
            var label = StageLabel(name, box, name == "Stones" ? "영혼석 —" : name == "Experience" ? "경험치 —" : "", 12);
            Remove(label.transform.Find("Caption"));
            Place(label.rectTransform, Vector2.one * .5f, new Vector2(0, 40 - row++ * 20), new Vector2(225, 20));
        }
        result.ToLobbyButton.GetComponentInChildren<Text>(true).text = "상점으로";
        ApplyZoneMap(prep.transform.parent);
    }

    internal static void ApplyZoneMap(Transform parent)
    {
        var root = Rect("ZoneMapView", parent);
        Stretch(root, Vector2.zero, Vector2.one);
        var dim = Rect("Dim", root);
        Stretch(dim, Vector2.zero, Vector2.one);
        var shade = dim.GetComponent<Image>() ?? dim.gameObject.AddComponent<Image>();
        Art(shade, "U7_bar_track");
        shade.color = new Color(.04f, .06f, .10f, .70f);
        shade.raycastTarget = true;
        var bleed = dim.GetComponent<UI_SafeAreaBleed>() ?? dim.gameObject.AddComponent<UI_SafeAreaBleed>();
        var settings = new SerializedObject(bleed);
        foreach (var edge in new[] { "top", "bottom", "left", "right" })
        {
            settings.FindProperty(edge).boolValue = true;
        }

        settings.ApplyModifiedPropertiesWithoutUndo();
        Band(root, "U1_panel_menu", true, true, false);
        dim.SetAsFirstSibling();
        var view = root.GetComponent<UI_ZoneMapView>() ?? root.gameObject.AddComponent<UI_ZoneMapView>();
        var title = StageLabel("Title", root, "구역 선택", 18);
        Place(title.rectTransform, new Vector2(.5f, 1), new Vector2(0, -25), new Vector2(200, 32));
        var grid = Rect("Grid", root);
        Stretch(grid, new Vector2(.03f, .40f), new Vector2(.71f, .85f));
        Ref(view, "grid", grid);
        var lines = new RectTransform[12];
        for (int i = 0; i < lines.Length; i++)
        {
            lines[i] = Picture("Link" + i, grid, "U7_bar_fill", Vector2.one * .5f, Vector2.zero, Vector2.one).rectTransform;
        }

        Refs(view, "links", lines);
        var cells = new UI_ZoneMapCellView[8];
        for (int i = 0; i < cells.Length; i++)
        {
            var button = StageButton("Cell" + i, grid, "", false);
            Place((RectTransform)button.transform, Vector2.one * .5f, Vector2.zero, new Vector2(64, 44));
            cells[i] = button.GetComponent<UI_ZoneMapCellView>() ?? button.gameObject.AddComponent<UI_ZoneMapCellView>();
            Ref(cells[i], "button", button);
            Ref(cells[i], "label", button.GetComponentInChildren<Text>(true));
            Remove(button.transform.Find("Lock"));
            Art(button.image, "U7_bar_fill");
            var frame = button.GetComponent<Outline>() ?? button.gameObject.AddComponent<Outline>();
            Ref(cells[i], "frame", frame);
            button.GetComponentInChildren<Text>(true).fontSize = 11;
        }
        Refs(view, "cells", cells);
        var panel = Rect("PreviewPanel", root);
        Stretch(panel, new Vector2(.73f, .65f), new Vector2(.97f, .95f));
        var backing = panel.GetComponent<Image>() ?? panel.gameObject.AddComponent<Image>();
        Art(backing, "U7_bar_fill");
        backing.color = Hex("23333a");
        backing.raycastTarget = false;
        var surface = Picture("Surface", panel, "U1_panel_menu", Vector2.zero, Vector2.zero, Vector2.one);
        Stretch(surface.rectTransform, Vector2.zero, Vector2.one);
        var preview = StageLabel("Preview", root, "", 12);
        Stretch(preview.rectTransform, new Vector2(.74f, .66f), new Vector2(.96f, .94f));
        preview.transform.SetAsLastSibling();
        Ref(view, "preview", preview);
        var hpLabels = new Text[4];
        var bars = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            var anchor = new Vector2(.04f + .22f * (i % 2), .26f - .135f * (i / 2));
            hpLabels[i] = StageLabel("Member" + i, root, "", 10);
            hpLabels[i].alignment = TextAnchor.MiddleLeft;
            Stretch(hpLabels[i].rectTransform, anchor, anchor + new Vector2(.21f, .075f));
            var track = Picture("Track" + i, root, "U7_bar_track", anchor, Vector2.zero, Vector2.one);
            Stretch(track.rectTransform, anchor - new Vector2(0, .02f), anchor + new Vector2(.18f, -.01f));
            bars[i] = Picture("Fill", track.transform, "U7_bar_fill", Vector2.zero, Vector2.zero, Vector2.one);
            Stretch(bars[i].rectTransform, Vector2.zero, Vector2.one);
            bars[i].type = Image.Type.Filled;
            bars[i].fillMethod = Image.FillMethod.Horizontal;
            bars[i].color = Hex("72ac7c");
        }
        Refs(view, "hpLines", hpLabels);
        Refs(view, "hpBars", bars);
        int col = 0;
        foreach (var pair in new[] { ("prep", "배낭 정비"), ("depart", "출발"), ("abandon", "포기") })
        {
            var button = StageButton(pair.Item1, root, pair.Item2, pair.Item1 == "depart");
            var rect = (RectTransform)button.transform;
            Stretch(rect, new Vector2(.50f + col * .16f, .09f), new Vector2(.65f + col * .16f, .25f));
            Ref(view, pair.Item1, button);
            col++;
        }
        root.gameObject.SetActive(false);
    }

    internal static void Refs(Object owner, string field, Object[] values)
    {
        var so = new SerializedObject(owner);
        var property = so.FindProperty(field);
        property.arraySize = values.Length;
        for (var i = 0; i < values.Length; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Image IconButton(Button button, string key, Vector2 pos)
    {
        Art(button.GetComponent<Image>(), "U7_bar_fill");
        button.GetComponent<Image>().color = Color.clear;
        Place((RectTransform)button.transform, new Vector2(1, 1), pos, new Vector2(44, 44));
        var icon = Picture("Symbol", button.transform, key, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16, 16));
        button.targetGraphic = icon;
        button.transition = Selectable.Transition.ColorTint;
        return icon;
    }

    private static Image Band(Transform parent, string key, bool top, bool bottom, bool flip)
    {
        var band = Picture("Backdrop", parent, key, Vector2.zero, Vector2.zero, Vector2.zero);
        band.rectTransform.anchorMin = Vector2.zero;
        band.rectTransform.anchorMax = Vector2.one;
        band.rectTransform.offsetMin = band.rectTransform.offsetMax = Vector2.zero;
        band.transform.SetAsFirstSibling();
        band.transform.localScale = new Vector3(1, flip ? -1 : 1, 1);
        var bleed = band.GetComponent<UI_SafeAreaBleed>() ?? band.gameObject.AddComponent<UI_SafeAreaBleed>();
        var so = new SerializedObject(bleed);
        so.FindProperty("left").boolValue = true;
        so.FindProperty("right").boolValue = true;
        so.FindProperty("top").boolValue = top;
        so.FindProperty("bottom").boolValue = bottom;
        so.ApplyModifiedPropertiesWithoutUndo();
        return band;
    }

    private static void Portrait(RectTransform window, string size, float dimension)
    {
        var rectMask = window.GetComponent<RectMask2D>();
        if (rectMask != null)
        {
            Object.DestroyImmediate(rectMask);
        }
        var image = window.GetComponent<Image>() ?? window.gameObject.AddComponent<Image>();
        Art(image, "U8_portrait_" + size + "_mask");
        image.raycastTarget = false;
        var mask = window.GetComponent<Mask>() ?? window.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = false;
        var frame = Picture("Frame", window.parent, "U8_portrait_" + size + "_normal", window.anchorMin, window.anchoredPosition, new Vector2(dimension, dimension));
        frame.rectTransform.anchorMax = window.anchorMax;
        frame.rectTransform.pivot = window.pivot;
        var layout = frame.GetComponent<LayoutElement>() ?? frame.gameObject.AddComponent<LayoutElement>();
        layout.ignoreLayout = true;
    }

    private static void RowLabel(Text value, string label)
    {
        value.alignment = TextAnchor.MiddleRight;
        var rect = Rect("Caption", value.transform);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var text = rect.GetComponent<Text>() ?? rect.gameObject.AddComponent<Text>();
        text.font = AssetDatabase.LoadAssetAtPath<Font>(LightFontPath);
        text.fontStyle = FontStyle.Normal;
        text.fontSize = 9;
        text.alignment = TextAnchor.MiddleLeft;
        text.color = Muted;
        text.text = label + " :";
        text.raycastTarget = false;
    }

    private static Transform Find(Transform root, string name)
    {
        foreach (var child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == name)
            {
                return child;
            }
        }
        throw new InvalidOperationException("Missing UI object: " + name);
    }

    private static Color Hex(string value)
    {
        ColorUtility.TryParseHtmlString("#" + value, out var color);
        return color;
    }

    internal static Sprite Sprite(string key) => AssetDatabase.LoadAssetAtPath<Sprite>(HudUiImport.Folder + "/" + key + ".png");

    internal static void Art(Image image, string key)
    {
        var old = image.GetComponent<UI_ArtSurface>();
        if (old != null)
        {
            Object.DestroyImmediate(old);
        }
        image.sprite = Sprite(key);
        image.type = image.sprite.border == Vector4.zero ? Image.Type.Simple : Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 3;
        image.color = Color.white;
    }

    internal static RectTransform Rect(string name, Transform parent)
    {
        var existing = parent.Find(name);
        if (existing != null)
        {
            return (RectTransform)existing;
        }
        var created = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        created.SetParent(parent, false);
        return created;
    }

    internal static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    internal static Image Picture(string name, Transform parent, string key, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rect = Rect(name, parent);
        Place(rect, anchor, pos, size);
        var image = rect.GetComponent<Image>() ?? rect.gameObject.AddComponent<Image>();
        Art(image, key);
        image.raycastTarget = false;
        return image;
    }

    private static void TextStyle(Transform root)
    {
        foreach (var text in root.GetComponentsInChildren<Text>(true))
        {
            text.font = AssetDatabase.LoadAssetAtPath<Font>(text.name == "Remaining" || text.name == "Outcome" || text.name == "Title" ? EmphasisFontPath : BodyFontPath);
            text.resizeTextForBestFit = false;
            text.fontStyle = FontStyle.Normal;
            text.fontSize = Mathf.Max(9, text.fontSize);
            text.color = White;
        }
    }

    internal static void Ref(Object owner, string field, Object value)
    {
        var so = new SerializedObject(owner);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ButtonArt(Button button, bool primary = false, bool row = false)
    {
        var root = (RectTransform)button.transform;
        root.sizeDelta = new Vector2(Mathf.Max(44, root.sizeDelta.x), Mathf.Max(44, root.sizeDelta.y));
        var hit = button.GetComponent<Image>();
        Art(hit, "U7_bar_fill");
        hit.color = Color.clear;
        var normal = row ? "U4_row_normal" : primary ? "U3_button_highlight" : "U3_button_normal";
        var plate = Picture("Plate", root, normal, new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(root.sizeDelta.x, row ? 16 : 86f / 3));
        plate.transform.SetAsFirstSibling();
        button.targetGraphic = plate;
        button.transition = Selectable.Transition.SpriteSwap;
        button.spriteState = new SpriteState
        {
            highlightedSprite = Sprite(row ? "U4_row_selected" : "U3_button_highlight"),
            pressedSprite = Sprite(row ? "U4_row_selected" : "U3_button_pressed"),
            selectedSprite = Sprite(row ? "U4_row_selected" : "U3_button_highlight"),
            disabledSprite = Sprite(row ? "U4_row_disabled" : "U3_button_disabled")
        };
    }
}
