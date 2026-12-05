using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Torreta en PvP amb dos processos (v1.7.1):  turrethost170 + turretjoin170 (-botMode royale). Xat: «T:ordre» / «D:ordre:resultat».
public partial class NetBot
{
    static Vector2? FreeSpot(Vector2 origin, float distance, Vector2? seenFrom)
    {
        for (int k = 0; k < 16; k++)
        {
            float angle = k * Mathf.PI / 8f;
            var p = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
            if (TileNav.Ready() && !TileNav.CircleFree(p, .3f)) continue;
            if (seenFrom.HasValue && TileNav.Ready() && !TileNav.LineOfSight(seenFrom.Value, p, 0f, true)) continue;
            return p;
        }
        return null;
    }

    static void PutPlayer(Vector2 at)
    {
        var hero = GameObject.FindWithTag("Player");
        hero.transform.position = at;
        if (hero.TryGetComponent<Rigidbody2D>(out var body)) body.position = at;
    }

    // les proves belluguen la canica uns centímetres per a comprovar que la torreta també dispara a qui es mou
    static IEnumerator Wiggle(float seconds)
    {
        var hero = GameObject.FindWithTag("Player");
        Vector2 centre = hero.transform.position;
        Vector2[] steps = { new Vector2(.35f, 0), new Vector2(-.35f, 0), new Vector2(0, .35f), new Vector2(0, -.35f) };
        for (float end = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < end;)
        {
            foreach (var step in steps)
            {
                if (TileNav.Ready() && !TileNav.CircleFree(centre + step, .3f)) continue;
                PutPlayer(centre + step); break;
            }
            yield return new WaitForSecondsRealtime(.12f);
            PutPlayer(centre);
            yield return new WaitForSecondsRealtime(.12f);
        }
    }

    static TurretUnit PlaceTurretLikeWeapon(Vector2 at)
    {
        var weapon = NetCoop.Weapon("BaculTorreta");
        var go = new GameObject("Torreta");
        go.transform.position = at;
        var unit = go.AddComponent<TurretUnit>();
        unit.Setup(weapon, GameObject.FindWithTag("Player").transform);
        NetCoop.TurretPlaced(weapon, at);
        return unit;
    }

    IEnumerator TurretHost170()
    {
        yield return HostRoom170(RoomMode.BattleRoyale);
        if (failed) yield break;
        var s = NetSession.Instance;
        yield return WaitFor(() => s.Players.Count == 2 && s.EveryoneReady, 90, "rival dins i llest");
        s.StartCountdown();
        yield return WaitFor(() => PvpMatch.Instance != null && PvpMatch.Instance.State == PvpMatch.Phase.Playing, 40, "partida en joc");
        if (failed) yield break;
        var match = PvpMatch.Instance;
        int me = s.LocalId, rival = s.Players.Keys.First(id => id != me);
        yield return new WaitForSecondsRealtime(3f); // fi de la protecció de reaparició
        var hero = GameObject.FindWithTag("Player");
        var inbox = new List<string>();
        s.ChatReceived += line => { if (!line.system && line.text.StartsWith("D:")) inbox.Add(line.text); };
        IEnumerator Order(string order, string waitFor)
        {
            s.SendChat("T:" + order);
            float until = Time.realtimeSinceStartup + 25f;
            while (!inbox.Any(t => t.StartsWith("D:" + waitFor)))
            {
                if (Time.realtimeSinceStartup > until) { Fail("el client no contesta a " + order); yield break; }
                yield return null;
            }
            lastAnswer = inbox.First(t => t.StartsWith("D:" + waitFor)); inbox.Remove(lastAnswer);
        }
        int atRival = 0, atMe = 0, fromRival = 0;
        TurretUnit.Fired += (turret, id) =>
        {
            if (turret.VisualOwner == 0 && id == rival) atRival++;
            if (id == me) atMe++;
            if (turret.VisualOwner == rival) fromRival++;
        };

        // 1) La meua torreta, amb mi al costat: dispara al rival i mai a mi
        Vector2 home = hero.transform.position;
        var turretSpot = FreeSpot(home, 1.2f, home);
        if (!Expect(turretSpot.HasValue, "lloc lliure per a la torreta")) yield break;
        var farSpot = FreeSpot(turretSpot.Value, 4.7f, turretSpot.Value);
        var clientSpot = FreeSpot(turretSpot.Value, 2.5f, turretSpot.Value);
        if (!Expect(clientSpot.HasValue, "lloc lliure per al rival")) yield break;
        float fullRival = match.Fighters[rival].health, fullMe = match.Fighters[me].health;
        var shotTimes = new List<float>();
        TurretUnit.Fired += (turret, id) => { if (turret.VisualOwner == 0 && id == rival) shotTimes.Add(Time.time); };
        var unit = PlaceTurretLikeWeapon(turretSpot.Value);
        yield return null;
        if (!Expect(unit.PvpMode && unit.Health == TurretUnit.PvpMaxHp, "la torreta PvP té barra de vida de " + TurretUnit.PvpMaxHp + " punts (" + unit.Health + ")")) yield break;
        if (!Expect(unit.GetComponentsInChildren<TMPro.TextMeshPro>(true).Any(t => t.text == unit.Health.ToString()) &&
                    unit.GetComponentsInChildren<SpriteRenderer>(true).Any(sr => sr.name.StartsWith("Icona de vida")), "la barra mostra el número de vida i una icona")) yield break;
        // Fora d'abast (4,7 caselles; l'abast és 3,5): no dispara
        if (farSpot.HasValue)
        {
            yield return Order("go:" + farSpot.Value.x.ToString("0.00") + ":" + farSpot.Value.y.ToString("0.00"), "go");
            if (failed) yield break;
            yield return new WaitForSecondsRealtime(1.2f);
            if (!Expect(atRival == 0, "fora d'abast (" + TurretUnit.PvpRange + ") la torreta no dispara (" + atRival + " trets)")) yield break;
        }
        int bulletsBefore = TurretBullet.Spawned;
        yield return Order("go:" + clientSpot.Value.x.ToString("0.00") + ":" + clientSpot.Value.y.ToString("0.00"), "go");
        if (failed) yield break;
        // v1.7.1: el rival és dins de l'abast i està quiet: la torreta li dispara igualment, i el canó el mira
        yield return new WaitForSecondsRealtime(1.0f);
        atRival = 0; fullRival = match.Fighters[rival].health;
        yield return new WaitForSecondsRealtime(2.2f);
        if (!Expect(atRival > 0, "un rival quiet dins de l'abast també rep trets (" + atRival + ")")) yield break;
        yield return Shot("torreta-rival-quiet");
        if (!Expect(unit.WatchedRival == rival, "el canó de la torreta mira el rival més prop (" + unit.WatchedRival + ")")) yield break;
        float want = Mathf.Atan2(clientSpot.Value.y - turretSpot.Value.y, clientSpot.Value.x - turretSpot.Value.x) * Mathf.Rad2Deg;
        if (!Expect(Mathf.Abs(Mathf.DeltaAngle(unit.BarrelAngle, want)) < 8f, "el canó apunta al rival (" + unit.BarrelAngle.ToString("0") + "° i hauria de ser " + want.ToString("0") + "°)")) yield break;
        if (!Expect(lastAnswer.EndsWith(":ok"), "a la pantalla del client, el canó de la torreta de l'amfitrió mira el client: " + lastAnswer)) yield break;
        yield return Order("move", "move");   // el rival es belluga: també
        if (failed) yield break;
        if (!Expect(atRival > 0, "la torreta de l'amfitrió dispara al rival quan es belluga (" + atRival + " trets)")) yield break;
        if (!Expect(atMe == 0, "la torreta de l'amfitrió no dispara mai al seu amo")) yield break;
        float lost = fullRival - match.Fighters[rival].health;
        if (!Expect(lost > 0 && Mathf.Approximately(lost % 5f, 0f), "cada bala de la torreta lleva 5 (el rival ha perdut " + lost + ")")) yield break;
        float minGap = 99f; for (int i = 1; i < shotTimes.Count; i++) minGap = Mathf.Min(minGap, shotTimes[i] - shotTimes[i - 1]);
        if (!Expect(shotTimes.Count < 2 || minGap >= TurretUnit.PvpShotEvery - .08f, "cadència baixa: un tret cada " + minGap.ToString("0.00") + " s com a mínim (" + TurretUnit.PvpShotEvery + ")")) yield break;
        if (!Expect(TurretBullet.Spawned - bulletsBefore >= atRival && TurretUnit.BulletSpeed >= 25f, "les bales es veuen (" + (TurretBullet.Spawned - bulletsBefore) + ") i són molt ràpides (" + TurretUnit.BulletSpeed + ")")) yield break;
        if (!Expect(match.Fighters[me].health >= fullMe, "l'amo no perd vida")) yield break;
        if (!Expect(lastAnswer.EndsWith(":ok"), "a la pantalla del client, la torreta no apunta a l'amo i li arriben les bales: " + lastAnswer)) yield break;
        // 2) El rival la trenca a trets
        yield return Order("break", "break");
        if (failed) yield break;
        yield return WaitFor(() => unit == null || TurretUnit.All.Count == 0, 6, "el rival trenca la torreta de l'amfitrió");
        if (failed) yield break;
        if (!Expect(lastAnswer.EndsWith(":ok"), "el client també veu la torreta trencada: " + lastAnswer)) yield break;

        // 2b) Nerf del Llançamines: l'explosió d'una mina fa 15 al rival (abans 24)
        // la torreta ara dispara també al rival quiet: li tornem la vida plena perquè no mora (ni li caiga cap cura endarrerida) abans de les proves següents
        match.ApplyHeal(rival, 200, 0f);
        yield return new WaitForSecondsRealtime(1.0f);
        Vector2 where = new Vector2(s.Players[rival].x, s.Players[rival].y);
        float beforeMine = match.Fighters[rival].health;
        Fx.Explode(where, 1.2f, 0, 4, hero.transform, mine: true);
        yield return new WaitForSecondsRealtime(.6f);
        if (!Expect(beforeMine - match.Fighters[rival].health == 15, "una mina del Llançamines lleva 15 al rival (" + (beforeMine - match.Fighters[rival].health) + ")")) yield break;

        // 3) La torreta del client, amb el client al costat: dispara a l'amfitrió i no a l'amo
        var near = FreeSpot(where, 2.5f, where);
        if (near.HasValue) PutPlayer(near.Value);
        fullMe = match.Fighters[me].health;
        fromRival = 0;
        yield return Order("own", "own");   // l'amfitrió es queda quiet: la torreta del client li dispara igualment
        if (failed) yield break;
        if (!Expect(match.Fighters[me].health < fullMe, "la torreta del client em lleva vida (" + match.Fighters[me].health + ")")) yield break;
        if (!Expect(lastAnswer.EndsWith(":ok"), "a la pantalla del client, la seua torreta no dispara a ell: " + lastAnswer)) yield break;
        s.SendChat("T:end");
        yield return new WaitForSecondsRealtime(1f);
        Pass();
    }

    IEnumerator TurretJoin170()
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
        int me = s.LocalId, host = s.Players.Values.First(p => p.isHost).id;
        var inbox = new List<string>();
        s.ChatReceived += line => { if (!line.system && line.text.StartsWith("T:")) inbox.Add(line.text); };
        int atMe = 0, atHost = 0, ownAtHost = 0;
        TurretUnit.Fired += (turret, id) =>
        {
            if (id == me) atMe++;
            if (turret.VisualOwner == host && id == host) atHost++; // la torreta remota de l'amfitrió apuntant al seu amo
            if (turret.VisualOwner == 0 && id == host) ownAtHost++;
        };
        while (true)
        {
            while (inbox.Count == 0) yield return null;
            var parts = inbox[0].Substring(2).Split(':'); inbox.RemoveAt(0);
            string result = "ok";
            if (parts[0] == "end") break;
            if (parts[0] == "go")
            {
                PutPlayer(new Vector2(float.Parse(parts[1]), float.Parse(parts[2])));
                yield return WaitFor(() => FindObjectsByType<TurretUnit>(FindObjectsSortMode.None).Any(t => t.VisualOwner == host), 10, "el client veu la torreta de l'amfitrió");
                yield return new WaitForSecondsRealtime(1.0f);
                atMe = 0; atHost = 0;
                yield return new WaitForSecondsRealtime(2.2f);
                // quiet: la torreta li dispara igualment, i el canó de la còpia remota mira el client (és el rival de l'amfitrió)
                var copy = FindObjectsByType<TurretUnit>(FindObjectsSortMode.None).FirstOrDefault(t => t.VisualOwner == host);
                var hero = GameObject.FindWithTag("Player");
                if (atHost > 0) result = "la torreta remota ha disparat a l'amo " + atHost + " vegades";
                else if (copy != null && Vector2.Distance(copy.transform.position, hero.transform.position) < TurretUnit.PvpRange - .2f)
                {
                    if (atMe == 0) result = "la torreta no ha disparat a un client quiet dins de l'abast (ha de disparar igual)";
                    else {
                    Vector2 d = hero.transform.position - copy.transform.position;
                    float want = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    if (copy.WatchedRival != me) result = "la còpia remota de la torreta no mira el client (mira " + copy.WatchedRival + ")";
                    else if (Mathf.Abs(Mathf.DeltaAngle(copy.BarrelAngle, want)) > 8f) result = "el canó de la còpia remota apunta a " + copy.BarrelAngle.ToString("0") + "° i hauria de ser " + want.ToString("0") + "°";
                    }
                }
            }
            else if (parts[0] == "move")
            {
                atMe = 0;
                yield return Wiggle(2.4f);
                if (atHost > 0) result = "la torreta remota ha disparat a l'amo " + atHost + " vegades";
                else if (atMe == 0) result = "el client no ha vist cap bala de la torreta cap a ell (bug: la torreta no el mira)";
            }
            else if (parts[0] == "break")
            {
                var target = FindObjectsByType<PvpTarget>(FindObjectsSortMode.None).FirstOrDefault(t => t.id == PvpMatch.TurretIdBase + host);
                if (target == null) result = "el client no veu la diana de la torreta";
                else
                {
                    for (int i = 0; i < 4 && target != null; i++)
                    {
                        target.GetComponent<EnemyHealth>().TakeProjectileHit(8, Vector2.zero, ProjectileEffect.None, 20);
                        yield return new WaitForSecondsRealtime(.6f);
                        if (i == 0)
                        {   // la barra de vida de la còpia del client baixa igual que la de l'amo (60 - 20 = 40)
                            var copy = FindObjectsByType<TurretUnit>(FindObjectsSortMode.None).FirstOrDefault(t => t.VisualOwner == host);
                            if (copy == null || copy.Health != TurretUnit.PvpMaxHp - 20) result = "la barra de vida de la torreta al client mostra " + (copy != null ? copy.Health.ToString() : "res") + ", esperava " + (TurretUnit.PvpMaxHp - 20);
                        }
                    }
                }
                yield return WaitFor(() => !FindObjectsByType<TurretUnit>(FindObjectsSortMode.None).Any(t => t.VisualOwner == host), 6, "la torreta de l'amfitrió desapareix");
                if (failed) yield break;
            }
            else if (parts[0] == "own")
            {
                var hero = GameObject.FindWithTag("Player");
                var spot = FreeSpot(hero.transform.position, 1.2f, hero.transform.position);
                if (spot.HasValue) PlaceTurretLikeWeapon(spot.Value);
                atMe = 0;
                yield return new WaitForSecondsRealtime(3f);
                if (atMe > 0) result = "la meua torreta m'ha disparat " + atMe + " vegades";
                else if (ownAtHost == 0) result = "la meua torreta no ha disparat a l'amfitrió";
            }
            s.SendChat("D:" + parts[0] + ":" + result);
        }
        yield return new WaitForSecondsRealtime(1f);
        Pass();
    }
}
