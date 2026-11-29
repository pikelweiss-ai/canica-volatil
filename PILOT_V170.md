# Alpha 1.7 · pilot (29/11/2026)

Branca local `alpha/v1.7` (surt de la V3). **Sense commit ni release pública.** El pilot usa el **protocol 34**. Tots els jugadors necessiten el mateix pilot.

Marca el que vulgues canviar. Els números els he triat jo si no estaven a les teues notes.

> **Per a continuar el treball:** [TRASPAS_CODEX_V170.md](TRASPAS_CODEX_V170.md) diu què està provat i què no.

## Vesprada del 29/11 (Codex, sense documentar fins ara)
Deduït del codi, de les proves i de les captures: la conversa de Codex no està guardada al portàtil.
- **Menú** amb fons de vídeo (`StreamingAssets/Menu/Fons-Menu.mp4`).
- El Batut verd ara és el **Matcha** i cura a glops (2 cors en 3 s; 30 de vida a PvP).
- **Supermercat:** carrets i parets amb les juntes orientades.
- **Battle royale:** comptadors de vius i d'eliminacions, i temps de la zona davall del minimapa.
- Opcions per a col·locar la barra de PvP i tria de mapa amb vista gran.
- Ajust de profunditat entre cofres i caniques.

## Canvis del 29/11 a la vesprada (Claude, demanats per Ferran)
| Canvi | Com ha quedat |
|---|---|
| Matcha i Lean | Només als modes PvP. A la masmorra no ixen (cofres, boss, caixes, enemics ni botigues). Al Creatiu continuen disponibles. |
| Clau del boss | Dins d'un **cofre** de la sala on estava abans (si no en té, n'hi ha un de comú). En obrir-lo, la clau bota i **flota** amb ombra i vora daurada. |
| Emboscades | Les portes es tanquen **en entrar**. El cofre del mig és el premi (una qualitat més) i no s'obri fins que la sala està neta; ja no n'ix un segon. |
| Amulets | «Descartar» ara és **TIRAR**: queden a terra, també per als companys. Tirar i arreplegar no cura; una Ploma de fènix gastada es trenca; l'Escut de vidre arreplegat tarda 15 s a estar llest. Es conserven en canviar de planta. |
| Mides | Lean, Matcha i potenciadors es veuen com els objectes de 16. Les armes llargues no s'han tocat. |
| Ombres | Les parets de la vora ja no fan ombra damunt del buit. |
| Vareta màgica | **Persegueix** els enemics que veu, només a la masmorra; si no en veu cap, s'ajusta als cantons. ⚠️ El 23/11 Ferran havia apuntat que **no** volia que perseguira: se li ha de recordar. |
| Skin Capvespre | Secreta: es guanya estant en partida entre les 00:00 i les 05:59 (rellotge del PC). |
| Skin **Seme Inxo** | Nova, secreta i llegendària: es guanya escrivint «seme inxo» al xat (el xat només existix en sales online). Animada a partir del vídeo de Ferran: quieta, caminant amb **espill**, i en parar **volantina i like**. No porta barret. Els dibuixos els genera `Tools/V170/seme-inxo/pixel.js`. |
| Exclusives | No ixen a la tenda ni a l'armari fins que les tens. |
| Avís d'assoliment | En guanyar una exclusiva: «SKIN CONSEGUIDA!!» amb confeti, fanfàrria i la skin. |
| Online | **Protocol 34.** |

## Interfície i cosmètics (29/11, nit · **sense compilar encara**)
| Canvi | Com ha quedat |
|---|---|
| Barra dels rivals | Torna **davall** de la canica, com abans. |
| La teua vida (PvP) | AJUSTOS → INTERFÍCIE: les 5 posicions d'abans i una nova, **fina davall teu com els rivals**. |
| Davall del nom | La barra és **més curta**. |
| Efectes actius | **Icona** del potenciador amb barra: velocitat i mal (temps), escut (el que queda) i matoll (sense barra). |
| Solapes | L'altura es calcula perquè no xafen el nom de l'arma ni les cures (PC i mòbil). |
| Seme Inxo | Porta **tots els barrets** (seguixen el cap) i les esteles. |
| Preus | Els 8 barrets nous tenen el preu de la seua qualitat. Sultà, Turban i Copa amb trenes ja no són gratis. |
| Online | **Protocol 35.** El ZIP pilot (34) no pot jugar amb l'oficial. |

Revisió del consell (simulació): [Docs/Consell/2026-11-29-interficie](Docs/Consell/2026-11-29-interficie/SINTESI.md).

**Compilat després (29/11, 19:04, `Builds/V170-oficial/Windows`, només per a provar ací):** passen les barres i els efectes (`bots170`, nexe), Seme Inxo amb barret i estela (`masmorra170`) i els preus (`solo170`). Vist en captura. La regressió sencera i l'online amb protocol 35 **no s'han repetit**.

## Què porta

### Ampliació de mapes i cosmètics

- **Nexe:** Jardins de vidre, La presa, El planetari, Trinxeres de coure i Observatori polar.
- **Bandera:** Dipòsits de la marina, Claustre de la lluna, Les cartes perdudes, Hortes inundades i El desviament.
- **Battle Royale:** El supermercat, Les salines, La fira ambulant, Refugi de la tempesta i Cantera del tro. Al supermercat hi ha seccions de prestatgeries, cambra freda, magatzem, caixes i aparcament.
- **Esteles:** Engranatges, Glifs de neó, Petjades d’ànec, Planetes de butxaca i Notes de música.
- **Barrets:** Gorra de repartidor, Con de trànsit, Barret de medusa, Antena parabòlica i Drac de paper.

### Enemics i combat
| Canvi | Com ha quedat (per confirmar) |
|---|---|
| Torreta | 5 cors i sense límit de temps. Cada colp lleva **1 cor** (siga quin siga el mal), amb 0,35 s de protecció. Un enemic pegat li lleva 1 cor per segon. |
| Fantasma (de gel) | 4 s sòlid i disparant; 2,6 s transparent, travessant parets sense disparar. En fase se'l pot colpejar igualment. |
| Escut-guerrer | Un 35 % més gran; l'escut no canvia. |
| 15 % de trencar l'escut | Com a molt una tirada cada 0,15 s (si no, l'escopeta i la minigun el trencaven quasi sempre). Escorpí: 5 s sense escut. Mag de Cendra: perd una orba. L'Escut de mirall del jugador no canvia. |

### Online
| Canvi | Com ha quedat (per confirmar) |
|---|---|
| Entrar amb la partida començada | L'amfitrió veu **ACCEPTAR (F5) / REBUTJAR (F6)**; caduca als 60 s. |
| Qui entra o torna | Apareix mort i reapareix quan s'acaba la sala, **al costat d'un company**. |
| Reconnexió | Qui ja hi era torna sense demanar permís. Si l'han expulsat, ha de demanar-lo. |
| Cofre de benvinguda | Un cofre **rar** a l'entrada del pis següent per cada jugador nou. |

### PvP (no es pot entrar amb la partida PvP començada)
**Abans de començar** (botó **EQUIPS I MAPA**) s'obri la tria d'equips. Cadascú es pot canviar; l'amfitrió mou qualsevol, afig o lleva **bots** i tria **mapa** o «a l'atzar».

| Mode | Mapes | Regles del pilot |
|---|---|---|
| Comú | | 100 de vida. Mal = mal de l'arma × 6 (4 a 60), amb una reserva de 60 per segon i atacant. Barra de **cures** (5–8), **3 amulets**, **minimapa** i **monedes**. Compte enrere **sense poder moure's ni disparar**. La barra de vida es pot moure (Ajustos → Interfície). El **nom** és del color de l'equip i el cercle va **darrere** de la canica. |
| Battle royale | 5 | Comences amb la pistola; les armes i les **cures** ixen de **cofres**. La zona comença als **45 s** i tarda **4 min** a tancar-se; fora hi ha un **gas verd** amb bombolles i una **fletxa que parpelleja** cap a la zona segura. En morir deixes les armes i les cures. |
| Destruir el nexe | 5 | Nexe de **1.500** amb barra de vida. En arribar a **1.000** i **500**, activa un **escut visible de 5 s** que bloqueja tot el mal. Pistola, escopeta i sabre. Reapareixes en 4 s. |
| Atrapa la bandera | 5 | 3 captures. Per a puntuar, la teua bandera ha d'estar a casa. Si cau, torna sola als 8 s. **Qui porta la bandera es veu dins dels matolls.** |

**Bots:** aspecte aleatori (moltes vegades sense res; com més rar, menys ix). Es repartixen pels camins, apunten avançant-se al moviment, **esquiven** bales, es **retiren** amb poca vida cap a cures o matolls, **defensen** el seu nexe, **escorten** la bandera i al battle royale agafen l'arma millor i fugen de la zona.

### Monedes, màquines i mercaders (PvP)
Preus i recompenses: `Docs/Consell/2026-11-29-preus/SINTESI.md` (consell simulat).
- Es guanyen jugant (eliminar 12, mal, nexe, bandera 25, cofre 8, potenciador 2, guanyar 20).
- **Màquina expenedora** (el bloc *Maquina vending*, on estiga posat): compra cures i **ven** la cura o l'arma que no vulgues (40 %).
- **Mercaders** als mapes (1 per bàndol en equips, 3 al battle royale): amulet, arma i cures. L'estoc es reposa als 30 s.
- En acabar, el guanyat va al total per a cosmètics (**màxim 100** per partida).
- A la **masmorra** els preus han baixat i la màquina també deixa vendre.

### Cures, Lean i amulets a PvP
| Cosa | Com ha quedat (per confirmar) |
|---|---|
| Barra de cures | La mateixa de la masmorra (4 caselles, piles de 5). Cada cor de la cura val **15 de vida**: poma 15, bena 30, poció 45, farmaciola 75. L'amfitrió valida la cura. |
| D'on ixen | **Nexe i bandera:** apareixen a terra als punts de cura (tornen als 14 s). **Battle royale:** dels cofres (60 %). Els bots, que no tenen bossa, les gasten en el moment. |
| **Lean** (cura nova, **èpica**) | Cura com una poma i dona **+30 % de velocitat durant 5 s**. Es pot beure amb la vida plena. El clic dret no el gasta si no et falta vida. Icona pròpia de got a 32×32. També pot eixir als cofres èpics de la masmorra i al Creatiu. |
| **Batut verd** (cura nova, **especial**) | Cura 1 cor al moment i **1 més al cap de 3 s** (15 + 15 a PvP). |
| Qualitats a l'inventari | Armes i cures porten una llum i una franja del color de la qualitat. Amulets a la mateixa altura i separació que les cures. Tres amulets són **especials**: Escut de vidre, Rellotge de sorra i Ferradura. «Poc comú» ara es diu **Especial**. |
| Amulets | 3 ranures. **No es perden en morir.** Només ixen de cofres i poques vegades: comú 8 %, rar 15 %, èpic 30 %, llegendari 50 % (als mapes d'equips, +12 punts). Amb les ranures plenes no n'ix cap; amb clic dret en pots descartar un. |
| Efectes | Adaptats a la vida de 100; el text es veu en passar el ratolí. L'**Estrella caiguda** no entra (va pensada per a enemics) i la **Moneda de la sort** només al battle royale. |

### Murs, objectes i aigua
- **Murs:** tots es veuen com un bloc alçat: contorn negre (com el de la teua aigua), vora clara dalt, cara fosca davall i ombra.
- **Objectes** (barril, soca, pupitre, vehicle…): ombra **amb la seua forma**, ja no la franja d'un bloc sencer. Els menuts s'han engrandit un poc perquè s'assemblen a la casella que bloquegen.
- **Terres:** fora les rajoles que pareixien maons (pissarra i tres fustes) i la gespa fosca que es confonia amb els murs de fulles.
- **Aigua:** els **dibuixos originals** del joc (`aiua…`, `auia new…`). Com sempre al joc, es pot travessar però **alentix**; els bots passen pels ponts.
- **Bases:** la blava és ara una **catifa blava** (abans una rajola que es confonia amb l'aigua).

### Mapes PvP (15)
Es trien amb **miniatura** abans de començar, o «a l'atzar». El fons són els núvols del lobby.

- **Matolls:** dins d'un matoll no et veuen. Et veuen si s'acosten a menys de 2,3 caselles o durant 1,2 s després de disparar. Els bots tampoc et veuen. Les bales sí que et poden tocar.
- **Potenciadors** apartats del camí recte, més menuts i amb **ombra redona**; escut, espasa de foc i llamp redibuixats: velocitat (+30 %, 7 s), més mal (+35 %, 8 s) i escut (40), a més dels punts de cura.
- **Cotxes** de veritat (blocs nous, horitzontals i verticals, 4 colors) als carrers de La ciutat i El barri; el catàleg passa a **642 blocs**.
- Tots els mapes tenen **vora de paret** i **terra davall de l'aigua**.
- Els mapes d'equips tenen **4 cofres** (dos per bàndol, reflectits) en racons lluny de la base: armes, cures i, rarament, un amulet.
- Als mapes d'equips, una comprovació exigix almenys **2 rutes** diferents fins a la base rival (en tenen de 3 a 5).
- Les parets cobrixen la casella. Els objectes tenen col·lisió ajustada al dibuix i amb els cantons arredonits. Les flors i els matolls es trepitgen. Les miniatures usen la teua aigua.

**Destruir el nexe**

| Mapa | Simetria | Idea |
|---|---|---|
| Bosc del riu | mirall | Tres camins i tres ponts. Els flancs del bosc amaguen potenciadors. |
| Tundra gelada | mirall | Parets de gel formen un laberint obert. El llac del mig es creua per dos passos. |
| La fàbrica | mirall | Naus amb dipòsits: passadissos curts, moltes cantonades i una sala central. |
| Mines de cristall | diagonal | Galeries que s'encreuen al voltant d'un llac. Cada túnel té el seu premi. |
| La forja del volcà | diagonal | Colades de roca roja partixen el mapa en tres anells. |

**Atrapa la bandera**

| Mapa | Simetria | Idea |
|---|---|---|
| Els dos castells | mirall | Castells amb tres portes, jardí amb laberint de tanques i font central. |
| L'escola | mirall | Aules amb dos portes, passadissos en creu i el pati amb matolls. |
| El temple de la sorra | mirall | Un temple en ruïnes amb oasi: pòrtics, columnes i dos passos laterals. |
| El moll | diagonal | Passarel·les sobre l'aigua: ràpides però descobertes. Les naus són l'amagatall. |
| El barri | diagonal | Inspirat en la teua imatge: carrer amb vehicles, aparcament, bars i patis. |

**Battle royale**

| Mapa | Simetria | Idea |
|---|---|---|
| L'illa | — | Poble, llac, granja, bosc i runes en una illa. La platja és ràpida però descoberta. |
| Poble del desert | — | Carrerons d'adob al voltant d'un oasi. El tresor és al mig, a la vista de tots. |
| La ciutat | — | Carrers amb vehicles, locals amb interiors, aparcament i parc. Moltes portes i cantonades. |
| Bosc encantat | — | Bosc tancat amb clarianes unides per senderes. Perdre's és fàcil; amagar-se, també. |
| Estació nevada | — | Una base polar amb passadissos, un llac gelat i fileres de pins de gel. |

### Menú, idiomes i aspecte
- Menú principal nou, amb accés directe a **MULTIJUGADOR**, i botons **IDIOMA** i **EIXIR**.
- Icona: la **canica original**. La finestra diu **«Canica Volàtil Alpha 1.7»** (a Windows; el text és `GameVersion.WindowTitle`). El nom intern continua sent «Canica Alpha» per no perdre les dades guardades.
- Idiomes: castellà, anglés i hebreu. **Només una part dels textos** (menú, triar partida, sales, lobby, pausa i part d'ajustos); la resta continua en valencià. L'hebreu l'ha de revisar algú que el parle, i la disposició dels menús no està emmirallada. La taula és `Assets/Resources/Idiomes.txt`.
- Barrets nous: **Sultà** (el morat), **Turban** (mocador estampat amb gorro negre, segons les fotos; doble de resolució) i **Copa amb trenes** (redibuixat i més gran). Eren gratis al pilot; ara tenen preu.
- **Qualitats** de barrets i esteles assignades una a una pel consell; **Turban** i **Copa amb trenes**, llegendaris. Taula: `Docs/Consell/2026-11-28-v17/SINTESI.md`.
- Les trenes **es balancegen** en moure't, en partida i a la vista prèvia. L'ombra del jugador va darrere de la skin.
- La vista prèvia de PERSONALITZAR col·loca els barrets igual que la partida.
- Tres caniques **llegendàries** de 16×16 amb l’expressió de Capvespre. **Cristall d’Escarcha** parpelleja. **Brasa Esquerdada** deixa unes poques espurnes i **Eclipsi** porta una estrela menuda amb dos punts de llum. Les dos aures giren i desapareixen uns instants en cada volta. El bucle de 24 fotogrames dura 2,4 s i es veu en partida i en Personalitzar.
- **Corall** fa una ona, **Cosmos** dibuixa una doble hèlix i **Obsidiana** deixa fragments inclinats. La nova estela **Segell lunar** (èpica) deixa anells que s’obrin.

### Arma de rebots
- El Disc de cometa és ara el **Rebotador**, **èpic**, amb icona 16×16, boles de colors, una bola cada **0,28 s** i 4 rebots. Fa **6 de mal directe i 8 amb rebot en PvP**, i **1 directe i 2 amb rebot a la masmorra**.
- **Errors de tir arreglats:** les bales anaven 0,08 per davall de la línia d'apuntat; es perdien en disparar fregant una paret; i en rebotar en un **cantó** eixien amb un angle distint del de la línia.

### Varietat
- Els amulets que han eixit fa poc pesen menys, també d'una partida a l'altra.
- Ordre de les plantes: la 1 és fixa; es poden intercanviar 2↔3, 4↔5 i 6↔7.

### Canvis de combat i moviment

- Els bots es queden al punt d’eixida fins que acaba el compte arrere.
- Durant el compte arrere els cofres no mostren la interacció ni acumulen temps d’obertura. L’amfitrió també rebutja les peticions d’obrir-los fins que comença la partida.
- En Nexe i Bandera, els cofres exclouen les armes del kit inicial (Pistola, Escopeta i Sabre Corall). Les altres armes, com ara l’Arc de llum, poden repetir-se.
- La **Vareta d’espores** aplica fins a tres dosis. Cada dosi lleva vida al cap d’1 i 2 segons. Cada tick fa **1 de mal a la masmorra** i **6 en PvP**.
- Al battle royale cada cofre deixa una arma. Si un bot millora la seua en obrir-lo, deixa l’arma que portava.

### Errors pendents de la 1.6.x
| Error | Estat |
|---|---|
| Ombra davall les parets | **Arreglat** i comprovat en captura. Causa: el mapa d'ombres estava 1/4 de casella més amunt. |
| Botí del boss dins d'una paret | Arreglat; prova del bot en 48 direccions. Falta provar-ho matant un boss. |
| Arma mal superposada en apuntar cap amunt | Canvi fet, **sense comprovar a ull**. Cal provar-ho com en el teu vídeo. |
| Controls que deixen de respondre | **No reproduït.** Hi ha una protecció que desbloqueja si no hi ha cap finestra oberta. |
| Aim del Disc de cometa | **Arreglat** (3 errors, vegeu «Arma de rebots») i comprovat amb bots: la bala s'aparta com a molt 0,014 caselles de la línia amb rebots. |
| Tornar a jugar repetix masmorra, ordre de qualitats, Majúscules + Z, text d'amulets | Al codi ja estaven fets abans de la 1.7. No s'han tornat a provar a mà. |

## Creador de mapes (refet)
Conclusions del consell (simulat): `Docs/Consell/2026-11-29-creador/SINTESI.md`.
- Barres per grups amb **icones**, eina triada en **daurat**, pista a baix i explicació de **com s'usa** cada botó; guia amb «el teu primer mapa en 6 passos».
- **Zoom** màxim igual en tots els mapes, cap al ratolí, i CENTRAR. **Clic dret** esborra; tecles 1–7.
- **Selector de capa** a l'esquerra: un bloc sencer es posa com a **PARET** o **TERRA**; un objecte, només **OBJECTE** (cada casella ho guarda: `MapCell.mode`).
- Paleta en **graella** amb **desplegable de famílies** i pestanyes TOTS · FAVORITS · RECENTS.
- Quadres de mida arreglats. Corregit: arrossegar per damunt de la paleta pintava les caselles amagades.

## Què no entra
- Efectes de mort comprables (la nota deia 1.7 o beta).
- **Fer mapes per als modes** des del Creador: proposta del consell a `Docs/Consell/2026-11-28-v17/SINTESI.md`.
- Un mapa urbà com la imatge de referència (anotat al vault).
- Compilacions de Linux i Android.

## Com s'ha provat (Windows, un sol PC)
**Estat del 29/11/2026, 18:30.** Compilació: `Builds/V170-vesprada/Windows`. Detall al [traspàs](TRASPAS_CODEX_V170.md).
- **Passat:** `masmorra170` (36 pisos generats, clau, emboscada, amulets, mides, ombres, vareta, Capvespre, Seme Inxo en joc, avís i exclusives amagades), `keys150`, `dungeon140`, `amulets150`, `v141`, `bosses150`, `phase0`, `store150`, `maps170` (30 mapes) i `creator170`.
- **Online, dos jocs al mateix PC:** `-botKeys150` i `-botAmulets150` passen als dos costats.
- **PvP amb bots:** nexe 1 passa. Bandera 4 i royale 3 van fallar una vegada i **van passar les dos repeticions**. Fallades vistes: «els tirs rectes van sobre la línia d'apuntat» (0,561) i «mal i cofre paguen: 0 → 8». **Causa desconeguda.** (La sospita que eren els bots actius era errònia: eixes dos comprovacions es fan amb els bots apagats.) El codi de la pistola es comporta igual que abans.
- `solo` és **inestable**: unes vegades s'atura als rebots (també amb el joc de Codex) i una va arribar fins a la Banshee, que no va cridar a temps. No arriba al final.
- **Mirat en captura:** clau flotant, Seme Inxo (quieta, caminant, like i PERSONALITZAR), avís d'assoliment, emboscada i amulet a terra.
- **No provat:** partides amb persones, equilibri, Internet entre dues cases, Batoi, Linux, mòbil i comandament.
