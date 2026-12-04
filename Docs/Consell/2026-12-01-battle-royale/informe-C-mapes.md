# Informe C · Mapes, llegibilitat i xarxa · Battle Royale 1.7.1 · 1/12/2026

Dades que he comprovat al codi (només lectura): `PvpMatch.cs` (zona: `ZoneStart=45`, `ZoneShrink=240`, radi inicial `size.x*.75`, final 3,5, centre = mig del mapa, 5 de mal/s), `mapes-royale.js` i `mapes-ampliacio.js` (mapes de 54-56 caselles, 8 spawns en anell), `NetSession.Pvp.cs` (màx. 8 jugadors i 7 bots), `NetSession.cs` (snapshot cada 0,05 s), `NetCoop.cs` (`PvpHitReq`).

---

## 🗺️ Oriol Camps · dissenyador de nivells
> Això no són mapes de battle royale, són carreres de 22 caselles cap al mig. Jo ho arregle en una vesprada de JS.

### Primera impressió
He mirat les coordenades dels cofres llegendaris: **9 de 10 mapes** el tenen al centre exacte (26,26 · 25,25 · 27,27 · 29,25 · 23,25). Només L'illa el té a (42,10). I la zona sempre es tanca al **mig del mapa**. Resultat: tothom corre al mig, i el final de la partida és el mig. Zero decisions.
Més grave: el radi inicial és 40,5 caselles i el mapa fa 54. El cercle baixa 0,154 caselles/s. Per a tocar l'anell de spawns (radi ~22-23) triga (40,5−23)/0,154 = **113 s, o siga fins al segon 158**. Fins aleshores la tormenta no fa res. Per això la sents lenta.

### Sobre els problemes del Battle Royale
| Problema | Veredicte | Per què | Número proposat |
|---|---|---|---|
| 1 Meta del mig | 👎 | és culpa del mapa i de la zona fixa, no de la sort | 3 llegendàries a radi 13-17, centre sense llegendària |
| 2 Tormenta lenta | 👍 | el pitjor són els primers 2:38 sense pressió | 4 fases, tancada als 210 s (−26 %) |
| Mida | 🤔 | 54×54 / 8 = 365 caselles per jugador, massa per a 3-4 | radis com a fracció de `size.x` |

### Les meues propostes
1. **Zona amb centre mòbil i 4 fases (M).** Radis = `size.x` × {0,74 · 0,44 · 0,28 · 0,15 · 0,065} (a 54: 40 · 24 · 15 · 8 · 3,5). Cada cercle dins l'anterior: centre 1 a ≤12 del mig, centre 2 a ≤9 del 1, centre 3 a ≤7, centre 4 a ≤4,5. Calendari: 0:30 inici · 35 s de tancar · 30 s quieta · 30 s · 25 s · 25 s · 15 s · 20 s = **3:30 en total** (ara 4:45). Mal per fase: 4 · 7 · 11 · 16 per segon (ara 5 pla). Dibuixa el cercle següent en blanc durant la pausa: eixa és la decisió.
2. **Redistribuir cofres per mapa de 54 (S per mapa).** Total 21: 8 Comuns (els de l'anell, ja hi són) + 6 Rars + 4 Èpics + **3 Llegendàries a radi 13-17, separades ≥20 caselles entre si i ≥10 de qualsevol spawn**. Centre: 2 Èpics + potenciadors, a la vista (arriscat, no millor). Sempre a l'interior d'un POI amb 1-2 portes.
3. **Spawns barrejats pel host (S).** Hi ha 8 punts fixos; assigna'ls amb permutació aleatòria perquè no sapigues mai qui tens al costat.
4. **Cobertura (S).** Regla: cap línia de visió >9 caselles dins del quadrat central 20×20; un obstacle de ≥2 caselles cada 4-5. Un 20-25 % del mapa serà obstacle o mata. Sniper (abast 12) i Làser (12) només tenen línies llargues en 2 passadissos-torre per mapa, i aquells punts són arriscats.
5. **Amagatalls (S).** 2 cofres Rars per mapa darrere de mata o paret trencable, vora la vora.
6. **Caiguda de subministrament (M).** Al començar cada pausa (1:05 · 2:05 · 2:55) cau una caixa Llegendària dins del **cercle següent**. Atrau la gent cap a dins i trenca el "sempre al mig".

### Tres mapes nous per a la 1.7.1 (54×54, 8 spawns a la vora, coordenades x,y)
**A · Port de les Faroles (tema moll).** Canal d'aigua de 2 caselles que envolta l'illa central (20-33, 20-33) amb **4 ponts** de 2 d'ample (pas obligat; l'aigua bloqueja, com al riu del Bosc encantat).
- Centre «Mercat de peix»: 2 Èpics, caixes de fusta com a cobertura.
- NO «Drassanes» (4-19, 4-19): 2 hangars, 2 Rars, **L (12,10)** dins d'un hangar d'una porta.
- NE «Far» (36-50, 4-18): torre de 5×5, **L (43,10)**, un sol accés pel pont.
- SO «Contenidors» (4-19, 36-50): laberint de caixes, 1 Èpic, **L (10,44)** al fons mort.
- SE «Platja» (36-50, 36-50): oberta, 2 Rars, barques de cobertura i sniper.
- Ruta de la tormenta: qui queda fora del cercle ha de creuar un pont. El pont és l'escena del crim.

**B · Volcà de Brases (tema volca).** Cràter central (radi 7) amb 3 obertures a la vora; dins 2 Èpics i potenciadors, tirables des de 2 balcons de la vora. Dos rius de lava (NE i SO) amb 3 guals cada un parteixen el mapa en dos.
- **L (13,14)** a la «Forja» (casa de 2 portes).
- **L (41,12)** a la «Cova»: butxaca darrere de roques, entrada tapada per mata.
- **L (27,44)** a l'«Observatori», sobre una plataforma amb única escala.
- Roques grans en grups de 3-4 com a cobertura; 6 Rars repartits.

**C · Fortalesa dels Anells (tema castells).** Tres anells concèntrics al voltant de (26,26).
- Exterior «Ruïnes» (radi 20-26): murs trencats, cobertura mitjana.
- Mitjà «Jardins» (11-19): bardisses, 4 portes **girades 20°** perquè no hi haja línia recta.
- Interior «Torre» (<9): casa amb 4 portes, 2 Èpics, sense L.
- Les 3 L són a radi ~15,5 a 120° una de l'altra: **(26,11) · (13,34) · (40,34)**.
- La zona final cau aleatòriament en un anell diferent cada partida.

### El que més em preocupa
- Si el cercle 1 queda massa a un costat, qui spawneja a l'altre costat perd 20 s de loot. **[cal provar]** amb desplaçament màxim 12.
- Els bots van sempre a `ZoneCentre`: seguiran bé el nou centre, però cal repartir-los per POIs perquè no es repetisca el meta (S).

### Nota del joc ara mateix: 5/10 · i amb els canvis: 8/10

---

## 🎨 Júlia Roig · píxel art
> Si no ho llig en 0,2 s, no existix. I ara el gas verd i la mata verda són el mateix color.

### Primera impressió
El gas verd amb bombolles és bonic, però **xoca amb Seto_verd i Fulles_verd** (matolls verds) i amb la gespa. Al Bosc encantat i a L'illa, la tormenta i el bosc es confonen. A més, perquè el jugador decidisca cap a on corre, el cercle ha de ser la cosa més llegible de la pantalla.

### Sobre els problemes del Battle Royale
| Problema | Veredicte | Per què | Número o matís |
|---|---|---|---|
| Tormenta (llegibilitat) | 🤔 | color igual que les mates | passar a violeta/magenta, S |
| Amulets «quan volen» | 👎 | no hi ha cap feedback de l'activació | icona + anell + so, M |
| Llegendària que no es veu | 👎 | és un cofre més | pilar de llum només per a L, S |

### Les meues propostes
1. **Gas violeta-magenta, no verd (S).** Color ~#9B30D9 al 50-55 % d'alfa, vora en línia d'1 casella cada 2 px, de color clar (#F0A0FF) pulsant a 1 Hz. Afig **trama diagonal** de 2 px al gas perquè no depenga només del color (accessibilitat, deuteranopia). Quan estiga a <10 s d'un tancament, la vora pulsa a 2 Hz i el text de dalt diu «ZONA EN 10».
2. **Cercle següent en línia blanca discontínua (S).** Ratlles de 8 px, alfa 0,8; també al minimapa. La fletxa parpellejant cap a la zona segura ja existix: la deixe com a pista secundària.
3. **Cofres per qualitat: silueta + color + animació (S).**
   - Comú: caixa de fusta marró amb banda de ferro, sense brillantor.
   - Rar: blau, 1 reblò al capdamunt.
   - Èpic: violeta, 2 reblons i estrela xicoteta.
   - Llegendari: or amb corona, 4 fotogrames de guspira a 2 fps **i pilar de llum de 1×3 caselles, alfa 0,35, visible a 12 caselles**. Cap altre cofre té pilar.
   - Cofre obert: tapa alçada i **50 % desaturat**, així llig de lluny qui ha saquejat un POI. Cost molt baix i dona informació tàctica.
4. **Objectes a terra (S).** Armes amb contorn d'1 px del color de la qualitat i rebot de 0,4 s en caure. Ja tenen ombra (.45): bé.
5. **Amulets que se senten (M).** Quan un amulet s'activa, l'**amfitrió ho envia** (vegeu Jordi) i el client mostra: icona de 16 px damunt del cap 0,6 s pujant 0,5 caselles, anell de 1,2 caselles de radi durant 0,25 s del color de la raresa, so de 80 ms amb to diferent per amulet, i la ranura de la HUD parpelleja 2 vegades. Els rivals veuen anell i so, no l'icona. Afig el percentatge al text («25 % de verí»).
6. **Matolls (S-M).** Mata: 25 % més fosca que el terra amb contorn clar d'1 px. Qui s'amaga: alfa 45 % per a ell, i per als altres **la mata es mou 1 px a 8 Hz durant 0,3 s** quan ell camina. Contrajoc sense fer-lo visible. Mantinc el radi de revelat en 2,3 caselles (ja està).
7. **Caixa de mort (M).** Quan algú mor, un únic objecte 1×1 (làpida) amb la icona de la seua millor arma, en lloc de 5 objectes escampats. Més llegible i menys paquets.
8. **Caiguda de subministrament (M).** Paracaigudes de 2,5 s amb ombra que creix, fum de color 3 s abans, cercle de 2 caselles al terra i icona «!» al minimapa.

### El que més em preocupa
- Un pilar de llum + una làpida + el gas poden amuntegar-se en pantalla. Prioritat visual: gas < objectes < jugadors < pilar. **[cal provar]** amb 8 jugadors al mateix POI.
- No refaça cap sprite existent; són capes noves. Regla del projecte: cada qualitat = color + forma + so, mai només color.

### Nota del joc ara mateix: 6/10 · i amb els canvis: 8,5/10

---

## 🌐 Jordi Mas · enginyer de xarxa
> Amfitrió autoritari: ho decidix tot el host, i els clients només mostren. I ara mateix hi ha dues portes obertes.

### Primera impressió
La base és bona: el host porta la vida, la zona, els cofres i els guanyadors, i envia l'estat 10 vegades per segon; la posició va a 20 Hz (`nextSnap = 0,05 s`). Però tinc dos dubtes greus.
- **`ApplyHit` no comprova abast ni línia de visió i el mal el posa el client** (1..60). Pressupost de 60/s, però comença ple: un client trucat pot enviar 60 de mal des d'on siga. No he vist cap comprovació de distància en `NetCoop.cs` ni `PvpMatch.cs`.
- **Les posicions les envia cada client** i la zona les usa per a fer mal. Un client pot dir que està dins del cercle.

### Sobre els problemes del Battle Royale
| Problema | Veredicte | Per què | Número |
|---|---|---|---|
| Amulets no cauen / mort els tira | 👎 | el host no filtra accions de morts | ignorar `AmuletAction` si `!alive` (S) |
| Amulets «quan volen» | 🤔 | el RNG (`Random.value`) és a l'amfitrió i ningú ho veu | missatge d'activació (S) |
| Escut de mirall i torreta | 🤔 | desincronització de vista client | host decidix, clients mostren |

### Les meues propostes
1. **Zona determinista per llavor (S).** El host envia una `seed` (int) en començar. Tots calculen el calendari i els centres a partir d'ella amb un **xorshift32 propi** (no `System.Random`, que pot variar entre plataformes) més el `PlayTime` que ja s'envia. Cost de xarxa extra: **4 bytes una vegada**. El mal el segueix aplicant el host, que ja ho fa (`TickRoyale`). Agrupar el mal a 4 Hz en lloc d'un `Hurt` per punt (a 16/s són 16 missatges/s per jugador).
2. **Cofres actius per llavor (S).** Mateixa `seed` tria quins cofres existixen (p. ex. 21 de 28 candidats). El que ix de cada cofre el decidix el host en obrir-lo: la petició (`ChestReq`) i el resultat ja existixen.
3. **Caigudes (M).** El host calcula posició i hora des de la llavor; a l'aterratge envia `ChestSpawn` (76, ja existix) i un marcador amb `ZoneFx` (101). Missatge nou: cap.
4. **Amulets: missatge `AmuletProc` (S-M).** 5 bytes: id del jugador + id de l'amulet. L'amfitrió l'envia cada vegada que un amulet s'activa de veritat. Dona a Júlia el que necessita i arregla que no se sàpiga quan funciona. Alternativa millor per a xarxa: canviar % per **comptador** («cada 3r tret», com ja fa la Pedra d'esmolar amb `++hits % 3`): determinista i fàcil de sincronitzar.
5. **Mort i amulets (M).** En morir, el host deixa caure **1 amulet aleatori** del mort com a objecte (ja hi ha `PickupSpawn` 86). Al principi, només S: ignorar accions d'un mort.
6. **Antitrampes barato (S-M).** El host calcula el mal a partir de l'arma que ja coneix (`weapon` va al snapshot): `damage = arma.mal × 6`, i rebutja si la distància >`range + 2` o si no hi ha línia lliure (raycast al `TileNav`). Velocitat: rebutja salts de posició >1,5× la velocitat màxima amb dash. Cobreix el 90 % dels abusos entre amics de classe.
7. **Entrada tardana (S).** Passats els 30 s, qui entra és espectador (`JoinSpectate` ja existix), mai lluitador.
8. **Cache de cofres per als bots (S).** `NearestClosedChest` fa `FindObjectsByType<Chest>` cada vegada: guarda la llista una volta.

### Nombre de jugadors
Ara és **8** (`NetProtocol.MaxPlayers=8`, `MaxBots=7`). Estimació **[cal provar]**: ~30 bytes per jugador i snapshot × 20 Hz.
| Jugadors | Per client | Pujada del host |
|---|---|---|
| 8 | ~4,8 KB/s | ~34 KB/s (0,27 Mbit/s) |
| 12 | ~7 KB/s | ~77 KB/s |
| 16 | ~9,6 KB/s | ~144 KB/s (1,15 Mbit/s) |

Amb 16 un host de casa amb 1 Mbit de pujada no aguanta. **Per a la 1.7.1: màxim 8, partides de 8 amb bots d'omplir.** Més de 8 és de la 1.8 i amb mapa de 64.

### El que més em preocupa
- Si l'amfitrió ix, la partida mor. No hi ha migració; assumim-ho, mostrem «l'amfitrió ha eixit» i guardem les monedes guanyades (ara estan al host). **[cal provar]**
- Els 7 bots a un portàtil d'aula. Mesura: pressupost 2 ms/frame per als bots.
- La dependència del relay d'Internet: la partida ha de poder-se jugar per LAN o IP directa sense ell.

### Nota del joc ara mateix: 6/10 · i amb els canvis: 8/10
