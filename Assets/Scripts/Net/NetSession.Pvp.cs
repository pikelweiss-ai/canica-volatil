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

    void ResetPvpLobby() { ChoosingTeams = false; PvpMapChoice = 0; PvpMapPlayed = 0; DuelPicks = DuelDefault; DuelSuggest = 0; }

    void WritePvpLobby(BinaryWriter w) { w.Write(ChoosingTeams); w.Write((byte)PvpMapChoice); w.Write((ushort)DuelPicks); w.Write((ushort)DuelSuggest); }
    void ReadPvpLobby(BinaryReader r) { ChoosingTeams = r.ReadBoolean(); PvpMapChoice = r.ReadByte(); DuelPicks = r.ReadUInt16(); DuelSuggest = r.ReadUInt16(); }

    // ---------- 1 contra 1 (v1.7.1, versió primerenca) ----------
    // L'amfitrió tria les armes de la partida (fins a 4). Qui no és l'amfitrió en pot SUGGERIR: ho veu l'amfitrió, que decidix.
    public static readonly string[] DuelPool =
    {
        "Pistola", "Revolver", "Escopeta", "AK47", "SMG", "Sniper", "ArcLlum", "Ballesta",
        "BallestaCristall", "Laser", "Shuriken", "DiscCometa", "SabreCorall", "EspasaVidre", "MartellOrbital", "Llancagranades"
    };
    public const int DuelMaxPicks = 4;
    const int DuelDefault = (1 << 0) | (1 << 2) | (1 << 12); // Pistola, Escopeta i Sabre corall
    public int DuelPicks { get; private set; } = DuelDefault;
    public int DuelSuggest { get; private set; }

    // v1.7.1: les armes es trien dins de la partida, a la preparació d'abans de la ronda 1 (o al lobby, si es toca)
    bool DuelPickOpen => Room.phase == RoomPhase.Lobby || (PvpMatch.Instance != null && PvpMatch.Instance.Prep);
    // Els clients reben les armes triades dins de l'estat de la partida
    internal void ApplyDuelMatchState(int picks, int suggest) { DuelPicks = picks; DuelSuggest = suggest; }

    public static int BitCount(int bits) { int n = 0; while (bits != 0) { n += bits & 1; bits >>= 1; } return n; }

    public string[] DuelLoadout
    {
        get
        {
            var names = new List<string>();
            for (int i = 0; i < DuelPool.Length && names.Count < DuelMaxPicks; i++)
                if ((DuelPicks & (1 << i)) != 0) names.Add(DuelPool[i]);
            if (names.Count == 0) names.Add("Pistola");
            return names.ToArray();
        }
    }

    // Amfitrió: posa o lleva una arma de la partida (mínim 1, màxim 4)
    public void ToggleDuelPick(int index)
    {
        if (role != Role.Host || !DuelPickOpen || index < 0 || index >= DuelPool.Length) return;
        int next = DuelPicks ^ (1 << index);
        if (BitCount(next) < 1 || BitCount(next) > DuelMaxPicks) return;
        DuelPicks = next;
        roomDirty = true;
    }

    // L'altre jugador suggerix (o retira el suggeriment d')una arma
    public void ToggleDuelSuggestion(int index)
    {
        if (index < 0 || index >= DuelPool.Length) return;
        if (role == Role.Client) hostLink?.Send(NetProtocol.Frame(Msg.DuelPick, w => w.Write((byte)index)));
    }

    void HostDuelSuggestion(int index)
    {
        if (role != Role.Host || !DuelPickOpen || Room.mode != RoomMode.Duel || index < 0 || index >= DuelPool.Length) return;
        DuelSuggest ^= 1 << index;
        roomDirty = true;
    }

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
        if (Room.mode == RoomMode.Duel && Players.Count >= 2) return null; // 1 contra 1: només dos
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
        if (Room.mode == RoomMode.Duel && Players.Count >= 2) { RemoveAllBots(); return; } // el rival humà pren el lloc del bot
        if (Players.Count < Room.maxPlayers) return;
        int newest = 0;
        foreach (var p in Players.Values) if (p.bot && p.id > newest) newest = p.id;
        if (newest > 0) Players.Remove(newest);
    }
}

// v1.7.1: triar al lobby un dels teus mapes del Creador com a mapa de la sala
public partial class NetSession
{
    public string CustomMapName => customMapName;

    public bool SetCustomMapFromStore(string fileName, out string error)
    {
        error = null;
        if (role != Role.Host || Room.phase != RoomPhase.Lobby) { error = "Només l'amfitrió pot triar el mapa, i abans de començar."; return false; }
        if (!MapStore.Load(fileName, out var data, out error)) return false;
        if (!MapStore.ValidateForPlay(data, out error)) return false;
        if (!MapShare160.Encode(data, out var code, out error)) return false;
        customMapName = fileName; customMapData = data; customMapCode = code;
        if (Room.mode != RoomMode.CustomMap) SetMode(RoomMode.CustomMap);
        else roomDirty = true;
        return true;
    }
}
