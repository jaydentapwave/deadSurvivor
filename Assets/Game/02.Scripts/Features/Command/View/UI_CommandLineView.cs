using UnityEngine;
using UnityEngine.UI;

[UnityEngine.RequireComponent(typeof(UnityEngine.CanvasRenderer))]
public sealed class UI_CommandLineView : MaskableGraphic
{
    private Vector2? _selected, _command, _marker, _start;
    private Vector2 _end;
    private CommandPreview _preview, _commandKind, _markerKind;
    private float _height, _radius;

    internal UI_DetectionRangeView CreateRanges(RectTransform top, string toggleText, UnityEngine.Events.UnityAction cycle)
    {
        var obj = new GameObject("DetectionRange", typeof(RectTransform), typeof(UI_DetectionRangeView));
        var view = obj.GetComponent<UI_DetectionRangeView>();
        var rect = view.rectTransform;
        rect.SetParent(transform.parent, false);
        rect.SetSiblingIndex(transform.GetSiblingIndex());
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        view.raycastTarget = false;
        view.enabled = false;
        view.Build(top, toggleText, cycle);
        return view;
    }

    public void UpdateUI(float height, float radius, Vector2? selected, Vector2? command, CommandPreview commandKind,
        Vector2? marker, CommandPreview markerKind, Vector2? start, Vector2 end, CommandPreview preview)
    {
        _height = height / canvas.scaleFactor;
        _radius = radius * _height * .5f;
        _selected = Local(selected); _command = Local(command); _marker = Local(marker); _start = Local(start);
        _end = Local(end).Value; _commandKind = commandKind; _markerKind = markerKind; _preview = preview;
        SetVerticesDirty();
    }

    private Vector2? Local(Vector2? point)
    {
        if (!point.HasValue) return null;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, point.Value, null, out var local);
        return local;
    }

    private static Color32 Tint(CommandPreview kind) => kind switch
    {
        CommandPreview.Attack => new Color32(224,80,80,255),
        CommandPreview.Heal => new Color32(96,208,96,255),
        CommandPreview.Guard => new Color32(96,160,224,255),
        CommandPreview.Move => new Color32(240,240,240,255),
        _ => new Color32(160,160,160,128)
    };

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (_selected.HasValue) Ring(vh, _selected.Value, .03f * _height, Color.white);
        if (_command.HasValue) Ring(vh, _command.Value, .02f * _height, Tint(_commandKind));
        if (_marker.HasValue) Ring(vh, _marker.Value, _radius, Tint(_markerKind));
        if (!_start.HasValue) return;
        Segment(vh, _start.Value, _end, .008f * _height, Tint(_preview));
        Ring(vh, _end, _radius, Tint(_preview));
    }

    private void Ring(VertexHelper vh, Vector2 center, float radius, Color32 tint)
    {
        var prev = center + Vector2.right * radius;
        for (int i = 1; i <= 48; i++)
        {
            float angle = i * (2 * Mathf.PI / 48);
            var next = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            Segment(vh, prev, next, .0035f * _height, tint);
            prev = next;
        }
    }

    internal static void Segment(VertexHelper vh, Vector2 a, Vector2 b, float width, Color32 tint)
    {
        var normal = Vector2.Perpendicular((b - a).normalized) * (.5f * width);
        int n = vh.currentVertCount;
        vh.AddVert(a + normal, tint, Vector2.zero); vh.AddVert(b + normal, tint, Vector2.zero);
        vh.AddVert(b - normal, tint, Vector2.zero); vh.AddVert(a - normal, tint, Vector2.zero);
        vh.AddTriangle(n, n+1, n+2); vh.AddTriangle(n, n+2, n+3);
    }
}
