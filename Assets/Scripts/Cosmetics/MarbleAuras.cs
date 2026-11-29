using System.Collections.Generic;
using UnityEngine;

// Cossos de 16×16 amb la mateixa expressió que Capvespre. Les aures es dibuixen a banda.
internal static class MarbleAuras
{
    internal const string Frost = "Cristall d’Escarcha";
    internal const string Ember = "Brasa Esquerdada";
    internal const string Eclipse = "Eclipsi";
    internal const int FrameCount = 24;
    internal const float CycleSeconds = 2.4f;

    internal static Sprite Frame(Sprite[] frames, float seconds) =>
        frames[Mathf.FloorToInt(Mathf.Repeat(seconds, CycleSeconds) * FrameCount / CycleSeconds) % FrameCount];

    internal static void Register(CosmeticsDatabase db)
    {
        var skins = new List<CosmeticsDatabase.Hat>(db.skins);
        skins.Add(new CosmeticsDatabase.Hat
        {
            name = Frost,
            sprite = Draw(Frost, FrostBody, new uint[] { 0x1E1E24, 0x79DACC, 0xB7F4F1, 0xF5FFFF, 0x357FBE, 0x1C7ACD, 0x84C7EF }),
            auraFrames = Animate(Frost, FrostAura, new uint[] { 0x000000, 0x7DD7FF, 0xECFCFF }, 0)
        });
        skins.Add(new CosmeticsDatabase.Hat
        {
            name = Ember,
            sprite = Draw(Ember, EmberBody, new uint[] { 0x1E1E24, 0x593D48, 0x825968, 0xFAEEE9, 0x45303A, 0xFFD073, 0xF98242, 0x983B36 }),
            auraFrames = Animate(Ember, EmberAura, new uint[] { 0x000000, 0xF46D40, 0xFFD173 }, 1)
        });
        skins.Add(new CosmeticsDatabase.Hat
        {
            name = Eclipse,
            sprite = Draw(Eclipse, EclipseBody, new uint[] { 0x1E1E24, 0x4A3C76, 0x67599D, 0xF3E7FF, 0x342851, 0xF6D8FF, 0x9968DD }),
            auraFrames = Animate(Eclipse, EclipseAura, new uint[] { 0x000000, 0x956CE1, 0xD5AEFB, 0xFDF1CA }, -1)
        });
        db.skins = skins.ToArray();
    }

    static Sprite[] Animate(string name, string[] rows, uint[] palette, int turns)
    {
        var frames = new Sprite[FrameCount];
        for (int i = 0; i < frames.Length; i++)
        {
            float phase = i * 2f * Mathf.PI / frames.Length;
            float angle = turns == 0 ? .24f * Mathf.Sin(phase) : phase * turns;
            float amount = .5f + .5f * Mathf.Cos(phase + (turns == 1 ? .6f : 0f));
            float opacity = turns == 0
                ? Mathf.Lerp(.10f, 1f, amount)
                : .72f * Mathf.SmoothStep(.0f, 1f, Mathf.InverseLerp(.18f, 1f, amount));
            byte alpha = (byte)Mathf.RoundToInt(255f * opacity);
            frames[i] = Draw(name + " aura " + i, rows, palette, angle, alpha);
        }
        return frames;
    }

    static Sprite Draw(string name, string[] rows, uint[] palette, float angle = 0f, byte alpha = 255)
    {
        int side = rows.Length;
        var texture = new Texture2D(side, side, TextureFormat.RGBA32, false)
        {
            name = name,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color32[side * side];
        float center = (side - 1) * .5f;
        float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
        for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
            {
                float dx = x - center, dy = y - center;
                int sx = Mathf.RoundToInt(center + dx * cos - dy * sin);
                int sy = Mathf.RoundToInt(center + dx * sin + dy * cos);
                if (sx < 0 || sy < 0 || sx >= side || sy >= side) continue;
                int index = rows[sy][sx] - 'A';
                if (index < 0) continue;
                uint rgb = palette[index];
                pixels[(side - y - 1) * side + x] = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, alpha);
            }
        texture.SetPixels32(pixels);
        texture.Apply();
        var sprite = Sprite.Create(texture, new Rect(0, 0, side, side), Vector2.one * .5f, 16f, 0, SpriteMeshType.FullRect);
        sprite.name = name;
        return sprite;
    }

    static readonly string[] FrostBody =
    {
        ".....AAAAAA.....",
        "...AABBBBBBAA...",
        "..ACCDBBBBDCCA..",
        ".ABCCBBBBBGCCBA.",
        ".ABBBAABBAAGBBA.",
        "ABBBBAABBAABBBFA",
        "ABBBBAABBAABBFFA",
        "ABBBBBBBBBBBFFFA",
        "ABDBBBBBBBBFFDBA",
        "ABBAAAAAAAAAABBA",
        "ABBAAAAAAAAAABBA",
        ".AEBAAAAAAAABEA.",
        ".AEBBAAAAAABBEA.",
        "..AEEEEEEEEEEA..",
        "...AAEEEEEEAA...",
        ".....AAAAAA.....",
    };

    static readonly string[] FrostAura =
    {
        "........................",
        "........................",
        "........................",
        "..................B.....",
        ".................BCB....",
        "..................B.....",
        "........................",
        ".....................B..",
        "........................",
        "........................",
        "......................B.",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
    };

    static readonly string[] EmberBody =
    {
        ".....AAAAAA.....",
        "...AABBBBBBAA...",
        "..ACCDBBBBDGHA..",
        ".ABCCBBBBBBGHBA.",
        ".ABBBAABBAABFHA.",
        "ABBBBAABBAABFHBA",
        "ABBBBAABBAABBGGA",
        "AGGHBBBBBBBBBBBA",
        "ABDFHBBBBBBBBGHA",
        "ABGAAAAAAAAAAGHA",
        "AGHAAAAAAAAAAGHA",
        ".AEBAAAAAAAABEA.",
        ".AEBBAAAAAAGHEA.",
        "..AEEEEEEEGHEA..",
        "...AAEEEEFHAA...",
        ".....AAAAAA.....",
    };

    static readonly string[] EmberAura =
    {
        "........................",
        "........................",
        "........................",
        ".................B......",
        ".................BC.....",
        "........................",
        "....................B...",
        "........................",
        "........................",
        ".....................B..",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
    };

    static readonly string[] EclipseBody =
    {
        ".....AAAAAA.....",
        "...AABBBBBBAA...",
        "..ACCDBBBBDCCA..",
        ".ABCCBBBBBBCCBA.",
        ".ABBBAABBAABBBA.",
        "ABBBBAABBAABGFFA",
        "ABBBBAABBAABGFFA",
        "ABBBBBBBBBBBGFFA",
        "ABDBBBBBBBBBGFFA",
        "ABBAAAAAAAAAAFFA",
        "ABBAAAAAAAAAAFFA",
        ".AEBAAAAAAAAGFA.",
        ".AEBBAAAAAAGGFA.",
        "..AEEEEEEGGGGA..",
        "...AAEEEEGGAA...",
        ".....AAAAAA.....",
    };

    static readonly string[] EclipseAura =
    {
        "........................",
        "........................",
        "..................C.....",
        ".................BDB....",
        "..................C.....",
        "........................",
        "........................",
        ".....................B..",
        "........................",
        "........................",
        ".....................B..",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
    };
}

