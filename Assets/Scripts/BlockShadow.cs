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

    void OnDestroy()
    {
        foreach (var tile in customEdges.Values) Destroy(tile);
    }

    public void Rebuild()
    {
        if (wallsTilemap == null || shadowTilemap == null) return;
        shadowTilemap.ClearAllTiles();
        var edge = EdgeShadow();
        bool customMap = DungeonGenerator.Instance != null && DungeonGenerator.Instance.IsCustomMap && shadowTile != null;
        foreach (Vector3Int pos in wallsTilemap.cellBounds.allPositionsWithin)
        {
            if (!wallsTilemap.HasTile(pos)) continue;
            Vector3Int below = pos + new Vector3Int(0, -1, 0);
            if (wallsTilemap.HasTile(below)) continue;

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
