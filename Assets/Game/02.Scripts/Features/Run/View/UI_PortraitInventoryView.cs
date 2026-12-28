using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 전투 중 장착 배낭을 표시한다. 회전한 장비도 정비 화면과 같은 방식으로 칸마다 나눠 그린다.
public sealed class UI_PortraitInventoryView
{
    private readonly UI_BattleHudView _hud;
    private readonly RectTransform _panel;
    private readonly Text _title;
    private readonly int _width;
    private readonly Image[] _rims;
    private readonly Image[] _tiles;
    private readonly UI_ItemIconView[] _icons;
    private readonly Text[] _fallbackNames;
    private readonly List<Vector2Int> _occupied = new();
    private readonly Vector3[] _corners = new Vector3[4];
    public Button Close { get; }

    public UI_PortraitInventoryView(UI_BattleHudView hud, BagRulesData rules)
    {
        _hud = hud;
        var frame = CaravanUi.Layer(hud.transform, "PortraitInventory", CaravanUi.Teal);
        CaravanUi.Trim(frame.transform);
        frame.raycastTarget = true;
        _panel = frame.rectTransform;
        _panel.SetAsLastSibling();
        _panel.anchorMin = _panel.anchorMax = _panel.pivot = Vector2.right;
        _panel.sizeDelta = new Vector2(124, 146);
        CaravanUi.Layer(_panel, "Body", CaravanUi.Ink, 1.5f);

        _title = Label(_panel, "Title", 13, TextAnchor.MiddleLeft);
        Place(_title.rectTransform, 8, 2, 88, 22);
        var close = CaravanUi.Layer(_panel, "Close", CaravanUi.Tile);
        close.transform.SetAsLastSibling();
        close.raycastTarget = true;
        Place(close.rectTransform, 98, 3, 22, 21);
        Close = close.gameObject.AddComponent<Button>();
        Close.targetGraphic = close;
        Label(close.transform, "Label", 16, TextAnchor.MiddleCenter).text = "×";

        var grid = CaravanUi.Layer(_panel, "Grid", CaravanUi.Ink).rectTransform;
        grid.SetAsLastSibling();
        Place(grid, 5, 26, 114, 114);
        _width = rules.BagWidth;
        int count = _width * rules.BagHeight;
        _rims = new Image[count];
        _tiles = new Image[count];
        _icons = new UI_ItemIconView[count];
        _fallbackNames = new Text[count];
        for (int i = 0; i < count; i++)
        {
            var rim = _rims[i] = CaravanUi.Layer(grid, $"Cell{i}", CaravanUi.Tile);
            float w = 114f / _width, h = 114f / rules.BagHeight;
            Place(rim.rectTransform, i % _width * w, i / _width * h, w - 1, h - 1);
            _tiles[i] = CaravanUi.Layer(rim.transform, "Tile", CaravanUi.Slate, 1.2f);
            _icons[i] = ItemIconUtils.Create(rim.transform);
            // 테두리 사이의 1단위 간격을 그림만 양쪽에서 절반씩 채운다.
            _icons[i].JoinBagCells = true;
            _icons[i].rectTransform.offsetMin = -Vector2.one * 0.5f;
            _icons[i].rectTransform.offsetMax = Vector2.one * 0.5f;
            _fallbackNames[i] = Label(rim.transform, "Name", 9, TextAnchor.MiddleCenter);
        }
    }

    public void Position()
    {
        var hudRect = (RectTransform)_hud.transform;
        float bottom = 6;
        float left = hudRect.rect.xMax - _panel.rect.width - 7;
        foreach (var card in _hud.MemberStatusViews)
        {
            if (!card.gameObject.activeSelf) continue;
            ((RectTransform)card.transform).GetWorldCorners(_corners);
            var topRight = hudRect.InverseTransformPoint(_corners[2]);
            if (topRight.x + 4 > left)
                bottom = Mathf.Max(bottom, topRight.y - hudRect.rect.yMin + 5);
        }
        _panel.anchoredPosition = new Vector2(-7, bottom);
    }

    public void Show(string title, IReadOnlyList<BagItem> bag, ItemRepository items,
        GradeRepository grades, SpriteAtlasService atlas)
    {
        _panel.gameObject.SetActive(true);
        _title.text = title;
        for (int i = 0; i < _rims.Length; i++)
        {
            _rims[i].color = CaravanUi.Tile;
            _tiles[i].color = CaravanUi.Slate;
            _icons[i].enabled = false;
            _fallbackNames[i].text = "";
        }
        foreach (var item in bag)
        {
            var data = items.Get(item.ItemId);
            var icon = string.IsNullOrEmpty(data.Icon) ? null : atlas.Get(data.Icon);
            var size = icon != null ? ItemIconUtils.GetSize(icon, item.Rotation) : Vector2Int.one;
            ColorUtility.TryParseHtmlString(grades.Get(item.Grade).Color, out var gradeColor);
            BagRules.GetItemCells(item, items, _occupied);
            foreach (var cell in _occupied)
            {
                if (cell.x < 0 || cell.x >= _width || cell.y < 0 || cell.y >= _rims.Length / _width) continue;
                int index = cell.y * _width + cell.x;
                _rims[index].color = gradeColor;
                _tiles[index].color = CaravanUi.Tile;
                var uv = ItemIconUtils.GetCellUv(cell - new Vector2Int(item.X, item.Y), size);
                _icons[index].UpdateUI(icon, item.Rotation, uv, Color.white);
                if (icon == null && cell == _occupied[0])
                    _fallbackNames[index].text = data.Name.Substring(0, Mathf.Min(data.Name.Length, 2));
            }
        }
    }

    public void Hide() => _panel.gameObject.SetActive(false);

    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static Text Label(Transform parent, string name, int size, TextAnchor align)
    {
        var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        text.rectTransform.SetParent(parent, false);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        text.font = UiTypography.Strong;
        text.fontSize = size;
        text.color = CaravanUi.Cream;
        text.alignment = align;
        text.raycastTarget = false;
        return text;
    }
}
