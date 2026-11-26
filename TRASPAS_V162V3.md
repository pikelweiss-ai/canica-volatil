# Traspàs · Canica Volàtil 1.6.2 V3 (26/11/2026)

Branca `alpha/v1.6.2-v3`, creada des de `alpha/v1.6.2-v2` (`c0074be`). Versió `1.6.2-alpha-v3`, **protocol 29** (sense canvis: juga amb la V2).

Punt de partida: la guia del vault «Canica Volàtil - V2 vespra 26-11 (Windows)» amb les dades de Batoi del 26/11 (Bore bloquejat per destí, WSS pel 443 sí que passa, sense UDP ni UPnP, Cloudflare 7844 bloquejat).

## Què fa la V3

| Peça | Fitxers |
|---|---|
| Selector de mètode `Automàtic / Túnel / Relay / Directe` (PlayerPrefs `Net_Method`, `-canicaMethod`) | `Assets/Scripts/Net/RelayRoutes.cs` (`NetMethod`, `NetMethods`) |
| Llista, crear i entrar segons el mètode; Automàtic cau del relay al túnel; Directe = UPnP + IP pública:port | `Assets/Scripts/Net/NetSession.cs` (`ListRelay`, `HostRelay`, `HostTunnel`, `JoinByCode`) |
| Botó MÈTODE a la pestanya INTERNET i fila MÈTODE a CREAR SALA | `Assets/Scripts/Net/RoomBrowserUI.cs` |
| Lobby: «EN LÍNIA · túnel / relay / directe», COPIAR IP en directe | `Assets/Scripts/Net/LobbyRoomUI.cs` |
| Etapes als errors (connexió, directori, publicació, entrada) i logs `[Online]` amb el mètode | `NetSession.cs`, `RelayRoutes.cs` |
| Adreces d'exemple (`domini`, `domini-real`, `XXXX.trycloudflare.com`…) rebutjades | `RelayRoutes.IsPlaceholder` |
| LLEGIR corregit: sense `-nographics` a Linux, requisits, 7844 bloquejat a Batoi | `Tools/Net/RelayGateway/README.md` (es copia com a `LLEGIR.md`) |
| Empaquetat sense Node, amb el pont a part i SHA-256 | `Tools/Release/package-v3.sh` |
| Descobriment automàtic del relay (`RelayDiscovery`): `Iniciar-relay.bat` publica `wss://*.trycloudflare.com/canica` a ntfy (tema `canica-volatil-v3-relay`) i el joc el troba sol | `RelayRoutes.cs`, `NetSession.cs`, `Tools/Net/RelayGateway/start-relay.ps1` |
| Sales LAN visibles entre aules: anunci `lan` al directori del centre (tema derivat de la IP pública), llista LAN = UDP + centre, entrada pel codi | `NetCloud.cs` (`CentreEnabled`, `FetchCentre`, `CentreAnnounce`), `NetSession.cs` (`CentreHostTick`, `LanList`), `PublicIPv4.IsPrivateLan` |
| Diagnòstic de xarxa i prova entre aules (`escolta`/`prova`) | `Tools/Net/Diagnostic-xarxa.sh` |
| Proves noves: validador del relay, directori del centre | `NetBotRelay162.cs` (`relaydisc162`), `Tools/Net/test-centre.ps1` |
| AK-47 −5 % cadència (0,12 → 0,1263 s) | `Assets/Weapons/AK47.asset` |
| Gota de verí visible («Enverinat!», números i parpelleig verds) | `Assets/Scripts/EnemyHealth.cs` |
| Proves: rellotge en l'atac real; Escorpí exposat ≥3 s i colpejable de front | `NetBotAmulets150.cs`, `NetBotV141.cs` |

### Com funciona el selector (pas a pas)

1. `NetMethods.Current` llig, per ordre: `-canicaMethod`, la preferència `Net_Method` i, si no n'hi ha, **Automàtic**.
2. `TriesRelay` és cert amb RELAY, o amb AUTOMÀTIC si hi ha una adreça de relay desada (o a la build, `CanicaRelayRoutes.txt`).
3. **Crear sala:** DIRECTE → `StartHost(..., direct: true)` obri el port del joc i demana UPnP; el lobby mostra la IP pública quan el router respon. RELAY → `HostRelay`. AUTOMÀTIC → `HostRelay` i, si falla, `HostTunnel` (Bore). TÚNEL → `HostTunnel`.
4. **Llista:** AUTOMÀTIC amb relay ajunta les sales del relay i les del túnel. DIRECTE no té llista.
5. **Codi:** primer LAN; després relay (si toca) i, en AUTOMÀTIC, si el relay no la té, el directori del túnel.
6. Amb TÚNEL triat, el client no prova la connexió directa UPnP de la sala; en AUTOMÀTIC sí (4 s i després el túnel).

## Decisions que queden per a Ferran

- Relay: **A** (només selector, sense relay), **B** (proves temporals des de casa) o **C** (relay permanent: allotjament + domini). Sense relay decidit, `CanicaRelayRoutes.txt` no existeix i AUTOMÀTIC = túnel.
- On guardar el `RelayGateway` (repo **privat**; no pujar-lo al públic sense permís).
- Escorpí: ara 5 s exposat; provar 3 s i 5 s amb Ferran.

## No verificat

Relay remot real, Batoi amb la V3, DIRECTE amb un router real, Windows–Linux entre dues xarxes. Vegeu l'estat de les proves al final de `RELEASE_NOTES.md` i a la nota del vault.
