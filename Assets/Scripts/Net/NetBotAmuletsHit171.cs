using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

// v1.7.1: els amulets d'un CLIENT en línia (cooperatiu a la masmorra). Dos jocs al mateix PC amb -botAmuletsHit171.
// L'amfitrió equipa cada amulet al client; el client el fa servir (colpeja la còpia d'un enemic, es fa mal, etc.)
// i l'amfitrió mesura el que ha passat de veritat. Es parlen pel xat («T:n» prova, «D:n:text» fet, «C:n» comprovació extra).
public partial class NetBot
{
    static readonly Amulet[] HitCases171 =
    {
        Amulet.Whetstone, Amulet.ForbiddenBook, Amulet.DragonHeart, Amulet.PoisonDrop, Amulet.Horseshoe, Amulet.Hourglass,
        Amulet.Magnet, Amulet.StoneHeart, Amulet.HawkEye, Amulet.ShatteredMirror, Amulet.VampireTooth, Amulet.LuckyCoin,
        Amulet.FallenStar, Amulet.Thorns, Amulet.GlassShield, Amulet.PhoenixFeather
    };

    IEnumerator HostAmuletsHit171()
    {
        var s = NetSession.Instance;
        var peer = s.Players.Values.First(p => !p.isHost);
        Vector3 center = Phase0Origin();
        MovePhase0Player(center + Vector3.down);
        var go = SpawnPhase0Enemy("Malo", center + Vector3.right * 3);
        var dummy = go.GetComponent<EnemyHealth>();
        dummy.maxHealth = dummy.currentHealth = 5000;
        go.GetComponent<EnemyPathfindingAI>().enabled = false;

        var inbox = new List<string>();
        void On(NetSession.ChatLine line) { if (!line.system && line.text.StartsWith("D:")) inbox.Add(line.text); }
        s.ChatReceived += On;
        var problems = new List<string>();
        string Take(string prefix)
        {
            int at = inbox.FindIndex(t => t.StartsWith(prefix));
            if (at < 0) return null;
            var text = inbox[at]; inbox.RemoveAt(at); return text;
        }
        IEnumerator Answer(string prefix, string label)
        {
            float until = Time.realtimeSinceStartup + 25f;
            string text;
            while ((text = Take(prefix)) == null)
            {
                if (Time.realtimeSinceStartup > until) { problems.Add(label + ": el client no ha contestat"); yield break; }
                yield return null;
            }
            lastAnswer = text;
        }

        // Espera que el client veja la còpia de l'enemic
        yield return new WaitForSecondsRealtime(2f);
        s.SendChat("T:go");
        yield return Answer("D:go", "inici");
        if (failed) yield break;
        for (int i = 0; i < HitCases171.Length; i++)
        {
            var amulet = HitCases171[i];
            string name = amulet.ToString();
            for (int slot = 0; slot < RunAmulets.Slots; slot++) RunAmulets.Apply(peer.id, RunAmulets.Action.Discard, slot, 0);
            foreach (var lying in FindObjectsByType<AmuletPickup>(FindObjectsSortMode.None)) DestroyImmediate(lying.gameObject);
            RunAmulets.Buy(peer.id, amulet);
            if (!RunAmulets.Get(peer.id).Has(amulet)) { problems.Add(name + ": l'amfitrió no ha pogut equipar-lo"); continue; }
            yield return new WaitForSecondsRealtime(.4f);
            int before = dummy.currentHealth;
            if (amulet == Amulet.FallenStar) RunAmulets.Get(peer.id).StarReady = Time.time;
            s.SendChat("T:" + i);
            lastAnswer = null;
            yield return Answer("D:" + i + ":", name);
            if (lastAnswer == null) { yield return new WaitForSecondsRealtime(.5f); continue; }
            string note = lastAnswer.Substring(lastAnswer.IndexOf(':', 2) + 1);
            if (note != "ok") problems.Add(name + " (al client): " + note);
            float settle = amulet == Amulet.PoisonDrop ? 4.2f : amulet == Amulet.FallenStar ? 3.5f : .9f;
            yield return new WaitForSecondsRealtime(settle);
            int delta = before - dummy.currentHealth;
            void Expect(int want, string what)
            {
                if (delta != want) problems.Add(name + ": " + what + " — esperat " + want + ", ha fet " + delta);
                else Ok(name + ": " + what + " = " + delta);
            }
            switch (amulet)
            {
                case Amulet.Whetstone: Expect(7, "3 colps de 2 amb +1 al tercer"); break;
                case Amulet.ForbiddenBook: Expect(15, "colp de 10 amb +50 %"); break;
                case Amulet.DragonHeart: Expect(13, "colp de 10 amb la vida baixa"); break;
                case Amulet.PoisonDrop:
                    if (delta <= 40) problems.Add(name + ": 40 colps d'1 i el verí no ha fet res (" + delta + ")"); else Ok(name + ": 40 colps d'1 = " + delta);
                    break;
                case Amulet.FallenStar:
                    if (delta < 6) problems.Add(name + ": l'estrella no ha caigut sobre l'enemic del client (" + delta + ")"); else Ok(name + ": estrella = " + delta);
                    break;
                case Amulet.Thorns: Expect(1, "espines tornades"); break;
                case Amulet.LuckyCoin:
                    if (RunAmulets.ChestQuality(ChestRarity.Comu, peer.id, .149f) != ChestRarity.PocComu ||
                        RunAmulets.ChestQuality(ChestRarity.Comu, peer.id, .15f) != ChestRarity.Comu)
                        problems.Add(name + ": el cofre no puja de qualitat per al client");
                    else Ok(name + ": cofre del client");
                    break;
                case Amulet.VampireTooth:
                    for (int k = 0; k < 12; k++) RunAmulets.Killed(peer.id);
                    yield return new WaitForSecondsRealtime(1.2f);
                    s.SendChat("T:C" + i);
                    lastAnswer = null;
                    yield return Answer("D:C" + i + ":", name + " (cura)");
                    if (lastAnswer != null && !lastAnswer.EndsWith(":ok")) problems.Add(name + " (cura al client): " + lastAnswer);
                    break;
                case Amulet.PhoenixFeather:
                    yield return new WaitForSecondsRealtime(1f);
                    if (RunAmulets.Get(peer.id).Has(Amulet.PhoenixFeather) || !RunAmulets.Get(peer.id).PhoenixUsed)
                        problems.Add(name + ": l'amfitrió no ha gastat la ploma del client");
                    else Ok(name + ": gastada també a l'amfitrió");
                    break;
            }
            if (amulet == Amulet.Whetstone) Ok("fins ací el client ha rebut el mal amb els amulets");
        }
        s.SendChat("T:end");
        s.ChatReceived -= On;
        if (problems.Count > 0) { Fail("AMULETS DEL CLIENT: " + string.Join(" || ", problems)); yield break; }
        Ok("tots els amulets funcionen al client");
    }

    string lastAnswer;

    IEnumerator JoinAmuletsHit171()
    {
        var s = NetSession.Instance;
        var player = DungeonGenerator.Instance.player;
        var hp = player.GetComponent<PlayerHealth>();
        int baseHp = hp.maxHealth;
        MovePhase0Player(Phase0Origin() + Vector3.down);
        var inbox = new List<string>();
        void On(NetSession.ChatLine line) { if (!line.system && line.text.StartsWith("T:")) inbox.Add(line.text); }
        s.ChatReceived += On;
        yield return WaitFor(() => NetCoop.Enemies.Any(h => h != null && h.IsNetProxy && h.name.StartsWith("Malo")), 15, "el client veu la còpia de l'enemic");
        if (failed) yield break;
        EnemyHealth Proxy() => NetCoop.Enemies.FirstOrDefault(h => h != null && h.IsNetProxy && h.name.StartsWith("Malo"));
        void Hit(int damage)
        {
            RunStats.HitBy = "bot";
            Proxy().TakeProjectileHit(damage, Vector2.zero, ProjectileEffect.None);
            RunStats.HitBy = null;
        }
        void Say(string text) => s.SendChat(text);
        while (true)
        {
            while (inbox.Count == 0) yield return null;
            string order = inbox[0]; inbox.RemoveAt(0);
            string what = order.Substring(2);
            if (what == "go") { Say("D:go:ok"); continue; }
            if (what == "end") break;
            if (what.StartsWith("C"))
            {
                // Comprovació extra del Dent de vampir: la cura ha d'arribar al client
                yield return new WaitForSecondsRealtime(.3f);
                Say("D:" + what + ":" + (hp.currentHealth == baseHp - 1 ? "ok" : "vida " + hp.currentHealth + "/" + hp.maxHealth + ", esperava " + (baseHp - 1)));
                continue;
            }
            int index = int.Parse(what);
            var amulet = HitCases171[index];
            float until = Time.realtimeSinceStartup + 8f;
            while (!RunAmulets.Local.Has(amulet) && Time.realtimeSinceStartup < until) yield return null;
            if (!RunAmulets.Local.Has(amulet)) { Say("D:" + index + ":el client no ha rebut l'amulet equipat"); continue; }
            yield return new WaitForSecondsRealtime(.3f);
            string result = "ok";
            int fx0 = NetCoop.AmuletHitFxCount;
            string Check(bool condition, string label) => condition ? null : label;
            switch (amulet)
            {
                case Amulet.Whetstone:
                    Hit(2); Hit(2); Hit(2);
                    yield return new WaitForSecondsRealtime(.6f);
                    result = Check(NetCoop.AmuletHitFxCount == fx0 + 1, "el client ha vist " + (NetCoop.AmuletHitFxCount - fx0) + " números de mal real, esperava 1") ?? "ok";
                    break;
                case Amulet.ForbiddenBook:
                    Hit(10);
                    yield return new WaitForSecondsRealtime(.6f);
                    result = Check(hp.maxHealth == baseHp - 1, "vida màxima " + hp.maxHealth + ", esperava " + (baseHp - 1)) ??
                        Check(NetCoop.AmuletHitFxCount == fx0 + 1, "no ha vist el número de mal real") ?? "ok";
                    break;
                case Amulet.DragonHeart:
                    hp.currentHealth = 1;
                    yield return new WaitForSecondsRealtime(1.5f); // que l'amfitrió veja la vida baixa
                    Hit(10);
                    yield return new WaitForSecondsRealtime(.6f);
                    hp.currentHealth = hp.maxHealth;
                    result = Check(NetCoop.AmuletHitFxCount == fx0 + 1, "no ha vist el número de mal real") ?? "ok";
                    break;
                case Amulet.PoisonDrop:
                    for (int k = 0; k < 40; k++) { Hit(1); yield return null; }
                    break;
                case Amulet.Horseshoe: result = Check(Mathf.Approximately(RunAmulets.MoveMultiplier, 1.1f), "velocitat x" + RunAmulets.MoveMultiplier) ?? "ok"; break;
                case Amulet.Hourglass: result = Check(Mathf.Approximately(RunAmulets.Cooldown(1f), .88f), "rellotge " + RunAmulets.Cooldown(1f)) ?? "ok"; break;
                case Amulet.Magnet: result = Check(RunAmulets.MagnetRange(2.2f) == 4f, "imant " + RunAmulets.MagnetRange(2.2f)) ?? "ok"; break;
                case Amulet.StoneHeart: result = Check(hp.maxHealth == baseHp + 1, "vida màxima " + hp.maxHealth + ", esperava " + (baseHp + 1)) ?? "ok"; break;
                case Amulet.HawkEye:
                    result = Check(Mathf.Approximately(RunAmulets.RangeMultiplier, 1.2f) && Mathf.Approximately(RunAmulets.ViewMultiplier, 1.15f), "abast/visió") ?? "ok";
                    break;
                case Amulet.ShatteredMirror:
                {
                    var gun = NetCoop.Weapon("Pistola");
                    var bullet = Projectile.Spawn(player.position, Vector2.right, gun, player, 0, 0);
                    int bounces = (int)typeof(Projectile).GetField("wallBouncesLeft", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(bullet);
                    Destroy(bullet.gameObject);
                    result = Check(bounces == gun.wallBounces + 1, "rebots " + bounces + ", esperava " + (gun.wallBounces + 1)) ?? "ok";
                    break;
                }
                case Amulet.VampireTooth: hp.currentHealth = baseHp - 2; break;
                case Amulet.LuckyCoin:
                {
                    int coins = RunAmulets.CoinValue() + RunAmulets.CoinValue() + RunAmulets.CoinValue() + RunAmulets.CoinValue();
                    result = Check(coins == 5, "4 monedes valen " + coins) ?? "ok";
                    break;
                }
                case Amulet.FallenStar: break; // l'estrella cau sola al voltant de l'enemic més fort
                case Amulet.Thorns:
                    hp.TakeDamage(1, Proxy());
                    yield return new WaitForSecondsRealtime(hp.invulnerableTime + .05f);
                    break;
                case Amulet.GlassShield:
                {
                    int life = hp.currentHealth;
                    hp.TakeDamage(1);
                    result = Check(hp.currentHealth == life && RunAmulets.Local.GlassReady - Time.time > 14f, "l'escut no ha parat el colp") ?? "ok";
                    break;
                }
                case Amulet.PhoenixFeather:
                    yield return new WaitForSecondsRealtime(hp.invulnerableTime + .05f);
                    hp.TakeDamage(99);
                    yield return new WaitForSecondsRealtime(.4f);
                    result = Check(RunAmulets.Local.PhoenixUsed && hp.currentHealth == Mathf.CeilToInt(baseHp * .5f) && !RunAmulets.Local.Has(Amulet.PhoenixFeather),
                        "vida " + hp.currentHealth + ", ploma gastada=" + RunAmulets.Local.PhoenixUsed) ?? "ok";
                    break;
            }
            Say("D:" + index + ":" + result);
        }
        s.ChatReceived -= On;
        yield return new WaitForSecondsRealtime(.5f);
    }
}
