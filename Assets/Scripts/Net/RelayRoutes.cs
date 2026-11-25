using System;
using System.IO;
using System.Linq;
using UnityEngine;

public static class RelayRoutes
{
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
