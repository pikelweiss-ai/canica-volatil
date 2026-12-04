using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

// Proves dels mapes, els bots, el nexe amb escopeta i el Rebotador.
//   -canicaBot bots170 -botMode royale|nexus|flag -botExpect <número de mapa>
public partial class NetBot
{
    static void ShootNow(PlayerAttack attack, WeaponData weapon, Vector2 direction)
    {
        const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(PlayerAttack).GetField("aimDirection", hidden).SetValue(attack, direction.normalized);
        typeof(PlayerAttack).GetMethod("Shoot", hidden).Invoke(attack, new object[] { weapon });
    }

    IEnumerator MapOverview(string label)
    {
        if (shots == null) yield break;
        var camera = Camera.main; var follow = camera.GetComponent<CameraFollow>();
        float size = camera.orthographicSize; Vector3 position = camera.transform.position;
        if (follow != null) follow.enabled = false;
        var map = PvpArena.Size;
        Vector2 middle = ((Vector2)PvpMatch.World(Vector2Int.zero) + PvpMatch.World(map - Vector2Int.one)) * .5f;
        camera.transform.position = new Vector3(middle.x, middle.y, position.z);
        camera.orthographicSize = Mathf.Max(map.y * .52f, map.x * .52f / (16f / 9f));
        yield return null;
        yield return Shot(label);
        camera.orthographicSize = size; camera.transform.position = position;
        if (follow != null) follow.enabled = true;
    }

    static float DistanceToPath(Vector2 point, Vector3[] path)
    {
        float best = float.MaxValue;
        for (int i = 0; i + 1 < path.Length; i++)
        {
            Vector2 from = path[i], along = (Vector2)path[i + 1] - from;
            float k = along.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(point - from, along) / along.sqrMagnitude) : 0f;
            best = Mathf.Min(best, Vector2.Distance(point, from + along * k));
        }
        return best;
    }

    static void ClearShots() { foreach (var old in FindObjectsByType<Projectile>(FindObjectsSortMode.None)) DestroyImmediate(old.gameObject); }
    static Projectile MyShot() => FindObjectsByType<Projectile>(FindObjectsSortMode.None).FirstOrDefault(p => !p.cosmetic);

    IEnumerator ShotsAndAim(PvpMatch match, PlayerHealth hero)
    {
        const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        var attack = hero.GetComponent<PlayerAttack>(); var body = hero.GetComponent<Rigidbody2D>();
        var rico = NetCoop.Weapon("DiscCometa"); var pistol = NetCoop.Weapon("Pistola");
        Vector2 open = PvpMatch.World(PvpArena.SpawnCell(match.Mode, match.Local.team, 0));
        void Stand() { hero.transform.position = open; body.position = open; match.Local.health = PvpMatch.MaxHealth; }

        // Foc seguit: una bola per tir i els colors van canviant
        var colors = new System.Collections.Generic.HashSet<Color>(); int most = 0;
        for (int i = 0; i < 5; i++)
        {
            Stand(); ClearShots();
            ShootNow(attack, rico, Vector2.up);
            var mine = FindObjectsByType<Projectile>(FindObjectsSortMode.None).Where(p => !p.cosmetic && p.name.Contains("Rebotador")).ToList();
            most = Mathf.Max(most, mine.Count);
            if (mine.Count > 0) colors.Add(mine[0].BallColor);
            yield return new WaitForSeconds(.05f);
        }
        if (!Expect(rico.rarity == ChestRarity.Epic && Mathf.Abs(rico.cooldown - .28f) < .001f && rico.wallBounces == 4 && most == 1 && colors.Count >= 4,
            "Rebotador: èpic, foc seguit (" + most + " bola per tir, cada " + rico.cooldown.ToString("0.00") + " s) i " + colors.Count + " colors")) yield break;

        // La bala fa el mateix camí que dibuixa l'apuntat (rebots inclosos)
        var drawPath = typeof(PlayerAttack).GetMethod("DrawBouncePath", hidden);
        var aimField = typeof(PlayerAttack).GetField("aimDirection", hidden);
        var pathField = typeof(PlayerAttack).GetField("aimBounce", hidden);
        float worst = 0f; int samples = 0, bounced = 0;
        foreach (float angle in new[] { 20f, 75f, 130f, 200f, 255f, 320f })
        {
            Stand(); ClearShots();
            yield return new WaitForFixedUpdate();
            Stand();
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            aimField.SetValue(attack, dir);
            drawPath.Invoke(attack, new object[] { rico, (Vector2)hero.transform.position, Color.white, .14f });
            var line = (LineRenderer)pathField.GetValue(attack);
            var path = new Vector3[line.positionCount]; line.GetPositions(path);
            if (path.Length > 3) bounced++;
            ShootNow(attack, rico, dir);
            var ball = MyShot();
            var trace = new System.Collections.Generic.List<Vector2>(); float here = 0f;
            for (float end = Time.time + 1.5f; ball != null && Time.time < end;)
            {
                float off = DistanceToPath(ball.transform.position, path);
                trace.Add(ball.transform.position);
                worst = Mathf.Max(worst, off); here = Mathf.Max(here, off); samples++;
                yield return new WaitForFixedUpdate();
            }
            if (here > .1f) Log("OK: dades apuntat " + angle + "° · s'aparta " + here.ToString("0.000") + " · línia " + string.Join(" ", path.Select(v => "(" + v.x.ToString("0.00") + "," + v.y.ToString("0.00") + ")")) +
                " · bola " + string.Join(" ", trace.Select(v => "(" + v.x.ToString("0.00") + "," + v.y.ToString("0.00") + (DistanceToPath(v, path) > .05f ? "!" : "") + ")")));
        }
        if (!Expect(samples > 30 && worst < .12f, "la bala seguix la línia d'apuntat amb rebots: com a molt s'aparta " + worst.ToString("0.000") + " (" + bounced + " de 6 amb rebots)")) yield break;

        // Un tir recte passa per damunt de la línia (abans anava 0,08 per davall)
        float aside = 0f; int seen = 0;
        foreach (float angle in new[] { 0f, 55f, 145f, 300f })
        {
            Stand(); ClearShots();
            yield return new WaitForFixedUpdate();
            Stand();
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            Vector2 centre = hero.transform.position;
            var path = new Vector3[] { centre, centre + dir * (pistol.range * 1.6f) };
            ShootNow(attack, pistol, dir);
            var ball = MyShot();
            for (float end = Time.time + 1f; ball != null && Time.time < end;)
            {
                aside = Mathf.Max(aside, DistanceToPath(ball.transform.position, path)); seen++;
                yield return new WaitForFixedUpdate();
            }
        }
        float spread = pistol.range * Mathf.Sin(pistol.spreadAngle * Mathf.Deg2Rad);
        if (!Expect(seen > 4 && aside <= spread + .025f, "els tirs rectes van sobre la línia d'apuntat (s'aparten " + aside.ToString("0.000") + ")")) yield break;

        // Fregant una paret en paral·lel, la bola no es perd
        Stand(); ClearShots();
        var wall = new GameObject("Paret de prova fregant");
        wall.AddComponent<BoxCollider2D>().size = new Vector2(1.4f, .2f);
        wall.transform.position = open + new Vector2(.2f, -.2f); // la vora de dalt queda a 0,1 de la bola (radi 0,15)
        Physics2D.SyncTransforms();
        var graze = Projectile.Spawn(open, Vector2.right, rico, hero.transform, 0, 0, open + Vector2.right * rico.range);
        yield return new WaitForSeconds(.12f);
        bool kept = graze != null && graze.transform.position.x > open.x + .9f && Mathf.Abs(graze.transform.position.y - open.y) < .05f;
        Destroy(wall); ClearShots();
        if (!Expect(kept, "disparar fregant una paret: la bola continua recta")) yield break;
    }

    IEnumerator Bots170()
    {
        var roomMode = Mode170(mode);
        yield return HostRoom170(roomMode);
        if (failed) yield break;
        var s = NetSession.Instance;
        int wantedBots = roomMode == RoomMode.BattleRoyale ? 5 : 3;
        s.OpenTeamSelect();
        for (int i = 0; i < wantedBots; i++) s.AddBot(roomMode == RoomMode.BattleRoyale ? 0 : s.SmallerTeam());
        for (int i = 0; i < expect; i++) s.CycleMap(1);
        yield return new WaitForSecondsRealtime(1f);
        if (!Expect(s.BotCount == wantedBots && TeamSelectUI.Visible, "tria d'equips amb " + wantedBots + " bots · mapa " + PvpArena.MapName(roomMode, s.PvpMapChoice))) yield break;
        if (roomMode != RoomMode.BattleRoyale)
        {
            int blue = s.Players.Values.Count(p => p.team == 0), red = s.Players.Values.Count(p => p.team == 1);
            if (!Expect(blue == 2 && red == 2, "equips equilibrats: " + blue + " contra " + red)) yield break;
        }
        yield return Shot("equips-" + mode + expect);
        s.CloseTeamSelect(); s.StartCountdown();
        yield return WaitFor(() => PvpMatch.Instance != null, 40, "carrega la partida");
        if (failed) yield break;
        var countdownMatch = PvpMatch.Instance;
        if (role == "fix170")
        {
            var chest = FindObjectsByType<Chest>(FindObjectsSortMode.None).First();
            var bot = s.Players.Values.First(p => p.bot);
            using var payload = new System.IO.MemoryStream();
            using (var writer = new System.IO.BinaryWriter(payload, System.Text.Encoding.UTF8, leaveOpen: true))
            {
                writer.Write(NetSession.SceneToken());
                writer.Write(NetCoop.ChestKey(chest));
            }
            payload.Position = 0;
            using var reader = new System.IO.BinaryReader(payload);
            NetCoop.OnHost(bot, Msg.ChestReq, reader);
            chest.OpenAsAuthority(chest.transform.position, s.LocalId);
            if (!Expect(PvpMatch.Frozen && !chest.CanOpenNow && NetCoop.InterceptChestOpen(chest) &&
                        !NetCoop.OpenChestForBot(chest, chest.transform.position, bot.id, w => w) &&
                        !chest.IsOpen && !NetCoop.IsChestOpenedForAll(NetCoop.ChestKey(chest)),
                "cofre bloquejat durant el compte arrere per al jugador, el client i el bot")) yield break;
        }
        bool sawSpawnedBots = false;
        while (countdownMatch.State == PvpMatch.Phase.Countdown)
        {
            foreach (var bot in s.Players.Values.Where(p => p.bot))
            {
                if (!countdownMatch.TryPosition(bot.id, out var position)) continue;
                sawSpawnedBots = true;
                if ((position - countdownMatch.SpawnPosition(countdownMatch.Fighters[bot.id])).sqrMagnitude >= .001f)
                { Fail("el bot s'ha mogut del punt d'eixida abans de començar"); yield break; }
            }
            if (countdownMatch.Bots.ShotsFired > 0) { Fail("un bot ha disparat abans de començar"); yield break; }
            yield return new WaitForSecondsRealtime(.2f);
        }
        if (!Expect(sawSpawnedBots, "bots quiets al punt d'eixida durant el compte arrere")) yield break;
        yield return WaitFor(() => PvpMatch.Instance != null && PvpMatch.Instance.State == PvpMatch.Phase.Playing, 40, "partida en joc");
        if (!failed && !Expect(!PvpMatch.Frozen, "en començar ja es pot moure")) yield break;
        if (failed) yield break;
        var match = PvpMatch.Instance;
        if (role == "fix170")
        {
            yield return Fixes170(match, s);
            yield break;
        }
        yield return new WaitForSeconds(.5f);
        yield return MapOverview("mapa-" + mode + expect);
        if (roomMode == RoomMode.BattleRoyale && !Expect(FindObjectsByType<Chest>(FindObjectsSortMode.None).Length >= 15 && FindObjectsByType<ItemPickup>(FindObjectsSortMode.None).Length < 3, "les armes estan en cofres, no a terra")) yield break;

        // --- Els bots juguen
        var botIds = s.Players.Values.Where(p => p.bot).Select(p => p.id).ToList();
        var start = botIds.ToDictionary(id => id, id => new Vector2(s.Players[id].x, s.Players[id].y));
        var travelled = botIds.ToDictionary(id => id, id => 0f);
        var last = new Dictionary<int, Vector2>(start);
        bool hurt = false, objective = false; float began = Time.time; int openedChests = 0;
        var hero = FindFirstObjectByType<PlayerHealth>();
        while (Time.time - began < 45f && match.State == PvpMatch.Phase.Playing)
        {
            foreach (int id in botIds)
                if (match.TryPosition(id, out var p)) { if (Vector2.Distance(p, last[id]) < 2f) travelled[id] += Vector2.Distance(p, last[id]); last[id] = p; }
            hurt |= match.Fighters.Values.Any(f => f.health < PvpMatch.MaxHealth);
            if (roomMode == RoomMode.BattleRoyale && match.Local.alive) match.Local.health = PvpMatch.MaxHealth;
            objective |= match.NexusHealth[0] < PvpMatch.NexusMaxHealth || match.NexusHealth[1] < PvpMatch.NexusMaxHealth || match.CarrierOf(0) != 0 || match.CarrierOf(1) != 0 || match.Score[0] + match.Score[1] > 0;
            openedChests = FindObjectsByType<Chest>(FindObjectsSortMode.None).Count(c => c.IsOpen);
            objective |= openedChests > 0;
            yield return null;
        }
        Log("OK: dades · camí dels bots: " + string.Join(", ", travelled.Values.Select(v => v.ToString("0"))) + " · trets: " + match.Bots.ShotsFired +
            " · nexes " + match.NexusHealth[0] + "/" + match.NexusHealth[1] + " · banderes " + match.Score[0] + "-" + match.Score[1] + " · cofres oberts " + openedChests +
            " · eliminacions " + match.Fighters.Values.Sum(f => f.kills));
        Log("OK: bots · esquivades " + match.Bots.Dodges + " · retirades " + match.Bots.Retreats + " · defenses " + match.Bots.Defences + " · aspecte " +
            string.Join(" | ", s.Players.Values.Where(p => p.bot).Select(p => CosmeticStore.Name(CosmeticKind.Skins, p.skin) + "/" + CosmeticStore.Name(CosmeticKind.Hats, p.hat) + "/" + CosmeticStore.Name(CosmeticKind.Trails, p.trail))));
        if (!Expect(travelled.Values.Count(v => v > 8f) >= botIds.Count - 1, "els bots caminen pel mapa")) yield break;
        if (!Expect(match.Bots.ShotsFired > 8 && hurt, "els bots disparen i fan mal")) yield break;
        if (!Expect(objective, "els bots van a l'objectiu (nexe, bandera o cofres)")) yield break;
        yield return Shot("jugant-" + mode + expect);

        // --- Nexe: amb l'escopeta de prop, TOTS els tirs lleven vida
        if (roomMode == RoomMode.Nexus && match.State == PvpMatch.Phase.Playing)
        {
            int enemy = 1 - match.Local.team;
            yield return WaitFor(() => match.Local.alive && hero != null && hero.gameObject.activeInHierarchy, 12, "l'amfitrió està viu");
            Vector2 nexus = PvpMatch.World(PvpArena.NexusCell(enemy));
            var shotgun = NetCoop.Weapon("Escopeta");
            var attack = hero.GetComponent<PlayerAttack>(); var body = hero.GetComponent<Rigidbody2D>();
            int good = 0, total = 0;
            var rivals = match.Fighters.Values.Where(f => f.team == enemy).ToList();
            for (int i = 0; i < 6 && match.Local.alive && match.NexusHealth[enemy] > 60; i++)
            {
                Vector2 at = nexus + new Vector2(match.Local.team == 0 ? -1.15f : 1.15f, 0f);
                foreach (var rival in rivals) { rival.alive = false; rival.respawn = 99f; }
                match.Local.health = PvpMatch.MaxHealth;
                hero.transform.position = at; if (body != null) body.position = at;
                yield return new WaitForSeconds(.1f);
                int before = match.NexusHealth[enemy];
                ShootNow(attack, shotgun, nexus + Vector2.up * .25f - at);
                yield return new WaitForSeconds(shotgun.cooldown - .1f);
                if (!match.Local.alive) break;
                total++; if (match.NexusHealth[enemy] < before) good++;
                Log("OK: tir " + total + " · nexe " + before + " → " + match.NexusHealth[enemy] + " · jo a " + (Vector2)hero.transform.position + " · nexe a " + nexus);
            }
            foreach (var rival in rivals) rival.respawn = .1f;
            if (!Expect(total >= 3 && good == total, "escopeta de prop contra el nexe: " + good + " de " + total + " tirs lleven vida")) yield break;
        }

        // --- Bossa de cures, Lean i amulets
        if (match.State == PvpMatch.Phase.Playing)
        {
            yield return WaitFor(() => match.Local.alive && hero != null && hero.gameObject.activeInHierarchy, 12, "l'amfitrió està viu");
            if (failed) yield break;
            var bag = hero.GetComponent<HealInventory>();
            var lean = HealItem.All.FirstOrDefault(h => h.name == "Lean");
            var apple = HealItem.All.FirstOrDefault(h => h.name == "Poma");
            if (!Expect(lean != null && lean.icon != null && lean.rarity == ChestRarity.Epic && lean.GivesSpeed && lean.healAmount == apple.healAmount,
                "el Lean és èpic, cura com una poma i dona velocitat")) yield break;
            if (!Expect(bag != null && GameObject.Find("HealBarCanvas") != null && FindFirstObjectByType<AmuletUI>() != null, "la barra de cures i els amulets es veuen en PvP")) yield break;
            for (int i = 0; i < HealInventory.Slots; i++) { bag.items[i] = null; bag.counts[i] = 0; }
            bag.Add(apple); bag.Add(lean);
            var me = match.Local;
            // Els bots quiets mentre es mesuren les cures i la barra de temps: si maten l'amfitrió, es perd tot
            var shooters = match.Bots; bool wereThinking = shooters != null && shooters.enabled;
            if (shooters != null) shooters.enabled = false;
            yield return new WaitForSeconds(.8f);
            me.health = 40; bag.Use(0);
            if (!Expect(me.health == 55 && bag.items[0] == null, "la poma de la bossa cura 15 (vida " + me.health + ")")) yield break;
            yield return new WaitForSeconds(.3f);
            me.health = 40; me.speedUntil = 0f; bag.Use(1);
            if (!Expect(me.health == 55 && me.speedUntil > Time.time + 3f && bag.items[1] == null, "el Lean cura 15 i dona velocitat")) yield break;
            yield return new WaitForSeconds(.4f);
            float before = match.Effects.Left(PvpEffects.Speed);
            yield return Shot("efecte-velocitat-" + mode + expect);
            yield return new WaitForSeconds(.8f);
            float later = match.Effects.Left(PvpEffects.Speed);
            if (!Expect(before > .5f && later > 0f && later < before - .08f, "ix la icona de velocitat amb la barra de temps baixant (" + before.ToString("0.00") + " → " + later.ToString("0.00") + " · viu " + me.alive + " · ràpid " + me.fast + ")")) yield break;
            yield return new WaitForSeconds(.25f);
            if (!Expect(me.fast, "es nota la velocitat del Lean")) yield break;
            if (shooters != null) shooters.enabled = wereThinking;
            var amulet = match.GiveAmulet(me.id);
            yield return new WaitForSeconds(.4f);
            if (!Expect(amulet != Amulet.None && RunAmulets.Local.Has(amulet), "amulet de cofre a la primera ranura: " + amulet)) yield break;
            yield return Shot("inventari-" + mode + expect);
            if (roomMode != RoomMode.BattleRoyale)
            {
                match.NexusHealth[0] = match.NexusHealth[1] = PvpMatch.NexusMaxHealth; // que la partida no s'acabe mentre esperem
                var damage = typeof(PvpMatch).GetMethod("Damage", BindingFlags.Instance | BindingFlags.NonPublic);
                for (int i = 0; i < 2 && me.alive; i++) { me.shield = 0; damage.Invoke(match, new object[] { me, 999, null }); }
                if (!Expect(!me.alive, "l'amfitrió cau")) yield break;
                float fell = Time.time;
                while (!match.Local.alive && Time.time - fell < 9f) yield return null;
                if (!Expect(match.Local.alive, "reapareix (fase " + match.State + " · compte " + match.Local.respawn.ToString("0.0") + " · escala de temps " + Time.timeScale +
                    " · temps passat " + (Time.time - fell).ToString("0.0") + " · nexes " + match.NexusHealth[0] + "/" + match.NexusHealth[1] + " · guanya " + match.Winner + ")")) yield break;
                yield return new WaitForSeconds(.4f);
                if (!Expect(RunAmulets.Local.Has(amulet) && match.Local.health == RunAmulets.PvpMaxHealth(me.id), "en reaparéixer conserva l'amulet (vida " + match.Local.health + ")")) yield break;
            }
        }

        // --- La bandera et delata dins d'un matoll
        if (roomMode == RoomMode.Flag && match.State == PvpMatch.Phase.Playing && DungeonGenerator.Instance.BushMap != null)
        {
            Vector2 bush = default;
            foreach (var cell in DungeonGenerator.Instance.BushMap.cellBounds.allPositionsWithin) if (DungeonGenerator.Instance.HasBush(cell)) { bush = DungeonGenerator.Instance.ground.GetCellCenterWorld(cell); break; }
            var flagsField = typeof(PvpMatch).GetField("flags", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(match) as System.Array;
            var carrierField = flagsField.GetValue(1).GetType().GetField("carrier");
            int someone = s.Players.Values.First(p => p.bot).id;
            bool hiddenBefore = match.Concealed(bush + Vector2.right * 6f, someone, bush);
            int previous = (int)carrierField.GetValue(flagsField.GetValue(1));
            carrierField.SetValue(flagsField.GetValue(1), someone);
            bool seen = !match.Concealed(bush + Vector2.right * 6f, someone, bush);
            carrierField.SetValue(flagsField.GetValue(1), previous);
            if (!Expect(hiddenBefore && seen, "qui porta la bandera es veu dins d'un matoll")) yield break;
        }

        // --- Monedes, màquina expenedora i mercader
        if (match.State == PvpMatch.Phase.Playing)
        {
            yield return WaitFor(() => match.Local.alive && hero != null && hero.gameObject.activeInHierarchy, 12, "l'amfitrió està viu");
            if (failed) yield break;
            match.NexusHealth[0] = match.NexusHealth[1] = PvpMatch.NexusMaxHealth;
            var thinking = match.Bots;
            if (thinking != null) thinking.enabled = false;
            var me = match.Local;
            var shops = FindObjectsByType<Shop>(FindObjectsSortMode.None);
            var vending = shops.FirstOrDefault(x => !x.IsMerchant);
            var trader = shops.FirstOrDefault(x => x.IsMerchant);
            if (!Expect(vending != null && trader != null && trader.slots.Any(x => x.amulet != Amulet.None) && !trader.slots.Any(x => x.repair),
                "hi ha màquina i mercader amb amulet (" + shops.Length + " botigues)")) yield break;
            if (!Expect(match.Fighters.Values.Sum(f => f.earned) > 0, "jugant es guanyen monedes (" + string.Join(", ", match.Fighters.Values.Select(f => f.earned)) + ")")) yield break;
            // un colp al rival i un cofre donen monedes
            var rival = match.Fighters.Values.FirstOrDefault(f => f.id != me.id && (roomMode == RoomMode.BattleRoyale || f.team != me.team));
            rival.alive = true; rival.health = PvpMatch.MaxHealth; rival.shield = 0;
            int before = me.coins;
            me.budget = 60f; me.hurtTally = 0;
            match.ApplyHit(me.id, rival.id, 60);
            match.ChestAmulet(me.id, ChestRarity.Comu);
            if (!Expect(me.coins >= before + 2 + PvpMatch.ChestCoins, "mal i cofre paguen: " + before + " → " + me.coins)) yield break;
            // comprar una cura i vendre-la
            var bag = hero.GetComponent<HealInventory>();
            for (int i = 0; i < HealInventory.Slots; i++) { bag.items[i] = null; bag.counts[i] = 0; }
            me.coins = 300;
            int price = vending.slots[0].price;
            foreach (var old in FindObjectsByType<HealPickup>(FindObjectsSortMode.None)) if (Vector2.Distance(old.transform.position, hero.transform.position) < 3f) NetShared.HostRemove(old);
            vending.Buy(0);
            yield return new WaitForSeconds(.1f);
            if (!Expect(vending.slots[0].sold && me.coins == 300 - price, "la màquina cobra " + price + " de les monedes de la partida (en queden " + me.coins + ")")) yield break;
            var apple = HealItem.All.First(h => h.name == "Poma");
            for (int i = 0; i < HealInventory.Slots; i++) { bag.items[i] = null; bag.counts[i] = 0; }
            bag.Add(apple);
            int wallet = me.coins;
            Shop.SellHeal();
            if (!Expect(me.coins == wallet + Shop.SellValue(apple) && bag.SelectedItem == null, "vendre una poma paga " + Shop.SellValue(apple))) yield break;
            // amulet del mercader
            for (int i = 0; i < RunAmulets.Slots; i++) RunAmulets.Apply(me.id, RunAmulets.Action.Discard, i, 0);
            int slot = System.Array.FindIndex(trader.slots, x => x.amulet != Amulet.None);
            me.coins = 300;
            var bought = trader.slots[slot].amulet;
            trader.Buy(slot);
            yield return new WaitForSeconds(.4f);
            if (!Expect(RunAmulets.Local.Has(bought) && me.coins == 300 - trader.slots[slot].price, "el mercader ven l'amulet " + bought)) yield break;
            Vector2 stand = (Vector2)trader.transform.position + Vector2.right * 1.4f;
            hero.transform.position = stand; hero.GetComponent<Rigidbody2D>().position = stand;
            ShopUI.Open(trader);
            yield return new WaitForSeconds(.4f);
            yield return Shot("mercader-" + mode + expect);
            ShopUI.CloseNow();
            if (thinking != null) thinking.enabled = true;
            yield return new WaitForSeconds(.3f);
        }

        // --- Rebotador, apuntat i HUD
        if (match.State == PvpMatch.Phase.Playing)
        {
            yield return WaitFor(() => match.Local.alive && hero != null && hero.gameObject.activeInHierarchy, 12, "l'amfitrió està viu");
            if (failed) yield break;
            match.NexusHealth[0] = match.NexusHealth[1] = PvpMatch.NexusMaxHealth;
            var brains = match.Bots;
            if (brains != null) brains.enabled = false;
            var others = match.Fighters.Values.Where(f => f.id != match.Local.id).ToList();
            foreach (var other in others) { other.alive = false; other.respawn = 999f; }
            yield return new WaitForSeconds(.6f);
            yield return ShotsAndAim(match, hero);
            if (failed) yield break;
            if (roomMode != RoomMode.BattleRoyale) foreach (var other in others) other.respawn = .1f;
            else foreach (var other in others) { other.alive = true; other.health = PvpMatch.MaxHealth; }
            if (brains != null) brains.enabled = true;
            yield return new WaitForSeconds(.4f);
            if (!Expect(match.MiniMap != null && (roomMode == RoomMode.BattleRoyale ? match.MiniMap.AllyDots == 0 : match.MiniMap.AllyDots <= 1),
                "minimapa amb els companys i sense rivals (" + (match.MiniMap != null ? match.MiniMap.AllyDots : -1) + " companys)")) yield break;
            int saved = HudLayout.PvpBarPosition;
            HudLayout.PvpBarPosition = 3;
            yield return new WaitForSeconds(.3f);
            yield return Shot("barra-" + mode + expect);
            HudLayout.PvpBarPosition = HudLayout.PvpBarLikeRivals;
            yield return new WaitForSeconds(.4f);
            bool mine = match.WorldBar(match.Local.id, out var ownAt);
            if (!Expect(!match.LifePanelShown && mine && ownAt.y < hero.transform.position.y - .4f,
                "la teua barra com la dels rivals: fina i davall teu (" + (ownAt.y - hero.transform.position.y).ToString("0.00") + ")")) yield break;
            yield return Shot("barra-fina-" + mode + expect);
            HudLayout.PvpBarPosition = HudLayout.DefaultPvpBarPosition;
            yield return new WaitForSeconds(.4f);
            if (!Expect(match.LifePanelShown && !match.WorldBar(match.Local.id, out _), "davall del nom: el panell curt i sense barra repetida")) yield break;
            yield return Shot("barra-nom-" + mode + expect);
            foreach (var avatar in FindObjectsByType<RemoteAvatar>(FindObjectsSortMode.None))
                if (match.WorldBar(avatar.playerId, out var theirs) && theirs.y > avatar.transform.position.y - .4f)
                { Fail("la barra d'un rival no està davall"); yield break; }
            Ok("les barres dels altres van davall de la canica");
            HudLayout.PvpBarPosition = saved;
            yield return new WaitForSeconds(.2f);
        }
        if (roomMode == RoomMode.BattleRoyale && match.State == PvpMatch.Phase.Playing && match.Local.alive)
        {
            // La zona avançada: fora del cercle la fletxa parpelleja i apunta cap al centre
            typeof(PvpMatch).GetProperty("PlayTime").SetValue(match, PvpMatch.ZoneStart + PvpMatch.ZoneShrink * .78f);
            yield return new WaitForSeconds(.2f);
            Vector2 far = match.ZoneCentre + new Vector2(-1f, -.6f).normalized * (match.ZoneRadius + 3f);
            var rb = hero.GetComponent<Rigidbody2D>();
            var arrow = GameObject.Find("Fletxa cap a la zona segura")?.GetComponent<SpriteRenderer>();
            if (!Expect(arrow != null && match.ZoneView != null, "zona verinosa amb la seua fletxa")) yield break;
            int on = 0, off = 0; float wrong = 0f;
            for (float end = Time.time + 1.4f; Time.time < end && match.Local.alive;)
            {
                match.Local.health = PvpMatch.MaxHealth;
                hero.transform.position = far; rb.position = far;
                yield return null;
                if (arrow.enabled) { on++; wrong = Mathf.Max(wrong, Vector2.Angle(arrow.transform.right, match.ZoneCentre - (Vector2)hero.transform.position)); }
                else off++;
            }
            if (!Expect(on > 0 && off > 0 && wrong < 8f, "la fletxa parpelleja (" + on + " sí, " + off + " no) i apunta a la zona segura (error " + wrong.ToString("0.0") + "°)")) yield break;
            yield return Shot("zona-" + mode + expect);
        }

        s.BackToLobby();
        yield return WaitFor(() => Scene == "Lobby" && !PvpMatch.Active, 15, "tornada al lobby");
        yield return new WaitForSecondsRealtime(1.5f);
        if (!Expect(s.BotCount == wantedBots, "els bots continuen a la sala per a la pròxima partida")) yield break;
        s.Leave(null);
        Pass();
    }

    IEnumerator Fixes170(PvpMatch match, NetSession session)
    {
        match.Bots.enabled = false;
        int rivalId = match.Fighters.Values.First(f => match.IsOpponent(f.id)).id;
        var rival = match.Fighters[rivalId];
        var matcha = HealItem.All.FirstOrDefault(item => item.IsMatcha);
        if (!Expect(matcha != null && matcha.itemName == "Matcha", "la cura es diu Matcha")) yield break;
        match.Local.health = 40;
        match.UseHeal(matcha);
        if (!Expect(match.Local.health == 40, "el Matcha no dona la vida de colp")) yield break;
        yield return new WaitForSeconds(.72f);
        if (!Expect(match.Local.health == 46, "el primer glop del Matcha cura 6 de vida")) yield break;
        yield return new WaitForSeconds(2.45f);
        if (!Expect(match.Local.health == 70, "el Matcha ha curat 30 de vida en cinc glops")) yield break;
        match.Local.shield = PvpMatch.ShieldAmount;
        yield return null;
        yield return Shot("hud-" + mode);
        match.Local.shield = 0;
        match.Local.health = PvpMatch.MaxHealth;
        if (PvpArena.Current.name == "El supermercat")
        {
            var objects = PvpMaps.ToMapData(PvpArena.Current).layers.objects;
            var walls = objects.Where(cell => cell.blockId == "Moderns/Paret_supermercat").ToArray();
            var index = MapAutoTile160.Index(walls);
            var variants = walls.Select(cell => MapAutoTile160.Resolve(cell, index).resolvedSprite).Distinct().Count();
            if (!Expect(objects.Count(cell => cell.blockId == "Objectes/Carro_compra") == 6 && variants >= 6,
                "el supermercat té sis carrets i juntes orientades")) yield break;
        }
        if (match.Mode == RoomMode.Nexus || match.Mode == RoomMode.Flag)
        {
            var chest = FindObjectsByType<Chest>(FindObjectsSortMode.None).First(c => !c.IsOpen);
            var kit = new[] { NetCoop.Weapon("Pistola"), NetCoop.Weapon("Escopeta"), NetCoop.Weapon("SabreCorall") };
            var arc = NetCoop.Weapon("ArcLlum");
            chest.lootTable = kit;
            int items = FindObjectsByType<ItemPickup>(FindObjectsSortMode.None).Length;
            chest.OpenAsAuthority(chest.transform.position, session.LocalId);
            if (!Expect(chest.IsOpen && kit.All(match.IsTeamStartingWeapon) && !match.IsTeamStartingWeapon(arc) &&
                        FindObjectsByType<ItemPickup>(FindObjectsSortMode.None).Length == items,
                "obri després del compte arrere, exclou el kit inicial i admet l'arc")) yield break;
        }
        var weapon = NetCoop.Weapon("VaretaEspores");
        int initialHealth = rival.health;
        match.LocalHit(rivalId, weapon.damage, weapon.projectileEffect);
        if (!Expect(rival.health == initialHealth - 5 && rival.spores.Count == 1, "la Vareta d'espores fa el colp inicial i aplica una dosi")) yield break;
        yield return new WaitForSeconds(2.12f);
        if (!Expect(rival.health == initialHealth - 15 && rival.spores.Count == 0, "la dosi aplica dos ticks de 5 i caduca")) yield break;

        if (match.Mode == RoomMode.Nexus)
        {
            int team = 1 - match.Local.team;
            int target = -(team + 1);
            foreach (int threshold in new[] { 1000, 500 })
            {
                match.NexusHealth[team] = threshold + 2;
                match.LocalHit(target, 2, pvpDamage: 8);
                if (!Expect(match.NexusHealth[team] == threshold && match.NexusShieldLeft(team) > 4.9f, "l'escut del nexe s'activa a " + threshold + " durant 5 s")) yield break;
                yield return null;
                if (!Expect(FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Any(r => r.name == "Escut del nexe" && r.enabled), "l'escut té representació visible")) yield break;
                match.LocalHit(target, 2, pvpDamage: 8);
                if (!Expect(match.NexusHealth[team] == threshold, "l'escut absorbix el colp del Rebotador")) yield break;
                yield return new WaitForSeconds(5.1f);
                match.LocalHit(target, 2, pvpDamage: 8);
                if (!Expect(match.NexusHealth[team] == threshold - 8, "el Rebotador fa 8 de mal quan baixa l'escut")) yield break;
            }
        }
        if (match.Mode == RoomMode.BattleRoyale)
        {
            var chest = FindObjectsByType<Chest>(FindObjectsSortMode.None).First(c => !c.IsOpen);
            chest.lootTable = System.Array.Empty<WeaponData>();
            int items = FindObjectsByType<ItemPickup>(FindObjectsSortMode.None).Length;
            bool opened = NetCoop.OpenChestForBot(chest, chest.transform.position, rivalId, w => w);
            bool again = NetCoop.OpenChestForBot(chest, chest.transform.position, rivalId, w => w);
            if (!Expect(opened && !again && FindObjectsByType<ItemPickup>(FindObjectsSortMode.None).Length == items + 1,
                "un cofre amb taula buida deixa una arma i només s'obri una vegada")) yield break;
            var taken = FindObjectsByType<Chest>(FindObjectsSortMode.None).First(c => !c.IsOpen);
            if (!Expect(NetCoop.OpenChestForBot(taken, taken.transform.position, rivalId, w => null) &&
                FindObjectsByType<ItemPickup>(FindObjectsSortMode.None).Length == items + 1,
                "el cofre no duplica l'arma que es queda el bot")) yield break;
            int beforeDrop = FindObjectsByType<ItemPickup>(FindObjectsSortMode.None).Length;
            match.Bots.DropOnDeath(rivalId);
            match.Bots.DropOnDeath(rivalId);
            if (!Expect(FindObjectsByType<ItemPickup>(FindObjectsSortMode.None).Length == beforeDrop + 1,
                "el bot deixa l'arma una sola vegada quan cau")) yield break;

            // v1.7.1: la zona és un sol cercle que només es tanca, sempre cap al centre, i més ràpid que a la 1.7 (180 s, no 285 s)
            {
                float lastRadius = float.MaxValue; bool shrinking = true;
                for (float t = 0f; t <= 200f; t += 2.5f)
                {
                    match.ZoneAt(t, out _, out float radius, out _);
                    if (radius > lastRadius + .001f) shrinking = false;
                    lastRadius = radius;
                }
                match.ZoneAt(20f, out var startCentre, out _, out float graceDamage);
                match.ZoneAt(100f, out var midCentre, out _, out float d1);
                match.ZoneAt(300f, out var endCentre, out float finalRadius, out _);
                if (!Expect(shrinking && graceDamage == 0f && d1 > 0f && Mathf.Abs(finalRadius - PvpMatch.ZoneFinalRadius) < .01f &&
                            Vector2.Distance(startCentre, midCentre) < .01f && Vector2.Distance(startCentre, endCentre) < .01f && PvpMatch.ZoneStart + PvpMatch.ZoneShrink <= 180f,
                    "la zona només es tanca, sempre cap al mateix centre, no fa mal abans de començar i acaba als 180 s")) yield break;
            }
            typeof(PvpMatch).GetProperty("PlayTime").SetValue(match, PvpMatch.ZoneStart + PvpMatch.ZoneShrink);
            yield return null;
            var localPlayer = FindFirstObjectByType<PlayerMovement>();
            Vector2 outside = match.ZoneCentre + Vector2.right * (match.ZoneRadius + 2f);
            int before = match.Local.health;
            for (float end = Time.time + .84f; Time.time < end;)
            {
                localPlayer.ResetMotion(outside);
                yield return null;
            }
            if (!Expect(match.Local.health < before, "el gas fa mal fora de la zona segura")) yield break;
        }

        // --- v1.7.1: la torreta d'un rival és una diana, els amulets cauen i un mort no els toca
        {
            // al battle royale la prova del gas deixa la zona al final: tornem a l'inici perquè el gas no mate el rival (i ell mateix deixaria els amulets)
            typeof(PvpMatch).GetProperty("PlayTime").SetValue(match, 5f);
            rival.alive = true; rival.health = PvpMatch.MaxHealth; match.Local.health = PvpMatch.MaxHealth;
            yield return null;
            var hero = FindFirstObjectByType<PlayerMovement>();
            if (!Expect(PvpMatch.WeaponPvpDamage("Sniper", 8) == 50 && PvpMatch.WeaponPvpDamage("ArcLlum", 7) == 40 && PvpMatch.WeaponPvpDamage("ArcLlum", 5) == 0 &&
                        PvpMatch.WeaponPvpDamage("Llancaflames", 1) == 2 && PvpMatch.WeaponPvpDamage("Minigun", 1) == 3 && PvpMatch.WeaponPvpDamage("BallestaCristall", 2) == 7 && PvpMatch.WeaponPvpDamage("Vareta", 2) == 5 &&
                        PvpMatch.WeaponPvpDamage("Pistola", 1) == 0, "Sniper 50; Arc de llum 40 a càrrega total (7); Minigun 3; Llançaflames 2; Ballesta de cristall 7")) yield break;
            if (!Expect(Mathf.Approximately(PvpMatch.WeaponTimeScale("Sniper"), 1.4f) && Mathf.Approximately(PvpMatch.WeaponTimeScale("ArcLlum"), 1.4f) && PvpMatch.WeaponTimeScale("Pistola") == 1f,
                        "Sniper i Arc de llum van un 40 % més lents en PvP")) yield break;
            var turretWeapon = NetCoop.Weapon("BaculTorreta");
            var turretGo = new GameObject("Torreta rival de prova");
            turretGo.transform.position = hero.transform.position + Vector3.right * 2f;
            var unit = turretGo.AddComponent<TurretUnit>();
            unit.VisualOwner = rivalId; unit.Setup(turretWeapon, null);
            yield return null; yield return null;
            var body = turretGo.GetComponentInChildren<PvpTarget>(true);
            if (!Expect(body != null && body.id == PvpMatch.TurretIdBase + rivalId, "la torreta d'un rival és una diana (" + (body != null ? body.id.ToString() : "cap") + ")")) yield break;
            int hearts = unit.Health; // v1.7.1: punts de vida (60), ja no cors
            match.ApplyHit(session.LocalId, PvpMatch.TurretIdBase + rivalId, 20);
            if (!Expect(unit.Health == hearts - 20 && hearts == TurretUnit.PvpMaxHp, "un tret de 20 de mal lleva 20 punts a la torreta rival (" + unit.Health + "/" + hearts + ")")) yield break;
            unit.Expire();
            yield return null;

            var granted = RunAmulets.GrantPvp(rivalId, true, new System.Random(3));
            if (!Expect(granted != Amulet.None && RunAmulets.Get(rivalId).Has(granted), "el rival té un amulet")) yield break;
            rival.alive = false;
            bool deadCanDrop = RunAmulets.Apply(rivalId, RunAmulets.Action.Discard, 0, 0);
            rival.alive = true;
            if (!Expect(!deadCanDrop && RunAmulets.Get(rivalId).Has(granted), "un jugador mort no pot tirar els amulets")) yield break;
            Vector3 dropAt = hero.transform.position + Vector3.left * 2f;
            RunAmulets.DropAll(rivalId, dropAt);
            yield return new WaitForSeconds(.3f);
            if (!Expect(!RunAmulets.Get(rivalId).Has(granted) && FindObjectsByType<AmuletPickup>(FindObjectsSortMode.None).Any(a => Vector2.Distance(a.transform.position, dropAt) < 3.5f),
                "els amulets cauen al terra quan el jugador mor o ix")) yield break;
        }

        // --- v1.7.1: l'Escut de mirall para els colps de rivals que li vénen pel davant (i només pel davant)
        {
            const System.Reflection.BindingFlags inst = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var hero = FindFirstObjectByType<PlayerMovement>();
            var attack = hero.GetComponent<PlayerAttack>();
            rival.alive = true; rival.budget = 50f; match.Local.health = PvpMatch.MaxHealth; match.Local.shield = 0;
            var peer = session.Players[rivalId];
            peer.x = hero.transform.position.x + 3f; peer.y = hero.transform.position.y; peer.scene = NetSession.SceneToken();
            attack.hotbarSlots[0] = NetCoop.Weapon("EscutMirall"); attack.SelectSlot(0);
            var aimField = typeof(PlayerAttack).GetField("aimDirection", inst);
            var tick = typeof(PlayerAttack).GetMethod("TickAttack", inst);
            aimField.SetValue(attack, Vector2.right); // mira cap al rival
            tick.Invoke(attack, new object[] { true });
            if (!Expect(attack.ShieldIsUp, "l'escut s'alça en prova")) yield break;
            match.ApplyHit(rivalId, session.LocalId, 12);
            if (!Expect(match.Local.health == PvpMatch.MaxHealth, "l'escut alçat i de cara para el colp del rival (" + match.Local.health + ")")) yield break;
            aimField.SetValue(attack, Vector2.left); // d'esquena
            tick.Invoke(attack, new object[] { true });
            match.ApplyHit(rivalId, session.LocalId, 12);
            if (!Expect(match.Local.health < PvpMatch.MaxHealth, "l'escut d'esquena no para el colp")) yield break;
            match.Local.health = PvpMatch.MaxHealth;
            aimField.SetValue(attack, Vector2.right);
            tick.Invoke(attack, new object[] { false }); // baixat
            match.ApplyHit(rivalId, session.LocalId, 12);
            if (!Expect(match.Local.health < PvpMatch.MaxHealth, "l'escut baixat no para res")) yield break;
            match.Local.health = PvpMatch.MaxHealth;
            Debug.Log("[PvP] escut de mirall: para de cara, no d'esquena ni baixat");
        }

        // --- v1.7.1: balanç PvP de veres: el Sniper i l'Arc de llum van més lents, la barra groga i la torreta no apunta a companys
        {
            const System.Reflection.BindingFlags inst = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var hero = FindFirstObjectByType<PlayerMovement>();
            var attack = hero.GetComponent<PlayerAttack>();
            var cooldowns = (float[])typeof(PlayerAttack).GetField("slotCooldown", inst).GetValue(attack);
            var sharedField = typeof(PlayerAttack).GetField("sharedAttackCooldown", inst);
            var chargeField = typeof(PlayerAttack).GetField("chargeTime", inst);
            var aimField = typeof(PlayerAttack).GetField("aimDirection", inst);
            var tick = typeof(PlayerAttack).GetMethod("TickAttack", inst);
            aimField.SetValue(attack, Vector2.right);
            // Sniper: el temps entre trets és el de l'arma per 1,4
            var sniper = NetCoop.Weapon("Sniper");
            attack.hotbarSlots[0] = sniper; attack.SelectSlot(0);
            cooldowns[0] = 0f; sharedField.SetValue(attack, 0f);
            tick.Invoke(attack, new object[] { true });
            float wantedCooldown = RunAmulets.Cooldown(sniper.cooldown * PvpMatch.SlowWeaponFactor);
            if (!Expect(Mathf.Abs(cooldowns[0] - wantedCooldown) < .02f, "el Sniper tarda " + cooldowns[0].ToString("0.00") + " s entre trets en PvP (toca " + wantedCooldown.ToString("0.00") + ")")) yield break;
            cooldowns[0] = 0f; sharedField.SetValue(attack, 0f);
            // Arc de llum: la càrrega total és la de l'arma per 1,4 (amb 1,6 s guardats, abans ja estaria plena a 1,2 s)
            var arc = NetCoop.Weapon("ArcLlum");
            attack.hotbarSlots[0] = arc; attack.SelectSlot(0);
            chargeField.SetValue(attack, 1.6f);
            tick.Invoke(attack, new object[] { true });
            float charged = (float)chargeField.GetValue(attack);
            float fullCharge = arc.specialValue * PvpMatch.SlowWeaponFactor;
            chargeField.SetValue(attack, 0f);
            if (!Expect(charged > arc.specialValue + .05f && charged <= fullCharge + .001f, "l'Arc de llum es carrega fins a " + charged.ToString("0.00") + " s (màxim " + fullCharge.ToString("0.00") + " en PvP, abans " + arc.specialValue.ToString("0.00") + ")")) yield break;
            cooldowns[0] = 0f; sharedField.SetValue(attack, 0f);

            // v1.7.1: l'escut es veu com una sub-barra groga davall la vida (i se'n va quan s'acaba). Es prova amb la teua barra «com la dels rivals»
            int savedBar = HudLayout.PvpBarPosition;
            HudLayout.PvpBarPosition = HudLayout.PvpBarLikeRivals;
            match.Local.alive = true; match.Local.shield = PvpMatch.ShieldAmount / 2;
            yield return new WaitForSeconds(.5f);
            bool ownBar = match.WorldBar(match.Local.id, out var ownAt);
            var yellowBars = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Where(r => r.name == "Barra PvP escut" && r.enabled).ToArray();
            bool yellowBelow = ownBar && yellowBars.Length == 1 && yellowBars[0].transform.position.y < ownAt.y && Mathf.Abs(yellowBars[0].transform.localScale.x - .84f * .5f) < .02f;
            match.Local.shield = 0;
            yield return new WaitForSeconds(.4f);
            int yellowLeft = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Count(r => r.name == "Barra PvP escut" && r.enabled);
            HudLayout.PvpBarPosition = savedBar;
            if (!Expect(yellowBelow && yellowLeft == 0, "barra groga d'escut davall la vida, a mitja amplada amb 20 d'escut, i fora sense escut (barra pròpia " + ownBar + ", " + yellowBars.Length + " → " + yellowLeft + ")")) yield break;

            // Torreta i companys: un company no és rival, així que no té diana (només en modes d'equips)
            if (match.Mode != RoomMode.BattleRoyale)
            {
                int oldTeam = rival.team; bool wasRival = match.IsOpponent(rivalId);
                rival.team = match.Local.team;
                bool mateIsRival = match.IsOpponent(rivalId);
                rival.team = oldTeam;
                if (!Expect(wasRival && !mateIsRival, "un company no és rival, la torreta no el pren per diana (rival " + wasRival + ", company " + mateIsRival + ")")) yield break;
            }
        }

        if (!Expect(FindObjectsByType<BoxCollider2D>(FindObjectsSortMode.None)
            .Any(box => box.gameObject.name == "Hitboxes parcials del mapa" && box.edgeRadius > 0f),
            "els obstacles PvP tenen hitboxes parcials de cantons redons")) yield break;

        // --- v1.7.1: en desactivar i reactivar el jugador (morir i reviure, reconnectar) el menú d'Escape torna a poder-se veure
        {
            var hero = FindFirstObjectByType<PlayerMovement>();
            if (hero != null && hero.GetComponent<GameplayMenu>() != null)
            {
                hero.gameObject.SetActive(false);
                yield return null;
                hero.gameObject.SetActive(true);
                yield return null;
                bool menuVisible = Resources.FindObjectsOfTypeAll<Canvas>().Any(c => c.gameObject.name == "Menu de partida" && c.gameObject.activeSelf && c.gameObject.scene.IsValid());
                if (!Expect(menuVisible, "després de reactivar el jugador, el menú de partida es continua veient")) yield break;
            }
        }

        session.Leave(null);
        Pass();
    }
}
