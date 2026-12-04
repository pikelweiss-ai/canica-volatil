using System.Collections.Generic;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

// Canvis de masmorra del 29/11: cures de PvP fora, clau dins d'un cofre, emboscades que tanquen,
// amulets que es tiren, mida dels dibuixos grans i ombres fora del buit. -canicaBot masmorra170
public partial class NetBot
{
    IEnumerator LoadDungeon170(int seed, int floor)
    {
        RunState.Reset(); RunState.Active = true; RunState.Seed = seed; RunState.Floor = floor;
        var old = DungeonGenerator.Instance;
        SceneManager.LoadScene("Dungeon");
        yield return WaitUntil170(() => DungeonGenerator.Instance != null && DungeonGenerator.Instance != old, 20, "carrega el pis " + floor);
        yield return null; yield return null;
    }

    IEnumerator WaitUntil170(System.Func<bool> cond, float seconds, string what)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (!cond())
        {
            if (Time.realtimeSinceStartup > until) { Fail("esperant: " + what); yield break; }
            yield return null;
        }
    }

    static int VoidShadows(DungeonGenerator gen, out int total)
    {
        total = 0;
        int outside = 0;
        var shade = FindFirstObjectByType<BlockShadow>();
        if (shade == null || shade.shadowTilemap == null) return 0;
        foreach (var cell in shade.shadowTilemap.cellBounds.allPositionsWithin)
        {
            if (!shade.shadowTilemap.HasTile(cell)) continue;
            total++;
            if (!gen.ground.HasTile(cell) && !(gen.liquid != null && gen.liquid.HasTile(cell))) outside++;
        }
        return outside;
    }

    static Chest[] ChestsIn(DungeonGenerator gen, DungeonGenerator.Room room) =>
        FindObjectsByType<Chest>(FindObjectsSortMode.None)
            .Where(c => room.rect.Contains((Vector2Int)gen.ground.WorldToCell(c.transform.position))).ToArray();

    IEnumerator Masmorra170()
    {
        // ---------- 1. Moltes masmorres generades: clau, emboscades, botigues i ombres ----------
        int keys = 0, ambushes = 0, shopHeals = 0, shadows = 0, ambushSeed = 0, ambushFloor = 0;
        var bossOrder = new Dictionary<int, List<string>>(); // v1.7.1: els bosses d'una mateixa partida no es repetixen
        for (int seed = 1; seed <= 6 && !failed; seed++)
            for (int floor = 1; floor <= 6 && !failed; floor++)
            {
                yield return LoadDungeon170(seed * 31, floor);
                if (failed) yield break;
                var g = DungeonGenerator.Instance;
                string where = " (llavor " + seed * 31 + ", pis " + floor + ")";
                if (!bossOrder.TryGetValue(seed, out var seen)) bossOrder[seed] = seen = new List<string>();
                seen.Add(g.SelectedBoss != null ? g.SelectedBoss.name : "cap");
                if (g.BossKeyLocked)
                {
                    if (!g.BossKeyInChest || g.BossKeyChest == null) { Fail("la clau no està dins d'un cofre" + where); yield break; }
                    var chestCell = (Vector2Int)g.ground.WorldToCell(g.BossKeyChest.transform.position);
                    var landing = (Vector2Int)g.ground.WorldToCell(g.BossKeyPosition);
                    var room = g.Rooms.FirstOrDefault(r => r.rect.Contains(chestCell));
                    if (room == null || room.type == DungeonGenerator.RoomType.Boss || room.type == DungeonGenerator.RoomType.Secreta ||
                        room.type == DungeonGenerator.RoomType.Start) { Fail("el cofre de la clau està en una sala que no toca" + where); yield break; }
                    if (landing == chestCell || !room.rect.Contains(landing) || !TileNav.CircleFree(g.BossKeyPosition, .2f))
                    {
                        var at3 = (Vector3Int)landing;
                        Fail("la clau cauria on no es pot arreplegar" + where + " cofre " + chestCell + " clau " + landing + " sala " + (room.rect.Contains(landing) ? "ok" : "fora") +
                            " lliure " + TileNav.CircleFree(g.BossKeyPosition, .2f) + " bloquejada " + TileNav.IsBlocked(at3) + " terra " + g.ground.HasTile(at3) +
                            " paret " + (g.walls.GetTile(at3) != null ? g.walls.GetTile(at3).name : "cap") + " liquid " + (g.liquid != null && g.liquid.HasTile(at3)) + " porta " + g.doors.HasTile(at3) +
                            " objectes " + string.Join(", ", Physics2D.OverlapPointAll((Vector2)g.BossKeyPosition).Select(c => c.name)));
                        yield break;
                    }
                    keys++;
                }
                foreach (var r in g.Rooms.Where(r => r.type == DungeonGenerator.RoomType.Emboscada))
                {
                    int count = ChestsIn(g, r).Length;
                    if (count != 1) { Fail("l'emboscada té " + count + " cofres" + where); yield break; }
                    if (ambushes++ == 0) { ambushSeed = seed * 31; ambushFloor = floor; }
                }
                foreach (var shop in FindObjectsByType<Shop>(FindObjectsSortMode.None))
                {
                    foreach (var slot in shop.slots)
                    {
                        if (slot.heal == null) continue;
                        shopHeals++;
                        if (slot.heal.PvpOnly) { Fail("la botiga de masmorra ven " + slot.heal.itemName + where); yield break; }
                    }
                }
                int outside = VoidShadows(g, out int shaded);
                shadows += shaded;
                if (outside > 0) { Fail(outside + " ombres al buit" + where); yield break; }
            }
        if (keys == 0 || ambushes == 0 || shopHeals == 0) { Fail("mostra massa curta: " + keys + " claus, " + ambushes + " emboscades, " + shopHeals + " cures de botiga"); yield break; }
        Ok("36 pisos: " + keys + " claus dins de cofre, " + ambushes + " emboscades amb un cofre, " + shopHeals + " cures de botiga sense Matcha ni Lean, " + shadows + " ombres i cap al buit");
        foreach (var entry in bossOrder)
            if (entry.Value.Distinct().Count() != entry.Value.Count) { Fail("bosses repetits als pisos 1-6 amb la llavor " + entry.Key * 31 + ": " + string.Join(", ", entry.Value)); yield break; }
        Ok("bosses sense repetir als pisos 1-6 (" + string.Join(" | ", bossOrder.Values.Take(3).Select(v => string.Join(",", v))) + ")");

        // ---------- 2. Cures a l'atzar ----------
        foreach (ChestRarity rarity in System.Enum.GetValues(typeof(ChestRarity)))
            for (int i = 0; i < 4000; i++)
            {
                var heal = HealItem.Random(rarity);
                if (heal == null || heal.PvpOnly) { Fail("a la masmorra ix " + (heal == null ? "res" : heal.itemName) + " amb " + rarity); yield break; }
            }
        Ok("20000 cures a l'atzar sense Matcha ni Lean");

        // ---------- 3. La clau: tancada al cofre, bota, flota i obri la porta ----------
        yield return LoadDungeon170(152, 1);
        if (failed) yield break;
        var gen = DungeonGenerator.Instance;
        var hp = gen.player.GetComponent<PlayerHealth>();
        var keyRoom = KeyChestRoom(gen);
        var keyChest = gen.BossKeyChest;
        if (keyRoom.type != DungeonGenerator.RoomType.Treasure && !keyRoom.cleared && keyChest.CanOpenNow)
        { Fail("el cofre de la clau s'obri sense netejar la sala"); yield break; }
        keyRoom.cleared = true;
        MovePhase0Player(gen.BossKeyPosition);
        yield return new WaitForSeconds(.6f);
        if (!gen.BossKeyInChest) { Fail("la clau s'agafa sense obrir el cofre"); yield break; }
        Ok("sense obrir el cofre no hi ha clau");
        // Apartem el jugador perquè no l'arreplegue en caure
        Vector3 start = gen.ground.GetCellCenterWorld((Vector3Int)gen.Rooms[0].Center);
        MovePhase0Player(start);
        yield return null;
        keyChest.OpenAsAuthority(keyChest.transform.position + Vector3.right);
        yield return WaitUntil170(() => !gen.BossKeyInChest, 3, "la clau ix del cofre");
        if (failed) yield break;
        var floating = FindFirstObjectByType<BossKeyFloat>();
        if (floating == null || !floating.Popping) { Fail("la clau no bota fora del cofre"); yield break; }
        yield return new WaitForSeconds(1f);
        float low = 99f, high = -99f;
        for (float end = Time.time + 2.4f; Time.time < end;)
        {
            low = Mathf.Min(low, floating.VisualHeight); high = Mathf.Max(high, floating.VisualHeight);
            yield return null;
        }
        if (high - low < .08f || Vector2.Distance(floating.transform.position, gen.BossKeyPosition) > .01f)
        { Fail("la clau no flota on toca: " + low + " a " + high); yield break; }
        Ok("la clau bota del cofre i flota (de " + low.ToString("0.00") + " a " + high.ToString("0.00") + ")");
        if (shots != null)
        {   // la foto es fa des de prop (sense arribar a arreplegar-la)
            // El lloc ha d'estar lliure: dins d'una paret, la física espentaria el jugador damunt de la clau
            var spot = gen.BossKeyPosition + new Vector3(0f, -1.6f);
            foreach (var toward in new[] { Vector3.down, Vector3.right, Vector3.left, Vector3.up })
            {
                var candidate = gen.BossKeyPosition + toward * 1.6f;
                bool free = true;
                foreach (var hit in Physics2D.OverlapCircleAll(candidate, .6f))
                    if (!hit.isTrigger && !hit.CompareTag("Player")) free = false;
                if (free) { spot = candidate; break; }
            }
            MovePhase0Player(spot);
            yield return new WaitForSeconds(.8f);
            if (gen.BossKeyOwner >= 0) { Fail("la clau s'arreplega abans de tocar-la"); yield break; }
            yield return Shot("masmorra-clau-flotant");
        }
        MovePhase0Player(gen.BossKeyPosition);
        yield return WaitUntil170(() => gen.BossKeyOwner >= 0, 4, "la clau s'arreplega");
        if (failed) yield break;
        MovePhase0Player(LockAddress(gen));
        yield return WaitUntil170(() => !gen.BossKeyLocked, 5, "la clau obri la porta del boss");
        if (failed) yield break;
        Ok("la clau del cofre obri la porta del boss");

        // ---------- 4. Emboscada: només amb entrar-hi ----------
        yield return LoadDungeon170(ambushSeed, ambushFloor);
        if (failed) yield break;
        gen = DungeonGenerator.Instance;
        hp = gen.player.GetComponent<PlayerHealth>();
        var ambush = gen.Rooms.First(r => r.type == DungeonGenerator.RoomType.Emboscada);
        var bait = ChestsIn(gen, ambush)[0];
        if (ambush.active || bait.CanOpenNow) { Fail("l'emboscada ha d'esperar quieta i amb el cofre bloquejat"); yield break; }
        // Una casella cap endins des d'una porta: com qui només passa per allí
        var door = ambush.doorCells[1];
        int side = DungeonGenerator.DoorSide(ambush, door);
        Vector3Int inwards = side == 0 ? Vector3Int.right : side == 1 ? Vector3Int.left : side == 2 ? Vector3Int.up : Vector3Int.down;
        MovePhase0Player(gen.ground.GetCellCenterWorld(door + inwards * 2));
        yield return WaitUntil170(() => ambush.active, 3, "l'emboscada arranca en passar");
        if (failed) yield break;
        if (!ambush.ambushTriggered || ambush.doorCells.Any(c => !gen.doors.HasTile(c))) { Fail("l'emboscada no tanca les portes"); yield break; }
        if (bait.CanOpenNow || bait.IsOpen) { Fail("el cofre de l'emboscada s'obri en combat"); yield break; }
        Ok("en entrar a l'emboscada es tanquen totes les portes sense tocar el cofre");
        yield return new WaitForSeconds(.5f);
        yield return Shot("masmorra-emboscada");
        for (float end = Time.time + 25f; !ambush.cleared && Time.time < end;)
        {
            hp.currentHealth = hp.maxHealth;
            foreach (var e in ambush.alive.ToArray()) if (e != null && e.enabled && !e.IsDead) e.TakeDamage(99999);
            yield return new WaitForSeconds(.1f);
        }
        if (!ambush.cleared || ambush.doorCells.Any(c => gen.doors.HasTile(c))) { Fail("l'emboscada no s'acaba o no obri les portes"); yield break; }
        if (!bait.CanOpenNow || ChestsIn(gen, ambush).Length != 1) { Fail("en acabar ha de quedar un cofre i es pot obrir"); yield break; }
        Ok("emboscada acabada: portes obertes i un sol cofre, ja obrible (" + bait.rarity + ")");

        // ---------- 5. Amulets a terra ----------
        yield return LoadDungeon170(153, 1);
        if (failed) yield break;
        gen = DungeonGenerator.Instance;
        hp = gen.player.GetComponent<PlayerHealth>();
        Vector3 home = gen.ground.GetCellCenterWorld((Vector3Int)gen.Rooms[0].Center) + new Vector3(-2f, 0f);
        MovePhase0Player(home);
        yield return null;
        var kit = RunAmulets.Local;
        int baseHp = hp.maxHealth;
        AmuletPickup Lying() => FindFirstObjectByType<AmuletPickup>();

        foreach (var amulet in new[] { Amulet.StoneHeart, Amulet.ForbiddenBook })
        {
            int bonus = amulet == Amulet.StoneHeart ? 1 : -1;
            MovePhase0Player(home);
            RunAmulets.Buy(0, amulet);
            if (!kit.Has(amulet) || hp.maxHealth != baseHp + bonus) { Fail("no s'equipa " + amulet); yield break; }
            hp.currentHealth = 2;
            for (int round = 0; round < 3; round++)
            {
                MovePhase0Player(home);
                yield return new WaitForSeconds(.2f);
                RunAmulets.Request(RunAmulets.Action.Discard, System.Array.IndexOf(kit.Equipped, amulet));
                yield return null;
                var lying = Lying();
                if (kit.Has(amulet) || lying == null || lying.amulet != amulet) { Fail(amulet + " no cau a terra"); yield break; }
                yield return new WaitForSeconds(1f);
                if (kit.Has(amulet) || lying == null) { Fail(amulet + " es torna a agafar a soles"); yield break; }
                if (round == 0 && amulet == Amulet.StoneHeart) yield return Shot("masmorra-amulet-terra");
                MovePhase0Player(lying.transform.position);
                yield return WaitUntil170(() => kit.Has(amulet), 3, "s'arreplega " + amulet);
                if (failed) yield break;
                if (hp.currentHealth > 2 || hp.maxHealth != baseHp + bonus)
                { Fail("tirar i arreplegar " + amulet + " cura: vida " + hp.currentHealth + "/" + hp.maxHealth); yield break; }
            }
            RunAmulets.Request(RunAmulets.Action.Discard, System.Array.IndexOf(kit.Equipped, amulet));
            yield return null;
            if (hp.maxHealth != baseHp || hp.currentHealth > 2) { Fail("en tirar " + amulet + " la vida queda a " + hp.currentHealth + "/" + hp.maxHealth); yield break; }
            Destroy(Lying().gameObject);
            yield return null;
            Ok(amulet + ": es tira i s'arreplega tres vegades sense guanyar vida");
        }

        // Amb les tres ranures plenes es queda a terra
        MovePhase0Player(home);
        RunAmulets.Buy(0, Amulet.Horseshoe);
        yield return null;
        RunAmulets.Request(RunAmulets.Action.Discard, 0);
        yield return new WaitForSeconds(1f);
        RunAmulets.Buy(0, Amulet.Whetstone); RunAmulets.Buy(0, Amulet.Hourglass); RunAmulets.Buy(0, Amulet.Magnet);
        var waiting = Lying();
        MovePhase0Player(waiting.transform.position);
        yield return new WaitForSeconds(.8f);
        if (waiting == null || kit.Has(Amulet.Horseshoe)) { Fail("s'ha agafat un quart amulet"); yield break; }
        Ok("amb les tres ranures plenes l'amulet es queda a terra");

        // Es conserva en canviar de planta i tornar
        MovePhase0Player(home);
        var load = typeof(DungeonGenerator).GetMethod("LoadFloor", BindingFlags.Instance | BindingFlags.NonPublic);
        var before = gen;
        load.Invoke(gen, new object[] { 2 });
        yield return WaitUntil170(() => DungeonGenerator.Instance != null && DungeonGenerator.Instance != before, 20, "puja al pis 2");
        if (failed) yield break;
        yield return new WaitForSeconds(.5f);
        if (Lying() != null) { Fail("l'amulet del pis 1 apareix al pis 2"); yield break; }
        before = DungeonGenerator.Instance;
        load.Invoke(before, new object[] { 1 });
        yield return WaitUntil170(() => DungeonGenerator.Instance != null && DungeonGenerator.Instance != before, 20, "torna al pis 1");
        if (failed) yield break;
        yield return new WaitForSeconds(1f);
        if (Lying() == null || Lying().amulet != Amulet.Horseshoe) { Fail("l'amulet tirat s'ha perdut en canviar de planta"); yield break; }
        Ok("l'amulet tirat continua a terra en tornar a la planta");
        Destroy(Lying().gameObject);
        yield return null;

        // Una Ploma de fènix gastada es trenca
        gen = DungeonGenerator.Instance;
        MovePhase0Player(home);
        yield return null;
        kit = RunAmulets.Local;
        RunAmulets.Request(RunAmulets.Action.Discard, 0);
        yield return null;
        if (Lying() != null) Destroy(Lying().gameObject);
        yield return null;
        RunAmulets.Buy(0, Amulet.PhoenixFeather);
        kit.PhoenixUsed = true;
        RunAmulets.Request(RunAmulets.Action.Discard, System.Array.IndexOf(kit.Equipped, Amulet.PhoenixFeather));
        yield return null;
        if (kit.Has(Amulet.PhoenixFeather) || Lying() != null) { Fail("la ploma gastada no s'ha trencat"); yield break; }
        Ok("la Ploma de fènix gastada es trenca en tirar-la");

        // ---------- 6. Mida dels dibuixos a terra ----------
        float Height(string name)
        {
            var item = HealItem.All.First(h => h.name == name);
            var pickup = HealPickup.Spawn(item, home + Vector3.up * 2f, home + Vector3.up * 2f);
            var size = pickup.transform.Find("Sprite").GetComponent<SpriteRenderer>().bounds.size;
            Destroy(pickup.gameObject);
            return Mathf.Max(size.x, size.y);
        }
        float apple = Height("Poma"), lean = Height("Lean"), matcha = Height("BatutVerd");
        if (lean > apple * 1.02f || matcha > apple * 1.02f) { Fail("mides: poma " + apple + ", Lean " + lean + ", Matcha " + matcha); yield break; }
        foreach (var name in new[] { "Escut", "Mal", "Velocitat" })
        {
            var sprite = Resources.Load<Sprite>("Pixel/PvpItems/" + name);
            float tall = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y) * ItemGraphics.WorldScale(sprite, .75f);
            if (tall > apple) { Fail("el potenciador " + name + " fa " + tall + " i la poma " + apple); yield break; }
        }
        Ok("mides a terra: poma " + apple.ToString("0.00") + ", Lean " + lean.ToString("0.00") + ", Matcha " + matcha.ToString("0.00") + " i potenciadors de 0,75 o menys");

        // ---------- 7. Vareta màgica teledirigida ----------
        yield return LoadDungeon170(153, 1);
        if (failed) yield break;
        gen = DungeonGenerator.Instance;
        Vector3 aim = Phase0Origin() + new Vector3(-3.5f, -1f);
        MovePhase0Player(aim);
        var wandData = Resources.Load<NetContentCatalog>("NetContent").weapons.First(w => w != null && w.name == "Vareta");
        var dummy = SpawnPhase0Enemy("Malo", aim + new Vector3(4.5f, 1.6f)).GetComponent<EnemyHealth>();
        dummy.maxHealth = dummy.currentHealth = 250;
        dummy.GetComponent<EnemyPathfindingAI>().enabled = false;
        dummy.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
        yield return new WaitForSeconds(.4f);
        RunStats.HitBy = null;
        var orb = Projectile.Spawn(aim + Vector3.right * .6f, Vector2.right, wandData, gen.player, 0, 0);
        float bent = 0f;
        for (float end = Time.time + 1.5f; Time.time < end && dummy.currentHealth == 250;)
        {
            if (orb != null) bent = Mathf.Max(bent, orb.transform.position.y - aim.y);
            yield return null;
        }
        if (dummy.currentHealth >= 250 || bent < .4f) { Fail("la vareta no persegueix: s'ha desviat " + bent + " i l'enemic té " + dummy.currentHealth); yield break; }
        Ok("la vareta tirada recta es desvia " + bent.ToString("0.0") + " caselles i encerta l'enemic");

        // ---------- 8. Capvespre de matinada ----------
        int night = -1;
        for (int i = 0; i < CosmeticStore.Count(CosmeticKind.Skins); i++)
            if (CosmeticStore.Name(CosmeticKind.Skins, i) == NightSkinReward.Skin) night = i;
        if (night < 0) { Fail("no hi ha la skin Capvespre"); yield break; }
        var key = (string)typeof(CosmeticStore).GetMethod("OwnershipKey", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { CosmeticKind.Skins, night });
        bool had = PlayerPrefs.HasKey(key);
        int previous = PlayerPrefs.GetInt(key);
        PlayerPrefs.DeleteKey(key);
        System.DateTime At(int h, int m, int s = 0) => new System.DateTime(2026, 11, 29, h, m, s);
        string problem = null;
        if (CosmeticStore.Owned(CosmeticKind.Skins, night)) problem = "ja la tens sense haver-la guanyada (potser la portes equipada d'abans)";
        else if (NightSkinReward.TryAward(At(6, 0), "Dungeon")) problem = "es guanya a les 6:00";
        else if (NightSkinReward.TryAward(At(23, 59, 59), "Dungeon")) problem = "es guanya a les 23:59";
        else if (NightSkinReward.TryAward(At(2, 0), "MainMenu")) problem = "es guanya al menú";
        else if (CosmeticStore.Buy(CosmeticKind.Skins, night)) problem = "es pot comprar";
        else if (!NightSkinReward.TryAward(At(0, 0), "Dungeon")) problem = "no es guanya a les 0:00 en partida";
        else if (!CosmeticStore.Owned(CosmeticKind.Skins, night)) problem = "guanyada però no la tens";
        else if (NightSkinReward.TryAward(At(5, 59, 59), "GameScene")) problem = "es guanya dos vegades";
        // Es deixen les preferències com estaven
        if (had) PlayerPrefs.SetInt(key, previous); else PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
        if (problem != null) { Fail("Capvespre: " + problem); yield break; }
        Ok("Capvespre: només de 0:00 a 5:59 i en partida, no es compra i es guanya una vegada");
        yield return SemeInxo170();
        if (failed) yield break;
        Pass();
    }
}
