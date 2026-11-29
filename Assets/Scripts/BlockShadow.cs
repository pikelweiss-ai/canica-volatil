using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class BlockShadow : MonoBehaviour
{
    public Tilemap wallsTilemap;
    public Tilemap groundTilemap;
    public Tilemap shadowTilemap;
    public RuleTile shadowTile;
    static Tile edgeShadow;
    readonly Dictionary<Matrix4x4, Tile> customEdges = new();

    static Tile EdgeShadow()
    {
        if (edgeShadow != null) return edgeShadow;
        const int size = 16;
        byte[] alpha = { 11, 24, 44, 70, 100, 130 };
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        for (int row = 0; row < alpha.Length; row++)
            for (int x = 0; x < size; x++)
                pixels[(size - alpha.Length + row) * size + x] = new Color32(0, 0, 0, alpha[row]);
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        edgeShadow = ScriptableObject.CreateInstance<Tile>();
        edgeShadow.sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, size,
            0, SpriteMeshType.FullRect);
        edgeShadow.colliderType = Tile.ColliderType.None;
        return edgeShadow;
    }

    void Start() => Rebuild();

    // v1.7: portes, parets trencades i decorats canvien les parets després del primer dibuix
    bool dirty;
    void OnEnable() => Tilemap.tilemapTileChanged += WallsChanged;
    void OnDisable() => Tilemap.tilemapTileChanged -= WallsChanged;
    void WallsChanged(Tilemap map, Tilemap.SyncTile[] tiles) { if (map == wallsTilemap) dirty = true; }
    void LateUpdate()
    {
        if (!dirty) return;
        dirty = false;
        Rebuild();
    }

    void OnDestroy()
    {
        foreach (var tile in customEdges.Values) Destroy(tile);
    }

    // En el mateix ordre que els bits de WallLook: dalt, dreta, baix, esquerra i les quatre diagonals
    static readonly Vector3Int[] Sides =
    {
        new Vector3Int(0, 1, 0), new Vector3Int(1, 0, 0), new Vector3Int(0, -1, 0), new Vector3Int(-1, 0, 0),
        new Vector3Int(1, 1, 0), new Vector3Int(1, -1, 0), new Vector3Int(-1, -1, 0), new Vector3Int(-1, 1, 0)
    };

    bool StoneWall(Vector3Int cell)
    {
        var tile = wallsTilemap.GetTile(cell);
        return tile != null && tile.name.StartsWith("Mapa prova Natura/Roca_cova_", System.StringComparison.Ordinal);
    }

    // v1.7: una ombra necessita on caure. Fora del mapa (núvols o fosc) no n'hi ha d'haver.
    public bool HasFloor(Vector3Int cell)
    {
        var gen = DungeonGenerator.Instance;
        var ground = gen != null && gen.ground != null ? gen.ground : groundTilemap;
        if (ground == null) return true; // escena sense capa de terra: es deixa com estava
        return ground.HasTile(cell) || (gen != null && gen.liquid != null && gen.liquid.HasTile(cell));
    }

    bool FullWall(Vector3Int cell) => wallsTilemap.HasTile(cell) &&
        (StoneWall(cell) || WallLook.Measure(wallsTilemap.GetSprite(cell)).IsWall);

    public void Rebuild()
    {
        if (wallsTilemap == null || shadowTilemap == null) return;
        shadowTilemap.ClearAllTiles();
        var edge = EdgeShadow();
        // v1.7 (causa de l'ombra absent): el Tilemap d'ombres de l'escena té l'àncora 1/4 de casella més amunt
        // (0,75 en lloc de 0,5). La part fosca queia damunt la paret i davall quasi no es veia. Ho compensem.
        float lift = (0.5f - shadowTilemap.tileAnchor.y) * shadowTilemap.layoutGrid.cellSize.y;
        edge.transform = Matrix4x4.Translate(new Vector3(0f, lift, 0f));
        edge.flags = TileFlags.LockAll;
        var gen = DungeonGenerator.Instance;
        bool customMap = gen != null && gen.IsCustomMap && shadowTile != null;
        // v1.7: als mapes de blocs, els murs es veuen alçats i els objectes tenen l'ombra de la seua forma
        Tilemap relief = null, contact = null;
        if (customMap)
        {
            gen.WallLayers(wallsTilemap, out relief, out contact);
            relief.ClearAllTiles(); contact.ClearAllTiles();
        }
        foreach (Vector3Int pos in wallsTilemap.cellBounds.allPositionsWithin)
        {
            if (!wallsTilemap.HasTile(pos)) continue;
            if (customMap)
            {
                var shape = WallLook.Measure(wallsTilemap.GetSprite(pos));
                bool stone = StoneWall(pos);
                if (!shape.IsWall && !stone)
                {
                    contact.SetTile(pos, WallLook.Contact(shape, Mathf.Abs(wallsTilemap.GetTransformMatrix(pos).lossyScale.x)));
                    continue;
                }
                int mask = 0;
                for (int side = 0; side < Sides.Length; side++) if (!FullWall(pos + Sides[side])) mask |= 1 << side;
                if (mask != 0) relief.SetTile(pos, WallLook.Relief(mask, stone));
            }
            Vector3Int below = pos + new Vector3Int(0, -1, 0);
            if (wallsTilemap.HasTile(below) || !HasFloor(below)) continue;

            if (!customMap)
            {
                shadowTilemap.SetTile(below, edge);
                continue;
            }

            var orientation = wallsTilemap.GetTransformMatrix(pos);
            if (!customEdges.TryGetValue(orientation, out var customEdge))
            {
                customEdge = ScriptableObject.CreateInstance<Tile>();
                customEdge.sprite = shadowTile.m_DefaultSprite;
                customEdge.transform = orientation;
                customEdge.colliderType = Tile.ColliderType.None;
                customEdges.Add(orientation, customEdge);
            }
            shadowTilemap.SetTile(below, customEdge);
        }
    }
}
