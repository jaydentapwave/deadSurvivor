using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// 실험 전투용 표시. 바닥에서 경계를 먼저 구하고 각 점을 대원과 같은 카메라로 투영한다.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class UI_DetectionRangeView : MaskableGraphic
{
    private const int Steps = 128;
    private ViewRulesData _view;
    private Vector2 _foot;
    private float _reach, _detection;
    private Rect _area;
    private Image _toggle, _legend;
    private Text _toggleText, _nameText, _reachText, _detectionText;

    internal void Build(RectTransform top, string toggleText, UnityAction cycle)
    {
        _toggle = CaravanUi.Layer(top, "RangeToggle", CaravanUi.Slate);
        Place(_toggle.rectTransform, Vector2.one, -130, -26, 48, 38);
        MakeButton(_toggle, OnToggleClicked);
        _toggleText = Label(_toggle, toggleText, 0, 46, CaravanUi.Cream);

        _legend = CaravanUi.Layer(top, "RangeLegend", CaravanUi.Ink);
        Place(_legend.rectTransform, new Vector2(.5f, 1), 0, -65, 232, 26);
        var name = CaravanUi.Layer(_legend.transform, "RangeMember", CaravanUi.Tile);
        Place(name.rectTransform, Vector2.one * .5f, -87, 0, 54, 23);
        if (cycle != null)
        {
            MakeButton(name, cycle);
        }
        _nameText = Label(name, "", 0, 54, CaravanUi.Cream);
        _reachText = Label(_legend, "", -21, 76, CaravanUi.Gold);
        _detectionText = Label(_legend, "", 64, 96, CaravanUi.Mint);
        _legend.gameObject.SetActive(false);
    }

    private static void Place(RectTransform rect, Vector2 anchor, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x, y);
        rect.SetAsLastSibling();
    }

    private static void MakeButton(Image image, UnityAction click)
    {
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(click);
    }

    private static Text Label(Image parent, string caption, float x, float width, Color32 tint)
    {
        var label = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.rectTransform.SetParent(parent.transform, false);
        Place(label.rectTransform, Vector2.one * .5f, x, 0, width, 22);
        label.raycastTarget = false;
        label.font = UiTypography.Strong;
        label.fontSize = 11;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = tint;
        label.text = caption;
        return label;
    }

    private void OnToggleClicked()
    {
        enabled = !enabled;
        _toggle.color = enabled ? CaravanUi.Teal : CaravanUi.Slate;
        _toggleText.color = enabled ? CaravanUi.Mint : CaravanUi.Cream;
        if (!enabled)
        {
            _legend.gameObject.SetActive(false);
        }
    }

    public void UpdateUI(ViewRulesData view, Vector2 foot, float reach, float detection,
        Rect area, string memberLabel, string reachLabel, string detectionLabel)
    {
        _view = view;
        _foot = foot;
        _reach = reach;
        _detection = detection;
        _area = area;
        SetVerticesDirty();
        _legend.gameObject.SetActive(view != null);
        if (view != null)
        {
            _nameText.text = memberLabel;
            _reachText.text = reachLabel;
            _detectionText.text = detectionLabel;
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (_view == null)
        {
            return;
        }
        if (_area.width > 0 || _detection > 0)
        {
            Draw(vh, _detection, _area, CaravanUi.Mint);
        }
        Draw(vh, _reach, default, CaravanUi.Gold);
    }

    private Vector2 Project(Vector2 floor)
    {
        var world = IsoProjection.FloorToWorld(floor, _view.WorldScale, _view.VisualTerrain);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, _view.Frame.Project(world), null, out var local);
        return local;
    }

    private void Draw(VertexHelper vh, float radius, Rect area, Color32 tint)
    {
        var center = Project(area.width > 0 ? area.center : _foot);
        var fill = tint;
        fill.a = 22;
        var previous = Vector2.zero;
        for (int i = 0; i <= Steps; i++)
        {
            float angle = i * (2 * Mathf.PI / Steps);
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var floor = area.width > 0
                ? area.center + Vector2.Scale(area.size * .5f, direction / Mathf.Max(Mathf.Abs(direction.x), Mathf.Abs(direction.y)))
                : _foot + direction * radius;
            var point = Project(floor);
            if (i > 0)
            {
                int n = vh.currentVertCount;
                vh.AddVert(center, fill, Vector2.zero);
                vh.AddVert(previous, fill, Vector2.zero);
                vh.AddVert(point, fill, Vector2.zero);
                vh.AddTriangle(n, n + 1, n + 2);
                UI_CommandLineView.Segment(vh, previous, point, 2.6f, new Color32(18, 26, 42, 164));
                UI_CommandLineView.Segment(vh, previous, point, 1.5f, tint);
            }
            previous = point;
        }
    }
}
