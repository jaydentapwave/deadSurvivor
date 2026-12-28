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

    public void UpdateUI(StageData stage, ZoneMapModel map, string current, bool canDepart,
        string previewText, int previewWaves, string[] members, float[] hp)
    {
        if (LabProfile.Active != LabMode.Main)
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

        float width = Mathf.Min(98, grid.rect.width / columns);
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
            rect.sizeDelta = new Vector2(Mathf.Min(86, width - 10), Mathf.Min(height - 8, 52));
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
