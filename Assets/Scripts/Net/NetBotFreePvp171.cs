using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// PVP lliure al mapa lliure (-botFreePvp171, amfitrió amb -botMode free + un client). Es parlen pel xat: «T:n» ordre, «D:n:text» resposta.
public partial class NetBot
{
    static PvpTarget TargetOf(int playerId) =>
        FindObjectsByType<PvpTarget>(FindObjectsSortMode.None).FirstOrDefault(t => t != null && t.id == playerId);

    IEnumerator HostFreePvp171()
    {
        var s = NetSession.Instance;
        var peer = s.Players.Values.First(p => !p.isHost);
        int me = s.LocalId;
        yield return WaitFor(() => CreativeMode.Instance != null, 10, "Creatiu de l'amfitrió");
        if (failed) yield break;
        var hp = GameObject.FindWithTag("Player").GetComponent<PlayerHealth>();
        var inbox = new List<string>();
        void On(NetSession.ChatLine line) { if (!line.system && line.text.StartsWith("D:")) inbox.Add(line.text); }
        s.ChatReceived += On;
        IEnumerator Order(string n, string extra = "")
        {
            s.SendChat("T:" + n + extra);
            string prefix = "D:" + n + ":";
            float until = Time.realtimeSinceStartup + 25f;
            while (!inbox.Any(t => t.StartsWith(prefix)))
            {
                if (Time.realtimeSinceStartup > until) { Fail("el client no contesta a " + n); yield break; }
                yield return null;
            }
            lastAnswer = inbox.First(t => t.StartsWith(prefix)); inbox.Remove(lastAnswer);
        }

        // 0) Sense PVP no passa res
        yield return new WaitForSecondsRealtime(1f);
        int full = hp.currentHealth; // cors (ja no compten: al PVP lliure mana la barra de 100)
        if (!Expect(!FreePvp.On, "el PVP lliure comença desactivat")) yield break;
        yield return Order("0");
        if (failed) yield break;
        yield return new WaitForSecondsRealtime(.8f);
        if (!Expect(FreePvp.HpOf(me) == 100, "sense PVP el client no fa mal a l'amfitrió")) yield break;

        // 1) Activat: el client colpeja l'amfitrió (20 de mal = un cor)
        FreePvp.SetOn(true);
        yield return new WaitForSecondsRealtime(1.5f);
        if (shots != null)
        {
            typeof(CreativeMode).GetMethod("Toggle", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(CreativeMode.Instance, null);
            yield return Shot("freepvp-panell");
            typeof(CreativeMode).GetMethod("Toggle", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(CreativeMode.Instance, null);
        }
        yield return Order("1");
        if (failed) yield break;
        yield return new WaitForSecondsRealtime(.8f);
        if (!Expect(FreePvp.HpOf(me) == 80, "amb PVP el client lleva 20 de vida a l'amfitrió (" + FreePvp.HpOf(me) + "/100)")) yield break;
        if (!Expect(lastAnswer.EndsWith(":ok"), "el client veu el PVP activat: " + lastAnswer)) yield break;

        // 2) L'amfitrió colpeja el client (40 de mal = dos cors)
        var onClient = TargetOf(peer.id);
        if (!Expect(onClient != null, "l'amfitrió veu la diana del client")) yield break;
        onClient.Hit(0, ProjectileEffect.None, 40);
        yield return Order("2");
        if (failed) yield break;
        if (!Expect(lastAnswer.EndsWith(":ok"), "l'amfitrió lleva dos cors al client: " + lastAnswer)) yield break;

        // 3) Desactivat: el client ja no pot fer mal
        int mine = hp.currentHealth;
        FreePvp.SetOn(false);
        yield return new WaitForSecondsRealtime(1f);
        yield return Order("3");
        if (failed) yield break;
        yield return new WaitForSecondsRealtime(.8f);
        if (!Expect(hp.currentHealth == mine, "en desactivar-lo, l'amfitrió ja no perd cors")) yield break;
        if (!Expect(lastAnswer.EndsWith(":ok"), "el client veu el PVP desactivat: " + lastAnswer)) yield break;
        // 4) Torreta al PVP lliure: barra de 60 amb icona, bales visibles, 5 de mal per bala, i el rival la pot trencar
        FreePvp.SetOn(true);
        yield return new WaitForSecondsRealtime(1.5f);
        {
            var player = GameObject.FindWithTag("Player");
            Vector2 home = player.transform.position;
            var tspot = FreeSpot(home, 1.2f, home);
            if (!Expect(tspot.HasValue, "lloc lliure per a la torreta")) yield break;
            var cspot = FreeSpot(tspot.Value, 2.5f, tspot.Value);
            if (!Expect(cspot.HasValue, "lloc lliure per al rival")) yield break;
            var unit = PlaceTurretLikeWeapon(tspot.Value);
            yield return null;
            if (!Expect(unit.PvpMode && unit.Health == TurretUnit.PvpMaxHp, "la torreta del PVP lliure té barra de vida (" + unit.Health + ")")) yield break;
            if (!Expect(unit.GetComponentsInChildren<SpriteRenderer>(true).Any(sr => sr.name.StartsWith("Icona de vida")), "la barra de la torreta té icona")) yield break;
            if (!Expect(GameObject.Find("Barra de vida PVP") != null, "l'amfitrió veu la seua barra de vida de 100 (" + FreePvp.HpOf(me) + ")")) yield break;
            yield return Order("t1", ":" + cspot.Value.x.ToString("0.00") + ":" + cspot.Value.y.ToString("0.00"));
            if (failed) yield break;
            if (!Expect(lastAnswer.EndsWith(":ok"), "el client: " + lastAnswer)) yield break;
            int lost = 100 - FreePvp.HpOf(peer.id);
            if (!Expect(lost > 0 && lost % 5 == 0, "la torreta lleva al client punts de vida de 5 en 5 (" + lost + ")")) yield break;
            if (!Expect(FreePvp.HpOf(me) == 100, "la torreta no fa mal al seu amo")) yield break;
            if (!Expect(GameObject.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Any(sr => sr.name == "Barra PVP vida"), "barra de vida damunt del rival")) yield break;
            yield return Order("t2");
            if (failed) yield break;
            yield return WaitFor(() => unit == null, 6, "el client trenca la torreta del PVP lliure");
            if (failed) yield break;
            if (!Expect(lastAnswer.EndsWith(":ok"), "el client veu la torreta trencada: " + lastAnswer)) yield break;
        }
        s.ChatReceived -= On;
        s.SendChat("T:end");
    }

    IEnumerator JoinFreePvp171()
    {
        var s = NetSession.Instance;
        var hp = GameObject.FindWithTag("Player").GetComponent<PlayerHealth>();
        var inbox = new List<string>();
        void On(NetSession.ChatLine line) { if (!line.system && line.text.StartsWith("T:")) inbox.Add(line.text); }
        s.ChatReceived += On;
        int full = hp.currentHealth; // cors (ja no compten: al PVP lliure mana la barra de 100)
        var host = s.Players.Values.First(p => p.isHost);
        while (true)
        {
            while (inbox.Count == 0) yield return null;
            string order = inbox[0].Substring(2); inbox.RemoveAt(0);
            var args = order.Split(':'); order = args[0];
            if (order == "end") break;
            string result = "ok";
            if (order == "0" || order == "1")
            {
                float until = Time.realtimeSinceStartup + 6f;
                if (order == "1") while ((!FreePvp.On || TargetOf(host.id) == null) && Time.realtimeSinceStartup < until) yield return null;
                var t = TargetOf(host.id);
                if (order == "1" && (t == null || !FreePvp.On)) result = "el client no veu el PVP activat o la diana de l'amfitrió";
                else if (t != null) t.Hit(0, ProjectileEffect.None, 20);
            }
            else if (order == "2")
            {
                float until = Time.realtimeSinceStartup + 6f;
                while (FreePvp.HpOf(s.LocalId) == 100 && Time.realtimeSinceStartup < until) yield return null;
                yield return new WaitForSecondsRealtime(.4f);
                if (FreePvp.HpOf(s.LocalId) != 60) result = "vida " + FreePvp.HpOf(s.LocalId) + "/100, esperava 60";
            }
            else if (order == "3")
            {
                float until = Time.realtimeSinceStartup + 4f;
                while (FreePvp.On && Time.realtimeSinceStartup < until) yield return null;
                var t = TargetOf(host.id);
                if (FreePvp.On) result = "el client encara veu el PVP activat";
                else if (t != null) t.Hit(0, ProjectileEffect.None, 40); // no ha de fer res
            }
            else if (order == "t1")
            {
                PutPlayer(new Vector2(float.Parse(args[1]), float.Parse(args[2])));
                yield return WaitFor(() => FindObjectsByType<TurretUnit>(FindObjectsSortMode.None).Any(t => t.VisualOwner == host.id), 10, "el client veu la torreta de l'amfitrió");
                int bullets = TurretBullet.Spawned;
                yield return new WaitForSecondsRealtime(2.4f);
                if (FreePvp.HpOf(s.LocalId) >= 100) result = "el client no ha perdut vida (barra " + FreePvp.HpOf(s.LocalId) + ")";
                else if (TurretBullet.Spawned == bullets) result = "el client no ha vist cap bala";
                else if (!FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Any(sr => sr.name == "Barra PVP vida")) result = "falta la barra de vida damunt de l'amfitrió";
            }
            else if (order == "t2")
            {
                var target = FindObjectsByType<PvpTarget>(FindObjectsSortMode.None).FirstOrDefault(t => t.id == PvpMatch.TurretIdBase + host.id);
                if (target == null) result = "el client no veu la diana de la torreta";
                else
                    for (int i = 0; i < 4 && target != null; i++)
                    {
                        target.GetComponent<EnemyHealth>().TakeProjectileHit(8, Vector2.zero, ProjectileEffect.None, 20);
                        yield return new WaitForSecondsRealtime(.6f);
                    }
                yield return WaitFor(() => !FindObjectsByType<TurretUnit>(FindObjectsSortMode.None).Any(t => t.VisualOwner == host.id), 6, "la torreta desapareix al client");
            }
            s.SendChat("D:" + order + ":" + result);
        }
        s.ChatReceived -= On;
        yield return new WaitForSecondsRealtime(.5f);
    }
}
