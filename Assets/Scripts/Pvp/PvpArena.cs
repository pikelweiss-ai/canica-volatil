using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// v1.7: els mapes PvP. Els dibuixos són a PvpMaps.g.cs; ací es convertixen en un mapa que es pinta amb el
// mateix sistema que els del Creador. Tots els PCs tenen els mateixos: només cal saber QUIN s'ha triat.
public static partial class PvpMaps
{
    static readonly Dictionary<string, Texture2D> previewCache = new();

    internal static Texture2D Preview(Definition map)
    {
        if (previewCache.TryGetValue(map.thumbnail, out var texture)) return texture;
        texture = Resources.Load<Texture2D>("PvpMaps/" + map.thumbnail);
#if !UNITY_ANDROID
        if (texture == null || map.thumbnail == "mapa25")
        {
            var path = System.IO.Path.Combine(Application.streamingAssetsPath, "PvpMaps", map.thumbnail + ".png");
            if (System.IO.File.Exists(path))
            {
                var candidate = new Texture2D(2, 2) { filterMode = FilterMode.Point };
                if (candidate.LoadImage(System.IO.File.ReadAllBytes(path), true)) texture = candidate;
                else Object.Destroy(candidate);
            }
        }
#endif
        previewCache[map.thumbnail] = texture;
        return texture;
    }

    public class Definition
    {
        public string name, info, thumbnail;
        public RoomMode mode;
        public string[] ground, objects;                     // fila 0 = baix
        public Vector2Int[] nexus, flags, spawnsBlue, spawnsRed; // [0] blau · [1] roig
        public Vector3Int[] items;                           // x, y, tipus: 0 cura · 1 velocitat · 2 mal · 3 escut
        public MapChest[] chests;
        public Vector2Int[] merchants = System.Array.Empty<Vector2Int>();
        public int Width => ground[0].Length;
        public int Height => ground.Length;
    }

    // Els mapes d'un mode, en el mateix ordre a tots els PCs
    public static List<Definition> For(RoomMode mode) => All.Where(m => m.mode == mode).ToList();

    public static MapData ToMapData(Definition def)
    {
        var ground = new List<MapCell>();
        var objects = new List<MapCell>();
        for (int y = 0; y < def.Height; y++)
            for (int x = 0; x < def.Width; x++)
            {
                int g = Alphabet.IndexOf(def.ground[y][x]);
                if (g >= 0)
                {
                    var cell = new MapCell { x = x, y = y, blockId = Blocks[g] };
                    if (cell.blockId == "Terres/Neu_pisada")
                    {   // v1.7.1: les petjades de neu giren i es giren com un mirall perquè no semblen un patró repetit (sempre igual a tots els PCs)
                        int h = (x * 73856093) ^ (y * 19349663);
                        cell.rot = (h >> 3) & 3; cell.flip = ((h >> 5) & 1) == 1;
                    }
                    ground.Add(cell);
                }
                int o = Alphabet.IndexOf(def.objects[y][x]);
                if (o >= 0) objects.Add(new MapCell { x = x, y = y, blockId = Blocks[o] });
            }
        return new MapData
        {
            name = def.name, width = def.Width, height = def.Height,
            layers = new MapLayers { ground = ground.ToArray(), objects = objects.ToArray() },
            chests = def.chests,
            spawns = new[] { new MapSpawn { x = def.spawnsBlue[0].x, y = def.spawnsBlue[0].y, kind = "player" } }
                .Concat(def.merchants.Select(m => new MapSpawn { x = m.x, y = m.y, kind = "merchant", id = "Mercader" })).ToArray()
        };
    }
}

public static class PvpArena
{
    // El mapa que s'està jugant (es fixa en carregar la partida, abans de pintar-lo)
    public static PvpMaps.Definition Current { get; private set; }

    public static string MapName(RoomMode mode, int choice)
    {
        var list = PvpMaps.For(mode);
        return choice <= 0 || choice > list.Count ? "A l'atzar" : list[choice - 1].name;
    }

    public static int MapCount(RoomMode mode) => PvpMaps.For(mode).Count;

    // null si és «a l'atzar»
    public static PvpMaps.Definition Info(RoomMode mode, int choice)
    {
        var list = PvpMaps.For(mode);
        return choice <= 0 || choice > list.Count ? null : list[choice - 1];
    }

    // choice: 0 = a l'atzar (segons la llavor) · 1..N = un mapa concret. Torna el número (1..N) que toca.
    public static int Resolve(RoomMode mode, int choice, int seed)
    {
        int count = MapCount(mode);
        return choice >= 1 && choice <= count ? choice : (int)((uint)(seed * 2654435761u) % (uint)count) + 1;
    }

    public static MapData Build(RoomMode mode, int mapNumber)
    {
        var list = PvpMaps.For(mode);
        Current = list[Mathf.Clamp(mapNumber - 1, 0, list.Count - 1)];
        var data = PvpMaps.ToMapData(Current);
        GreenSomeCommonChests(data);
        // v1.7.1 (a petició de Ferran): torna la distribució de la 1.7 al battle royale: UNA llegendària al centre i la resta de cofres d'altres qualitats.
        // Els mapes de la 1.7 ja la porten així; els nous que en tenien quatre (Fortalesa dels Anells) en deixen només la més pròxima al centre.
        if (mode == RoomMode.BattleRoyale && PvpMaps.IsNew171(Current)) OneCenterLegendary(data);
        return data;
    }

    // v1.7.1: uns 2 de cada 5 cofres comuns (els grisos) són VERDS, els de l'arma verda. El càlcul només depén de la posició
    // (i és simètric respecte a l'eix vertical), així que els dos equips tenen el mateix i és igual a tots els PCs.
    public static bool IsGreenChest(int x, int y, int width) => (Mathf.Min(x, width - 1 - x) * 7 + y * 13) % 5 < 2;
    static void GreenSomeCommonChests(MapData data)
    {
        if (data.chests == null) return;
        for (int i = 0; i < data.chests.Length; i++)
            if (data.chests[i].rarity == "Comu" && IsGreenChest(data.chests[i].x, data.chests[i].y, data.width)) data.chests[i].rarity = "PocComu";
    }

    // Una sola llegendària: la que ja és al mig; si n'hi ha més d'una, el cofre més al mig se la queda i les altres baixen a èpic (càlcul fix, igual a tots els PCs).
    static void OneCenterLegendary(MapData data)
    {
        if (data.chests == null || data.chests.Length == 0) return;
        float cx = data.width / 2f, cy = data.height / 2f;
        float Distance(MapChest c) => Vector2.Distance(new Vector2(c.x, c.y), new Vector2(cx, cy));
        int legendaries = 0, centerMost = 0;
        for (int i = 0; i < data.chests.Length; i++)
        {
            if (data.chests[i].rarity == "Llegendari") legendaries++;
            if (Distance(data.chests[i]) < Distance(data.chests[centerMost])) centerMost = i;
        }
        if (legendaries == 1) return;
        for (int i = 0; i < data.chests.Length; i++)
            if (data.chests[i].rarity == "Llegendari") data.chests[i].rarity = "Epic";
        data.chests[centerMost].rarity = "Llegendari";
    }
    public static Vector2Int Size => new Vector2Int(Current.Width, Current.Height);

    // slot: ordre del jugador dins del seu equip (o entre tots al battle royale)
    public static Vector2Int SpawnCell(RoomMode mode, int team, int slot)
    {
        var points = mode != RoomMode.BattleRoyale && team == 1 ? Current.spawnsRed : Current.spawnsBlue;
        return points[slot % points.Length];
    }

    public static Vector2Int NexusCell(int team) => Current.nexus[team];
    public static Vector2Int FlagCell(int team) => Current.flags[team];
}
