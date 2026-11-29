using UnityEngine;

// Mag: es manté lluny, i de tant en tant desapareix i reapareix en un altre lloc
// (a una distància de tu) i dispara un ventall de bales màgiques.
//
// v1.7: el FANTASMA ja no es teletransporta. Alterna dos moments:
//   1) Sòlid: es manté a distància i dispara el ventall (com abans).
//   2) En fase: es fa transparent, travessa parets i va directe cap a tu SENSE disparar.
// Només torna a ser sòlid quan és fora de les parets.
[RequireComponent(typeof(EnemyPathfindingAI))]
public class EnemyTeleporter : MonoBehaviour
{
    public float cooldown = 3.2f;
    public float minDistance = 3.5f;
    public float maxDistance = 6f;
    public int bullets = 5;
    public float spreadAngle = 50f;
    public float bulletSpeed = 5f;
    public Color bulletColor = new Color(0.75f, 0.55f, 1f);

    public const float SolidTime = 4f, PhaseTime = 2.6f, PhaseSpeed = 2.4f, PhaseAlpha = 0.38f;
    const float FadeTime = 0.35f, StopDistance = 1.6f;

    private EnemyPathfindingAI ai;
    private SpriteRenderer sr;
    private Rigidbody2D rb;
    private EnemyHealth health;
    private float timer;
    private bool busy;

    bool ghost;
    float ghostTimer, fireTimer, fade = 1f;
    public bool Phasing { get; private set; }
    public int PhaseCount { get; private set; }
    public int ShotsWhilePhasing { get; private set; } // sempre 0: ho comprova el bot

    void Start()
    {
        ai = GetComponent<EnemyPathfindingAI>();
        ai.mode = EnemyPathfindingAI.Mode.KeepDistance;
        ai.preferredDistance = 5f;
        sr = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<EnemyHealth>();
        ghost = name.StartsWith("FantasmaGel");
        timer = Random.Range(1f, cooldown);
        ghostTimer = Random.Range(1.5f, SolidTime);
        fireTimer = Random.Range(0.8f, 1.6f);
    }

    void Update()
    {
        if (ghost) { GhostUpdate(); return; }
        if (busy || ai.Player == null || !ai.HasAggro) return;
        timer -= Time.deltaTime;
        if (timer <= 0f) StartCoroutine(Blink());
    }

    void GhostUpdate()
    {
        if (NetCoop.GroupPaused || (health != null && health.IsDead) || ai.Player == null) return;
        if (!Phasing)
        {
            if (!ai.HasAggro) return;
            ghostTimer -= Time.deltaTime;
            fireTimer -= Time.deltaTime;
            if (ghostTimer <= 0f) { BeginPhase(); return; }
            if (fireTimer <= 0f && ai.SeesPlayer) { Volley(); fireTimer = cooldown; }
            return;
        }
        ghostTimer -= Time.deltaTime;
        Vector2 position = transform.position;
        Vector2 target = ai.Player.position;
        bool free = TileNav.CircleFree(position, ai.bodyRadius);
        // Mentre és dins d'una paret no para; fora, s'acosta fins a una distància curta
        if (!free || Vector2.Distance(position, target) > StopDistance)
        {
            Vector2 next = Vector2.MoveTowards(position, target, PhaseSpeed * Time.deltaTime);
            if (InsideRoom(next)) Move(next);
        }
        if (ghostTimer <= 0f && TileNav.CircleFree(transform.position, ai.bodyRadius)) EndPhase();
        else if (ghostTimer <= -3f) { Move(FreeSpotNear(transform.position, target)); EndPhase(); } // mai es queda dins d'una paret
    }

    void Move(Vector2 next)
    {
        if (rb != null) rb.position = next;
        transform.position = new Vector3(next.x, next.y, transform.position.z);
    }

    // No pot eixir de la sala on s'està lluitant
    bool InsideRoom(Vector2 p)
    {
        var room = DungeonGenerator.Instance != null ? DungeonGenerator.Instance.CurrentRoom : null;
        if (room == null || TileNav.Ground == null) return true;
        var cell = TileNav.Cell(p);
        var here = TileNav.Cell(transform.position);
        bool wasInside = room.rect.Contains(new Vector2Int(here.x, here.y));
        return !wasInside || room.rect.Contains(new Vector2Int(cell.x, cell.y));
    }

    Vector2 FreeSpotNear(Vector2 from, Vector2 toward)
    {
        for (int i = 1; i <= 20; i++)
        {
            Vector2 p = Vector2.Lerp(from, toward, i / 20f);
            if (TileNav.CircleFree(p, ai.bodyRadius)) return p;
        }
        return toward;
    }

    public void BeginPhase()
    {
        if (!ghost || Phasing) return;
        Phasing = true; PhaseCount++; ghostTimer = PhaseTime;
        ai.enabled = false; // el moviment normal respecta parets; mentre és fantasma el movem ací
        Fx.Burst(transform.position, bulletColor, 8, 2f);
    }

    void EndPhase()
    {
        Phasing = false; ghostTimer = SolidTime; fireTimer = 0.7f; // temps per a vore'l abans que dispare
        ai.enabled = true;
        Fx.Burst(transform.position, bulletColor, 8, 2f);
    }

    // Després del flaix de colp (que torna el color opac), per això va a LateUpdate.
    // El color es copia als companys amb la posició dels enemics.
    void LateUpdate()
    {
        if (!ghost || sr == null || (health != null && health.IsNetProxy)) return;
        float wanted = Phasing ? PhaseAlpha : 1f;
        fade = Mathf.MoveTowards(fade, wanted, Time.deltaTime / FadeTime * (1f - PhaseAlpha));
        var c = sr.color; c.a = fade; sr.color = c;
    }

    void Volley()
    {
        if (ai.Player == null) return;
        if (Phasing) { ShotsWhilePhasing++; return; }
        Vector2 dir = (ai.Player.position - transform.position).normalized;
        for (int i = 0; i < bullets; i++)
        {
            float a = bullets == 1 ? 0f : Mathf.Lerp(-spreadAngle / 2f, spreadAngle / 2f, i / (float)(bullets - 1));
            Vector2 d = EnemyShooter.Rotate(dir, a);
            EnemyBullet.Fire((Vector2)transform.position + d * 0.4f, d, bulletSpeed, 1, transform, 1f, bulletColor);
        }
        GameAudio.Enemy(Fx.Pew, 0.4f);
    }

    System.Collections.IEnumerator Blink()
    {
        busy = true;
        ai.speedMultiplier = 0f;

        // Desapareix
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            if (sr != null) sr.color = new Color(1f, 1f, 1f, 1f - t / 0.3f);
            yield return null;
        }
        Fx.Burst(transform.position, bulletColor, 8, 2f);

        // Busca un lloc lliure, a distància del jugador i des d'on el veja
        if (ai.Player != null && TileNav.Ground != null)
        {
            for (int i = 0; i < 25; i++)
            {
                Vector2 p = (Vector2)ai.Player.position + Random.insideUnitCircle.normalized * Random.Range(minDistance, maxDistance);
                if (!TileNav.CircleFree(p, ai.bodyRadius) || !TileNav.LineOfSight(p, ai.Player.position)) continue;
                Vector3Int cell = TileNav.Cell(p);
                DungeonGenerator.Room room = DungeonGenerator.Instance != null ? DungeonGenerator.Instance.CurrentRoom : null;
                if (room != null && !room.rect.Contains(new Vector2Int(cell.x, cell.y)))
                    continue; // No eixir de la sala
                transform.position = p;
                break;
            }
        }

        // Reapareix i dispara
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            if (sr != null) sr.color = new Color(1f, 1f, 1f, t / 0.3f);
            yield return null;
        }
        if (sr != null) sr.color = Color.white;
        yield return new WaitForSeconds(0.25f);

        Volley();

        ai.speedMultiplier = 1f;
        timer = cooldown;
        busy = false;
    }
}
