using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// v1.7: minimapa dels modes PvP, dalt a l'esquerra. Dibuix del mapa, tu, els companys, les banderes i la zona.
// Els rivals no hi eixen mai: si no, els matolls no servirien per a amagar-se.
public class PvpMiniMap : MonoBehaviour
{
    public const float MaxWidth = 270f, MaxHeight = 230f, Margin = 16f, Border = 4f;

    PvpMatch match;
    RectTransform area;
    RawImage zone;
    Texture2D zoneTexture;
    Color32[] zonePixels;
    float nextZone;
    Vector2 origin, cell;   // centre de la casella (0,0) i mida d'una casella al món
    Vector2Int cells;
    readonly Dictionary<int, Image> dots = new Dictionary<int, Image>();
    readonly Image[] flags = new Image[2];
    Image self, selfRing;
    static Sprite disc, flagIcon;

    // Distància des de dalt de la pantalla fins davall del minimapa (en la referència del HUD)
    public float Bottom { get; private set; }
    public int AllyDots { get; private set; }

    public static PvpMiniMap Create(Transform canvas, PvpMatch match)
    {
        var map = PvpArena.Current;
        if (map == null) return null;
        float scale = Mathf.Min(MaxWidth / map.Width, MaxHeight / map.Height);
        var size = new Vector2(map.Width * scale, map.Height * scale);
        var frame = UIKit.Box(canvas, Vector2.zero, size + Vector2.one * Border * 2f, new Color(.03f, .05f, .08f, .92f), "Minimapa");
        frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0f, 1f);
        frame.anchoredPosition = new Vector2(Margin, -Margin);
        frame.GetComponent<Image>().raycastTarget = false;
        var view = frame.gameObject.AddComponent<PvpMiniMap>();
        view.match = match;
        view.Bottom = Margin + size.y + Border * 2f;
        view.Build(map, size);
        return view;
    }

    void Build(PvpMaps.Definition map, Vector2 size)
    {
        cells = new Vector2Int(map.Width, map.Height);
        area = Picture("Dibuix", transform, PvpMaps.Preview(map), size).rectTransform;
        if (match.Mode == RoomMode.BattleRoyale)
        {
            zoneTexture = new Texture2D(map.Width, map.Height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            zonePixels = new Color32[map.Width * map.Height];
            zone = Picture("Zona", area, zoneTexture, size);
        }
        if (match.Mode == RoomMode.Flag)
            for (int t = 0; t < 2; t++)
            {
                flags[t] = Dot("Bandera", FlagIcon(), PvpMatch.TeamColors[t], 17f);
                flags[t].gameObject.AddComponent<Outline>().effectColor = new Color(.03f, .02f, .06f, .95f);
            }
        selfRing = Dot("Jo (vora)", Disc(), new Color(.03f, .02f, .06f, 1f), 14f);
        self = Dot("Jo", Disc(), Color.white, 10f);
    }

    static RawImage Picture(string name, Transform parent, Texture texture, Vector2 size)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        image.transform.SetParent(parent, false);
        image.texture = texture; image.raycastTarget = false;
        image.rectTransform.sizeDelta = size;
        return image;
    }

    Image Dot(string name, Sprite sprite, Color color, float size)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(area, false);
        image.sprite = sprite; image.color = color; image.raycastTarget = false;
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = Vector2.zero;
        image.rectTransform.sizeDelta = Vector2.one * size;
        return image;
    }

    // De coordenades del món a punt del minimapa (origen baix a l'esquerra)
    Vector2 OnMap(Vector2 world)
    {
        float u = ((world.x - origin.x) / cell.x + .5f) / cells.x, v = ((world.y - origin.y) / cell.y + .5f) / cells.y;
        return new Vector2(Mathf.Clamp01(u) * area.sizeDelta.x, Mathf.Clamp01(v) * area.sizeDelta.y);
    }

    void LateUpdate()
    {
        if (match == null || DungeonGenerator.Instance == null) return;
        origin = PvpMatch.World(Vector2Int.zero);
        cell = PvpMatch.World(Vector2Int.one) - origin;
        var me = match.Local;
        bool alive = me != null && me.alive && match.TryPosition(me.id, out var mine);
        self.enabled = selfRing.enabled = alive;
        if (alive)
        {
            match.TryPosition(me.id, out var here);
            self.rectTransform.anchoredPosition = selfRing.rectTransform.anchoredPosition = OnMap(here);
            self.color = match.Mode == RoomMode.BattleRoyale ? Color.white : Color.Lerp(PvpMatch.TeamColors[me.team], Color.white, .65f);
        }

        // Companys (al battle royale no n'hi ha)
        int allies = 0;
        foreach (var dot in dots.Values) dot.enabled = false;
        if (me != null && match.Mode != RoomMode.BattleRoyale)
            foreach (var other in match.Fighters.Values)
            {
                if (other.id == me.id || other.team != me.team || !other.alive || !match.TryPosition(other.id, out var at)) continue;
                if (!dots.TryGetValue(other.id, out var dot))
                {
                    dots[other.id] = dot = Dot("Company", Disc(), PvpMatch.TeamColors[me.team], 10f);
                    dot.gameObject.AddComponent<Outline>().effectColor = new Color(.03f, .02f, .06f, 1f);
                }
                dot.enabled = true; allies++;
                dot.rectTransform.anchoredPosition = OnMap(at);
            }
        AllyDots = allies;

        for (int t = 0; t < 2; t++)
            if (flags[t] != null) flags[t].rectTransform.anchoredPosition = OnMap(match.FlagPosition(t)) + new Vector2(3f, 5f);
        selfRing.transform.SetAsLastSibling(); self.transform.SetAsLastSibling();

        if (zone != null && Time.unscaledTime >= nextZone) { nextZone = Time.unscaledTime + .15f; PaintZone(); }
    }

    void PaintZone()
    {
        bool hasNext = match.NextZone(out var nextCentre, out float nextRadius) && match.State == PvpMatch.Phase.Playing;
        for (int y = 0; y < cells.y; y++)
            for (int x = 0; x < cells.x; x++)
            {
                Vector2 at = origin + new Vector2(x * cell.x, y * cell.y);
                float d = Vector2.Distance(at, match.ZoneCentre) - match.ZoneRadius;
                zonePixels[y * cells.x + x] = d > .8f ? new Color32(70, 200, 40, 150) : d > -.6f ? new Color32(235, 255, 170, 255) : new Color32(0, 0, 0, 0);
                // v1.7.1: cercle blanc de la zona següent
                if (hasNext && Mathf.Abs(Vector2.Distance(at, nextCentre) - nextRadius) < .7f) zonePixels[y * cells.x + x] = new Color32(255, 255, 255, 235);
            }
        zoneTexture.SetPixels32(zonePixels);
        zoneTexture.Apply(false);
    }

    void OnDestroy() { if (zoneTexture != null) Destroy(zoneTexture); }

    static Sprite Disc()
    {
        if (disc != null) return disc;
        const int size = 16;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(7.5f - Vector2.Distance(new Vector2(x + .5f, y + .5f), Vector2.one * 8f))));
        texture.Apply();
        return disc = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, size);
    }

    static Sprite FlagIcon()
    {
        if (flagIcon != null) return flagIcon;
        string[] rows = { "##......", "#######.", "########", "#######.", "##......", "##......", "##......", "##......" };
        var texture = new Texture2D(8, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++) texture.SetPixel(x, 7 - y, rows[y][x] == '#' ? Color.white : Color.clear);
        texture.Apply();
        return flagIcon = Sprite.Create(texture, new Rect(0, 0, 8, 8), Vector2.one * .5f, 8f);
    }
}
