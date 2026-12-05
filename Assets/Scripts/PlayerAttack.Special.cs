using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Alpha v1.3.1: armes amb comportament propi.
//  - Bàcul de torreta: deixa una torreta que dispara sola.      - Llançamines: deixa mines que exploten.
//  - Arc de llum: mantín per carregar, solta per disparar.        - Escut de mirall: mantín el clic per parar i reflectir bales.
//  - Vareta curativa: cura el company que apuntes.                - Ganxo: estira un enemic o t'estira cap a una paret.
// Els efectes (torreta, mines, ganxo) són visibles per a qui les usa; el mal passa per EnemyHealth i, per tant, també online.
public partial class PlayerAttack
{
    float chargeTime;
    int nextMineId;
    TurretUnit turret;
    readonly List<MineUnit> mines = new List<MineUnit>();
    static readonly Dictionary<int, WeaponData> chargedShots = new Dictionary<int, WeaponData>();
    GameObject shieldVisual;
    WeaponData reflectShot;

    // ------------------------------------------------------------ Armes que mantenen el botó
    // Torna true si el tick d'atac ja l'ha gestionat (Arc de llum).
    bool TickSpecialHeld(bool attackPressed)
    {
        WeaponData w = CurrentWeapon;
        if (w == null || w.special == SpecialKind.None) { chargeTime = 0f; HideShield(); return false; }

        if (w.special == SpecialKind.Charge)
        {
            HideShield();
            float full = Mathf.Max(0.3f, w.specialValue) * PvpSlow(w);
            if (attackPressed)
            {
                if (slotCooldown[selectedSlot] <= 0f && sharedAttackCooldown <= 0f)
                    chargeTime = Mathf.Min(full, chargeTime + Time.deltaTime);
            }
            else if (chargeTime > 0f)
            {
                float level = chargeTime / full; chargeTime = 0f;
                if (level >= 0.15f) FireCharged(w, level);
            }
            return true;
        }

        chargeTime = 0f;
        if (w.special == SpecialKind.Shield) { UpdateShield(w, attackPressed); return true; } // l escut no colpeja: v1.4.1, DPS a l àrea
        HideShield();
        return false;
    }

    // De 2 a 7 de dany segons la càrrega (v1.7.1: abans 8; la flecha travessa enemics, com diu l'arma)
    void FireCharged(WeaponData w, float level)
    {
        int damage = Mathf.RoundToInt(Mathf.Lerp(2f, PvpMatch.ArcFullCharge, Mathf.Clamp01(level)));
        if (!chargedShots.TryGetValue(damage, out var shot) || shot == null)
        {
            shot = Instantiate(w); shot.name = w.name; shot.damage = damage; shot.special = SpecialKind.None;
            chargedShots[damage] = shot;
        }
        Shoot(shot);
        SetAttackRecovery(w.cooldown);
        if (level >= 0.95f) Fx.Text(transform.position, "Càrrega total", new Color(1f, 0.9f, 0.4f));
    }

    // L'aim ensenya la càrrega mentre la mantens
    bool ChargeProgress(WeaponData w, out float progress)
    {
        progress = 0f;
        if (w == null || w.special != SpecialKind.Charge || chargeTime <= 0f) return false;
        progress = chargeTime / (Mathf.Max(0.3f, w.specialValue) * PvpSlow(w));
        return true;
    }

    // ------------------------------------------------------------ Armes d'un sol ús
    void UseInstant(WeaponData w)
    {
        switch (w.special)
        {
            case SpecialKind.Turret: PlaceTurret(w); break;
            case SpecialKind.Mine: PlaceMine(w); break;
            case SpecialKind.Grapple: FireGrapple(w); break;
        }
        WeaponSounds.Play(WeaponSounds.ShootClip(w), 0.4f);
        recoil = 0.08f;
    }

    Vector3 SpotInFront(float distance) => TileNav.DropDestination(transform.position, transform.position + (Vector3)(aimDirection * distance));

    // v1.4.1: a quina distància cau l'objecte de les armes de col·locar (l'aim l'usa per a acabar ahí); 0 = no és de col·locar
    const float TurretDistance = 1.2f, MineDistance = 0.9f;
    static float PlaceDistance(WeaponData w) =>
        w == null ? 0f : w.special == SpecialKind.Turret ? TurretDistance : w.special == SpecialKind.Mine ? MineDistance : 0f;

    void PlaceTurret(WeaponData w)
    {
        if (turret != null) turret.Expire();
        var go = new GameObject("Torreta");
        go.transform.position = SpotInFront(TurretDistance);
        turret = go.AddComponent<TurretUnit>();
        turret.Setup(w, transform);
        NetCoop.TurretPlaced(w, go.transform.position);
    }

    void PlaceMine(WeaponData w)
    {
        mines.RemoveAll(m => m == null);
        while (mines.Count >= 3) { mines[0].Expire(); mines.RemoveAt(0); }
        int mineId = ++nextMineId;
        Vector3 position = SpotInFront(MineDistance);
        var go = new GameObject("Mina");
        go.transform.position = position;
        var mine = go.AddComponent<MineUnit>();
        mine.Setup(w, transform, w.specialValue > 0f ? w.specialValue : 1.5f);
        mine.SetNetworkId(NetCoop.Online ? NetSession.Instance.LocalId : 0, mineId, false);
        mines.Add(mine);
        NetCoop.MinePlaced(w, position, mineId);
    }

    void FireGrapple(WeaponData w)
    {
        Vector2 origin = transform.position;
        Vector2 end = origin + aimDirection * w.range;
        foreach (var hit in Physics2D.CircleCastAll(origin, 0.25f, aimDirection, w.range))
        {
            Collider2D c = hit.collider;
            if (c == null || c.transform.IsChildOf(transform)) continue;
            EnemyHealth enemy = c.GetComponentInParent<EnemyHealth>();
            if (enemy != null && !enemy.IsDead)
            {
                end = hit.point;
                RunStats.HitBy = w.weaponName; enemy.TakeHit(w.damage, aimDirection * 2f); RunStats.HitBy = null;
                // El gegant (boss) no es mou; els enemics de l'amfitrió es mouen sols: només se'n va el mal
                if (enemy.GetComponentInParent<EnemyBoss>() == null && !enemy.IsNetProxy)
                    StartCoroutine(PullEnemy(enemy, Mathf.Max(0.5f, w.specialValue)));
                break;
            }
            if (c.isTrigger) continue;
            end = hit.point;
            float distance = Mathf.Max(0f, hit.distance - 0.6f);
            if (distance > 0.5f) GetComponent<PlayerMovement>()?.Dash(aimDirection, distance); // et llances cap a la paret
            break;
        }
        StartCoroutine(RopeFlash(origin, end, w.specialSprite));
    }

    IEnumerator PullEnemy(EnemyHealth enemy, float stopDistance)
    {
        var body = enemy != null ? enemy.GetComponent<Rigidbody2D>() : null;
        for (float t = 0f; t < 0.25f && enemy != null && !enemy.IsDead; t += Time.deltaTime)
        {
            Vector2 target = (Vector2)transform.position + aimDirection * stopDistance;
            Vector2 now = enemy.transform.position;
            Vector2 next = Vector2.MoveTowards(now, target, 22f * Time.deltaTime);
            if (TileNav.Ready() && !TileNav.LineOfSight(now, next, 0.2f)) break;
            if (body != null) body.position = next; else enemy.transform.position = next;
            yield return null;
        }
    }

    // Corda (i harpó, si l'arma en té) que s'allarga fins al punt tocat
    IEnumerator RopeFlash(Vector2 from, Vector2 to, Sprite hook = null)
    {
        Vector2 delta = to - from; float length = delta.magnitude;
        float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
        var rope = Fx.MakeSprite("Corda del ganxo", from, Fx.Disc, new Color(0.85f, 0.75f, 0.5f), "Player", 9);
        rope.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        SpriteRenderer head = null;
        if (hook != null)
        {
            head = Fx.MakeSprite("Harpo", from, hook, Color.white, "Player", 10);
            head.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
        const float flight = 0.1f;
        for (float t = 0f; t < flight; t += Time.deltaTime)
        {
            float k = t / flight; Vector2 tip = from + delta * k;
            if (rope != null) { rope.transform.position = (from + tip) * 0.5f; rope.transform.localScale = new Vector3(delta.magnitude * k, 0.08f, 1f); }
            if (head != null) head.transform.position = tip;
            yield return null;
        }
        if (rope != null) { rope.transform.position = (from + to) * 0.5f; rope.transform.localScale = new Vector3(length, 0.08f, 1f); }
        if (head != null) head.transform.position = to;
        yield return new WaitForSeconds(0.12f);
        if (rope != null) Destroy(rope.gameObject);
        if (head != null) Destroy(head.gameObject);
    }

    // Vareta curativa: si apuntes a un company ferit, el cures 1 cor (només online)
    void TryHealAlly(WeaponData w)
    {
        var session = NetSession.Instance;
        if (session == null || !NetCoop.Online) return;
        float range = w.specialValue > 0f ? w.specialValue : 7f;
        // v1.7.1: el tret de cura no s'atura en el primer company: cura tots els ferits que té en la trajectòria
        var healed = new List<NetPlayer>();
        foreach (var p in session.Players.Values)
        {
            if (p.id == session.LocalId || p.maxHealth <= 0 || p.health >= p.maxHealth || NetCoop.IsDown(p.id)) continue;
            if (p.scene != NetSession.SceneToken() || Time.realtimeSinceStartupAsDouble - p.lastPos > 2) continue;
            Vector2 delta = new Vector2(p.x, p.y) - (Vector2)transform.position;
            if (delta.magnitude > range || Vector2.Angle(aimDirection, delta) > 35f) continue;
            if (TileNav.Ready() && !TileNav.LineOfSight(transform.position, new Vector2(p.x, p.y), 0f, true)) continue;
            healed.Add(p);
        }
        foreach (var p in healed)
        {
            NetCoop.HealAlly(p.id);
            StartCoroutine(RopeFlash(transform.position, new Vector2(p.x, p.y)));
        }
    }

    // ------------------------------------------------------------ Escut de mirall
    // v1.4.1: l'escut té una barra d'energia (5 s seguits). Alçat, gasta; quan no, es recarrega al mateix ritme (1:1) i no
    // es recarrega mentre està alçat. Si s'esgota, no es pot tornar a alçar fins que torna al 20 %.
    // Qui entra a l'àrea de l'escut rep 3 de mal per segon (1 cada 0,33 s). Només es veu UN escut, més gran.
    public const float ShieldMaxEnergy = 5f;
    float shieldEnergy = ShieldMaxEnergy, shieldTick;
    bool shieldLocked, shieldRaised;
    public float ShieldEnergyFraction => shieldEnergy / ShieldMaxEnergy;
    bool shieldShown;
    public bool ShieldIsUp => shieldShown;

    void TickShieldEnergy()
    {
        if (!shieldRaised) shieldEnergy = Mathf.Min(ShieldMaxEnergy, shieldEnergy + Time.deltaTime);
        if (shieldLocked && shieldEnergy >= ShieldMaxEnergy * 0.2f) shieldLocked = false;
        shieldRaised = false; // UpdateShield el torna a marcar si continua alçat
    }

    void UpdateShield(WeaponData w, bool pressed)
    {
        if (pressed && !shieldLocked && shieldEnergy > 0f)
        {
            shieldEnergy = Mathf.Max(0f, shieldEnergy - Time.deltaTime);
            if (shieldEnergy <= 0f) { shieldLocked = true; Fx.Text(transform.position, "Escut esgotat", new Color(1f, .5f, .4f)); HideShield(); return; }
        }
        else { if (pressed && shieldEnergy <= 0f) shieldLocked = true; HideShield(); return; }
        shieldRaised = true; shieldShown = true;

        if (shieldVisual == null)
        {
            var sr = Fx.MakeSprite("Escut de mirall", transform.position, w.icon != null ? w.icon : Fx.Disc, Color.white, "Player", 9);
            sr.transform.localScale = Vector3.one * 1.1f; // un sol escut, més gran
            shieldVisual = sr.gameObject;
        }
        shieldVisual.SetActive(true);
        Vector2 centre = (Vector2)transform.position + aimDirection * 0.85f;
        shieldVisual.transform.position = centre;
        var visual = shieldVisual.GetComponent<SpriteRenderer>();
        visual.flipY = aimDirection.x < 0f;
        shieldVisual.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg);
        // Capes: darrere del jugador si apuntes cap amunt, davant en la resta (igual que l'arma a la mà)
        if (playerSprite != null)
        {
            visual.sortingLayerID = playerSprite.sortingLayerID;
            visual.sortingOrder = aimDirection.y > 0.35f ? playerSprite.sortingOrder - 1 : playerSprite.sortingOrder + 1;
        }
        GetComponent<PlayerMovement>()?.BoostSpeed(0.7f, 0.1f); // amb l'escut alçat vas més a poc a poc

        float arc = w.specialValue > 0f ? w.specialValue : 120f;
        foreach (var bullet in FindObjectsByType<EnemyBullet>(FindObjectsSortMode.None))
        {
            Vector2 delta = (Vector2)bullet.transform.position - (Vector2)transform.position;
            if (delta.magnitude > 1.5f || Vector2.Angle(aimDirection, delta) > arc * 0.5f) continue;
            ReflectBullet(bullet);
        }

        // 3 de mal per segon als enemics de dins l'àrea (també als bosses)
        shieldTick -= Time.deltaTime;
        if (shieldTick > 0f) return;
        shieldTick = 1f / 3f;
        var seen = new HashSet<EnemyHealth>();
        foreach (var hit in Physics2D.OverlapCircleAll(transform.position, 1.5f))
        {
            var enemy = hit.GetComponentInParent<EnemyHealth>();
            if (enemy == null || enemy.IsDead || !seen.Add(enemy)) continue;
            Vector2 delta = (Vector2)enemy.transform.position - (Vector2)transform.position;
            if (Vector2.Angle(aimDirection, delta) > arc * 0.5f) continue;
            enemy.TakeHit(1, aimDirection * 1.5f);
        }
    }

    void ReflectBullet(EnemyBullet bullet)
    {
        Vector2 position = bullet.transform.position;
        Vector2 direction = (position - (Vector2)transform.position).normalized;
        Destroy(bullet.gameObject);
        if (reflectShot == null) reflectShot = NetCoop.Weapon("Pistola");
        if (reflectShot != null)
        {
            int layer = playerSprite != null ? playerSprite.sortingLayerID : 0;
            int order = playerSprite != null ? playerSprite.sortingOrder + 1 : 0;
            Projectile.Spawn(position, direction, reflectShot, transform, layer, order, position + direction * 8f);
        }
        Fx.Burst(position, new Color(0.7f, 0.9f, 1f), 6, 2f);
    }

    void HideShield() { shieldShown = false; if (shieldVisual != null && shieldVisual.activeSelf) shieldVisual.SetActive(false); }
}

// ---------------------------------------------------------------- Torreta
// v1.7: ja no caduca. Té 5 cors, els enemics l'ataquen i només desapareix si la destrueixen
// o si el seu amo en col·loca una altra. La vida la decidix l'amfitrió i la replica a tots.
public class TurretUnit : MonoBehaviour
{
    public const int MaxHealth = 5;
    const float HitProtection = 0.35f;   // una ràfega no li lleva els 5 cors de colp
    const float ContactEvery = 1f;       // enemic pegat a la torreta: 1 cor per segon

    static readonly List<TurretUnit> all = new List<TurretUnit>();
    public static IReadOnlyList<TurretUnit> All => all;
    static Sprite heartFull, heartEmpty;

    WeaponData weapon; Transform owner;
    float nextShot, protectedUntil, nextContact;
    bool dead;
    public int Health { get; private set; } = MaxHealth;
    public int VisualOwner { get; set; }
    SpriteRenderer body, light;
    readonly SpriteRenderer[] hearts = new SpriteRenderer[MaxHealth];

    SpriteRenderer barrel;

    // v1.7.1 · PvP: en lloc de 5 cors, una barra de vida amb el número (PvpMaxHp), i dispara bales visibles molt ràpides
    public const int PvpMaxHp = 60;
    bool pvpMode;
    public bool PvpMode => pvpMode;
    int MaxHp => pvpMode ? PvpMaxHp : MaxHealth;
    SpriteRenderer hpBack, hpFill;
    TextMeshPro hpText;

    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    public void Setup(WeaponData w, Transform ownerTransform)
    {
        weapon = w; owner = ownerTransform;
        pvpMode = PvpMatch.Active || FreePvp.On; // també al PVP lliure del mapa lliure
        Health = MaxHp;
        if (pvpMode) BuildHpBar(); else BuildHearts();
        if (w.specialSprite != null)
        {
            // Sprite propi: cúpula fixa i canó que gira cap a l'enemic
            body = Fx.MakeSprite("Torreta cos", transform.position, w.specialSprite, Color.white, "Player", 6);
            body.transform.SetParent(transform, true);
            if (w.specialSprite2 != null)
            {
                barrel = Fx.MakeSprite("Torreta cano", transform.position + Vector3.up * 0.05f, w.specialSprite2, Color.white, "Player", 7);
                barrel.transform.SetParent(transform, true);
            }
        }
        else
        {
            body = Fx.MakeSprite("Torreta cos", transform.position, Fx.Disc, new Color(0.55f, 0.6f, 0.68f), "Player", 6);
            body.transform.SetParent(transform, true); body.transform.localScale = Vector3.one * 0.55f;
            light = Fx.MakeSprite("Torreta llum", transform.position, Fx.Disc, new Color(1f, 0.3f, 0.3f), "Player", 7);
            light.transform.SetParent(transform, true); light.transform.localScale = Vector3.one * 0.2f;
        }
        Fx.Burst(transform.position, new Color(0.7f, 0.75f, 0.85f), 8, 2f);
    }

    public void Expire()
    {
        if (dead) return;
        dead = true;
        all.Remove(this); // abans de Destroy: ningú l'ha de tornar a triar com a objectiu este fotograma
        Fx.Burst(transform.position, new Color(0.7f, 0.75f, 0.85f), 6, 2f);
        Destroy(gameObject);
    }

    // Només l'amfitrió (o el joc en solitari) lleva cors
    public void Hit(int hearts = 1)
    {
        if (dead || pvpMode || NetCoop.IsClient || Time.time < protectedUntil) return;
        protectedUntil = Time.time + HitProtection;
        SetHealth(Health - Mathf.Max(1, hearts));
        NetCoop.TurretHealthChanged(this);
        if (Health <= 0) Expire();
    }

    // PvP: el mal es lleva en punts de vida (sense protecció entre colps: les bales són moltes i fluixes)
    public void HitPvp(int damage)
    {
        if (dead || NetCoop.IsClient || !pvpMode || damage <= 0) return;
        SetHealth(Health - damage);
        NetCoop.TurretHealthChanged(this);
        if (Health <= 0) Expire();
    }

    public void SetHealth(int value)
    {
        value = Mathf.Clamp(value, 0, MaxHp);
        if (value < Health) Fx.Burst(transform.position, new Color(1f, 0.45f, 0.35f), 5, 2f);
        Health = value;
        for (int i = 0; i < hearts.Length; i++)
            if (hearts[i] != null) hearts[i].sprite = i < Health ? heartFull : heartEmpty;
        UpdateHpBar();
    }

    void BuildHpBar()
    {
        hpBack = Fx.MakeSprite("Barra torreta fons", transform.position + new Vector3(0f, .66f, 0f), PvpMatch.Pixel(), new Color(.05f, .05f, .07f, .9f), "PlayerName", 900);
        hpFill = Fx.MakeSprite("Barra torreta vida", transform.position + new Vector3(0f, .66f, 0f), PvpMatch.Pixel(), new Color(.35f, .9f, .4f), "PlayerName", 901);
        hpBack.transform.SetParent(transform, true); hpFill.transform.SetParent(transform, true);
        hpBack.transform.localScale = new Vector3(1.04f, .2f, 1f);
        // Icona de la vida (un cor) a l'esquerra de la barra, i el número a la dreta
        if (heartFull == null) heartFull = Heart(new Color(0.92f, 0.22f, 0.27f), new Color(1f, 0.62f, 0.6f));
        var icon = Fx.MakeSprite("Icona de vida de la torreta", transform.position + new Vector3(-.74f, .66f, 0f), heartFull, Color.white, "PlayerName", 903);
        icon.transform.SetParent(transform, true); icon.transform.localScale = Vector3.one * 1.5f;
        hpText = new GameObject("Vida de la torreta").AddComponent<TextMeshPro>();
        hpText.transform.SetParent(transform, false);
        hpText.transform.position = transform.position + new Vector3(1.2f, .66f, 0f);
        hpText.fontSize = 2.6f; hpText.fontStyle = FontStyles.Bold; hpText.alignment = TextAlignmentOptions.Left;
        hpText.rectTransform.sizeDelta = new Vector2(1.2f, .5f);
        hpText.sortingLayerID = SortingLayer.NameToID("PlayerName"); hpText.sortingOrder = 902;
        UpdateHpBar();
    }

    void UpdateHpBar()
    {
        if (hpFill == null) return;
        float k = Mathf.Clamp01(Health / (float)PvpMaxHp);
        Vector3 at = transform.position + new Vector3(0f, .66f, 0f);
        hpFill.transform.position = at + new Vector3(-.48f * (1f - k), 0f, 0f);
        hpFill.transform.localScale = new Vector3(.96f * k, .13f, 1f);
        hpFill.color = k > .5f ? new Color(.35f, .9f, .4f) : k > .25f ? new Color(1f, .75f, .25f) : new Color(1f, .3f, .25f);
        if (hpText != null) hpText.text = Health.ToString();
    }

    // Una bala enemiga que toca la torreta es trenca. Torna true si l'ha parada.
    public static bool BlockEnemyBullet(Vector2 position, float radius)
    {
        for (int i = all.Count - 1; i >= 0; i--)
        {
            var turret = all[i];
            if (turret == null || turret.dead) continue;
            if (((Vector2)turret.transform.position - position).sqrMagnitude > (0.36f + radius) * (0.36f + radius)) continue;
            turret.Hit();
            return true;
        }
        return false;
    }

    void BuildHearts()
    {
        if (heartFull == null)
        {
            heartFull = Heart(new Color(0.92f, 0.22f, 0.27f), new Color(1f, 0.62f, 0.6f));
            heartEmpty = Heart(new Color(0.24f, 0.2f, 0.24f), new Color(0.34f, 0.3f, 0.34f));
        }
        for (int i = 0; i < hearts.Length; i++)
        {
            var heart = Fx.MakeSprite("Cor de torreta", transform.position + new Vector3((i - 2) * 0.2f, 0.62f, 0f), heartFull, Color.white, "Player", 12);
            heart.transform.SetParent(transform, true);
            hearts[i] = heart;
        }
    }

    static Sprite Heart(Color fill, Color shine)
    {
        string[] pixels = { ".##.##.", "#*o#oo#", "#ooooo#", ".#ooo#.", "..#o#..", "...#..." };
        var tex = new Texture2D(7, 6) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 6; y++)
            for (int x = 0; x < 7; x++)
            {
                char c = pixels[y][x];
                tex.SetPixel(x, 5 - y, c == '#' ? new Color(0.12f, 0.06f, 0.08f) : c == 'o' ? fill : c == '*' ? shine : Color.clear);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 7, 6), new Vector2(0.5f, 0.5f), 36f);
    }

    // v1.7.1 · PvP: la torreta té abast curt, dura 25 s i la torreta d'un rival és una diana (es pot trencar)
    public const float PvpRange = 3.5f, PvpLife = 25f;       // v1.7.1: abast 4,5 → 3,5
    public const float PvpShotEvery = .6f, BulletSpeed = 30f; // v1.7.1: cadència 0,4 → 0,6 s; bales molt ràpides i visibles
    float born; PvpTarget pvpTarget;
    public static System.Action<TurretUnit, int> Fired; // proves: la torreta dispara (id PvP de l'objectiu; 0 = enemic)

    // Rival d'un altre jugador: a una partida PvP, segons els equips; al PVP lliure, tots els altres
    static bool IsRival(int playerId) =>
        PvpMatch.Instance != null ? PvpMatch.Instance.IsOpponent(playerId) : FreePvp.On && NetSession.Active && playerId != NetSession.Instance.LocalId;

    void SyncPvpTarget()
    {
        if (VisualOwner == 0 || !pvpMode) return;
        bool rival = IsRival(VisualOwner);

        if (rival && pvpTarget == null) pvpTarget = PvpTarget.Create(transform, PvpMatch.TurretIdBase + VisualOwner, .42f);
        else if (!rival && pvpTarget != null) { Destroy(pvpTarget.gameObject); pvpTarget = null; }
    }

    void Update()
    {
        if (dead || NetCoop.GroupPaused) return;
        if (born == 0f) born = Time.time;
        float range = pvpMode ? PvpRange : 7f;
        if (pvpMode)
        {
            if (Time.time - born > PvpLife) { Expire(); return; }
            SyncPvpTarget();
        }
        if (!NetCoop.IsClient && Time.time >= nextContact)
        {
            foreach (var c in Physics2D.OverlapCircleAll(transform.position, 0.6f))
            {
                var enemy = c.GetComponentInParent<EnemyHealth>();
                if (enemy == null || enemy.IsDead || !enemy.CanBeTargeted || enemy.pvp != null) continue;
                nextContact = Time.time + ContactEvery;
                Hit();
                if (dead) return;
                break;
            }
        }
        if (pvpMode) TrackRivals(); // v1.7.1: el canó segueix el rival més prop (es veu a totes les pantalles) i es nota qui es mou
        if (pvpMode && VisualOwner != 0) return; // la còpia remota no dispara sola: només mostra els trets que li envia l'amo (ShowShot)
        if (Time.time < nextShot) return;

        EnemyHealth target = null; float best = range * range;
        foreach (var c in Physics2D.OverlapCircleAll(transform.position, range))
        {
            var enemy = c.GetComponentInParent<EnemyHealth>();
            if (enemy == null || enemy.IsDead) continue;
            // PvP: mai l'amo (a la pantalla dels altres la torreta és «remota»), ni altres torretes, ni el que no es pot colpejar
            if (enemy.pvp != null && (enemy.pvp.id == VisualOwner || enemy.pvp.id >= PvpMatch.TurretIdBase || !enemy.pvp.Targetable)) continue;
            if (enemy.pvp != null && enemy.pvp.id > 0 && enemy.pvp.id < PvpMatch.TurretIdBase && !IsRival(enemy.pvp.id)) continue; // v1.7.1: mai un company
            if (pvpMode && enemy.pvp != null && enemy.pvp.id > 0 && enemy.pvp.id < PvpMatch.TurretIdBase && !IsMoving(enemy.pvp.id)) continue; // v1.7.1: un rival quiet no li fa res: no dispara
            float d = ((Vector2)enemy.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (d >= best) continue;
            if (TileNav.Ready() && !TileNav.LineOfSight(transform.position, enemy.transform.position, 0f, true)) continue;
            best = d; target = enemy;
        }
        if (target == null) return;
        if (pvpMode) { FirePvp(target); return; }

        nextShot = Time.time + 0.4f;
        Fired?.Invoke(this, target.pvp != null ? target.pvp.id : 0);
        Vector2 from = transform.position, to = target.transform.position;
        if (VisualOwner == 0)
        {
            RunStats.HitBy = weapon.weaponName;
            target.TakeHit(Mathf.Max(1, weapon.damage), (to - from).normalized * 1.5f);
            RunStats.HitBy = null;
        }
        StartCoroutine(Tracer(from, to));
        Vector2 aim = (to - from).normalized;
        if (light != null) light.transform.position = from + aim * 0.18f;
        if (barrel != null)
        {
            barrel.transform.position = (Vector3)(from + aim * 0.32f) + Vector3.up * 0.05f;
            barrel.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
        }
    }

    // v1.7.1 · PvP: l'amo dispara una bala molt ràpida i visible (5 de mal) i avisa els altres perquè la vegen
    void FirePvp(EnemyHealth target)
    {
        nextShot = Time.time + PvpShotEvery;
        Vector2 centre = transform.position, to = target.transform.position;
        Vector2 aim = (to - centre).normalized;
        Vector2 from = centre + aim * 0.35f;
        int targetId = target.pvp != null ? target.pvp.id : 0;
        Fired?.Invoke(this, targetId);
        AimBarrel(aim);
        TurretBullet.Spawn(from, to, BulletSpeed);
        NetCoop.TurretShot(from, to, targetId);
        StartCoroutine(DelayedPvpHit(target, (to - from).magnitude / BulletSpeed, aim));
    }

    IEnumerator DelayedPvpHit(EnemyHealth target, float flight, Vector2 aim)
    {
        yield return new WaitForSeconds(flight);
        if (target == null || target.IsDead) yield break;
        if (target.pvp == null) // un enemic normal (mapa lliure amb monstres): el mal de sempre
        {
            RunStats.HitBy = weapon.weaponName;
            target.TakeHit(Mathf.Max(1, weapon.damage), aim * 1.5f);
            RunStats.HitBy = null;
            yield break;
        }
        if (!target.pvp.Targetable) yield break;
        target.TakeProjectileHit(1, aim * 1.5f, ProjectileEffect.None, PvpMatch.ScaleDamage(1));
    }

    // Les còpies remotes (pantalla dels altres, també la del rival que rep els trets) mostren el que fa l'amo
    public void ShowShot(Vector2 from, Vector2 to, int targetId)
    {
        if (dead) return;
        Fired?.Invoke(this, targetId);
        AimBarrel((to - from).normalized);
        TurretBullet.Spawn(from, to, BulletSpeed);
    }

    void AimBarrel(Vector2 aim)
    {
        barrelAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
        SetBarrel(barrelAngle);
    }

    void SetBarrel(float angle)
    {
        Vector2 from = transform.position;
        Vector2 aim = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
        if (light != null) light.transform.position = from + aim * 0.18f;
        if (barrel != null)
        {
            barrel.transform.position = (Vector3)(from + aim * 0.32f) + Vector3.up * 0.05f;
            barrel.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    // ---- v1.7.1 · PvP: el canó mira el rival més prop dins de l'abast i la torreta només dispara a qui es mou ----
    public const float MovingGrace = .6f, MovingStep = .12f, BarrelTurnSpeed = 540f;
    struct Motion { public Vector2 anchor; public float moved; }
    readonly Dictionary<int, Motion> motion = new Dictionary<int, Motion>();
    float barrelAngle;
    PlayerHealth localHero;
    public float BarrelAngle => barrelAngle;
    public int WatchedRival { get; private set; }   // proves: el rival que mira el canó (0 = ningú)

    int OwnerId => VisualOwner != 0 ? VisualOwner : NetSession.Active ? NetSession.Instance.LocalId : 0;

    bool RivalPosition(int id, out Vector2 position)
    {
        position = default;
        if (PvpMatch.Instance != null) return PvpMatch.Instance.AreOpponents(OwnerId, id) && PvpMatch.Instance.TryPosition(id, out position);
        if (FreePvp.On && id != OwnerId) return FreePvp.TryPosition(id, ref localHero, out position);
        return false;
    }

    void TrackRivals()
    {
        if (!NetSession.Active) return;
        int nearest = 0; float best = PvpRange * PvpRange; Vector2 where = default;
        foreach (int id in NetSession.Instance.Players.Keys)
        {
            if (id == OwnerId || !RivalPosition(id, out var p)) continue;
            if (!motion.TryGetValue(id, out var m)) m = new Motion { anchor = p, moved = -99f };
            if ((p - m.anchor).sqrMagnitude > MovingStep * MovingStep) { m.anchor = p; m.moved = Time.time; }
            motion[id] = m;
            float d = (p - (Vector2)transform.position).sqrMagnitude;
            if (d < best) { best = d; nearest = id; where = p; }
        }
        WatchedRival = nearest;
        if (nearest == 0) return;
        float want = Mathf.Atan2(where.y - transform.position.y, where.x - transform.position.x) * Mathf.Rad2Deg;
        barrelAngle = Mathf.MoveTowardsAngle(barrelAngle, want, BarrelTurnSpeed * Time.deltaTime);
        SetBarrel(barrelAngle);
    }

    bool IsMoving(int id) => motion.TryGetValue(id, out var m) && Time.time - m.moved < MovingGrace;

    IEnumerator Tracer(Vector2 from, Vector2 to)
    {
        Vector2 delta = to - from;
        var beam = Fx.MakeSprite("Tret de torreta", (from + to) * 0.5f, Fx.Disc, new Color(1f, 0.85f, 0.4f), "Player", 8);
        beam.transform.localScale = new Vector3(delta.magnitude, 0.07f, 1f);
        beam.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        yield return new WaitForSeconds(0.08f);
        if (beam != null) Destroy(beam.gameObject);
    }
}

// v1.7.1: la bala de la torreta en PvP: només es veu (el mal el posa l'amo en arribar), molt ràpida, amb una cua curta
public class TurretBullet : MonoBehaviour
{
    Vector2 from, to; float speed, travelled, length;
    public static int Spawned; // proves: quantes bales s'han vist
    SpriteRenderer sprite;

    public static void Spawn(Vector2 from, Vector2 to, float speed)
    {
        var go = new GameObject("Bala de torreta");
        var bullet = go.AddComponent<TurretBullet>(); Spawned++;
        bullet.from = from; bullet.to = to; bullet.speed = speed; bullet.length = (to - from).magnitude;
        bullet.sprite = Fx.MakeSprite("Bala de torreta", from, PvpMatch.Pixel(), new Color(1f, .93f, .45f), "Player", 15);
        bullet.sprite.transform.SetParent(go.transform, true);
        bullet.sprite.sortingLayerName = "PlayerName"; bullet.sprite.sortingOrder = 880;
        float angle = Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg;
        bullet.sprite.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        bullet.sprite.transform.localScale = new Vector3(.42f, .1f, 1f); // una línia curta i brillant
        bullet.Place();
    }

    void Place()
    {
        Vector2 direction = (to - from).normalized;
        sprite.transform.position = from + direction * Mathf.Min(travelled, length);
    }

    void Update()
    {
        travelled += speed * Time.deltaTime;
        if (travelled >= length) { Destroy(gameObject); return; }
        Place();
    }
}

// ---------------------------------------------------------------- Mina
public class MineUnit : MonoBehaviour
{
    WeaponData weapon; Transform owner;
    float radius, armedAt, life = 25f;
    SpriteRenderer body, lamp;
    public int NetworkOwner { get; private set; }
    public int NetworkId { get; private set; }
    public bool IsCosmetic { get; private set; }
    public float BlastRadius => radius;

    public void SetNetworkId(int playerId, int mineId, bool cosmetic)
    { NetworkOwner = playerId; NetworkId = mineId; IsCosmetic = cosmetic; }

    public void Setup(WeaponData w, Transform ownerTransform, float blastRadius)
    {
        weapon = w; owner = ownerTransform; radius = blastRadius; armedAt = Time.time + 0.7f;
        if (w.specialSprite != null)
        {
            body = Fx.MakeSprite("Mina cos", transform.position, w.specialSprite, Color.white, "Player", 5);
            body.transform.SetParent(transform, true);
            if (w.specialSprite2 != null)
            {
                lamp = Fx.MakeSprite("Mina llum", transform.position + Vector3.up * 0.02f, w.specialSprite2, Color.white, "Player", 6);
                lamp.transform.SetParent(transform, true);
                lamp.enabled = false; // només parpelleja quan la mina està armada
            }
        }
        else
        {
            body = Fx.MakeSprite("Mina cos", transform.position, Fx.Disc, new Color(0.35f, 0.25f, 0.25f), "Player", 5);
            body.transform.SetParent(transform, true); body.transform.localScale = Vector3.one * 0.38f;
        }
    }

    public void Expire(bool notify = true, bool exploded = false)
    {
        if (this == null) return;
        if (notify && !IsCosmetic && NetworkOwner > 0)
            NetCoop.MineRemoved(NetworkOwner, NetworkId, exploded, transform.position, radius);
        Destroy(gameObject);
    }

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f) { Expire(); return; }
        bool armed = Time.time >= armedAt;
        bool blink = armed && ((int)(Time.time * 4f) % 2 == 0);
        if (lamp != null) lamp.enabled = blink;
        else if (body != null) body.color = blink ? new Color(1f, 0.2f, 0.2f) : new Color(0.35f, 0.25f, 0.25f);
        if (!armed || IsCosmetic) return;

        foreach (var c in Physics2D.OverlapCircleAll(transform.position, 0.9f))
        {
            var enemy = c.GetComponentInParent<EnemyHealth>();
            var secretWall = c.GetComponentInParent<Breakable>();
            if ((enemy == null || enemy.IsDead) && (secretWall == null || !secretWall.meleeOrMineOnly)) continue;
            RunStats.HitBy = weapon.weaponName;
            Fx.Explode(transform.position, radius, 0, Mathf.Max(1, weapon.damage), owner, mine: true);
            RunStats.HitBy = null;
            Expire(true, true);
            return;
        }
    }
}
