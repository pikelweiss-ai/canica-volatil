# Traspàs per a Codex · Canica Volàtil Alpha 1.7 (pilot) · 29/11/2026

Claude passa el treball a Codex. Llig açò sencer abans de tocar res. El que veu Ferran està explicat a **[PILOT_V170.md](PILOT_V170.md)**.

## 0. Actualització del 29/11 a la vesprada (llig açò primer: mana per damunt del que hi ha baix)
- **El codi de Codex ja està al worktree.** Codex havia treballat en una còpia sense git (`Documents\ChatGPT\Canica Volàtil\CanicaV170-verificacio\Projecte`). Còpia verificada: `Builds\V170-codex-copia-20261129`. Versions del worktree d'abans de fusionar: `Builds\V170-worktree-abans-fusio-20261129`.
- Canvis de la vesprada: vegeu el principi de [PILOT_V170.md](PILOT_V170.md). **Protocol 34**.
- **No pujar res a GitHub** (tampoc el vault) fins que Ferran ho diga. Commit del joc, només si ho demana.
- **Fet i provat** el 29/11 a la vesprada: vegeu «Com s'ha provat» al final de [PILOT_V170.md](PILOT_V170.md).
- Hi ha un ZIP de Windows **pilot** pedaçat: `Builds\V170-vesprada\Paquet\CanicaVolatil-1.7.0-alpha-pilot3-Windows-x64.zip` (dins del joc posa «pilot»).
- **Última ordre de Ferran:** no compilar encara; quan es compile, que siga **Alpha v1.7 oficial**, no pilot. També va demanar compilacions per a **Linux Mint / Ubuntu** i **Android** (amb joysticks), «per si es puja si tot acaba bé».
- **Canviat després de l'última compilació (només comprovat amb `check.sh`, sense compilar):** nom «Alpha v1.7» (`1.7.0-alpha`), text d'ajuda tàctil, barra dels rivals davall, 6 posicions per a la teua vida, barra curta davall del nom, efectes amb icona i temps (`Pvp/PvpEffects.cs`, nou: Unity li crearà el `.meta`), alçades del HUD sense solapes, Seme Inxo amb tots els barrets (`SkinFrames.heads`), preus dels 8 barrets nous i **protocol 35**.
- **Decidit per Ferran:** els barrets nous tenen preu (fet). **Pendent de decidir:** propostes del consell en `Docs/Consell/2026-11-29-interficie/SINTESI.md` (segons dins de la icona, icona d'escut repetida, mòbil).
- Les proves noves (barres, icona de velocitat, barret i estela de Seme Inxo, preus) estan en `NetBot170Pvp`, `NetBotSemeInxo170` i `NetBot170`: **encara no s'han executat**. Cal també un PvP online per a la barra de temps des del client.
- **⚠️ ABANS DE L'OFICIAL:** `ProjectSettings` té `productName: Canica Alpha QA V170` (ho va posar Codex per a aïllar les proves; es va fusionar). Cal tornar-lo a **`Canica Alpha`** o els jugadors perdrien monedes, skins, opcions i mapes. El ZIP pilot3 i les compilacions `V170-vesprada` i `V170-oficial` fetes fins ara porten el nom QA. **Amb el nom bo, les proves amb bots toquen el perfil real:** fes-les amb la compilació QA, o exporta abans `HKCU\Software\DefaultCompany\Canica Alpha` i la carpeta de mapes.
- Candidata per a provar: `Builds\V170-oficial\Windows` (29/11, 19:04; nom QA, sense pedaç CVE: **només per a este PC**). Han passat `bots170 nexus:1` (barres i efectes), `masmorra170` (Seme Inxo amb barret i estela) i `solo170` (preus, amb la compilació anterior, de les 18:5x). No s'han repetit la regressió sencera ni l'online sobre esta compilació (protocol 35).
- **Per a l'oficial:** (1) apartat v1.7 a `RELEASE_NOTES.md`; (2) compilar Windows, Linux i Android amb el **mateix codi** i `-BuildRoot`; (3) repetir proves; (4) pedaç CVE-2025-59489 a Windows i a l'APK (Linux no en necessita); (5) `check-crossplay.ps1` i paquets. `package-alpha.ps1` espera l'APK amb nom `Alpha-v1.7.0` i l'etiqueta actual el genera com `Alpha-v1.7`; a més, `Compress-Archive` s'havia penjat.
- Abans de fer-ho públic: Ferran ha de confirmar que pot usar el vídeo de Seme Inxo i el vídeo del fons del menú.
- ⚠️ El ZIP **no ha de portar PILOT_V170.md com a LLEGIR**: explica com s'aconseguixen les skins secretes. Cal un LLEGIR curt sense secrets.
- ⚠️ No uses `rm` sobre rutes dubtoses i parteix els scripts llargs en fitxers: les ordres molt llargues arriben tallades.
- Proves: les preferències d'abans i després són a `Builds\V170-vesprada\copia-preferencies` (personals, no pujar). Única diferència: `store150` va deixar l'estela Espurnes com a «teua».

> **Estat a les 19:50 del 29/11:** vareta teledirigida també contra rivals i vida pegada a la hotbar, programades (els scripts compilen, **sense provar en partida**). `productName` torna a ser «Canica Alpha». **Windows compilat i empaquetat** amb el pedaç. **Android i Linux s'estaven compilant** quan Ferran se'n va anar: el resultat està en `Builds\V170-final` d'este PC; no dones per fet que han acabat bé sense mirar-ho. Guia: [CONTINUAR_EN_ALTRE_PC.md](CONTINUAR_EN_ALTRE_PC.md). Esta nota mana sobre els punts anteriors de l'apartat 0 (el nom del producte ja està arreglat; el codi està pujat a `origin/alpha/v1.7`).

## 1. On és
| | |
|---|---|
| Carpeta de treball | `C:\Users\Usuario\Documents\Unity\Canica Alpha\Builds\V162V2-worktree` (el nom és antic; és un **worktree**) |
| Branca | `alpha/v1.7` (ix de la V3). **Res no té commit ni està pujat.** |
| Versió | `GameVersion`: «Alpha v1.7 (pilot)», paquet `1.7.0-alpha-pilot`. Finestra «Canica Volàtil Alpha 1.7» |
| Protocol | **30**. ⚠️ Vegeu el pendent 4 |
| Unity | 6000.0.53f1 |
| Compilació | `Builds\V170-pilot\Windows` (eixida) i `Builds\V170-pilot\Jugar` (**còpia des d'on juga Ferran**), dins de la carpeta principal `Canica Alpha` |

**⚠️ No faces `git add -A`.** Hi ha uns 1.000 fitxers modificats que són **soroll d'Unity** anterior a la 1.7 (temes, fonts, prefabs d'enemics…). Els canvis de la 1.7 estan llistats a [Tools/V170/fitxers-canviats.txt](Tools/V170/fitxers-canviats.txt) (la llista es va traure comparant amb l'estat inicial: revisa-la abans de fer un commit). Fes commit **només quan Ferran ho demane**.

## 2. Regles (a més d'`AGENTS.md`)
- Valencià, informal. Ferran està aprenent: explica pas a pas les mecàniques.
- Sempre **Canica Alpha**, mai «Canica 1». No tanques ni sobreescrigues el joc si Ferran l'està jugant.
- Els «consells d'alter egos» són **simulacions**: digues-ho sempre (ningú ha jugat).
- **Les skins noves s'han d'ensenyar a Ferran abans de posar-les.**
- No esborres dades de Ferran. **La prova antiga `editor160` esborra els blocs favorits i recents del Creador.** Fes còpia abans (`reg export "HKCU\Software\DefaultCompany\Canica Alpha" fitxer.reg`). N'hi ha una del 29/11 a `Builds\V170-pilot\copia-preferencies\` (carpeta principal). No la pugues enlloc: són dades personals.
- Fora del pilot no hi ha res distribuït amb estos canvis. Qualsevol ZIP de Windows s'ha de **pedaçar** (CVE-2025-59489) amb `Builds\SecurityPatch\Tool\UnityApplicationPatcherCLI.exe -windows -unityPlayerLibrary <UnityPlayer.dll>` (eixida 0 o 183) i comprimir amb `%SystemRoot%\System32\tar.exe -a -cf` (Compress-Archive es penjava).

## 3. Com treballar
Les eines són a **`Tools/V170/`** (abans estaven en una carpeta temporal; comprovat el 29/11 que des d'ací generen els mapes idèntics).

```powershell
bash Tools/V170/check.sh
```
Compilació ràpida de tots els scripts (sense Editor) amb el compilador d'Unity. Si no ix cap línia amb `error`, compila.

```powershell
.\Tools\Build\build-alpha.ps1 -Target Windows -BuildRoot "C:\Users\Usuario\Documents\Unity\Canica Alpha\Builds\V170-pilot"
```
Compilació d'Unity. `BuildWindows` regenera abans el catàleg de blocs i el contingut amb els scripts d'`Assets/Editor`. **No pot haver-hi cap procés del joc executant-se des de `...\V170-pilot\Windows`.**

**Obrir-li el joc a Ferran** (sempre des de la còpia, per a poder compilar mentre juga):
`robocopy Windows Jugar /MIR /XD *DoNotShip* /XF *.pdb *.log build-result*` i `Start-Process Jugar\CanicaAlphaReview.exe`. Si el joc de `Jugar` està obert, no el sobreescrigues.

**Proves amb bots** (`-canicaBot <rol>`):
- `Tools/V170/test-bots.ps1 -Exe <exe> -Out <carpeta> -Role bots170 -Cases @('nexus:1','flag:4','royale:3')` (mode:número de mapa 1..5). Comprova bots, Lean, amulets, botigues, monedes, tirs i apuntat, bandera als matolls, minimapa, zona i fletxa.
- `-Role maps170 -Cases @('nexus:0','flag:0','royale:0')`: els 15 mapes (forats, marques, matolls, cofres, cures, aigua, botigues, bots caminant).
- `-canicaBot creator170`: el Creador (cap botó en tapa un altre, icones, zoom, eina marcada, selector de capa, paleta, clic dret).
- `Tools/V170/test-v170.ps1 -Exe <exe> -Out <carpeta>`: solo, royale, nexe, bandera i entrada tardana. `Tools/Net/test-online.ps1`: la bateria online.
- Sense `-Shots` van **sense finestra** (`-batchmode -nographics`) i no molesten. Amb `-Shots <carpeta>` obrin finestra i fan captures: només si Ferran no està jugant.

**Mapes PvP:** `Assets/Scripts/Pvp/PvpMaps.g.cs` i `Assets/Resources/PvpMaps/*.png` **es generen: no els edites a mà.**
- Dibuixos: `mapes-equips.js` (ASCII, mig mapa + simetria) i `mapes-royale.js`. Motor i comprovacions: `mapkit.js` (terra trepitjable, marques accessibles, ≥2 rutes, vora de paret, cofres, cures, mercaders i màquines).
- `node Tools/V170/provar-mapes.js ./Tools/V170/mapes-equips.js eq` (comprova i fa previsualitzacions) i `node Tools/V170/exportar.js` (escriu el .cs i les miniatures).

**Art generat per codi** (tots escriuen directament a `Assets`): `icones.js` (icones del Creador), `potenciadors.js` (el PNG el va escriure un script puntual: si els canvies, escriu `all.Escut/Mal/Velocitat` a `Resources/Pixel/PvpItems/`), `cotxes.js`, `batut.js`, `lean2.js`, `rebotador16.js`, `catifa.js`, `nexus.js`, `hats.js` + `gen-cs.js` (barrets i `CosmeticsV170.cs`). Les `.meta` es van crear copiant la d'un sprite semblant.

## 4. Coses que cal saber abans de tocar el codi
- **Aigua:** va a la capa de líquid: **es travessa i alentix** (és la mecànica original). Els bots no la travessen. Als mapes PvP es pinta amb el RuleTile original (`Resources/AiguaOriginal.asset`) i davall se li posa el terra veí.
- **Catàleg de blocs:** `BlockCatalogBuilder` el regenera des d'`ArtNou_v1.4/Blocs/<família>/*.png`. Ara en són **642** (les proves `catalog160` i `almanac150` ho comproven).
- **Qualitats:** `ChestRarity.PocComu` (= «Especial», verd) val **4** a l'enum però va **entre Comú i Rar**. Compara sempre amb `CosmeticStore.Rank()`.
- **PvP:** l'amfitrió porta vida, monedes, nexes, banderes i zona (`PvpMatch`). Els rivals tenen una `PvpTarget` amb `EnemyHealth`, i així totes les armes funcionen. Els amulets de PvP s'apliquen a `PvpMatch` (a `RunAmulets`, `PvpGame` desactiva els efectes de masmorra). Els bots (`PvpBots`) només corren a l'amfitrió.
- **Botigues:** cada `Shop` té un `uid` (0/1 a la masmorra; per casella als mapes). A PvP es paga amb `Fighter.coins`. Les monedes es guarden en acabar (`BankCoins`), **desactivat quan hi ha `-canicaBot`**.
- **Creador:** `MapEditor.cs` + `MapEditor.Toolbar.cs` + `MapEditor.Palette.cs`. `MapCell.mode`: 0 com el bloc · 1 paret · 2 terra. Els noms dels botons («Boto X», «Cel·la x,y», «Bloc id», «Favorit id») els usen les proves.
- **Apuntat:** la bala calcula el rebot **des del principi del tram** (`Projectile.PlannedContact`), igual que la línia d'apuntat. No ho tornes a calcular amb el pas d'un sol fotograma.

## 5. Estat de les proves (29/11/2026)

**Compilació de Windows disponible:** la de les **01:42**. **No porta** els últims canvis del Creador: paleta en graella, desplegable de famílies, selector de capa, `MapCell.mode`, explicacions noves i guia. Estos **només** han passat `check.sh`.

**Passat amb la compilació de les 01:42** (sense finestres):
- `bots170` nexus:1, flag:4 i royale:3: **PASS** (bots, Lean i bossa, amulets que es conserven, bandera als matolls, màquina, mercader, monedes, Rebotador, apuntat amb rebots —s'aparta com a molt 0,014— i tirs rectes).
- `maps170` (els 15 mapes) i `creator170` (el Creador **anterior**): PASS. Detall a l'apartat 5.1.

**No s'ha provat:**
- El Creador nou en joc. Les comprovacions noves de `creator170` (selector, famílies, mode guardat i codi de compartir) **no s'han executat mai**.
- `editor160` (actualitzada per a les pestanyes, sense executar), `test-v170.ps1`, `test-online.ps1` i les antigues `solo`, `v141`, `amulets150`, `keys150`, `bosses150`, `catalog160`, `mapdata160`, `almanac150` i `store150`. Poden fallar per canvis volguts: preus nous, tres amulets passen a especials, el Rebotador i els 642 blocs.
- A ull (les proves sense finestra no fan captures): verí i fletxa, minimapa, barra dels nexes, finestra de botiga amb VENDRE, qualitats a l'inventari, cotxes en joc, Creador. Ferran sí que ha jugat versions anteriors d'esta nit i ha dit que el Creador (primera versió nova) estava «PERFECTE» tret dels quadres de mida (arreglats).
- Partides amb persones, equilibri, 3–4 jugadors reals, Internet entre dues cases, Batoi, mòbil i comandament.

### 5.1. Ronda sense finestres amb la compilació de les 01:42
| Prova | Resultat |
|---|---|
| `bots170` nexus:1 · flag:4 · royale:3 | PASS |
| `maps170` nexus (5 mapes) | PASS |
| `maps170` bandera (5 mapes; 2 mercaders i 2 màquines a cada un) | PASS |
| `maps170` battle royale (5 mapes; 3 mercaders a cada un) | PASS |
| `creator170` (versió **anterior** del Creador, sense les comprovacions noves) | PASS |

Observació: **La ciutat té 11 màquines expendedores** (3 col·locades per les botigues i 8 que ja eren decoració del mapa i ara funcionen). Els altres mapes de battle royale en tenen 3. Si Ferran en vol menys, lleva `OB('Maquina_vending')` del `dress` de La ciutat a `mapes-royale.js` i torna a exportar.

## 6. Pendents, per ordre
1. **Compilar** amb els últims canvis del Creador, passar `creator170` (i `editor160` amb còpia de preferències), mirar-lo amb captures i **obrir-li el joc a Ferran** des de `Jugar`.
2. **Cosmètics (petició oberta de Ferran, 29/11):** consultar el consell (simulat) sobre **barrets, esteles i skins noves amb aura i molt xules**, tenint en compte les qualitats; **esteles amb patrons o formes** (no només en línia recta); i **canviar un poc** les que ja hi ha i s'assemblen massa. **Les skins, ensenyar-les primer** (imatges) i esperar el vist-i-plau. Qualitats actuals: `CosmeticStore.Assigned` i `Quality`.
3. **Regressió** completa (apartat 5) i arreglar el que falle.
4. **Abans de compartir cap ZIP:** pujar el **protocol a 31**. Els ZIP antics del pilot (`Paquet`, `Paquet2`) diuen 30, però els missatges i el format dels mapes han canviat. Després, `Paquet3` pedaçat, amb `PILOT_V170.md` com a `LLEGIR-PILOT.md`.
5. Actualitzar `PILOT_V170.md` («Com s'ha provat») i el vault (`C:\Users\Usuario\memoria-claude`: `git pull --rebase` abans, i commit i push després).
6. Avisar Ferran d'una cosa que encara no se li ha dit: si algun dia el joc es publica en una botiga, la cura **Lean** (beguda amb codeïna a la cultura rap) pot **pujar la qualificació d'edat** (referència a drogues). Decidix ell.

**Per a la v1.8 (apuntat el 29/11, no entra en la 1.7):** mode **1v1**; es trien les armes i qui no és l'amfitrió pot **suggerir** les que vol; amb mapes del mode i la resta per concretar amb Ferran (vegeu `Docs/ROADMAP.md`).

**Apuntat per a més avant:** fer mapes per als modes des del Creador (fase A del consell), marcador final i protecció en reaparéixer, segells al Creador i els errors antics de l'apartat «Errors pendents» de `PILOT_V170.md`.

## 7. Documents
- [PILOT_V170.md](PILOT_V170.md): tot el que porta la 1.7, explicat per a Ferran.
- `Docs/Consell/2026-11-28-v17/SINTESI.md` (qualitats, modes, Creador), `Docs/Consell/2026-11-29-creador/SINTESI.md` i `Docs/Consell/2026-11-29-preus/SINTESI.md`.
- Vault: `Canica Volàtil - Alpha 1.7.md` i `Canica Alpha.md` (totes les peticions de Ferran).
