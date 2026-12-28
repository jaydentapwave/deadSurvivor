using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 전투 중 장착 배낭을 표시한다. 회전한 장비도 정비 화면과 같은 방식으로 칸마다 나눠 그린다.
public sealed class UI_PortraitInventoryView
{
    private readonly UI_BattleHudView _hud;
    private readonly RectTransform _panel;
    private readonly Text _title;
    private readonly Image _portrait, _marker;
    private readonly Text _reach;
    private readonly RectTransform _flag;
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
        _marker = CaravanUi.Layer(hud.transform, "BagOwner", CaravanUi.Gold);
        _marker.sprite = null;
        _marker.rectTransform.anchorMin = _marker.rectTransform.anchorMax = new Vector2(.5f, 0);
        _marker.rectTransform.sizeDelta = Vector2.one * 6;
        _marker.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        _marker.transform.SetAsLastSibling();
        var frame = CaravanUi.Layer(hud.transform, "PortraitInventory", CaravanUi.Teal);
        ForestLootUi.Skin(frame, "active");
        frame.raycastTarget = true;
        _panel = frame.rectTransform;
        _panel.SetAsLastSibling();
        _panel.anchorMin = _panel.anchorMax = _panel.pivot = Vector2.right;
        _panel.sizeDelta = new Vector2(122, 142);
        var ring = ForestWindow.Panel(_panel, "Ring", "pc_portrait");
        Place(ring.rectTransform, 7, 5, 21, 21);
        _portrait = ForestWindow.Picture(ring.transform, "Portrait", null, .12f, .12f, .88f, .88f);
        _title = Label(_panel, "Title", 10, TextAnchor.MiddleLeft);
        _title.resizeTextForBestFit = true;
        _title.resizeTextMinSize = 7;
        _title.resizeTextMaxSize = 10;
        Place(_title.rectTransform, 30, 4, 46, 23);
        _reach = Label(_panel, "Reach", 9, TextAnchor.MiddleCenter);
        _reach.color = ForestWindow.Sand;
        Place(_reach.rectTransform, 75, 4, 23, 23);
        var close = CaravanUi.Layer(_panel, "Close", Color.clear);
        close.transform.SetAsLastSibling();
        close.raycastTarget = true;
        Place(close.rectTransform, 97, 4, 22, 23);
        Close = close.gameObject.AddComponent<Button>();
        Close.targetGraphic = close;
        Label(close.transform, "Label", 16, TextAnchor.MiddleCenter).text = "×";

        var grid = CaravanUi.Layer(_panel, "Grid", CaravanUi.Ink).rectTransform;
        grid.SetAsLastSibling();
        Place(grid, 10, 29, 102, 102);
        _width = rules.BagWidth;
        int count = _width * rules.BagHeight;
        _rims = new Image[count];
        _tiles = new Image[count];
        _icons = new UI_ItemIconView[count];
        _fallbackNames = new Text[count];
        for (int i = 0; i < count; i++)
        {
            var rim = _rims[i] = CaravanUi.Layer(grid, $"Cell{i}", CaravanUi.Tile);
            float w = 102f / _width, h = 102f / rules.BagHeight;
            Place(rim.rectTransform, i % _width * w, i / _width * h, w - 1, h - 1);
            rim.sprite = null;
            _tiles[i] = CaravanUi.Layer(rim.transform, "Tile", CaravanUi.Slate, 1.2f);
            _tiles[i].rectTransform.offsetMin = _tiles[i].rectTransform.offsetMax = Vector2.zero;
            _icons[i] = ItemIconUtils.Create(rim.transform);
            // 테두리 사이의 1단위 간격을 그림만 양쪽에서 절반씩 채운다.
            _icons[i].JoinBagCells = true;
            _icons[i].rectTransform.offsetMin = -Vector2.one * 0.5f;
            _icons[i].rectTransform.offsetMax = Vector2.one * 0.5f;
            _fallbackNames[i] = Label(rim.transform, "Name", 9, TextAnchor.MiddleCenter);
        }
        _flag = ExpeditionUi.Box(_panel, "LeadWeapon", 0, 0, 1, 1);
        ForestWindow.Flag(_flag);
    }

    public void Position(int owner)
    {
        var hudRect = (RectTransform)_hud.transform;
        float bottom = 6;
        float left = hudRect.rect.xMax - _panel.rect.width - 7;
        foreach (var card in _hud.MemberStatusViews)
        {
            if (!card.gameObject.activeSelf) continue;
            ((RectTransform)card.transform).GetWorldCorners(_corners);
            var topRight = hudRect.InverseTransformPoint(_corners[2]);
            if (card == _hud.MemberStatusViews[owner])
            {
                var center = hudRect.InverseTransformPoint((_corners[1] + _corners[2]) * .5f);
                _marker.rectTransform.anchoredPosition = new Vector2(center.x - hudRect.rect.center.x, topRight.y - hudRect.rect.yMin + 6);
            }
            if (topRight.x + 4 > left)
                bottom = Mathf.Max(bottom, topRight.y - hudRect.rect.yMin + 5);
        }
        _panel.anchoredPosition = new Vector2(-7, bottom);
    }

    public void Show(string title, IReadOnlyList<BagItem> bag, ItemRepository items,
        GradeRepository grades, SpriteAtlasService atlas, Sprite portrait = null)
    {
        _panel.gameObject.SetActive(true);
        _marker.enabled = true;
        _title.text = title;
        _portrait.sprite = portrait;
        _portrait.enabled = portrait != null;
        var (slot, lead) = items.Anchor(bag);
        _flag.gameObject.SetActive(slot >= 0);
        _reach.text = slot < 0 ? "" : $"{items.RangeMeters(bag[slot].ItemId):0.##}m";
        if (slot >= 0)
        {
            _flag.SetParent(_rims[lead].transform, false);
            _flag.SetAsLastSibling();
            _flag.offsetMin = _flag.offsetMax = Vector2.zero;
        }
        for (int i = 0; i < _rims.Length; i++)
        {
            _rims[i].color = CaravanUi.Ink;
            ForestLootUi.Skin(_tiles[i], "lit");
            _tiles[i].rectTransform.offsetMin = _tiles[i].rectTransform.offsetMax = Vector2.zero;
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
                var tile = _tiles[index];
                tile.sprite = null;
                tile.color = new Color32(66, 49, 47, 255);
                var uv = ItemIconUtils.GetCellUv(cell - new Vector2Int(item.X, item.Y), size);
                tile.rectTransform.offsetMin = new Vector2(uv.xMin < .001f ? .65f : -.5f, uv.yMin < .001f ? .65f : -.5f);
                tile.rectTransform.offsetMax = new Vector2(uv.xMax > .999f ? -.65f : .5f, uv.yMax > .999f ? -.65f : .5f);
                _icons[index].UpdateUI(icon, item.Rotation, uv, Color.white);
                if (icon == null && cell == _occupied[0])
                    _fallbackNames[index].text = data.Name.Substring(0, Mathf.Min(data.Name.Length, 2));
            }
        }
    }

    public void Hide()
    {
        _panel.gameObject.SetActive(false);
        _marker.enabled = false;
    }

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
