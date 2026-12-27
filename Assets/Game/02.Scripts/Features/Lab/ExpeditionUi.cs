using System;
using UnityEngine;
using UnityEngine.UI;

internal static class ExpeditionUi
{
    internal static RectTransform Box(Transform parent, string name, float left, float bottom, float right, float top)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    internal static Text Label(Transform parent, string value, float x, float y, float right, float top)
    {
        var label = Box(parent, "Label", x, y,right, top).gameObject.AddComponent<Text>();
        label.font = UiTypography.Body;
        label.color = CaravanUi.Cream;
        label.alignment = TextAnchor.MiddleCenter;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 10;
        label.resizeTextMaxSize = 24;
        label.text = value;
        label.raycastTarget = false;
        return label;
    }

    internal static Button Button(Transform parent, string name, string value, float x, float y, float right, float top, Action action)
    {
        var box = Box(parent, name, x, y,right, top);
        var image = box.gameObject.AddComponent<Image>();
        CaravanUi.Panel(image, value == null ? CaravanUi.Slate : CaravanUi.Tile);
        var button = box.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        if (value != null)
        {
            var label = Label(box, value, .04f, .04f, .96f, .96f);
            label.font = UiTypography.Display;
            label.resizeTextMaxSize = 18;
            if (name == "Depart" || name == "Retry" || name == "LabEntry")
            {
                CaravanUi.Action(button, CaravanUi.Gold, CaravanUi.Ink);
            }
            if (name == "Reset" || name == "ClearBag" || name == "Confirm")
            {
                label.color = CaravanUi.Coral;
                label.resizeTextMaxSize = 13;
            }
        }
        button.onClick.AddListener(() => action());
        return button;
    }
}
