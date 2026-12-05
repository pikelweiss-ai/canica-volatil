using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// v1.7.1: PVP LLIURE. Al mapa lliure en línia, l'amfitrió pot activar des del panell Creatiu que els jugadors
// es facen mal entre ells. No hi ha rondes, equips ni puntuació: és el mateix mapa, però amb la vida del PvP:
// una barra de 100 (en lloc dels cors). El mal el decidix l'amfitrió; en caure a 0 reapareixes al punt inicial.
public class FreePvp : MonoBehaviour
{
    public const int MaxHp = 100;
    const float SpawnProtection = 1.5f, WorldBarHeight = -.55f;
    public static bool On { get; private set; }
    public static FreePvp Instance { get; private set; }
    static readonly Dictionary<int, int> hp = new Dictionary<int, int>();       // la vida de cada jugador (tots la saben)
    static readonly Dictionary<int, float> protectedUntil = new Dictionary<int, float>(); // només l'amfitrió
    static bool dirty;

    GameObject canvas;
    TextMeshProUGUI label, hpText;
    RectTransform hpBack, hpFill;
    HudHitFlash hpFlash;
    int lastHpSeen = -1;
    float nextSync, nextSend;
    readonly Dictionary<int, (SpriteRenderer back, SpriteRenderer fill)> bars = new Dictionary<int, (SpriteRenderer, SpriteRenderer)>();
    RemoteAvatar[] avatars = new RemoteAvatar[0];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= Loaded;
        SceneManager.sceneLoaded += Loaded;
        Loaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void Loaded(Scene scene, LoadSceneMode mode)
    {
        On = false; dirty = false;
        hp.Clear(); protectedUntil.Clear();
        if (scene.name != CreativeMode.Scene || Instance != null) return;
        new GameObject("PvP lliure").AddComponent<FreePvp>();
    }

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; if (canvas != null) Destroy(canvas); }

    public static int HpOf(int id) => hp.TryGetValue(id, out int value) ? value : MaxHp;

    void Update()
    {
        if (!NetSession.Active) return;
        var s = NetSession.Instance;
        if (label != null) label.gameObject.SetActive(On);
        if (hpBack != null) hpBack.gameObject.SetActive(On);
        if (On)
        {
            UpdateHud(s.LocalId);
            UpdateBars();
            if (NetSession.IsHost && dirty && Time.unscaledTime >= nextSend) { nextSend = Time.unscaledTime + .1f; dirty = false; s.SendAll(HpFrame()); }
        }
        if (Time.unscaledTime < nextSync) return;
        nextSync = Time.unscaledTime + .4f;
        avatars = FindObjectsByType<RemoteAvatar>(FindObjectsSortMode.None);
        // Cada jugador remot porta una diana quan el PVP està actiu (la mateixa que fan servir els modes PvP)
        foreach (var avatar in avatars)
        {
            var target = avatar.GetComponentInChildren<PvpTarget>(true);
            if (On && target == null) PvpTarget.Create(avatar.transform, avatar.playerId, .33f);
            else if (!On && target != null) Destroy(target.gameObject);
        }
        if (!On) foreach (var bar in bars.Values) { if (bar.back != null) Destroy(bar.back.gameObject); if (bar.fill != null) Destroy(bar.fill.gameObject); }
        if (!On) bars.Clear();
    }

    // ---------- Vida: barra del jugador local i barres damunt dels altres ----------
    void BuildHud()
    {
        if (canvas != null) return;
        canvas = UIKit.Canvas("PvP lliure UI", 60);
        label = UIKit.Text(canvas.transform, "PVP ACTIVAT", new Vector2(0, 410), new Vector2(400, 40), 26, TextAlignmentOptions.Center, UIKit.Red);
        hpBack = UIKit.Box(canvas.transform, new Vector2(0, -318), new Vector2(296, 34), new Color(.06f, .09f, .13f, .95f), "Barra de vida PVP");
        hpBack.GetComponent<Image>().raycastTarget = false;
        hpFill = UIKit.Box(hpBack, Vector2.zero, new Vector2(288, 26), new Color(.19f, .58f, .31f), "Vida");
        hpFill.anchorMin = hpFill.anchorMax = hpFill.pivot = new Vector2(0f, .5f);
        hpFill.anchoredPosition = new Vector2(4f, 0f);
        hpFill.GetComponent<Image>().raycastTarget = false;
        hpText = UIKit.Text(hpBack, "VIDA 100", Vector2.zero, new Vector2(288, 30), 19, TextAlignmentOptions.Center);
    }

    void UpdateHud(int me)
    {
        if (hpFill == null) return;
        int value = HpOf(me);
        // Mal rebut: la barra parpelleja en roig i es sacseja
        if (hpFlash == null) hpFlash = HudHitFlash.Attach(hpBack);
        if (lastHpSeen >= 0 && value < lastHpSeen && value > 0) hpFlash.Pulse();
        lastHpSeen = value;
        float k = Mathf.Clamp01(value / (float)MaxHp);
        hpFill.sizeDelta = new Vector2(288f * k, 26f);
        hpFill.GetComponent<Image>().color = k > .5f ? new Color(.19f, .58f, .31f) : k > .25f ? new Color(.85f, .62f, .2f) : new Color(.85f, .25f, .22f);
        hpText.text = "VIDA " + value;
    }

    void UpdateBars()
    {
        foreach (var avatar in avatars)
        {
            if (avatar == null) continue;
            if (!bars.TryGetValue(avatar.playerId, out var bar) || bar.back == null)
            {
                var back = Fx.MakeSprite("Barra PVP fons", avatar.transform.position, PvpMatch.Pixel(), new Color(.05f, .05f, .07f, .85f), "Player", 13);
                var fill = Fx.MakeSprite("Barra PVP vida", avatar.transform.position, PvpMatch.Pixel(), Color.green, "Player", 14);
                back.sortingLayerName = fill.sortingLayerName = "PlayerName";
                back.sortingOrder = 900; fill.sortingOrder = 901;
                bars[avatar.playerId] = bar = (back, fill);
            }
            float k = Mathf.Clamp01(HpOf(avatar.playerId) / (float)MaxHp);
            Vector3 at = avatar.transform.position + new Vector3(0f, WorldBarHeight, 0f);
            bar.back.transform.position = at; bar.back.transform.localScale = new Vector3(.9f, .13f, 1f);
            bar.fill.transform.position = at + new Vector3(-.42f * (1f - k), 0f, 0f);
            bar.fill.transform.localScale = new Vector3(.84f * k, .08f, 1f);
            bar.fill.color = k > .5f ? new Color(.35f, .9f, .4f) : k > .25f ? new Color(1f, .75f, .25f) : new Color(1f, .3f, .25f);
        }
    }

    // ---------- Estat (l'amfitrió el canvia, tots el reben) ----------
    // Dianes: els altres jugadors i les seues torretes (id = PvpMatch.TurretIdBase + jugador)
    public static bool CanHit(int id)
    {
        if (!On || !NetSession.Active) return false;
        int owner = id >= PvpMatch.TurretIdBase ? id - PvpMatch.TurretIdBase : id;
        return NetSession.Instance.Players.ContainsKey(owner);
    }

    // v1.7.1: on és un jugador (per al canó i la detecció de moviment de les torretes). `hero` guarda el jugador local entre crides.
    public static bool TryPosition(int id, ref PlayerHealth hero, out Vector2 position)
    {
        position = default;
        var s = NetSession.Instance;
        if (s == null) return false;
        if (id == s.LocalId)
        {
            if (hero == null) hero = FindFirstObjectByType<PlayerHealth>();
            if (hero == null || !hero.gameObject.activeInHierarchy) return false;
            position = hero.transform.position; return true;
        }
        if (!s.Players.TryGetValue(id, out var peer) || peer.scene != NetSession.SceneToken()) return false;
        position = new Vector2(peer.x, peer.y);
        return true;
    }

    public static void SetOn(bool value)
    {
        if (!NetSession.Active || !NetSession.IsHost || On == value) return;
        Apply(value);
        NetSession.Instance.SendAll(StateFrame());
        if (value) NetSession.Instance.SendAll(HpFrame());
    }

    public static byte[] StateFrame() => NetProtocol.Frame(Msg.FreePvpState, w => { w.Write(NetSession.SceneToken()); w.Write(On); });

    public static void OnState(bool value)
    {
        if (On != value) Apply(value);
    }

    static void Apply(bool value)
    {
        On = value;
        hp.Clear(); protectedUntil.Clear(); dirty = false;
        if (NetSession.Active) foreach (int id in NetSession.Instance.Players.Keys) hp[id] = MaxHp;
        if (Instance != null) Instance.BuildHud();
        var health = FindFirstObjectByType<PlayerHealth>();
        if (health != null) health.SetHeartsHidden(value);
        NetToast.Show(value ? "PVP ACTIVAT: els jugadors es fan mal entre ells" : "PVP DESACTIVAT", 3f);
    }

    // ---------- Vida replicada ----------
    public static byte[] HpFrame() => NetProtocol.Frame(Msg.FreePvpHp, w =>
    {
        w.Write(NetSession.SceneToken());
        w.Write((byte)hp.Count);
        foreach (var entry in hp) { w.Write(entry.Key); w.Write((short)entry.Value); }
    });

    public static void OnHp(int token, System.IO.BinaryReader r)
    {
        int count = r.ReadByte();
        var received = new List<KeyValuePair<int, int>>();
        for (int i = 0; i < count; i++) received.Add(new KeyValuePair<int, int>(r.ReadInt32(), r.ReadInt16()));
        if (token != NetSession.SceneToken() || !On) return;
        int me = NetSession.Instance.LocalId;
        foreach (var entry in received)
        {
            hp[entry.Key] = entry.Value;
            if (entry.Key == me && entry.Value <= 0) LocalDie();
        }
    }

    // El jugador local ha caigut: reapareix al punt inicial (l'amfitrió ja li ha tornat la vida)
    static void LocalDie()
    {
        var health = FindFirstObjectByType<PlayerHealth>();
        if (health == null) return;
        health.PvpRespawn();
        health.SetHeartsHidden(true);
    }

    // ---------- Colps ----------
    // El client que colpeja una diana: el número és seu; el mal el posa l'amfitrió
    public static void LocalHit(int targetId, int weaponDamage, int pvpDamage, Vector3 at)
    {
        if (!CanHit(targetId)) return;
        int damage = pvpDamage > 0 ? pvpDamage : PvpMatch.ScaleDamage(weaponDamage);
        Fx.DamageNumber(at, damage, Color.white);
        var s = NetSession.Instance;
        if (NetSession.IsHost) HostHit(s.LocalId, targetId, damage);
        else s.SendToHost(NetProtocol.Frame(Msg.FreePvpHitReq, w => { w.Write(NetSession.SceneToken()); w.Write(targetId); w.Write(damage); }));
    }

    public static void OnHitRequest(int attacker, int token, int target, int damage)
    {
        if (token == NetSession.SceneToken()) HostHit(attacker, target, damage);
    }

    static void HostHit(int attacker, int target, int damage)
    {
        var s = NetSession.Instance;
        if (!On || !NetSession.IsHost || !s.Players.ContainsKey(attacker)) return;
        if (target >= PvpMatch.TurretIdBase)
        {   // la torreta d'un altre jugador: perd punts de vida (barra de 60)
            int owner = target - PvpMatch.TurretIdBase;
            if (owner == attacker || !s.Players.ContainsKey(owner)) return;
            int wanted = owner == s.LocalId ? 0 : owner;
            foreach (var turret in new List<TurretUnit>(TurretUnit.All))
                if (turret != null && turret.VisualOwner == wanted) { turret.HitPvp(Mathf.Clamp(damage, 1, 60)); break; }
            return;
        }
        if (attacker == target || !s.Players.ContainsKey(target)) return;
        if (protectedUntil.TryGetValue(target, out float until) && Time.time < until) return;
        damage = Mathf.Clamp(damage, 1, 60);
        // L'Escut de vidre para un colp (els amulets també hi són al mapa lliure)
        if (RunAmulets.Get(target).Has(Amulet.GlassShield) && RunAmulets.Apply(target, RunAmulets.Action.Glass, 0, 0)) return;
        int now = HpOf(target) - damage;
        if (now <= 0 && RunAmulets.Get(target).Has(Amulet.PhoenixFeather) && RunAmulets.Apply(target, RunAmulets.Action.Phoenix, 0, 0)) now = MaxHp / 2;
        if (now <= 0)
        {
            // Cau: l'amfitrió avisa amb 0 perquè reaparega i li torna la vida; s'envia tot de seguida
            hp[target] = 0;
            s.SendAll(HpFrame());
            if (target == s.LocalId) LocalDie();
            hp[target] = MaxHp;
            protectedUntil[target] = Time.time + SpawnProtection;
            dirty = true;
            return;
        }
        hp[target] = now;
        dirty = true;
    }
}
