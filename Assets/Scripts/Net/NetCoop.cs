using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// Cooperatiu online: l'AMFITRIO mana i els CLIENTS veuen copies.
//
//  Enemics : nomes l'amfitrio els crea i els mou (IA). Els clients en tenen copies ("proxies") que segueixen
//            les posicions que envia l'amfitrio. Si un client pega a una copia, envia el colp a l'amfitrio.
//  Dany    : cada jugador rep el dany al seu propi PC. Les bales enemigues es dupliquen a cada PC i fan mal
//            al jugador d'eixe PC; els atacs directes (embestida, boss) els envia l'amfitrio ("Hurt").
//  Sales   : l'amfitrio decideix quan comença i s'acaba cada sala (portes) per a tots.
//  Cofres  : el primer que l'obri se l'emporta; per a la resta queda obert.
//  Bales   : cada tret es reprodueix als altres PCs com a bala "cosmetica" (no fa mal, nomes es veu).
//  Caure   : si caus, esperes; quan netegen la sala tornes. Si cauen tots, es torna a començar.
public static partial class NetCoop
{
    static NetSession S => NetSession.Instance;
    public static bool Online => NetSession.Active && S.LocalId > 0;
    public static bool IsHost => Online && NetSession.IsHost;
    public static bool IsClient => Online && !NetSession.IsHost;

    // ---------- Estat ----------
    static int nextEnemyId = 1;
    static readonly Dictionary<int, EnemyHealth> enemies = new Dictionary<int, EnemyHealth>();
    static readonly Dictionary<string, GameObject> templates = new Dictionary<string, GameObject>(); // enemics de l'escena (client)
    static readonly Dictionary<int, (int state, int arenaWave)> roomStates = new();        // amfitrio: per a qui arriba tard
    static readonly HashSet<int> openedChests = new HashSet<int>();
    static readonly HashSet<int> pendingChests = new HashSet<int>();
    static readonly List<(int rarity, Vector2Int cell)> extraChests = new List<(int, Vector2Int)>();
    static Vector2Int? portalCell;
    static readonly HashSet<int> downed = new HashSet<int>();
    static PlayerHealth downedLocal;
    class PendingSpawn { public int id; public string key; public Vector2 pos; public float scale; public int hp, maxHp; public float until; }
    static readonly List<PendingSpawn> pendingSpawns = new List<PendingSpawn>();
    static Dictionary<string, WeaponData> weapons;
    static float weaponsRefreshed = -10;

    static int Token => NetSession.SceneToken();
    static readonly HashSet<int> creativeAllowed = new();
    static readonly HashSet<int> pauseVotes = new();
    static readonly Dictionary<int, (int mimic, float time)> deathInfo = new();
    static int currentDamageMimic;
    public static bool GroupPaused { get; private set; }
    public static void VotePause(bool paused)
    {
        if (!Online) return;
        if (IsHost) SetPauseVote(S.LocalId, paused);
        else S.SendToHost(NetProtocol.Frame(Msg.PauseVote, w => { w.Write(Token); w.Write(paused); }));
    }
    static void SetPauseVote(int id, bool paused)
    {
        if (paused) pauseVotes.Add(id); else pauseVotes.Remove(id);
        RefreshGroupPause();
    }
    public static void RefreshGroupPause()
    {
        if (!IsHost || S.Room.phase != RoomPhase.InGame) return;
        bool allPaused = pauseVotes.Contains(S.LocalId) || (S.HumanCount > 0 && pauseVotes.Count == S.HumanCount);
        if (GroupPaused == allPaused) return;
        GroupPaused = allPaused;
        S.SendAll(NetProtocol.Frame(Msg.PauseState, w => { w.Write(Token); w.Write(allPaused); }));
    }
    public static bool CanUseCreative(int id) => creativeAllowed.Contains(id);
    public static int AmuletHitFxCount; // v1.7.1: números de mal real rebuts (per a les proves)

    public static void ToggleCreative(int id)
    {
        if (!IsHost || id == S.LocalId || !S.Players.ContainsKey(id) || CreativeMode.Instance == null) return;
        bool allow = creativeAllowed.Add(id);
        if (!allow) creativeAllowed.Remove(id);
        S.SendTo(id, NetProtocol.Frame(Msg.CreativePermission, w => { w.Write(Token); w.Write(allow); }));
    }

    public static void RequestCreative(byte action, string prefab = "", Vector2 position = default)
    {
        if (!IsClient || !CanUseCreative(S.LocalId)) return;
        S.SendToHost(NetProtocol.Frame(Msg.CreativeRequest, w =>
        {
            w.Write(Token); w.Write(action); w.Write(prefab); w.Write(position.x); w.Write(position.y);
        }));
    }

    public static void OnSceneLoaded()
    {
        enemies.Clear(); templates.Clear(); roomStates.Clear(); openedChests.Clear(); pendingChests.Clear();
        extraChests.Clear(); portalCell = null; pendingSpawns.Clear(); downedLocal = null; lateSpawn = false;
        NetShared.Reset();
        creativeAllowed.Clear();
        pauseVotes.Clear();
        GroupPaused = false;
        deathInfo.Clear();
        if (IsHost) downed.Clear();
        // El client avisa que ja ha carregat: l'amfitrio li torna a enviar l'estat de l'escena
        if (IsClient) NetSession.Instance.StartCoroutine(SendReadyLater());
    }

    static byte[] TurretFrame(Msg type, int owner, WeaponData weapon, Vector2 position) =>
        NetProtocol.Frame(type, w =>
        {
            w.Write(Token);
            if (type == Msg.TurretPlaceFx) w.Write(owner);
            w.Write(weapon.name);
            w.Write(position.x);
            w.Write(position.y);
        });

    public static void TurretPlaced(WeaponData weapon, Vector2 position)
    {
        if (!Online) return;
        var frame = TurretFrame(IsHost ? Msg.TurretPlaceFx : Msg.TurretPlaceReq, S.LocalId, weapon, position);
        if (IsHost) S.SendAll(frame);
        else S.SendToHost(frame);
    }

    static void ShowTurret(int owner, WeaponData weapon, Vector2 position)
    {
        if (owner == S.LocalId || weapon == null || weapon.special != SpecialKind.Turret) return;
        foreach (var turret in Object.FindObjectsByType<TurretUnit>(FindObjectsSortMode.None))
            if (turret.VisualOwner == owner) turret.Expire();
        var go = new GameObject("Torreta remota");
        go.transform.position = position;
        var visual = go.AddComponent<TurretUnit>();
        visual.VisualOwner = owner;
        visual.Setup(weapon, null);
    }

    // v1.7.1: una torreta PvP dispara: l'amo ho diu i els altres veuen la bala (i el canó que gira cap a ells)
    public static void TurretShot(Vector2 from, Vector2 to, int targetId)
    {
        if (!Online) return;
        var frame = NetProtocol.Frame(Msg.TurretShot, w => { w.Write(Token); w.Write(S.LocalId); w.Write(from.x); w.Write(from.y); w.Write(to.x); w.Write(to.y); w.Write(targetId); });
        if (IsHost) S.SendAll(frame);
        else S.SendToHost(frame);
    }

    static void ShowTurretShot(int owner, Vector2 from, Vector2 to, int targetId)
    {
        if (owner == S.LocalId) return;
        foreach (var turret in TurretUnit.All)
            if (turret != null && turret.VisualOwner == owner) { turret.ShowShot(from, to, targetId); break; }
    }

    // v1.7: l'amfitrió diu quants cors li queden a la torreta de cada jugador
    public static void TurretHealthChanged(TurretUnit turret)
    {
        if (!IsHost || turret == null) return;
        int owner = turret.VisualOwner == 0 ? S.LocalId : turret.VisualOwner, health = turret.Health;
        S.SendAll(NetProtocol.Frame(Msg.TurretHp, w => { w.Write(Token); w.Write(owner); w.Write(health); }));
    }

    static void ApplyTurretHealth(int owner, int health)
    {
        int wanted = owner == S.LocalId ? 0 : owner;
        for (int i = TurretUnit.All.Count - 1; i >= 0; i--)
        {
            var turret = TurretUnit.All[i];
            if (turret.VisualOwner != wanted) continue;
            turret.SetHealth(health);
            if (health <= 0) turret.Expire();
        }
    }

    static byte[] MineSpawnFrame(int owner, int id, string weapon, Vector2 position) =>
        NetProtocol.Frame(Msg.MineSpawnFx, w => { w.Write(Token); w.Write(owner); w.Write(id); w.Write(weapon); w.Write(position.x); w.Write(position.y); });

    static byte[] MineRemoveFrame(int owner, int id, bool exploded, Vector2 position, float radius) =>
        NetProtocol.Frame(Msg.MineRemoveFx, w => { w.Write(Token); w.Write(owner); w.Write(id); w.Write(exploded); w.Write(position.x); w.Write(position.y); w.Write(radius); });

    public static void MinePlaced(WeaponData weapon, Vector2 position, int id)
    {
        if (!Online || weapon == null) return;
        int owner = S.LocalId;
        if (IsHost) S.SendAll(MineSpawnFrame(owner, id, weapon.name, position));
        else S.SendToHost(NetProtocol.Frame(Msg.MineSpawnReq, w =>
        { w.Write(Token); w.Write(id); w.Write(weapon.name); w.Write(position.x); w.Write(position.y); }));
    }

    public static void MineRemoved(int owner, int id, bool exploded, Vector2 position, float radius)
    {
        if (!Online || owner <= 0 || id <= 0) return;
        radius = Mathf.Clamp(radius, 0.25f, 8f);
        if (IsHost) S.SendAll(MineRemoveFrame(owner, id, exploded, position, radius));
        else if (owner == S.LocalId) S.SendToHost(NetProtocol.Frame(Msg.MineRemoveReq, w =>
        { w.Write(Token); w.Write(id); w.Write(exploded); w.Write(position.x); w.Write(position.y); w.Write(radius); }));
    }

    public static void ClearEnemyBullets()
    {
        EnemyBullet.ClearAll();
        if (IsHost) S.SendAll(NetProtocol.Frame(Msg.ClearEnemyBullets, w => w.Write(Token)));
    }

    static void SpawnMineVisual(int owner, int id, string weaponName, Vector2 position)
    {
        if (id <= 0 || (owner == S.LocalId && !IsHost)) return;
        foreach (var existing in Object.FindObjectsByType<MineUnit>(FindObjectsSortMode.None))
            if (existing.NetworkOwner == owner && existing.NetworkId == id) return;
        var weapon = Weapon(weaponName);
        if (weapon == null || weapon.special != SpecialKind.Mine) return;
        var go = new GameObject("Mina remota"); go.transform.position = position;
        var mine = go.AddComponent<MineUnit>(); var avatar = Avatar(owner);
        mine.Setup(weapon, avatar != null ? avatar.transform : null, weapon.specialValue > 0f ? weapon.specialValue : 1.5f);
        mine.SetNetworkId(owner, id, true);
    }

    static void RemoveMineVisual(int owner, int id)
    {
        foreach (var mine in Object.FindObjectsByType<MineUnit>(FindObjectsSortMode.None))
            if (mine.NetworkOwner == owner && mine.NetworkId == id) mine.Expire(false);
    }

    static IEnumerator SendReadyLater()
    {
        yield return null; yield return null;
        if (IsClient) S.SendToHost(NetProtocol.Frame(Msg.EnemyMark, w => { w.Write(-1); w.Write(Token); })); // -1 = "estic llest"
    }

    static string Key(GameObject go)
    {
        string n = go.name;
        int i = n.IndexOf("(Clone)");
        return (i >= 0 ? n.Substring(0, i) : n).Trim();
    }

    // =====================================================================
    //  ENEMICS
    // =====================================================================
    public static void EnemyStarted(EnemyHealth h)
    {
        if (!Online || h.netProxy) return;
        if (IsHost)
        {
            h.netId = nextEnemyId++;
            enemies[h.netId] = h;
            S.SendAll(SpawnFrame(h));
            return;
        }
        // Client: els enemics nomes els crea l'amfitrio. Els de l'escena es guarden com a motle.
        string key = Key(h.gameObject);
        if (!templates.ContainsKey(key)) { templates[key] = h.gameObject; h.gameObject.SetActive(false); }
        else Object.Destroy(h.gameObject);
    }

    static byte[] SpawnFrame(EnemyHealth h)
    {
        var p = h.transform.position;
        return NetProtocol.Frame(Msg.EnemySpawn, w =>
        {
            w.Write(Token); w.Write(h.netId); w.Write(Key(h.gameObject)); w.Write(p.x); w.Write(p.y);
            w.Write(h.transform.localScale.x); w.Write(h.currentHealth); w.Write(h.maxHealth);
        });
    }

    public static void EnemyDied(EnemyHealth h)
    {
        if (!IsHost || h.netId == 0) return;
        enemies.Remove(h.netId);
        int id = h.netId;
        S.SendAll(NetProtocol.Frame(Msg.EnemyDie, w => w.Write(id)));
    }

    // Client: ha pegat a una copia -> el colp el decideix l'amfitrio
    public static void ProxyHit(EnemyHealth h, int damage, Vector2 knockback, ProjectileEffect effect = ProjectileEffect.None, bool projectile = false)
    {
        if (!IsClient) return;
        int id = h.netId;
        S.SendToHost(NetProtocol.Frame(Msg.EnemyHitReq, w => { w.Write(id); w.Write(damage); w.Write(knockback.x); w.Write(knockback.y); w.Write((byte)effect); w.Write(projectile); }));
    }

    static GameObject Lookup(string key)
    {
        if (templates.TryGetValue(key, out var t) && t != null) return t;
        var g = DungeonGenerator.Instance;
        bool Match(GameObject p) => p != null && Key(p) == key;
        var catalog = Resources.Load<NetContentCatalog>("NetContent");
        if (catalog != null && catalog.enemies != null)
            foreach (var p in catalog.enemies) if (Match(p)) return p;
        if (g == null) return null;
        if (g.enemyPrefabs != null) foreach (var p in g.enemyPrefabs) if (Match(p)) return p;
        if (Match(g.bossPrefab)) return g.bossPrefab;
        if (g.themes != null)
            foreach (var th in g.themes)
            {
                if (th == null) continue;
                if (th.enemies != null) foreach (var p in th.enemies) if (Match(p)) return p;
                if (Match(th.mimic)) return th.mimic;
                if (th.microbosses != null) foreach (var p in th.microbosses) if (Match(p)) return p;
                if (Match(th.boss)) return th.boss;
                var b = th.boss != null ? th.boss.GetComponent<EnemyBoss>() : null;
                if (b != null && Match(b.minionPrefab)) return b.minionPrefab;
            }
        var gb = g.bossPrefab != null ? g.bossPrefab.GetComponent<EnemyBoss>() : null;
        if (gb != null && Match(gb.minionPrefab)) return gb.minionPrefab;
        return null;
    }

    static bool SpawnProxy(PendingSpawn s)
    {
        if (enemies.ContainsKey(s.id)) return true;
        var source = Lookup(s.key);
        if (source == null) return false;
        var go = Object.Instantiate(source, new Vector3(s.pos.x, s.pos.y, 0), Quaternion.identity);
        go.name = s.key + "(Clone)";
        var h = go.GetComponent<EnemyHealth>();
        if (h == null) { Object.Destroy(go); return true; }
        h.netProxy = true; h.netId = s.id;
        h.maxHealth = s.maxHp; h.currentHealth = s.hp;
        go.transform.localScale = new Vector3(s.scale, s.scale, go.transform.localScale.z);
        // Fora la IA: es mou amb les posicions de l'amfitrio. El dany de contacte es queda (fa mal al jugador d'aquest PC)
        foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true))
            if (mb != null && !(mb is EnemyHealth) && !(mb is EnemyDamage) && !(mb is EnemyBoss) && !(mb is EnemyV140) && mb.GetType().Name.StartsWith("Enemy")) mb.enabled = false;
        var rb = go.GetComponent<Rigidbody2D>();
        if (rb != null) { rb.bodyType = RigidbodyType2D.Kinematic; rb.linearVelocity = Vector2.zero; }
        var proxy = go.AddComponent<NetEnemyProxy>(); proxy.target = s.pos;
        if (!go.activeSelf) go.SetActive(true);
        enemies[s.id] = h;
        Fx.Burst(s.pos, new Color(1f, 0.4f, 0.45f), 6, 2f);
        return true;
    }

    // =====================================================================
    //  JUGADORS: objectius i dany
    // =====================================================================
    public static Transform NearestTarget(Vector2 from)
    {
        Transform best = null; float bestD = float.MaxValue;
        var local = Object.FindFirstObjectByType<PlayerMovement>();
        if (local != null) { best = local.transform; bestD = ((Vector2)local.transform.position - from).sqrMagnitude; }
        foreach (var av in Object.FindObjectsByType<RemoteAvatar>(FindObjectsSortMode.None))
        {
            if (av.Down) continue;
            float d = ((Vector2)av.transform.position - from).sqrMagnitude;
            if (d < bestD) { bestD = d; best = av.transform; }
        }
        // v1.7: les torretes també són objectiu dels enemics
        foreach (var turret in TurretUnit.All)
        {
            float d = ((Vector2)turret.transform.position - from).sqrMagnitude;
            if (d < bestD) { bestD = d; best = turret.transform; }
        }
        return best;
    }

    // Dany directe (embestides, boss...): al jugador local o, si es un company, l'enviem al seu PC
    public static void DamagePlayer(Transform target, int damage, int mimic = 0)
    {
        if (target == null || GroupPaused) return;
        var turret = target.GetComponent<TurretUnit>();
        if (turret != null) { turret.Hit(); return; }
        var ph = target.GetComponent<PlayerHealth>();
        if (ph != null) { ApplyPlayerDamage(ph, damage, mimic); return; }
        var av = target.GetComponent<RemoteAvatar>();
        if (av != null && IsHost)
            S.SendTo(av.playerId, NetProtocol.Frame(Msg.Hurt, w => { w.Write(damage); w.Write(mimic); }));
    }

    static void ApplyPlayerDamage(PlayerHealth player, int damage, int mimic)
    {
        int previous = currentDamageMimic;
        currentDamageMimic = mimic;
        try { player.TakeDamage(damage); }
        finally { currentDamageMimic = previous; }
    }

    // v1.4.0: empenta (Banshee). Al jugador local li fa un dash curt; als companys nomes els arriba el dany (sense missatge nou)
    public static void PushPlayer(Transform target, Vector2 direction, float distance)
    {
        if (target == null) return;
        var pm = target.GetComponent<PlayerMovement>();
        if (pm != null) pm.Dash(direction, distance);
    }

    // Explosions amb dany al jugador (kamikazes...): tambe als companys, i tots la veuen
    public static void Exploded(Vector2 pos, float radius, int playerDamage)
    {
        // Les explosions dels jugadors (sense dany al jugador) ja es veuen amb la bala cosmetica
        if (!IsHost || playerDamage <= 0) return;
        S.SendAll(NetProtocol.Frame(Msg.ExplodeFx, w => { w.Write(Token); w.Write(pos.x); w.Write(pos.y); w.Write(radius); }));
        foreach (var av in Object.FindObjectsByType<RemoteAvatar>(FindObjectsSortMode.None))
            if (!av.Down && Vector2.Distance(av.transform.position, pos) <= radius + 0.3f)
            {
                int id = av.playerId;
                S.SendTo(id, NetProtocol.Frame(Msg.Hurt, w => { w.Write(playerDamage); w.Write(0); }));
            }
    }

    public static void EnemyBulletFired(Vector2 pos, Vector2 velocity, int damage, float scale, Color? tint, bool overHazardousLiquid, float flightTime, EnemyBullet.Appearance appearance)
    {
        if (!IsHost) return;
        Color c = tint ?? new Color(0, 0, 0, 0);
        S.SendAll(NetProtocol.Frame(Msg.BulletFx, w =>
        {
            w.Write(Token); w.Write(pos.x); w.Write(pos.y); w.Write(velocity.x); w.Write(velocity.y); w.Write(damage); w.Write(scale);
            w.Write(tint.HasValue); w.Write(c.r); w.Write(c.g); w.Write(c.b); w.Write(c.a); w.Write(overHazardousLiquid); w.Write(flightTime); w.Write((byte)appearance);
        }));
    }

    public static void SpawnMark(Vector2 pos)
    {
        if (!IsHost) return;
        S.SendAll(NetProtocol.Frame(Msg.EnemyMark, w => { w.Write(Token); w.Write(pos.x); w.Write(pos.y); }));
    }

    // =====================================================================
    //  SALES, COFRES I PORTAL (masmorra)
    // =====================================================================
    public static void EnemySound(string sound, Vector2 position, float volume)
    {
        if (!IsHost) return;
        S.SendAll(NetProtocol.Frame(Msg.MobSound, w => { w.Write(Token); w.Write(sound); w.Write(position.x); w.Write(position.y); w.Write(volume); }));
    }

    public static void RoomChanged(int index, int state, int arenaWave = 0)
    {
        if (!IsHost) return;
        roomStates[index] = (state, arenaWave);
        S.SendAll(RoomStateFrame(Token, index, state, arenaWave));
        if (state == 2) ReviveEligiblePlayers(true);
    }

    static byte[] AmuletFrame(int id) =>
        NetProtocol.Frame(Msg.AmuletState, w => { w.Write(Token); RunAmulets.Write(w, id); });

    public static void AmuletChanged(int id)
    {
        if (IsHost) S.SendAll(AmuletFrame(id));
    }

    public static void AmuletRequest(RunAmulets.Action action, int a, int b)
    {
        if (IsClient) S.SendToHost(NetProtocol.Frame(Msg.AmuletAction, w =>
        { w.Write(Token); w.Write((byte)action); w.Write(a); w.Write(b); }));
    }

    public static void AmuletExplosion(Vector2 pos, float radius)
    {
        if (IsHost) S.SendAll(NetProtocol.Frame(Msg.ExplodeFx, w => { w.Write(Token); w.Write(pos.x); w.Write(pos.y); w.Write(radius); }));
    }

    static byte[] BossKeyFrame(int token, int owner)
    {
        var at = DungeonGenerator.Instance != null ? DungeonGenerator.Instance.BossKeyPosition : Vector3.zero;
        return NetProtocol.Frame(Msg.BossKeyState, w => { w.Write(token); w.Write(owner); w.Write(at.x); w.Write(at.y); });
    }

    public static void BossKeyChanged(int owner)
    {
        if (IsHost) S.SendAll(BossKeyFrame(Token, owner));
    }

    static byte[] RoomStateFrame(int token, int index, int state, int arenaWave) =>
        NetProtocol.Frame(Msg.RoomState, w => { w.Write(token); w.Write(index); w.Write(state); w.Write(arenaWave); });

    public static void ChestSpawned(int rarity, Vector2Int cell)
    {
        if (!IsHost) return;
        extraChests.Add((rarity, cell));
        S.SendAll(NetProtocol.Frame(Msg.ChestSpawn, w => { w.Write(Token); w.Write(rarity); w.Write(cell.x); w.Write(cell.y); }));
    }

    // v1.4.1: mercader i màquina. El client demana; l'amfitrió decideix qui compra primer i ho diu a tots.
    public static void ShopBuyRequest(int kind, int slot)
    {
        if (!IsClient) return;
        S.SendToHost(NetProtocol.Frame(Msg.ShopReq, w => { w.Write(Token); w.Write(kind); w.Write(slot); }));
    }

    public static void ShopSoldBroadcast(int kind, int slot, int buyer)
    {
        if (!IsHost) return;
        S.SendAll(NetProtocol.Frame(Msg.ShopSold, w => { w.Write(Token); w.Write(kind); w.Write(slot); w.Write(buyer); }));
    }

    // v1.4.1: zona de perill (HazardZone) nova; l'amfitrió la fa arribar als clients
    public static void ZoneSpawned(byte style, Vector2 pos)
    {
        if (!IsHost) return;
        S.SendAll(NetProtocol.Frame(Msg.ZoneFx, w => { w.Write(Token); w.Write(style); w.Write(pos.x); w.Write(pos.y); }));
    }

    // v1.4.1: el Creatiu de l'amfitrió ha llevat tots els cofres del mapa lliure
    public static void ChestsCleared()
    {
        if (!IsHost) return;
        extraChests.Clear();
        S.SendAll(NetProtocol.Frame(Msg.ChestClear, w => w.Write(Token)));
    }

    public static void PortalSpawned(Vector2Int cell)
    {
        if (!IsHost) return;
        portalCell = cell;
        S.SendAll(NetProtocol.Frame(Msg.PortalSpawn, w => { w.Write(Token); w.Write(cell.x); w.Write(cell.y); }));
    }

    public static int ChestKey(Chest c)
    {
        var p = c.transform.position;
        return Mathf.RoundToInt(p.x * 4) * 100003 + Mathf.RoundToInt(p.y * 4);
    }

    static Chest FindChest(int key)
    {
        foreach (var c in Object.FindObjectsByType<Chest>(FindObjectsSortMode.None)) if (ChestKey(c) == key) return c;
        return null;
    }

    // El jugador acaba d'obrir un cofre. Retorna true si NO s'ha d'obrir ara (cal esperar l'amfitrio o ja estava agafat)
    public static bool InterceptChestOpen(Chest c)
    {
        if (c == null || !c.CanOpenNow) return true;
        if (!Online) return false;
        int key = ChestKey(c);
        if (IsHost)
        {
            if (openedChests.Contains(key)) { c.NetMarkOpened(); return true; }
            openedChests.Add(key);
            S.SendAll(NetProtocol.Frame(Msg.ChestOpened, w => { w.Write(Token); w.Write(key); }));
            return false;
        }
        pendingChests.Add(key); S.SendToHost(NetProtocol.Frame(Msg.ChestReq, w => { w.Write(Token); w.Write(key); }));
        return true;
    }

    // Portal: tots passen de pis alhora
    internal static bool OpenChestForBot(Chest chest, Vector2 position, int id, System.Func<WeaponData, WeaponData> swap)
    {
        if (!IsHost || chest == null || chest.IsOpen || !chest.CanOpenNow) return false;
        int key = ChestKey(chest);
        if (!openedChests.Add(key)) return false;
        chest.OpenAsAuthority(position, id, swap);
        S.SendAll(NetProtocol.Frame(Msg.ChestOpened, w => { w.Write(Token); w.Write(key); }));
        return true;
    }

    public static void RestoreOpenedChest(Chest chest)
    {
        chest.NetMarkOpened();
        if (!IsHost) return;
        int key = ChestKey(chest);
        openedChests.Add(key);
        S.SendAll(NetProtocol.Frame(Msg.ChestOpened, w => { w.Write(Token); w.Write(key); }));
    }

    public static bool InterceptFloorChange(int direction)
    {
        if (!Online) return false;
        if (IsClient)
        {
            S.SendToHost(NetProtocol.Frame(Msg.PortalReq, w => { w.Write(Token); w.Write(direction); }));
            return true;
        }
        int next = RunState.Floor + direction;
        S.SendAll(NetProtocol.Frame(Msg.NextFloorAll, w => { w.Write(Token); w.Write(next); }));
        downed.Clear();
        return false;
    }

    // El jugador local ha caigut
    public static bool InterceptDeath(PlayerHealth local)
    {
        if (!Online || DungeonGenerator.Instance == null) return false;
        downedLocal = local;
        // Les armes i cures queden al terra (les monedes no): tornaràs sense res, al pis següent o en netejar la sala
        local.GetComponent<PlayerAttack>()?.DropAllOnDeath();
        local.GetComponent<HealInventory>()?.DropAllOnDeath();
        Spectate.Begin(local.transform);
        NetToast.Show("Has caigut! Les armes i cures han quedat al terra. Tornaràs quan netegen la sala o al pis següent.", 5f);
        if (IsHost) MarkPlayerDown(S.LocalId, currentDamageMimic);
        else S.SendToHost(NetProtocol.Frame(Msg.PlayerDown, w => { w.Write(Token); w.Write(currentDamageMimic); }));
        return true;
    }

    // Jugadors que no han caigut (nomes ho sap l'amfitrio)
    public static int PlayerCount => Online ? Mathf.Max(1, S.Players.Count) : 1;
    public static int AliveCount => S == null ? 1 : Mathf.Max(1, S.Players.Count - downed.Count);

    static void CheckAllDown()
    {
        foreach (var p in S.Players.Values) if (!downed.Contains(p.id)) return;
        ForceGameOverAll();
    }

    // Tots han caigut (o una prova ho força): fi de partida i resum per a tots
    public static void ForceGameOverAll()
    {
        if (!IsHost) return;
        downed.Clear();
        S.SendAll(NetProtocol.Frame(Msg.GameOverAll));
        DungeonGenerator.Instance?.NetGameOver();
    }

    // Resum de partida: l'amfitrio tria "tornar a jugar" i tots tornen al pis 1
    public static void RestartRunAll()
    {
        if (!IsHost) { DungeonGenerator.Instance?.RestartRun(); return; }
        downed.Clear();
        S.Seed = MakeRunSeed();
        S.SendAll(NetProtocol.Frame(Msg.RestartRun, w => w.Write(S.Seed)));
        DungeonGenerator.Instance?.RestartRun();
    }

    static int MakeRunSeed()
    {
        int seed;
        do { seed = UnityEngine.Random.Range(1, int.MaxValue - 100000); } while (seed == S.Seed);
        return seed;
    }

    public static void PlayerLeft(int id)
    {
        if (PvpMatch.Instance != null) PvpMatch.Instance.PlayerLeft(id);
        downed.Remove(id);
        deathInfo.Remove(id);
        pauseVotes.Remove(id);
        RefreshGroupPause();
        if (IsHost && downed.Count > 0 && DungeonGenerator.Instance != null) CheckAllDown();
    }

    static void MarkPlayerDown(int id, int mimic)
    {
        if (DungeonGenerator.Instance == null || !downed.Add(id)) return;
        deathInfo[id] = (mimic, Time.time);
        CheckAllDown();
    }

    static void ReviveEligiblePlayers(bool roomCleared)
    {
        if (downed.Count == 0) return;
        var dungeon = DungeonGenerator.Instance;
        foreach (int id in new List<int>(downed))
        {
            if (!deathInfo.TryGetValue(id, out var death)) continue;
            if (death.mimic != 0)
            {
                if (enemies.ContainsKey(death.mimic)) continue;
            }
            else if (!roomCleared && (dungeon == null || dungeon.AnyRoomFighting || Time.time - death.time < 4f))
                continue;
            downed.Remove(id);
            deathInfo.Remove(id);
            if (id == S.LocalId) ReviveLocal();
            else S.SendTo(id, NetProtocol.Frame(Msg.ReviveAll));
        }
    }

    static void ReviveLocal()
    {
        if (downedLocal == null) return;
        Spectate.Stop();
        if (lateSpawn) { lateSpawn = false; MoveNextToTeammate(downedLocal.transform); }
        downedLocal.Revive();
        downedLocal = null;
        NetToast.Show("Has tornat! Ànims!", 2f);
    }

    // =====================================================================
    //  BALES I ATACS DELS JUGADORS (visuals per als altres)
    // =====================================================================
    public static void LocalPellet(WeaponData weapon, Vector2 spawn, Vector2 dir, Vector2 end)
    {
        if (!Online || weapon == null) return;
        int from = S.LocalId;
        PvpMatch.Instance?.NoteShot(from);
        S.SendGame(NetProtocol.Frame(Msg.ShotFx, w =>
        {
            w.Write(from); w.Write(Token); w.Write(weapon.name); w.Write(spawn.x); w.Write(spawn.y); w.Write(dir.x); w.Write(dir.y); w.Write(end.x); w.Write(end.y);
        }));
    }

    public static void LocalSwing(WeaponData weapon, Vector2 aim, bool reverse)
    {
        if (!Online || weapon == null) return;
        int from = S.LocalId;
        S.SendGame(NetProtocol.Frame(Msg.SwingFx, w => { w.Write(from); w.Write(Token); w.Write(weapon.name); w.Write(aim.x); w.Write(aim.y); w.Write(reverse); }));
    }

    public static void LocalPunch(Vector2 point)
    {
        if (!Online) return;
        int from = S.LocalId;
        S.SendGame(NetProtocol.Frame(Msg.PunchFx, w => { w.Write(from); w.Write(Token); w.Write(point.x); w.Write(point.y); }));
    }

    public static WeaponData Weapon(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        if (weapons == null || (!weapons.ContainsKey(name) && Time.unscaledTime - weaponsRefreshed > 2f))
        {
            weapons = new Dictionary<string, WeaponData>();
            var catalog = Resources.Load<NetContentCatalog>("NetContent");
            if (catalog != null && catalog.weapons != null)
                foreach (var wd in catalog.weapons) if (wd != null) weapons[wd.name] = wd;
            foreach (var wd in Resources.FindObjectsOfTypeAll<WeaponData>()) if (wd != null && !weapons.ContainsKey(wd.name)) weapons[wd.name] = wd;
            weaponsRefreshed = Time.unscaledTime;
        }
        return weapons.TryGetValue(name, out var found) ? found : null;
    }

    static RemoteAvatar Avatar(int playerId)
    {
        foreach (var av in Object.FindObjectsByType<RemoteAvatar>(FindObjectsSortMode.None)) if (av.playerId == playerId) return av;
        return null;
    }

    // v1.7: el tret d'un bot, perquè el vegen tots els PCs
    public static void BotShot(int bot, WeaponData weapon, Vector2 spawn, Vector2 dir, Vector2 end)
    {
        if (!IsHost || weapon == null) return;
        S.SendAll(NetProtocol.Frame(Msg.ShotFx, w =>
        { w.Write(bot); w.Write(Token); w.Write(weapon.name); w.Write(spawn.x); w.Write(spawn.y); w.Write(dir.x); w.Write(dir.y); w.Write(end.x); w.Write(end.y); }));
        PlayShot(bot, weapon.name, spawn, dir, end);
    }

    static void PlayShot(int from, string weaponName, Vector2 spawn, Vector2 dir, Vector2 end)
    {
        PvpMatch.Instance?.NoteShot(from);
        var weapon = Weapon(weaponName); var av = Avatar(from);
        if (weapon == null || av == null) return;
        var body = av.GetComponent<SpriteRenderer>();
        var p = Projectile.Spawn(spawn, dir, weapon, av.transform, body != null ? body.sortingLayerID : 0, body != null ? body.sortingOrder + 1 : 0, end);
        if (p != null) p.cosmetic = true;
        WeaponSounds.Play(WeaponSounds.ShootClip(weapon), 0.25f);
    }

    static void PlaySwing(int from, string weaponName, Vector2 aim, bool reverse)
    {
        PvpMatch.Instance?.NoteShot(from);
        var weapon = Weapon(weaponName); var av = Avatar(from);
        if (weapon == null || av == null) return;
        NetSession.Instance.StartCoroutine(SwingArc(av, weapon, aim, reverse));
    }

    static IEnumerator SwingArc(RemoteAvatar av, WeaponData weapon, Vector2 aim, bool reverse)
    {
        var go = new GameObject("Arc de tall (company)");
        var line = go.AddComponent<LineRenderer>();
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.positionCount = 17; line.startWidth = 0.13f; line.endWidth = 0.03f;
        var body = av.GetComponent<SpriteRenderer>();
        if (body != null) { line.sortingLayerID = body.sortingLayerID; line.sortingOrder = body.sortingOrder + 3; }
        Color color = weapon.projectileColor;
        float arc = weapon.meleeRadial ? 360 : weapon.meleeArc;
        for (float t = 0; t < 0.16f; t += Time.deltaTime)
        {
            if (av == null) break;
            for (int i = 0; i < 17; i++)
            {
                float a = (reverse ? -1 : 1) * arc * (i / 16f - 0.5f) * Mathf.Deg2Rad;
                Vector2 d = new Vector2(aim.x * Mathf.Cos(a) - aim.y * Mathf.Sin(a), aim.x * Mathf.Sin(a) + aim.y * Mathf.Cos(a));
                line.SetPosition(i, av.transform.position + (Vector3)(d * weapon.range));
            }
            color.a = 1f - t / 0.16f; line.startColor = line.endColor = color;
            yield return null;
        }
        Object.Destroy(line.material); Object.Destroy(go);
    }

    public static void SampleLocal(PlayerMovement pm, NetPlayer me)
    {
        if (pm == null) return;
        var health = pm.GetComponent<PlayerHealth>();
        me.health = health != null ? health.currentHealth : 0;
        me.maxHealth = health != null ? health.maxHealth : 0;
        me.coins = RunState.Coins;
        var attack = pm.GetComponent<PlayerAttack>();
        if (attack == null) return;
        var a = attack.AimDirection;
        me.aim = (short)Mathf.RoundToInt(Mathf.Atan2(a.y, a.x) * Mathf.Rad2Deg);
        var wd = attack.CurrentWeapon;
        me.weapon = wd != null ? wd.name : "";
        me.shieldRaised = attack.ShieldIsUp;
        me.down = false;
    }

    public static bool AllyShieldBlocksLocal(Vector2 bulletPosition, Vector2 bulletVelocity)
    {
        if (!Online) return false;
        var local = S.Local;
        if (local == null) return false;
        Vector2 victim = new Vector2(local.x, local.y);
        double now = Time.realtimeSinceStartupAsDouble;
        foreach (var carrier in S.Players.Values)
        {
            if (carrier.id == S.LocalId || !carrier.shieldRaised || carrier.scene != Token ||
                now - carrier.lastPos > 0.6 || carrier.down) continue;
            Vector2 origin = new Vector2(carrier.x, carrier.y);
            float angle = carrier.aim * Mathf.Deg2Rad;
            Vector2 forward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 toVictim = victim - origin;
            float behind = Vector2.Dot(toVictim, forward);
            float lateralVictim = Mathf.Abs(forward.x * toVictim.y - forward.y * toVictim.x);
            if (behind > -0.15f || lateralVictim > 0.9f || toVictim.sqrMagnitude > 2.8f * 2.8f) continue;
            Vector2 toBullet = bulletPosition - origin;
            float front = Vector2.Dot(toBullet, forward);
            float lateralBullet = Mathf.Abs(forward.x * toBullet.y - forward.y * toBullet.x);
            if (front < 0.05f || front > 1.5f || lateralBullet > 0.8f || Vector2.Dot(bulletVelocity, forward) >= -0.05f) continue;
            return true;
        }
        return false;
    }

    // =====================================================================
    //  MISSATGES
    // =====================================================================
    // A l'amfitrio des d'un client
    public static void OnHost(NetPlayer from, Msg type, BinaryReader r)
    {
        if (from == null) return;
        if (GroupPaused && type is Msg.CreativeRequest or Msg.TurretPlaceReq or Msg.MineSpawnReq or
            Msg.MineRemoveReq or Msg.EnemyHitReq or Msg.HealReq or Msg.AmuletAction or Msg.ShopReq or
            Msg.ChestReq or Msg.ShotFx or Msg.SwingFx or Msg.PunchFx or Msg.PortalReq) return;
        switch (type)
        {
            case Msg.PauseVote:
            {
                int token = r.ReadInt32();
                bool paused = r.ReadBoolean();
                if (token == Token && from.scene == Token) SetPauseVote(from.id, paused);
                break;
            }
            case Msg.CreativeRequest:
            {
                int token = r.ReadInt32();
                byte action = r.ReadByte();
                string prefab = r.ReadString();
                var position = new Vector2(r.ReadSingle(), r.ReadSingle());
                if (token == Token && from.scene == Token && CanUseCreative(from.id) && CreativeMode.Instance != null)
                    CreativeMode.Instance.ApplyRequest(action, prefab, position, from.id);
                break;
            }
            case Msg.TurretPlaceReq:
            {
                int token = r.ReadInt32();
                var weapon = Weapon(r.ReadString());
                var position = new Vector2(r.ReadSingle(), r.ReadSingle());
                if (token != Token || weapon == null || weapon.special != SpecialKind.Turret ||
                    float.IsNaN(position.x) || float.IsNaN(position.y) ||
                    Vector2.Distance(position, new Vector2(from.x, from.y)) > 2f) break;
                ShowTurret(from.id, weapon, position);
                S.SendAll(TurretFrame(Msg.TurretPlaceFx, from.id, weapon, position));
                break;
            }
            case Msg.MineSpawnReq:
            {
                int token = r.ReadInt32(), id = r.ReadInt32(); string weaponName = r.ReadString();
                Vector2 position = new Vector2(r.ReadSingle(), r.ReadSingle()); var weapon = Weapon(weaponName);
                if (token != Token || id <= 0 || weapon == null || weapon.special != SpecialKind.Mine ||
                    float.IsNaN(position.x) || float.IsNaN(position.y) || float.IsInfinity(position.x) || float.IsInfinity(position.y) ||
                    Vector2.Distance(position, new Vector2(from.x, from.y)) > 2f ||
                    (TileNav.Ready() && !TileNav.CircleFree(position, 0.12f))) break;
                SpawnMineVisual(from.id, id, weaponName, position);
                S.SendAll(MineSpawnFrame(from.id, id, weaponName, position));
                break;
            }
            case Msg.MineRemoveReq:
            {
                int token = r.ReadInt32(), id = r.ReadInt32(); bool exploded = r.ReadBoolean();
                Vector2 requestedPosition = new Vector2(r.ReadSingle(), r.ReadSingle()); float requestedRadius = Mathf.Clamp(r.ReadSingle(), 0.25f, 8f);
                MineUnit known = null;
                foreach (var candidate in Object.FindObjectsByType<MineUnit>(FindObjectsSortMode.None))
                    if (candidate.NetworkOwner == from.id && candidate.NetworkId == id) { known = candidate; break; }
                if (token != Token || id <= 0 || known == null) break;
                Vector2 position = known.transform.position;
                float radius = Mathf.Clamp(known.BlastRadius, 0.25f, 8f);
                if (float.IsNaN(requestedPosition.x) || float.IsNaN(requestedPosition.y) || float.IsInfinity(requestedPosition.x) || float.IsInfinity(requestedPosition.y) || float.IsNaN(requestedRadius)) break;
                RemoveMineVisual(from.id, id); S.SendAll(MineRemoveFrame(from.id, id, exploded, position, radius));
                break;
            }
            case Msg.EnemyHitReq:
            {
                int id = r.ReadInt32(); int dmg = r.ReadInt32(); var kb = new Vector2(r.ReadSingle(), r.ReadSingle());
                var effect = (ProjectileEffect)r.ReadByte(); bool projectile = r.ReadBoolean();
                if (effect > ProjectileEffect.Chain) break;
                if (enemies.TryGetValue(id, out var h) && h != null && !h.IsDead)
                {
                    RunStats.HitBy = ""; // colp d'un company: compta com a mort, pero no per a l'arma de l'amfitrio
                    int damage = Mathf.Clamp(dmg, 0, 10000);
                    Vector2 knockback = Vector2.ClampMagnitude(kb, 40f);
                    RunAmulets.RemoteAttacker = from.id;
                    RunAmulets.LastHitFinal = -1;
                    Vector2 hitAt = h.transform.position;
                    try
                    {
                        if (projectile) h.TakeProjectileHit(damage, knockback, effect);
                        else h.TakeHit(damage, knockback);
                    }
                    finally { RunAmulets.RemoteAttacker = null; }
                    // El client només veu el mal de l'arma: li diem el mal real quan els amulets l'han canviat
                    int real = RunAmulets.LastHitFinal; RunAmulets.LastHitFinal = -1;
                    if (real >= 0 && real != damage)
                        S.SendTo(from.id, NetProtocol.Frame(Msg.CoopHitFx, w => { w.Write(Token); w.Write(hitAt.x); w.Write(hitAt.y); w.Write((short)Mathf.Clamp(real, 0, short.MaxValue)); }));
                    RunStats.HitBy = null;
                }
                break;
            }
            case Msg.HealReq:
            {
                int token = r.ReadInt32(); int target = r.ReadInt32();
                if (token != Token) break;
                if (target == S.LocalId) HealLocal();
                else S.SendTo(target, NetProtocol.Frame(Msg.HealAlly, w => w.Write(token)));
                break;
            }
            case Msg.AmuletAction:
            {
                int token = r.ReadInt32(); var action = (RunAmulets.Action)r.ReadByte(); int a = r.ReadInt32(), b = r.ReadInt32();
                if (token == Token && RunAmulets.Enabled && !RunAmulets.Apply(from.id, action, a, b))
                    S.SendTo(from.id, AmuletFrame(from.id));
                break;
            }
            case Msg.ShopReq:
            {
                int token = r.ReadInt32(); int kind = r.ReadInt32(); int slot = r.ReadInt32();
                if (token == Token) Shop.HostResolve(kind, slot, from.id);
                break;
            }
            case Msg.ChestReq:
            {
                int token = r.ReadInt32(); int key = r.ReadInt32();
                if (token != Token) break;
                int fid = from.id;
                var c = FindChest(key);
                if (c == null || !c.CanOpenNow) break;
                if (openedChests.Contains(key)) { S.SendTo(fid, NetProtocol.Frame(Msg.ChestOpened, w => { w.Write(token); w.Write(key); })); break; }
                openedChests.Add(key);
                Vector3? opener = from != null && S.Players.TryGetValue(fid, out var opening) ? new Vector3(opening.x, opening.y, 0f) : (Vector3?)null;
                c.OpenAsAuthority(opener, fid);
                S.SendTo(fid, NetProtocol.Frame(Msg.ChestGrant, w => { w.Write(token); w.Write(key); }));
                S.SendAllExcept(fid, NetProtocol.Frame(Msg.ChestOpened, w => { w.Write(token); w.Write(key); }));
                break;
            }
            case Msg.ShotFx:
            {
                r.ReadInt32(); int token = r.ReadInt32(); string wname = r.ReadString();
                var sp = new Vector2(r.ReadSingle(), r.ReadSingle()); var d = new Vector2(r.ReadSingle(), r.ReadSingle()); var e = new Vector2(r.ReadSingle(), r.ReadSingle());
                int fid = from.id;
                S.SendAllExcept(fid, NetProtocol.Frame(Msg.ShotFx, w => { w.Write(fid); w.Write(token); w.Write(wname); w.Write(sp.x); w.Write(sp.y); w.Write(d.x); w.Write(d.y); w.Write(e.x); w.Write(e.y); }));
                if (token == Token) PlayShot(fid, wname, sp, d, e);
                break;
            }
            case Msg.SwingFx:
            {
                r.ReadInt32(); int token = r.ReadInt32(); string wname = r.ReadString(); var a = new Vector2(r.ReadSingle(), r.ReadSingle()); bool rev = r.ReadBoolean();
                int fid = from.id;
                S.SendAllExcept(fid, NetProtocol.Frame(Msg.SwingFx, w => { w.Write(fid); w.Write(token); w.Write(wname); w.Write(a.x); w.Write(a.y); w.Write(rev); }));
                if (token == Token) PlaySwing(fid, wname, a, rev);
                break;
            }
            case Msg.PunchFx:
            {
                r.ReadInt32(); int token = r.ReadInt32(); var pt = new Vector2(r.ReadSingle(), r.ReadSingle());
                int fid = from.id;
                S.SendAllExcept(fid, NetProtocol.Frame(Msg.PunchFx, w => { w.Write(fid); w.Write(token); w.Write(pt.x); w.Write(pt.y); }));
                if (token == Token) Fx.Burst(pt, Color.white, 5, 2f);
                break;
            }
            case Msg.PlayerDown:
                if (r.ReadInt32() == Token) MarkPlayerDown(from.id, r.ReadInt32());
                break;
            case Msg.PvpSellReq:
            {
                int token = r.ReadInt32(), amount = r.ReadInt32();
                if (token == Token && PvpMatch.Instance != null) PvpMatch.Instance.ApplySale(from.id, amount);
                break;
            }
            case Msg.PvpHealReq:
            {
                int token = r.ReadInt32(); byte points = r.ReadByte(); float seconds = r.ReadSingle(); byte later = r.ReadByte(); float delay = r.ReadSingle();
                if (token == Token && PvpMatch.Instance != null) PvpMatch.Instance.ApplyHeal(from.id, points, seconds, later, delay);
                break;
            }
            case Msg.TurretShot: // d'un client: l'amfitrió la mostra i la reenvia als altres
            {
                int token = r.ReadInt32(); r.ReadInt32(); // el propietari és qui ho envia
                var a = new Vector2(r.ReadSingle(), r.ReadSingle()); var b = new Vector2(r.ReadSingle(), r.ReadSingle()); int tid = r.ReadInt32();
                if (token != Token) break;
                ShowTurretShot(from.id, a, b, tid);
                var relay = NetProtocol.Frame(Msg.TurretShot, w => { w.Write(Token); w.Write(from.id); w.Write(a.x); w.Write(a.y); w.Write(b.x); w.Write(b.y); w.Write(tid); });
                S.SendAllExcept(from.id, relay);
                break;
            }
            case Msg.FreePvpHitReq:
            {
                int token = r.ReadInt32(), target = r.ReadInt32(), damage = r.ReadInt32();
                FreePvp.OnHitRequest(from.id, token, target, damage);
                break;
            }
            case Msg.PvpHitReq:
            {
                int token = r.ReadInt32(), target = r.ReadInt32(), damage = r.ReadInt32();
                bool poison = r.ReadBoolean();
                if (token == Token && PvpMatch.Instance != null) PvpMatch.Instance.ApplyHit(from.id, target, damage, poison);
                break;
            }
            default: NetShared.OnHost(from, type, r); break;
            case Msg.PortalReq:
            {
                int token = r.ReadInt32();
                int direction = r.ReadInt32();
                if (Token == token && !downed.Contains(from.id) && S.Players.TryGetValue(from.id, out var peer) && peer.scene == token)
                    DungeonGenerator.Instance?.TryTravel(direction, new Vector2(peer.x, peer.y), 1.4f);
                break;
            }
            case Msg.EnemyMark:
            {
                // Un client acaba de carregar l'escena: li enviem tot el que ja ha passat
                int marker = r.ReadInt32(); int token = r.ReadInt32();
                if (marker != -1 || token != Token) break;
                int fid = from.id;
                if (DungeonGenerator.Instance != null) S.SendTo(fid, BossKeyFrame(token, DungeonGenerator.Instance.BossKeyOwner));
                if (RunAmulets.Enabled)
                    foreach (int id in S.Players.Keys) S.SendTo(fid, AmuletFrame(id));
                if (FreePvp.On) { S.SendTo(fid, FreePvp.StateFrame()); S.SendTo(fid, FreePvp.HpFrame()); }
                foreach (var entry in roomStates)
                    S.SendTo(fid, RoomStateFrame(token, entry.Key, entry.Value.state, entry.Value.arenaWave));
                foreach (var ch in extraChests) { var c = ch; S.SendTo(fid, NetProtocol.Frame(Msg.ChestSpawn, w => { w.Write(token); w.Write(c.rarity); w.Write(c.cell.x); w.Write(c.cell.y); })); }
                foreach (var key in openedChests) { int k = key; S.SendTo(fid, NetProtocol.Frame(Msg.ChestOpened, w => { w.Write(token); w.Write(k); })); }
                if (portalCell.HasValue) { var pc = portalCell.Value; S.SendTo(fid, NetProtocol.Frame(Msg.PortalSpawn, w => { w.Write(token); w.Write(pc.x); w.Write(pc.y); })); }
                foreach (var h in enemies.Values) if (h != null && !h.IsDead) S.SendTo(fid, SpawnFrame(h));
                NetShared.Resync(fid);
                S.LateArrivalReady(fid);
                break;
            }
        }
    }


    // ---------- Vareta curativa (v1.3.1) ----------
    public static void HealAlly(int targetId)
    {
        if (S == null || !Online) return;
        if (IsHost)
        {
            if (targetId == S.LocalId) HealLocal();
            else S.SendTo(targetId, NetProtocol.Frame(Msg.HealAlly, w => w.Write(Token)));
        }
        else S.SendToHost(NetProtocol.Frame(Msg.HealReq, w => { w.Write(Token); w.Write(targetId); }));
    }

    static void HealLocal()
    {
        var ph = Object.FindFirstObjectByType<PlayerHealth>();
        if (ph == null || ph.IsFull) return;
        ph.Heal(1);
        Fx.Text(ph.transform.position, "+1", new Color(0.45f, 1f, 0.45f));
        Fx.Burst(ph.transform.position, new Color(0.4f, 1f, 0.5f), 8, 2.5f);
    }
    // Al client des de l'amfitrio
    public static void ChainJump(Vector2 from, Vector2 to)
    {
        DrawChainJump(from, to);
        if (IsHost) S.SendAll(NetProtocol.Frame(Msg.ChainFx, w =>
        { w.Write(Token); w.Write(from.x); w.Write(from.y); w.Write(to.x); w.Write(to.y); }));
    }

    static void DrawChainJump(Vector2 from, Vector2 to)
    {
        Vector2 delta = to - from;
        var beam = Fx.MakeSprite("Raig de polsos", (from + to) * 0.5f, Fx.Disc, new Color(0.3f, 0.72f, 1f), "Enemy", 2);
        beam.transform.localScale = new Vector3(delta.magnitude, 0.09f, 1f);
        beam.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        Object.Destroy(beam.gameObject, 0.15f);
    }

    public static void ReturnThroughDoor(int id, Vector2 position)
    {
        if (IsHost)
            S.SendTo(id, NetProtocol.Frame(Msg.DoorReturn, w =>
            {
                w.Write(Token);
                w.Write(position.x);
                w.Write(position.y);
            }));
    }

    public static void OnClient(Msg type, BinaryReader r)
    {
        var gen = DungeonGenerator.Instance;
        switch (type)
        {
            case Msg.DoorReturn:
            {
                int token = r.ReadInt32();
                var position = new Vector2(r.ReadSingle(), r.ReadSingle());
                if (token == Token) gen?.ReturnLocalThroughDoor(position);
                break;
            }
            case Msg.PauseState:
            {
                int token = r.ReadInt32();
                bool paused = r.ReadBoolean();
                if (token == Token) GroupPaused = paused;
                break;
            }
            case Msg.CreativePermission:
            {
                int token = r.ReadInt32();
                bool allow = r.ReadBoolean();
                if (token == Token && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == CreativeMode.Scene)
                {
                    if (allow) creativeAllowed.Add(S.LocalId); else creativeAllowed.Remove(S.LocalId);
                    CreativeMode.RefreshPermission();
                }
                break;
            }
            case Msg.TurretPlaceFx:
            {
                int token = r.ReadInt32(), owner = r.ReadInt32();
                var weapon = Weapon(r.ReadString());
                var position = new Vector2(r.ReadSingle(), r.ReadSingle());
                if (token == Token) ShowTurret(owner, weapon, position);
                break;
            }
            case Msg.PvpState:
                if (PvpMatch.Instance != null) PvpMatch.Instance.ReadState(r);
                break;
            case Msg.PvpHurt:
            {
                int token = r.ReadInt32();
                var position = new Vector2(r.ReadSingle(), r.ReadSingle());
                int dealt = r.ReadByte();
                if (token == Token && PvpMatch.Active) PvpMatch.ShowPoisonNumber(position, dealt);
                break;
            }
            case Msg.TurretShot: // de l'amfitrió (o reenviada per ell)
            {
                int token = r.ReadInt32(), owner = r.ReadInt32();
                var a = new Vector2(r.ReadSingle(), r.ReadSingle()); var b = new Vector2(r.ReadSingle(), r.ReadSingle()); int tid = r.ReadInt32();
                if (token == Token) ShowTurretShot(owner, a, b, tid);
                break;
            }
            case Msg.FreePvpHp:
            {
                int token = r.ReadInt32();
                FreePvp.OnHp(token, r);
                break;
            }
            case Msg.FreePvpState:
            {
                int token = r.ReadInt32(); bool on = r.ReadBoolean();
                if (token == Token) FreePvp.OnState(on);
                break;
            }
            case Msg.CoopHitFx:
            {
                int token = r.ReadInt32(); var at = new Vector2(r.ReadSingle(), r.ReadSingle()); int real = r.ReadInt16();
                if (token == Token) { AmuletHitFxCount++; Fx.Text((Vector3)at + Vector3.up * .45f, real.ToString(), UIKit.Gold, 4.5f); }
                break;
            }
            case Msg.PvpHitFx:
            {
                int token = r.ReadInt32(); byte kind = r.ReadByte();
                var at = new Vector2(r.ReadSingle(), r.ReadSingle()); int value = r.ReadInt16();
                if (token == Token && PvpMatch.Instance != null) PvpMatch.Instance.ShowHitFx(kind, at, value);
                break;
            }
            case Msg.PvpAmulet:
            {
                int token = r.ReadInt32(); var amulet = (Amulet)r.ReadByte(); string text = r.ReadString();
                if (token == Token && PvpMatch.Instance != null) PvpMatch.Instance.ShowAmuletProc(amulet, text);
                break;
            }
            case Msg.TurretHp:
            {
                int token = r.ReadInt32(), owner = r.ReadInt32(), health = r.ReadInt32();
                if (token == Token) ApplyTurretHealth(owner, health);
                break;
            }
            case Msg.MineSpawnFx:
            {
                int token = r.ReadInt32(), owner = r.ReadInt32(), id = r.ReadInt32(); string weapon = r.ReadString();
                Vector2 position = new Vector2(r.ReadSingle(), r.ReadSingle());
                if (token == Token) SpawnMineVisual(owner, id, weapon, position);
                break;
            }
            case Msg.MineRemoveFx:
            {
                int token = r.ReadInt32(), owner = r.ReadInt32(), id = r.ReadInt32(); bool exploded = r.ReadBoolean();
                Vector2 position = new Vector2(r.ReadSingle(), r.ReadSingle()); float radius = Mathf.Clamp(r.ReadSingle(), 0.25f, 8f);
                if (token == Token) { RemoveMineVisual(owner, id); if (exploded && owner != S.LocalId) Fx.ExplodeVisual(position, radius); }
                break;
            }
            case Msg.ClearEnemyBullets:
            {
                int token = r.ReadInt32();
                if (token == Token) EnemyBullet.ClearAll();
                break;
            }
            case Msg.MobSound:
            {
                int token = r.ReadInt32(); string sound = r.ReadString();
                var position = new Vector2(r.ReadSingle(), r.ReadSingle()); float volume = r.ReadSingle();
                if (token == Token) MobSounds.PlayLocal(sound, position, volume);
                break;
            }
            case Msg.EnemySpawn:
            {
                int token = r.ReadInt32();
                var s = new PendingSpawn { id = r.ReadInt32(), key = r.ReadString(), pos = new Vector2(r.ReadSingle(), r.ReadSingle()), scale = r.ReadSingle(), hp = r.ReadInt32(), maxHp = r.ReadInt32(), until = Time.unscaledTime + 4f };
                if (token != Token) break;
                if (!SpawnProxy(s)) pendingSpawns.Add(s); // l'escena encara s'esta preparant: ho tornem a provar
                break;
            }
            case Msg.EnemySnap:
            {
                int token = r.ReadInt32(); int n = r.ReadInt16();
                for (int i = 0; i < n; i++)
                {
                    int id = r.ReadInt32(); float x = r.ReadSingle(), y = r.ReadSingle(); int hp = r.ReadInt32(); bool flip = r.ReadBoolean();
                    var col = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte()); float scale = r.ReadSingle();
                    bool hasVisual = r.ReadBoolean();
                    byte vstate = 0; Vector2 vaim = default, vface = default;
                    if (hasVisual)
                    {
                        vstate = r.ReadByte();
                        vaim = new Vector2(r.ReadSingle(), r.ReadSingle()); vface = new Vector2(r.ReadSingle(), r.ReadSingle());
                    }
                    if (token != Token || !enemies.TryGetValue(id, out var h) || h == null) continue;
                    var proxy = h.GetComponent<NetEnemyProxy>();
                    if (proxy != null) { proxy.target = new Vector2(x, y); proxy.flip = flip; proxy.scale = scale; if (!proxy.color.Equals(col)) { proxy.color = col; var psr = h.GetComponent<SpriteRenderer>(); if (psr != null) psr.color = col; } }
                    var v140p = h.GetComponent<EnemyV140>();
                    if (hasVisual && v140p != null) v140p.ApplyVisualState(vstate, vaim, vface);
                    h.currentHealth = hp;
                }
                break;
            }
            case Msg.EnemyDie:
            {
                int id = r.ReadInt32();
                if (enemies.TryGetValue(id, out var h)) { enemies.Remove(id); if (h != null) h.NetDie(); }
                break;
            }
            case Msg.EnemyMark:
            {
                int token = r.ReadInt32(); var p = new Vector2(r.ReadSingle(), r.ReadSingle());
                if (token == Token) NetSession.Instance.StartCoroutine(Mark(p));
                break;
            }
            case Msg.AmuletState:
            {
                int token = r.ReadInt32();
                if (token == Token && (gen != null || RunAmulets.FreeMap)) RunAmulets.Read(r);
                break;
            }
            case Msg.BossKeyState:
            {
                int token = r.ReadInt32(); int owner = r.ReadInt32(); float keyX = r.ReadSingle(), keyY = r.ReadSingle();
                if (token == Token && gen != null) gen.NetBossKeyState(owner, new Vector3(keyX, keyY));
                break;
            }
            case Msg.RoomState:
            {
                int token = r.ReadInt32(); int index = r.ReadInt32(); int state = r.ReadInt32(); int arenaWave = r.ReadInt32();
                if (token == Token && gen != null)
                {
                    gen.NetRoomState(index, state, arenaWave);
                    if (arenaWave <= 1) RoomEvents++;
                }
                break;
            }
            case Msg.ChestSpawn:
            {
                int token = r.ReadInt32(); int rarity = r.ReadInt32(); var cell = new Vector2Int(r.ReadInt32(), r.ReadInt32());
                if (token == Token && gen != null) gen.NetSpawnChest(rarity, cell);
                else if (token == Token) CreativeMode.CreateChest(rarity, cell); // mapa lliure: cofre del Creatiu (cel·la = posicio x4)
                break;
            }
            case Msg.ShopSold:
            {
                int token = r.ReadInt32(); int kind = r.ReadInt32(); int slot = r.ReadInt32(); int buyer = r.ReadInt32();
                if (token == Token) Shop.OnSold(kind, slot, buyer);
                break;
            }
            case Msg.ZoneFx:
            {
                int token = r.ReadInt32(); byte style = r.ReadByte(); var p = new Vector2(r.ReadSingle(), r.ReadSingle());
                if (token == Token && style <= (byte)HazardZone.Style.BossBomb) HazardZone.Create((HazardZone.Style)style, p);
                break;
            }
            case Msg.ChestClear:
            {
                int token = r.ReadInt32();
                if (token == Token && gen == null) CreativeMode.DestroyAllChests(); // sols al mapa lliure
                break;
            }
            case Msg.ChestOpened:
            {
                int token = r.ReadInt32(); int key = r.ReadInt32();
                if (token != Token) break;
                pendingChests.Remove(key);
                openedChests.Add(key);
                var c = FindChest(key); if (c != null) c.NetMarkOpened();
                break;
            }
            case Msg.ChestGrant:
            {
                int token = r.ReadInt32(); int key = r.ReadInt32();
                if (token != Token) break;
                pendingChests.Remove(key);
                if (!openedChests.Add(key)) break;
                var c = FindChest(key); if (c != null) c.NetGrantOpen(dropLoot: false);
                break;
            }
            case Msg.HealAlly:
            {
                int token = r.ReadInt32();
                if (token == Token) HealLocal();
                break;
            }
            case Msg.ChainFx:
            {
                int token = r.ReadInt32();
                Vector2 start = new Vector2(r.ReadSingle(), r.ReadSingle());
                Vector2 end = new Vector2(r.ReadSingle(), r.ReadSingle());
                if (token == Token) DrawChainJump(start, end);
                break;
            }
            case Msg.PortalSpawn:
            {
                int token = r.ReadInt32(); var cell = new Vector2Int(r.ReadInt32(), r.ReadInt32());
                if (token == Token && gen != null) gen.NetSpawnPortal(cell);
                break;
            }
            case Msg.Hurt:
            {
                int dmg = r.ReadInt32(), mimic = r.ReadInt32();
                var ph = Object.FindFirstObjectByType<PlayerHealth>();
                if (ph != null) ApplyPlayerDamage(ph, dmg, mimic);
                HurtsReceived++;
                break;
            }
            case Msg.NextFloorAll:
            {
                int token = r.ReadInt32();
                int floor = r.ReadInt32();
                if (token == Token && gen != null) gen.NetNextFloor(floor);
                break;
            }
            case Msg.GameOverAll: if (gen != null) gen.NetGameOver(); break;
            case Msg.RestartRun:
                S.Seed = r.ReadInt32();
                if (gen != null) gen.RestartRun();
                break;
            case Msg.ReviveAll: ReviveLocal(); break;
            case Msg.BulletFx:
            {
                int token = r.ReadInt32(); var p = new Vector2(r.ReadSingle(), r.ReadSingle()); var v = new Vector2(r.ReadSingle(), r.ReadSingle());
                int dmg = r.ReadInt32(); float scale = r.ReadSingle(); bool hasTint = r.ReadBoolean(); var c = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                bool overHazardousLiquid = r.ReadBoolean();
                float flightTime = r.ReadSingle(); var appearance = (EnemyBullet.Appearance)r.ReadByte();
                if (token == Token) EnemyBullet.Fire(p, v, v.magnitude, dmg, null, scale, hasTint ? c : (Color?)null, overHazardousLiquid, flightTime, appearance);
                break;
            }
            case Msg.ExplodeFx:
            {
                int token = r.ReadInt32(); var p = new Vector2(r.ReadSingle(), r.ReadSingle()); float radius = r.ReadSingle();
                if (token == Token) Fx.ExplodeVisual(p, radius);
                break;
            }
            case Msg.ShotFx:
            {
                int from = r.ReadInt32(); int token = r.ReadInt32(); string wname = r.ReadString();
                var sp = new Vector2(r.ReadSingle(), r.ReadSingle()); var d = new Vector2(r.ReadSingle(), r.ReadSingle()); var e = new Vector2(r.ReadSingle(), r.ReadSingle());
                if (token == Token) PlayShot(from, wname, sp, d, e);
                break;
            }
            case Msg.SwingFx:
            {
                int from = r.ReadInt32(); int token = r.ReadInt32(); string wname = r.ReadString(); var a = new Vector2(r.ReadSingle(), r.ReadSingle()); bool rev = r.ReadBoolean();
                if (token == Token) PlaySwing(from, wname, a, rev);
                break;
            }
            default: NetShared.OnClient(type, r); break;
            case Msg.PunchFx:
            {
                r.ReadInt32(); int token = r.ReadInt32(); var pt = new Vector2(r.ReadSingle(), r.ReadSingle());
                if (token == Token) Fx.Burst(pt, Color.white, 5, 2f);
                break;
            }
        }
    }

    static IEnumerator Mark(Vector2 pos)
    {
        SpriteRenderer mark = Fx.MakeSprite("Avis enemic", pos, Fx.Disc, new Color(1f, 0.25f, 0.3f, 0.5f), "Shadows", 5);
        float t = 0f;
        while (t < 0.7f && mark != null)
        {
            mark.transform.localScale = Vector3.one * Mathf.Lerp(0.2f, 0.9f, t / 0.7f);
            t += Time.deltaTime;
            yield return null;
        }
        if (mark != null) Object.Destroy(mark.gameObject);
    }

    // =====================================================================
    //  CADA FOTOGRAMA (el crida NetCoopRunner)
    // =====================================================================
    static float nextSnap;
    public static void Tick()
    {
        NetShared.Tick();
        TickCoop();
    }

    static void TickCoop()
    {
        if (IsHost && !GroupPaused) ReviveEligiblePlayers(false);

        if (!Online) return;
        if (IsClient && pendingSpawns.Count > 0)
            for (int i = pendingSpawns.Count - 1; i >= 0; i--)
                if (SpawnProxy(pendingSpawns[i]) || Time.unscaledTime > pendingSpawns[i].until) pendingSpawns.RemoveAt(i);

        if (IsHost && Time.unscaledTime >= nextSnap)
        {
            nextSnap = Time.unscaledTime + 1f / 15f;
            var alive = new List<EnemyHealth>();
            var dead = new List<int>();
            foreach (var kv in enemies) { if (kv.Value == null) dead.Add(kv.Key); else if (!kv.Value.IsDead) alive.Add(kv.Value); }
            foreach (var id in dead) enemies.Remove(id);
            if (alive.Count == 0) return;
            int token = Token;
            S.SendAll(NetProtocol.Frame(Msg.EnemySnap, w =>
            {
                w.Write(token); w.Write((short)alive.Count);
                foreach (var h in alive)
                {
                    var p = h.transform.position; var sr = h.GetComponent<SpriteRenderer>();
                    w.Write(h.netId); w.Write(p.x); w.Write(p.y); w.Write(h.currentHealth); w.Write(sr != null && sr.flipX);
                    Color32 col = sr != null ? (Color32)sr.color : new Color32(255, 255, 255, 255);
                    w.Write(col.r); w.Write(col.g); w.Write(col.b); w.Write(col.a); w.Write(h.transform.localScale.x);
                    var v140 = h.GetComponent<EnemyV140>();
                    w.Write(v140 != null);
                    if (v140 != null)
                    {
                        w.Write(v140.VisualState);
                        w.Write(v140.Aim.x); w.Write(v140.Aim.y); w.Write(v140.Facing.x); w.Write(v140.Facing.y);
                    }
                }
            }));
        }
    }

    // Per a les proves automatiques
    public static int EnemyCount { get { int n = 0; foreach (var h in enemies.Values) if (h != null && !h.IsDead) n++; return n; } }
    public static IEnumerable<EnemyHealth> Enemies => enemies.Values;
    public static EnemyHealth FindEnemy(int id) => enemies.TryGetValue(id, out var enemy) ? enemy : null;
    public static bool IsChestOpenedForAll(int key) => openedChests.Contains(key);
    public static int RoomEvents, HurtsReceived;
    public static int DownedCount => downed.Count;
    public static bool IsDown(int playerId) => downed.Contains(playerId);
}

public class NetCoopRunner : MonoBehaviour
{
    void Awake() { SceneManager.sceneLoaded += (s, m) => NetCoop.OnSceneLoaded(); }
    void Update() { NetCoop.Tick(); }
}

// Copia d'un enemic al PC d'un client: llisca cap a la posicio que diu l'amfitrio.
public class NetEnemyProxy : MonoBehaviour
{
    public Vector2 target;
    public bool flip;
    public Color32 color = new Color32(255, 255, 255, 255);
    public float scale = -1;
    SpriteRenderer sr;
    Rigidbody2D rb;
    void Start() { sr = GetComponent<SpriteRenderer>(); rb = GetComponent<Rigidbody2D>(); }
    void Update()
    {
        Vector2 p = transform.position;
        Vector2 next = (target - p).sqrMagnitude > 9f ? target : Vector2.Lerp(p, target, 1f - Mathf.Exp(-15f * Time.deltaTime));
        if (rb != null) rb.position = next;
        transform.position = new Vector3(next.x, next.y, transform.position.z);
        if (sr != null) sr.flipX = flip;
        if (scale > 0) transform.localScale = new Vector3(scale, Mathf.Abs(scale) * Mathf.Sign(transform.localScale.y), transform.localScale.z);
    }
}
