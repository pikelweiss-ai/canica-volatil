using System;
using UnityEngine;

// Vida de qualsevol enemic.
// - TakeHit: dany + flash roig + empenta + número de dany
// - En morir: partícules, monedes, a voltes un item de cura, i avisa (Died) la sala de la masmorra
public class EnemyHealth : MonoBehaviour
{
    public int maxHealth = 5;
    public int currentHealth;
    EnemyV140 v140; bool v140Looked, skipBlock;
    EnemyBoss boss;
    int amuletAttacker = -1;
    float amuletPoisonUntil;
    Coroutine amuletPoison;
    public bool arenaPart;
    EnemyV140 V140 { get { if (!v140Looked) { v140 = GetComponent<EnemyV140>(); v140Looked = true; } return v140; } }

    public AudioSource damageAudioSource;
    public AudioClip[] damageSounds;

    public GameObject poofEffectPrefab;

    [Header("Feedback del colp")]
    public Color hitColor = Color.red;   // Color del flash en rebre un colp
    public float flashDuration = 0.1f;
    [Range(0f, 1f)] public float knockbackResist = 0f; // 1 = no el mou ningú (boss)

    [Header("Botí en morir")]
    public int coinsMin = 1;
    public int coinsMax = 2;
    [Range(0f, 1f)] public float healDropChance = 0.08f;
    public Color deathColor = new Color(0.6f, 0.9f, 0.35f);

    public bool IsDead => isDead;
    // v1.7.1: un Fantasma en fase (transparent, travessant parets) no es pot colpejar
    EnemyTeleporter ghost; bool ghostLooked;
    bool GhostPhasing { get { if (!ghostLooked) { ghost = GetComponent<EnemyTeleporter>(); ghostLooked = true; } return ghost != null && ghost.Phasing; } }
    public bool CanBeTargeted => pvp != null ? pvp.Targetable : (V140 == null || !V140.MoleUnderground) && !GhostPhasing;
    // v1.7: si no és null, açò no és un enemic sinó la diana d'un rival (o el nexe) en un mode PvP
    [System.NonSerialized] public PvpTarget pvp;
    bool PvpColp(int damage, ProjectileEffect effect = ProjectileEffect.None, int pvpDamage = 0)
    {
        if (pvp == null) return false;
        if (pvp.Targetable && (PvpMatch.Instance == null || !PvpMatch.Instance.IsShieldedNexus(pvp.id)))
        {
            // v1.7.1: el número de mal el torna l'amfitrió (amb llibre, ràbia, esmoladora i topall); sols a la torreta el posem ací
            if (pvp.id >= PvpMatch.TurretIdBase) Fx.DamageNumber(transform.position, pvpDamage > 0 ? pvpDamage : PvpMatch.ScaleDamage(damage), Color.white);
            pvp.Hit(damage, effect, pvpDamage);
        }
        return true;
    }
    public event Action<EnemyHealth> Died;
    public static event Action<EnemyHealth> AnyDied;

    private bool isDead = false;

    // Resum de partida: arma de l'ultim colp d'aquest jugador ("" = un company) i si l'ha colpejat algu
    private string lastHitBy;
    private bool hitByPlayer;
    void NoteHitter()
    {
        if (RunStats.HitBy == null) return;
        lastHitBy = RunStats.HitBy;
        hitByPlayer = true;
        if (GetComponent<EnemyBoss>() != null)
            Almanac.DefeatedEnemy(gameObject.name);
    }

    // Online: identificador comu i si aquest enemic es una copia d'un enemic de l'amfitrio
    [System.NonSerialized] public int netId;
    [System.NonSerialized] public bool netProxy;
    public bool IsNetProxy => netProxy;
    private SpriteRenderer spriteRenderer;
    private Color originalColor;
    private EnemyPathfindingAI pathfinding;

    void Awake()
    {
        currentHealth = maxHealth;
        boss = GetComponent<EnemyBoss>();
    }

    void Start()
    {
        GameAudio.Track(damageAudioSource,SoundCategory.Enemies);
        if (currentHealth <= 0) currentHealth = maxHealth;
        // v1.4.1: l'Almanac apunta els enemics que veus i els que derrotes (a cada equip, el seu)
        if (!arenaPart)
        {
            Almanac.SawEnemy(gameObject.name);
            Died += dead => Almanac.DefeatedEnemy(dead.gameObject.name);
        }

        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;

        pathfinding = GetComponent<EnemyPathfindingAI>();
        NetCoop.EnemyStarted(this);
    }

    // El crida PlayerAttack / Projectile / explosions: fa mal, flash roig i empenta l'enemic
    float slowedUntil;
    int poisonDoses;
    public float MovementMultiplier => Time.time < slowedUntil ? 0.8f : 1f; // v1.3: alentir un 20 %

    public void TakeProjectileHit(int damage, Vector2 knockback, ProjectileEffect effect, int pvpDamage = 0)
    {
        if (isDead || PvpColp(damage, effect, pvpDamage)) return;
        if (!netProxy && damage < 9999 && GhostPhasing) return;
        NoteHitter();
        if (!netProxy && damage < 9999 && boss != null && boss.ReflectProjectile(knockback)) return;
        if (!netProxy && damage < 9999 && V140 != null && V140.BlockHit(knockback, false, true)) return;
        if (netProxy)
        {
            ShowProxyHit(damage);
            NetCoop.ProxyHit(this, damage, knockback, effect, projectile: true);
            return;
        }
        if (RunStats.HitBy != null && RunAmulets.Enabled)
            damage = RunAmulets.Hit(this, damage, out amuletAttacker);
        skipBlock = true; TakeHit(damage, knockback); skipBlock = false;
        if (effect == ProjectileEffect.Chain) ChainLightning();
        if (isDead) return;
        if (effect == ProjectileEffect.Slow) slowedUntil = Time.time + 1.5f; // v1.3: durant 1,5 s
        if (effect == ProjectileEffect.Poison && poisonDoses < 3) StartCoroutine(PoisonDose());
    }

    System.Collections.IEnumerator PoisonDose()
    {
        if (poisonDoses++ == 0) Fx.Text(transform.position + Vector3.up * .6f, "Enverinat!", PoisonColor);
        for (int i = 0; i < 2; i++)
        {
            yield return new WaitForSeconds(1f);
            if (isDead) yield break;
            PoisonTick();
        }
        poisonDoses--;
    }

    public const int ChainJumpDamage = 2; // v1.2.1: cada salt del Projector de polsos

    void ChainLightning()
    {
        var hit = new System.Collections.Generic.HashSet<EnemyHealth> { this };
        Vector2 origin = transform.position;
        for (int jump = 0; jump < 3; jump++)
        {
            EnemyHealth nearest = null;
            float distance = 2.5f * 2.5f;
            foreach (var collider in Physics2D.OverlapCircleAll(origin, 2.5f))
            {
                var target = collider.GetComponentInParent<EnemyHealth>();
                if (target == null || target.IsDead || hit.Contains(target)) continue;
                float squared = ((Vector2)target.transform.position - origin).sqrMagnitude;
                if (squared > distance) continue;
                distance = squared;
                nearest = target;
            }
            if (nearest == null) break;
            hit.Add(nearest);
            Vector2 next = nearest.transform.position;
            NetCoop.ChainJump(origin, next);
            nearest.TakeHit(ChainJumpDamage, Vector2.zero);
            origin = next;
        }
    }

    public void TakeHit(int damage, Vector2 knockback)
    {
        if (isDead || PvpColp(damage)) return;
        if (!netProxy && damage < 9999 && GhostPhasing) return;
        NoteHitter();
        if (!netProxy && !skipBlock && damage < 9999 && V140 != null && V140.BlockHit(knockback, knockback.sqrMagnitude > .001f, false)) return;

        // Copia online: es veu el colp ací, pero el dany el decideix l'amfitrio
        if (netProxy)
        {
            ShowProxyHit(damage);
            NetCoop.ProxyHit(this, damage, knockback * (1f - knockbackResist));
            return;
        }

        if (!skipBlock && RunStats.HitBy != null && RunAmulets.Enabled)
            damage = RunAmulets.Hit(this, damage, out amuletAttacker);
        if (pathfinding != null)
            pathfinding.ApplyKnockback(knockback * (1f - knockbackResist), 0.15f);

        if (spriteRenderer != null)
        {
            StopCoroutine(nameof(HitFlash));
            StartCoroutine(nameof(HitFlash));
        }

        Fx.DamageNumber(transform.position, damage, Color.white);
        TakeDamage(damage);
    }

    void ShowProxyHit(int damage)
    {
        if (spriteRenderer != null) { StopCoroutine(nameof(HitFlash)); StartCoroutine(nameof(HitFlash)); }
        Fx.DamageNumber(transform.position, damage, Color.white);
        PlayRandomDamageSound();
    }

    System.Collections.IEnumerator HitFlash()
    {
        spriteRenderer.color = hitColor;
        yield return new WaitForSeconds(flashDuration);
        spriteRenderer.color = originalColor;
    }

    static readonly Color PoisonColor = new Color(.45f, 1f, .35f);

    public void PoisonFromAmulet(int attacker)
    {
        amuletPoisonUntil = Time.time + 3f;
        amuletAttacker = attacker;
        // V3: abans el verí restava vida sense cap senyal i semblava que l'amulet no feia res
        if (amuletPoison == null)
        {
            Fx.Text(transform.position + Vector3.up * .6f, "Enverinat!", PoisonColor);
            amuletPoison = StartCoroutine(AmuletPoison());
        }
    }

    System.Collections.IEnumerator AmuletPoison()
    {
        do
        {
            yield return new WaitForSeconds(1f);
            if (isDead) yield break;
            PoisonTick();
        } while (Time.time + .08f < amuletPoisonUntil);
        amuletPoison = null;
    }

    void PoisonTick()
    {
        Fx.DamageNumber(transform.position, 1, PoisonColor);
        if (spriteRenderer != null)
        {
            StopCoroutine(nameof(PoisonFlash));
            StartCoroutine(nameof(PoisonFlash));
        }
        TakeDamage(1);
    }

    System.Collections.IEnumerator PoisonFlash()
    {
        spriteRenderer.color = PoisonColor;
        yield return new WaitForSeconds(.18f);
        if (spriteRenderer != null) spriteRenderer.color = originalColor;
    }

    public void TakeDamage(int damage)
    {
        if (isDead) return;
        if (!netProxy && damage < 9999 && GhostPhasing) return;
        if (netProxy) { NetCoop.ProxyHit(this, damage, Vector2.zero); return; }

        if (boss != null && damage < 9999 && boss.GuardDamage(damage)) return;
        currentHealth -= damage;
        if (V140 != null) V140.Damaged();

        PlayRandomDamageSound();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    void PlayRandomDamageSound()
    {
        if (damageAudioSource == null) return;
        if (damageSounds == null || damageSounds.Length == 0) return;

        int randomIndex = UnityEngine.Random.Range(0, damageSounds.Length);
        damageAudioSource.PlayOneShot(damageSounds[randomIndex]);
    }

    void Die()
    {
        isDead = true;

        if (poofEffectPrefab != null)
            Instantiate(poofEffectPrefab, transform.position, Quaternion.identity);

        Fx.Burst(transform.position, deathColor, 10, 3.5f);
        if (!arenaPart)
        {
            DropLoot();
            RunStats.EnemyKilled(this, lastHitBy, hitByPlayer);
            RunAmulets.Killed(amuletAttacker);
        }
        Died?.Invoke(this);
        if (!arenaPart) AnyDied?.Invoke(this);
        NetCoop.EnemyDied(this);

        Destroy(gameObject);
    }

    // Copia online: l'amfitrio diu que ha mort. Efectes i boti per al jugador d'aquest PC
    public void NetDie()
    {
        if (isDead) return;
        isDead = true;
        // Client: la mort la decideix l'amfitrio, que ja ha descartat els kamikazes que esclaten sols
        if (!arenaPart) RunStats.EnemyKilled(this, lastHitBy, true);
        if (poofEffectPrefab != null) Instantiate(poofEffectPrefab, transform.position, Quaternion.identity);
        Fx.Burst(transform.position, deathColor, 10, 3.5f);
        // El boti el crea l'amfitrio i es comparteix (el primer que l'agafa)
        Destroy(gameObject);
    }

    void DropLoot()
    {
        int coins = UnityEngine.Random.Range(coinsMin, coinsMax + 1);
        for (int i = 0; i < coins; i++)
            CoinDrop.Spawn(transform.position);

        if (UnityEngine.Random.value < healDropChance)
        {
            HealItem item = HealItem.RandomCommon();
            if (item != null) HealPickup.Spawn(item, transform.position, transform.position + (Vector3)UnityEngine.Random.insideUnitCircle * 0.6f);
        }
    }
}
