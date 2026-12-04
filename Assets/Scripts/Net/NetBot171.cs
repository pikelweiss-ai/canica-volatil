using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;

// Prova del 1 contra 1 (v1.7.1), un sol procés amb un bot:  -canicaBot duel170
public partial class NetBot
{
    IEnumerator Duel170()
    {
        yield return HostRoom170(RoomMode.Duel);
        if (failed) yield break;
        var s = NetSession.Instance;
        yield return new WaitForSecondsRealtime(.8f);
        yield return Shot("lobby-host");
        s.OpenTeamSelect();
        s.AddBot(1);
        var second = s.AddBot(1);
        yield return new WaitForSecondsRealtime(.5f);
        if (!Expect(s.BotCount == 1 && second == null, "1 contra 1: només hi cap un rival (bot)")) yield break;
        if (!Expect(PvpArena.MapCount(RoomMode.Duel) >= 3, PvpArena.MapCount(RoomMode.Duel) + " mapes de 1 contra 1")) yield break;

        // Armes: per defecte tres; ara es trien DINS de la partida, a la preparació d'abans de la ronda 1
        if (!Expect(s.DuelLoadout.Length == 3, "armes per defecte: " + string.Join(", ", s.DuelLoadout))) yield break;

        s.CloseTeamSelect(); s.StartCountdown();
        yield return WaitFor(() => PvpMatch.Instance != null && PvpMatch.Instance.Prep && PvpMatch.Instance.State == PvpMatch.Phase.Countdown, 40, "preparació dins de la partida");
        if (failed) yield break;
        var match = PvpMatch.Instance;
        yield return new WaitForSeconds(1f);
        var prepUi = FindFirstObjectByType<DuelPrepUI>();
        if (!Expect(prepUi != null && prepUi.Visible, "el panell de preparació es veu dins de la partida")) yield break;
        yield return new WaitForSeconds(.6f);
        if (!Expect(match.ActiveOrbs > 0 && match.LootOn, "amb el loot posat hi ha potenciadors a terra (" + match.ActiveOrbs + ")")) yield break;
        s.ToggleDuelPick(5);                                     // Sniper
        s.ToggleDuelPick(7);                                     // Ballesta (la cinquena: no entra)
        if (!Expect(s.DuelLoadout.Length == 4 && s.DuelLoadout.Contains("Sniper") && !s.DuelLoadout.Contains("Ballesta"), "màxim 4 armes: " + string.Join(", ", s.DuelLoadout))) yield break;
        match.SetLoot(false);
        yield return new WaitForSeconds(.5f);
        yield return Shot("duel-preparacio");
        if (!Expect(!match.LootOn && match.ActiveOrbs == 0, "sense loot: cap potenciador a terra (" + match.ActiveOrbs + ")")) yield break;
        match.StartDuel();
        yield return WaitFor(() => match.State == PvpMatch.Phase.Playing, 40, "partida en joc");
        if (failed) yield break;
        var hero = FindFirstObjectByType<PlayerHealth>();
        // prova visual de la kippà: es posa a l'heroi (es treu el barret que porta i es torna a muntar el cosmètic)
        int kippaIndex = System.Array.FindIndex(CosmeticsDatabase.Instance.hats, h => h != null && h.name == "Kippà");
        var kippaView = hero.GetComponent<PlayerCosmetics>();
        if (kippaIndex > 0 && kippaView != null)
        {
            foreach (var child in hero.GetComponentsInChildren<Transform>(true).Where(t => t != hero.transform && t.name == "Barret").ToArray()) Destroy(child.gameObject);
            yield return null;
            kippaView.hatOverride = kippaIndex;
            typeof(PlayerCosmetics).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(kippaView, null);
            yield return new WaitForSeconds(.8f);
            yield return Shot("kippa");
        }
        yield return new WaitForSeconds(1.5f);
        if (!Expect(!match.Prep && prepUi != null && !prepUi.Visible, "la preparació es tanca en començar")) yield break;
        if (!Expect(match.ActiveOrbs == 0 && FindObjectsByType<HealPickup>(FindObjectsSortMode.None).Length == 0, "durant la ronda tampoc surt loot (" + match.ActiveOrbs + ")")) yield break;
        yield return new WaitForSeconds(.5f);
        var attack = hero.GetComponent<PlayerAttack>();
        var held = typeof(PlayerAttack).GetField("hotbarSlots", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(attack) as WeaponData[];
        if (!Expect(held != null && s.DuelLoadout.All(name => held.Any(w => w != null && w.name == name)), "tens les armes triades a la hotbar")) yield break;
        if (!Expect(match.Mode == RoomMode.Duel && match.Round == 1 && match.Score[0] == 0 && match.Score[1] == 0, "ronda 1, 0—0")) yield break;
        match.Bots.enabled = false;

        var damage = typeof(PvpMatch).GetMethod("Damage", BindingFlags.Instance | BindingFlags.NonPublic);
        var botId = s.Players.Values.First(p => p.bot).id;
        var mine = match.Fighters[s.LocalId]; var rival = match.Fighters[botId];
        // Ronda 1: guanyem
        damage.Invoke(match, new object[] { rival, 999, mine });
        if (!Expect(match.Score[mine.team] == 1 && match.Round == 2 && match.State == PvpMatch.Phase.Countdown, "guanyem la ronda 1: 1—0 i comença la 2 (" + match.State + ")")) yield break;
        if (!Expect(rival.alive && mine.alive && rival.health == PvpMatch.MaxHealth, "tots dos tornen amb tota la vida")) yield break;
        yield return WaitFor(() => match.State == PvpMatch.Phase.Playing, 10, "ronda 2 en joc");
        if (failed) yield break;
        // Ronda 2: guanya el rival
        damage.Invoke(match, new object[] { mine, 999, rival });
        if (!Expect(match.Score[rival.team] == 1 && match.Round == 3 && match.State == PvpMatch.Phase.Countdown, "guanya el rival la ronda 2: 1—1 i comença la 3")) yield break;
        yield return WaitFor(() => match.State == PvpMatch.Phase.Playing && match.Local.alive, 10, "ronda 3 en joc");
        if (failed) yield break;
        // Ronda 3: guanyem i s'acaba
        damage.Invoke(match, new object[] { rival, 999, mine });
        if (!Expect(match.State == PvpMatch.Phase.Ended && match.Winner == mine.team && match.Score[mine.team] == 2, "guanyem 2—1 i s'acaba la partida")) yield break;
        yield return new WaitForSeconds(.5f);
        if (!Expect(match.WinnerText().Contains("HAS GUANYAT"), "el missatge final: " + match.WinnerText().Replace("\n", " "))) yield break;
        yield return Shot("duel-final");

        s.BackToLobby();
        yield return WaitFor(() => Scene == "Lobby" && !PvpMatch.Active, 15, "tornada al lobby");
        s.Leave(null);
        Pass();
    }

    // «MAPA CREAT» del lobby: la llista dels teus mapes i triar-ne un.   -canicaBot picker170
    IEnumerator Picker170()
    {
        yield return HostRoom170(RoomMode.Dungeon);
        if (failed) yield break;
        var s = NetSession.Instance;
        const string testName = "Prova 171";
        var data = PvpMaps.ToMapData(PvpMaps.For(RoomMode.Duel)[0]);
        if (!Expect(MapStore.Save(data, testName, out var saveError), "mapa de prova guardat" + (saveError != null ? ": " + saveError : ""))) yield break;
        CustomMapPickerUI.Show(s);
        yield return new WaitForSecondsRealtime(.5f);
        bool listed = CustomMapPickerUI.Open && MapStore.List().Contains(testName);
        yield return Shot("mapa-creat-llista");
        bool chosen = s.SetCustomMapFromStore(testName, out var chooseError);
        bool inRoom = chosen && s.Room.mode == RoomMode.CustomMap && s.HasCustomMap && s.CustomMapName == testName;
        MapStore.Delete(testName);
        if (!Expect(listed, "la llista dels teus mapes s'obri i hi és el de prova")) yield break;
        if (!Expect(inRoom, "triar-ne un el posa com a mapa de la sala (mode MAPA CREAT)" + (chooseError != null ? ": " + chooseError : ""))) yield break;
        s.Leave(null);
        Pass();
    }
}
