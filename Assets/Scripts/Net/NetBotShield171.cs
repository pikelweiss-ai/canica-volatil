using System.Collections;
using System.Linq;
using UnityEngine;

// Escut de mirall en PvP (v1.7.1), dos processos:  shieldhost170 + shieldjoin170.
// L'amfitrió fa colps al client amb l'escut en diferents angles i estats i comprova quins para i quins no.
public partial class NetBot
{
    IEnumerator ShieldHost170()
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
        yield return new WaitForSecondsRealtime(3f);
        var peer = s.Players[rival];
        Vector2 there = new Vector2(peer.x, peer.y);
        var near = FreeSpot(there, 3f, there);
        if (!Expect(near.HasValue, "lloc lliure per a l'atacant")) yield break;
        PutPlayer(near.Value);
        yield return new WaitForSecondsRealtime(.6f);
        there = new Vector2(peer.x, peer.y);
        float toHost = Mathf.Atan2(near.Value.y - there.y, near.Value.x - there.x) * Mathf.Rad2Deg;
        var fighter = match.Fighters[rival];

        // Un colp de 5 amb l'estat de l'escut que es diu; torna el mal que ha entrat (0 = parat)
        int Shot(bool raised, float aimDegrees, string weapon, bool poison = false)
        {
            var live = s.Players[rival];
            live.shieldRaised = raised; live.aim = (short)Mathf.RoundToInt(aimDegrees); live.weapon = weapon; live.down = false;
            fighter.budget = 1000f; // que el topall de mal per segon no amague res
            int before = fighter.health + fighter.shield;
            match.ApplyHit(me, rival, 5, poison);
            return before - (fighter.health + fighter.shield);
        }
        // El mal de PvP va sobre 5: una bala de mal 1 lleva 5, de 2 lleva 10...
        if (!Expect(PvpMatch.ScaleDamage(1) == 5 && PvpMatch.ScaleDamage(2) == 10 && PvpMatch.ScaleDamage(3) == 15 && PvpMatch.WeaponPvpDamage("SMG") == 4 && PvpMatch.WeaponPvpDamage("Llancamines") == 15, "el mal de PvP és sobre 5 (1→5, 2→10, 3→15; SMG 4; Llançamines 15)")) yield break;
        const string shield = "EscutMirall";
        if (!Expect(Shot(true, toHost, shield) == 0, "escut alçat mirant l'atacant: colp parat")) yield break;
        if (!Expect(Shot(true, toHost + 50f, shield) == 0, "escut a 50° de l'atacant (dins de l'arc): parat")) yield break;
        if (!Expect(Shot(true, toHost - 50f, shield) == 0, "escut a -50° de l'atacant: parat")) yield break;
        if (!Expect(Shot(true, toHost + 90f, shield) == 5, "escut a 90° (de costat): el colp passa")) yield break;
        if (!Expect(Shot(true, toHost + 180f, shield) == 5, "escut d'esquena a l'atacant: el colp passa")) yield break;
        if (!Expect(Shot(false, toHost, shield) == 5, "escut abaixat: el colp passa")) yield break;
        if (!Expect(Shot(true, toHost, "Pistola") == 5, "amb una altra arma a la mà no para res")) yield break;
        if (!Expect(Shot(true, toHost, shield, poison: true) == 0, "l'escut també para el veneno de front")) yield break;
        int leaked = 0;
        for (int i = 0; i < 40; i++) leaked += Shot(true, toHost + Mathf.Sin(i) * 40f, shield);
        if (!Expect(leaked == 0, "40 colps seguits de front (amb vaivé d'apuntat) tots parats (passen " + leaked + ")")) yield break;
        s.Players[rival].shieldRaised = false;
        s.SendChat("T:end");
        yield return new WaitForSecondsRealtime(1f);
        Pass();
    }

    IEnumerator ShieldJoin170()
    {
        yield return JoinRoom170();
        if (failed) yield break;
        var s = NetSession.Instance;
        yield return WaitFor(() => Scene == "Lobby", 20, "lobby");
        yield return new WaitForSecondsRealtime(1f);
        s.SetReady(true);
        yield return WaitFor(() => PvpMatch.Instance != null && PvpMatch.Instance.State == PvpMatch.Phase.Playing, 60, "partida en joc");
        if (failed) yield break;
        bool end = false;
        s.ChatReceived += line => { if (!line.system && line.text == "T:end") end = true; };
        yield return WaitFor(() => end, 90, "l'amfitrió acaba la prova");
        Pass();
    }
}
