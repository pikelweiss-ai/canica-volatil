using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// v1.7.1 (mapes nous, 2a tanda): recorre TOTS els mapes de 1 contra 1 dins del joc de veritat amb un bot rival.
//   -canicaBot mapsduel172 -botExpect <primer mapa, 1 per a tots>
public partial class NetBot
{
    IEnumerator MapsDuel172()
    {
        yield return HostRoom170(RoomMode.Duel);
        if (failed) yield break;
        var s = NetSession.Instance;
        s.OpenTeamSelect();
        s.AddBot(1);
        yield return new WaitForSecondsRealtime(.8f);
        int count = PvpArena.MapCount(RoomMode.Duel);
        if (!Expect(count >= 5, count + " mapes de 1 contra 1")) yield break;
        var problems = new List<string>();
        int first = expect >= 1 && expect <= count ? expect : 1;
        for (int number = first; number <= count && !failed; number++)
        {
            s.ChooseMap(number); s.CloseTeamSelect(); s.StartCountdown();
            yield return WaitFor(() => PvpMatch.Instance != null && PvpMatch.Instance.Prep && PvpMatch.Instance.State == PvpMatch.Phase.Countdown, 40, "preparació del mapa " + number);
            if (failed) yield break;
            var match = PvpMatch.Instance;
            match.StartDuel();
            yield return WaitFor(() => match.State == PvpMatch.Phase.Playing, 40, "mapa " + number + " en joc");
            if (failed) yield break;
            var map = PvpArena.Current; var gen = DungeonGenerator.Instance;
            yield return new WaitForSeconds(.5f);
            if (PvpMaps.Preview(map) == null) problems.Add(map.name + ": falta la miniatura");

            int holes = 0, uncovered = 0;
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    if (!gen.ground.HasTile(cell) && !gen.walls.HasTile(cell)) holes++;
                    if (map.objects[y][x] != '.' && !gen.ground.HasTile(cell)) uncovered++;
                }
            if (holes > 0 || uncovered > 0) problems.Add(map.name + ": " + holes + " caselles buides, " + uncovered + " adorns sense terra");

            var marks = new List<Vector2Int>(map.spawnsBlue);
            marks.AddRange(map.spawnsRed); marks.AddRange(map.items.Select(i => new Vector2Int(i.x, i.y)));
            int stuck = marks.Count(c => !TileNav.CircleFree(PvpMatch.World(c), .3f));
            if (stuck > 0) problems.Add(map.name + ": " + stuck + " marques tapades");
            var hero = FindFirstObjectByType<PlayerHealth>();
            if (hero != null && !TileNav.CircleFree(hero.transform.position, .28f)) problems.Add(map.name + ": el jugador naix dins d'un obstacle");

            int wet = 0, otherLiquid = 0;
            if (gen.liquid != null) foreach (var cell in gen.liquid.cellBounds.allPositionsWithin)
                if (gen.liquid.HasTile(cell)) { if (gen.IsOriginalWater(gen.liquid.GetTile(cell))) wet++; else otherLiquid++; }
            if (otherLiquid > 0) problems.Add(map.name + ": " + otherLiquid + " caselles d'aigua sense els dibuixos originals");
            int outside = VoidShadows(gen, out int shaded);
            Log("OK: " + map.name + " · terra a totes les caselles · aigua original " + wet + " · " + shaded + " ombres de paret, " + outside + " al buit");
            if (outside > 0 || shaded == 0) problems.Add(map.name + ": ombres " + shaded + ", al buit " + outside);

            yield return MapOverview("mapa-duel" + number);

            // El bot rival es mou pel mapa
            var ids = s.Players.Values.Where(p => p.bot).Select(p => p.id).ToList();
            var last = new Dictionary<int, Vector2>(); var walked = ids.ToDictionary(i => i, i => 0f);
            for (float end = Time.time + 9f; Time.time < end && match.State == PvpMatch.Phase.Playing;)
            {
                foreach (int id in ids)
                    if (match.TryPosition(id, out var p)) { if (last.TryGetValue(id, out var q) && Vector2.Distance(p, q) < 2f) walked[id] += Vector2.Distance(p, q); last[id] = p; }
                yield return null;
            }
            if (walked.Values.All(v => v < 6f)) problems.Add(map.name + ": el bot no es mou (" + string.Join(", ", walked.Values.Select(v => v.ToString("0"))) + ")");
            Log("OK: provat " + map.name + " · camí del bot " + string.Join(", ", walked.Values.Select(v => v.ToString("0"))));
            s.BackToLobby();
            yield return WaitFor(() => Scene == "Lobby" && !PvpMatch.Active, 15, "tornada al lobby");
            yield return new WaitForSecondsRealtime(1f);
            if (number < count) { s.OpenTeamSelect(); yield return new WaitForSecondsRealtime(.3f); }
        }
        foreach (var problem in problems) Log("PROBLEMA: " + problem);
        s.Leave(null);
        if (!Expect(problems.Count == 0, "mapes de 1 contra 1 " + first + " a " + count + " sense problemes")) yield break;
        Pass();
    }
}
