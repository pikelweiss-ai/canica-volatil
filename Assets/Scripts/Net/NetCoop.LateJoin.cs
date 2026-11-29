using System.Collections;
using UnityEngine;

// v1.7: qui entra amb la partida començada apareix mort, i cada jugador nou deixa un cofre més al pis següent.
public static partial class NetCoop
{
    // ---------- Cofres de benvinguda ----------
    public static int LateChestsOwed { get; private set; }
    public static void ResetLateChests() => LateChestsOwed = 0;
    public static void OweLateChest() => LateChestsOwed++;
    public static int TakeLateChests()
    {
        if (!IsHost) return 0;
        int owed = LateChestsOwed;
        LateChestsOwed = 0;
        return owed;
    }

    // ---------- Entrar mort ----------
    public static bool MarkLateDead(int playerId)
    {
        if (!IsHost || DungeonGenerator.Instance == null || !downed.Add(playerId)) return false;
        deathInfo[playerId] = (0, Time.time); // mateixes regles que una mort normal: torna quan s'acaba la sala
        return true;
    }

    static bool lateSpawn;
    public static bool WaitingLateSpawn => lateSpawn;

    public static void BecomeLateSpectator() => NetSession.Instance.StartCoroutine(LateSpectator());

    static IEnumerator LateSpectator()
    {
        PlayerHealth local = null;
        for (float until = Time.realtimeSinceStartup + 10f; local == null && Time.realtimeSinceStartup < until;)
        {
            local = Object.FindFirstObjectByType<PlayerHealth>();
            if (local == null) yield return null;
        }
        if (local == null) yield break;
        downedLocal = local;
        lateSpawn = true;
        local.currentHealth = 0;
        Spectate.Begin(local.transform);
        local.gameObject.SetActive(false); // no deixa caure res: encara no porta res de la partida
        NetToast.Show("Has entrat a una partida en marxa. Apareixeràs quan s'acabe la sala.", 6f);
    }

    // En reaparéixer, al costat d'un company viu (no al principi del pis)
    static void MoveNextToTeammate(Transform player)
    {
        foreach (var avatar in Object.FindObjectsByType<RemoteAvatar>(FindObjectsSortMode.None))
        {
            if (avatar.Down || avatar.playerId == S.LocalId) continue;
            Vector2 origin = avatar.transform.position;
            Vector2 chosen = origin;
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                Vector2 p = origin + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.1f;
                if (TileNav.Ready() && TileNav.CircleFree(p, .35f) && TileNav.LineOfSight(origin, p, .2f)) { chosen = p; break; }
            }
            player.position = new Vector3(chosen.x, chosen.y, player.position.z);
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) body.position = chosen;
            return;
        }
    }
}
