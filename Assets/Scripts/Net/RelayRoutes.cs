using System;
using System.IO;
using System.Linq;
using UnityEngine;

// V3: com es connecta una sala d'Internet. Es tria al navegador de sales i es desa a PlayerPrefs.
// Auto: relay (443) si n'hi ha cap configurat i, si falla, túnel Bore + directori (amb UPnP directe si el router ho permet).
// Tunnel: sempre Bore + directori, encara que hi haja relay desat.
// Relay: només el relay WSS/TCP configurat.
// Direct: sense intermediaris: UPnP obri el port al router i es comparteix IP pública:port (no surt a cap llista).
public enum NetMethod { Auto, Tunnel, Relay, Direct }

public static class NetMethods
{
    public const string PrefKey = "Net_Method";
    public static NetMethod? Override; // bots i proves

    public static NetMethod Current
    {
        get
        {
            if (Override.HasValue) return Override.Value;
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-canicaMethod");
            if (index >= 0 && index + 1 < args.Length && TryParse(args[index + 1], out var fromArgs)) return fromArgs;
            return TryParse(PlayerPrefs.GetString(PrefKey, "auto"), out var saved) ? saved : NetMethod.Auto;
        }
        set
        {
            if (Override.HasValue) { Override = value; return; }
            PlayerPrefs.SetString(PrefKey, value.ToString().ToLowerInvariant());
            PlayerPrefs.Save();
        }
    }

    public static bool TryParse(string text, out NetMethod method)
    {
        switch ((text ?? "").Trim().ToLowerInvariant())
        {
            case "auto": case "automatic": method = NetMethod.Auto; return true;
            case "tunnel": case "tunel": case "bore": method = NetMethod.Tunnel; return true;
            case "relay": method = NetMethod.Relay; return true;
            case "direct": case "directe": case "upnp": method = NetMethod.Direct; return true;
        }
        method = NetMethod.Auto;
        return false;
    }

    public static string Label(NetMethod m) => m switch
    {
        NetMethod.Tunnel => "TÚNEL (BORE)",
        NetMethod.Relay => "RELAY",
        NetMethod.Direct => "DIRECTE",
        _ => "AUTOMÀTIC",
    };

    public static string Help(NetMethod m) => m switch
    {
        NetMethod.Tunnel => "Túnel bore.pub + llista ntfy.sh. Funciona a casa; a Batoi està bloquejat.",
        NetMethod.Relay => HasRelay ? "Només el relay desat (WSS pel 443)." : "Cal desar l'adreça del relay (wss://.../canica) a SERVIDOR.",
        NetMethod.Direct => "Sense intermediaris: UPnP obri el port del router. Comparteix IP:port; no surt a la llista.",
        _ => HasRelay ? "Primer el relay (443); si falla, el túnel Bore." : "Túnel Bore (no hi ha relay desat). Si el router ho permet, connexió directa.",
    };

    public static bool HasRelay => RelayRoutes.TryParse(NetSession.ServerAddress, out _, out _);
    // Passa pel relay abans que pel túnel?
    public static bool TriesRelay => Current == NetMethod.Relay || (Current == NetMethod.Auto && HasRelay);
    // Pot caure al túnel/directori públic?
    public static bool TriesTunnel => Current == NetMethod.Tunnel || Current == NetMethod.Auto;
}

public static class RelayRoutes
{
    // Adreces d'exemple de les guies que no s'han de provar (V3: un intent amb «wss://domini-real» va fallar per DNS a Batoi)
    static readonly string[] Placeholders = { "domini", "domini-real", "domini-del-relay", "xxxx.trycloudflare.com", "example.com", "exemple.com" };

    public static bool IsPlaceholder(string address, out string host)
    {
        host = null;
        foreach (string entry in (address ?? "").Split(','))
        {
            string value = entry.Trim();
            if (value.Length == 0) continue;
            string h = Uri.TryCreate(value, UriKind.Absolute, out var uri) ? uri.Host : value.Split(':')[0];
            h = h.ToLowerInvariant();
            if (Placeholders.Contains(h) || h.StartsWith("domini")) { host = h; return true; }
        }
        return false;
    }

    public static string CommandLine
    {
        get
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-canicaRelay");
            if (index >= 0 && index + 1 < args.Length) return args[index + 1].Trim();
            return null;
        }
    }

    static bool IsWebSocket(string value, out Uri uri)
    {
        return Uri.TryCreate(value.Trim(), UriKind.Absolute, out uri) &&
            (uri.Scheme == "wss" || (uri.Scheme == "ws" && uri.IsLoopback)) &&
            uri.UserInfo.Length == 0 && uri.Query.Length == 0 && uri.Fragment.Length == 0 && uri.Port > 0;
    }

    public static string Bundled => Resources.Load<TextAsset>("CanicaRelayRoutes")?.text.Trim() ?? "";

    public static bool TryParse(string address, out string host, out int port)
    {
        var entries = (address ?? "").Split(',');
        if (entries.Length <= 6 && entries.All(entry => IsWebSocket(entry, out _)))
        {
            IsWebSocket(entries[0], out var uri);
            host = uri.Host;
            port = uri.Port;
            return true;
        }
        return NetProtocol.TryParseEndpoint(address, NetProtocol.RelayPort, out host, out port) &&
            Uri.CheckHostName(host) != UriHostNameType.Unknown;
    }

    // Alternative URLs must reach the same relay and directory.
    public static TcpLink Connect(string address, string operation)
    {
        if (IsPlaceholder(address, out var example))
            throw new IOException("«" + example + "» és una adreça d'exemple de la guia: posa l'adreça real del relay.");
        if (!TryParse(address, out var host, out var port))
            throw new IOException("Adreca de relay no valida.");
        var entries = address.Split(',');
        if (!IsWebSocket(entries[0], out _))
        {
            string destination = host + ":" + port;
            Log(operation, destination, "connexio TCP");
            try { return TcpLink.Connect(host, port, 4000); }
            catch (Exception error)
            {
                Log(operation, destination, error.GetType().Name + ": " + error.Message);
                throw;
            }
        }

        var failures = new System.Collections.Generic.List<string>();
        foreach (string entry in entries.Distinct())
        {
            IsWebSocket(entry, out var uri);
            string destination = uri.GetLeftPart(UriPartial.Authority);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                Log(operation, destination, "connexio " + uri.Scheme);
                var link = TcpLink.ConnectWebSocket(uri, 4000);
                Log(operation, destination, $"connexio establida en {watch.ElapsedMilliseconds} ms");
                return link;
            }
            catch (Exception error)
            {
                string cause = error is OperationCanceledException ? "temps esgotat" :
                    error.GetBaseException().GetType().Name + ": " + error.GetBaseException().Message;
                Log(operation, destination, $"{watch.ElapsedMilliseconds} ms - {cause}");
                failures.Add(destination + " (" + cause + ")");
            }
        }
        throw new IOException(string.Join("; ", failures));
    }

    public static void Log(string operation, string destination, string result)
    {
        Debug.Log($"[Relay] {DateTimeOffset.UtcNow:O} {GameVersion.Package} protocol={NetProtocol.Version} etapa={operation} desti={destination} - {result}");
    }
}
