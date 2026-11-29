using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// v1.7: com es veuen els obstacles dels mapes pintats amb blocs, perquè es distingisca d'un colp d'ull què para el pas.
//  · MUR (el dibuix ompli la casella): bloc alçat, amb contorn negre com el de l'aigua, vora clara dalt i cara fosca davall.
//  · OBJECTE (barril, soca, pupitre...): una ombra sota la seua forma, no la franja d'un bloc sencer.
public static class WallLook
{
    public const float WallCover = .9f;   // a partir d'ací el dibuix es considera un mur

    public struct Shape
    {
        public float cover;     // part de la casella que ocupa el dibuix
        public RectInt box;     // caixa del dibuix en píxels de 16×16, amb l'origen baix a l'esquerra
        public bool IsWall => cover >= WallCover;
    }

    static readonly Dictionary<Sprite, Shape> shapes = new Dictionary<Sprite, Shape>();

    public static Shape Measure(Sprite sprite)
    {
        var whole = new Shape { cover = 1f, box = new RectInt(0, 0, 16, 16) };
        if (sprite == null) return whole;
        if (shapes.TryGetValue(sprite, out var known)) return known;
        var rect = sprite.rect;
        int width = Mathf.Max(1, (int)rect.width), height = Mathf.Max(1, (int)rect.height);
        var pixels = Read(sprite.texture, (int)rect.x, (int)rect.y, width, height);
        int count = 0, x0 = width, y0 = height, x1 = -1, y1 = -1;
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                if (pixels[y * width + x].a < .4f) continue;
                count++;
                x0 = Mathf.Min(x0, x); y0 = Mathf.Min(y0, y); x1 = Mathf.Max(x1, x); y1 = Mathf.Max(y1, y);
            }
        var shape = whole;
        if (count > 0)
        {
            float sx = 16f / width, sy = 16f / height;
            shape.cover = count / (float)(width * height);
            shape.box = new RectInt(Mathf.RoundToInt(x0 * sx), Mathf.RoundToInt(y0 * sy),
                Mathf.Max(1, Mathf.RoundToInt((x1 - x0 + 1) * sx)), Mathf.Max(1, Mathf.RoundToInt((y1 - y0 + 1) * sy)));
        }
        shapes[sprite] = shape;
        return shape;
    }

    static Color[] Read(Texture2D texture, int x, int y, int width, int height)
    {
        if (texture.isReadable) return texture.GetPixels(x, y, width, height);
        var buffer = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        Graphics.Blit(texture, buffer);
        RenderTexture.active = buffer;
        var copy = new Texture2D(width, height, TextureFormat.RGBA32, false);
        copy.ReadPixels(new Rect(x, y, width, height), 0, 0);
        copy.Apply();
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(buffer);
        var pixels = copy.GetPixels();
        Object.Destroy(copy);
        return pixels;
    }

    static Tile MakeTile(Color32[] pixels, int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        var tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 16f, 0, SpriteMeshType.FullRect);
        tile.colliderType = Tile.ColliderType.None;
        return tile;
    }

    // ---------- Murs ----------
    // Bits dels costats que donen a una casella que no és mur
    public const int Up = 1, Right = 2, Down = 4, Left = 8, UpRight = 16, DownRight = 32, DownLeft = 64, UpLeft = 128;
    static readonly Dictionary<(int, bool), Tile> relief = new();

    public static Tile Relief(int mask, bool stone = false)
    {
        var key = (mask, stone);
        if (relief.TryGetValue(key, out var tile) && tile != null) return tile;
        var pixels = new Color32[256];
        void Fill(int x0, int y0, int x1, int y1, Color32 color)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++) pixels[y * 16 + x] = color;
        }
        var ink = new Color32(14, 12, 20, 235);
        if ((mask & Down) != 0) { Fill(0, 1, 15, 4, new Color32(8, 6, 14, 108)); Fill(0, 5, 15, 5, new Color32(255, 255, 255, 70)); } // cara frontal
        if ((mask & Up) != 0) Fill(0, 14, 15, 14, new Color32(255, 255, 255, 88));
        if ((mask & Left) != 0) Fill(1, (mask & Down) != 0 ? 6 : 0, 1, 14, new Color32(255, 255, 255, 46));
        if ((mask & Right) != 0) Fill(14, 0, 14, 15, new Color32(0, 0, 0, 62));
        if ((mask & Up) != 0) Fill(0, 15, 15, 15, ink);
        if ((mask & Down) != 0) Fill(0, 0, 15, 0, ink);
        if ((mask & Left) != 0) Fill(0, 0, 0, 15, ink);
        if ((mask & Right) != 0) Fill(15, 0, 15, 15, ink);
        // Cantons de dins: el mur seguix pels dos costats però en diagonal hi ha terra
        if ((mask & UpRight) != 0 && (mask & (Up | Right)) == 0) Fill(15, 15, 15, 15, ink);
        if ((mask & DownRight) != 0 && (mask & (Down | Right)) == 0) Fill(15, 0, 15, 0, ink);
        if ((mask & DownLeft) != 0 && (mask & (Down | Left)) == 0) Fill(0, 0, 0, 0, ink);
        if ((mask & UpLeft) != 0 && (mask & (Up | Left)) == 0) Fill(0, 15, 0, 15, ink);
        if (stone)
        {
            if ((mask & Down) != 0) { Fill(0, 1, 15, 4, new Color32(15, 19, 30, 176)); Fill(0, 5, 15, 5, new Color32(184, 203, 221, 163)); }
            if ((mask & Up) != 0) Fill(1, 13, 14, 14, new Color32(183, 206, 222, 119));
            if ((mask & Left) != 0) Fill(1, 6, 1, 13, new Color32(183, 206, 222, 132));
            if ((mask & Right) != 0) Fill(14, 5, 14, 13, new Color32(18, 21, 31, 170));
        }
        return relief[key] = MakeTile(pixels, 16);
    }

    // ---------- Ombra dels objectes ----------
    static readonly Dictionary<(RectInt, int), Tile> contacts = new Dictionary<(RectInt, int), Tile>();

    // Una taca ovalada davall del dibuix (scale: quant s'ha engrandit l'objecte dins de la casella)
    public static Tile Contact(Shape shape, float scale)
    {
        var key = (shape.box, Mathf.RoundToInt(scale * 100f));
        if (contacts.TryGetValue(key, out var tile) && tile != null) return tile;
        const int size = 28, margin = (size - 16) / 2;
        var pixels = new Color32[size * size];
        float width = shape.box.width * scale;
        float cx = margin + 8f + (shape.box.x + shape.box.width * .5f - 8f) * scale + .6f;
        float cy = margin + 8f + (shape.box.y - 8f) * scale + .7f;
        float rx = width * .5f + 1.5f, ry = Mathf.Max(2f, width * .22f);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + .5f - cx) / rx, dy = (y + .5f - cy) / ry, d = dx * dx + dy * dy;
                if (d <= 1f) pixels[y * size + x] = new Color32(6, 4, 14, (byte)(d < .55f ? 118 : 66));
            }
        return contacts[key] = MakeTile(pixels, size);
    }
}
