# Consell de Canica · Battle Royale 1.7.1 · Grup E (casuals, accessibilitat, família, mòbil vell)

Perfils: Pau (2), Laia (3), Aina (16), Rosa i Martí (17), Youssef (18). Només lectura del codi; no s'ha tocat cap fitxer del joc.

Dades del codi que fem servir (comprovades a `Assets/Scripts`):
- BR de 8 jugadors com a molt (`NetSession.Pvp.cs`: `Players.Count >= 8`, `MaxBots = 7`). Al BR no hi ha equips: `Teams => Mode != BattleRoyale`.
- Compte enrere 3 s. Zona: comença als 45 s, 240 s de tancament, radi inicial 0,75 x amplària, final 3,5, 5 de mal/s. A L'illa (uns 58 caselles d'ample) la zona baixa a ~0,17 caselles/s; el jugador corre a 5 caselles/s. Arriba a les cantonades als ~60 s i a la vora del mapa als ~2:12.
- Topall de mal 60/s amb reserva plena a l'inici: un Minigun o Llançaflames treu 100 de vida en ~0,7 s (60 de cop i 40 a 60/s).
- Només hi ha una crida de so a tot `Pvp/` (`Fx.Play(Fx.Heal)` en agafar un amulet). La zona, el mal de gas i les eliminacions no sonen.
- Els efectes d'amulet a PvP (`PvpMatch.Hurt/Damage`) són silenciosos. Només Escut de vidre i Estrella tenen anell de temps (`AmuletUI`).
- La raresa es veu només per color (`ItemGraphics.RarityColor`, `RarityMark`).
- Joystick dret NO dispara: cal el botó ATACAR a part (`MobileInput.Press(4)`).

---

## Pau "Pauet" Soler · Casual que ho veu per primera vegada
> Ho he provat amb el mòbil de l'autobús, tinc 13 anys i no llig res.

### Primera impressió
Ixen 8 xicotets i un cercle verd i ja ni sé què he de fer. Al compte enrere de 3 s no hi ha cap cartell. Corre cap al mig com tots, algú em ventila la Minigun i em moro. No sé ni qui ni per què. Tanque el joc.

### Sobre els problemes del Battle Royale
| Problema | Veredicte | Per què | Número |
|---|---|---|---|
| Córrer al mig i morir en 10 s | Em fa tancar el joc | Sense protecció a l'inici, i un topall de 60/s mata en ~0,7 s | Escut d'aparició 4 s |
| Zona | Ni la veig fins als 2 min | Al HUD diu "La zona es tanca" i prou | HUD amb comptador |
| Amulets | No m'he adonat de res | Cap so ni efecte quan s'activen | Pop-up en activar-se |
| Morir | Em quede mirant un menú | Text de cooperatiu en lloc de BR | Text amb posició |

### Les meues propostes
1. **Cartell de 3 línies abans del compte enrere** (S, risc nul). Icones grans i màxim 6 paraules per línia: "OBRI COFRES: SURT UNA ARMA", "EL GAS VERD FA MAL", "L'ÚLTIM VIU GUANYA". Es veu les 2 primeres partides (comptador a PlayerPrefs). En eixes 2 partides, el compte enrere passa de 3 s a 8 s perquè done temps de llegir.
2. **Escut d'aparició de 4 s** després del compte enrere, amb parpelleig, que es trenca si dispares (S). Al codi l'amfitrió decideix el mal a `ApplyHit`: un `if (PlayTime < 4 && !disparat) return`. Risc: abusar-ne. Per això es trenca en disparar.
3. **Cofre de benvinguda a 3-5 caselles de cada punt d'aparició** (M), amb una arma Comuna o Poc comuna segura (mai llegendària). Matem part del "tots al mig" i el novell té alguna cosa a la mà al segon 5. Són 8 cofres per mapa x 10 mapes; es pot generar per codi a partir de `PvpArena.SpawnCell`.
4. **Bots "fàcils" les 3 primeres partides** (S). Ara la `skill` és aleatòria entre 0,85 i 1,18 (reacció 0,4/skill i error d'apuntat 8/skill graus). Per al novell, skill 0,55-0,75: reacció de 0,53 a 0,73 s i error de 11 a 14,5 graus.
5. **Sons**: so curt en cobrar un colp, en eliminar i en obrir cofre (S, amb `Fx.Make`, sense pes d'APK).
6. **Pantalla de mort** amb "Has quedat 5è de 8" i qui m'ha eliminat (S).

### El que més em preocupa
- Que el cartell no es llija: el trac amb icones i no el trac a mitjan compte enrere. **[cal provar amb un xiquet de 13 anys]**
- Que els 4 s d'escut es noten com a "trampa" als jugadors grans. Si és així, només a partides amb bots o amb un novell.

### Nota del joc ara mateix: 4/10 · i amb els canvis: 7/10

---

## Laia Martí · Casual habitual (amb amigues)
> Si les meues amigues no s'ho passen bé, no tornem.

### Primera impressió
És divertit, però jo només vull jugar amb les meues amigues, no contra elles. Al BR cadascú va per lliure i acabem matant-nos entre nosaltres. A més, quan em maten em quede mirant un bot a l'atzar.

### Sobre els problemes del Battle Royale
| Problema | Veredicte | Per què | Número |
|---|---|---|---|
| Sense equips | Em frena | Només jugue en companyia | Duos |
| Passives que no es noten (Marc) | Té tota la raó | No sé quines tinc actives | Etiqueta SEMPRE/ACTIVA |
| Meta "arma llegendària" | No m'importa | Vull les meues 2-3 armes | Triar entre 2 al primer cofre |

### Les meues propostes
1. **Duos al BR** (M). Hi ha 8 places i el codi ja té equips (`Fighter.team`, `TeamSelectUI`, el filtre `Teams && target.team == attacker.team` a `ApplyHit`). Calen: `Teams` també al BR si hi ha duos, `CheckRoyale` comptant equips vius, i la mateixa zona. Esforç M. Risc: bots i equips imparells.
2. **Etiqueta a cada amulet**: "SEMPRE" (Ferradura, Rellotge, Cor de pedra, Ull de falcó, Imant, Mirall, Llibre) o "ACTIVA" (Pedra afiladora 1 de cada 3 impactes, Gota de verí 25 %, Espines, Dent de vampir, Cor de dragó, Ploma). Marc diu que "funcionen quan els dona la gana": en eixa llista, set són constants i set depenen d'un esdeveniment. Ho diem explícit (S).
3. **Pop-up en cada activació**: text flotant de 0,8 s al color de la raresa ("+6", "VERÍ", "+30 vida", "ESPINES 6") i flaix de 0,35 s a la ranura de l'amulet, màxim 1 per amulet cada 0,5 s (M: l'amfitrió ho decideix i cal enviar-ho en 1 byte; ja hi ha un patró a `ShowPoisonNumber`).
4. **Pantalla final amb progressió**: "Eliminacions 2 · Monedes guanyades 31 de 100 · Viscut 3:20" i el botó "Torna a jugar" al costat de "Tornar al lobby" (S).
5. **Primer cofre, triar 1 de 2 armes** (M): amb pistola inicial, la segona arma ja és meua.
6. **Emotes ràpids** (4, S): les amigues necessiten reaccionar.

### El que més em preocupa
- Els duos necessiten un mode de revifada (o jugar és frustrant quan la parella s'ha mort als 30 s). **[cal provar]**
- Que els pop-ups tapen el combat. Per això el màxim d'1 cada 0,5 s.

### Nota del joc ara mateix: 5/10 · i amb els canvis: 8/10

---

## Aina Bosch · Accessibilitat
> Si només ho pots saber pel color o pel so, no ho saps.

### Primera impressió
Teniu menys problemes del que pensava (no he trobat cap parpelleig per damunt de 3 per segon: la fletxa de zona fa 2 Hz). Però la raresa, la zona i els amulets depenen d'un sol canal.

### Problemes amb gravetat
| Gravetat | Problema | Solució barata |
|---|---|---|
| ALTA | La raresa és només color: verd (0,32/0,78/0,36), blau (0,29/0,50/0,88), lila (0,64/0,35/0,88), or. Verd i or es confonen en deuteranopia, blau i lila també | Franja segmentada de 1 a 5 trams per raresa (`RarityMark`, ara 5 px d'alt) i paleta alternativa Okabe-Ito |
| ALTA | La zona només s'avisa amb color verd i una fletxa que apareix quan ja estàs fora | So + vinyeta + text |
| ALTA | Zero sons de zona, mal de gas, eliminació o activació d'amulet | 5 sons procedurals (`Fx.Make`) |
| MITJA | El text de "AMULET NOU" descriu l'efecte al 40 % de la mida del bàner durant 3,5 s | 60 % i 5 s |
| MITJA | Joc de dues mans, amb un botó d'obrir cofres que s'ha de mantindre premut | Mode "toc per obrir" i assistència d'apuntat |
| BAIXA | Etiquetes dels botons mòbils a 21 unitats de 900 | Escala de HUD x1/x1,25/x1,5 |

### Les meues propostes (top 5 per esforç)
1. **S** · Paleta daltònica: Poc comú #009E73, Rar #0072B2, Èpic #CC79A7, Llegendari #F0E442 (Comú gris). Un interruptor a Opcions i un valor de PlayerPrefs. Només canvia `RarityColor`.
2. **S** · Franja de raresa segmentada: 1/2/3/4/5 trams. Funciona al color i sense color.
3. **S** · Zona accessible: vinyeta roja d'alfa 0,0 a 0,35 mentre estàs al gas, text "FORA DE LA ZONA" i un so de 0,2 s cada 0,5 s de mal.
4. **M** · Cinc sons procedurals: avís de zona (3 pips), mal de gas, eliminació, activació d'amulet i caixa oberta. Sense actius al paquet.
5. **M** · Assistència d'apuntat opcional: con de 25 graus fins al 90 % de l'abast de l'arma. Per a una sola mà o poca precisió.

### El que més em preocupa
- El bàner de 3,5 s és massa curt per a qui llig a poc a poc. **[cal provar]**
- La paleta nova no ha de trencar el "Comú gris" a fons clars. **[cal provar]**

### Nota del joc ara mateix: 5/10 · i amb els canvis: 8/10

---

## Rosa Peris i Martí · Família
> Martí diu: "mama, que em maten!". Rosa diu: "i jo no sé cap a on he d'anar".

### Primera impressió
Martí diu: "Ha molat el cercle verd, però ens hem matat entre nosaltres!". Rosa diu: "Jo m'he perdut tot el temps i després el xiquet ha plorat perquè el seu avatar ha caigut". Al BR no podem ser d'un mateix equip (`Teams` és fals).

### Sobre els problemes del Battle Royale
| Problema | Veredicte | Per què | Número |
|---|---|---|---|
| Sense equip | Impossible jugar junts | Ens matem | Duos amb foc amic desactivat |
| Morir ràpid | Martí no ho aguanta | 100 de vida contra ~0,7 s de mal màxim | Escut 4 s i bots fàcils |
| Zona | Rosa no sap on anar | Només hi ha fletxa quan ja estàs fora | Fletxa permanent a menys de 8 caselles |
| Partida de 5 minuts | Ens cansem | No es pot deixar | Opció de sortida |

### Les meues propostes
1. **Mode Família**, un únic interruptor al lobby (M) que agrupa: duos amb foc amic desactivat, reaparició als 8 s fins als 2:30 (ja existeix `TickRespawns` per als modes d'equip), bots amb skill 0,55-0,75, i cures x1,5 (el temps d'aparició dels orbes passa de 14 s a ~9 s). Així no hi ha eliminats en 30 s.
2. **Fletxa de zona permanent** (S): si estàs a menys de 8 caselles de la vora, apareix una fletxa suau (alfa 0,4) cap al centre. A 5 caselles/s, són 1,6 s d'avís.
3. **Marcar el centre** (S): el centre de la zona és sempre el centre del mapa (`ZoneCentre` fix). Una creu al minimapa i al terra fa que Rosa sàpiga sempre on anar.
4. **Revifada de companys** (L): quan arribes a 0 de vida en duo, queda "caigut" durant 15 s i el company et reanima mantenint 2,5 s amb 40 de vida. Si el company mor, tu també. Esforç L (estat nou i sincronització).
5. **Textos curts** (S): res de més de 8 paraules; reanomenar el missatge d'eliminació a "X ha eliminat Y" amb icona, sense una frase llarga.
6. **Si un jugador humà ix, el seu avatar el continua un bot** (M-L). Es pot deixar a mitges sense arruïnar la partida dels altres.

### El que més em preocupa
- Que els duos augmenten la complexitat del BR (win per equips). **[cal provar]**
- Que Martí siga massa petit per a un BR de 5 min. Una "Partida ràpida" de 3 min (zona als 20 s, tancament 120 s) ajudaria. Esforç M, perquè els valors de zona són constants.

### Nota del joc ara mateix: 3/10 · i amb els canvis: 7/10

---

## Youssef El Amrani · Mòbil de gama baixa
> Tinc 3 GB, dades i bateria al 30 %. Si va a tirons, ho desinstal·le.

### Primera impressió
Molt bé que hi haja un mode mòbil dedicat (`MobileInput`, `MobileHUD`, ajuda tàctil, 30/60 FPS). Però per disparar he d'usar tres dits: un per moure'm, un per apuntar i un per ATACAR. Als 5 minuts de zona, el mòbil s'escalfa.

### Problemes amb gravetat
| Gravetat | Problema | Dada | Solució |
|---|---|---|---|
| ALTA | Disparar demana 3 dits | El joystick dret només apunta; ATACAR és un botó (120 x 85 unitats) sobre el joystick | Disparar en arrossegar el joystick dret més del 60 % (S) |
| ALTA | TIRAR ARMA al costat del joystick | Joystick fins a x=285, botó de x=290 a 410: 5 unitats de marge. Perdre l'arma llegendària per un toc | Mantín 0,6 s com OBRIR, o canviar-lo d'esquerra a dreta (S) |
| ALTA | No hi ha `Screen.sleepTimeout` | Espectant o parat, la pantalla s'apaga i `OnApplicationFocus` crida a pausar | `NeverSleep` en mode mòbil (S, una línia) |
| MITJA | Rendiment per fotograma | `FindObjectsByType<RemoteAvatar>` a `UpdateViews`, `LateUpdate` i `Spectate.Update` (3 per fotograma), més `HashSet` i `List` nous cada vegada | Cau d'avatars cada 0,25 s (S) |
| MITJA | Zona: 3 malles x 387 vèrtexs, 128 posicions de línia i 40 bombolles cada fotograma; dues capes de gas a pantalla completa | Overdraw x3 fora de la zona | A mòbil: 48 segments, 12 bombolles, 1 capa (S) |
| MITJA | Botons de 120 x 85 | A 1280x720: 96 x 68 px, uns 7,6 x 5,4 mm a 320 dpi **[cal provar]** | +25 % i control d'escala 0,8-1,4 (M) |
| BAIXA | Mà esquerra | Tot està pensat per a diestres | Intercanviar `right` a `MobileHUD.Box` (S) |

### Les meues propostes
1. **Auto-30 FPS** si `SystemInfo.systemMemorySize` és menor de 3.500 MB, només el primer cop (S). Ara el valor per defecte a mòbil és 60.
2. **Cau d'avatars** compartida entre `UpdateViews`, `LateUpdate` i `Spectate`, refrescada cada 0,25 s (S).
3. **Zona lleugera** a mòbil (S, valors a dalt) i actualització dels UV amb un `material.mainTextureOffset` en lloc de reconstruir la malla.
4. **En espectar, 30 FPS** (S): menys escalfor i bateria.
5. **Partida ràpida de 3 min** (M).
6. **Indicador de ping al HUD** (S): l'amfitrió envia l'estat 10 vegades per segon i amb dades pot haver-hi talls. **[cal provar amb dades mòbils]**

### El que més em preocupa
- No he pogut mesurar el pes de l'APK ni el temps de càrrega. **[cal provar]**
- Els números de rendiment són per lectura de codi, no per Profiler. **[cal provar amb un Android de 3 GB]**

### Nota del joc ara mateix: 4/10 · i amb els canvis: 7/10

---

## Espectar (comú al grup)
Codi actual (`Spectate`, `NetShared.cs`): segueix el primer jugador viu ordenat per `playerId` (no l'assassí), el text diu "Tornaràs quan netegen la sala o al pis següent" (copy de cooperatiu), i no hi ha botó de sortir o de tornar a jugar fins que la partida acaba (`lobbyButton` només a `Phase.Ended`). Una mort als 30 s pot ser 4 minuts de mirar.

| Proposta | Esforç |
|---|---|
| Text de BR: "Ets el 5è de 8 · Vius 4 · Zona 1:32" | S |
| Començar seguint el jugador viu més proper a la mort (S) o l'assassí (M) | S/M |
| Barra de vida i arma de qui mires | M |
| Botons "Sortir" i "Torna a jugar" mentre mires | S |
| Monedes de participació: +2 als 30 s i +5 als 3:00 vius (ara el màxim és 100 i guanyar 20) | S |
| Aposta d'espectador: encertar el guanyador dona +10 monedes | M |
