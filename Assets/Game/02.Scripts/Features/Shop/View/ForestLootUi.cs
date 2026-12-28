using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

internal static class ForestLootUi
{
    private static readonly ResourceService Resources = new();
    private static readonly Dictionary<string, Sprite> Sprites = new();

    internal static void Skin(Image image, string key)
    {
        if (!Sprites.TryGetValue(key, out var sprite) || sprite == null)
        {
            var path = key.StartsWith("pc_") ? "Art/PassiveCards/" + key : "Art/ForestLoot/fl_" + key;
            Sprites[key] = sprite = Resources.Load<Sprite>(path);
        }
        image.type = Image.Type.Simple;
        image.sprite = sprite;
        image.color = Color.white;
    }
}
