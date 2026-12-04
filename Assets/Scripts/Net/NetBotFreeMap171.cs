using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

// Prova del mapa lliure amb amulets (v1.7.1), un sol procés:  -canicaBot freemap170  (amb -botShots <carpeta> fa captures)
public partial class NetBot
{
    IEnumerator FreeMap170()
    {
        const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        RunState.Reset();
        SceneManager.LoadScene(CreativeMode.Scene);
        yield return WaitFor(() => CreativeMode.Instance != null, 15, "mapa lliure i mode creatiu");
        if (failed) yield break;
        yield return new WaitForSeconds(.5f);
        if (!Expect(RunAmulets.Enabled && RunAmulets.FreeMap, "els amulets estan actius al mapa lliure")) yield break;
        var creative = CreativeMode.Instance;
        var hero = GameObject.FindWithTag("Player");
        var hp = hero.GetComponent<PlayerHealth>();
        int baseHp = hp.maxHealth;
        void Toggle(Amulet a) => typeof(CreativeMode).GetMethod("ToggleAmulet", hidden).Invoke(creative, new object[] { a });
        var kit = RunAmulets.Local;
        if (!Expect(kit.Equipped.All(a => a == Amulet.None), "comença sense amulets")) yield break;

        // La pestanya AMULETS del panell Creatiu
        var tabField = typeof(CreativeMode).GetField("tab", hidden);
        tabField.SetValue(creative, System.Enum.Parse(tabField.FieldType, "Amulets"));
        typeof(CreativeMode).GetMethod("Toggle", hidden).Invoke(creative, null); // obri el panell
        typeof(CreativeMode).GetMethod("Fill", hidden).Invoke(creative, null);
        yield return null;
        if (!Expect(GameObject.Find("Amulets") != null, "la hotbar mostra les ranures d'amulets")) yield break;
        yield return Shot("freemap-panell-amulets");

        Toggle(Amulet.Whetstone);
        if (!Expect(kit.Has(Amulet.Whetstone), "el Creatiu posa la Pedra afiladora")) yield break;
        Toggle(Amulet.StoneHeart);
        yield return null;
        if (!Expect(hp.maxHealth == baseHp + 1, "Cor de pedra: un cor més (" + hp.maxHealth + ")")) yield break;
        Toggle(Amulet.Horseshoe);
        Toggle(Amulet.Magnet); // les tres ranures són plenes: canvia l'última
        if (!Expect(kit.Has(Amulet.Magnet) && !kit.Has(Amulet.Horseshoe) && kit.Has(Amulet.Whetstone) && kit.Has(Amulet.StoneHeart), "amb les 3 plenes canvia l'última ranura")) yield break;
        Toggle(Amulet.Magnet);
        if (!Expect(!kit.Has(Amulet.Magnet), "tornar a clicar-lo el lleva")) yield break;
        yield return Shot("freemap-amulets");

        // La Pedra afiladora fa mal de debò al mapa lliure
        var dummy = SpawnPhase0Enemy("Malo", (Vector2)hero.transform.position + Vector2.right * 3).GetComponent<EnemyHealth>();
        dummy.maxHealth = dummy.currentHealth = 500;
        dummy.GetComponent<EnemyPathfindingAI>().enabled = false;
        yield return null;
        int before = dummy.currentHealth;
        for (int i = 0; i < 3; i++) { RunStats.HitBy = "bot"; dummy.TakeProjectileHit(2, Vector2.zero, ProjectileEffect.None); RunStats.HitBy = null; }
        if (!Expect(before - dummy.currentHealth == 7, "Pedra afiladora al mapa lliure: 3 colps de 2 = " + (before - dummy.currentHealth))) yield break;

        // L'Estrella caiguda cau sola
        Toggle(Amulet.Whetstone); Toggle(Amulet.StoneHeart);
        Toggle(Amulet.FallenStar);
        kit.StarReady = Time.time;
        before = dummy.currentHealth;
        yield return new WaitForSeconds(1.2f);
        if (!Expect(before - dummy.currentHealth >= 6, "Estrella caiguda al mapa lliure: " + (before - dummy.currentHealth))) yield break;

        // Un nou mapa lliure comença sense amulets
        SceneManager.LoadScene(CreativeMode.Scene);
        yield return new WaitForSeconds(1f);
        if (!Expect(RunAmulets.Local.Equipped.All(a => a == Amulet.None), "en tornar al mapa lliure no queden amulets")) yield break;
        Pass();
    }
}

// Mapa lliure en línia (-botFreeAmulets171, amfitrió amb -botMode free i un client): el client demana un amulet al Creatiu de l'amfitrió
public partial class NetBot
{
    IEnumerator HostFreeAmulets171()
    {
        var s = NetSession.Instance;
        var peer = s.Players.Values.First(p => !p.isHost);
        yield return WaitFor(() => CreativeMode.Instance != null, 10, "Creatiu de l'amfitrió");
        if (failed) yield break;
        NetCoop.ToggleCreative(peer.id);
        var hero = GameObject.FindWithTag("Player");
        var dummy = SpawnPhase0Enemy("Malo", (Vector2)hero.transform.position + Vector2.right * 2).GetComponent<EnemyHealth>();
        dummy.maxHealth = dummy.currentHealth = 500;
        dummy.GetComponent<EnemyPathfindingAI>().enabled = false;
        string answer = null;
        void On(NetSession.ChatLine line) { if (!line.system && line.text.StartsWith("D:")) answer = line.text; }
        s.ChatReceived += On;
        yield return new WaitForSecondsRealtime(1.5f);
        int before = dummy.currentHealth;
        s.SendChat("T:go");
        yield return WaitFor(() => answer != null, 30, "el client demana l'amulet i colpeja");
        s.ChatReceived -= On;
        if (failed) yield break;
        yield return new WaitForSecondsRealtime(.8f);
        if (!answer.EndsWith(":ok")) { Fail("al client: " + answer); yield break; }
        if (!Expect(RunAmulets.Get(peer.id).Has(Amulet.Whetstone), "l'amfitrió ha posat la Pedra afiladora al client")) yield break;
        if (!Expect(before - dummy.currentHealth == 7, "el client colpeja al mapa lliure amb la Pedra afiladora: " + (before - dummy.currentHealth))) yield break;
        if (!Expect(!RunAmulets.Local.Has(Amulet.Whetstone), "l'amfitrió no té l'amulet del client")) yield break;
    }

    IEnumerator JoinFreeAmulets171()
    {
        var s = NetSession.Instance;
        string order = null;
        void On(NetSession.ChatLine line) { if (!line.system && line.text.StartsWith("T:")) order = line.text; }
        s.ChatReceived += On;
        yield return WaitFor(() => NetCoop.CanUseCreative(s.LocalId) && CreativeMode.Instance != null, 15, "el client rep el permís del Creatiu");
        yield return WaitFor(() => NetCoop.Enemies.Any(h => h != null && h.IsNetProxy && h.name.StartsWith("Malo")), 15, "el client veu la còpia de l'enemic");
        yield return WaitFor(() => order != null, 15, "ordre de l'amfitrió");
        s.ChatReceived -= On;
        if (failed) yield break;
        typeof(CreativeMode).GetMethod("ToggleAmulet", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(CreativeMode.Instance, new object[] { Amulet.Whetstone });
        float until = Time.realtimeSinceStartup + 8f;
        while (!RunAmulets.Local.Has(Amulet.Whetstone) && Time.realtimeSinceStartup < until) yield return null;
        if (!RunAmulets.Local.Has(Amulet.Whetstone)) { s.SendChat("D:el client no ha rebut l'amulet"); yield break; }
        yield return new WaitForSecondsRealtime(.4f);
        var proxy = NetCoop.Enemies.First(h => h != null && h.IsNetProxy && h.name.StartsWith("Malo"));
        int fx0 = NetCoop.AmuletHitFxCount;
        for (int i = 0; i < 3; i++) { RunStats.HitBy = "bot"; proxy.TakeProjectileHit(2, Vector2.zero, ProjectileEffect.None); RunStats.HitBy = null; }
        yield return new WaitForSecondsRealtime(.6f);
        s.SendChat("D:" + (NetCoop.AmuletHitFxCount == fx0 + 1 ? "ok" : "el client no ha vist el número de mal real") );
        yield return new WaitForSecondsRealtime(.5f);
    }
}
