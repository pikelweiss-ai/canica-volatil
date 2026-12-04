using System.Collections.Generic;
using UnityEngine;

public partial class DungeonGenerator
{
    const int KeyOnGround = -1;
    const int KeySpent = -2;
    const int KeyInChest = -3;           // v1.7: la clau ix d'un cofre
    const float KeyPopTime = .45f;       // el bot des del cofre fins a terra
    Room lockedBossRoom;
    Room keyCombatRoom;
    Chest keyChest;
    Vector3 keyChestPosition;
    float keyReadyAt;
    public Chest BossKeyChest => keyChest;
    public bool BossKeyInChest => lockedBossRoom != null && BossKeyOwner == KeyInChest;
    public Vector3 BossKeyPosition { get; private set; }
    public int BossKeyOwner { get; private set; } = KeySpent;
    public bool BossKeyLocked => lockedBossRoom != null && BossKeyOwner != KeySpent;
    GameObject keyObject;
    static Sprite keySprite;
    // v1.7.1: si qui porta la clau cau o ix, la clau queda on estava ell (abans tornava al lloc d'on s'havia agafat)
    bool keyDropped;
    Vector3 lastCarrierAt;

    public bool IsKeyDoorCell(Vector3Int cell) => BossKeyLocked && lockedBossRoom.doorCells.Contains(cell);
    public Vector3Int[] KeyDoorCenters
    {
        get
        {
            if (!BossKeyLocked) return System.Array.Empty<Vector3Int>();
            var cells = lockedBossRoom.doorCells;
            var centers = new Vector3Int[cells.Count / 3];
            for (int i = 0; i < centers.Length; i++) centers[i] = cells[i * 3 + 1];
            return centers;
        }
    }

    void PlaceBossKey()
    {
        lockedBossRoom = Rooms.Find(r => r.type == RoomType.Boss);
        if (lockedBossRoom == null || lockedBossRoom.doorCells.Count == 0)
        {
            lockedBossRoom = null;
            return;
        }

        // Tria només sales accessibles des de l'inici amb la porta del boss tancada.
        var reached = new HashSet<Room> { Rooms[0], lockedBossRoom };
        var queue = new Queue<Room>();
        var candidates = new List<(Room room, Vector2Int cell)>();
        var combatCandidates = new List<(Room room, Vector2Int cell)>();
        queue.Enqueue(Rooms[0]);
        while (queue.Count > 0)
        {
            var room = queue.Dequeue();
            foreach (var next in room.links)
                if (next.type != RoomType.Secreta && reached.Add(next)) queue.Enqueue(next);
            if (room == Rooms[0] || !KeyChestCell(room, out var cell)) continue;
            candidates.Add((room, cell));
            if (CombatRoom(room)) combatCandidates.Add((room, cell));
        }

        (Room room, Vector2Int cell) selected = (Rooms[0], Rooms[0].Center + Vector2Int.right * 2);
        keyCombatRoom = null;
        var pool = combatCandidates.Count > 0 ? combatCandidates : candidates;
        if (pool.Count > 0)
        {
            int seed = NetCoop.Online ? NetSession.Instance.Seed : RunState.Seed;
            selected = pool[PosHash(new Vector2Int(seed, RunState.Floor), 71) % pool.Count];
            if (combatCandidates.Count > 0) keyCombatRoom = selected.room;
        }

        // El cofre que guarda la clau: el que ja hi ha a la sala o, si no en té, un de comú
        if (!floorChests.ContainsKey(selected.cell))
        {
            reserved.Add(selected.cell);
            SpawnChest(ChestRarity.Comu, selected.cell);
        }
        floorChests.TryGetValue(selected.cell, out keyChest);
        keyChestPosition = ground.GetCellCenterWorld(ToCell(selected.cell));
        // On caurà la clau es decidix ja: ha d'eixir igual al PC de tots
        BossKeyPosition = ground.GetCellCenterWorld(ToCell(KeyLandingCell(selected.room, selected.cell)));
        keyObject = BossKeyFloat.Create(BossKeyPosition, BossKeySprite);
        keyObject.transform.SetParent(transform, true);
        SetBossKeyState(keyChest != null ? KeyInChest : KeyOnGround);
    }

    // La casella del cofre de la clau dins d'una sala (la mateixa per a tots els jugadors)
    bool KeyChestCell(Room room, out Vector2Int result)
    {
        bool found = false;
        result = default;
        foreach (var entry in floorChests)
        {
            if (!room.rect.Contains(entry.Key)) continue;
            if (found && (entry.Key.x > result.x || (entry.Key.x == result.x && entry.Key.y > result.y))) continue;
            result = entry.Key;
            found = true;
        }
        if (found) return true;
        foreach (var cell in room.rect.allPositionsWithin)
        {
            // La casella del centre + 2 es guarda per al cofre de recompensa de la sala
            if (cell == room.Center + new Vector2Int(2, 0)) continue;
            if (!FreeForDecor(room, cell, 2) || TileNav.IsBlocked(ToCell(cell))) continue;
            result = cell;
            return true;
        }
        return false;
    }

    Vector2Int KeyLandingCell(Room room, Vector2Int chest)
    {
        Vector2Int[] around = { new(0, -1), new(-1, 0), new(1, 0), new(0, 1), new(-1, -1), new(1, -1), new(-1, 1), new(1, 1) };
        for (int pass = 0; pass < 2; pass++) // primer una casella sense decoració; si no n'hi ha, qualsevol lliure
            foreach (var step in around)
            {
                var cell = chest + step;
                if (!floor.Contains(cell) || solid.Contains(cell) || floorChests.ContainsKey(cell)) continue;
                // Als racons hi poden eixir teranyines (es posen després): la clau no ha de caure davall
                bool corner = floor.Contains(cell + Vector2Int.up) != floor.Contains(cell + Vector2Int.down) &&
                    floor.Contains(cell + Vector2Int.left) != floor.Contains(cell + Vector2Int.right);
                if (pass == 0 && (corner || reserved.Contains(cell))) continue;
                if (!room.rect.Contains(cell) || room.doorCells.Contains(ToCell(cell)) || TileNav.IsBlocked(ToCell(cell))) continue;
                return cell;
            }
        return chest;
    }

    public static Sprite BossKeySprite
    {
        get
        {
            if (keySprite != null) return keySprite;
            string[] pixels =
            {
                "..###.......",
                ".#ggg#......",
                "#gg#gg#.....",
                "#g#.#g#.....",
                "#gg#gg####..",
                ".#ggggggg#..",
                "..####g#gg#.",
                ".....#g####.",
                "......#....."
            };
            var tex = new Texture2D(pixels[0].Length, pixels.Length) { filterMode = FilterMode.Point };
            for (int y = 0; y < pixels.Length; y++)
                for (int x = 0; x < pixels[y].Length; x++)
                    tex.SetPixel(x, pixels.Length - 1 - y, pixels[y][x] == '#' ? new Color(.32f, .19f, .08f) :
                        pixels[y][x] == 'g' ? new Color(1f, .81f, .27f) : Color.clear);
            tex.Apply();
            keySprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * .5f, 16);
            return keySprite;
        }
    }

    void TickBossKey()
    {
        if (lockedBossRoom == null || NetCoop.IsClient || !BossKeyLocked) return;
        int localId = NetCoop.Online ? NetSession.Instance.LocalId : 0;
        if (BossKeyOwner == KeyInChest)
        {   // qui siga que l'obriga, l'amfitrió trau la clau
            if (keyChest != null && keyChest.IsOpen) ChangeBossKeyOwner(KeyOnGround);
            return;
        }
        if (BossKeyOwner == KeyOnGround)
        {
            if (Time.time < keyReadyAt) return; // encara està botant
            if (!keyDropped && keyCombatRoom != null && !keyCombatRoom.active && !keyCombatRoom.cleared) return;
            if (player != null && player.gameObject.activeInHierarchy && NearKey(player.position))
            {
                ChangeBossKeyOwner(localId);
                return;
            }
            if (NetCoop.IsHost)
                foreach (var peer in NetSession.Instance.Players.Values)
                    if (peer.id != localId && IsKeyPeerPresent(peer) && NearKey(new Vector2(peer.x, peer.y)))
                    { ChangeBossKeyOwner(peer.id); return; }
            return;
        }

        if (BossKeyOwner == localId && player != null && player.gameObject.activeInHierarchy && !NetCoop.IsDown(localId))
        {
            lastCarrierAt = player.position;
            if (NearBossLock(player.position)) ChangeBossKeyOwner(KeySpent);
            return;
        }
        if (NetCoop.IsHost && BossKeyOwner != localId &&
            NetSession.Instance.Players.TryGetValue(BossKeyOwner, out var carrier) && IsKeyPeerPresent(carrier))
        {
            lastCarrierAt = new Vector3(carrier.x, carrier.y);
            if (NearBossLock(new Vector2(carrier.x, carrier.y))) ChangeBossKeyOwner(KeySpent);
            return;
        }
        // Si qui la porta cau o ix, la clau queda al terra on estava ell (v1.7.1) i un company la pot agafar.
        if (lastCarrierAt != default)
        {
            BossKeyPosition = TileNav.DropDestination(lastCarrierAt, lastCarrierAt + Vector3.down * .6f);
            keyDropped = true;
        }
        ChangeBossKeyOwner(KeyOnGround);
    }

    bool NearKey(Vector2 position)
    {
        var cell = ground.WorldToCell(position);
        return (keyDropped || keyCombatRoom == null || (RoomAt(cell, 0) == keyCombatRoom && !keyCombatRoom.doorCells.Contains(cell))) &&
            Vector2.Distance(position, BossKeyPosition) < .8f;
    }

    bool NearBossLock(Vector2 position)
    {
        for (int i = 1; i < lockedBossRoom.doorCells.Count; i += 3)
            if (Vector2.Distance(position, ground.GetCellCenterWorld(lockedBossRoom.doorCells[i])) < 1.65f)
                return true;
        return false;
    }

    static bool IsKeyPeerPresent(NetPlayer peer) =>
        peer.scene == NetSession.SceneToken() && !NetCoop.IsDown(peer.id) &&
        Time.realtimeSinceStartupAsDouble - peer.lastPos < 2d;

    void ChangeBossKeyOwner(int owner)
    {
        NetBossKeyState(owner);
        NetCoop.BossKeyChanged(owner);
    }

    public void NetBossKeyState(int owner, Vector3? at = null)
    {
        if (lockedBossRoom == null) return;
        if (at.HasValue && owner == KeyOnGround && ((Vector2)at.Value - (Vector2)BossKeyPosition).sqrMagnitude > .0001f)
        { BossKeyPosition = at.Value; keyDropped = true; }
        if (owner == BossKeyOwner) { if (keyDropped && keyObject != null && owner == KeyOnGround) keyObject.transform.position = BossKeyPosition; return; }
        bool fromChest = BossKeyOwner == KeyInChest && owner == KeyOnGround;
        SetBossKeyState(owner);
        if (fromChest) ui?.ShowBanner("LA CLAU DEL BOSS!", 1.4f);
        else if (owner == KeySpent) ui?.ShowBanner("PORTA DEL BOSS OBERTA", 1.7f);
        else if (owner >= 0) ui?.ShowBanner("CLAU ARREPLEGADA", 1.4f);
    }

    void SetBossKeyState(int owner)
    {
        bool fromChest = BossKeyOwner == KeyInChest && owner == KeyOnGround;
        BossKeyOwner = owner;
        if (keyObject != null) keyObject.SetActive(owner == KeyOnGround);
        if (owner == KeyOnGround && keyDropped && keyObject != null)
        {
            keyObject.transform.position = BossKeyPosition;
            keyReadyAt = Time.time + 1.2f; // no la torna a agafar de seguida qui l'ha deixada caure
        }
        if (fromChest && keyObject != null)
        {
            keyReadyAt = Time.time + KeyPopTime + .25f;
            keyObject.GetComponent<BossKeyFloat>().Pop(keyChestPosition, BossKeyPosition, KeyPopTime);
        }
        if (lockedBossRoom == null || lockedBossRoom.active || lockedBossRoom.cleared) return;
        foreach (var cell in lockedBossRoom.doorCells) doors.SetTile(cell, BossKeyLocked ? doorTile : null);
    }

    public string BossKeyLabel
    {
        get
        {
            if (lockedBossRoom == null) return "";
            if (BossKeyOwner == KeySpent) return "Porta del boss oberta";
            if (BossKeyOwner == KeyInChest) return "Busca el cofre amb la clau";
            if (BossKeyOwner == KeyOnGround) return "Arreplega la clau del boss";
            var session = NetSession.Instance;
            if (!NetCoop.Online || BossKeyOwner == session.LocalId) return "Portes la clau del boss";
            return session.Players.TryGetValue(BossKeyOwner, out var peer) ? "Clau: " + NetSession.Safe(peer.name) : "Clau trobada";
        }
    }
}

