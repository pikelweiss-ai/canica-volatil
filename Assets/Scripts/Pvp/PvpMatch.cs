using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// v1.7 (pilot): una partida PvP. L'AMFITRIÓ porta la vida (100), les bases, les banderes, la zona i
// el guanyador, i ho envia a tots 10 vegades per segon. Cada PC només diu «he colpejat X».
public class PvpMatch : MonoBehaviour
{
    public const int MaxHealth = 100, NexusMaxHealth = 1500, FlagsToWin = 3; // nexe: uns 25 s de foc lliure d'un atacant
    // v1.7.1: la zona del battle royale torna a ser un sol cercle cap al centre (com a la 1.7), però més ràpida:
    // comença als 30 s i acaba de tancar-se als 180 s (abans 45 s i 285 s)
    public const float RespawnTime = 4f, CountdownTime = 3f, ZoneStart = 30f, ZoneShrink = 150f, ZoneFinalRadius = 3.5f;
    const float DamageScale = 5f, MaxDamagePerSecond = 50f, FlagReturnTime = 8f;
    // Fases: quan comencen, quant dura el tancament, el radi al qual arriben (vegades el radi inicial) i el mal per segon fora de la zona
    static readonly float[] PhaseStart = { ZoneStart }, PhaseShrink = { ZoneShrink }, PhaseDamage = { 6f };
    static readonly float[] PhaseRadius = { -1f }; // -1: el radi final (ZoneFinalRadius)
    public const float ZoneStartRadiusFactor = .75f;          // radi inicial = això per l'ample del mapa
    public const int TurretIdBase = 100000;                    // diana de la torreta d'un jugador: TurretIdBase + el seu id

    public enum Phase : byte { Countdown, Playing, Ended }

    public class Fighter
    {
        public int id, team, health = MaxHealth, kills;
        public bool alive = true;
        public float respawn, zoneCarry, budgetAt, budget = MaxDamagePerSecond;
        public float speedUntil, damageUntil;       // quan s'acaben (l'amfitrió ho decidix i envia el temps que queda)
        public bool fast, strong; public int shield; // el que saben tots
        public int coins, earned;                    // monedes de la partida: les que té i les que ha guanyat
        public int place;                            // només a l'amfitrió: posició en què s'ha quedat al battle royale (2 = va ser l'últim eliminat)
        public int hurtTally, nexusTally;            // només a l'amfitrió: mal encara no pagat
        internal readonly List<(int attacker, float nextTick, int ticks)> spores = new();
        internal readonly List<(float nextTick, int ticks)> matcha = new();
        public int hits, procs; public float healAt, poisonUntil, poisonCarry, regenAt; public int poisonBy, regenPoints; // només a l'amfitrió
    }
    class FlagState { public int carrier; public Vector2 home, position; public float returnAt; public bool atBase = true; public SpriteRenderer view; }
    class Orb { public Vector2 position; public int kind; public bool active = true; public float respawnAt; public SpriteRenderer view, shadow; public HealPickup heal; }
    // Cures: cada cor de la cura val 15 de vida (poma 15, bena 30, poció 45, farmaciola 75 · Lean 15 + velocitat)
    public const int HealPerHeart = 15, MaxHeal = 75;
    public const int MatchaLife = 30;
    const int MatchaTicks = 5;
    const float MatchaTickDelay = .6f;
    public static int HealPoints(HealItem item) => Mathf.Min(MaxHeal, item.healAmount * HealPerHeart);
    static int MaxOf(Fighter f) => RunAmulets.PvpMaxHealth(f.id);
    public int MissingHearts => Local == null ? 0 : Mathf.CeilToInt(Mathf.Max(0, MaxOf(Local) - Local.health) / (float)HealPerHeart);
    public const float MagnetReach = 1.6f;
    // Monedes (Docs/Consell/2026-11-29-preus)
    public const int KillCoins = 12, HurtPerCoin = 20, NexusPerCoin = 30, CaptureCoins = 25, ReturnCoins = 6, ChestCoins = 8, PowerCoins = 2, WinCoins = 20, MaxBankCoins = 100, SecondPlaceCoins = 10, ThirdPlaceCoins = 5; // v1.7.1: al battle royale també paguen la 2a i la 3a posició

    static void Award(Fighter f, int amount)
    {
        if (f == null || amount <= 0) return;
        f.coins += amount; f.earned += amount;
    }

    public bool TryPay(int id, int price)
    {
        if (!Host || !fighters.TryGetValue(id, out var f) || price < 0 || f.coins < price) return false;
        f.coins -= price;
        return true;
    }

    // El jugador local ha venut una cosa a la màquina
    public void Sold(int amount)
    {
        if (Host) ApplySale(Me, amount);
        else S.SendToHost(NetProtocol.Frame(Msg.PvpSellReq, w => { w.Write(NetSession.SceneToken()); w.Write(amount); }));
    }

    public void ApplySale(int id, int amount)
    {
        if (Host && fighters.TryGetValue(id, out var f)) f.coins += Mathf.Clamp(amount, 0, 60);
    }

    public void BuyAmulet(int id, Amulet amulet)
    {
        if (!Host || !fighters.TryGetValue(id, out var f)) return;
        int before = MaxOf(f);
        RunAmulets.Buy(id, amulet);
        if (f.alive) f.health = Mathf.Clamp(f.health + Mathf.Max(0, MaxOf(f) - before), 1, MaxOf(f));
    }

    bool banked;
    // En acabar, el que has guanyat va al total per a cosmètics (com a molt 100 per partida)
    void BankCoins()
    {
        if (banked || State != Phase.Ended || Local == null) return;
        banked = true;
        if (System.Environment.CommandLine.Contains("-canicaBot")) return; // les proves no toquen les monedes guardades
        int kept = Mathf.Min(MaxBankCoins, Local.earned);
        if (kept <= 0) return;
        CoinBank.Add(kept);
        PlayerPrefs.Save();
        notice = "<size=45%>+" + kept + " monedes al teu total</size>"; noticeUntil = Time.time + 20f;
    }
    readonly System.Random loot = new System.Random();
    readonly List<Amulet> knownAmulets = new List<Amulet>();
    string notice; float noticeUntil;
    // Potenciadors: 0 cura · 1 velocitat · 2 més mal · 3 escut
    public const float SpeedBoost = 1.3f, SpeedTime = 7f, DamageBoost = 1.35f, DamageTime = 8f;
    public const int ShieldAmount = 40;
    static readonly Color[] ItemColors = { new Color(.4f, 1f, .5f), new Color(.35f, .9f, 1f), new Color(1f, .5f, .22f), new Color(1f, .88f, .35f) };

    public static PvpMatch Instance { get; private set; }
    public static bool Active => Instance != null;
    // Durant el compte enrere (3, 2, 1) tots quiets: ni moure's ni disparar. Es pot apuntar i triar arma.
    public static bool Frozen => Instance != null && Instance.State == Phase.Countdown;

    public RoomMode Mode { get; private set; }
    public Phase State { get; private set; } = Phase.Countdown;
    public int Winner { get; private set; } = -1;  // battle royale: id del jugador · equips: 0 blau, 1 roig
    public float Clock { get; private set; } = CountdownTime;
    public float PlayTime { get; private set; }
    public Vector2 ZoneCentre { get; private set; }
    public float ZoneRadius { get; private set; }
    public readonly int[] NexusHealth = { NexusMaxHealth, NexusMaxHealth };
    const int NexusShieldStep = 500;
    const float NexusShieldDuration = 5f;
    readonly float[] nexusShieldUntil = new float[2];
    readonly SpriteRenderer[] nexusShields = new SpriteRenderer[2];
    static Sprite nexusShieldSprite;

    public float NexusShieldLeft(int team) => Mathf.Max(0f, nexusShieldUntil[team] - PlayTime);
    internal bool IsShieldedNexus(int id) => Mode == RoomMode.Nexus && id is -1 or -2 && NexusShieldLeft(-id - 1) > 0f;
    public readonly int[] Score = { 0, 0 };
    readonly Dictionary<int, Fighter> fighters = new Dictionary<int, Fighter>();
    public IReadOnlyDictionary<int, Fighter> Fighters => fighters;
    readonly FlagState[] flags = new FlagState[2];
    readonly List<Orb> orbs = new List<Orb>();
    // v1.7.1 · 1 contra 1: abans de la ronda 1 hi ha una PREPARACIÓ dins de la partida (armes i loot a terra). L'amfitrió la tanca.
    public bool Prep { get; private set; }
    public bool LootOn { get; private set; } = true;
    public int ActiveOrbs { get { int n = 0; foreach (var orb in orbs) if (orb.active && orb.kind != 0) n++; return n; } }
    float prepFor;
    const float PrepMax = 300f, DuelStartTime = 5f;

    int participants;

    public static readonly Color[] TeamColors = { new Color(.35f, .65f, 1f), new Color(1f, .38f, .35f) };

    static NetSession S => NetSession.Instance;
    bool Host => NetSession.IsHost;
    int Me => S.LocalId;
    bool Teams => Mode != RoomMode.BattleRoyale;
    public bool Solo => participants < 2;
    public Fighter Local => fighters.TryGetValue(Me, out var f) ? f : null;
    // Al battle royale cada jugador és un «equip» (0, 1, 2...) i no hi ha banderes
    public int CarrierOf(int team) => team >= 0 && team < flags.Length && flags[team] != null ? flags[team].carrier : 0;
    public Vector2 FlagPosition(int team) => flags[team] != null ? flags[team].position : Vector2.zero;

    PlayerHealth player;
    bool localDead, loadoutGiven;
    float nextSend, endedAt;
    PvpBots bots;
    public PvpBots Bots => bots;
    PvpZoneView zoneView;
    public PvpZoneView ZoneView => zoneView;
    PvpMiniMap miniMap;
    public PvpMiniMap MiniMap => miniMap;
    RectTransform topPanel, lifeBar;
    int barPosition = -1;
    readonly NexusView[] nexusViews = new NexusView[2];
    readonly TextMeshPro[] nexusLabels = new TextMeshPro[2];
    const float NexusBarWidth = 2.3f;
    readonly SpriteRenderer[] nexusFill = new SpriteRenderer[2], nexusGhost = new SpriteRenderer[2];
    readonly float[] nexusShown = { 1f, 1f };
    readonly RectTransform[] hudNexusFill = new RectTransform[2];
    readonly TextMeshProUGUI[] hudNexusText = new TextMeshProUGUI[2];
    readonly Dictionary<int, SpriteRenderer> shieldBars = new Dictionary<int, SpriteRenderer>();
    readonly Dictionary<int, (SpriteRenderer back, SpriteRenderer fill, SpriteRenderer ring)> bars = new Dictionary<int, (SpriteRenderer, SpriteRenderer, SpriteRenderer)>();
    readonly Dictionary<int, int> shownHealth = new Dictionary<int, int>();

    GameObject canvas;
    TextMeshProUGUI title, info, healthText, shieldText, banner, aliveText, killsText, zoneText;
    RectTransform healthFill, shieldFill, shieldValue;
    HudHitFlash lifeFlash;       // parpelleig en rebre mal (v1.7.1)
    int lastLifeSeen = -1;
    const float LifeBarWidth = 296f, ShortLifeBarWidth = 214f; // davall del nom és més curta
    float lifeFillWidth = LifeBarWidth - 8f;
    PvpEffects effects;                                         // icones dels potenciadors actius
    UIKit.UIButton lobbyButton;

    public static void Create(RoomMode mode)
    {
        if (Instance != null) return;
        var go = new GameObject("Partida PvP");
        Instance = go.AddComponent<PvpMatch>();
        Instance.Mode = mode;
        Instance.Setup();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (canvas != null) Destroy(canvas);
    }

    public static Vector2 MapCentre(Vector2Int size) => World(Vector2Int.zero) + new Vector2(size.x - 1, size.y - 1) * .5f;

    public static Vector2 World(Vector2Int cell)
    {
        var gen = DungeonGenerator.Instance;
        return gen != null ? (Vector2)gen.ground.GetCellCenterWorld(new Vector3Int(cell.x, cell.y, 0)) : (Vector2)cell + Vector2.one * .5f;
    }

    // Els equips s'alternen per ordre d'entrada: 1r blau, 2n roig, 3r blau...
    void SyncFighters()
    {
        var ids = new List<int>(S.Players.Keys);
        ids.Sort();
        for (int i = 0; i < ids.Count; i++)
        {
            if (!fighters.ContainsKey(ids[i])) fighters[ids[i]] = new Fighter { id = ids[i], team = i };
            if (Mode != RoomMode.BattleRoyale) fighters[ids[i]].team = S.Players[ids[i]].team; // l'equip triat abans de començar
        }
        participants = Mathf.Max(participants, ids.Count);
    }

    public int SlotOf(Fighter me)
    {
        var ids = new List<int>(fighters.Keys);
        ids.Sort();
        int slot = 0;
        foreach (int id in ids)
        {
            if (id == me.id) break;
            if (!Teams || fighters[id].team == me.team) slot++;
        }
        return slot;
    }

    void Setup()
    {
        if (Host) SyncFighters();
        else SyncFighters();
        var size = PvpArena.Size;
        // v1.7.1: el mig exacte del mapa. Abans era el centre de la casella size/2, que als mapes de mida parella (54, 60...) cau mitja casella cap amunt i a la dreta
        ZoneCentre = MapCentre(size);
        ZoneRadius = size.x * ZoneStartRadiusFactor;
        PlanZone(size);
        if (Host && S.BotCount > 0) bots = PvpBots.Attach(this);
        BuildHud();
        if (Mode == RoomMode.BattleRoyale) BuildZone();
        if (Mode == RoomMode.Nexus) for (int t = 0; t < 2; t++) BuildNexus(t);
        if (Mode == RoomMode.Flag)
            for (int t = 0; t < 2; t++)
            {
                var home = World(PvpArena.FlagCell(t));
                var pad = Fx.MakeSprite("Base de bandera", home, Fx.Disc, new Color(TeamColors[t].r, TeamColors[t].g, TeamColors[t].b, .3f), "Player", 0);
                pad.transform.localScale = Vector3.one * 1.5f; pad.transform.SetParent(transform, true);
                var view = Fx.MakeSprite("Bandera", home, FlagSprite(), TeamColors[t], "Player", 11);
                view.transform.SetParent(transform, true);
                flags[t] = new FlagState { home = home, position = home, view = view };
            }
        // Cures a terra (+35). Posicions fixes per a tots; l'amfitrió decidix qui les agafa.
        foreach (var spot in PvpArena.Current.items)
        {
            var position = World(new Vector2Int(spot.x, spot.y));
            // Les cures són objectes de veritat que van a la bossa (els posa l'amfitrió). Al battle royale ixen dels cofres.
            if (spot.z == 0) { if (Mode != RoomMode.BattleRoyale) orbs.Add(new Orb { position = position, kind = 0, active = false }); continue; }
            var view = Fx.MakeSprite("Potenciador PvP", position, ItemSprite(spot.z), Color.white, "Player", 3);
            view.transform.localScale = Vector3.one * ItemGraphics.WorldScale(view.sprite, .75f);
            view.transform.SetParent(transform, true);
            view.sortingOrder = -1500; // a terra: sempre davall dels jugadors
            var shadow = Fx.MakeSprite("Ombra del potenciador", position + Vector2.down * .3f, ItemGraphics.RoundShadow, new Color(0f, 0f, 0f, .45f), "Shadows", 1);
            shadow.transform.SetParent(transform, true);
            shadow.transform.localScale = Vector3.one * .78f;
            orbs.Add(new Orb { position = position, view = view, shadow = shadow, kind = spot.z });
        }
        Prep = Mode == RoomMode.Duel;
        if (Mode == RoomMode.Duel) DuelPrepUI.Attach(this);
        StartCoroutine(PrepareLocal());
    }

    IEnumerator PrepareLocal()
    {
        yield return null; yield return null; yield return null;
        player = FindFirstObjectByType<PlayerHealth>();
        if (player == null) yield break;
        var me = Local;
        if (me != null) Teleport(me);
        if (Mode != RoomMode.Duel) GiveLoadout(); // 1 contra 1: les armes es donen en acabar la preparació
    }

    void GiveLoadout()
    {
        if (loadoutGiven || player == null) return;
        loadoutGiven = true;
        var attack = player.GetComponent<PlayerAttack>();
        if (attack == null) return;
        // Battle royale: comences amb la pistola i busques armes. Equips: tres armes fixes per a tots.
        var names = Mode == RoomMode.BattleRoyale ? RoyaleLoadout : Mode == RoomMode.Duel ? S.DuelLoadout : TeamLoadout;
        foreach (var name in names)
        {
            var weapon = NetCoop.Weapon(name);
            if (weapon != null) attack.AddWeapon(weapon);
        }
    }

    static readonly string[] RoyaleLoadout = { "Pistola" };
    static readonly string[] TeamLoadout = { "Pistola", "Escopeta", "SabreCorall" };

    internal bool IsTeamStartingWeapon(WeaponData weapon) =>
        ((Mode == RoomMode.Nexus || Mode == RoomMode.Flag) && System.Array.IndexOf(TeamLoadout, weapon.name) >= 0) ||
        (Mode == RoomMode.Duel && System.Array.IndexOf(S.DuelLoadout, weapon.name) >= 0);

    // ---------- 1 contra 1 (v1.7.1): al millor de 3 rondes; en morir no reapareixes fins a la ronda següent ----------
    public const int DuelRoundsToWin = 2;
    const float DuelBreak = 4f;
    public int Round { get; private set; } = 1;
    int seenRound = 1;

    void CheckDuel()
    {
        if (Mode != RoomMode.Duel || State != Phase.Playing || Solo || deferCheck) return;
        int[] alive = new int[2];
        foreach (var f in fighters.Values) if (f.alive && f.team >= 0 && f.team <= 1) alive[f.team]++;
        if (alive[0] > 0 && alive[1] > 0) return;
        int winner = alive[0] > 0 ? 0 : alive[1] > 0 ? 1 : -1;
        if (winner >= 0)
        {
            Score[winner]++;
            S.Announce("Ronda " + Round + ": punt per a l'equip " + (winner == 0 ? "blau" : "roig") + " (" + Score[0] + "—" + Score[1] + ")");
            if (Score[winner] >= DuelRoundsToWin) { Finish(winner); return; }
        }
        else S.Announce("Ronda " + Round + ": empat, es repetix.");
        StartDuelRound();
    }

    void StartDuelRound()
    {
        Round++;
        State = Phase.Countdown; Clock = DuelBreak;
        foreach (var f in fighters.Values)
        {
            f.alive = true; f.health = MaxOf(f); f.shield = 0; f.respawn = 0f;
            f.speedUntil = f.damageUntil = 0f; f.poisonUntil = 0f; f.regenPoints = 0;
            f.matcha.Clear(); f.spores.Clear();
            f.budget = MaxDamagePerSecond; f.budgetAt = Time.time;
        }
        foreach (var orb in orbs) if (orb.kind != 0) orb.active = LootOn;
        nextSend = 0;
    }

    // Preparació: l'amfitrió posa o lleva el loot que hi ha a terra (potenciadors i cures) i, quan vol, comença
    public void SetLoot(bool on)
    {
        if (!Host || !Prep) return;
        LootOn = on; ApplyLoot();
        nextSend = 0;
    }

    void ApplyLoot()
    {
        foreach (var orb in orbs) if (orb.kind != 0) { orb.active = LootOn; orb.respawnAt = 0f; }
    }

    public void StartDuel()
    {
        if (!Host || !Prep) return;
        Prep = false; Clock = DuelStartTime; ApplyLoot();
        bots?.RefreshDuelWeapons();
        S.Announce("Armes de la partida: " + string.Join(", ", S.DuelLoadout) + (LootOn ? "" : " · sense loot a terra"));
        nextSend = 0;
    }

    internal Vector2 SpawnPosition(Fighter participant) => World(PvpArena.SpawnCell(Mode, participant.team, SlotOf(participant)));

    internal bool TryCountdownSpawn(int id, out Vector2 position)
    {
        if (State == Phase.Countdown && fighters.TryGetValue(id, out var participant))
        {
            position = SpawnPosition(participant);
            return true;
        }
        position = default;
        return false;
    }

    void Teleport(Fighter me)
    {
        Vector2 position = SpawnPosition(me);
        player.transform.position = new Vector3(position.x, position.y, player.transform.position.z);
        var body = player.GetComponent<Rigidbody2D>();
        if (body != null) body.position = position;
        var cam = Camera.main;
        if (cam != null) cam.transform.position = new Vector3(position.x, position.y, cam.transform.position.z);
    }

    // =====================================================================
    //  COLPS
    // =====================================================================
    public bool CanBeHit(int id)
    {
        if (State != Phase.Playing) return false;
        var me = Local;
        if (me == null || !me.alive) return false;
        // La torreta d'un rival és un objectiu més (v1.7.1)
        if (id >= TurretIdBase) return IsOpponent(id - TurretIdBase) && fighters.TryGetValue(id - TurretIdBase, out var turretOwner) && turretOwner.alive;
        if (id < 0) return Mode == RoomMode.Nexus && (-id - 1) != me.team && NexusHealth[-id - 1] > 0;
        return fighters.TryGetValue(id, out var other) && other.alive && id != me.id && (!Teams || other.team != me.team);
    }

    // La Vareta màgica: el rival més pròxim que el tirador té davant, a la vista i no amagat en un matoll.
    // Els trets dels bots no perseguixen (el seu mal es calcula a banda).
    public bool WandTarget(int shooter, Vector2 shooterAt, Vector2 from, Vector2 direction, float radius, out Vector2 target)
    {
        target = default;
        if (State != Phase.Playing || !fighters.TryGetValue(shooter, out var mine)) return false;
        if (S != null && S.Players.TryGetValue(shooter, out var who) && who.bot) return false;
        float best = 6f; bool found = false;
        foreach (var f in fighters.Values)
        {
            if (f.id == shooter || !f.alive || (Teams && f.team == mine.team) || !TryPosition(f.id, out var at)) continue;
            Vector2 to = at - from; float distance = to.magnitude;
            if (distance >= best || Vector2.Dot(to.normalized, direction) < .2f || Concealed(shooterAt, f.id, at)) continue;
            bool blocked = false;
            foreach (var hit in Physics2D.CircleCastAll(from, radius, to.normalized, distance))
                if (!hit.collider.isTrigger && hit.collider.GetComponentInParent<PlayerHealth>() == null &&
                    hit.collider.GetComponentInParent<RemoteAvatar>() == null) { blocked = true; break; }
            if (blocked) continue;
            best = distance; target = at; found = true;
        }
        return found;
    }

    public bool LifeBarOnHotbar => barPosition == 1;

    public bool IsOpponent(int id)
    {
        var me = Local;
        return me != null && id != me.id && fighters.TryGetValue(id, out var other) && (!Teams || other.team != me.team);
    }

    // v1.7.1: dos jugadors qualssevol són rivals (la torreta d'un jugador mira els rivals d'ell, no els de qui mira la pantalla)
    public bool AreOpponents(int a, int b) =>
        a != b && fighters.TryGetValue(a, out var fa) && fighters.TryGetValue(b, out var fb) && (!Teams || fa.team != fb.team);

    // v1.7.1: mal per impacte fixat en PvP per a les armes que el topall de 50 per segon igualava (0 = el normal, mal de l'arma x6).
    // Llançaflames: 1 per impacte (~30 per segon, molt de prop). Minigun: 2 (~40 per segon, i s'escalfa). Sniper: 50 de colp (calen dos).
    // L'Arc de llum només fa 40 amb la càrrega total (mal 7 del tret carregat); amb menys càrrega fa el normal.
    // v1.7.1 (nerf): SMG 4 per impacte (~50 per segon, abans ~78 i només el topall de 60 la frenava) i Llançamines 15 per explosió (~60, abans 96).
    // v1.7.1 (ajust de Ferran): Minigun 3 per bala (60 nominals) i Llançaflames 2 per impacte (el mateix DPS nominal, 2 bales x ~15 per s);
    // Ballesta de cristall 7 per bala (3 bales); Arc de llum 40 a càrrega total (mal 7), abans 50.
    public const int ArcFullCharge = 7, ArcPvpFull = 40;
    public static int WeaponPvpDamage(string weapon, int damage = 0) =>
        weapon == "Llancaflames" ? 2 : weapon == "Minigun" ? 3 : weapon == "SMG" ? 4 : weapon == "Llancamines" ? 15 : weapon == "BallestaCristall" ? 7 : weapon == "Vareta" ? 5 :
        weapon == "Sniper" ? 50 : weapon == "ArcLlum" && damage >= ArcFullCharge ? ArcPvpFull : 0;

    // v1.7.1: les armes de 50 de mal tarden un 40 % més en PvP (càrrega de l'Arc i recàrrega del Sniper). Als bots també.
    public const float SlowWeaponFactor = 1.4f;
    public static float WeaponTimeScale(string weapon) => weapon == "Sniper" || weapon == "ArcLlum" ? SlowWeaponFactor : 1f;

    public static int ScaleDamage(int weaponDamage) => Mathf.Clamp(Mathf.RoundToInt(weaponDamage * DamageScale), 4, 60);

    public void LocalHit(int targetId, int weaponDamage, ProjectileEffect effect = ProjectileEffect.None, int pvpDamage = 0)
    {
        int damage = pvpDamage > 0 ? pvpDamage : ScaleDamage(weaponDamage);
        bool poison = effect == ProjectileEffect.Poison;
        if (Host) ApplyHit(Me, targetId, damage, poison);
        else S.SendToHost(NetProtocol.Frame(Msg.PvpHitReq, w =>
        {
            w.Write(NetSession.SceneToken()); w.Write(targetId); w.Write(damage); w.Write(poison);
        }));
    }

    public void ApplyHit(int attackerId, int targetId, int damage, bool poison = false)
    {
        if (!Host || State != Phase.Playing) return;
        if (!fighters.TryGetValue(attackerId, out var attacker) || !attacker.alive) return;
        if (targetId >= TurretIdBase) { HitTurret(attacker, targetId - TurretIdBase, damage); return; }
        if (IsShieldedNexus(targetId)) return;
        damage = Mathf.Clamp(damage, 1, 60);
        if (Time.time < attacker.damageUntil) damage = Mathf.RoundToInt(damage * DamageBoost);
        var kit = RunAmulets.Get(attackerId);
        bool book = kit.Has(Amulet.ForbiddenBook);
        if (book)
        {
            damage = Mathf.RoundToInt(damage * 1.3f);
            if (++attacker.procs % 4 == 1) AmuletProc(attackerId, Amulet.ForbiddenBook, "+30 % de mal");
        }
        if (kit.Has(Amulet.DragonHeart) && attacker.health < MaxOf(attacker) * .3f)
        {
            damage = Mathf.RoundToInt(damage * 1.3f);
            if (++attacker.procs % 4 == 1) AmuletProc(attackerId, Amulet.DragonHeart, "RUGIT! +30 %");
        }
        if (kit.Has(Amulet.Whetstone) && ++attacker.hits % 3 == 0) { damage += 5; AmuletProc(attackerId, Amulet.Whetstone, "+5"); }
        // Topall per atacant (la minigun o el llançaflames no maten en un instant). És una «reserva» que
        // s'ompli sola: abans es comptava per segons sencers i a l'escopeta li menjava el segon tir.
        // v1.7.1: el Llibre prohibit també puja el topall (si no, el +30 % es perdia contra el sostre).
        float cap = MaxDamagePerSecond * (book ? 1.3f : 1f) * (Time.time < attacker.damageUntil ? DamageBoost : 1f);
        attacker.budget = Mathf.Min(cap, attacker.budget + (Time.time - attacker.budgetAt) * MaxDamagePerSecond);
        attacker.budgetAt = Time.time;
        damage = Mathf.Min(damage, Mathf.FloorToInt(attacker.budget));
        if (damage <= 0) return;
        attacker.budget -= damage;
        if (targetId < 0)
        {
            int team = -targetId - 1;
            if (Mode != RoomMode.Nexus || team == attacker.team || team > 1) return;
            int before = NexusHealth[team];
            int after = Mathf.Max(0, before - damage);
            int threshold = Mathf.Max(0, (before - 1) / NexusShieldStep * NexusShieldStep);
            if (threshold > 0 && after <= threshold)
            {
                after = threshold;
                nexusShieldUntil[team] = PlayTime + NexusShieldDuration;
            }
            attacker.nexusTally += before - after;
            HitFx(attackerId, 0, 0, World(PvpArena.NexusCell(team)) + Vector2.up * .3f, before - after);
            Award(attacker, attacker.nexusTally / NexusPerCoin); attacker.nexusTally %= NexusPerCoin;
            NexusHealth[team] = after;
            if (NexusHealth[team] == 0) Finish(attacker.team);
            return;
        }
        if (!fighters.TryGetValue(targetId, out var target) || !target.alive || target == attacker) return;
        if (Teams && target.team == attacker.team) return;
        // v1.7.1: l'Escut de mirall alçat para els colps que li vénen pel davant (tret, flama, cop...)
        if (ShieldBlocks(target, attackerId, out var shieldAt))
        {
            attacker.budget += damage; // un colp parat no gasta el topall
            HitFx(attackerId, target.id, 1, shieldAt, 0);
            return;
        }
        if (TryPosition(target.id, out var targetAt)) HitFx(attackerId, 0, 0, targetAt, damage);
        Hurt(target, damage, attacker, poison);
    }

    // L'escut del que rep el colp està alçat i mira cap a qui l'ha fet (dins de l'arc de l'arma)
    bool ShieldBlocks(Fighter target, int attackerId, out Vector2 shieldAt)
    {
        shieldAt = default;
        if (!TryPosition(target.id, out var here) || !TryPosition(attackerId, out var from)) return false;
        Vector2 aim; WeaponData weapon;
        if (target.id == Me)
        {
            var attack = player != null ? player.GetComponent<PlayerAttack>() : null;
            if (attack == null || !attack.ShieldIsUp) return false;
            aim = attack.AimDirection; weapon = attack.CurrentWeapon;
        }
        else
        {
            if (!S.Players.TryGetValue(target.id, out var peer) || peer.bot || !peer.shieldRaised || peer.down) return false;
            float angle = peer.aim * Mathf.Deg2Rad;
            aim = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)); weapon = NetCoop.Weapon(peer.weapon);
        }
        if (weapon == null || weapon.special != SpecialKind.Shield) return false;
        float arc = weapon.specialValue > 0f ? weapon.specialValue : 120f;
        Vector2 toward = from - here;
        if (toward.sqrMagnitude < .01f || Vector2.Angle(aim, toward) > arc * .5f + 8f) return false;
        shieldAt = here + aim.normalized * .85f;
        return true;
    }

    // kind 0: número de mal (només per a qui ha colpejat); kind 1: colp parat per l'escut (per als dos)
    void HitFx(int attackerId, int victimId, byte kind, Vector2 at, int value)
    {
        if (kind == 0 && value <= 0) return;
        byte[] frame = null;
        for (int i = 0; i < 2; i++)
        {
            int id = i == 0 ? attackerId : victimId;
            if (id <= 0 || (i == 1 && (kind == 0 || id == attackerId))) continue;
            if (id == Me) ShowHitFx(kind, at, value);
            else if (S.Players.TryGetValue(id, out var peer) && !peer.bot)
            {
                frame ??= NetProtocol.Frame(Msg.PvpHitFx, w => { w.Write(NetSession.SceneToken()); w.Write(kind); w.Write(at.x); w.Write(at.y); w.Write((short)value); });
                S.SendTo(id, frame);
            }
        }
    }

    float lastBlockFx;
    internal void ShowHitFx(byte kind, Vector2 at, int value)
    {
        if (kind == 0) { Fx.DamageNumber(at, value, Color.white); return; }
        if (Time.time - lastBlockFx < .3f) return; // la flama o la minigun no omplin la pantalla de «PARAT»
        lastBlockFx = Time.time;
        Fx.Burst(at, new Color(.7f, .9f, 1f), 8, 2.5f);
        Fx.Text(at + Vector2.up * .3f, "PARAT", new Color(.7f, .9f, 1f), 3f);
    }

    // Un colp a la torreta d'un rival: l'amfitrió lleva cors (1, 2 o 3 segons el mal del tret). No l'amo ni els del seu equip.
    void HitTurret(Fighter attacker, int ownerId, int damage)
    {
        if (!fighters.TryGetValue(ownerId, out var owner) || owner == attacker || (Teams && owner.team == attacker.team)) return;
        int wanted = ownerId == Me ? 0 : ownerId;
        int hearts = damage >= 40 ? 3 : damage >= 18 ? 2 : 1;
        foreach (var turret in new List<TurretUnit>(TurretUnit.All))
            if (turret != null && turret.VisualOwner == wanted) { if (turret.PvpMode) turret.HitPvp(damage); else turret.Hit(hearts); break; }
    }

    // ---------- Amulets que es noten (ressenya de Marc: «les passives funcionen quan els dona la gana») ----------
    // L'amfitrió avisa qui té l'amulet cada vegada que fa efecte: text, icona i so.
    void AmuletProc(int id, Amulet amulet, string text)
    {
        if (!Host) return;
        if (id == Me) ShowAmuletProc(amulet, text);
        else if (S.Players.TryGetValue(id, out var peer) && !peer.bot)
            S.SendTo(id, NetProtocol.Frame(Msg.PvpAmulet, w => { w.Write(NetSession.SceneToken()); w.Write((byte)amulet); w.Write(text); }));
    }

    float lastProc;
    internal void ShowAmuletProc(Amulet amulet, string text)
    {
        if (player == null || !player.gameObject.activeInHierarchy || Time.time - lastProc < .35f) return;
        lastProc = Time.time;
        var info = RunAmulets.Info(amulet);
        Fx.Text(player.transform.position + Vector3.up * .95f, (info != null ? info.name.ToUpperInvariant() + "\n" : "") + text, new Color(1f, .87f, .35f), 3f);
        Fx.Play(Fx.Heal, .45f);
        if (info != null && info.Icon != null) StartCoroutine(FloatingIcon(info.Icon));
    }

    IEnumerator FloatingIcon(Sprite icon)
    {
        var view = Fx.MakeSprite("Amulet actiu", player.transform.position + Vector3.up * .6f, icon, Color.white, "PlayerName", 970);
        view.transform.localScale = Vector3.one * ItemGraphics.WorldScale(icon, .6f);
        for (float t = 0f; t < .7f && view != null; t += Time.deltaTime)
        {
            if (player != null) view.transform.position = player.transform.position + Vector3.up * (.6f + t * .9f);
            view.color = new Color(1f, 1f, 1f, 1f - t / .7f);
            yield return null;
        }
        if (view != null) Destroy(view.gameObject);
    }

    // Un colp d'un rival: amulets de qui el rep
    void Hurt(Fighter target, int damage, Fighter attacker, bool poison = false)
    {
        if (attacker == null) { Damage(target, damage, null); return; }
        var kit = RunAmulets.Get(target.id);
        if (kit.Has(Amulet.GlassShield) && RunAmulets.Apply(target.id, RunAmulets.Action.Glass, 0, 0))
        { AmuletProc(target.id, Amulet.GlassShield, "COLP PARAT!"); return; }
        if (RunAmulets.Get(attacker.id).Has(Amulet.PoisonDrop) && Random.value < .25f)
        { target.poisonUntil = Time.time + 3f; target.poisonBy = attacker.id; AmuletProc(attacker.id, Amulet.PoisonDrop, "VERÍ!"); }
        if (poison && target.spores.Count < 3)
            target.spores.Add((attacker.id, PlayTime + 1f, 2));
        bool close = TryPosition(attacker.id, out var from) && TryPosition(target.id, out var at) && Vector2.Distance(from, at) <= 2.2f;
        Damage(target, damage, attacker);
        if (close && kit.Has(Amulet.Thorns) && attacker.alive) { AmuletProc(target.id, Amulet.Thorns, "ESPINES -5"); Damage(attacker, 5, target); }
    }

    void Damage(Fighter target, int damage, Fighter attacker)
    {
        if (!target.alive) return;
        int absorbed = Mathf.Min(target.shield, damage); // l'escut es gasta abans que la vida
        target.shield -= absorbed; damage -= absorbed;
        int removed = Mathf.Min(damage, target.health);
        target.health = Mathf.Max(0, target.health - damage);
        if (attacker != null && attacker != target && removed > 0)
        {
            attacker.hurtTally += removed;
            Award(attacker, attacker.hurtTally / HurtPerCoin); attacker.hurtTally %= HurtPerCoin;
        }
        if (target.health > 0) return;
        target.spores.Clear();
        if (RunAmulets.Get(target.id).Has(Amulet.PhoenixFeather) && RunAmulets.Apply(target.id, RunAmulets.Action.Phoenix, 0, 0))
        {
            target.health = MaxOf(target) / 2; target.poisonUntil = 0f;
            AmuletProc(target.id, Amulet.PhoenixFeather, "RENEIXES!");
            S.Announce(NameOf(target.id) + " s'ha salvat amb la Ploma de fènix!");
            return;
        }
        // v1.7.1: al battle royale no reapareixes: els amulets cauen al terra on mors (als altres modes te'ls quedes)
        if (Mode == RoomMode.BattleRoyale && lastPosition.TryGetValue(target.id, out var deathAt)) RunAmulets.DropAll(target.id, deathAt);
        target.alive = false;
        if (Mode == RoomMode.BattleRoyale) { int left = 0; foreach (var other in fighters.Values) if (other.alive) left++; target.place = left + 1; }
        target.poisonUntil = 0f; target.regenPoints = 0; target.matcha.Clear();
        target.respawn = Mode == RoomMode.Duel ? 9999f : Teams ? RespawnTime : 0f;
        if (Host && bots != null) bots.DropOnDeath(target.id);
        if (attacker != null)
        {
            attacker.kills++;
            Award(attacker, KillCoins);
            if (attacker.alive && RunAmulets.Get(attacker.id).Has(Amulet.VampireTooth))
            { attacker.health = Mathf.Min(MaxOf(attacker), attacker.health + 30); AmuletProc(attacker.id, Amulet.VampireTooth, "+30 DE VIDA"); }
        }
        DropFlagsOf(target.id);
        S.Announce(attacker != null ? NameOf(attacker.id) + " ha eliminat " + NameOf(target.id) : NameOf(target.id) + " s'ha quedat fora de la zona");
        CheckRoyale();
        CheckDuel();
    }

    static string NameOf(int id) => S.Players.TryGetValue(id, out var p) ? p.name : "?";

    void CheckRoyale()
    {
        if (Mode != RoomMode.BattleRoyale || State != Phase.Playing || Solo || deferCheck) return;
        int alive = 0, last = -1;
        foreach (var f in fighters.Values) if (f.alive) { alive++; last = f.id; }
        if (alive <= 1) Finish(last);
    }

    void Finish(int winner)
    {
        if (State == Phase.Ended) return;
        State = Phase.Ended; Winner = winner; endedAt = Time.time;
        foreach (var f in fighters.Values) if (Mode == RoomMode.BattleRoyale ? f.id == winner : f.team == winner) Award(f, WinCoins);
        if (Mode == RoomMode.BattleRoyale) foreach (var f in fighters.Values) if (f.id != winner) Award(f, f.place == 2 ? SecondPlaceCoins : f.place == 3 ? ThirdPlaceCoins : 0);
        nextSend = 0;
    }

    // Última posició coneguda de cadascú (només l'amfitrió): per a deixar el botí on ha mort o on ha eixit
    readonly Dictionary<int, Vector3> lastPosition = new Dictionary<int, Vector3>();
    public bool IsAlive(int id) => fighters.TryGetValue(id, out var f) && f.alive;

    // El jugador local ix de la partida a mitges: les armes i les cures queden al terra (els amulets els deixa l'amfitrió)
    public void DropLocalLootOnLeave()
    {
        var me = Local;
        if (player == null || me == null || !me.alive || State != Phase.Playing) return;
        player.GetComponent<PlayerAttack>()?.DropAllOnDeath(IsTeamStartingWeapon);
        player.GetComponent<HealInventory>()?.DropAllOnDeath();
    }

    public void PlayerLeft(int id)
    {
        if (!Host) return;
        if (State == Phase.Playing && fighters.TryGetValue(id, out var leaver) && leaver.alive && lastPosition.TryGetValue(id, out var leftAt))
            RunAmulets.DropAll(id, leftAt);
        DropFlagsOf(id);
        var leaverTeam = fighters.TryGetValue(id, out var gone) ? gone.team : -1;
        fighters.Remove(id);
        CheckRoyale();
        if (Mode == RoomMode.Duel && State != Phase.Ended && leaverTeam >= 0)
        {   // el rival ha eixit del 1 contra 1: guanya qui queda
            bool anyoneLeft = false;
            foreach (var f in fighters.Values) if (f.team == 1 - leaverTeam) anyoneLeft = true;
            if (anyoneLeft) Finish(1 - leaverTeam);
        }
    }

    // =====================================================================
    //  AMFITRIÓ
    // =====================================================================
    void HostTick(float dt)
    {
        SyncFighters();
        foreach (var f in fighters.Values)
            if (f.alive && TryPosition(f.id, out var seenAt)) lastPosition[f.id] = seenAt;
        if (State == Phase.Countdown)
        {
            if (Prep) { prepFor += dt; if (prepFor > PrepMax) StartDuel(); }
            else
            {
                Clock -= dt;
                if (Clock <= 0f) { State = Phase.Playing; Clock = 0; }
            }
        }
        else if (State == Phase.Playing)
        {
            PlayTime += dt;
            TickFighters(dt);
            if (Mode == RoomMode.BattleRoyale) TickRoyale(dt);
            if (Teams && Mode != RoomMode.Duel) TickRespawns(dt);
            if (Mode == RoomMode.Flag) TickFlags();
            TickOrbs();
        }
        else if (Time.time - endedAt > 20f) S.BackToLobby();

        if (Time.unscaledTime >= nextSend) { nextSend = Time.unscaledTime + .1f; S.SendAll(StateFrame()); }
    }

    void TickFighters(float dt)
    {
        foreach (var f in new List<Fighter>(fighters.Values))
        {
            if (!f.alive) continue;
            f.health = Mathf.Min(f.health, MaxOf(f));
            if (f.regenPoints > 0 && Time.time >= f.regenAt) { GiveHeal(f, f.regenPoints, 0f); f.regenPoints = 0; }
            TickMatcha(f);
            TickSpores(f);
            if (!f.alive) continue;
            if (Time.time >= f.poisonUntil) { f.poisonCarry = 0f; continue; }
            f.poisonCarry += 4f * dt;
            if (f.poisonCarry < 1f) continue;
            int whole = Mathf.FloorToInt(f.poisonCarry); f.poisonCarry -= whole;
            fighters.TryGetValue(f.poisonBy, out var by);
            PoisonDamage(f, whole, by);
        }
    }

    void TickSpores(Fighter target)
    {
        for (int i = target.spores.Count - 1; i >= 0; i--)
        {
            var dose = target.spores[i];
            if (PlayTime < dose.nextTick) continue;
            if (dose.ticks == 1) target.spores.RemoveAt(i);
            else target.spores[i] = (dose.attacker, dose.nextTick + 1f, dose.ticks - 1);
            fighters.TryGetValue(dose.attacker, out var attacker);
            PoisonDamage(target, ScaleDamage(1), attacker);
            if (target.spores.Count == 0) break; // mort o ploma de fènix
        }
    }

    static readonly Color PoisonNumberColor = new Color(.45f, 1f, .35f);

    void PoisonDamage(Fighter target, int amount, Fighter attacker)
    {
        int before = target.health + target.shield;
        bool hasPosition = TryPosition(target.id, out var at);
        Damage(target, amount, attacker);
        int dealt = Mathf.Min(amount, before - target.health - target.shield);
        if (!hasPosition || dealt <= 0) return;

        // La víctima ja veu el seu número de dany. Els altres no veuen on és si està amagada.
        byte[] frame = null;
        foreach (var viewer in fighters.Values)
        {
            if (viewer == target || !TryPosition(viewer.id, out var from)) continue;
            if ((!Teams || viewer.team != target.team) && Concealed(from, target.id, at)) continue;
            if (viewer.id == Me) Fx.DamageNumber(at, dealt, PoisonNumberColor);
            else if (S.Players.TryGetValue(viewer.id, out var peer) && !peer.bot)
            {
                frame ??= NetProtocol.Frame(Msg.PvpHurt, w => { w.Write(NetSession.SceneToken()); w.Write(at.x); w.Write(at.y); w.Write((byte)dealt); });
                S.SendTo(viewer.id, frame);
            }
        }
    }

    internal static void ShowPoisonNumber(Vector2 at, int dealt) => Fx.DamageNumber(at, dealt, PoisonNumberColor);

    // ---------- Cures de la bossa ----------
    // El jugador local n'usa una. Torna quanta vida recuperarà, o -1 si no val la pena gastar-la.
    public int UseHeal(HealItem item)
    {
        var me = Local;
        if (me == null || !me.alive || State != Phase.Playing) return -1;
        int points = item.IsMatcha ? 0 : HealPoints(item);
        int gain = Mathf.Max(0, Mathf.Min(item.IsMatcha ? MatchaLife : points, MaxOf(me) - me.health));
        if (gain == 0 && !item.GivesSpeed) return -1;
        float seconds = item.GivesSpeed ? item.speedSeconds : 0f;
        int later = item.IsMatcha ? MatchaLife : item.Regenerates ? Mathf.Min(MaxHeal, item.regenAmount * HealPerHeart) : 0;
        float delay = item.IsMatcha ? MatchaTickDelay * MatchaTicks : item.Regenerates ? item.regenDelay : 0f;
        if (Host) ApplyHeal(Me, points, seconds, later, delay);
        else S.SendToHost(NetProtocol.Frame(Msg.PvpHealReq, w => { w.Write(NetSession.SceneToken()); w.Write((byte)points); w.Write(seconds); w.Write((byte)later); w.Write(delay); }));
        return item.IsMatcha ? 0 : gain;
    }

    public void ApplyHeal(int id, int points, float speedSeconds, int later = 0, float delay = 0f)
    {
        if (!Host || State != Phase.Playing || !fighters.TryGetValue(id, out var f) || !f.alive || Time.time < f.healAt) return;
        f.healAt = Time.time + .15f;
        if (points == 0 && speedSeconds == 0f && later == MatchaLife)
        {
            f.matcha.Add((Time.time + MatchaTickDelay, MatchaTicks));
            return;
        }
        GiveHeal(f, points, speedSeconds);
        if (later > 0) { f.regenPoints = Mathf.Clamp(later, 0, MaxHeal); f.regenAt = Time.time + Mathf.Clamp(delay, .5f, 8f); }
    }

    void TickMatcha(Fighter fighter)
    {
        for (int i = fighter.matcha.Count - 1; i >= 0; i--)
        {
            var dose = fighter.matcha[i];
            int due = Mathf.Min(dose.ticks, 1 + Mathf.FloorToInt((Time.time - dose.nextTick) / MatchaTickDelay));
            if (due <= 0) continue;
            GiveHeal(fighter, due * (MatchaLife / MatchaTicks), 0f);
            if (due == dose.ticks) fighter.matcha.RemoveAt(i);
            else fighter.matcha[i] = (dose.nextTick + due * MatchaTickDelay, dose.ticks - due);
        }
    }

    void GiveHeal(Fighter f, int points, float speedSeconds)
    {
        f.health = Mathf.Min(MaxOf(f), f.health + Mathf.Clamp(points, 0, MaxHeal));
        if (speedSeconds > 0f) f.speedUntil = Mathf.Max(f.speedUntil, Time.time + Mathf.Min(speedSeconds, 8f));
    }

    internal bool UseBotChestHeal(int id, HealItem item)
    {
        if (!Host || !S.Players.TryGetValue(id, out var peer) || !peer.bot ||
            !fighters.TryGetValue(id, out var fighter) || !fighter.alive ||
            (fighter.health >= MaxOf(fighter) && !item.GivesSpeed)) return false;

        if (item.IsMatcha) fighter.matcha.Add((Time.time + MatchaTickDelay, MatchaTicks));
        else
        {
            GiveHeal(fighter, HealPoints(item), item.GivesSpeed ? item.speedSeconds : 0f);
            if (item.Regenerates) { fighter.regenPoints = item.regenAmount * HealPerHeart; fighter.regenAt = Time.time + item.regenDelay; }
        }
        return true;
    }

    // Un punt de cures dels mapes d'equips: l'amfitrió hi deixa una cura i, quan se l'emporten, en torna a posar una altra
    void TickHealSpot(Orb orb)
    {
        if (orb.heal == null)
        {
            if (orb.active) { orb.active = false; orb.respawnAt = Time.time + 14f; }
            if (Time.time < orb.respawnAt) return;
            var item = HealItem.Random(ChestRarity.Llegendari);
            if (item == null) return;
            orb.heal = HealPickup.Spawn(item, orb.position, orb.position);
            orb.active = true;
            return;
        }
        // Els bots no tenen bossa: la gasten en el moment
        foreach (var f in fighters.Values)
        {
            if (!S.Players.TryGetValue(f.id, out var peer) || !peer.bot || f.health >= MaxOf(f) ||
                !TryPosition(f.id, out var p) || Vector2.Distance(p, orb.heal.transform.position) > .75f) continue;
            var item = orb.heal.item;
            if (item.IsMatcha) f.matcha.Add((Time.time + MatchaTickDelay, MatchaTicks));
            else GiveHeal(f, HealPoints(item) + (item.Regenerates ? item.regenAmount * HealPerHeart : 0), item.GivesSpeed ? item.speedSeconds : 0f);
            NetShared.HostRemove(orb.heal);
            orb.heal = null; orb.active = false; orb.respawnAt = Time.time + 14f;
            return;
        }
    }

    // ---------- Cofres: a PvP, de tant en tant, un amulet ----------
    public static float AmuletChance(ChestRarity quality, RoomMode mode)
    {
        float chance = quality == ChestRarity.Llegendari ? .5f : quality == ChestRarity.Epic ? .3f : quality == ChestRarity.Rar ? .15f : quality == ChestRarity.PocComu ? .1f : .08f;
        return mode == RoomMode.BattleRoyale ? chance : chance + .12f; // als mapes d'equips hi ha pocs cofres
    }

    readonly Dictionary<int, int> amuletMisses = new Dictionary<int, int>();
    public Amulet ChestAmulet(int playerId, ChestRarity quality)
    {
        if (!Host || !fighters.TryGetValue(playerId, out var opener)) return Amulet.None;
        Award(opener, ChestCoins); // cada cofre obert dona monedes
        // v1.7.1: cada cofre sense amulet suma un 8 % al següent d'eixe jugador (i en tindre'n un torna a zero)
        amuletMisses.TryGetValue(playerId, out int misses);
        if (loot.NextDouble() >= AmuletChance(quality, Mode) + misses * .08f) { amuletMisses[playerId] = misses + 1; return Amulet.None; }
        var granted = GiveAmulet(playerId);
        if (granted != Amulet.None) amuletMisses[playerId] = 0;
        return granted;
    }

    public Amulet GiveAmulet(int playerId)
    {
        if (!Host || !fighters.TryGetValue(playerId, out var f)) return Amulet.None;
        int before = MaxOf(f);
        var amulet = RunAmulets.GrantPvp(playerId, Mode == RoomMode.BattleRoyale, loot);
        if (amulet != Amulet.None && f.alive) f.health = Mathf.Clamp(f.health + Mathf.Max(0, MaxOf(f) - before), 1, MaxOf(f));
        return amulet;
    }

    // Cada PC avisa el seu jugador quan li arriba un amulet nou
    void WatchAmulets()
    {
        var mine = RunAmulets.Local.Equipped;
        foreach (var id in mine)
        {
            if (id == Amulet.None || knownAmulets.Contains(id)) continue;
            var info = RunAmulets.Info(id);
            notice = "<size=62%>AMULET NOU: " + info.name + "</size>\n<size=40%>" + RunAmulets.Describe(info) + "</size>";
            noticeUntil = Time.time + 5f;
            Fx.Play(Fx.Heal, .7f);
        }
        knownAmulets.Clear();
        knownAmulets.AddRange(mine);
    }

    public bool NearestItem(Vector2 from, bool onlyHeal, out Vector2 position)
    {
        position = default; float best = float.MaxValue;
        foreach (var orb in orbs)
            if (orb.active && (!onlyHeal || orb.kind == 0) && (orb.position - from).sqrMagnitude < best) { best = (orb.position - from).sqrMagnitude; position = orb.position; }
        return best < float.MaxValue;
    }

    public bool TryPosition(int id, out Vector2 position)
    {
        position = default;
        if (!fighters.TryGetValue(id, out var f) || !f.alive) return false;
        if (id == Me)
        {
            if (player == null || !player.gameObject.activeInHierarchy) return false;
            position = player.transform.position; return true;
        }
        if (!S.Players.TryGetValue(id, out var peer) || peer.scene != NetSession.SceneToken()) return false;
        position = new Vector2(peer.x, peer.y);
        return true;
    }

    // ---------- Zona per fases (v1.7.1) ----------
    // Cada fase tanca el cercle cap a un centre nou que cau dins de l'anterior: el final no és sempre el mig del mapa.
    readonly Vector2[] zoneCentres = new Vector2[4];
    readonly float[] zoneRadii = new float[4];

    void PlanZone(Vector2Int size)
    {
        zoneRadii[0] = size.x * ZoneStartRadiusFactor;
        for (int i = 0; i < PhaseRadius.Length; i++)
            zoneRadii[i + 1] = PhaseRadius[i] < 0f ? ZoneFinalRadius : zoneRadii[0] * PhaseRadius[i];
        zoneCentres[0] = ZoneCentre;
        // Sempre cap al centre del mapa (ferran, 1/12: «que no siga tan Fortnite»): el centre no canvia
        for (int i = 1; i < zoneCentres.Length; i++) zoneCentres[i] = ZoneCentre;
    }

    // El cercle en el temps t: centre, radi i mal per segon fora (0 abans de la primera fase)
    public void ZoneAt(float t, out Vector2 centre, out float radius, out float damage)
    {
        centre = zoneCentres[0]; radius = zoneRadii[0]; damage = 0f;
        for (int i = 0; i < PhaseStart.Length; i++)
        {
            if (t < PhaseStart[i]) break;
            float k = Mathf.Clamp01((t - PhaseStart[i]) / PhaseShrink[i]);
            centre = Vector2.Lerp(zoneCentres[i], zoneCentres[i + 1], k);
            radius = Mathf.Lerp(zoneRadii[i], zoneRadii[i + 1], k);
            damage = PhaseDamage[i];
        }
    }

    // El cercle blanc de la zona següent ja no cal: la zona sempre es tanca cap al centre (queda per si tornen les fases)
    public bool NextZone(out Vector2 centre, out float radius)
    {
        centre = ZoneCentre; radius = ZoneRadius; return false;
    }

    // Text del marcador: el que passa ara i quan passa el següent
    string ZoneLabel()
    {
        if (PlayTime < PhaseStart[0]) return "Zona: " + Mathf.CeilToInt(PhaseStart[0] - PlayTime) + " s";
        for (int i = 0; i < PhaseStart.Length; i++)
        {
            if (PlayTime < PhaseStart[i] + PhaseShrink[i]) return "La zona es tanca";
        }
        return "Zona final";
    }

    int zoneWarned = -1, zoneStarted = -1;
    // Cada PC avisa quan la zona està a punt de tancar-se i quan ho fa (el PlayTime arriba sincronitzat)
    void WatchZone()
    {
        if (Mode != RoomMode.BattleRoyale || State != Phase.Playing) return;
        for (int i = 0; i < PhaseStart.Length; i++)
        {
            if (PlayTime >= PhaseStart[i] && zoneStarted < i)
            {
                zoneStarted = i; zoneWarned = i;
                notice = "<size=62%>LA ZONA ES TANCA!</size>\n<size=40%>Cap al centre · fora fa " + PhaseDamage[i] + " de mal per segon</size>";
                noticeUntil = Time.time + 3f; Fx.Play(Fx.Heal, .8f);
            }
            else if (PlayTime >= PhaseStart[i] - 5f && PlayTime < PhaseStart[i] && zoneWarned < i)
            {
                zoneWarned = i;
                notice = "<size=60%>La zona es tanca en 5 s</size>\n<size=40%>Vés cap al centre del mapa</size>";
                noticeUntil = Time.time + 3f; Fx.Play(Fx.Heal, .5f);
            }
        }
    }

    void TickRoyale(float dt)
    {
        ZoneAt(PlayTime, out var centre, out float radius, out float damage);
        ZoneCentre = centre; ZoneRadius = radius;
        if (damage <= 0f) return;
        // Tots els efectes de la zona d'un mateix instant es resolen junts: si els dos últims moren alhora, no guanya el segon
        var before = new Dictionary<int, int>();
        foreach (var f in fighters.Values) if (f.alive) before[f.id] = f.health + f.shield;
        deferCheck = true;
        try
        {
            foreach (var f in new List<Fighter>(fighters.Values))
            {
                if (!TryPosition(f.id, out var p) || Vector2.Distance(p, ZoneCentre) <= ZoneRadius || Solo && PlayTime < 60f) continue;
                f.zoneCarry += damage * dt;
                if (f.zoneCarry < 1f) continue;
                int whole = Mathf.FloorToInt(f.zoneCarry); f.zoneCarry -= whole;
                Hurt(f, whole, null);
            }
        }
        finally { deferCheck = false; }
        if (State != Phase.Playing || Solo) return;
        int alive = 0, last = -1, bestHealth = -1, bestId = -1;
        foreach (var f in fighters.Values) if (f.alive) { alive++; last = f.id; }
        if (alive == 0)
        {
            foreach (var entry in before) if (entry.Value > bestHealth) { bestHealth = entry.Value; bestId = entry.Key; }
            Finish(bestId); // han caigut els últims alhora: guanya qui tenia més vida
        }
        else if (alive == 1) Finish(last);
    }
    bool deferCheck;

    void TickRespawns(float dt)
    {
        foreach (var f in fighters.Values)
        {
            if (f.alive) continue;
            f.respawn -= dt;
            if (f.respawn > 0f) continue;
            f.alive = true; f.health = MaxOf(f); f.respawn = 0;
            f.shield = 0; f.speedUntil = f.damageUntil = 0f;
        }
    }

    void TickFlags()
    {
        for (int t = 0; t < 2; t++)
        {
            var flag = flags[t];
            if (flag.carrier != 0)
            {
                if (!TryPosition(flag.carrier, out var at)) { DropFlag(t); continue; }
                flag.position = at;
                var carrier = fighters[flag.carrier];
                var ownFlag = flags[carrier.team];
                // Per a puntuar cal tindre la bandera pròpia a casa
                if (ownFlag.atBase && Vector2.Distance(at, ownFlag.home) < 1.1f)
                {
                    Score[carrier.team]++;
                    Award(carrier, CaptureCoins);
                    ReturnFlag(t);
                    S.Announce(NameOf(carrier.id) + " ha capturat la bandera!");
                    if (Score[carrier.team] >= FlagsToWin) Finish(carrier.team);
                }
                continue;
            }
            if (!flag.atBase && Time.time >= flag.returnAt) { ReturnFlag(t); continue; }
            foreach (var f in fighters.Values)
            {
                if (!TryPosition(f.id, out var p) || Vector2.Distance(p, flag.position) > .8f) continue;
                if (f.team != t) { flag.carrier = f.id; flag.atBase = false; break; }
                if (!flag.atBase) { ReturnFlag(t); Award(f, ReturnCoins); break; } // tocar la teua bandera caiguda la torna a casa
            }
        }
    }

    void DropFlag(int team)
    {
        flags[team].carrier = 0;
        flags[team].returnAt = Time.time + FlagReturnTime;
    }
    void DropFlagsOf(int id)
    {
        for (int t = 0; t < 2; t++) if (flags[t] != null && flags[t].carrier == id) DropFlag(t);
    }
    void ReturnFlag(int team)
    {
        var flag = flags[team];
        flag.carrier = 0; flag.atBase = true; flag.position = flag.home;
    }

    void TickOrbs()
    {
        foreach (var orb in orbs)
        {
            if (orb.kind == 0) { if (LootOn) TickHealSpot(orb); continue; }
            if (!orb.active) { if (LootOn && Time.time >= orb.respawnAt) orb.active = true; continue; }
            foreach (var f in fighters.Values)
            {
                float reach = RunAmulets.Get(f.id).Has(Amulet.Magnet) ? MagnetReach : .65f;
                if ((orb.kind == 3 && f.shield >= ShieldAmount) || !TryPosition(f.id, out var p) || Vector2.Distance(p, orb.position) > reach) continue;
                if (orb.kind == 1) f.speedUntil = Time.time + SpeedTime;
                else if (orb.kind == 2) f.damageUntil = Time.time + DamageTime;
                else f.shield = ShieldAmount;
                Award(f, PowerCoins);
                orb.active = false; orb.respawnAt = Time.time + 25f;
                break;
            }
        }
        foreach (var f in fighters.Values) { f.fast = Time.time < f.speedUntil; f.strong = Time.time < f.damageUntil; }
    }

    // =====================================================================
    //  XARXA
    // =====================================================================
    static byte Tenths(float until) => (byte)Mathf.Clamp(Mathf.CeilToInt((until - Time.time) * 10f), 0, 255);

    byte[] StateFrame() => NetProtocol.Frame(Msg.PvpState, w =>
    {
        w.Write(NetSession.SceneToken()); w.Write((byte)State); w.Write(Winner); w.Write(Clock); w.Write(PlayTime); w.Write(ZoneRadius);
        w.Write(ZoneCentre.x); w.Write(ZoneCentre.y);
        foreach (var c in zoneCentres) { w.Write(c.x); w.Write(c.y); }
        w.Write(NexusHealth[0]); w.Write(NexusHealth[1]); w.Write(nexusShieldUntil[0]); w.Write(nexusShieldUntil[1]); w.Write(Score[0]); w.Write(Score[1]); w.Write((byte)participants); w.Write((byte)Round); w.Write(Prep); w.Write((ushort)S.DuelPicks); w.Write((ushort)S.DuelSuggest); w.Write(LootOn);
        for (int t = 0; t < 2; t++)
        {
            var f = flags[t];
            w.Write(f?.carrier ?? 0); w.Write(f?.position.x ?? 0f); w.Write(f?.position.y ?? 0f); w.Write(f?.atBase ?? true);
        }
        w.Write((byte)orbs.Count);
        foreach (var orb in orbs) w.Write(orb.active);
        w.Write((byte)fighters.Count);
        foreach (var f in fighters.Values)
        {
            w.Write(f.id); w.Write(f.health); w.Write((byte)f.team); w.Write(f.alive); w.Write(f.respawn); w.Write(f.kills);
            w.Write(Tenths(f.speedUntil)); w.Write(Tenths(f.damageUntil)); w.Write((byte)Mathf.Clamp(f.shield, 0, 255)); w.Write((short)Mathf.Min(f.coins, 30000)); w.Write((short)Mathf.Min(f.earned, 30000));
        }
    });

    public void ReadState(BinaryReader r)
    {
        if (r.ReadInt32() != NetSession.SceneToken()) return;
        State = (Phase)r.ReadByte(); Winner = r.ReadInt32(); Clock = r.ReadSingle(); PlayTime = r.ReadSingle(); ZoneRadius = r.ReadSingle();
        ZoneCentre = new Vector2(r.ReadSingle(), r.ReadSingle());
        for (int i = 0; i < zoneCentres.Length; i++) zoneCentres[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
        NexusHealth[0] = r.ReadInt32(); NexusHealth[1] = r.ReadInt32(); nexusShieldUntil[0] = r.ReadSingle(); nexusShieldUntil[1] = r.ReadSingle(); Score[0] = r.ReadInt32(); Score[1] = r.ReadInt32(); participants = r.ReadByte(); Round = r.ReadByte(); Prep = r.ReadBoolean(); S.ApplyDuelMatchState(r.ReadUInt16(), r.ReadUInt16()); LootOn = r.ReadBoolean();
        for (int t = 0; t < 2; t++)
        {
            int carrier = r.ReadInt32(); var position = new Vector2(r.ReadSingle(), r.ReadSingle()); bool atBase = r.ReadBoolean();
            if (flags[t] == null) continue;
            flags[t].carrier = carrier; flags[t].position = position; flags[t].atBase = atBase;
        }
        int orbCount = r.ReadByte();
        for (int i = 0; i < orbCount; i++) { bool active = r.ReadBoolean(); if (i < orbs.Count) orbs[i].active = active; }
        int count = r.ReadByte();
        var seen = new HashSet<int>();
        for (int i = 0; i < count; i++)
        {
            int id = r.ReadInt32();
            if (!fighters.TryGetValue(id, out var f)) fighters[id] = f = new Fighter { id = id };
            f.health = r.ReadInt32(); f.team = r.ReadByte(); f.alive = r.ReadBoolean(); f.respawn = r.ReadSingle(); f.kills = r.ReadInt32();
            byte speedLeft = r.ReadByte(), damageLeft = r.ReadByte(); f.shield = r.ReadByte(); f.coins = r.ReadInt16(); f.earned = r.ReadInt16();
            f.fast = speedLeft > 0; f.strong = damageLeft > 0;
            f.speedUntil = f.fast ? Time.time + speedLeft / 10f : 0f;
            f.damageUntil = f.strong ? Time.time + damageLeft / 10f : 0f;
            seen.Add(id);
        }
        foreach (int id in new List<int>(fighters.Keys)) if (!seen.Contains(id)) fighters.Remove(id);
    }

    // =====================================================================
    //  CADA FOTOGRAMA
    // =====================================================================
    void Update()
    {
        if (!NetSession.Active) return;
        if (Host) HostTick(Time.deltaTime);
        LocalLifeCycle();
        if (Mode == RoomMode.Duel && !Prep && !loadoutGiven && player != null) GiveLoadout(); // v1.7.1: en acabar la preparació, cadascú rep les armes triades
        WatchAmulets();
        WatchZone();
        BankCoins();
        HideDungeonHud();
        UpdateViews();
        UpdateHud();
    }

    void LocalLifeCycle()
    {
        var me = Local;
        if (me == null || player == null) return;
        if (shownHealth.TryGetValue(me.id, out int before) && me.health < before)
        {
            Fx.DamageNumber(player.transform.position, before - me.health, new Color(1f, .35f, .35f));
            Camera.main?.GetComponent<CameraFollow>()?.ShakeCamera(.15f, .12f);
        }
        shownHealth[me.id] = me.health;

        // 1 contra 1: cada ronda nova, tots tornen al seu punt d'eixida
        if (Round != seenRound)
        {
            seenRound = Round;
            if (Mode == RoomMode.Duel && me.alive && player.gameObject.activeInHierarchy) Teleport(me);
        }

        if (!me.alive && !localDead)
        {
            localDead = true;
            Fx.Burst(player.transform.position, TeamColor(me), 18, 3.5f);
            player.GetComponent<PlayerAttack>()?.DropAllOnDeath(IsTeamStartingWeapon);
            player.GetComponent<HealInventory>()?.DropAllOnDeath();
            Spectate.Begin(player.transform);
            player.gameObject.SetActive(false);
        }
        else if (me.alive && localDead)
        {
            localDead = false;
            Spectate.Stop();
            Teleport(me);
            player.Revive();
        }
    }

    // En PvP no hi ha cors ni monedes: la vida és la barra de dalt (les cures i els amulets sí que hi són)
    float nextHudCheck;
    void HideDungeonHud()
    {
        if (Time.unscaledTime < nextHudCheck) return;
        nextHudCheck = Time.unscaledTime + .25f;
        // El radar també s'amaga: ensenyaria qui està dins d'un matoll
        foreach (var name in new[] { "Heart1", "Heart2", "Heart3", "Heart4", "Heart5", "Radar" })
        {
            var element = GameObject.Find(name);
            if (element != null) element.SetActive(false);
        }
    }

    Color TeamColor(Fighter f) => Teams ? TeamColors[Mathf.Clamp(f.team, 0, 1)] : f.id == Me ? TeamColors[0] : TeamColors[1];

    // El nom de cadascú, del color del seu equip (va al final del fotograma: l'avatar també toca el text)
    void LateUpdate()
    {
        foreach (var avatar in FindObjectsByType<RemoteAvatar>(FindObjectsSortMode.None))
            if (fighters.TryGetValue(avatar.playerId, out var f))
            {
                var text = avatar.GetComponentInChildren<TMP_Text>(true);
                if (text != null) text.color = TeamColor(f);
            }
        var me = Local;
        if (me == null || player == null) return;
        var nameTag = player.GetComponent<PlayerNameTag>();
        if (nameTag != null && nameTag.playerNameText != null) nameTag.playerNameText.color = TeamColor(me);
        if (barPosition == 4 && lifeBar != null && Camera.main != null)
        {
            Vector3 at = nameTag != null && nameTag.playerNameText != null
                ? nameTag.playerNameText.transform.position - Vector3.up * .22f
                : player.transform.position + Vector3.up * .53f;
            Vector2 pixel = Camera.main.WorldToScreenPoint(at);
            // Si el HUD es dibuixa amb una càmera (les captures ho fan), el càlcul l'ha de saber
            var drawn = canvas.GetComponent<Canvas>();
            var uiCamera = drawn.renderMode == RenderMode.ScreenSpaceOverlay ? null : drawn.worldCamera;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, pixel, uiCamera, out var point))
                lifeBar.anchoredPosition = point;
        }
    }

    void UpdateViews()
    {
        var me = Local;
        var present = new HashSet<int>();
        foreach (var avatar in FindObjectsByType<RemoteAvatar>(FindObjectsSortMode.None))
        {
            if (!fighters.TryGetValue(avatar.playerId, out var f)) continue;
            bool opponent = IsOpponent(avatar.playerId);
            var target = avatar.GetComponentInChildren<PvpTarget>(true);
            if (opponent && target == null) PvpTarget.Create(avatar.transform, avatar.playerId, .33f);
            else if (!opponent && target != null) Destroy(target.gameObject);
            bool concealed = opponent && player != null && Concealed(player.transform.position, f.id, avatar.transform.position);
            Hide(avatar, concealed);
            Mark(f, avatar.transform.position, f.alive && !avatar.Down && !concealed);
            present.Add(f.id);
        }
        if (me != null && player != null) { Mark(me, player.transform.position, me.alive); present.Add(me.id); }
        foreach (var entry in bars) if (!present.Contains(entry.Key)) SetBar(entry.Value, false);
        foreach (var entry in shieldBars) if (!present.Contains(entry.Key) && entry.Value != null) entry.Value.enabled = false;

        if (zoneView != null)
        {
            bool hasNext = NextZone(out var nextCentre, out float nextRadius) && State == Phase.Playing;
            zoneView.Draw(ZoneCentre, ZoneRadius, me != null && me.alive && player != null && player.gameObject.activeInHierarchy ? (Vector2?)(Vector2)player.transform.position : null,
                hasNext ? (Vector2?)nextCentre : null, nextRadius);
        }
        for (int t = 0; t < 2; t++)
        {
            if (nexusViews[t] != null)
            {
                float k = Mathf.Clamp01(NexusHealth[t] / (float)NexusMaxHealth);
                nexusViews[t].SetHealth(k);
                float shieldLeft = NexusShieldLeft(t);
                nexusShields[t].enabled = shieldLeft > 0f;
                if (shieldLeft > 0f)
                    nexusShields[t].color = new Color(.67f, .92f, 1f, .77f + .16f * Mathf.Sin(Time.time * 8f));
                nexusLabels[t].text = shieldLeft > 0f ? NexusHealth[t] + " · ESCUT " + Mathf.CeilToInt(shieldLeft) + " s" : NexusHealth[t].ToString();
                nexusShown[t] = nexusShown[t] < k ? k : Mathf.MoveTowards(nexusShown[t], k, Time.deltaTime * .1f);
                float centre = nexusLabels[t].transform.position.x;
                SetBarFill(nexusFill[t], centre, k);
                SetBarFill(nexusGhost[t], centre, nexusShown[t]);
            }
            if (flags[t] != null && flags[t].view != null)
            {
                Vector2 p = flags[t].position;
                if (flags[t].carrier != 0) p += new Vector2(.28f, .35f);
                flags[t].view.transform.position = p;
                flags[t].view.sortingOrder = PlayerCosmetics.BodyOrder(p.y - (flags[t].carrier != 0 ? .35f : 0f)) + 6;
            }
        }
        foreach (var orb in orbs)
            if (orb.view != null)
            {
                orb.view.enabled = orb.active;
                if (orb.shadow != null) orb.shadow.enabled = orb.active;
                orb.view.transform.position = orb.position + Vector2.up * (Mathf.Sin(Time.time * 3f + orb.position.x) * .06f + .04f);
            }
        if (me != null && me.fast && me.alive && player != null) player.GetComponent<PlayerMovement>()?.BoostSpeed(SpeedBoost, .15f);
        UpdateBushes();
    }

    // ---------- Matolls: dins d'un matoll no et veuen, tret que s'acosten o que dispares ----------
    public const float RevealDistance = 2.3f, RevealAfterShot = 1.2f;
    readonly Dictionary<int, float> lastShot = new Dictionary<int, float>();
    public void NoteShot(int id) => lastShot[id] = Time.time;

    // Es veu targetId des de viewer?
    public bool Concealed(Vector2 viewer, int targetId, Vector2 target)
    {
        var gen = DungeonGenerator.Instance;
        if (gen == null || !gen.IsBushAt(target)) return false;
        if (Mode == RoomMode.Flag && targetId > 0 && (CarrierOf(0) == targetId || CarrierOf(1) == targetId)) return false; // la bandera et delata
        if (lastShot.TryGetValue(targetId, out var when) && Time.time - when < RevealAfterShot) return false;
        return Vector2.Distance(viewer, target) > RevealDistance;
    }

    public bool LocalInBush => player != null && DungeonGenerator.Instance != null && DungeonGenerator.Instance.IsBushAt(player.transform.position);
    readonly List<Vector3Int> faded = new List<Vector3Int>();
    Vector3Int fadedAt = new Vector3Int(int.MinValue, 0, 0);

    // El matoll on estàs es torna mig transparent, per a vore't a tu mateix
    void UpdateBushes()
    {
        var gen = DungeonGenerator.Instance;
        if (gen == null || gen.BushMap == null || player == null) return;
        var here = gen.ground.WorldToCell(player.transform.position);
        bool inside = player.gameObject.activeInHierarchy && gen.HasBush(here);
        var key = inside ? here : new Vector3Int(int.MinValue, 0, 0);
        if (key == fadedAt) return;
        fadedAt = key;
        foreach (var cell in faded) gen.BushMap.SetColor(cell, Color.white);
        faded.Clear();
        if (!inside) return;
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                var cell = here + new Vector3Int(dx, dy, 0);
                if (!gen.HasBush(cell)) continue;
                gen.BushMap.SetColor(cell, new Color(1f, 1f, 1f, .5f));
                faded.Add(cell);
            }
    }

    static void Hide(Component who, bool hidden)
    {
        foreach (var renderer in who.GetComponentsInChildren<Renderer>(true)) renderer.forceRenderingOff = hidden;
    }

    public const float WorldBarHeight = -.55f; // davall de la canica

    // Per a les proves: on està la barra del món d'un jugador i si es veu
    public bool WorldBar(int id, out Vector2 position)
    {
        position = default;
        if (!bars.TryGetValue(id, out var bar)) return false;
        position = bar.back.transform.position;
        return bar.back.enabled;
    }
    public bool LifePanelShown => lifeBar != null && lifeBar.gameObject.activeSelf;

    void Mark(Fighter f, Vector3 position, bool visible)
    {
        if (!bars.TryGetValue(f.id, out var bar))
        {
            var back = Fx.MakeSprite("Barra PvP fons", position, Fx.Disc, new Color(.05f, .05f, .07f, .85f), "Player", 13);
            var fill = Fx.MakeSprite("Barra PvP vida", position, Pixel(), Color.green, "Player", 14);
            back.sprite = Pixel();
            var ring = Fx.MakeSprite("Cercle d'equip", position, Fx.Disc, Color.white, "Player", 0);
            back.sortingLayerName = fill.sortingLayerName = "PlayerName"; // damunt dels matolls
            back.sortingOrder = 900; fill.sortingOrder = 901; // la vida, sempre per damunt
            back.transform.SetParent(transform, true); fill.transform.SetParent(transform, true); ring.transform.SetParent(transform, true);
            bars[f.id] = bar = (back, fill, ring);
        }
        SetBar(bar, visible);
        // v1.7.1: l'escut dels altres es veu com una sub-barra groga davall de la vida
        if (!shieldBars.TryGetValue(f.id, out var yellow))
        {
            yellow = Fx.MakeSprite("Barra PvP escut", position, Pixel(), new Color(1f, .82f, .2f), "Player", 14);
            yellow.sortingLayerName = "PlayerName"; yellow.sortingOrder = 902;
            yellow.transform.SetParent(transform, true);
            shieldBars[f.id] = yellow;
        }
        float sk = Mathf.Clamp01(f.shield / (float)ShieldAmount);
        yellow.enabled = visible && sk > 0f && !(f.id == Me && barPosition != HudLayout.PvpBarLikeRivals);
        if (yellow.enabled)
        {
            yellow.transform.position = position + new Vector3(-.42f * (1f - sk), WorldBarHeight - .1f, 0);
            yellow.transform.localScale = new Vector3(.84f * sk, .05f, 1f);
        }
        if (!visible) return;
        float k = Mathf.Clamp01(f.health / (float)MaxOf(f));
        // La teua només es dibuixa ací si has triat vore-la com la dels rivals
        if (f.id == Me && barPosition != HudLayout.PvpBarLikeRivals) { bar.back.enabled = false; bar.fill.enabled = false; }
        bar.back.transform.position = position + new Vector3(0, WorldBarHeight, 0);
        bar.back.transform.localScale = new Vector3(.9f, .13f, 1f);
        bar.fill.transform.position = position + new Vector3(-.42f * (1f - k), WorldBarHeight, 0);
        bar.fill.transform.localScale = new Vector3(.84f * k, .08f, 1f);
        bar.fill.color = k > .5f ? new Color(.35f, .9f, .4f) : k > .25f ? new Color(1f, .75f, .25f) : new Color(1f, .3f, .25f);
        var color = TeamColor(f); color.a = .45f;
        bar.ring.color = color;
        bar.ring.sortingOrder = PlayerCosmetics.BodyOrder(position.y) - 4; // darrere de la canica i de la seua ombra
        bar.ring.transform.position = position + new Vector3(0, -.28f, 0);
        bar.ring.transform.localScale = new Vector3(.85f, .4f, 1f);
    }

    static void SetBar((SpriteRenderer back, SpriteRenderer fill, SpriteRenderer ring) bar, bool visible)
    { bar.back.enabled = visible; bar.fill.enabled = visible; bar.ring.enabled = visible; }

    // =====================================================================
    //  DIBUIX
    // =====================================================================
    static Sprite pixel, flagSprite;
    internal static Sprite Pixel()
    {
        if (pixel != null) return pixel;
        var tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
        tex.SetPixel(0, 0, Color.white); tex.Apply();
        return pixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), Vector2.one * .5f, 1f);
    }

    static Sprite Art(string[] rows, System.Func<char, Color> palette, float pixelsPerUnit)
    {
        var tex = new Texture2D(rows[0].Length, rows.Length) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++) tex.SetPixel(x, rows.Length - 1 - y, palette(rows[y][x]));
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * .5f, pixelsPerUnit);
    }

    static Color Ink(char c) => c == '#' ? new Color(.1f, .08f, .1f) : c == 'o' ? Color.white : c == 's' ? new Color(.72f, .72f, .76f) : Color.clear;
    static Sprite FlagSprite() => flagSprite != null ? flagSprite : flagSprite = Art(new[] {
        ".##.........", ".##ooooo....", ".##oooooooo.", ".##ooooooooo", ".##ssoooooo.", ".##...ssoo..", ".##.........",
        ".##.........", ".##.........", ".##.........", "####........", "####........" }, Ink, 14f);
    static readonly Sprite[] itemSprites = new Sprite[4];
    static Sprite ItemSprite(int kind)
    {
        if (itemSprites[kind] != null) return itemSprites[kind];
        string drawn = kind == 1 ? "Velocitat" : kind == 2 ? "Mal" : kind == 3 ? "Escut" : null;
        if (drawn != null && Resources.Load<Sprite>("Pixel/PvpItems/" + drawn) is Sprite loaded) return itemSprites[kind] = loaded;
        string[][] art =
        {
            new[] { "...####...", "...#gg#...", "...#gg#...", "####gg####", "#gggggggg#", "#gggggggg#", "####gg####", "...#gg#...", "...#gg#...", "...####..." },
            new[] { ".....####.", "....#wgg#.", "...#wgg#..", "..#wgg#...", ".#wgggggg#", ".####wgg#.", "....#wg#..", "...#wg#...", "..#wg#....", "..###....." },
            new[] { "........##", ".......#w#", "......#wg#", ".....#wg#.", ".##.#wg#..", ".#g#wg#...", "..#ggg#...", "...#gg#...", "..#g#g##..", ".##..###.." },
            new[] { "##########", "#wwggggg#.", "#wgggggg#.", "#wgg##gg#.", "#wg####g#.", "#wgg##gg#.", ".#wgggg#..", "..#ggg#...", "...#g#....", "....#....." },
        };
        var color = ItemColors[kind];
        return itemSprites[kind] = Art(art[kind], c => c == '#' ? new Color(.07f, .08f, .13f) : c == 'g' ? color : c == 'w' ? Color.Lerp(color, Color.white, .65f) : Color.clear, 17f);
    }

    void BuildNexus(int team)
    {
        Vector2 position = World(PvpArena.NexusCell(team));
        var view = NexusArt.Build(transform, position, team);
        var body = new GameObject("Pedestal sòlid");
        body.transform.SetParent(view.transform, false);
        var solid = body.AddComponent<BoxCollider2D>(); solid.size = new Vector2(1.5f, .6f); solid.offset = new Vector2(0f, -.3f);
        var pedestal = body.AddComponent<PvpNexusBody>();
        nexusViews[team] = view;
        var barrier = Fx.MakeSprite("Escut del nexe", position + Vector2.up * .54f, NexusShieldSprite(), Color.white, "PlayerName", 899);
        barrier.transform.SetParent(view.transform, true);
        barrier.transform.localScale = Vector3.one * 2.55f;
        barrier.enabled = false;
        nexusShields[team] = barrier;
        // Barra de vida: marc fosc, rastre blanc del mal que acaba de rebre i la vida del color de l'equip
        Vector2 bar = position + Vector2.up * 2.12f;
        NexusPiece("Marc de la barra", bar, new Vector2(NexusBarWidth + .14f, .46f), new Color(.04f, .03f, .07f, .96f), 902);
        NexusPiece("Fons de la barra", bar, new Vector2(NexusBarWidth, .32f), new Color(.2f, .18f, .24f, 1f), 903);
        nexusGhost[team] = NexusPiece("Mal recent", bar, new Vector2(NexusBarWidth, .32f), new Color(1f, .96f, .86f, 1f), 904);
        nexusFill[team] = NexusPiece("Vida", bar, new Vector2(NexusBarWidth, .32f), Color.Lerp(TeamColors[team], Color.black, .12f), 905);
        nexusLabels[team] = NexusText(bar, 2.5f, 907);
        var name = NexusText(bar + Vector2.up * .46f, 2.7f, 907);
        name.text = team == 0 ? "NEXE BLAU" : "NEXE ROIG";
        name.color = Color.Lerp(TeamColors[team], Color.white, .35f);
        var me = Local;
        if (me != null && me.team != team)
        {
            var target = PvpTarget.Create(view.transform, -(team + 1), 1.2f);
            target.transform.localPosition = new Vector3(0f, .25f, 0f);
            pedestal.target = target;
        }
    }

    static Sprite NexusShieldSprite()
    {
        if (nexusShieldSprite != null) return nexusShieldSprite;
        const int size = 32;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float radius = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f));
                byte alpha = radius > 15.5f ? (byte)0 : radius > 13.8f ? (byte)255 : radius > 12.5f ? (byte)105 : (byte)47;
                pixels[y * size + x] = new Color32(192, 245, 255, alpha);
            }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        nexusShieldSprite = Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * .5f, size);
        return nexusShieldSprite;
    }

    SpriteRenderer NexusPiece(string name, Vector2 at, Vector2 size, Color color, int order)
    {
        var piece = Fx.MakeSprite(name, at, Pixel(), color, "PlayerName", order);
        piece.transform.SetParent(transform, true);
        piece.transform.localScale = new Vector3(size.x, size.y, 1f);
        return piece;
    }

    TextMeshPro NexusText(Vector2 at, float size, int order)
    {
        var text = new GameObject("Text del nexe").AddComponent<TextMeshPro>();
        text.transform.SetParent(transform, false);
        text.transform.position = at;
        text.fontSize = size; text.fontStyle = FontStyles.Bold; text.alignment = TextAlignmentOptions.Center;
        text.rectTransform.sizeDelta = new Vector2(4f, .6f);
        text.sortingLayerID = SortingLayer.NameToID("PlayerName"); text.sortingOrder = order;
        return text;
    }

    // La barra es buida cap a l'esquerra; el rastre blanc la seguix un moment després
    static void SetBarFill(SpriteRenderer bar, float centreX, float k)
    {
        var at = bar.transform.position;
        bar.transform.position = new Vector3(centreX - NexusBarWidth * (1f - k) * .5f, at.y, at.z);
        bar.transform.localScale = new Vector3(NexusBarWidth * k, bar.transform.localScale.y, 1f);
    }

    void BuildZone() => zoneView = PvpZoneView.Create(transform, PvpArena.Size.x);

    void BuildHud()
    {
        canvas = UIKit.Canvas("HUD PvP", 88); // v1.7.1: just davall del menú de pausa (90); amb 90 la barra de vida es veia damunt del menú
        var top = UIKit.Box(canvas.transform, Vector2.zero, new Vector2(660, 118), new Color(.02f, .05f, .08f, .86f), "PvP");
        top.anchorMin = top.anchorMax = new Vector2(.5f, 1f); top.pivot = new Vector2(.5f, 1f); top.anchoredPosition = new Vector2(0, -8);
        title = UIKit.Text(top, "", new Vector2(0, 36), new Vector2(640, 30), 22, TextAlignmentOptions.Center, UIKit.Gold);
        info = UIKit.Text(top, "", new Vector2(0, 6), new Vector2(640, 30), 19, TextAlignmentOptions.Center);
        topPanel = top;
        top.gameObject.SetActive(Mode != RoomMode.BattleRoyale);
        var back = UIKit.Box(canvas.transform, Vector2.zero, new Vector2(LifeBarWidth, 36), new Color(.06f, .09f, .13f, .95f), "Barra");
        back.GetComponent<Image>().raycastTarget = false;
        lifeBar = back;
        healthFill = LifeFill(back, "Vida", 28, 0, new Color(.19f, .58f, .31f));
        shieldFill = LifeFill(back, "Escut", 7, -10, new Color(1f, .76f, .22f));
        healthText = Counter(back, new Vector2(-111, 3), ItemSprite(0), "Vida", Color.white, 133);
        shieldText = Counter(back, new Vector2(36, 3), ItemSprite(3), "Escut", new Color(1f, .86f, .48f), 76);
        shieldValue = (RectTransform)shieldText.transform.parent;
        // Velocitat, mal, escut i matolls: icones damunt de la hotbar, sense tapar cap barra
        effects = new PvpEffects(canvas.transform, FreeAboveHotbar, new[] { ItemSprite(1), ItemSprite(2), ItemSprite(3), BushSprite() },
            new[] { ItemColors[1], ItemColors[2], ItemColors[3], new Color(.55f, .94f, .55f) });
        if (Mode == RoomMode.Nexus)
            for (int t = 0; t < 2; t++)
            {   // blau a l'esquerra i roig a la dreta; cadascuna es buida cap al centre de la pantalla
                var frame = UIKit.Box(top, new Vector2(t == 0 ? -166 : 166, 5), new Vector2(312, 32), new Color(.14f, .12f, .17f, 1f), t == 0 ? "Nexe blau" : "Nexe roig");
                var filled = UIKit.Box(frame, Vector2.zero, new Vector2(304, 24), Color.Lerp(TeamColors[t], Color.black, .22f), "Vida");
                filled.anchorMin = filled.anchorMax = filled.pivot = new Vector2(t, .5f);
                filled.anchoredPosition = new Vector2(t == 0 ? 4 : -4, 0);
                hudNexusFill[t] = filled;
                hudNexusText[t] = UIKit.Text(frame, "", Vector2.zero, new Vector2(304, 30), 18, TextAlignmentOptions.Center);
            }
        banner = UIKit.Text(canvas.transform, "", new Vector2(0, 80), new Vector2(1200, 200), 54, TextAlignmentOptions.Center, UIKit.Gold);
        banner.raycastTarget = false;
        if (NetSession.IsHost)
        {
            lobbyButton = UIKit.Button(canvas.transform, "TORNAR AL LOBBY", new Vector2(0, -90), new Vector2(330, 54), () => S.BackToLobby(), UIKit.Style.Primary, 20);
            lobbyButton.rect.gameObject.SetActive(false);
        }
        miniMap = PvpMiniMap.Create(canvas.transform, this);
        if (Mode == RoomMode.BattleRoyale) BuildRoyaleCounters();
        barPosition = -1;
        PlaceLifeBar();
    }

    static RectTransform LifeFill(RectTransform parent, string label, float height, float y, Color color)
    {
        var fill = UIKit.Box(parent, Vector2.zero, new Vector2(LifeBarWidth - 8f, height), color, label);
        fill.GetComponent<Image>().raycastTarget = false;
        fill.anchorMin = fill.anchorMax = fill.pivot = new Vector2(0f, .5f);
        fill.anchoredPosition = new Vector2(4, y);
        return fill;
    }

    static TextMeshProUGUI Counter(Transform parent, Vector2 at, Sprite sprite, string label, Color color, float width)
    {
        var group = UIKit.Empty(parent, label);
        group.anchorMin = group.anchorMax = Vector2.one * .5f;
        group.sizeDelta = Vector2.zero;
        group.anchoredPosition = at;
        var icon = UIKit.Picture(group, sprite, Vector2.zero, Vector2.one * 22f);
        icon.raycastTarget = false;
        icon.gameObject.AddComponent<Outline>().effectColor = new Color32(12, 17, 27, 245);
        var text = UIKit.Text(group, "", new Vector2(16 + width * .5f, 0), new Vector2(width, 28), 20,
            TextAlignmentOptions.MidlineLeft, color);
        text.outlineColor = new Color32(15, 17, 24, 255);
        text.outlineWidth = .2f;
        text.raycastTarget = false;
        return text;
    }

    void BuildRoyaleCounters()
    {
        var row = UIKit.Empty(canvas.transform, "Estadístiques Battle Royale");
        row.anchorMin = row.anchorMax = row.pivot = new Vector2(0f, 1f);
        row.sizeDelta = new Vector2(240, 56);
        row.anchoredPosition = new Vector2(PvpMiniMap.Margin, -(miniMap?.Bottom ?? PvpMiniMap.Margin) - 6f);
        aliveText = Counter(row, new Vector2(-104, 13), Art(new[] {"..oo..", ".oooo.", "..oo..", ".oooo.", "oooooo", "o.oo.o"}, Ink, 6), "Vius", Color.white, 55);
        killsText = Counter(row, new Vector2(-33, 13), Art(new[] {".oooo.", "oooooo", "o.oo.o", "oooooo", ".o..o.", ".oooo."}, Ink, 6), "Eliminacions", Color.white, 55);
        zoneText = Counter(row, new Vector2(-104, -14), Art(new[] {".oooo.", "o..o.o", "o..o.o", "o..ooo", "o....o", ".oooo."}, Ink, 6), "Zona", Color.white, 190);
    }

    // On comença l'espai lliure damunt de la hotbar, en unitats d'este HUD (1600×900). El nom de l'arma puja en
    // mòbil (les cures van damunt de les armes) i quan els cors o les monedes van damunt de la hotbar (HotbarUI.SetHudAbove).
    public static float AboveHotbar(bool mobile, bool hudAbove) => mobile ? (hudAbove ? 308f : 246f) : hudAbove ? 191f : 146f;
    static float FreeAboveHotbar => AboveHotbar(MobileInput.Active, HudLayout.HealthPosition == 3 || HudLayout.CoinPosition == 3);
    // «Damunt de la hotbar»: la vida va pegada a les caselles (en mòbil, a les cures) i el nom de l'arma puja damunt
    public static float LifeOnHotbar(bool mobile, bool hudAbove) => mobile ? (hudAbove ? 227f : 183f) : hudAbove ? 140f : 96f;
    static bool HudAbove => HudLayout.HealthPosition == 3 || HudLayout.CoinPosition == 3;
    // Les icones d'efectes van damunt de tot; si la vida va damunt de la hotbar, damunt del nom de l'arma
    float EffectsHeight => barPosition != 1 ? FreeAboveHotbar : MobileInput.Active ? (HudAbove ? 308f : 264f) : HudAbove ? 220f : 178f;
    public PvpEffects Effects => effects;

    static Sprite bushSprite;
    static Sprite BushSprite() => bushSprite != null ? bushSprite : bushSprite = Art(new[] {
        "....####....", "..##gwgg##..", ".#ggwgggggg#", "#gwgggg#ggg#", "#ggg#gggwgg#", "#gggggg#ggg#", ".#gg#gggggg#", "..###gg###..", ".....##....." },
        c => c == '#' ? new Color(.05f, .16f, .08f) : c == 'g' ? new Color(.3f, .68f, .32f) : c == 'w' ? new Color(.62f, .92f, .52f) : Color.clear, 12f);

    // La barra curta ajunta la vida i l'escut sense deformar les lletres ni les icones
    void SetLifeBarWidth(float width)
    {
        lifeBar.sizeDelta = new Vector2(width, 36);
        lifeFillWidth = width - 8f;
        bool shorter = width < LifeBarWidth;
        var health = (RectTransform)healthText.transform.parent;
        health.anchoredPosition = new Vector2(-width / 2f + (shorter ? 22f : 37f), 3);
        shieldValue.anchoredPosition = new Vector2(shorter ? width / 2f - 66f : 36f, 3);
        SetCounterWidth(healthText, shorter ? 100f : 133f);
        SetCounterWidth(shieldText, shorter ? 44f : 76f);
    }

    static void SetCounterWidth(TextMeshProUGUI text, float width)
    {
        text.rectTransform.sizeDelta = new Vector2(width, 28);
        text.rectTransform.anchoredPosition = new Vector2(16 + width * .5f, 0);
    }

    // On va la teua barra: 0 davall del marcador · 1 damunt de la hotbar · 2 baix a l'esquerra · 3 davall del minimapa
    // · 4 davall del nom, amb número · 5 fina davall de la canica, com la dels rivals (el panell s'amaga)
    void PlaceLifeBar()
    {
        if (lifeBar == null) return;
        int wanted = HudLayout.PvpBarPosition;
        if (wanted == 0 && Mode == RoomMode.BattleRoyale) wanted = 1;
        if (wanted == barPosition) return;
        barPosition = wanted;
        float height = wanted == 0 ? 118f : 80f; // sense la barra, el marcador és més baix
        topPanel.sizeDelta = new Vector2(660, height);
        title.rectTransform.anchoredPosition = new Vector2(0, height / 2f - 23f);
        info.rectTransform.anchoredPosition = new Vector2(0, height / 2f - 53f);
        for (int t = 0; t < 2; t++)
            if (hudNexusFill[t] != null)
                ((RectTransform)hudNexusFill[t].parent).anchoredPosition = new Vector2(t == 0 ? -166 : 166, height / 2f - 54f);
        lifeBar.SetParent(wanted == 0 ? topPanel : canvas.transform, false);
        lifeBar.localScale = Vector3.one * (wanted == 4 ? .54f : 1f);
        SetLifeBarWidth(wanted == 4 ? ShortLifeBarWidth : LifeBarWidth);
        Vector2 corner = wanted == 1 ? new Vector2(.5f, 0f) : wanted == 2 ? Vector2.zero : wanted == 3 ? new Vector2(0f, 1f) : new Vector2(.5f, .5f);
        lifeBar.anchorMin = lifeBar.anchorMax = lifeBar.pivot = corner;
        lifeBar.anchoredPosition = wanted == 1 ? new Vector2(0, LifeOnHotbar(MobileInput.Active, HudAbove)) : wanted == 2 ? new Vector2(18, 18) :
            wanted == 3 ? new Vector2(PvpMiniMap.Margin, -((miniMap != null ? miniMap.Bottom : 0f) + (Mode == RoomMode.BattleRoyale ? 70f : 8f))) : new Vector2(0, -32);
    }

    void UpdateHud()
    {
        PlaceLifeBar();
        var me = Local;
        if (CoinCounter.instance != null) CoinCounter.instance.ShowPvpCoins(me?.coins ?? 0);
        string team = me != null && Teams ? (me.team == 0 ? " · <color=#59A6FF>EQUIP BLAU</color>" : " · <color=#FF6159>EQUIP ROIG</color>") : "";
        title.text = RoomModes.Label(Mode) + team + (Solo ? " · PRÀCTICA" : "");
        int alive = 0; foreach (var f in fighters.Values) if (f.alive) alive++;
        if (aliveText != null)
        {
            aliveText.text = alive.ToString();
            killsText.text = (me?.kills ?? 0).ToString();
            zoneText.text = ZoneLabel();
        }
        info.text = Mode == RoomMode.Duel ? "RONDA " + Round + "   <color=#59A6FF>" + Score[0] + "</color>  —  <color=#FF6159>" + Score[1] + "</color>   (a " + DuelRoundsToWin + ")"
            : Mode != RoomMode.Flag ? ""
            : "<color=#59A6FF>" + Score[0] + "</color>  —  <color=#FF6159>" + Score[1] + "</color>   (a " + FlagsToWin + ")" +
              (me != null && (CarrierOf(0) == me.id || CarrierOf(1) == me.id) ? "  <color=#FFD35A>PORTES LA BANDERA!</color>" : "");
        for (int t = 0; t < 2; t++)
            if (hudNexusFill[t] != null)
            {
                hudNexusFill[t].sizeDelta = new Vector2(304f * Mathf.Clamp01(NexusHealth[t] / (float)NexusMaxHealth), 24);
                hudNexusText[t].text = "NEXE " + (t == 0 ? "BLAU  " : "ROIG  ") + NexusHealth[t] + (NexusShieldLeft(t) > 0f ? " · ESCUT" : "");
            }
        int health = me?.health ?? 0, full = me != null ? MaxOf(me) : MaxHealth;
        int shield = me?.shield ?? 0;
        healthText.text = health + " / " + full;
        bool playing = me != null && me.alive && State == Phase.Playing;
        effects.Timed(PvpEffects.Speed, playing && me.fast ? me.speedUntil - Time.time : 0f);
        effects.Timed(PvpEffects.Damage, playing && me.strong ? me.damageUntil - Time.time : 0f);
        effects.Amount(PvpEffects.Shield, playing ? shield / (float)ShieldAmount : 0f);
        effects.Amount(PvpEffects.Hidden, playing && LocalInBush ? 1f : 0f, false);
        effects.Arrange(EffectsHeight);
        if (barPosition == 1) lifeBar.anchoredPosition = new Vector2(0f, LifeOnHotbar(MobileInput.Active, HudAbove));
        // Mal rebut (vida o escut que baixen): la barra parpelleja en roig i es sacseja
        if (lifeFlash == null) lifeFlash = HudHitFlash.Attach(lifeBar);
        if (me != null && me.alive && lastLifeSeen >= 0 && health + shield < lastLifeSeen) lifeFlash.Pulse();
        lastLifeSeen = me != null && me.alive ? health + shield : -1;
        healthFill.sizeDelta = new Vector2(lifeFillWidth * Mathf.Clamp01(health / (float)full), 28);
        shieldFill.sizeDelta = new Vector2(lifeFillWidth * Mathf.Clamp01(shield / (float)ShieldAmount), 7);
        shieldText.text = shield.ToString();
        shieldValue.gameObject.SetActive(shield > 0);
        lifeBar.gameObject.SetActive(me != null && barPosition != HudLayout.PvpBarLikeRivals && (barPosition != 4 || me.alive));

        if (State == Phase.Countdown && Prep) banner.text = "PREPARACIÓ";
        else if (State == Phase.Countdown) banner.text = (Mode == RoomMode.Duel && Round > 1 ? "<size=40%>RONDA " + Round + "</size>\n" : "") + Mathf.CeilToInt(Mathf.Max(0f, Clock)).ToString();
        else if (State == Phase.Ended) banner.text = WinnerText();
        else if (me != null && !me.alive && Teams) banner.text = "<size=60%>Reapareixes en " + Mathf.CeilToInt(Mathf.Max(0f, me.respawn)) + "</size>";
        else banner.text = Time.time < noticeUntil ? notice : "";
        if (lobbyButton != null) lobbyButton.rect.gameObject.SetActive(State == Phase.Ended);
    }

    public string WinnerText()
    {
        if (Mode == RoomMode.BattleRoyale) return Winner == Me ? "HAS GUANYAT!" : Winner < 0 ? "EMPAT" : "Guanya " + NetSession.Safe(NameOf(Winner));
        if (Mode == RoomMode.Duel)
            foreach (var f in fighters.Values)
                if (f.team == Winner) return (Winner == 0 ? "<color=#59A6FF>" : "<color=#FF6159>") + (f.id == Me ? "HAS GUANYAT!" : "GUANYA " + NetSession.Safe(NameOf(f.id))) + "</color>\n<size=40%>" + Score[0] + " — " + Score[1] + "</size>";
        return Winner == 0 ? "<color=#59A6FF>GUANYA L'EQUIP BLAU</color>" : "<color=#FF6159>GUANYA L'EQUIP ROIG</color>";
    }
}
