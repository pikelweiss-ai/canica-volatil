using System.Linq;
using System.Collections.Generic;
using UnityEngine;

public static class MapAutoTile160
{
    const string SupermarketWall = "Moderns/Paret_supermercat";
    static readonly Dictionary<int, Sprite> supermarketWalls = new();
    static readonly Dictionary<Sprite, Sprite> blockSizes = new();

    public static Sprite FitBlock(Sprite sprite)
    {
        float size = Mathf.Max(sprite.rect.width, sprite.rect.height);
        if (size <= 16f || Mathf.Approximately(sprite.pixelsPerUnit, size)) return sprite;
        if (blockSizes.TryGetValue(sprite, out var fitted)) return fitted;
        fitted = Sprite.Create(sprite.texture, sprite.rect, sprite.pivot / sprite.rect.size,
            size, 0, SpriteMeshType.FullRect);
        return blockSizes[sprite] = fitted;
    }

    // La sanefa continua pel centre del costat que compartixen els dos blocs.
    static Sprite SupermarketJoint(int mask)
    {
        if (supermarketWalls.TryGetValue(mask, out var sprite)) return sprite;
        var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[256];
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                int dx = Mathf.Max(7 - x, x - 8), dy = Mathf.Max(7 - y, y - 8);
                int distance = Mathf.Max(dx, dy);
                if ((mask & (y >= 8 ? 1 : 4)) != 0) distance = Mathf.Min(distance, dx);
                if ((mask & (x >= 8 ? 2 : 8)) != 0) distance = Mathf.Min(distance, dy);
                pixels[y * 16 + x] = distance == 0 ? new Color32(96, 161, 93, 255)
                    : distance == 1 ? new Color32(44, 111, 66, 255)
                    : distance == 2 ? new Color32(181, 195, 147, 255)
                    : (x * 11 + y * 7) % 19 == 0 ? new Color32(217, 207, 177, 255)
                    : new Color32(236, 226, 200, 255);
            }
        texture.SetPixels32(pixels);
        texture.Apply();
        sprite = Sprite.Create(texture, new Rect(0, 0, 16, 16), Vector2.one * .5f, 16f, 0, SpriteMeshType.FullRect);
        sprite.name = "Paret supermercat · junta " + mask;
        return supermarketWalls[mask] = sprite;
    }
    public sealed class CellIndex
    {
        readonly Dictionary<Vector2Int, MapCell> firstCell = new Dictionary<Vector2Int, MapCell>();
        readonly Dictionary<string, HashSet<Vector2Int>> styles = new Dictionary<string, HashSet<Vector2Int>>();

        internal void Add(MapCell cell)
        {
            var position = new Vector2Int(cell.x, cell.y);
            if (!firstCell.ContainsKey(position)) firstCell.Add(position, cell);
            string prefix = StylePrefix(cell.blockId);
            if (prefix == null) return;
            if (!styles.TryGetValue(prefix, out var positions)) styles[prefix] = positions = new HashSet<Vector2Int>();
            positions.Add(position);
        }

        public bool TryGetValue(Vector2Int position, out MapCell cell) => firstCell.TryGetValue(position, out cell);
        internal bool HasStyle(Vector2Int position, string prefix) =>
            styles.TryGetValue(prefix, out var positions) && positions.Contains(position);
    }

    public static bool IsPath(string id) => id != null && id.StartsWith("Natura/Gespa_cami_");
    public static MapCell Resolve(MapCell cell, MapCell[] cells)
    {
        return Resolve(cell, Index(cells));
    }

    public static CellIndex Index(MapCell[] cells)
    {
        var index = new CellIndex();
        if (cells != null)
            foreach (var cell in cells) index.Add(cell);
        return index;
    }

    public static MapCell Resolve(MapCell cell, CellIndex cells)
    {
        string prefix = StylePrefix(cell.blockId);
        if (prefix == null || cells == null) return cell;
        if (prefix == SupermarketWall || prefix == "Natura/Roca_cova_" || prefix == "Natura/Aigua_")
        {
            int mask = (Has(cells, cell.x, cell.y + 1, prefix) ? 1 : 0) |
                (Has(cells, cell.x + 1, cell.y, prefix) ? 2 : 0) |
                (Has(cells, cell.x, cell.y - 1, prefix) ? 4 : 0) |
                (Has(cells, cell.x - 1, cell.y, prefix) ? 8 : 0);
            if (prefix == SupermarketWall)
            {
                cell.resolvedSprite = SupermarketJoint(mask);
                cell.rot = 0;
                cell.flip = false;
                return cell;
            }
            var block = BlockCatalog.Instance.blocks.FirstOrDefault(b => b != null && b.id == cell.blockId);
            if (block != null && block.autoTileSprites != null && block.autoTileSprites.Length == 16)
                cell.resolvedSprite = block.autoTileSprites[mask];
            return cell;
        }
        if (prefix == "Bany/Catifa_bany_") return ResolveCarpet(cell, cells, prefix);
        bool path = IsPath(cell.blockId);
        bool U = Has(cells, cell.x, cell.y + 1, prefix), R = Has(cells, cell.x + 1, cell.y, prefix), D = Has(cells, cell.x, cell.y - 1, prefix), L = Has(cells, cell.x - 1, cell.y, prefix);
        int count = (U?1:0)+(R?1:0)+(D?1:0)+(L?1:0);
        if (count == 0) return cell;
        if (prefix == "Port/Barana_")
        {
            bool corner = count == 2 && !(U && D || L && R);
            string railingPart = corner ? "canto_" + (U && R ? "NE" : U && L ? "NO" : D && R ? "SE" : "SO") :
                U || D ? "V" : "H";
            var railing = BlockCatalog.Instance.blocks.FirstOrDefault(b => b.id == prefix + railingPart);
            if (railing != null) { cell.blockId = railing.id; cell.rot = 0; }
            return cell;
        }
        string part; int rot = 0;
        if (count == 2)
        {
            if (U && D || L && R)
            {
                if (path) { part = "recte"; rot = U && D ? 0 : 1; }
                else part = "recte_" + (U && D ? "V" : "H");
            }
            else if (path) { part = "canto"; rot = U && R ? 0 : R && D ? 1 : D && L ? 2 : 3; }
            else part = "canto_" + (U && R ? "NE" : U && L ? "NO" : D && R ? "SE" : "SO");
        }
        else if (count == 1)
        {
            if (path) { part = "final"; rot = U ? 0 : R ? 1 : D ? 2 : 3; }
            else part = "recte_" + (L || R ? "H" : "V");
        }
        else if (count == 3) { part = "T"; rot = !D ? 0 : !L ? 1 : !U ? 2 : 3; }
        else { part = "creu"; rot = 0; }
        string id = prefix + part;
        var resolved = BlockCatalog.Instance.blocks.FirstOrDefault(b => b.id == id);
        if (resolved != null) { cell.blockId = id; cell.rot = rot; }
        return cell;
    }

    static MapCell ResolveCarpet(MapCell cell, CellIndex cells, string prefix)
    {
        var component = new System.Collections.Generic.HashSet<Vector2Int>();
        var queue = new System.Collections.Generic.Queue<Vector2Int>();
        var start = new Vector2Int(cell.x, cell.y);
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            var p = queue.Dequeue();
            if (!component.Add(p)) continue;
            if (!cells.HasStyle(p, prefix))
            { component.Remove(p); continue; }
            queue.Enqueue(p + Vector2Int.up); queue.Enqueue(p + Vector2Int.down);
            queue.Enqueue(p + Vector2Int.left); queue.Enqueue(p + Vector2Int.right);
        }
        if (component.Count <= 1) return cell;
        int minX = component.Min(p => p.x), maxX = component.Max(p => p.x);
        int minY = component.Min(p => p.y), maxY = component.Max(p => p.y);
        string part = cell.x == minX && cell.y == maxY ? "NO" :
            cell.x == maxX && cell.y == maxY ? "NE" :
            cell.x == minX && cell.y == minY ? "SO" :
            cell.x == maxX && cell.y == minY ? "SE" : "centre";
        string id = prefix + part;
        if (BlockCatalog.Instance.blocks.Any(b => b.id == id)) cell.blockId = id;
        return cell;
    }

    static string StylePrefix(string id)
    {
        if (id == null) return null;
        if (id == SupermarketWall) return SupermarketWall;
        if (id.StartsWith("Natura/Roca_cova_")) return "Natura/Roca_cova_";
        if (id.StartsWith("Natura/Aigua_")) return "Natura/Aigua_";
        if (id.StartsWith("Natura/Gespa_cami_")) return "Natura/Gespa_cami_";
        if (id.StartsWith("Oficina/Panell_") && id != "Oficina/Panell_tela") return "Oficina/Panell_";
        if (id.StartsWith("Laboratori/Tuberia_verda_")) return "Laboratori/Tuberia_verda_";
        if (id.StartsWith("Laboratori/Tuberia_")) return "Laboratori/Tuberia_";
        if (id.StartsWith("Port/Barana_")) return "Port/Barana_";
        if (id.StartsWith("Bany/Catifa_bany_")) return "Bany/Catifa_bany_";
        return null;
    }
    static bool Has(CellIndex cells, int x, int y, string prefix) => cells.HasStyle(new Vector2Int(x, y), prefix);
    public static Rect RotateHitbox(Rect rect, int rotation)
    {
        rotation = ((rotation % 4) + 4) % 4;
        if (rotation % 2 == 0) return rect;
        return new Rect(rect.yMin, -rect.xMax, rect.height, rect.width);
    }

    public static Rect TransformHitbox(Rect rect, int rotation, bool flip)
    {
        if (flip) rect = new Rect(-rect.xMax, rect.yMin, rect.width, rect.height);
        return RotateHitbox(rect, rotation);
    }
}
