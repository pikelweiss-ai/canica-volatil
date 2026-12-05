# Alpha v1.7.1 · publicada

Paquets disponibles per a **Windows x86_64**, **Ubuntu/Linux x86_64** i **Android 8+**.

Protocol online **38**: tots els jugadors necessiten esta versió (no juga amb la 1.7.0).

### Novetats
- **Mode nou: 1 contra 1.** Duel al millor de 3 rondes amb preparació dins de la partida (l'amfitrió tria de 1 a 4 armes i si hi ha loot), també contra un bot. 5 mapes de duel.
- **Battle royale millor:** la zona es tanca més de pressa i **ben centrada en tots els mapes**; les llegendàries i els amulets que cauen en morir; l'escut de mirall; 2a i 3a posició amb monedes.
- **Mapes nous de PvP** (battle royale, nexe, bandera i duel): 57 en total, amb temes nous i 29 blocs nous. S'han tret obstacles que molestaven en alguns (cactus, caixes, pedres, carretons i setos).
- **Torreta en PvP:** el canó gira cap al rival més prop i tots ho veuen; dispara a qualsevol rival dins de l'abast, es moga o no.
- **Amulets:** avís en pantalla quan fan efecte; al mapa lliure, pestanya AMULETS al Creatiu i **PVP lliure**.
- **Armes i cofres:** armes reequilibrades per al PvP i cofres verds per al loot verd.
- **Vida en PvP:** el roig i el sacseig de la barra de vida es poden regular a AJUSTOS > OPCIONS (per defecte, la meitat que abans) i ja no ix per damunt del menú de pausa.
- **Traducció completa:** tot el joc (menús, armes, enemics, mapes, blocs, editor i novetats) està en castellà, anglés i hebreu (unes 2.300 frases).
- Barret nou (Kippà) i diversos arreglos.

### Descàrregues
| Sistema | Fitxer | Com s'obri |
|---|---|---|
| Windows | `...Windows-x86_64.zip` | Extraure-ho tot i obrir `CanicaAlphaReview.exe` |
| Ubuntu / Linux | `...Linux-x86_64.tar.gz` | Extraure-ho i executar `bash Jugar.sh` |
| Android 8+ (ARM64/ARMv7) | `...Android.apk` | Instal·lar l'APK |

L'APK està signat amb una clau de depuració. Si no s'instal·la damunt d'una versió anterior, cal desinstal·lar-la primer, i **es perd el progrés del mòbil**.

### Verificació
- Windows, Linux i Android han compilat amb Unity 6000.0.53f1 des del mateix commit. El manifest de compatibilitat coincideix en les tres: versió 1.7.1-alpha, protocol 38, 29 armes i 6 cures.
- Pegat de seguretat CVE-2025-59489 aplicat a Windows i Android. L'APK té firmes v2 i v3 vàlides i està alineat.
- Proves amb bots sobre la compilació de Windows final (1 contra 1, 18 mapes de royale, 16 de nexe i 16 de bandera, solo, royale, nexe, bandera, entrar amb la partida començada, torreta, escut, PVP lliure, amulets en línia i al mapa lliure): totes PASS. El ZIP de Windows pedaçat també passa solo i royale. El recorregut de pantalles en castellà, anglés i hebreu no deixa textos sense traduir (només uns 13 d'escenes amagades).

### Límits coneguts
- **L'hebreu l'ha escrit Claude i no l'ha revisat cap parlant natiu.**
- Linux i Android no s'han executat en cap dispositiu.
- No s'ha provat amb persones, per Internet entre dues cases ni a Batoi.
- Algunes llistes de novetats llargues es tallen amb punts suspensius.
- Alguns enemics ixen més grans que altres.

# Alpha v1.7.0 · publicada

Paquets disponibles per a **Windows x86_64**, **Ubuntu/Linux x86_64** i **Android 8+**.

Protocol online **35**: tots els jugadors necessiten esta versió.

### Novetats
- **Modes PvP:** battle royale, destruir el nexe i atrapa la bandera, amb bots, botigues i 10 mapes per mode.
- **La teua vida al PvP** es pot col·locar en sis llocs. Els potenciadors actius ixen amb la icona i una barra de temps.
- **Vareta màgica:** persegueix els enemics i, al PvP, els rivals que veu (no els amagats als matolls).
- **Masmorra:** la clau del boss està dins d'un cofre, les emboscades tanquen les portes i els amulets es poden tirar. El Matcha i el Lean són només del PvP.
- **Cosmètics:** barrets, esteles i caniques noves. Hi ha skins secretes.
- Creador de mapes refet, menú i icona nous, i castellà, anglés i hebreu (en proves, només una part dels textos).

### Descàrregues
| Sistema | Fitxer | Com s'obri |
|---|---|---|
| Windows | `...Windows-x86_64.zip` | Extraure-ho tot i obrir `CanicaAlphaReview.exe` |
| Ubuntu / Linux | `...Linux-x86_64.tar.gz` | Extraure-ho i executar `bash Jugar.sh` |
| Android 8+ (ARM64/ARMv7) | `...Android.apk` | Instal·lar l'APK |

L'APK està signat amb una clau de depuració. Si no s'instal·la damunt d'una versió anterior, cal desinstal·lar-la primer, i **es perd el progrés del mòbil**.

### Verificació
- Windows, Linux i Android han compilat amb Unity 6000.0.53f1. El manifest de compatibilitat coincideix en les tres: protocol 35, el mateix codi compartit, 29 armes i 6 cures.
- Pegat de seguretat CVE-2025-59489 aplicat a Windows i Android. L'APK té firmes v2 i v3 vàlides i està alineat.
- Les proves amb bots es van passar en Windows sobre compilacions anteriors del mateix dia. Sobre els paquets publicats no s'han repetit.

### Límits coneguts
- La vareta contra jugadors i la vida damunt de la hotbar estan sense provar en partida.
- Linux i Android no s'han executat en cap dispositiu.
- No s'ha provat amb persones, per Internet entre dues cases ni a Batoi.
- Alguns enemics ixen més grans que altres.

# Alpha v1.6.2 V3 · candidata (26/11/2026)

Protocol online **29**, el mateix que la V2: la V3 pot jugar amb la V2. Branca `alpha/v1.6.2-v3`.

- **Selector de MÈTODE per a l'online.** Al navegador de sales (pestanya INTERNET) i a CREAR SALA: **AUTOMÀTIC** (relay pel 443 si n'hi ha cap desat; si falla, túnel Bore; i connexió directa per UPnP si el router ho permet), **TÚNEL (BORE)**, **RELAY** i **DIRECTE** (UPnP, es comparteix IP pública:port). Es desa al PC i es pot forçar amb `-canicaMethod auto|tunnel|relay|direct`.
- **El lobby diu el mètode** («EN LÍNIA · túnel», «· relay», «· directe») i els errors diuen l'etapa (connexió, directori, publicació, entrada a la sala). Logs `[Online]`/`[Relay]` amb versió, protocol i mètode, sense codis privats.
- **Adreces d'exemple rebutjades.** `wss://domini-real/...` i semblants ja no es desen ni s'intenten: el joc avisa que són d'exemple.
- **LLEGIR.md corregit.** A Linux el servidor de sales s'arranca **sense** `-nographics`; secció de requisits (Node.js, cloudflared i el port 7844, bloquejat a Batoi). El pont del relay es distribueix a part (`CanicaRelayGateway-1.6.2-alpha-v3.tar.gz`).
- **AK-47 un 5 % més lenta.** De 0,12 s a 0,1263 s entre trets (8,33 → 7,92 trets/s).
- **Gota de verí visible.** El verí de l'amulet ja feia mal (3 de mal en 3 s), però no es veia: ara mostra «Enverinat!», números verds i un parpelleig verd a cada dosi.
- **Rellotge de sorra.** La fórmula ja funcionava; s'ha afegit una prova que comprova el −12 % en la recuperació real de l'atac.
- **Escorpí.** Ja té el nerf a la branca: després de la cua, 5 s sense escut (l'escut s'amaga) i es pot colpejar de front. Nova prova del bot: rep bales de front i continua exposat als 3 s.
- **Proves (26/11, Windows, mateix PC):** compilació Windows i Linux sense errors, manifests iguals (`1.6.2-alpha-v3`, protocol 29, `sourceSha256` 9f125ab2…). Bot `amulets150` PASS (inclòs el rellotge en l'atac real: 1,00 → 0,88 s) i `v141` PASS (Escorpí exposat ≥3 s). `test-online.ps1`: 1a passada 5/6 (Sense IP llista va fallar dins la masmorra cooperativa pel túnel públic: bala del company i moneda de la caixa; la llista sí que va trobar la sala), 2a passada **6/6**.
- **Paquets:** `Builds/V162V3-output` amb `SHA256SUMS.txt` (commit `51a7c82`). Linux: `Jugar.sh` i executable a 755.
- **Sales LAN visibles entre aules.** Una sala LAN pública s'anuncia a ntfy.sh (tema derivat de la IP pública del centre) amb la seua IP privada i port; la pestanya XARXA LOCAL ajunta les sales del UDP i les del centre, i entrar pel codi també les troba. Només IPs privades i ports 7777-7787. `-canicaNoCentre` ho desactiva. Prova nova: `Tools/Net/test-centre.ps1` (host i client trobant-se només pel directori, llista i codi: PASS).
- **Diagnòstic de xarxa.** `Diagnostic-xarxa.sh` (Linux): DNS, ntfy, relay en marxa, WebSocket, i `escolta`/`prova <IP>` per comprovar si dues aules es veuen per TCP.
- **Relay d'un clic.** `Iniciar-relay.bat` publica l'adreça del relay a ntfy i el joc la troba sol (Automàtic/Relay).
- **Proves intermitents.** La bateria `test-online.ps1` ha passat 6/6 en 5 passades i ha tingut fallades en 3 (en total 6 comprovacions diferents: bala del company, moneda de la caixa, «el company ha caigut i espera», cercle del pols, tornar amb el boti, LAN codi), sempre dins de la masmorra cooperativa i mai a la connexió. No s'ha demostrat que siguen d'abans de la V3 ni que no tinguen res a veure amb els canvis; cal repassar-ho.
- **Límits.** Els bots només fan servir el mètode AUTOMÀTIC; TÚNEL, RELAY i DIRECTE triats a mà no s'han provat amb bots ni a mà. No s'ha validat cap relay remot ni la connexió a Batoi; DIRECTE no s'ha provat amb un router real; el verí visible no s'ha mirat en pantalla.

# Alpha v1.6.0 · publicada

Protocol online **24**. **Windows disponible**; **Linux i Android s'afegiran a esta mateixa release** quan estiguen compilats.

- **Mode Creador de mapes** (només a PC). Catàleg de 626 blocs; pintar, esborrar, omplir, rectangle (ple o buit), línia i comptagotes; rotar i voltejar; tres capes (terra, objectes i damunt); desfer i refer; copiar i enganxar; **NETEJAR ZONA**; kits Castell, Casa i Supermercat; i autotile de camins, roques, aigua, panells i baranes.
- **Objectes de joc.** Punt d'inici, enemics, cofres, mercader i portal final, amb **marcadors J, E, C, F i M** a la graella. **PROVAR** juga el mapa a la masmorra real (amb portal d'arribada) i es torna a l'editor amb el botó de la porta.
- **Jugar mapes guardats.** El selector té **JUGAR MAPA GUARDAT** (amb paperera de doble clic) i **IMPORTAR CODI I JUGAR**.
- **Compartir.** Fitxer `.canicamap` amb el selector de carpetes del sistema (Windows i Linux) o codi de text `CVM1:`.
- **Ajuda.** El botó AJUDA (o F1) obri una guia escrita, i l'etiqueta CAPA diu a quina capa treballes.
- **Arreglos.** El mapa jugat ja no eixia girat de dalt a baix respecte a l'editor, i la còpia automàtica del Creador ja no pregunta «recuperar-la?» cada vegada.
- **Pendent.** Mapes creats en **online** (v1.7). Per a la v1.6.1: Tab solapat, cofre que es destrueix en matar el boss, company encallat a la paret i joysticks d'Android.
- **Límits.** Linux i Android no s'han executat en dispositius reals. El selector de carpetes no s'ha provat en Linux. La prova de rendiment `perf160` no arriba a 60 FPS en un portàtil amb pantalla de 60 Hz i V-Sync. Les proves de combat, cofres i mercader dins d'un mapa propi són amb bots, no amb persones.

# Alpha v1.5.0 · publicada

Protocol online **24**. Disponible per a Windows, Linux i Android.

- **Huit bosses nous.** Cor de Cristall, Cavaller Corrupte, Cuc de Sorra, Fènix, Hidra del Llac, Rei de les Clavegueres, Cuiner Boig i Professor Infernal. Els microbosses apareixen des del pis 2, també a la Neu.
- **Porta del boss amb clau.** Busca-la en una altra sala del mateix pis. La HUD indica qui la porta i el radar marca el cadenat.
- **Setze amulets.** Tria'n un dels tres que apareixen després del boss. Pots portar-ne tres. El mercader ven amulets i la màquina ven cures a la mateixa sala Botiga.
- **Tenda de cosmètics.** Compra caniques, barrets i esteles amb les monedes guardades. Les caniques Especials tenen la vora verda. Capvespre és exclusiva i no es pot comprar. Es conserven les tries equipades de les versions anteriors.
- **Almanac.** Filtres, previsualitzacions animades, amulets i 626 fitxes de blocs. Veure un bloc a la masmorra desbloqueja la fitxa.
- **Selector.** La quarta targeta mostra «Creador · Pròximament». L'editor de mapes continua previst per a la v1.6.
- **Arreglos.** Talp i Mímic en online, trets de la Torreta, preus i Bafarada del mercader, targeta Sorpresa, paret secreta, troncs i eliminació d'enemics al Creatiu. [Deu pendents i proves](Docs/PENDENTS_APUNTATS.md).

# Alpha v1.4.2

- **Teranyines que frenen.** Les teranyines dels racons de les sales ara frenen molt qui les xafa i es poden trencar a colps o amb trets. Tota la resta és igual que la v1.4.1.
- **Online.** El protocol continua sent el **19**: la v1.4.2 pot jugar amb la v1.4.1.

**Paquets:** Windows x86_64 (ZIP, obri `CanicaVolatil.exe`), Linux x86_64 (TAR.GZ, executa `./Jugar.sh`), Android 8+ ARM64/ARMv7 (APK) i sumes `SHA256SUMS.txt`.

**Verificació:** els bots del menú, d'una masmorra, individual complet i de contingut nou passen en Windows. Queda pendent provar Linux i Android en dispositius reals.

# Alpha v1.4.1

- **Sis enemics més i quatre microbosses.** Salamandra, Llimac àcid, Escorpí, Llop de neu (en manada de tres amb líder) i Bombardier, més la Torreta antiga. Els microbosses tenen barra de vida i apareixen des del pis 3: Escarabat Daurat, Ull Flotant, Granota Gegant i Mag de Cendra.
- **Mercader i màquina expenedora** a la sala de tresor, amb interfície pròpia, ofertes, frases del mercader i compra sincronitzada en cooperatiu. Es gasten les monedes de la partida.
- **Personalitzar nou** amb pista per veure l'estela en moviment i quadrícula de canigues, barrets i esteles, i **Almanac** al menú amb les armes, enemics i bosses que vas trobant.
- **Masmorres més guapes.** Cada ambient té terra i parets amb variants del seu to, un estil alternatiu per partida (amb textures de Ferran), objectes i decoració pròpies, teranyines als racons i nenúfars només sobre l'aigua.
- **Bosses.** +20 de vida i deixen cures en lloc d'un cofre. La Reina Aranya llança teranyines que frenen i es poden trencar. El Rei de Gel invoca subdits i les seues boles ralentixen, amb tres patrons nous. Si un boss s'encalla als blocs, es mou cap a una posició lliure.
- **Armes.** Escut de mirall amb barra d'energia i 3 de mal per segon a l'àrea. Ganxo d'abordatge èpic i amb un 20 % més de camp de vista. Bàcul de torreta i Llançamines carreguen guardats (el Llançamines té 3 càrregues). SMG, Projector de polsos, Martell orbital, Espasa de vidre i Arc de llum reequilibrats. Shuriken de qualitat verda. Vareta curativa només ix en cooperatiu.
- **Altres canvis.** La mira queda sota la canica, el barret i l'arma. Opció «Seguiment suau de càmera». El gel és més rar i des del pis 3. Mode Creatiu amb botó per a treure cofres. Millores a la hotbar i al mapa.
- **Online.** Protocol **19**. Tots els participants han d'usar la mateixa compilació.

**Paquets:** Windows x86_64 (ZIP, obri `CanicaVolatil.exe`), Linux x86_64 (TAR.GZ, executa `./Jugar.sh`), Android 8+ ARM64/ARMv7 (APK) i sumes `SHA256SUMS.txt`.

**Verificació i límits:** els bots del menú, d'una masmorra, individual complet i de contingut nou passen en Windows. La suite online amb client mòbil simulat ha donat **6/6** i el ZIP extret s'ha executat. Els pegats oficials de Unity (CVE-2025-59489) estan aplicats a Windows i Android. Queda pendent provar Linux i Android en dispositius reals i el balanç dels bosses nous jugant.

# Alpha v1.4.0

- **Menú principal renovat.** Fons del portal més nítid, la canica original, botons amb tipografia Chakra Petch i el botó **Novetats** davall de **Controls**. Les tres expedicions tenen portades il·lustrades a partir dels sprites del joc.
- **Masmorres més variades.** Formes noves, plantes amb rutes alternatives, emboscades, sales secretes i modificadors de foscor, gel i flames. Les sales circulars grans tenen més cobertura i objectes trencables.
- **Arenes de tres onades.** Els enemics entren per costats diferents, la pantalla mostra l'onada i la recompensa final és un cofre rar o millor i cinc monedes.
- **Sis enemics nous.** Mímic, Sanador, Escut-guerrer, Talp, Franctirador de cristall i Banshee, amb efectes de so nous.
- **Portes animades i Llançaflames.** Les portes reaccionen a la proximitat. El Llançaflames es queda a la barra quan s'acaba el combustible.
- **Online.** Protocol **18**. Tots els participants han d'usar la mateixa compilació. Les claus per a portes queden pendents.

**Paquets:** Windows x86_64 (ZIP, obri `CanicaVolatil.exe`), Linux x86_64 (TAR.GZ, executa `./Jugar.sh`), Android 8+ ARM64/ARMv7 (APK) i sumes `SHA256SUMS.txt`.

**Verificació:** les tres plataformes compilen i coincideixen en protocol, codi i catàleg. En Windows han passat el bot del menú, el d'una masmorra sencera i el bot individual complet. La suite online amb client mòbil simulat ha donat **6/6**, inclosos els dos casos sense IP. També s'han verificat l'execució del ZIP de Windows i la firma de l'APK. Queda pendent provar Linux i Android en dispositius reals.

# Alpha v1.3.2

- **Menú principal** amb un panell de novetats al costat dels botons (les dues darreres versions) i botó VEURE-HO TOT.
- **Sprites propis:** la torreta té cúpula i un canó que gira cap a l'enemic, les mines tenen sprite i una llum que parpelleja, el Ganxo llança un harpó animat i la Vareta curativa dispara una bola verda amb una creu.
- **Barret de Cuiner:** arreglat el píxel que faltava a la vora.
- El protocol online continua sent el **16**: la v1.3.2 pot jugar amb la v1.3.1.

**Verificació i límits:** Windows, Linux i Android compilen. La prova individual passa; en online passen LAN i Internet (una vegada la prova de la Vareta curativa va fallar i va passar en repetir-la). Les proves d'Internet sense IP no es poden fer ara per la xarxa d'este equip.

# Alpha v1.3.1

- **Sis armes noves:** Bàcul de torreta, Llançamines, Arc de llum (de càrrega), Escut de mirall (reflecteix bales), Vareta curativa (cura companys en cooperatiu) i Ganxo d'abordatge.
- **Enemics nous:** Gàrgola, Cranc i Fantasma de gel. **Bosses nous:** Reina Aranya (Bosc i Cripta) i Rei de Gel (Neu).
- **Cofres progressius:** al pis 1 no hi ha armes èpiques ni llegendàries; milloren pis a pis. En cooperatiu, la sala inicial té un cofre comú per a cada jugador.
- **Barrets nous:** Mag, Cuiner, Orelles de gat, Cowboy i Antenes, i un barret de Pirata redissenyat. **Esteles noves:** Cors, Flamarada, Floc de neu, Diamants, Fulles i Estrelles de colors.
- **Nova pestanya OPCIONS** als Ajustos: cura intel·ligent (sí/no), números de dany, aim amb rebots i tremolor de càmera.
- Protocol online **16**: tots els jugadors han d'usar la v1.3.1.

**Verificació i límits:** Windows, Linux i Android compilen. La prova individual comprova les sis armes noves, els cofres progressius i que els enemics i bosses nous es creen i ataquen sense errors; passa en Windows. Les proves online de LAN i Internet passen; les d'Internet sense IP no s'han pogut repetir perquè ntfy.sh retornava 429. L'efecte de la Vareta curativa online, la torreta i les mines (només les veu qui les usa) no s'han provat a mà amb altres persones. El binari de Linux i l'APK no s'han executat en màquines o telèfons reals.

# Alpha v1.3.0

- **Cooldown de sempre:** les armes guardades no es recuperen (només les de cos a cos i l'escalfament de la Minigun) i canviar d'arma no fa esperar.
- **Ballesta de cristall:** alenteix un 20 % durant 1,5 s. **Disc de cometa:** sense zoom de càmera, l'aim ensenya tots els rebots i cada rebot allarga el recorregut un 15 %. **Espasa de vidre:** qualitat verda i +15 % de velocitat durant 1 s en colpejar.
- **Làser:** travessa tots els enemics, amb menys zoom i menys cadència. **Llançaflames:** 10 % menys de cadència. **Llança de tempesta:** colp en línia recta. **Minigun:** menys abast, un poc menys de cadència i bloqueig fins que l'escalfament torna a zero. **Projector de polsos:** un poc més d'abast. **Sniper:** un poc menys de zoom. **Vareta màgica:** 15 % menys de cadència. **Martell orbital:** 5 de dany.
- Les armes que no es citen no canvien, ni el zoom de càmera de les que no es citen.
- Protocol online **15**: tots els jugadors han d'usar la v1.3.0.

# Alpha v1.2.1

- **Balanç:** Sniper 8 de dany amb recàrrega més lenta i menys zoom; Làser 3 de dany i travessa 2; Vareta d'espores sense teledirigit; Espasa de vidre 4 de dany amb colp en V; Llança de tempesta amb menys abast i dash, i màxim 3 enemics per estocada; Ballesta de cristall més ràpida; Disc de cometa amb +1 de dany a cada rebot i més abast; Projector de polsos amb bala de 3 i salts de 2; el Martell orbital pega per damunt de les parets.
- **Cooldown:** les armes guardades també es recuperen (abans es quedaven congelades) i, en canviar d'arma, la nova espera la meitat del cooldown de l'última. El Llançaflames només es trenca a la masmorra.
- **Arreglos:** les armes cos a cos trenquen caixes i barrils; els enemics et veuen per damunt de l'aigua; els ítems d'un cofre cauen al voltant de qui l'obri; una sala s'activa també amb algú als raconets; el cofre del boss no apareix damunt d'un jugador; les caixes no es posen una damunt de l'altra.
- **Novetats:** panell de novetats clicant el número de versió del menú, lava i àcid amb bombolles i crosta, "_" al xat, cura intel·ligent amb el clic dret, cures iguals que s'ajunten.
- La llista de sales s'obri a INTERNET i el formulari avisa si una sala pública només serà per a la xarxa local.
- Protocol online **14**: tots els jugadors han d'usar la v1.2.1.

**Verificació i límits:** Windows, Linux i Android compilen sense errors. La prova individual passa en Windows. Les proves online LAN i Internet passen; les dues d'Internet sense IP no s'han pogut completar en esta passada perquè ntfy.sh retornava 429. L'ajust del cofre del boss i l'arreglo dels cofres online no s'han provat a mà amb altres persones. El binari de Linux i l'APK no s'han executat en una màquina o un telèfon reals.

# Alpha v1.2.0

- Passada de balanç de l'Arsenal amb rebots del Disc, una estocada de la Llança i un indicador circular per al Martell.
- Llançaflames amb 300 trets i Minigun amb calor. L'estat de cada arma passa amb ella entre jugadors i pisos.
- La Ballesta de cristall alenteix, la Vareta d'espores enverina i el Projector de polsos encadena fins a tres salts elèctrics.
- Bosses amb 25 punts de vida addicionals per pis, un atac més cada tres pisos i projectils més ràpids.
- Creu groga del Mode Creatiu i esteles darrere de les skins.
- **Skins noves i redissenyades per Ferran:** Llop, Ciclotep i Postal, i Flor i Irisada en el lloc de Corall i Obsidiana. També s'han refet Bombolla, Caramel, Cíclop, Cosmos, Coure, Fantasma, Gota, Llima, Menta, Ninja, Or, Perla, Safir i Vidre (ara semitransparent). Si portaves Corall o Obsidiana, ara portes Flor o Irisada.
- **Resum de partida** en morir: pis màxim, temps, monedes guanyades, enemics, bosses, arma favorita, sales netejades i cofres oberts.
- **Rècords** de pis màxim, enemics, bosses i monedes en una partida, separats per a sol i cooperatiu. El Mode Creatiu no compta.
- En acabar, **Tornar a jugar** o **Menú**. En cooperatiu, tria l'amfitrió (tornar a jugar tots o tornar al lobby).
- Protocol online **13**: tots els jugadors han d'usar la v1.2.0.

**Descàrregues:** Windows x86_64 (ZIP, obrir `CanicaVolatil.exe`), Ubuntu/Linux x86_64 (TAR.GZ, `./Jugar.sh`), Android 8+ ARM64/ARMv7 (APK amb clau debug de l'Alpha, no és de Google Play), `SHA256SUMS.txt` i `BUILD_INFO.json`.

**Verificació i límits:** Windows, Linux i Android compilen sense errors. La prova individual i les 6 proves online passen en Windows. El binari de Linux i l'APK no s'han executat en una màquina o un telèfon reals des d'aquest PC. La connexió per Internet va pel túnel gratuït (`bore.pub`), que afig retard.

# Alpha v1.1.3

En passar pel portal del boss, la colla ix pel portal blau del pis següent. Després d'eixir del cercle, es pot tornar a entrar per recuperar el botí del pis anterior. Les sales, els cofres i els objectes es conserven durant la partida. Protocol online **10**.

# Alpha v1.1.2

- Cada arma conserva el seu cooldown mentre està guardada, quan cau a terra i entre pisos.
- Els esbirros del boss i els llims dividits naixen dins de la seua sala.
- El botí queda apartat dels portals. El portal blau torna a la sala inicial del mateix pis i el morat avança tota la colla.
- L'amfitrió confirma les recollides online i els clients recorden els cofres oberts encara que el cofre es cree més tard.
- Els tirs enemics passen per damunt de l'aigua, els barrets segueixen l'ordre del jugador i les bafarades es veuen per damunt dels arbres.
- Protocol online **9**. Tots els participants han d'usar la mateixa versió.

# Alpha v1.1.1

**Online per Internet sense complicacions.** Crea una sala pública i els teus amics la veuen a la llista des de qualsevol casa, wifi o dades mòbils, i hi entren amb un clic o amb el codi de 6 lletres. **Sense escriure cap IP, sense obrir ports al router, sense VPN i sense instal·lar res més.** Funciona igual en Windows, Ubuntu/Linux i Android, i es pot jugar entre ells.

## Com es juga online

1. **JUGAR → Online.** S'obri directament la pestanya **INTERNET · PÚBLIQUES**.
2. **Crear sala** amb xarxa **INTERNET**, que és l'opció per defecte. En uns segons, al lobby es veu **EN LÍNIA**.
3. Els amics obrin **JUGAR → Online** i la sala ja els apareix a la llista (s'actualitza sola). Doble clic i dins. Si és **privada**, han d'entrar amb el **codi** de 6 lletres.

La pestanya **XARXA LOCAL** continua per a jugar a la mateixa wifi, amb menys retard.

## Què cal fer en cada sistema

- **Windows:** res. Per a les sales d'Internet no cal tocar el tallafocs, perquè el joc només fa connexions d'eixida. Només si crees una sala de **XARXA LOCAL**, Windows pot preguntar pel tallafocs la primera vegada: accepta **Xarxes privades**.
- **Ubuntu / Linux:** res. Extraure i `./Jugar.sh`.
- **Android:** res. Instal·lar l'APK. Només usa el permís d'Internet, que Android dona sol.

## Com funciona per dins

- **Túnel:** l'amfitrió obri una connexió d'eixida cap a un túnel públic gratuït (`bore.pub`), que li dona un port públic. Els jugadors entren per eixe port, i la **IP de casa de l'amfitrió no la veu ningú**.
- **Llista de sales:** el joc anuncia la sala cada 20 segons en un directori públic gratuït (`ntfy.sh`), i quan tanca s'esborra de la llista. Les privades no surten a la llista: es troben només amb el codi.
- **Partida:** dins va pel protocol de sempre, el **8**. Tots han de tindre la **v1.1.1** per a veure les sales sense IP.
- **Servidor propi (opcional):** el camp **SERVIDOR PROPI**, avall de la pestanya Internet, continua per a qui en vulga un. Si el deixes buit, és automàtic.

## Descarregar

- **Windows x86_64 — ZIP:** extraure la carpeta completa i executar `CanicaVolatil.exe`.
- **Ubuntu / Linux x86_64 — TAR.GZ:** extraure i executar `./Jugar.sh`, o `bash Jugar.sh`.
- **Android 8+ — APK:** ARM64 i ARMv7, signada amb la clau debug de l'Alpha; no és de Google Play.
- **SHA256SUMS.txt** i **BUILD_INFO.json**.

## També inclou (de la v1.1.0)

Mode **Creatiu** al mapa lliure (armes, menjar, enemics, cofres i botons per a treure'ls), arreglos de la llista de bugs de l'Alpha v1.0.0, bosses més durs, sala d'elit i cambra de ressonància.

## Verificació i límits

- Proves automàtiques **6/6** en Windows, entre elles dos casos nous: Internet sense IP (llista amb contrasenya i masmorra cooperativa) i entrar amb el codi. Són proves de debò a través del túnel i el directori públics.
- **Ping:** el túnel gratuït és lluny (el joc estima uns 300 ms de ping en total per a qui entra). En cooperatiu va bé, perquè cadascú es mou al seu PC. Per a jugar amb el mínim retard, usa la XARXA LOCAL.
- **Serveis externs:** l'online sense IP depén de `bore.pub` i `ntfy.sh`. Si algun dia no responen, el joc ho avisa i la XARXA LOCAL continua funcionant.
- **Prova real superada:** Ferran i un amic han jugat per Internet des de dues cases diferents, sense escriure cap IP.
- **Pendent:** millorar la connexió (rework) i provar Linux Mint/Ubuntu en una màquina real.
