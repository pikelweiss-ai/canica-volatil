using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// v1.7: capes pròpies per als mapes pintats amb blocs (PvP i Creador).
//  · «Adorns»: flors i coses que es trepitgen, damunt del terra (abans el SUBSTITUÏEN i quedava el buit).
//  · «Matolls»: a PvP tapen els jugadors i els amaguen.
public partial class DungeonGenerator
{
    Tilemap decorMap, bushMap, reliefMap, contactMap;
    RuleTile originalWater;
    // L'aigua dels mapes: els dibuixos originals del joc (amb el seu contorn negre, que unix les caselles soles)
    RuleTile OriginalWater()
    {
        if (originalWater != null) return originalWater;
        var source = Resources.Load<RuleTile>("AiguaOriginal");
        if (source == null) return null;
        originalWater = Instantiate(source);
        originalWater.name = "Aigua original";
        return originalWater;
    }
    public bool IsOriginalWater(TileBase tile) => originalWater != null && tile == originalWater;

    // Davall de cada casella d'aigua va el terra que té al costat: els dibuixos tenen els cantons transparents
    // i, sense res davall, es veia el cel. L'aigua de mig llac (sense terra a prop) porta aigua llisa davall.
    readonly List<Vector3Int> waterCells = new List<Vector3Int>();
    Tile deepWater;

    void FloorUnderWater()
    {
        if (waterCells.Count == 0) return;
        var wet = new HashSet<Vector3Int>(waterCells);
        var choices = new List<(Vector3Int cell, TileBase tile)>();
        var near = new List<TileBase>();
        foreach (var cell in waterCells)
        {
            near.Clear();
            // primer els quatre costats i després les diagonals
            foreach (var step in Neighbours)
            {
                var other = cell + step;
                if (!wet.Contains(other) && ground.HasTile(other)) near.Add(ground.GetTile(other));
            }
            TileBase best = null; int most = 0;
            foreach (var candidate in near)
            {
                int count = 0;
                foreach (var again in near) if (((Tile)again).sprite == ((Tile)candidate).sprite) count++;
                if (count > most) { most = count; best = candidate; }
            }
            choices.Add((cell, best));
        }
        if (deepWater == null)
        {
            deepWater = ScriptableObject.CreateInstance<Tile>();
            deepWater.sprite = OriginalWater().m_DefaultSprite;
            foreach (var rule in OriginalWater().m_TilingRules)
                if (rule.m_Sprites.Length > 0 && rule.m_Sprites[0] != null && rule.m_Sprites[0].name.StartsWith("auia new 2")) deepWater.sprite = rule.m_Sprites[0];
            deepWater.colliderType = Tile.ColliderType.None;
        }
        foreach (var (cell, tile) in choices) ground.SetTile(cell, tile != null ? tile : deepWater);
        waterCells.Clear();
    }

    static readonly Vector3Int[] Neighbours =
    {
        new Vector3Int(1, 0, 0), new Vector3Int(-1, 0, 0), new Vector3Int(0, 1, 0), new Vector3Int(0, -1, 0),
        new Vector3Int(1, 1, 0), new Vector3Int(-1, 1, 0), new Vector3Int(1, -1, 0), new Vector3Int(-1, -1, 0)
    };

    // Capes del relleu dels murs i de l'ombra dels objectes (les dibuixa BlockShadow)
    public void WallLayers(Tilemap wallMap, out Tilemap relief, out Tilemap contact)
    {
        var wallRenderer = wallMap.GetComponent<TilemapRenderer>();
        if (reliefMap == null) reliefMap = MakeLayer("Relleu dels murs", wallRenderer.sortingLayerID, wallRenderer.sortingOrder + 1);
        if (contactMap == null) contactMap = MakeLayer("Ombres dels objectes", SortingLayer.NameToID("Ground"), 5);
        relief = reliefMap; contact = contactMap;
    }
    readonly HashSet<Vector2Int> bushCells = new HashSet<Vector2Int>();
    public Tilemap BushMap => bushMap;
    public bool HasBush(Vector3Int cell) => bushCells.Contains(new Vector2Int(cell.x, cell.y));
    public bool IsBushAt(Vector2 world) => bushCells.Count > 0 && HasBush(ground.WorldToCell(world));

    static bool PvpMap => NetSession.Active && RoomModes.IsPvp(NetSession.Instance.Room.mode);

    Tilemap MakeLayer(string name, int sortingLayerId, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(ground.transform.parent, false);
        go.transform.localPosition = ground.transform.localPosition;
        go.transform.localScale = ground.transform.localScale;
        var map = go.AddComponent<Tilemap>();
        map.tileAnchor = ground.tileAnchor;
        var renderer = go.AddComponent<TilemapRenderer>();
        var original = ground.GetComponent<TilemapRenderer>();
        renderer.sharedMaterial = original.sharedMaterial;
        renderer.sortingLayerID = sortingLayerId;
        renderer.sortingOrder = order;
        return map;
    }

    Tilemap DecorLayer()
    {
        if (decorMap == null)
        {
            var original = ground.GetComponent<TilemapRenderer>();
            decorMap = MakeLayer("Adorns del mapa", original.sortingLayerID, original.sortingOrder + 1);
        }
        return decorMap;
    }

    Tilemap BushLayer(Vector3Int cell)
    {
        if (bushMap == null) bushMap = MakeLayer("Matolls", SortingLayer.NameToID("Trees"), 1);
        bushCells.Add(new Vector2Int(cell.x, cell.y));
        return bushMap;
    }
}

// El fons de núvols (el del lobby) darrere d'una arena: seguix la càmera i sempre ompli la pantalla
public class SkyFollow : MonoBehaviour
{
    SpriteRenderer sky;

    public static void Attach(GameObject background)
    {
        if (background.GetComponent<SkyFollow>() == null) background.AddComponent<SkyFollow>();
    }

    void Awake() => sky = GetComponent<SpriteRenderer>();

    void LateUpdate()
    {
        var camera = Camera.main;
        if (camera == null || sky == null || sky.sprite == null) return;
        float height = camera.orthographicSize * 2f, width = height * camera.aspect;
        Vector2 size = sky.sprite.bounds.size;
        float scale = Mathf.Max(width / size.x, height / size.y) * 1.25f;
        transform.localScale = new Vector3(scale, scale, 1f);
        // Un poc de profunditat: els núvols es mouen molt més a poc a poc que el mapa
        Vector3 at = camera.transform.position;
        float slackX = (size.x * scale - width) * .5f, slackY = (size.y * scale - height) * .5f;
        transform.position = new Vector3(at.x + Mathf.Clamp(-at.x * .025f, -slackX, slackX), at.y + Mathf.Clamp(-at.y * .025f, -slackY, slackY), 10f);
    }
}
