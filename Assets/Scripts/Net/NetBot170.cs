using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Proves automàtiques de l'Alpha 1.7: solo170 (un procés) i pvphost/pvpjoin, latehost/latejoin (dos processos).
public partial class NetBot
{
    IEnumerator Run170() =>
        role == "solo170" ? Solo170() : role == "picker170" ? Picker170() : role == "duel170" ? Duel170() : role == "shieldhost170" ? ShieldHost170() : role == "shieldjoin170" ? ShieldJoin170() : role == "dps170" ? Dps170() : role == "turrethost170" ? TurretHost170() : role == "turretjoin170" ? TurretJoin170() : role == "freemap170" ? FreeMap170() : role == "pvphost170" ? PvpHost170() : role == "pvpjoin170" ? PvpJoin170() :
        role == "latehost170" ? LateHost170() : LateJoin170();

    bool Expect(bool condition, string label)
    {
        if (!condition) { Fail(label); return false; }
        Ok(label); return true;
    }

    static GameObject Enemy170(string name)
    {
        var catalog = Resources.Load<NetContentCatalog>("NetContent");
        return catalog.enemies.FirstOrDefault(e => e != null && e.name == name);
    }

    static RoomMode Mode170(string text) =>
        text == "nexus" ? RoomMode.Nexus : text == "duel" ? RoomMode.Duel : text == "flag" ? RoomMode.Flag : text == "royale" ? RoomMode.BattleRoyale : RoomMode.Dungeon;

    // ------------------------------------------------------------------ Un sol procés
    IEnumerator Solo170()
    {
        yield return WaitFor(() => Scene == "MainMenu", 30, "menú principal");
        yield return new WaitForSecondsRealtime(1.2f);
        if (failed) yield break;
        foreach (var label in new[] { "JUGAR", "MULTIJUGADOR", "PERSONALITZAR", "ALMANAC", "AJUSTOS", "CONTROLS", "NOVETATS", "IDIOMA", "EIXIR" })
            if (GameObject.Find("Boto " + label) == null) { Fail("falta el botó del menú nou: " + label); yield break; }
        Ok("menú nou amb els nou botons");
        yield return Shot("170-menu");
        if (!Expect(Loc.Entries > 100, "taula d'idiomes carregada: " + Loc.Entries + " frases")) yield break;
        if (!Expect(Loc.Visual("שחק 12") == "12 קחש", "l'hebreu es pinta de dreta a esquerra i els números no es giren")) yield break;
        var hats = CosmeticsDatabase.Instance.hats.Select(h => h.name).ToArray();
        if (!Expect(hats.Contains(CosmeticsV170.Sultan) && hats.Contains(CosmeticsV170.Turban) && hats.Contains(CosmeticsV170.Braids), "els tres barrets nous són a la llista")) yield break;
        int turbanIndex = System.Array.IndexOf(hats, CosmeticsV170.Turban);
        int braidsIndex = System.Array.IndexOf(hats, CosmeticsV170.Braids);
        if (!Expect(CosmeticStore.Quality(CosmeticKind.Hats, turbanIndex) == ChestRarity.Llegendari && CosmeticStore.Quality(CosmeticKind.Hats, braidsIndex) == ChestRarity.Llegendari, "el Turban i la Copa amb trenes són llegendaris")) yield break;
        string free = string.Join(", ", new[] { CosmeticsV170.Sultan, CosmeticsV170.Turban, CosmeticsV170.Braids, "Gorra de repartidor", "Con de trànsit", "Barret de medusa", "Antena parabòlica", "Drac de paper" }
            .Where(n => System.Array.IndexOf(hats, n) < 0 || CosmeticStore.Price(CosmeticKind.Hats, System.Array.IndexOf(hats, n)) <= 0));
        if (!Expect(free.Length == 0, "els 8 barrets nous tenen preu" + (free.Length > 0 ? " (sense: " + free + ")" : ""))) yield break;
        bool floorsOk = true;
        for (int seed = 1; seed < 200; seed++) if (((seed * 2654435761u) >> 8) > 0 && DungeonGenerator.ThemeIndex(1, seed, 8) != 0) floorsOk = false;
        if (!Expect(floorsOk, "la primera planta no canvia mai")) yield break;

        RunState.Reset(); RunState.Active = true; RunState.Seed = 170;
        SceneManager.LoadScene("Dungeon");
        yield return WaitFor(() => Scene == "Dungeon" && DungeonGenerator.Instance != null, 30, "masmorra carregada");
        if (failed) yield break;
        yield return new WaitForSecondsRealtime(1f);
        var dungeon = DungeonGenerator.Instance;
        var player = dungeon.player;
        var health = player.GetComponent<PlayerHealth>();
        Vector2 origin = player.position;

        // --- Torreta
        var weapon = NetCoop.Weapon("BaculTorreta");
        var go = new GameObject("Torreta de prova"); go.transform.position = origin + Vector2.right * 2f;
        var turret = go.AddComponent<TurretUnit>(); turret.Setup(weapon, player);
        yield return new WaitForSeconds(.2f);
        if (!Expect(turret.Health == 5 && NetCoop.NearestTarget(origin + Vector2.right * 2.2f) == turret.transform, "torreta amb 5 cors i els enemics la poden triar com a objectiu")) yield break;
        EnemyBullet.Fire(origin + Vector2.right * 2f + Vector2.up * .2f, Vector2.down, .5f, 1, null);
        yield return new WaitForSeconds(.5f);
        if (!Expect(turret != null && turret.Health == 4, "una bala enemiga li lleva un cor")) yield break;
        yield return new WaitForSeconds(11f);
        if (!Expect(turret != null && turret.Health == 4, "no caduca amb el temps (11 s després continua)")) yield break;
        yield return Shot("170-torreta");
        for (int i = 0; i < 6 && turret != null; i++) { NetCoop.DamagePlayer(turret.transform, 2); yield return new WaitForSeconds(.45f); }
        if (!Expect(turret == null && TurretUnit.All.Count == 0, "desapareix quan es queda sense cors")) yield break;

        // --- Escut-guerrer
        var guard = Instantiate(Enemy170("EscutGuerrer"), (Vector3)(origin + Vector2.up * 2.5f), Quaternion.identity);
        yield return null; yield return null;
        var brain = guard.GetComponent<EnemyV140>();
        float prefabScale = Enemy170("EscutGuerrer").transform.localScale.x;
        if (!Expect(Mathf.Abs(guard.transform.localScale.x - prefabScale * EnemyV140.GuardScale) < .01f, "l'Escut-guerrer és un 35 % més gran")) yield break;
        guard.GetComponent<EnemyPathfindingAI>().speedMultiplier = 0;
        float previous = EnemyV140.ShieldBreakChance;
        EnemyV140.ShieldBreakChance = 0f;
        for (int i = 0; i < 12; i++) { brain.BlockHit(-brain.Facing, false, true); yield return new WaitForSeconds(.17f); }
        if (!Expect(brain.ShieldIntact, "amb 0 % les bales no trenquen l'escut")) yield break;
        EnemyV140.ShieldBreakChance = 1f;
        bool blocked = brain.BlockHit(-brain.Facing, false, true);
        if (!Expect(blocked && !brain.ShieldIntact, "amb 100 % la primera bala el trenca (i encara es para)")) yield break;
        EnemyV140.ShieldBreakChance = previous;
        if (!Expect(Mathf.Abs(previous - .15f) < .001f, "en el joc la probabilitat és del 15 %")) yield break;
        Destroy(guard);

        // --- Fantasma
        health.currentHealth = health.maxHealth;
        var ghostGo = Instantiate(Enemy170("FantasmaGel"), (Vector3)(origin + Vector2.left * 3f), Quaternion.identity);
        yield return null; yield return new WaitForSeconds(.3f);
        var ghost = ghostGo.GetComponent<EnemyTeleporter>();
        ghostGo.GetComponent<EnemyPathfindingAI>().Alert();
        ghost.BeginPhase();
        yield return new WaitForSeconds(.8f);
        var look = ghostGo.GetComponent<SpriteRenderer>();
        if (!Expect(ghost.Phasing && look.color.a < .6f, "el fantasma entra en fase i es fa transparent")) yield break;
        yield return Shot("170-fantasma");
        float until = Time.time + 8f;
        while (ghost.Phasing && Time.time < until) { health.currentHealth = health.maxHealth; yield return null; }
        yield return new WaitForSeconds(.5f);
        if (!Expect(!ghost.Phasing && look.color.a > .95f && ghost.ShotsWhilePhasing == 0 && TileNav.CircleFree(ghostGo.transform.position, .2f),
            "torna sòlid fora de les parets i no ha disparat en fase")) yield break;
        Destroy(ghostGo);

        // --- Botí pegat a la paret
        var room = dungeon.Rooms[0];
        Vector2 centre = dungeon.ground.GetCellCenterWorld(new Vector3Int(room.Center.x, room.Center.y, 0));
        int bad = 0, tried = 0;
        for (int i = 0; i < 48; i++)
        {
            float a = i * Mathf.PI / 24f;
            Vector3 landed = TileNav.DropDestination(centre, centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 14f);
            tried++;
            if (!TileNav.CircleFree(landed, .28f)) bad++;
        }
        if (!Expect(bad == 0, "el botí llançat contra les parets queda on es pot arreplegar (" + tried + " direccions)")) yield break;
        Pass();
    }

    // ------------------------------------------------------------------ Captures per a revisar a ull (amb finestra)
    IEnumerator Look170()
    {
        yield return WaitFor(() => Scene == "MainMenu", 30, "menú principal");
        yield return new WaitForSecondsRealtime(1.5f);
        var db = CosmeticsDatabase.Instance;
        int firstNew = System.Array.FindIndex(db.hats, h => h.name == CosmeticsV170.Sultan);
        var lookHats = new[] { CosmeticsV170.Sultan, "Drac de paper", "Barret de medusa", CosmeticsV170.Turban }.Select(n => System.Array.FindIndex(db.hats, h => h.name == n)).ToArray();
        if (Loc.Current != Loc.Language.Valencia)
        {
            yield return Shot("menu-idioma");
            var menu = GameObject.Find("Boto " + Loc.T("IDIOMA")) ?? GameObject.Find("Boto IDIOMA");
            if (menu != null) menu.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shot("selector-idioma");
            Pass(); yield break;
        }
        int previous = PlayerPrefs.GetInt(CosmeticsDatabase.KeyHat, 0);
        for (int i = 0; i < 4; i++)
        {
            PlayerPrefs.SetInt(CosmeticsDatabase.KeyHat, lookHats[i]);
            RunState.Reset(); RunState.Active = true; RunState.Seed = 170;
            SceneManager.LoadScene("Dungeon");
            yield return new WaitForSecondsRealtime(2.5f);
            var camera = Camera.main;
            float size = camera.orthographicSize;
            camera.orthographicSize = size * .45f;
            yield return null;
            yield return Shot("barret-" + i);
            camera.orthographicSize = size;
        }
        // La vista prèvia de PERSONALITZAR amb cada barret nou
        for (int i = 0; i < 4; i++)
        {
            PlayerPrefs.SetInt(CosmeticsDatabase.KeyHat, lookHats[i]);
            SceneManager.LoadScene("MainMenu");
            yield return new WaitForSecondsRealtime(1.5f);
            FindFirstObjectByType<MainMenuController>().OpenCustomize();
            yield return new WaitForSecondsRealtime(.6f);
            var tab = GameObject.Find("Boto BARRET") ?? GameObject.Find("Boto BARRETS");
            if (tab != null) tab.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return new WaitForSecondsRealtime(.8f);
            yield return Shot("menu-barret-" + i);
        }
        PlayerPrefs.SetInt(CosmeticsDatabase.KeyHat, previous);
        // Ombres: la paret de dalt i la de baix de diverses sales, a tres plantes
        foreach (int floorNumber in new[] { 1, 3, 5 })
        {
            RunState.Reset(); RunState.Active = true; RunState.Seed = 24; RunState.Floor = floorNumber;
            SceneManager.LoadScene("Dungeon");
            yield return new WaitForSecondsRealtime(2.5f);
            var dungeon = DungeonGenerator.Instance;
            var camera = Camera.main;
            var follow = camera.GetComponent<CameraFollow>(); if (follow != null) follow.enabled = false;
            for (int r = 0; r < Mathf.Min(2, dungeon.Rooms.Count); r++)
            {
                var room = dungeon.Rooms[r];
                Vector3 top = dungeon.ground.GetCellCenterWorld(new Vector3Int(room.Center.x, room.rect.yMax - 1, 0));
                camera.transform.position = new Vector3(top.x, top.y, camera.transform.position.z);
                yield return null;
                yield return Shot("ombra-pis" + floorNumber + "-sala" + r);
            }
        }
        Pass();
    }

    // ------------------------------------------------------------------ PvP (dos processos)
    IEnumerator HostRoom170(RoomMode roomMode)
    {
        yield return WaitFor(() => Scene == "MainMenu", 30, "menú principal");
        string error = "pending";
        var settings = new NetSession.HostSettings { name = "Bot170", mode = roomMode, maxPlayers = 4, isPublic = false, password = "", internet = false };
        NetSession.HostRoom(settings, e => error = e);
        yield return WaitFor(() => error != "pending", 20, "sala creada");
        if (error != null) { Fail("no s'ha pogut crear: " + error); yield break; }
        yield return WaitFor(() => Scene == "Lobby", 15, "lobby");
        if (codeFile != null)
        {
            File.WriteAllText(codeFile + ".port", NetSession.Instance.DirectPort.ToString());
            File.WriteAllText(codeFile, NetSession.Instance.Room.code);
        }
        NetSession.Instance.SetMode(roomMode);
    }

    IEnumerator JoinRoom170()
    {
        yield return WaitFor(() => Scene == "MainMenu", 30, "menú principal");
        string file = join.Substring("code-file:".Length);
        string code = File.ReadAllText(file).Trim();
        if (System.Array.Exists(System.Environment.GetCommandLineArgs(), arg => arg == "-botDirect170"))
            code = "127.0.0.1:" + File.ReadAllText(file + ".port").Trim();
        NetSession.JoinResult result = null;
        NetSession.JoinByCode(code, "", r => result = r);
        yield return WaitFor(() => result != null, 90, "resposta de la sala");
        if (!result.ok) Fail("no s'ha pogut entrar: " + result.error);
    }

    IEnumerator PvpHost170()
    {
        var roomMode = Mode170(mode);
        yield return HostRoom170(roomMode);
        if (failed) yield break;
        var s = NetSession.Instance;
        yield return WaitFor(() => s.Players.Count == 2 && s.EveryoneReady, 90, "rival dins i llest");
        if (failed) yield break;
        s.StartCountdown();
        yield return WaitFor(() => PvpMatch.Instance != null && PvpMatch.Instance.State == PvpMatch.Phase.Playing, 40, "partida " + RoomModes.Short(roomMode) + " en joc");
        if (failed) yield break;
        var match = PvpMatch.Instance;
        if (roomMode == RoomMode.BattleRoyale)
        {
            yield return WaitFor(() => FindObjectsByType<Chest>(FindObjectsSortMode.None).Length >= 15, 15, "cofres al mapa");
            yield return WaitFor(() => match.Local != null && match.Local.health < PvpMatch.MaxHealth, 40, "el rival em lleva vida amb les seues armes");
        }
        yield return Shot("170-pvp-" + mode);
        yield return WaitFor(() => match.State == PvpMatch.Phase.Ended, 90, "hi ha guanyador");
        if (failed) yield break;
        int joiner = s.Players.Keys.First(id => id != s.LocalId);
        int wanted = roomMode == RoomMode.BattleRoyale ? joiner : match.Fighters[joiner].team;
        if (!Expect(match.Winner == wanted, "guanya qui toca: " + match.WinnerText())) yield break;
        yield return new WaitForSecondsRealtime(3f);
        s.BackToLobby();
        yield return WaitFor(() => Scene == "Lobby" && !PvpMatch.Active, 15, "tornada al lobby sense restes de PvP");
        yield return new WaitForSecondsRealtime(3f);
        s.Leave(null);
        Pass();
    }

    IEnumerator PvpJoin170()
    {
        yield return JoinRoom170();
        if (failed) yield break;
        var s = NetSession.Instance;
        yield return WaitFor(() => Scene == "Lobby", 20, "lobby");
        yield return new WaitForSecondsRealtime(1f);
        s.SetReady(true);
        yield return WaitFor(() => PvpMatch.Instance != null && PvpMatch.Instance.State == PvpMatch.Phase.Playing, 60, "partida en joc");
        if (failed) yield break;
        var match = PvpMatch.Instance;
        var roomMode = s.Room.mode;
        yield return new WaitForSeconds(1f);
        var attack = FindFirstObjectByType<PlayerAttack>();
        int weapons = attack.hotbarSlots.Count(w => w != null);
        if (!Expect(weapons == (roomMode == RoomMode.BattleRoyale ? 1 : 3), "equipament inicial: " + weapons + " armes")) yield break;
        var body = attack.GetComponent<Rigidbody2D>();
        void Place(Vector2 at) { attack.transform.position = at; if (body != null) body.position = at; }

        if (roomMode == RoomMode.Flag)
        {
            int mine = match.Local.team, other = 1 - mine;
            Vector2 home = match.FlagPosition(mine);
            for (int round = 1; round <= PvpMatch.FlagsToWin; round++)
            {
                float limit = Time.time + 12f;
                while (match.CarrierOf(other) != s.LocalId && Time.time < limit) { Place(match.FlagPosition(other)); yield return new WaitForSeconds(.2f); }
                if (!Expect(match.CarrierOf(other) == s.LocalId, "bandera rival agafada (" + round + ")")) yield break;
                limit = Time.time + 12f;
                while (match.Score[mine] < round && Time.time < limit) { Place(home); yield return new WaitForSeconds(.2f); }
                if (!Expect(match.Score[mine] >= round, "captura " + round + " puntuada")) yield break;
            }
        }
        else
        {
            int targetId = roomMode == RoomMode.Nexus ? -((1 - match.Local.team) + 1) : s.Players.Keys.First(id => id != s.LocalId);
            float limit = Time.time + 60f;
            while (match.State == PvpMatch.Phase.Playing && Time.time < limit)
            {
                var target = FindObjectsByType<PvpTarget>(FindObjectsSortMode.None).FirstOrDefault(t => t.id == targetId);
                // Mateix camí que una bala: el colp arriba a l'EnemyHealth de la diana
                if (target != null && target.Targetable) target.GetComponent<EnemyHealth>().TakeProjectileHit(8, Vector2.zero, ProjectileEffect.None);
                yield return new WaitForSeconds(.35f);
            }
        }
        yield return WaitFor(() => match.State == PvpMatch.Phase.Ended, 15, "el client veu el final");
        if (failed) yield break;
        int wanted = roomMode == RoomMode.BattleRoyale ? s.LocalId : match.Local.team;
        if (!Expect(match.Winner == wanted, "el client és el guanyador")) yield break;
        yield return Shot("170-pvp-client-" + roomMode);
        yield return WaitFor(() => Scene == "Lobby", 40, "tornada al lobby");
        Pass();
    }

    // ------------------------------------------------------------------ Entrar amb la partida començada
    IEnumerator LateHost170()
    {
        yield return HostRoom170(RoomMode.Dungeon);
        if (failed) yield break;
        var s = NetSession.Instance;
        s.StartCountdown();
        yield return WaitFor(() => Scene == "Dungeon" && DungeonGenerator.Instance != null, 30, "partida començada en solitari");
        yield return new WaitForSecondsRealtime(1f);
        if (codeFile != null) File.WriteAllText(codeFile + ".go", "ara");
        yield return WaitFor(() => s.JoinRequests.Count == 1, 90, "arriba una petició per a unir-se");
        if (failed) yield break;
        yield return new WaitForSecondsRealtime(.5f);
        if (!Expect(s.Players.Count == 1 && JoinRequestUI.Visible, "encara no és dins i l'amfitrió veu l'avís")) yield break;
        yield return Shot("170-peticio");
        s.AnswerJoin(s.JoinRequests[0].ticket, true);
        yield return WaitFor(() => s.Players.Count == 2, 10, "acceptat");
        if (!Expect(NetCoop.LateChestsOwed == 1, "es deu un cofre pel jugador nou")) yield break;
        int joiner = s.Players.Keys.First(id => id != s.LocalId);
        yield return WaitFor(() => NetCoop.IsDown(joiner), 40, "entra mort");
        // v1.7.1: el marcador de la dreta ha de mostrar tothom, també el que entra després
        yield return new WaitForSecondsRealtime(1f);
        var scoreboard = FindFirstObjectByType<InGameNetUI>();
        string newcomer = NetSession.Safe(s.Players[joiner].name);
        if (!Expect(scoreboard != null && scoreboard.ListText.Contains(newcomer) && scoreboard.ListText.Contains("2/"), "el marcador de la dreta mostra el jugador que entra després (" + (scoreboard != null ? scoreboard.ListText.Replace("\n", " | ") : "sense marcador") + ")")) yield break;
        yield return WaitFor(() => !NetCoop.IsDown(joiner), 20, "reapareix quan no hi ha cap sala en combat");
        yield return new WaitForSecondsRealtime(2f);
        DungeonGenerator.Instance.NextFloor();
        yield return WaitFor(() => RunState.Floor == 2 && DungeonGenerator.Instance != null && DungeonGenerator.Instance.LateChestCells.Count == 1, 30, "al pis 2 hi ha un cofre de benvinguda");
        if (failed) yield break;
        if (!Expect(NetCoop.LateChestsOwed == 0, "el cofre ja no es deu")) yield break;
        // El jugador ix i torna: no ha de demanar permís
        yield return WaitFor(() => s.Players.Count == 1, 60, "el company ix");
        yield return WaitFor(() => s.Players.Count == 2, 60, "torna a entrar");
        if (failed) yield break;
        if (!Expect(s.JoinRequests.Count == 0 && NetCoop.LateChestsOwed == 0, "qui torna no demana permís ni suma cofre")) yield break;
        int back = s.Players.Keys.First(id => id != s.LocalId);
        yield return WaitFor(() => NetCoop.IsDown(back), 40, "qui torna també entra mort");
        yield return WaitFor(() => !NetCoop.IsDown(back), 20, "i reapareix");
        yield return new WaitForSecondsRealtime(6f);
        s.Leave(null);
        Pass();
    }

    IEnumerator LateJoin170()
    {
        string codePath = join.Substring("code-file:".Length);
        yield return WaitFor(() => File.Exists(codePath + ".go"), 90, "l'amfitrió ja juga");
        yield return JoinRoom170();
        if (failed) yield break;
        var s = NetSession.Instance;
        yield return WaitFor(() => Scene == "Dungeon", 30, "carrega directament la masmorra");
        yield return WaitFor(() => Spectate.Active, 30, "entra com a espectador (mort)");
        yield return WaitFor(() => !Spectate.Active, 30, "reapareix");
        var player = FindFirstObjectByType<PlayerHealth>();
        if (!Expect(player != null && player.currentHealth == player.maxHealth, "reapareix amb tota la vida")) yield break;
        var board = FindFirstObjectByType<InGameNetUI>();
        if (!Expect(board != null && s.Players.Values.All(p => board.ListText.Contains(NetSession.Safe(p.name))), "el marcador de qui entra tard mostra tots els jugadors (" + (board != null ? board.ListText.Replace("\n", " | ") : "sense marcador") + ")")) yield break;
        yield return WaitFor(() => RunState.Floor == 2 && DungeonGenerator.Instance != null, 40, "passa al pis 2 amb l'amfitrió");
        yield return new WaitForSecondsRealtime(4f);
        s.Leave(null);
        yield return new WaitForSecondsRealtime(1f);
        SceneManager.LoadScene("MainMenu");
        yield return new WaitForSecondsRealtime(3f);
        yield return JoinRoom170();
        if (failed) yield break;
        s = NetSession.Instance;
        yield return WaitFor(() => Scene == "Dungeon" && RunState.Floor == 2, 30, "torna directament al pis 2");
        yield return WaitFor(() => Spectate.Active, 30, "torna mort");
        yield return WaitFor(() => !Spectate.Active, 30, "torna a reaparéixer");
        yield return new WaitForSecondsRealtime(2f);
        Pass();
    }
}
