using System.Collections.Generic;
using System.IO;
using UnityEngine;

// v1.7: abans d'una partida PvP es trien els EQUIPS i el MAPA, i l'amfitrió pot posar BOTS.
// Els bots són jugadors sense connexió: ixen a la llista i es veuen com qualsevol altre; els mou l'amfitrió.
public partial class NetSession
{
    public bool ChoosingTeams { get; private set; }
    public int PvpMapChoice { get; private set; }   // 0 = a l'atzar
    public int PvpMapPlayed { get; private set; }   // 1..N durant la partida
    const int MaxBots = 7;

    void ResetPvpLobby() { ChoosingTeams = false; PvpMapChoice = 0; PvpMapPlayed = 0; }

    void WritePvpLobby(BinaryWriter w) { w.Write(ChoosingTeams); w.Write((byte)PvpMapChoice); }
    void ReadPvpLobby(BinaryReader r) { ChoosingTeams = r.ReadBoolean(); PvpMapChoice = r.ReadByte(); }

    // El botó COMENÇAR en un mode PvP obri la tria d'equips (abans del compte enrere)
    public void OpenTeamSelect()
    {
        if (role != Role.Host || Room.phase != RoomPhase.Lobby || !RoomModes.IsPvp(Room.mode)) return;
        ChoosingTeams = true;
        BalanceNewPlayers();
        roomDirty = true;
    }

    public void CloseTeamSelect()
    {
        if (role != Role.Host) return;
        ChoosingTeams = false;
        roomDirty = true;
    }

    public void ChooseMap(int number)
    {
        if (role != Role.Host || !RoomModes.IsPvp(Room.mode)) return;
        PvpMapChoice = Mathf.Clamp(number, 0, PvpArena.MapCount(Room.mode));
        roomDirty = true;
    }

    public void CycleMap(int direction)
    {
        if (role != Role.Host || !RoomModes.IsPvp(Room.mode)) return;
        int options = PvpArena.MapCount(Room.mode) + 1;
        PvpMapChoice = (PvpMapChoice + direction + options) % options;
        roomDirty = true;
    }

    int TeamSize(int team)
    {
        int n = 0;
        foreach (var p in Players.Values) if (p.team == team) n++;
        return n;
    }

    // Si algun equip està buit, reparteix alternant per ordre d'entrada
    void BalanceNewPlayers()
    {
        if (Room.mode == RoomMode.BattleRoyale || (TeamSize(0) > 0 && TeamSize(1) > 0)) return;
        var ids = new List<int>(Players.Keys);
        ids.Sort();
        for (int i = 0; i < ids.Count; i++) Players[ids[i]].team = i % 2;
    }

    // Avís de la partida a tots (qui elimina qui, captures...), sense que semble que ho escriu l'amfitrió
    public void Announce(string text) { if (role == Role.Host) AddSystem(text, true); }

    public int SmallerTeam() => TeamSize(0) <= TeamSize(1) ? 0 : 1;

    // L'amfitrió pot moure qualsevol; cada jugador es pot canviar a si mateix
    public void SetTeam(int playerId, int team)
    {
        team = Mathf.Clamp(team, 0, 1);
        if (role == Role.Client)
        {
            if (playerId == LocalId) hostLink?.Send(NetProtocol.Frame(Msg.TeamReq, w => w.Write((byte)team)));
            return;
        }
        if (role != Role.Host || Room.phase != RoomPhase.Lobby || !Players.TryGetValue(playerId, out var player)) return;
        player.team = team;
        roomDirty = true;
    }

    public int BotCount
    {
        get { int n = 0; foreach (var p in Players.Values) if (p.bot) n++; return n; }
    }

    public int HumanCount => Players.Count - BotCount;

    public NetPlayer AddBot(int team)
    {
        if (role != Role.Host || Room.phase != RoomPhase.Lobby || !RoomModes.IsPvp(Room.mode)) return null;
        if (Players.Count >= 8 || BotCount >= MaxBots) return null;
        int number = 1;
        bool Taken(string n) { foreach (var p in Players.Values) if (p.name == n) return true; return false; }
        while (Taken("Bot " + number)) number++;
        // Cada bot es vestix a la seua manera: moltes vegades sense res, i com més rara és una cosa, menys ix
        var bot = new NetPlayer { id = nextId++, name = "Bot " + number, ready = true, bot = true, team = Mathf.Clamp(team, 0, 1),
            skin = BotCosmetic(CosmeticKind.Skins, BotPlainSkin), hat = BotCosmetic(CosmeticKind.Hats, BotNoHat), trail = BotCosmetic(CosmeticKind.Trails, BotNoTrail) };
        Players[bot.id] = bot;
        if (Players.Count > Room.maxPlayers) Room.maxPlayers = Players.Count;
        roomDirty = true;
        return bot;
    }

    // Probabilitat de no portar res en cada cosa, i pes de cada qualitat quan en porta
    public const float BotPlainSkin = .4f, BotNoHat = .35f, BotNoTrail = .55f;
    static readonly (ChestRarity quality, int weight)[] BotWeights =
    {
        (ChestRarity.Comu, 40), (ChestRarity.PocComu, 28), (ChestRarity.Rar, 18), (ChestRarity.Epic, 10), (ChestRarity.Llegendari, 4)
    };

    public static int BotCosmetic(CosmeticKind kind, float none)
    {
        if (UnityEngine.Random.value < none) return 0;
        var byQuality = new Dictionary<ChestRarity, List<int>>();
        for (int i = 1; i < CosmeticStore.Count(kind); i++)
        {
            if (CosmeticStore.IsExclusive(kind, i)) continue;
            var quality = CosmeticStore.Quality(kind, i);
            if (!byQuality.TryGetValue(quality, out var list)) byQuality[quality] = list = new List<int>();
            list.Add(i);
        }
        int total = 0;
        foreach (var entry in BotWeights) if (byQuality.ContainsKey(entry.quality)) total += entry.weight;
        if (total == 0) return 0;
        int roll = UnityEngine.Random.Range(0, total);
        foreach (var entry in BotWeights)
        {
            if (!byQuality.TryGetValue(entry.quality, out var list)) continue;
            if ((roll -= entry.weight) < 0) return list[UnityEngine.Random.Range(0, list.Count)];
        }
        return 0;
    }

    public void RemoveBot(int id)
    {
        if (role != Role.Host || Room.phase != RoomPhase.Lobby || !Players.TryGetValue(id, out var player) || !player.bot) return;
        Players.Remove(id);
        roomDirty = true;
    }

    void RemoveAllBots()
    {
        var ids = new List<int>();
        foreach (var p in Players.Values) if (p.bot) ids.Add(p.id);
        foreach (int id in ids) Players.Remove(id);
        if (ids.Count > 0) roomDirty = true;
    }

    // Quan entra una persona i la sala està plena de bots, en deixa el lloc un
    void MakeRoomForHuman()
    {
        if (Players.Count < Room.maxPlayers) return;
        int newest = 0;
        foreach (var p in Players.Values) if (p.bot && p.id > newest) newest = p.id;
        if (newest > 0) Players.Remove(newest);
    }
}
