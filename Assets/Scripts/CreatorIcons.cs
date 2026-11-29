using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// v1.7: les icones del Creador (píxel art, dibuix a CreatorIcons.g.cs) i com es posen dins d'un botó amb ombra
public static partial class CreatorIcons
{
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static bool Has(string name) => Art.ContainsKey(name);

    public static Sprite Get(string name)
    {
        if (cache.TryGetValue(name, out var sprite) && sprite != null) return sprite;
        if (!Art.TryGetValue(name, out var rows)) return null;
        var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                texture.SetPixel(x, 15 - y, Ink.TryGetValue(rows[y][x], out var color) ? (Color)color : Color.clear);
        texture.Apply(false, true);
        return cache[name] = Sprite.Create(texture, new Rect(0, 0, 16, 16), Vector2.one * .5f, 16f);
    }

    public static Image Attach(Transform button, string name, Vector2 at, float size)
    {
        var sprite = Get(name);
        if (sprite == null) return null;
        Layer(button, "Ombra de la icona", sprite, at + new Vector2(2f, -2f), size, new Color(0f, 0f, 0f, .5f));
        return Layer(button, "Icona", sprite, at, size, Color.white);
    }

    static Image Layer(Transform parent, string name, Sprite sprite, Vector2 at, float size, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = sprite; image.color = color; image.raycastTarget = false;
        image.rectTransform.anchoredPosition = at;
        image.rectTransform.sizeDelta = Vector2.one * size;
        return image;
    }
}
