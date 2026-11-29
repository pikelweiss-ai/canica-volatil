using System.Collections.Generic;
using UnityEngine;

// v1.7: la skin secreta «Seme Inxo», animada. Els dibuixos ixen del vídeo de Ferran amb
// Tools/V170/seme-inxo/pixel.js (llenç de 128 píxels, personatge de 96, peus sempre al mateix punt).
public static class SemeInxoSkin
{
    public const string Name = "Seme Inxo";
    public const float Height = 1.4f;                 // alçada en caselles (la canica en fa 1)
    const float PixelsPerUnit = 96f / Height;
    // Els peus (a 16 píxels de baix) cauen on la canica té la part de baix, mitja casella davall del centre
    const float PivotY = (16f + .5f * PixelsPerUnit) / 128f;

    // El cap en cada dibuix, en píxels del llenç des de dalt a l'esquerra: punt de dalt del front i inclinació.
    // Trets de la posició dels ulls; els dibuixos amb els ulls tancats, a mà.
    const float HeadPixels = 33f; // amplada del cap: la «canica» sobre la qual es posen els barrets
    static readonly (string file, float x, float y, float angle)[] HeadAt =
    {
        ("quiet", 55.8f, 18.7f, 9.9f), ("parpelleig", 55.8f, 18.7f, 9.9f), ("ajupit", 78.9f, 41.7f, -15f),
        ("camina0", 73f, 34.6f, 12.6f), ("camina1", 72.6f, 30.8f, 13.6f), ("camina2", 71.2f, 23.1f, 12.3f), ("camina3", 72.9f, 21.8f, 9.7f),
        ("camina4", 72.2f, 25.7f, 12.8f), ("camina5", 71.1f, 26.9f, 12.1f), ("camina6", 64f, 26f, 12.3f), ("camina7", 69.7f, 22.2f, 9.9f),
        ("gir0", 94.4f, 30.9f, -32.8f), ("gir1", 106.3f, 73f, -106.1f), ("gir2", 59.7f, 93.8f, -177.5f), ("gir3", 19.1f, 65f, 112.2f), ("gir4", 40.2f, 26.2f, 40.1f),
        ("like0", 76f, 47f, -15f), ("like1", 77f, 51.5f, -15f), ("like2", 76.5f, 51f, -15f), ("like3", 68.1f, 24.4f, -3.6f), ("like4", 55.8f, 15.7f, 10.4f), ("like5", 55.8f, 15.7f, 10.4f),
    };

    // Del punt del front al centre del cap, en les unitats del dibuix (amb el pivot com a 0,0)
    static Vector3 HeadCentre(float x, float y, float angle)
    {
        float a = angle * Mathf.Deg2Rad;
        float cx = x + Mathf.Sin(a) * HeadPixels * .5f, cy = y + Mathf.Cos(a) * HeadPixels * .5f;
        return new Vector3((cx - 64f) / PixelsPerUnit, (128f - cy - PivotY * 128f) / PixelsPerUnit, angle);
    }

    public static void Register(CosmeticsDatabase db)
    {
        var frames = Load();
        if (frames == null) return;
        var skins = new List<CosmeticsDatabase.Hat>(db.skins) { new CosmeticsDatabase.Hat { name = Name, sprite = frames.idle, animation = frames } };
        db.skins = skins.ToArray();
    }

    static SkinFrames Load()
    {
        bool complete = true;
        var loaded = new Dictionary<string, Sprite>();
        Sprite One(string file)
        {
            var texture = Resources.Load<Texture2D>("Pixel/Skins/SemeInxo/" + file);
            if (texture == null) { complete = false; Debug.LogWarning("[Skins] Falta el dibuix de Seme Inxo: " + file); return null; }
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, PivotY), PixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = file == "quiet" ? "SemeInxo" : "SemeInxo " + file; // «SemeInxo» és la clau per a saber si la tens
            return loaded[file] = sprite;
        }
        Sprite[] Many(string prefix, int count)
        {
            var list = new Sprite[count];
            for (int i = 0; i < count; i++) list[i] = One(prefix + i);
            return list;
        }
        var frames = new SkinFrames
        {
            idle = One("quiet"), blink = One("parpelleig"), crouch = One("ajupit"),
            walk = Many("camina", 8), spin = Many("gir", 5), like = Many("like", 6)
        };
        if (!complete) return null;
        frames.headSize = HeadPixels / PixelsPerUnit;
        foreach (var head in HeadAt) if (loaded.TryGetValue(head.file, out var sprite)) frames.heads[sprite] = HeadCentre(head.x, head.y, head.angle);
        return frames;
    }
}
