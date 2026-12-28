using UnityEngine;
using UnityEngine.UI;

// 패시브 선택과 전리품 분배에서 쓰는 장식을 원정의 다른 화면에도 사용한다.
internal static class ForestWindow
{
    internal static readonly Color32 Jade = new(155, 239, 207, 255);
    internal static readonly Color32 Sand = new(242, 209, 151, 255);

    internal static void Place(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    internal static Image Panel(Transform parent, string name, string key,
        float left = 0, float bottom = 0, float right = 1, float top = 1)
    {
        var image = ExpeditionUi.Box(parent, name, left, bottom, right, top).gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        ForestLootUi.Skin(image, key);
        return image;
    }

    internal static Image Picture(Transform parent, string name, Sprite sprite,
        float left, float bottom, float right, float top)
    {
        var image = ExpeditionUi.Box(parent, name, left, bottom, right, top).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.enabled = sprite != null;
        return image;
    }

    internal static void Action(Button button, string key, int size)
    {
        CaravanUi.Action(button, CaravanUi.Tile, key == "finish" ? CaravanUi.Ink : CaravanUi.Cream);
        var trim = button.transform.Find("ForestTrim");
        if (trim != null) trim.gameObject.SetActive(false);
        ForestLootUi.Skin(button.image, key);
        var text = button.GetComponentInChildren<Text>(true);
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 8;
        text.fontSize = text.resizeTextMaxSize = size;
    }

    internal static Text Title(Transform parent, string text, float y, float width = .42f)
    {
        var leaf = Panel(parent, "Heading", "pc_heading", .5f - width * .5f, y - .064f, .5f + width * .5f, y + .064f);
        var title = ExpeditionUi.Label(leaf.transform, text, .25f, 0, .75f, 1);
        title.font = UiTypography.Display;
        title.resizeTextMaxSize = 21;
        return title;
    }

    internal static void Flag(Transform parent)
    {
        void Part(string name, float l, float b, float r, float t)
        {
            var line = ExpeditionUi.Box(parent, name, l, b, r, t).gameObject.AddComponent<Image>();
            line.raycastTarget = false;
            line.color = Sand;
        }
        Part("Pole", .07f, .69f, .115f, .94f);
        Part("Flag", .115f, .8f, .285f, .94f);
    }
}
