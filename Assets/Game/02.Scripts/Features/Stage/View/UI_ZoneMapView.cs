using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class UI_ZoneMapView : MonoBehaviour
{
    [SerializeField] private UI_ZoneMapCellView[] cells;
    [SerializeField] private RectTransform[] links;
    [SerializeField] private RectTransform grid;
    [SerializeField] private Text preview;
    [SerializeField] private Text[] hpLines;
    [SerializeField] private Image[] hpBars;
    [SerializeField] private Button depart, abandon;
    public UI_ZoneMapCellView[] Cells => cells;
    public Button DepartButton => depart;
    public Button AbandonButton => abandon;
    public int PreviewWaveCount { get; private set; }
    public int HpLineCount => System.Array.FindAll(hpLines, t => t.gameObject.activeSelf).Length;

    private RawImage _landscape;
    private Text _destination;
    private readonly ResourceService _resources = new();

    private void DrawForestMap(string selected, bool canDepart)
    {
        if (_landscape == null)
        {
            var backdrop = transform.Find("Backdrop").GetComponent<Image>();
            ForestLootUi.Skin(backdrop, "shade");
            transform.Find("Title").gameObject.SetActive(false);
            ForestWindow.Title(transform, "구역 선택", .905f);
            ForestWindow.Place(grid, .045f, .321f, .634f, .842f);
            var panel = (RectTransform)transform.Find("PreviewPanel");
            panel.Find("Surface").gameObject.SetActive(false);
            ForestLootUi.Skin(panel.GetComponent<Image>(), "bag");
            ForestWindow.Place(panel, .655f, .318f, .957f, .824f);
            _destination = ExpeditionUi.Label(panel, "", .055f, .782f, .945f, .973f);
            _destination.resizeTextMaxSize = 15;
            _destination.font = UiTypography.Display;
            _destination.color = ForestWindow.Sand;
            _landscape = ExpeditionUi.Box(panel, "Destination", .077f, .37f, .923f, .775f).gameObject.AddComponent<RawImage>();
            _landscape.raycastTarget = false;
            ForestWindow.Place(preview.rectTransform, .666f, .335f, .946f, .5f);
            preview.resizeTextForBestFit = true;
            preview.resizeTextMaxSize = 11;
            preview.resizeTextMinSize = 8;
            preview.color = CaravanUi.Cream;
            preview.alignment = TextAnchor.MiddleCenter;
            foreach (var link in links) link.GetComponent<Image>().color = ForestWindow.Sand;
            var lower = ForestWindow.Panel(transform, "Roster", "tray", .04f, .042f, .638f, .288f);
            lower.transform.SetSiblingIndex(hpLines[0].transform.GetSiblingIndex());
            for (int i = 0; i < hpLines.Length; i++)
            {
                float l = .072f + (i % 2) * .285f;
                float y = .198f - i / 2 * .101f;
                ForestWindow.Place(hpLines[i].rectTransform, l, y, l + .247f, y + .06f);
                ForestWindow.Place((RectTransform)hpBars[i].transform.parent, l, y - .016f, l + .245f, y - .006f);
                hpLines[i].font = UiTypography.Strong;
                hpLines[i].color = CaravanUi.Cream;
                hpBars[i].color = ForestWindow.Jade;
            }
            ForestWindow.Place(depart.image.rectTransform, .659f, .157f, .953f, .281f);
            ForestWindow.Place(abandon.image.rectTransform, .719f, .046f, .893f, .134f);
            ForestWindow.Action(abandon, "back", 11);
            abandon.GetComponentInChildren<Text>(true).text = "원정 포기";
        }
        ForestWindow.Action(depart, canDepart ? "finish" : "back", 16);
        _landscape.enabled = selected != null;
        if (selected != null)
        {
            _landscape.texture = ForestCastArt.RoadForZone(_resources, selected).texture;
            // 선택한 구역의 풍경을 가로로 자르되 원본 비율은 유지한다.
            var area = _landscape.rectTransform;
            float ratio = area.rect.width / Mathf.Max(1, area.rect.height);
            float h = Mathf.Clamp01((16f / 9f) / ratio);
            _landscape.uvRect = new Rect(0, (1 - h) * .5f, 1, h);
        }
        _destination.text = selected == null ? "이동할 구역 선택" : UI_ZoneMapCellView.Landmark(selected);
    }

    public void UpdateUI(StageData stage, ZoneMapModel map, string current, bool canDepart,
        string previewText, int previewWaves, string[] members, float[] hp)
    {
        if (LabProfile.Free) DrawForestMap(map.Selected.CurrentValue, canDepart);
        else if (LabProfile.Active != LabMode.Main)
        {
            var backdrop = transform.Find("Backdrop").GetComponent<Image>();
            backdrop.sprite = null;
            backdrop.color = new Color32(21, 25, 18, 64);
            var panel = transform.Find("PreviewPanel");
            panel.Find("Surface").gameObject.SetActive(false);
            CaravanUi.Panel(panel.GetComponent<Image>(), CaravanUi.Slate);
            CaravanUi.Trim(panel, true);
            preview.color = CaravanUi.Cream;
            CaravanUi.Action(depart, canDepart ? CaravanUi.Gold : CaravanUi.Tile, canDepart ? CaravanUi.Ink : CaravanUi.Muted);
            CaravanUi.Action(abandon, CaravanUi.Slate, CaravanUi.Coral);
            foreach (var hpLabel in hpLines)
            {
                hpLabel.color = CaravanUi.Cream;
            }
            foreach (var bar in hpBars) bar.color = CaravanUi.Mint;
            foreach (var link in links) link.GetComponent<Image>().color = CaravanUi.Brass;
        }
        int columns = 1;
        foreach (var zone in stage.zones)
        {
            columns = Mathf.Max(columns, zone.mapCol + 1);
        }

        float width = Mathf.Min(LabProfile.Free ? 116 : 98, grid.rect.width / columns);
        float height = Mathf.Min(65, grid.rect.height / 2.5f);
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i].gameObject.SetActive(i < stage.zones.Length);
            if (i >= stage.zones.Length)
            {
                continue;
            }

            var zone = stage.zones[i];
            var rect = (RectTransform)cells[i].transform;
            rect.sizeDelta = new Vector2(Mathf.Min(LabProfile.Free ? 96 : 86, width - 10), Mathf.Min(height - 8, 52));
            rect.anchoredPosition = new Vector2((zone.mapCol - (columns - 1) * .5f) * width, (zone.mapRow - .35f) * height);
            cells[i].UpdateUI(zone, map.State(zone.id), zone.id == current, zone.id == map.Selected.CurrentValue);
        }
        var pairs = new HashSet<(int, int)>();
        int line = 0;
        for (int i = 0; i < stage.zones.Length; i++)
        {
            foreach (var id in stage.zones[i].links)
            {
                int j = System.Array.FindIndex(stage.zones, zone => zone.id == id);
                if (!pairs.Add((Mathf.Min(i, j), Mathf.Max(i, j))))
                {
                    continue;
                }

                var from = ((RectTransform)cells[i].transform).anchoredPosition;
                var to = ((RectTransform)cells[j].transform).anchoredPosition;
                var link = links[line++];
                link.gameObject.SetActive(true);
                link.anchoredPosition = (from + to) * .5f;
                var delta = to - from;
                var direction = delta.normalized;
                var size = ((RectTransform)cells[i].transform).sizeDelta;
                // Clip the segment at both cell edges so it never crosses their labels.
                float covered = 1f / Mathf.Max(Mathf.Abs(direction.x) / size.x, Mathf.Abs(direction.y) / size.y);
                link.sizeDelta = new Vector2(Mathf.Max(0, delta.magnitude - covered), 2);
                link.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg);
            }
        }
        for (; line < links.Length; line++)
        {
            links[line].gameObject.SetActive(false);
        }

        preview.text = previewText;
        PreviewWaveCount = previewWaves;
        depart.interactable = canDepart;
        for (int i = 0; i < hpLines.Length; i++)
        {
            hpLines[i].text = members[i];
            hpBars[i].fillAmount = hp[i];
        }
    }

#if UNITY_EDITOR
    private IEnumerable<Rect> VisibleRects()
    {
        foreach (var cell in cells)
        {
            if (cell.gameObject.activeSelf)
            {
                yield return ScreenRect((RectTransform)cell.transform);
            }
        }

        yield return ScreenRect(preview.rectTransform);
        foreach (var text in hpLines)
        {
            yield return ScreenRect(text.rectTransform);
        }

        foreach (var button in new[] { depart, abandon })
        {
            yield return ScreenRect((RectTransform)button.transform);
        }
    }

    private static Rect ScreenRect(RectTransform rt)
    {
        var corners = new Vector3[4];
        rt.GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    public bool InsideSafeArea
    {
        get
        {
            var safe = GetComponentInParent<UI_SafeAreaPanel>().AppliedSafeArea;
            foreach (var rect in VisibleRects())
            {
                if (rect.xMin < safe.xMin - .5f || rect.xMax > safe.xMax + .5f ||
                                rect.yMin < safe.yMin - .5f || rect.yMax > safe.yMax + .5f)
                {
                    return false;
                }
            }

            return true;
        }
    }

    public bool ElementsOverlap
    {
        get
        {
            var rects = new List<Rect>(VisibleRects());
            for (int i = 0; i < rects.Count; i++)
            {
                for (int j = i + 1; j < rects.Count; j++)
                {
                    if (rects[i].Overlaps(rects[j]))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
#endif
}
