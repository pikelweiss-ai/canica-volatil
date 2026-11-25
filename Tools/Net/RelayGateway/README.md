# Canica Volàtil 1.6.2 V2

La V2 manté el protocol de joc 29. El relay gestiona el directori públic, l'entrada per codi i els missatges de partida. El host manté la simulació. La LAN i el mode per IP continuen disponibles.

## Instal·lació del relay

1. En un servidor autoritzat, inicia el binari Linux amb `-batchmode -nographics -canicaLoopback -canicaServer 7780`.
2. Des de `Tools/Net/RelayGateway`, executa `npm ci` i després `node gateway.mjs`. El pont escolta en `127.0.0.1:8080`.
3. Publica `/canica` a través d'un proxy HTTPS amb suport WebSocket i certificat vàlid. Per exemple, en Caddy, en el bloc del domini, `reverse_proxy /canica 127.0.0.1:8080`. Exposa TCP 443 i qualsevol port d'alternativa autoritzat, amb TLS. Totes les rutes han d'apuntar al mateix relay perquè compartisquen directori i codis.
4. Configura la URL `wss://domini/canica` (443 per defecte). Per a integrar-la en la build, crea `Assets/Resources/CanicaRelayRoutes.txt` amb les URL separades per comes i posa primer el 443. El jugador també pot passar `-canicaRelay` amb les mateixes URL o posar-les al camp de servidor avançat. Una preferència desada té precedència sobre el valor de la build. Borra eixa preferència si vols passar a la configuració de la build.

## Provar a Mint

```bash
bash Jugar.sh -canicaRelay 'wss://domini/canica,wss://domini:8443/canica' -logFile "$PWD/Canica-Online.log"
```

Substitueix el domini i posa el 8443 sols si el servidor l'ofereix. El joc prova fins a sis rutes configurades, amb quatre segons per establir cada connexió. La ruta de sempre (Bore i ntfy) continua disponible amb el camp buit i sense endpoint configurat. El TCP cru es pot usar amb el camp avançat i el format host:port.

1. Crea una sala pública i busca-la des d'un segon equip a Internet. Entra i inicia la partida.
2. Tanca la sala i refresca la llista. Crea una sala privada i entra pel codi.
3. Si una prova falla, guarda `Canica-Online.log` dels dos equips i anota l'hora i l'etapa visible. Les línies `[Relay]` indiquen hora UTC, versió, protocol, destí, durada de connexió i resultat del directori, publicació o entrada. Evita compartir altres línies del log que incloguen informació de la partida.

La prova local pot usar `ws://127.0.0.1:8080/canica`. Les connexions remotes usen WSS.

## Prova temporal sense domini propi

Des d'un PC autoritzat amb Node.js i Cloudflared, arranca el servidor Canica i el pont com en els dos primers passos de la instal·lació. Després, executa `cloudflared tunnel --url http://127.0.0.1:8080 --protocol http2` en un altre terminal.

Quan Cloudflared mostre l'adreça `https://…trycloudflare.com`, usa `wss://…trycloudflare.com/canica` amb `-canicaRelay` en els dos clients. Si la primera connexió falla just després de crear l'adreça, espera uns segons i torna a provar. Els tres processos han de continuar en marxa mentre jugueu. Amb Ctrl+C al terminal de Cloudflared, l'adreça deixa de servir. Usa una sala de prova i comparteix l'adreça amb qui haja d'entrar.

Més informació a la [documentació de Quick Tunnels](https://developers.cloudflare.com/tunnel/get-started/quick-tunnels/).
