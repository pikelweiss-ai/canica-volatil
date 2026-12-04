using UnityEngine;

// Projectil que va en línia recta, fa mal al primer enemic que toca
// i desapareix en xocar amb una paret o en arribar a la distància màxima.
public class Projectile : MonoBehaviour
{
    private Vector2 direction;
    private float speed;
    private float maxDistance;
    private int damage;
    private float knockbackForce;
    private float radius;
    private Transform owner;
    private Vector2 startPosition;
    private Vector2 firingPosition;
    private WeaponData weapon;
    // Online: bala d'un company. Es veu igual pero no fa mal (el dany el compta el PC de qui dispara)
    [System.NonSerialized] public bool cosmetic;

    // endPoint: on acaba la línia d'apuntat. El projectil s'atura quan la seua PUNTA hi arriba.
    public void Init(Vector2 dir, WeaponData weapon, Transform shooter, Vector2? endPoint = null)
    {
        this.weapon = weapon;
        direction = dir.normalized;
        speed = weapon.projectileSpeed;
        damage = weapon.damage;
        knockbackForce = weapon.knockbackForce;
        radius = weapon.projectileSize * 0.5f;
        owner = shooter;
        startPosition = transform.position;
        segmentStart = startPosition;
        segmentTravelled = 0f;
        firingPosition = shooter != null ? (Vector2)shooter.position : startPosition;
        pierceLeft = weapon.pierce;
        var remote = shooter != null ? shooter.GetComponent<RemoteAvatar>() : null;
        var kit = remote != null ? RunAmulets.Get(remote.playerId) : RunAmulets.Local;
        bool amulets = RunAmulets.Enabled && shooter != null && (remote != null || shooter.CompareTag("Player"));
        wallBouncesLeft = weapon.wallBounces + (amulets && kit.Has(Amulet.ShatteredMirror) ? 1 : 0);

        // Gira el projectil cap a on va (els sprites apunten cap a la dreta)
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angle);

        if (endPoint.HasValue && weapon.wallBounces == 0)
        {
            // Distància del centre del projectil a la seua punta
            float frontOffset = 0f;
            SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
                frontOffset = sr.sprite.bounds.extents.x * Mathf.Abs(transform.lossyScale.x);

            maxDistance = Mathf.Max(0f, Vector2.Distance(startPosition, endPoint.Value) - frontOffset);
        }
        else
        {
            maxDistance = weapon.wallBounces > 0 && endPoint.HasValue && shooter != null
                ? Vector2.Distance(firingPosition, endPoint.Value)
                : weapon.range * (amulets && kit.Has(Amulet.HawkEye) ? 1.2f : 1f);
        }
    }

    static readonly System.Collections.Generic.List<RaycastHit2D> hits = new();
    static readonly ContactFilter2D AllContacts = new ContactFilter2D().NoFilter();

    // Les bales que volen ara (els bots les miren per a esquivar-les)
    public static readonly System.Collections.Generic.HashSet<Projectile> Live = new System.Collections.Generic.HashSet<Projectile>();
    void OnEnable() => Live.Add(this);
    void OnDisable() => Live.Remove(this);
    public Vector2 Direction => direction;
    public int ShooterId
    {
        get
        {
            if (owner == null) return 0;
            var remote = owner.GetComponent<RemoteAvatar>();
            return remote != null ? remote.playerId : owner.CompareTag("Player") && NetSession.Instance != null ? NetSession.Instance.LocalId : 0;
        }
    }

    public static bool CanHit(Collider2D hit, Transform shooter)
    {
        if (shooter != null && hit.transform.IsChildOf(shooter)) return false;
        var dummy = hit.GetComponent<PvpTarget>(); // v1.7: rivals i nexe en PvP (va abans de descartar els avatars)
        if (dummy != null) return dummy.Targetable;
        // De prop, la bala naixia tocant el pedestal sòlid abans que la diana i es perdia (un tir sí i un no)
        var pedestal = hit.GetComponent<PvpNexusBody>();
        if (pedestal != null && pedestal.target != null && pedestal.target.Targetable) return false;
        if (NetCoop.Online && (hit.GetComponentInParent<PlayerHealth>() != null || hit.GetComponentInParent<RemoteAvatar>() != null))
            return false;
        var enemy = hit.GetComponentInParent<EnemyHealth>();
        if (enemy != null) return enemy.CanBeTargeted;
        return !hit.isTrigger || hit.GetComponentInParent<Breakable>() != null;
    }

    // Una paret que ja es toca en eixir només para la bala si va cap a ella (disparar fregant-la no la mata)
    public static bool Grazing(RaycastHit2D contact, Vector2 origin, Vector2 direction)
    {
        var collider = contact.collider;
        if (contact.distance > .0001f || collider.isTrigger || collider.GetComponentInParent<EnemyHealth>() != null) return false;
        Vector2 toward = collider.ClosestPoint(origin) - origin;
        return toward.sqrMagnitude > .000001f && Vector2.Dot(toward.normalized, direction) < .1f; // dins de la paret: sí que xoca
    }

    public static Vector2 SafeMuzzle(Vector2 center, Vector2 muzzle, float radius, Transform shooter)
    {
        Vector2 offset = muzzle - center;
        Physics2D.CircleCast(center, radius, offset.normalized, AllContacts, hits, offset.magnitude);
        foreach (var hit in hits)
            if (CanHit(hit.collider, shooter) && !Grazing(hit, center, offset.normalized)) return center;
        return muzzle;
    }

    public static bool TryReflect(Vector2 incoming, Vector2 normal, out Vector2 reflected)
    {
        reflected = incoming;
        if (normal.sqrMagnitude < .5f || Vector2.Dot(incoming, normal) >= -0.0001f) return false;
        reflected = Vector2.Reflect(incoming, normal).normalized;
        return true;
    }

    public const float BounceClearance = .015f;

    public static bool TryBounce(Vector2 origin, Vector2 incoming, RaycastHit2D contact,
        out Vector2 impact, out Vector2 next, out Vector2 reflected)
    {
        impact = origin + incoming * contact.distance;
        next = impact;
        if (!TryReflect(incoming, contact.normal, out reflected)) return false;
        next += contact.normal * BounceClearance;
        return true;
    }

    // On comença el tram recte actual (des d'ací es calcula el rebot, igual que fa la línia d'apuntat)
    Vector2 segmentStart;
    float segmentTravelled;

    // El colp contra el que s'ha rebotat, calculat com el calcula l'aim: des del principi del tram i d'una vegada.
    // En un cantó, un tir de prova d'un sol pas donava una normal lleugerament distinta i la bola se n'anava d'on apuntaves.
    void PlannedContact(ref Vector2 origin, ref RaycastHit2D contact)
    {
        float along = travelled - segmentTravelled + contact.distance, left = maxDistance - segmentTravelled;
        foreach (var hit in Physics2D.CircleCastAll(segmentStart, radius, direction, left))
        {
            var collider = hit.collider;
            if (collider == null || !CanHit(collider, owner) || Grazing(hit, segmentStart, direction) || collider.GetComponentInParent<EnemyHealth>() != null) continue;
            if (collider != contact.collider || Mathf.Abs(hit.distance - along) > .35f) return; // ha aparegut una altra cosa pel mig
            origin = segmentStart; contact = hit; travelled = segmentTravelled;
            return;
        }
    }

    bool Bounce(Vector2 origin, RaycastHit2D contact)
    {
        if (wallBouncesLeft <= 0) return false;
        PlannedContact(ref origin, ref contact);
        if (!TryBounce(origin, direction, contact, out _, out var next, out var reflected)) return false;
        wallBouncesLeft--;
        bouncesDone++;
        if (weapon.rainbowBalls) Fx.Burst(origin + direction * contact.distance, ballColor, 4, 1.6f);
        maxDistance += weapon.range * weapon.bounceRangeBonus;
        travelled += contact.distance;
        transform.position = next;
        direction = reflected;
        segmentStart = next;
        segmentTravelled = travelled;
        return true;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        // Gira el dibuix (shuriken, bumerang...)
        if (weapon.spinSpeed != 0f)
            transform.Rotate(0f, 0f, weapon.spinSpeed * dt);

        // Bumerang tornant: vola cap al jugador travessant-ho tot i pegant de nou
        if (returning)
        {
            if (owner == null) { End(); return; }
            Vector2 to = (Vector2)owner.position - (Vector2)transform.position;
            if (to.magnitude < 0.4f) { Destroy(gameObject); return; }
            direction = to.normalized;
            transform.position += (Vector3)(direction * speed * 1.2f * dt);
            HitEnemiesOnly();
            return;
        }

        // Teledirigit: gira poc a poc cap a l'enemic més pròxim de davant
        // v1.7: la Vareta màgica torna a perseguir els enemics que té a la vista (si no en veu cap, s'ajusta als cantons).
        // A PvP també persegueix els rivals que veu, i es calcula igual en tots els PCs (també en la còpia que veu el rival).
        bool wand = weapon.name == "Vareta";
        Vector2? chase = null;
        if (weapon.homing > 0f)
        {
            if (wand && PvpMatch.Active)
            {
                if (owner != null && PvpMatch.Instance.WandTarget(ShooterId, owner.position, transform.position, direction, radius, out var rival)) chase = rival;
            }
            else if (NearestEnemy(wand) is EnemyHealth enemy) chase = enemy.transform.position;
        }
        if (chase != null)
        {
            Vector2 want = (chase.Value - (Vector2)transform.position).normalized;
            direction = Vector3.RotateTowards(direction, want, weapon.homing * dt, 0f).normalized;
            if (weapon.spinSpeed == 0f)
                transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }
        else if (wand) AdjustWandAtCorner();

        // Avança, però sense passar-se del final (l'últim pas es retalla just al final)
        float step = speed * dt;
        bool reachesEnd = travelled + step >= maxDistance;
        if (reachesEnd) step = Mathf.Max(0f, maxDistance - travelled);
        Vector2 start = transform.position;
        Physics2D.CircleCast(start, radius, direction, AllContacts, hits, step);
        foreach (var contact in hits)
        {
            Collider2D hit = contact.collider;
            if (!CanHit(hit, owner) || Grazing(contact, start, direction)) continue;
            transform.position = start + direction * contact.distance;

            EnemyHealth enemy = hit.GetComponentInParent<EnemyHealth>();
            if (enemy != null)
            {
                if (alreadyHit.Contains(enemy)) continue; // Fletxa que travessa: no pega dues vegades
                alreadyHit.Add(enemy);
                if (!cosmetic) HitEnemy(enemy);
                if (pierceLeft-- > 0 || weapon.returns) continue;
                End();
                return;
            }

            // Caixes i barrils
            Breakable breakable = hit.GetComponentInParent<Breakable>();
            if (breakable != null)
            {
                if (!cosmetic) breakable.Hit(ImpactDamage());
                if (weapon.wallBounces > 0 && Bounce(start, contact)) return;
                if (weapon.returns) { StartReturn(); return; }
                End();
                return;
            }

            // Collider sòlid (paret, arbre...) -> el projectil s'atura (el bumerang torna)
            if (!hit.isTrigger)
            {
                if (weapon.returns) { StartReturn(); return; }
                if (Bounce(start, contact)) return;
                End();
                return;
            }
        }

        transform.position = start + direction * step;
        travelled += step;

        // Arriba al final de l'aim (la pedra cau a terra; el bumerang torna)
        if (reachesEnd)
        {
            if (weapon.returns) StartReturn();
            else End();
        }
    }

    int ImpactDamage()
    {
        float range = weapon.closeDamageRange;
        // Boles del Rebotador: +1 una sola vegada si ja han rebotat (tirant seguit, sumar a cada rebot seria massa)
        int bounceBonus = (weapon.rainbowBalls ? Mathf.Min(1, bouncesDone) : bouncesDone) * weapon.bounceDamage;
        return bounceBonus + (range > 0f && ((Vector2)transform.position - firingPosition).sqrMagnitude < range * range
            ? damage + 1 : damage);
    }

    void StartReturn()
    {
        returning = true;
        alreadyHit.Clear(); // En tornar pot pegar una altra vegada als mateixos
    }

    void HitEnemiesOnly()
    {
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(transform.position, radius))
        {
            EnemyHealth enemy = hit.GetComponentInParent<EnemyHealth>();
            if (enemy == null || !enemy.CanBeTargeted || alreadyHit.Contains(enemy)) continue;
            alreadyHit.Add(enemy);
            if (!cosmetic) HitEnemy(enemy);
        }
    }

    // Colp d'un projectil d'aquest jugador: el resum de partida apunta l'arma
    void HitEnemy(EnemyHealth enemy)
    {
        RunStats.HitBy = weapon.weaponName;
        int impact = ImpactDamage();
        int pvpImpact = bouncesDone > 0 && weapon.name == "DiscCometa" ? 10 : 0; // v1.7.1: Rebotador, si ha rebotat fa el doble (5 → 10 a PvP; a la masmorra 1 → 2)
        if (pvpImpact == 0 && (PvpMatch.Active || FreePvp.On)) pvpImpact = PvpMatch.WeaponPvpDamage(weapon.name, impact);
        enemy.TakeProjectileHit(impact, direction * knockbackForce, weapon.projectileEffect, pvpImpact);
        RunStats.HitBy = null;
    }

    void AdjustWandAtCorner()
    {
        if (adjustedAtCorner || maxDistance - travelled < .15f) return;
        Vector2 position = transform.position;
        float check = Mathf.Min(.65f, maxDistance - travelled);
        Physics2D.CircleCast(position, radius, direction, AllContacts, hits, check);
        bool wallAhead = false;
        foreach (var hit in hits)
        {
            var collider = hit.collider;
            if (!CanHit(collider, owner)) continue;
            if (collider.isTrigger || collider.GetComponentInParent<EnemyHealth>() != null ||
                collider.GetComponentInParent<Breakable>() != null) return;
            wallAhead = true;
            break;
        }
        if (!wallAhead) return;

        float maxReach = Mathf.Min(2f, maxDistance - travelled);
        float bestAngle = 24f;
        Vector2 best = Vector2.zero;
        foreach (var hit in Physics2D.OverlapCircleAll(position, maxReach))
        {
            var enemy = hit.GetComponentInParent<EnemyHealth>();
            if (enemy == null || enemy.IsDead || !enemy.CanBeTargeted) continue;
            Vector2 offset = (Vector2)hit.bounds.center - position;
            float length = offset.magnitude;
            float angle = Vector2.Angle(direction, offset);
            if (length <= .05f || length > maxReach || angle >= bestAngle) continue;
            Vector2 candidate = offset / length;
            Physics2D.CircleCast(position, radius, candidate, AllContacts, hits, length);
            foreach (var contact in hits)
            {
                if (!CanHit(contact.collider, owner)) continue;
                if (contact.collider.GetComponentInParent<EnemyHealth>() == enemy)
                {
                    best = candidate;
                    bestAngle = angle;
                }
                break;
            }
        }

        if (best == Vector2.zero) return;
        adjustedAtCorner = true;
        direction = best;
        transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }

    // Cert si entre el projectil i l'enemic no hi ha cap paret ni obstacle
    bool ClearShot(EnemyHealth enemy)
    {
        Vector2 from = transform.position, to = (Vector2)enemy.transform.position - from;
        Physics2D.CircleCast(from, radius, to.normalized, AllContacts, hits, to.magnitude);
        foreach (var contact in hits)
            if (CanHit(contact.collider, owner)) return contact.collider.GetComponentInParent<EnemyHealth>() != null;
        return true;
    }

    EnemyHealth NearestEnemy(bool onlyVisible = false)
    {
        EnemyHealth best = null;
        float bestD = 6f;
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(transform.position, 6f))
        {
            EnemyHealth e = hit.GetComponentInParent<EnemyHealth>();
            if (e == null || e.IsDead || !e.CanBeTargeted || alreadyHit.Contains(e)) continue;
            Vector2 to = (Vector2)e.transform.position - (Vector2)transform.position;
            if (Vector2.Dot(to.normalized, direction) < 0.2f) continue; // Només els de davant
            if (to.magnitude < bestD && (!onlyVisible || ClearShot(e))) { bestD = to.magnitude; best = e; }
        }
        return best;
    }

    private bool returning;
    private float travelled;
    bool adjustedAtCorner;

    // El projectil s'acaba: so d'impacte (si l'arma en té) i desapareix
    void End()
    {
        if (ended) return;
        ended = true;
        if (weapon != null)
        {
            WeaponSounds.Play(WeaponSounds.ImpactClip(weapon), 0.6f);
            if (weapon.explosionRadius > 0f)
                { if (cosmetic) Fx.ExplodeVisual(transform.position, weapon.explosionRadius); else { RunStats.HitBy = weapon.weaponName; Fx.Explode(transform.position, weapon.explosionRadius, 0, weapon.explosionDamage, owner); RunStats.HitBy = null; } } // No et fa mal a tu
        }
        Destroy(gameObject);
    }

    private bool ended;
    private int pierceLeft;
    private int wallBouncesLeft, bouncesDone;

    // ---------- Boles de colors (v1.7) ----------
    static readonly Color[] BallColors =
    {
        new Color(1f, .27f, .31f), new Color(1f, .6f, .15f), new Color(1f, .88f, .2f), new Color(.35f, .88f, .36f),
        new Color(.2f, .85f, .95f), new Color(.35f, .52f, 1f), new Color(.72f, .42f, 1f), new Color(1f, .45f, .78f)
    };
    static readonly System.Collections.Generic.Dictionary<int, int> shotCount = new System.Collections.Generic.Dictionary<int, int>();
    static Sprite ballSprite, shineSprite;
    Color ballColor = Color.white;
    public Color BallColor => ballColor;

    void PaintBall(Transform shooter, int sortingLayerID, int sortingOrder)
    {
        int key = shooter != null ? shooter.GetInstanceID() : 0;
        shotCount.TryGetValue(key, out int number);
        shotCount[key] = number + 1;
        ballColor = BallColors[number % BallColors.Length];
        if (ballSprite == null)
        {   // bola amb contorn fosc i un punt de llum, en píxel art
            ballSprite = Ball(c => c == '#' ? new Color(.08f, .06f, .12f) : c == 'o' ? Color.white : c == 's' ? new Color(.72f, .72f, .72f) : Color.clear,
                "..####..", ".#oooo#.", "#oooooo#", "#oooooo#", "#ooooos#", "#oooosS#", ".#osss#.", "..####..");
            shineSprite = Ball(c => c == 'w' ? Color.white : Color.clear,
                "........", "..ww....", ".ww.....", ".w......", "........", "........", "........", "........");
        }
        var body = GetComponent<SpriteRenderer>();
        body.sprite = ballSprite; body.color = ballColor;
        var shine = new GameObject("Llum").AddComponent<SpriteRenderer>();
        shine.transform.SetParent(transform, false);
        shine.sprite = shineSprite; shine.sortingLayerID = sortingLayerID; shine.sortingOrder = sortingOrder + 1;
        var trail = gameObject.AddComponent<TrailRenderer>();
        trail.time = .12f; trail.startWidth = transform.localScale.x * .75f; trail.endWidth = 0f; trail.minVertexDistance = .05f;
        trail.sharedMaterial = body.sharedMaterial;
        trail.sortingLayerID = sortingLayerID; trail.sortingOrder = sortingOrder - 1;
        var start = ballColor; start.a = .65f; var end = ballColor; end.a = 0f;
        trail.startColor = start; trail.endColor = end;
    }

    static Sprite Ball(System.Func<char, Color> ink, params string[] rows)
    {
        var tex = new Texture2D(rows[0].Length, rows.Length, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++) tex.SetPixel(x, rows.Length - 1 - y, rows[y][x] == 'S' ? ink('s') : ink(rows[y][x]));
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * .5f, tex.width);
    }
    private readonly System.Collections.Generic.List<EnemyHealth> alreadyHit = new System.Collections.Generic.List<EnemyHealth>();

    // ---- Boleta generada per codi, per a armes sense prefab ----

    private static Sprite circleSprite, flameSprite, boltSprite;

    static Sprite PixelShape(params string[] rows)
    {
        int width = rows[0].Length, height = rows.Length;
        var texture = new Texture2D(width, height) { filterMode = FilterMode.Point };
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                texture.SetPixel(x, height - y - 1, rows[y][x] == '#' ? Color.white : Color.clear);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f, .5f), width);
    }

    public static Sprite CircleSprite
    {
        get
        {
            if (circleSprite == null)
            {
                const int size = 32;
                Texture2D tex = new Texture2D(size, size);
                tex.filterMode = FilterMode.Point;
                float r = size / 2f;
                for (int x = 0; x < size; x++)
                {
                    for (int y = 0; y < size; y++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                        tex.SetPixel(x, y, d <= r ? Color.white : Color.clear);
                    }
                }
                tex.Apply();
                circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            }
            return circleSprite;
        }
    }

    public static Projectile Spawn(Vector2 position, Vector2 dir, WeaponData weapon, Transform shooter, int sortingLayerID, int sortingOrder, Vector2? endPoint = null)
    {
        GameObject go;

        if (weapon.projectilePrefab != null)
        {
            go = Instantiate(weapon.projectilePrefab, position, Quaternion.identity);
        }
        else
        {
            go = new GameObject("Projectil " + weapon.weaponName);
            go.transform.position = position;
            go.layer = LayerMask.NameToLayer("Ignore Raycast");

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (weapon.projectileSprite != null)
            {
                // Sprite propi (bala, pedra...): Init el gira cap a on va
                sr.sprite = weapon.projectileSprite;
                if (weapon.tintProjectileSprite) sr.color = weapon.projectileColor;
                go.transform.localScale = Vector3.one * weapon.projectileSpriteScale;
            }
            else
            {
                // Sense sprite: boleta de color
                sr.sprite = weapon.maxShots > 0
                    ? (flameSprite ??= PixelShape("...##...", "..####..", "..######", ".#######", "########", "..#####.", "...###.."))
                    : weapon.projectileEffect == ProjectileEffect.Chain
                        ? (boltSprite ??= PixelShape("...####.", "..####..", ".####...", "######..", "..###...", ".##.....", "##......"))
                        : CircleSprite;
                sr.color = weapon.projectileColor;
                go.transform.localScale = Vector3.one * weapon.projectileSize;
            }
            sr.sortingLayerID = sortingLayerID;
            sr.sortingOrder = sortingOrder;
        }

        Projectile p = go.GetComponent<Projectile>();
        if (p == null)
            p = go.AddComponent<Projectile>();
        if (weapon.rainbowBalls) p.PaintBall(shooter, sortingLayerID, sortingOrder);

        p.Init(dir, weapon, shooter, endPoint);
        return p;
    }
}
