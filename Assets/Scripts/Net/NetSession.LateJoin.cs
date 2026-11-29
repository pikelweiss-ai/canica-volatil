using System;
using System.Collections.Generic;
using UnityEngine;

// v1.7: entrar a una partida ja començada.
//
//  1) Qui NO ha estat mai en eixa partida es queda en espera i l'amfitrió tria ACCEPTAR o REBUTJAR.
//  2) Qui ja hi era i torna (eixida o desconnexió) entra sense demanar permís.
//  3) En els dos casos entra MORT (espectador) i reapareix quan s'acaba la sala, al costat d'un company.
//  4) Cada jugador nou suma un cofre al pis següent (vegeu NetCoop.LateJoin.cs).
public partial class NetSession
{
    public const float ApprovalTime = 60f;
    const byte JoinWaiting = 0, JoinStart = 1, JoinDead = 2;

    public class JoinRequest
    {
        public int ticket;
        public string name;
        public float expires;
        internal Peer peer;
        internal int skin, hat, trail;
        internal string key;
        internal float nextKeepAlive;
    }

    readonly List<JoinRequest> joinRequests = new List<JoinRequest>();
    readonly HashSet<string> runMembers = new HashSet<string>();      // qui ha estat en la partida en curs
    readonly Dictionary<int, string> memberKeys = new Dictionary<int, string>();
    readonly HashSet<int> arriving = new HashSet<int>();             // acceptats que encara carreguen l'escena
    int nextTicket = 1;
    public IReadOnlyList<JoinRequest> JoinRequests => joinRequests;
    public bool JoinedAsLate { get; private set; }                   // client: encara ha d'entrar com a mort

    // Identificador d'aquest PC (no és cap dada personal: és un número a l'atzar que es queda en les preferències)
    static string clientId;
    public static string ClientId
    {
        get
        {
            if (clientId != null) return clientId;
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-canicaClientId") return clientId = args[i + 1];
            clientId = PlayerPrefs.GetString("Net_ClientId", "");
            if (clientId.Length == 0)
            {
                clientId = Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString("Net_ClientId", clientId); PlayerPrefs.Save();
            }
            return clientId;
        }
    }

    static string MemberKey(string id, string name) => (id ?? "") + "|" + (name ?? "").ToLowerInvariant();

    void ResetLateJoin()
    {
        joinRequests.Clear(); runMembers.Clear(); memberKeys.Clear(); arriving.Clear();
        JoinedAsLate = false;
    }

    // L'amfitrió comença una partida: els que hi són ja en formen part
    void RememberMembers()
    {
        runMembers.Clear(); arriving.Clear();
        foreach (var id in Players.Keys)
            if (memberKeys.TryGetValue(id, out var key)) runMembers.Add(key);
        NetCoop.ResetLateChests();
    }

    // El crida HandleFromPeer quan la partida ja ha començat i la resta de comprovacions han passat
    void HandleLateHello(Peer p, string name, string key, int skin, int hat, int trail)
    {
        if (runMembers.Contains(key))
        {
            AcceptLate(p, name, key, skin, hat, trail, returning: true);
            return;
        }
        var request = new JoinRequest
        {
            ticket = nextTicket++, name = name, peer = p, key = key, skin = skin, hat = hat, trail = trail,
            expires = Time.realtimeSinceStartup + ApprovalTime
        };
        joinRequests.Add(request);
        p.pending = true;
        AddSystem(name + " vol unir-se a la partida.", false);
        JoinRequestUI.Ensure();
        Changed?.Invoke();
    }

    public void AnswerJoin(int ticket, bool accept)
    {
        if (role != Role.Host) return;
        var request = joinRequests.Find(q => q.ticket == ticket);
        if (request == null) return;
        joinRequests.Remove(request);
        if (!peers.Contains(request.peer)) return;
        if (!accept) { RejectPeer(request.peer, "L'amfitrió no t'ha deixat entrar a la partida."); return; }
        if (Players.Count >= Room.maxPlayers) { RejectPeer(request.peer, "La sala està plena."); return; }
        AcceptLate(request.peer, request.name, request.key, request.skin, request.hat, request.trail, returning: false);
    }

    void RejectPeer(Peer p, string reason)
    {
        p.link.Send(NetProtocol.Frame(Msg.Reject, w => { w.Write(reason); w.Write((byte)4); w.Write(Room.code); }));
        peers.Remove(p);
        StartCoroutine(CloseLater(p.link));
    }

    void AcceptLate(Peer p, string name, string key, int skin, int hat, int trail, bool returning)
    {
        // Si l'amfitrió encara no s'havia adonat que s'havia desconnectat, fora la connexió vella (res duplicat)
        foreach (var old in peers.ToArray())
            if (old != p && old.player != null && memberKeys.TryGetValue(old.player.id, out var k) && k == key) RemovePeer(old, false);

        p.pending = false;
        name = UniqueName(name);
        var pl = new NetPlayer { id = nextId++, name = name, skin = skin, hat = hat, trail = trail };
        p.player = pl; p.lastSeen = Time.realtimeSinceStartup;
        Players[pl.id] = pl;
        memberKeys[pl.id] = key;
        runMembers.Add(key);
        arriving.Add(pl.id);
        p.link.Send(NetProtocol.Frame(Msg.Welcome, w => { w.Write(pl.id); w.Write(true); }));
        foreach (var line in Chat) { if (line.localOnly) continue; var l = line; p.link.Send(NetProtocol.Frame(Msg.ChatOut, w => { w.Write(l.from); w.Write(l.name); w.Write(l.text); })); }
        p.link.Send(RoomFrame());
        p.link.Send(NetProtocol.Frame(Msg.JoinSpectate, w =>
        {
            w.Write(JoinStart); w.Write((byte)Room.mode); w.Write(Seed);
            w.Write(RunState.Floor); w.Write(RunState.FloorVisit); w.Write(RunState.ArrivalDirection);
            if (Room.mode == RoomMode.CustomMap) w.Write(customMapCode);
        }));
        if (!returning && Room.mode != RoomMode.FreeMap) NetCoop.OweLateChest();
        AddSystem(name + (returning ? " ha tornat a la partida." : " s'ha unit a la partida."), true);
        roomDirty = true;
    }

    // L'amfitrió: l'escena del jugador que arriba ja està carregada
    public void LateArrivalReady(int playerId)
    {
        if (!arriving.Remove(playerId)) return;
        if (Room.mode == RoomMode.FreeMap) return; // al mapa lliure no hi ha morts que esperar
        if (!NetCoop.MarkLateDead(playerId)) return;
        SendTo(playerId, NetProtocol.Frame(Msg.JoinSpectate, w => w.Write(JoinDead)));
    }

    void LateJoinUpdate(float now)
    {
        for (int i = joinRequests.Count - 1; i >= 0; i--)
        {
            var q = joinRequests[i];
            if (!peers.Contains(q.peer) || !q.peer.link.Connected) { joinRequests.RemoveAt(i); Changed?.Invoke(); continue; }
            if (Room.phase != RoomPhase.InGame) { joinRequests.RemoveAt(i); RejectPeer(q.peer, "La partida s'ha acabat. Torna a entrar al lobby."); continue; }
            if (now > q.expires) { joinRequests.RemoveAt(i); RejectPeer(q.peer, "L'amfitrió no ha contestat."); continue; }
            if (now >= q.nextKeepAlive)
            {   // perquè el que espera no crega que s'ha perdut la connexió
                q.nextKeepAlive = now + 2f;
                q.peer.link.Send(NetProtocol.Frame(Msg.JoinSpectate, w => w.Write(JoinWaiting)));
            }
        }
    }

    bool waitingToastShown;
    void HandleJoinSpectate(System.IO.BinaryReader r)
    {
        byte stage = r.ReadByte();
        if (stage == JoinWaiting)
        {
            if (!waitingToastShown) { waitingToastShown = true; NetToast.Show("La partida ja ha començat. Esperant que l'amfitrió t'autoritze...", 8f); }
            return;
        }
        waitingToastShown = false;
        if (stage == JoinDead) { NetCoop.BecomeLateSpectator(); JoinedAsLate = false; return; }
        int mode = r.ReadByte(); int seed = r.ReadInt32();
        int floor = r.ReadInt32(), visit = r.ReadInt32(), arrival = r.ReadInt32();
        Room.mode = (RoomMode)mode; Seed = seed; Room.phase = RoomPhase.InGame;
        customMapData = null; customMapCode = null;
        if (Room.mode == RoomMode.CustomMap)
        {
            string code = r.ReadString();
            if (!MapShare160.Decode(code, out customMapData, out var error)) { Disconnected("No s'ha pogut rebre el mapa de l'amfitrió: " + error); return; }
            customMapCode = code;
        }
        JoinedAsLate = Room.mode != RoomMode.FreeMap;
        EnterGame(floor, visit, arrival);
    }
}
