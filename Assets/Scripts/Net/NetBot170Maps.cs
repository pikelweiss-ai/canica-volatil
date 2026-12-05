using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Recorre TOTS els mapes PvP dins del joc de veritat, amb bots. -canicaBot maps170 -botMode royale|nexus|flag
public partial class NetBot
{
    IEnumerator Maps170()
    {
        var roomMode = Mode170(mode);
        yield return HostRoom170(roomMode);
        if (failed) yield break;
        var s = NetSession.Instance;
        s.OpenTeamSelect();
        for (int i = 0; i < 3; i++) s.AddBot(roomMode == RoomMode.BattleRoyale ? 0 : s.SmallerTeam());
        yield return new WaitForSecondsRealtime(.8f);
        yield return Shot("selector-" + mode);
        int count = PvpArena.MapCount(roomMode);
        if (!Expect(count >= 10, count + " mapes de " + RoomModes.Short(roomMode))) yield break;
        var problems = new List<string>();
        int first = expect >= 6 && expect <= count ? expect : 1;
        for (int number = first; number <= count && !failed; number++)
        {
            s.ChooseMap(number); s.CloseTeamSelect(); s.StartCountdown();
            yield return WaitFor(() => PvpMatch.Instance != null && PvpMatch.Instance.State == PvpMatch.Phase.Playing, 40, "mapa " + number + " en joc");
            if (failed) yield break;
            var match = PvpMatch.Instance; var map = PvpArena.Current; var gen = DungeonGenerator.Instance;
            yield return new WaitForSeconds(.3f);
            if (PvpMaps.Preview(map) == null) problems.Add(map.name + ": falta la miniatura");

            // Terra a totes les caselles (res es queda sobre el buit)
            int holes = 0;
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    if (!gen.ground.HasTile(cell) && !gen.walls.HasTile(cell)) holes++;
                }
            // El que té una cosa damunt (flors, matolls, barrils) ha de tindre terra davall
            int uncovered = 0;
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                    if (map.objects[y][x] != '.' && !gen.ground.HasTile(new Vector3Int(x, y, 0))) uncovered++;
            if (holes > 0 || uncovered > 0) problems.Add(map.name + ": " + holes + " caselles buides, " + uncovered + " adorns sense terra");

            // Eixides, potenciadors i objectius lliures
            var marks = new List<Vector2Int>(map.spawnsBlue);
            marks.AddRange(map.spawnsRed); marks.AddRange(map.items.Select(i => new Vector2Int(i.x, i.y))); marks.AddRange(map.flags);
            int stuck = marks.Count(c => !TileNav.CircleFree(PvpMatch.World(c), .3f));
            if (stuck > 0) problems.Add(map.name + ": " + stuck + " marques tapades");
            // El jugador pot caminar des d'on naix
            var hero = FindFirstObjectByType<PlayerHealth>();
            if (hero != null && !TileNav.CircleFree(hero.transform.position, .28f))
            {
                var at = gen.ground.WorldToCell(hero.transform.position);
                var spawn = PvpArena.SpawnCell(roomMode, match.Local.team, 0);
                var tile = gen.walls.GetTile(at);
                problems.Add(map.name + ": el jugador naix dins d'un obstacle · és a " + at + " (" + ((Vector2)hero.transform.position) + "), li tocava " + spawn + " " + PvpMatch.World(spawn) + " · paret: " + (tile != null ? tile.name : "cap") + " · viu " + match.Local.alive + " " + hero.gameObject.activeInHierarchy);
            }

            // L'aigua és la original, la base blava és una catifa i els mapes d'equips tenen els seus cofres
            int wet = 0, otherLiquid = 0;
            if (gen.liquid != null) foreach (var cell in gen.liquid.cellBounds.allPositionsWithin)
                if (gen.liquid.HasTile(cell)) { if (gen.IsOriginalWater(gen.liquid.GetTile(cell))) wet++; else otherLiquid++; }
            int chests = FindObjectsByType<Chest>(FindObjectsSortMode.None).Length;
            Log("OK: " + map.name + " · aigua original a " + wet + " caselles · " + chests + " cofres");
            if (roomMode == RoomMode.BattleRoyale)
            {   // v1.7.1 (Ferran, 5/12): la zona es tanca al mig EXACTE del mapa (la cantonada del terra + la meitat de l'ample i l'alt)
                Vector2 corner = gen.ground.CellToWorld(Vector3Int.zero), exact = corner + new Vector2(map.Width, map.Height) * .5f;
                float off = Vector2.Distance(match.ZoneCentre, exact);
                Log("OK: " + map.name + " · centre de la zona " + match.ZoneCentre + " · mig del mapa " + exact + " · diferència " + off.ToString("0.00"));
                if (off > .05f) problems.Add(map.name + ": la zona no està centrada (a " + off.ToString("0.00") + " caselles del mig)");
            }
            if (roomMode == RoomMode.BattleRoyale && PvpMaps.IsNew171(map))
            {   // v1.7.1: com a la 1.7, UNA llegendària al mig i la resta de cofres d'altres qualitats
                var legendary = FindObjectsByType<Chest>(FindObjectsSortMode.None).Where(c => c.rarity == ChestRarity.Llegendari).ToArray();
                Log("OK: " + map.name + " · " + legendary.Length + " llegendàries");
                if (legendary.Length != 1) problems.Add(map.name + ": " + legendary.Length + " llegendàries (n'hi ha d'haver una)");
                else if (Vector2.Distance(legendary[0].transform.position, gen.ground.GetCellCenterWorld(new Vector3Int(map.Width / 2, map.Height / 2, 0))) > map.Width * .22f)
                    problems.Add(map.name + ": la llegendària no és al mig");
            }
            if (roomMode != RoomMode.BattleRoyale && chests != 4) problems.Add(map.name + ": " + chests + " cofres");
            if (otherLiquid > 0) problems.Add(map.name + ": " + otherLiquid + " caselles d'aigua sense els dibuixos originals");
            if (roomMode != RoomMode.BattleRoyale && FindObjectsByType<HealPickup>(FindObjectsSortMode.None).Length < 2) problems.Add(map.name + ": no hi ha cures a terra");

            var shops = FindObjectsByType<Shop>(FindObjectsSortMode.None);
            int merchants = shops.Count(x => x.IsMerchant), machines = shops.Count(x => !x.IsMerchant), wanted = roomMode == RoomMode.BattleRoyale ? 3 : 2;
            Log("OK: " + map.name + " · " + merchants + " mercaders i " + machines + " màquines");
            if (merchants != wanted || machines < wanted) problems.Add(map.name + ": " + merchants + " mercaders i " + machines + " màquines");
            if (shops.Select(x => x.uid).Distinct().Count() != shops.Length) problems.Add(map.name + ": botigues amb el mateix número");

            int outside = VoidShadows(gen, out int shaded);
            Log("OK: " + map.name + " · " + shaded + " ombres de paret, " + outside + " al buit");
            if (outside > 0 || shaded == 0) problems.Add(map.name + ": ombres " + shaded + ", al buit " + outside);

            yield return MapOverview("mapa-" + mode + number);
            if (shots != null && number == 1) yield return Shot("prop-" + mode); // de prop: murs, ombres i aigua

            // Matolls: amaguen de lluny, no de prop, i deixen d'amagar si dispares
            if (gen.BushMap == null) problems.Add(map.name + ": no té matolls");
            else
            {
                Vector2 bush = Vector2.zero;
                foreach (var cell in gen.BushMap.cellBounds.allPositionsWithin) if (gen.HasBush(cell)) { bush = gen.ground.GetCellCenterWorld(cell); break; }
                bool far = match.Concealed(bush + Vector2.right * 6f, 9999, bush), near = match.Concealed(bush + Vector2.right * 1.5f, 9999, bush);
                match.NoteShot(9999);
                bool afterShot = match.Concealed(bush + Vector2.right * 6f, 9999, bush);
                if (!far || near || afterShot) problems.Add(map.name + ": matolls (lluny " + far + ", prop " + near + ", després de disparar " + afterShot + ")");
            }

            // Agafar un potenciador de velocitat o de mal
            var power = map.items.FirstOrDefault(i => i.z != 0);
            if (hero != null && match.Local.alive && map.items.Any(i => i.z != 0))
            {
                Vector2 at = PvpMatch.World(new Vector2Int(power.x, power.y));
                float until = Time.time + 2f; bool got = false;
                while (Time.time < until && !got && match.Local.alive)
                {
                    hero.transform.position = at; var body = hero.GetComponent<Rigidbody2D>(); if (body != null) body.position = at;
                    got = match.Local.fast || match.Local.strong || match.Local.shield > 0;
                    yield return null;
                }
                if (!got && match.Local.alive) problems.Add(map.name + ": no s'agafa el potenciador");
            }

            // Els bots es mouen
            var ids = s.Players.Values.Where(p => p.bot).Select(p => p.id).ToList();
            var last = new Dictionary<int, Vector2>(); var walked = ids.ToDictionary(i => i, i => 0f);
            for (float end = Time.time + 9f; Time.time < end && match.State == PvpMatch.Phase.Playing;)
            {
                foreach (int id in ids)
                    if (match.TryPosition(id, out var p)) { if (last.TryGetValue(id, out var q) && Vector2.Distance(p, q) < 2f) walked[id] += Vector2.Distance(p, q); last[id] = p; }
                yield return null;
            }
            foreach (int id in ids)
                if (walked[id] < 6f && match.Fighters.TryGetValue(id, out var lazy))
                    Log("AVÍS: " + map.name + " · bot quasi quiet " + id + " · viu " + lazy.alive + " vida " + lazy.health + " · a " + (last.TryGetValue(id, out var at) ? gen.ground.WorldToCell(at).ToString() : "?"));
            if (walked.Values.Count(v => v > 6f) < 2) problems.Add(map.name + ": bots quiets (" + string.Join(", ", walked.Values.Select(v => v.ToString("0"))) + ")");
            Log("OK: provat " + map.name + " · camí dels bots " + string.Join(", ", walked.Values.Select(v => v.ToString("0"))) + " · trets " + match.Bots.ShotsFired);
            s.BackToLobby();
            yield return WaitFor(() => Scene == "Lobby" && !PvpMatch.Active, 15, "tornada al lobby");
            yield return new WaitForSecondsRealtime(1f);
            if (number < count) { s.OpenTeamSelect(); yield return new WaitForSecondsRealtime(.3f); }
        }
        foreach (var problem in problems) Log("PROBLEMA: " + problem);
        s.Leave(null);
        if (!Expect(problems.Count == 0, "mapes " + first + " a " + count + " sense problemes")) yield break;
        Pass();
    }
}
