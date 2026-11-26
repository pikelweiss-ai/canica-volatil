using System.Collections;

// V3: prova del descobriment automàtic del relay (validació i lectura del tema de ntfy), sense xarxa.
public partial class NetBot
{
    IEnumerator RelayDisc162()
    {
        yield return null;
        bool Check(bool condition, string label)
        {
            if (!condition) { Fail(label); return false; }
            Ok(label);
            return true;
        }
        string NtfyLine(long time, string relay, bool closed = false) =>
            "{\"event\":\"message\",\"time\":" + time + ",\"message\":\"{\\\"relay\\\":\\\"" + relay + "\\\",\\\"closed\\\":" + (closed ? "true" : "false") + "}\"}";

        const string good = "wss://combining-ranging-tennessee.trycloudflare.com/canica";
        if (!Check(RelayDiscovery.IsValid(good), "adreça trycloudflare vàlida")) yield break;
        string[] bad =
        {
            "ws://combining-ranging-tennessee.trycloudflare.com/canica",       // sense TLS
            "wss://evil.example.com/canica",                                  // altre domini
            "wss://trycloudflare.com/canica",                                 // sense subdomini
            "wss://x.trycloudflare.com.evil.com/canica",                      // domini enganyós
            "wss://user@x.trycloudflare.com/canica",                          // usuari
            "wss://x.trycloudflare.com:8443/canica",                          // port estrany
            "wss://x.trycloudflare.com/altra",                                // altra ruta
            "wss://x.trycloudflare.com/canica?a=1",                           // paràmetres
            "", "no-es-una-url"
        };
        foreach (string url in bad)
            if (!Check(!RelayDiscovery.IsValid(url), "adreça rebutjada: " + (url.Length == 0 ? "(buida)" : url))) yield break;

        if (!Check(RelayDiscovery.Parse(NtfyLine(100, good)) == good, "missatge vàlid: es troba el relay")) yield break;
        if (!Check(RelayDiscovery.Parse(NtfyLine(100, good) + "\n" + NtfyLine(200, "", true)) == "", "l'últim missatge diu «tancat»: cap relay")) yield break;
        if (!Check(RelayDiscovery.Parse(NtfyLine(200, good) + "\n" + NtfyLine(100, "wss://evil.example.com/canica")) == good, "guanya el missatge més nou")) yield break;
        if (!Check(RelayDiscovery.Parse(NtfyLine(300, "wss://evil.example.com/canica")) == "", "l'adreça falsa més nova no s'accepta")) yield break;
        if (!Check(RelayDiscovery.Parse("{\"event\":\"open\"}\nbasura\n") == "" && RelayDiscovery.Parse(null) == "", "text buit o brossa: cap relay")) yield break;
        Pass();
    }
}
