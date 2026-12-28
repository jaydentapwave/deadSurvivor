using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The battle HUD lives inside the safe area. Keep its upper left controls and
// the formation's walking lane clear even with all six pieces of gear.
internal sealed class UI_FieldLootView
{
    private readonly RectTransform _root;
    private readonly Text _count;
    private readonly List<Row> _rowList = new();
    internal int Count { get; private set; }

    internal UI_FieldLootView(Transform parent, string heading)
    {
        _root = ExpeditionUi.Box(parent, "FieldLoot", 0, 1, 0, 1);
        _root.pivot = Vector2.up;
        _root.sizeDelta = new Vector2(108, 17);
        _root.anchoredPosition = new Vector2(7, -43);
        var header = CaravanUi.Layer(_root, "Header", CaravanUi.Ink);
        var title = ExpeditionUi.Label(header.transform, heading, .07f, 0, .72f, 1);
        title.alignment = TextAnchor.MiddleLeft;
        title.font = UiTypography.Strong;
        title.resizeTextMaxSize = 10;
        title.color = ForestWindow.Sand;
        _count = ExpeditionUi.Label(header.transform, "", .72f, 0, .94f, 1);
        _count.font = UiTypography.Strong;
        _count.resizeTextMaxSize = 10;
        _count.alignment = TextAnchor.MiddleRight;
        _count.color = CaravanUi.Gold;
        _root.gameObject.SetActive(false);
    }

    internal void Clear()
    {
        _root.gameObject.SetActive(false);
        for (int i = 0; i < Count; i++)
        {
            _rowList[i].Panel.gameObject.SetActive(false);
        }
        Count = 0;
    }

    internal void Append(string label, Sprite icon, Color tint)
    {
        if (Count == _rowList.Count)
        {
            _rowList.Add(new Row(_root, Count));
        }
        _root.gameObject.SetActive(true);
        _rowList[Count].Show(label, icon, tint);
        Count++;
        _count.text = Count.ToString();
    }

    internal void UpdateUI(float delta)
    {
        for (int i = 0; i < Count; i++)
        {
            _rowList[i].Animate(delta);
        }
    }

    private sealed class Row
    {
        internal readonly Image Panel;
        private readonly Image _frame;
        private readonly Image _icon;
        private readonly Text _label;
        private float _age;
        private static readonly Color Rest = new(.08f, .12f, .10f, .84f);

        internal Row(Transform parent, int index)
        {
            Panel = CaravanUi.Layer(parent, $"Loot{index}", Rest);
            var rect = Panel.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.sizeDelta = new Vector2(108, 22);
            rect.anchoredPosition = new Vector2(0, -19 - index * 23);
            _frame = ForestWindow.Panel(rect, "Slot", "cell", .012f, .04f, .202f, .96f);
            _icon = ForestWindow.Picture(_frame.transform, "Icon", null, .08f, .08f, .92f, .92f);
            _label = ExpeditionUi.Label(rect, "", .24f, .03f, .97f, .97f);
            _label.font = UiTypography.Strong;
            _label.resizeTextMinSize = 8;
            _label.resizeTextMaxSize = 11;
            _label.alignment = TextAnchor.MiddleLeft;
            _label.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        internal void Show(string label, Sprite icon, Color tint)
        {
            Panel.gameObject.SetActive(true);
            _frame.color = tint;
            _icon.sprite = icon;
            _icon.enabled = icon != null;
            _label.text = label;
            _label.color = Color.Lerp(tint, CaravanUi.Cream, .7f);
            _age = 0;
        }

        internal void Animate(float delta)
        {
            if (_age >= .65f)
            {
                return;
            }
            _age += delta;
            float enter = Mathf.SmoothStep(0, 1, _age / .16f);
            var position = Panel.rectTransform.anchoredPosition;
            position.x = -7 * (1 - enter);
            Panel.rectTransform.anchoredPosition = position;
            Panel.color = Color.Lerp(CaravanUi.Teal, Rest, _age / .65f);
        }
    }
}
