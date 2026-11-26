# Canica Volàtil 1.6.2 V3

La V3 manté el **protocol de joc 29** (compatible amb la V2). Novetat: al navegador de sales, el botó **MÈTODE** (i la fila MÈTODE de **CREAR SALA**) tria com es connecten les sales d'Internet. La LAN i l'entrada per IP continuen igual.

| Mètode | Què fa | Necessita |
|---|---|---|
| **AUTOMÀTIC** (per defecte) | Busca un relay en marxa (el desat, o el que `Iniciar-relay.bat` publica a ntfy) i el prova primer (WSS pel 443); si no n'hi ha o falla, usa el túnel Bore. Si el router ho permet, ofereix també connexió directa (UPnP). | Res |
| **TÚNEL (BORE)** | Sempre `bore.pub:7835` + llista a `ntfy.sh`. És el que ja funcionava entre cases. | Eixida TCP a `bore.pub` (a Batoi està bloquejat) |
| **RELAY** | Només el relay desat al camp SERVIDOR (`wss://…/canica`). | Un relay en marxa (vegeu més avall) |
| **DIRECTE** | Sense cap intermediari: UPnP obri el port del joc al router i el lobby mostra **IP pública:port**. No surt a cap llista; els amics l'escriuen a UNIR-SE AMB CODI. | Router amb UPnP i sense CGNAT (a Batoi no n'hi ha) |

El lobby diu amb quin mètode està la sala: «EN LÍNIA · túnel», «EN LÍNIA · relay», «EN LÍNIA · directe». Si falla, el missatge diu l'etapa: **connexió**, **directori**, **publicació** o **entrada a la sala**.

També es pot forçar des de la línia d'ordres: `-canicaMethod auto|tunnel|relay|direct`.

## Requisits

- **Per a jugar:** res més que el joc.
- **Per a alçar un relay de prova:** Node.js LTS (Linux Mint no el porta: `sudo apt install nodejs npm`, o la versió LTS de nodejs.org) i, per a la prova sense domini, `cloudflared`.
- **Atenció:** `cloudflared` necessita eixida TCP **7844** cap a Cloudflare. A Batoi està **bloquejada**: el relay temporal no es pot alçar des d'allí. Sí que es pot **usar** des de Batoi com a client (WSS pel 443).
- El pont (`gateway.mjs`, `package.json`, `package-lock.json`) **no va dins del paquet del joc**: es distribueix a part com a `CanicaRelayGateway-1.6.2-v3.zip`.

## Relay d'un clic (sense servidor propi, sense escriure adreces)

És la forma pensada per a Ferran: **el seu PC fa de relay** mentre juguen.

1. Una sola vegada, al PC de casa: `winget install OpenJS.NodeJS.LTS` i `winget install Cloudflare.cloudflared`.
2. Descomprimeix aquest paquet del relay **al costat** de la carpeta del joc de Windows (`CanicaVolatil-…-Windows-x64`).
3. Doble clic a **`Iniciar-relay.bat`**. Alça el servidor de sales, el pont i un túnel temporal de Cloudflare, comprova que l'adreça respon i la **publica a ntfy.sh** (tema `canica-volatil-v3-relay`) cada minut. Deixa la finestra oberta mentre es juga; Ctrl+C la tanca i avisa que el relay s'ha tancat.
4. **Els jocs el troben sols.** En mode AUTOMÀTIC (o RELAY) el joc llig eixe tema quan crees una sala, mires la llista o entres per codi, i no cal escriure cap adreça. Si no n'hi ha cap en marxa, cau al túnel Bore.

Seguretat: el tema és públic. El joc només accepta adreces `wss://<nom>.trycloudflare.com/canica` (port 443, sense paràmetres); qualsevol altra cosa s'ignora. Algú podria publicar-hi una adreça seua de trycloudflare i fer passar la partida per un relay aliè; per això això és per a jugar amb amics, no per a dades sensibles. Un relay amb domini propi (adreça desada a SERVIDOR o a `CanicaRelayRoutes.txt`) té prioritat i no usa el tema.

Limitacions: el PC ha d'estar encés amb l'script en marxa; cloudflared necessita eixida TCP 7844 (a Batoi està bloquejada, així que **el relay s'ha d'alçar a casa**, però des de Batoi sí que es **juga** pel 443); l'adreça canvia cada vegada que s'arranca.

## Sales LAN visibles entre aules (centre)

La descoberta LAN és UDP de difusió i no creua subxarxes (aules diferents). Des de la V3, una sala **LAN pública** s'anuncia també al directori ntfy.sh amb la seua IP privada i port, en un tema derivat de la **IP pública d'eixida del centre** (es consulta per IPv4 a `1.1.1.1/cdn-cgi/trace`; si no, `api.ipify.org`). Els PCs que isquen per la mateixa IP pública les veuen a la pestanya **XARXA LOCAL · LAN** (i entren també pel codi). Les privades no s'anuncien: s'hi entra per IP:port.

- Només cal que **les aules es puguen veure per TCP** (comprova-ho amb `Diagnostic-xarxa.sh escolta` / `prova <IP>`). Si Batoi aïlla les aules, la sala apareixerà a la llista però no s'hi podrà entrar.
- Seguretat: només s'accepten IPs privades (10/8, 172.16/12, 192.168/16) i els ports 7777-7787, així que un anunci fals no pot enviar ningú a un altre lloc. Qui conega la IP pública del centre podria calcular el tema; per això només valen adreces privades.
- Es pot desactivar amb `-canicaNoCentre`.

## Comprovar la xarxa abans de jugar (Batoi)

Sense obrir el joc, des de Linux:

```bash
bash Diagnostic-xarxa.sh
```

En uns 10 segons diu si el DNS, ntfy.sh, trycloudflare.com i el relay en marxa arriben des d'eixa xarxa, i acaba amb un **VEREDICTE**. Guarda l'informe a `Diagnostic-xarxa.txt`. Si el relay no està en marxa ho diu (no és un error de la xarxa).

## Instal·lació del relay (manual o amb domini propi)

1. Servidor de sales del joc, des de la carpeta del joc:
   - **Linux / Mint** (verificat a Mint; **sense** `-nographics`, que fa petar Unity a Linux):
     ```bash
     bash Jugar.sh -batchmode -canicaLoopback -canicaServer 7780 -logFile "$PWD/relay-server.log"
     ```
   - **Windows:**
     ```powershell
     .\CanicaAlphaReview.exe -batchmode -nographics -canicaLoopback -canicaServer 7780 -logFile "$PWD\relay-server.log"
     ```
   Escolta a `127.0.0.1:7780`.
2. Pont WebSocket, des de la carpeta del `CanicaRelayGateway`: `npm ci` i després `node gateway.mjs`. Escolta a `127.0.0.1:8080`.
3. Publica `/canica` amb un proxy HTTPS amb WebSocket i certificat vàlid (p. ex. Caddy: `reverse_proxy /canica 127.0.0.1:8080`). Totes les rutes alternatives han d'apuntar al mateix relay.
4. Al joc: pestanya **INTERNET**, camp **SERVIDOR** → l'adreça real `wss://EL-TEU-DOMINI/canica` → **DESA**, i MÈTODE en AUTOMÀTIC o RELAY. O bé `-canicaRelay`. Per a integrar-la en una build: `Assets/Resources/CanicaRelayRoutes.txt` (URL separades per comes, el 443 primer). Una preferència desada té precedència sobre la build.

> Les adreces d'exemple de les guies (`domini`, `domini-real`, `DOMINI-DEL-RELAY`, `XXXX.trycloudflare.com`) **no funcionen**: el joc ara les rebutja i avisa. Copia sempre l'adreça real que et done el servidor o `cloudflared`.

## Prova temporal sense domini propi (des de casa, no des de Batoi)

Tres processos oberts alhora:

1. Servidor de sales (pas 1 de dalt).
2. `node gateway.mjs` (pas 2).
3. `cloudflared tunnel --url http://127.0.0.1:8080 --protocol http2`

Quan `cloudflared` mostre `https://ALGO.trycloudflare.com`, els dos clients usen `wss://ALGO.trycloudflare.com/canica`:

```bash
bash Jugar.sh -canicaRelay 'wss://ALGO.trycloudflare.com/canica' -logFile "$PWD/Canica-Online.log"
```

L'adreça canvia cada vegada que s'arranca `cloudflared`. Si la primera connexió falla just després de crear-la, espera uns segons. No compartisques l'adreça fora de qui prova.

Abans d'obrir el joc a Batoi, comprova que el domini no està bloquejat:

```bash
getent ahostsv4 ALGO.trycloudflare.com
curl -4 -sS -o /dev/null -w '%{http_code}\n' https://ALGO.trycloudflare.com/
```

## Què comprovar

1. Sala pública trobada a la llista des d'un altre equip → entrar → iniciar partida.
2. Tancar la sala i refrescar (ha de desaparéixer). Sala privada per codi.
3. Una connexió Windows–Linux i la regressió LAN.
4. Si falla: hora, etapa visible i `Canica-Online.log` dels dos costats. Només cal passar les línies `[Relay]` i `[Online]` (hora UTC, versió, protocol, mètode, destí, durada i resultat); no contenen codis privats ni contrasenyes.

Més informació a la [documentació de Quick Tunnels](https://developers.cloudflare.com/tunnel/get-started/quick-tunnels/).
