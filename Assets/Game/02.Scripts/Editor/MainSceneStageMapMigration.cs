using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static MainSceneHudUiMigration;

public static class MainSceneStageMapMigration
{
    private const string ScenePath = "Assets/Game/01.Scene/Main.unity";

    [MenuItem("DeadSurvivor/Stage/Apply camp and stage map")]
    public static void Apply()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Edit Mode required");
        var scene = EditorSceneManager.OpenScene(ScenePath);
        foreach (var canvas in scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Canvas>(true)))
            ApplyToCanvas(canvas);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        var scenes = EditorBuildSettings.scenes.ToList();
        var main = scenes.Find(s => s.path == ScenePath);
        if (main == null) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        else main.enabled = true;
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
    }

    public static void ApplyToCanvas(Canvas canvas)
    {
        var camp = canvas.GetComponentInChildren<UI_LobbyView>(true);
        if (camp == null) return;
        camp.ToMapButton.GetComponentInChildren<Text>(true).text = "지도로";
        foreach (var card in camp.GetComponentsInChildren<UI_CharacterCardView>(true))
        {
            var exp = StageLabel("ExpText", card.transform, "경험치", 10);
            var layout = exp.GetComponent<LayoutElement>() ?? exp.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = 18;
            layout.preferredHeight = 18;
            exp.verticalOverflow = VerticalWrapMode.Overflow;
            Ref(card, "expText", exp);
        }

        var root = Rect("StageMapView", camp.transform.parent);
        Stretch(root, Vector2.zero, Vector2.one);
        var background = root.GetComponent<Image>() ?? root.gameObject.AddComponent<Image>();
        Art(background, "U1_panel_menu");
        background.color = new Color(.76f, .78f, .79f, .98f);
        var view = root.GetComponent<UI_StageMapView>() ?? root.gameObject.AddComponent<UI_StageMapView>();
        Ref(view, "title", Label(root, "Title", "지도", 18, .03f, .86f, .22f, .98f));
        var regionData = new RegionRepository(new ResourceService()).RegionDataList;
        var labels = new List<Text>();
        var slots = new List<UI_StageMapSlotView>();
        for (int i = 0; i < regionData.Count; i++)
        {
            var region = regionData[i];
            var row = Rect("Region" + region.order, root);
            float height = .69f / regionData.Count;
            Stretch(row, new Vector2(.025f, .84f - (i + 1) * height), new Vector2(.69f, .84f - i * height));
            labels.Add(Label(row, "Name", region.name, 11, 0, .69f, .8f, 1));
            var link = Picture("Link", row, "U5_divider_line", Vector2.zero, Vector2.zero, Vector2.one);
            Stretch(link.rectTransform, new Vector2(.025f, .335f), new Vector2(.975f, .365f));
            for (int index = 0; index < region.stages.Length; index++)
            {
                bool boss = region.stages[index] == region.bossStage;
                float left = (float)index / region.stages.Length;
                float right = (float)(index + 1) / region.stages.Length;
                var button = StageButton("Slot" + (index + 1), row, "", false);
                var rect = (RectTransform)button.transform;
                Stretch(rect, new Vector2(left + .002f, boss ? .02f : .07f), new Vector2(right - .002f, boss ? .71f : .66f));
                var cell = button.GetComponent<UI_StageMapSlotView>() ?? button.gameObject.AddComponent<UI_StageMapSlotView>();
                Ref(cell, "button", button);
                Ref(cell, "label", Label(rect, "Label", "", 11, 0, .26f, 1, .72f));
                Ref(cell, "checkMark", Label(rect, "Check", "✓", 9, .04f, .66f, .42f, 1));
                Ref(cell, "bossLabel", Label(rect, "Boss", "보스", 8, .43f, .65f, 1, 1));
                Ref(cell, "readyLabel", Label(rect, "Ready", "준비 중", 8, 0, 0, 1, .35f));
                var icon = Picture("Lock", rect, "U12_icon_lock", new Vector2(.18f, .8f), Vector2.zero, new Vector2(8, 8));
                icon.raycastTarget = false;
                Ref(cell, "lockIcon", icon);
                Ref(cell, "selectedArt", Sprite("U3_button_highlight"));
                slots.Add(cell);
            }
        }
        Refs(view, "regions", labels.ToArray());
        Refs(view, "slots", slots.ToArray());
        var info = Rect("Info", root);
        Stretch(info, new Vector2(.715f, .18f), new Vector2(.977f, .84f));
        var panel = info.GetComponent<Image>() ?? info.gameObject.AddComponent<Image>();
        Art(panel, "U1_panel_menu");
        Ref(view, "detail", Label(info, "Heading", "", 16, .04f, .75f, .96f, .97f));
        Ref(view, "state", Label(info, "State", "", 12, .04f, .52f, .96f, .74f));
        Ref(view, "enemies", Label(info, "Enemies", "", 11, .04f, .34f, .96f, .52f));
        Ref(view, "recommended", Label(info, "Level", "", 11, .04f, .23f, .96f, .34f));
        var depart = StageButton("Depart", info, "출전", true);
        Stretch((RectTransform)depart.transform, new Vector2(.09f, .03f), new Vector2(.91f, .22f));
        Ref(view, "depart", depart);
        Ref(view, "departLabel", depart.GetComponentInChildren<Text>(true));
        var lobby = StageButton("Camp", root, "야영지로", false);
        Stretch((RectTransform)lobby.transform, new Vector2(.026f, .025f), new Vector2(.22f, .135f));
        Ref(view, "lobby", lobby);
        var arena = StageButton("Arena", root, "아레나 — 준비 중", false);
        Stretch((RectTransform)arena.transform, new Vector2(.72f, .025f), new Vector2(.974f, .135f));
        arena.interactable = false;
        Ref(view, "arena", arena);
        root.gameObject.SetActive(false);
    }

    private static Text Label(Transform parent, string name, string value, int size, float left, float bottom, float right, float top)
    {
        var label = StageLabel(name, parent, value, size);
        Stretch(label.rectTransform, new Vector2(left, bottom), new Vector2(right, top));
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 6;
        label.resizeTextMaxSize = size;
        if (name == "Name" || name == "Title") label.alignment = TextAnchor.MiddleLeft;
        return label;
    }
}
