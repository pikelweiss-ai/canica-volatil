# Alpha 1.7.1 · pilot (1/12/2026)

Branca `alpha/v1.7.1` (surt de `alpha/v1.7`). **Publicada el 5/12/2026** com a release **Alpha v1.7.1** (etiqueta `v1.7.1-alpha`, commit `e8ae199`; `main` avançat a la branca). Protocol **38**: tots els jugadors necessiten la mateixa versió.
La finestra diu **«Canica Volàtil Alpha v1.7.1»** (es calcula sola des de `GameVersion.Number`). `productName` continua sent «Canica Alpha» perquè no es perda el progrés.

Origen de les peticions: notes de Ferran (30/11 i 1/12), la ressenya de **Marc** (l'única de GitHub que es fa servir; la resta eren broma) i el consell de 18 alter egos sobre el battle royale (`Docs/Consell/2026-12-01-battle-royale/SINTESI.md`).

## Què porta
### Mode nou: 1 contra 1 (versió primerenca)
- Al millor de **3 rondes**. En morir no reapareixes fins a la ronda següent (compte enrere de 4 s). Si algú ix, guanya qui queda.
- L'amfitrió tria de **1 a 4 armes** (16 possibles) a la pantalla de mapa; qui no és l'amfitrió **en suggerix** (apareixen marcades amb `*`) i l'amfitrió decidix. L'armament és igual per als dos i no cau en morir.
- Es pot jugar **contra un bot** (usa les armes triades). Només dos jugadors: si entra una persona, el bot se'n va.
- Mapes propis (vegeu baix). Les cures i potenciadors del mapa reapareixen.
- Pendent per a la 1.8 (de les teues notes): rondes configurables, marcador final, cures/amulets i triar si hi ha amulets.

### Battle royale (consell)
| Cosa | Abans | Ara |
|---|---|---|
| Inici de la zona | 45 s | **30 s** |
| Tancament | lineal, 240 s, al mig del mapa | **lineal, 150 s, al mig del mapa**; acaba als **180 s** (−37 %). *(2/12: tornat al sistema antic, més ràpid; ja no hi ha fases)* |
| Radi inicial | 75 % de l'ample | **75 %** (com abans) |
| Mal de la zona | 5/s fix | **6/s fix** |
| Centre de la zona | sempre el mig | sempre el mig |
| Cercle següent | no es veia | ja no cal (el codi del cercle blanc continua, apagat); avís de 5 s |
| Llegendàries | al centre (9 de 10 mapes) | **Mapes nous: 1 al mig (Volcà de Brases) o 4 simètriques (Fortalesa dels Anells)**, el joc no les mou. Mapes de la 1.7: `SpreadLoot` encara en deixa 3 entre el 22 i el 38 % |
| Empat de zona | guanyava el segon | guanya qui tenia més vida |
| Mal màxim per segon (tots els PvP) | 60 | **50** |
| Llançaflames / Minigun / Sniper | tots al topall | **1 / 2 / 50 per impacte** (~30/s, ~40/s i calen dos trets) |
| Amulets en morir | es perdien | **cauen on mors**; mort = no pots tocar-los |
| Amulets que no es noten (Marc) | sense avís | **avís en pantalla** (nom, text, icona, so) i la descripció diu SEMPRE o QUAN PASSA |
| Probabilitat d'amulet | fixa | +8 % per cada cofre sense amulet |

### Torreta (tots els PvP)
Abast **4,5** (abans 7), dura **25 s** en PvP, **la pot trencar un rival** (1–3 cors segons el mal del tret) i **no dispara mai al seu amo** ni a altres torretes. A la masmorra no canvia.

### Ressenya de Marc (només el que cap)
- «Les passives funcionen quan els dona la gana» → avisos d'amulets (dalt).
- «Armes semblants / el Llançaflames té poc combustible» → armes diferenciades a PvP i **Llançaflames 450 trets** (abans 300).
- **No fet** (cal parlar-ho amb Ferran): hebreu (cal algú que el llisca), skins de banderes (es mostren abans), enemics amb patrons complexos, nivells/classes i mode amb final (idees grans).

### Arreglos de la teua llista
- Fantasma transparent (en fase): **no es pot colpejar**.
- Vareta curativa: cura **tots** els ferits del tret; en solitari ja no ix dels microbosses ni Mímics.
- Clau del boss: si mor o ix qui la porta, **cau on estava ell** (abans tornava al lloc d'origen). Qui la deixa caure no la torna a agafar durant 1,2 s.
- Ixes d'una partida PvP: deixes les armes i cures (si ixes tu) i els amulets (ho fa l'amfitrió). Si et tiren o perds la xarxa, només cauen els amulets.
- Torreta a PvP (vegeu dalt) i amulets dels morts.

### Canvis demanats per Ferran després de provar-la (1/12, nit)
- **Lobby: «MAPA CREAT»** sempre visible. En prémer-lo ix la llista dels teus mapes del Creador (o un avís si no en tens) i **CANCEL·LAR**. En triar-ne un passa a ser el mapa i el mode de la sala. Es juga també online (el mapa s'envia als companys).
- **Sniper i Arc de llum a càrrega total: 50 de mal** a PvP. Els bots feien 48 amb el Sniper perquè el seu tret es calculava a banda: ja usen el mateix 50.
- **Rebotador: si la bola ha rebotat, fa el doble** (PvP 6 → 12; masmorra 1 → 2). Un sol rebot ja compta x2, no puja més.

- **Editor de mapes:** els blocs es veuen igual de plens en un mapa de 64x64 que en un de 16x16 (el buit entre caselles i el marge ara són proporcionals). Clicar un bloc ja triat de la paleta el **desselecciona**.
- **Troncs:** `Tronc_caigut` ara és **rectangular** (opció L1) i `Tronc_caigut_cap` queda com l'R1 amb els 4 píxels marcats en roig omplits de marró. Opcions i eina: `Tools/V171/troncs.py`.
- **Drac de paper:** barret redibuixat amb la **forma 2** triada per Ferran (banyes de cérvol ramificades daurades i cara menuda); les altres opcions són a `Tools/V171/troncs/drac_formes.png`.
- **Barrets més alts (consell):** Sultà +0,11, Drac de paper +0,10 i Barret de medusa +0,14 de l'ample de la canica (`HatFit.RaisedBy`). Al joc ara respiren, però **el nom del jugador ara puja fins a la punta del barret** (l'últim píxel opac) i queda sempre a la mateixa distància d'ella que del cap sense barret (`PlayerCosmetics.CreateHat`; també per als companys, `NetAvatars`; això últim sense provar online). Les skins animades conserven el càlcul d'abans. A PERSONALITZAR el barret ja es veia més separat que en partida i ara ho està més: cal revisar-ho.
- **Torreta rival i `fix170`:** una prova de zona/amulets va fallar dos cops pel gas del battle royale i s'ha fet més robusta; la del nexe 11 va fallar una vegada i després passar tres.

## Què NO s'ha fet (de la teua llista)
Menú invisible amb Escape, botigues que «a voltes no compren», marcador de la dreta que no mostra jugadors nous, Professor Infernal (mal als pupitres), enemics de mida diferent, textura del tronc, Ploma de fènix, estadístiques de la pantalla de mort, kippà, escut de mirall que no para bales de rivals, Rebotador x2, bosses repetits, monedes del PvP per posició, reconnexió com a mort. Estan apuntats a `Canica Volàtil - Alpha 1.7.md` del vault.

## Com s'ha provat (Windows, un sol PC, bots · 1/12/2026)
Compilació: `Builds/V171-test/Windows` (Unity 6000.0.53f1). Eina: `Tools/V171/compile.ps1` i `Tools/V171/test-v171.ps1`.
- **Passat:** `solo`, `royale`, `nexus`, `flag` i `late` (`test-v170.ps1`, dos processos); `duel170` (3 rondes, armes, bot, final); `maps170` dels mapes nous (BR 11–12, nexe 11, bandera 11: accessibilitat, cofres, mercaders, ombres, bots); `fix170` als tres modes (zona per fases, torreta rival com a diana, amulets que cauen, mort que no els toca); i la regressió antiga: `keys150`, `amulets150`, `phase0`, `store150`, `masmorra170`, `dungeon140`, `v141`, `bosses150`, `creator170`, `catalog160`, `solo170`.
- **Vist en captura:** la pantalla de triar armes del 1 contra 1, el marcador de rondes i el missatge final.
- **No provat:** persones jugant, Internet entre dues cases, Batoi, Linux i Android (cal compilar-los), els avisos d'amulets a ull (els tests comproven la lògica, no com es veu), l'equilibri de les armes i de la zona, i el 1 contra 1 entre dos humans (el bot sí).
- Una compilació de Windows va fallar una vegada pel compilador de shaders de Unity (error intern «Not connected») i va passar en repetir-la.

## Eines noves
- `Tools/V171/mapes171.py` (Python, no cal Node): genera `PvpMaps.171.g.cs` i les miniatures dels 7 mapes. `PvpMaps.g.cs` ara diu `Generated` en lloc de `All` i `PvpMaps.171.cs` els ajunta.
- Mapes (en ordre; 2/12: Port de les Faroles retirat): BR 11 Volcà de Brases, 12 Fortalesa dels Anells; 1 contra 1: Arena de la plaça, El pont trencat, Laberint de gel; nexe 11 El far del cap; bandera 11 El mercat d'hivern. **Les miniatures són simples (colors plans)**: Ferran les pot refer.

## Feedback de Ferran després de provar-la (1/12/2026, nit) · FET el 2/12 (menys el 1)
1. **Torreta enemiga: tornar a revisar** si es pot disparar i trencar. **ENCARA PENDENT:** només comprovat amb bots; cal provar-ho jugant.
2. ~~Llevar el mapa «Port de les Faroles».~~ **Fet.** Els BR nous passen a ser 11 Volcà de Brases i 12 Fortalesa dels Anells.
3. ~~Miniatures amb textures.~~ **Fet:** `mapes171.py` pinta cada casella amb el seu bloc real (6 px per casella, com les de la 1.7). Les de colors plans queden a `out/preview/marques-*.png` (amb cofres i eixides) només per a revisar.
4. ~~Zona del BR: sistema antic, més ràpida.~~ **Fet:** un sol cercle cap al centre, comença als 30 s, 150 s de tancament (acaba als 180 s), 6 de mal per segon. Sense fases, sense centre mòbil i sense cercle blanc.
5. ~~Zones inaccessibles i ítems atrapats.~~ El generador comprova que totes les eixides, cofres, objectes i mercaders s'arriben a peu i que no hi ha caselles caminables aïllades (0 als 7 mapes), i el bot de mapes mira que res quede tapat. **Falta saber què era la roca i la casella marcades en roig a la captura del Volcà**: si és una altra cosa que l'accessibilitat, cal que ho diga Ferran.
6. ~~Llegendàries justes.~~ **Fet:** Volcà = 1 al centre del cràter; Fortalesa = 4 simètriques (gir de 90°) a radi 15. El joc no les mou als mapes nous (`PvpMaps.IsNew171`). Els mapes de la 1.7 continuen amb `SpreadLoot` (3 repartides).
7. ~~Neu: petjades ocasionals i rotades.~~ **Fet:** 1,2 % de les caselles (abans 5 %), sense camins de petjades (els camins ara són de grava) i cada petjada gira i es gira com un mirall segons la casella (`PvpMaps.ToMapData`), igual a tots els PCs. Val també per als mapes de neu de la 1.7.

## Escut de mirall i número de mal en PvP (2/12/2026) · protocol 37
- **Escut de mirall (PvP):** l'amfitrió para (`PvpMatch.ShieldBlocks`) qualsevol colp contra qui té l'escut alçat si l'atacant està dins de l'arc de l'escut (120° + 8° de marge): trets, flames, cops. Funciona contra jugadors, bots i amfitrió. No para pel darrere ni amb l'escut baixat. El colp parat no gasta el topall de l'atacant i ix «PARAT» + espurnes als dos (missatge `PvpHitFx`, id 139). La torreta, el gas i les espores no passen per ací.
- **Número de mal:** ja no el calcula el PC de qui dispara (ixia 48 amb el Sniper encara que el llibre feia 60). Ara l'amfitrió, després de llibre, ràbia, esmoladora i topall, envia el mal real a qui ha colpejat (també al nexe). Excepció: la torreta rival continua amb el número local.
- **Prova:** `fix170` en royale, nexe i bandera (escut de cara/d'esquena/baixat). Compilació `Builds\V171-c\Windows`. Sense provar amb dues persones: el número del client viatja per xarxa.

## Balanç PvP: Sniper/Arc més lents, barra d'escut, torreta (2/12/2026)
- **Sniper i Arc de llum (50 de mal):** en PvP tarden un **40 % més** (`PvpMatch.WeaponTimeScale`, 1,4): el Sniper passa d'1,7 s a ~2,4 s entre trets i l'Arc de llum triga ~1,7 s a carregar-se del tot (abans 1,2 s). Els bots ho apliquen igual. Fora de PvP no canvia res. El 40 % és una decisió meua dins del 30–50 % de la nota: si cal, ajustar `SlowWeaponFactor`.
- **Sub-barra groga d'escut:** davall la barra de vida de cada jugador (també els companys) apareix una barra groga fina amb l'escut que li queda (de 40). La teua, només si tens la barra «com la dels rivals».
- **Torreta:** només dispara a rivals (mai companys ni el seu amo ni altres torretes); afegida una comprovació explícita de company (abans ja no n'hi havia diana, ara és doble garantia).
- **Prova:** `duel` i `fix170` royale/nexe PASS (comprova el factor 1,4). Compilació `Builds\V171-e\Windows`. Sense provar jugant: com se sent el Sniper/Arc, la sub-barra groga a la pantalla i la torreta contra companys reals.
- **Comprovat amb bot (fix170 royale/nexe/bandera):** el Sniper tarda 2,38 s entre trets (2,09 s amb el rellotge de sorra), l'Arc carrega fins a 1,68 s, la barra groga apareix davall la vida a mitja amplada amb 20 d'escut i desapareix sense escut, i un company no es compta com a rival. Nexe: una vegada va fallar «l'escut d'esquena no para el colp» i va passar en les dues repeticions (intermitent, sense causa buscada).

## 1 contra 1: preparació dins de la partida + resta de pendents (2/12/2026, vesprada) · protocol 38
- **Preparació dins de la partida (1 contra 1):** les armes ja no es trien al lobby. En entrar a la partida hi ha una fase de **PREPARACIÓ** (`PvpMatch.Prep`, fins a 300 s) amb un panell com el del Creatiu (`Pvp/DuelPrepUI.cs`): llista amb icona, raresa i `[X]` per a les triades (1–4), botó **LOOT A TERRA: SÍ/NO** i botó **COMENÇAR**. L'amfitrió ho decidix; l'altre jugador ho veu en directe i pot suggerir armes (★). En COMENÇAR hi ha 5 s de compte enrere i cadascú rep les armes (`GiveLoadout`); els bots també (`RefreshDuelWeapons`).
- **Loot a terra (1 contra 1):** posar-lo a NO treu els potenciadors (velocitat, mal, escut) i les cures de terra per a tota la partida (`PvpMatch.LootOn`). Els mapes de 1 contra 1 no porten cofres ni mercaders. L'estat (preparació, armes, suggeriments, loot) viatja a l'estat de la partida; per això el protocol puja a **38**.
- **Escape invisible (arreglat, causa trobada):** `GameplayMenu.OnDisable` amagava el seu `Canvas` quan el jugador es desactivava (morir) i no el tornava a mostrar en reactivar-lo (reviure, reconnectar). L'Escape «obria» el menú (bloquejava el moviment) però no es veia. Ara `OnEnable` el torna a mostrar.
- **Botigues «compra i no compra»:** quan l'amfitrió no podia cobrar la compra no contestava res i el client esperava 3 s. Ara sempre contesta (`Shop.Deny`/`Refuse`): «No s'ha pogut comprar». Una de les causes possibles que queda: la màquina s'embussa un 3 % (és a posta).
- **Ploma de fènix:** en reviure es veu «PLOMA DE FÈNIX! Reneixes» i **es gasta i desapareix de la ranura** (masmorra i PvP).
- **Estadístiques de mort:** afegides **dany rebut**, **vida recuperada** i **cures consumides** (`RunStats`).
- **Bosses sense repetir:** `DungeonGenerator.ChooseBoss` tria per pis entre el boss del tema i les seues variants preferint els que encara no han eixit; només es torna a començar quan han eixit tots. Pisos 1–6 sempre distints. Determinista (llavor + pis), igual a tots els PCs.
- **Professor Infernal:** només fa mal a qui està damunt d'un pupitre marcat (abans a tothom, menys al pupitre segur).
- **Monedes PvP per posició:** al battle royale la 2a posició dona 10 monedes i la 3a 5 (la 1a ja en donava 20; cada kill 12). El topall per partida continua en 100.
- **Esbossos de kippà** per a decidir (no posats al joc): `Tools/V171/out/kippa-opcions.png`.
- **Proves amb bots:** duel (amb preparació i sense loot), mapes royale, solo, royale/nexe/bandera host+join, `fix170` ×3 (amb el menú visible en reactivar), amulets150 (Ploma gastada), masmorra170 (bosses sense repetir) → PASS. Compilació `Builds\V171-g\Windows`.
- **Encara sense fer:** marcador de la dreta amb jugadors que entren tard (no trobada la causa al codi), botí en reconnectar a la masmorra, enemics de mides diferents (pot ser l'elit +25 %, els escuts o el líder dels llops: cal saber quins), hebreu, skins de banderes (ensenyar abans), enemics amb patrons complexos, kippà (triar disseny), provar tot amb persones/Internet/Linux/Android.

## Rectangle negre del lobby, kippà i llistat de NO FET (2/12/2026, vesprada)
- **Rectangle negre al lobby (arreglat):** era l'**ombra** del botó MAPA CREAT: es va crear al centre i el botó es va moure després, però l'ombra no el seguia. `ShadowFollower` ara segueix la posició i la mida del botó, i el text dels botons s'ajusta a la seua mida (abans «MASMORRA» s'eixia del botó). Botó «BATTLE ROYALE» passa a «ROYALE» per a què càpiga.
- **Kippà (v3):** de vellut blau amb costures i vora de plata amb estrelles (referència de Ferran), calota petita sense visera, qualitat **rara**. Se sosté al cap: s'enfonsa un poc (`PlayerCosmetics.RaisedBy` -0,16) perquè s'abrace a la canica i no flote. Sense veure-la dins del joc: cal mirar-la a PERSONALITZAR.
- **Marcador de la dreta:** provat amb bots (amfitrió + un que entra tard): els dos veuen els dos noms i el «2/4». **No he pogut reproduir el bug amb 2 jugadors**; cal provar amb 3 o 4 persones.

### Llistat de NO FET (de la 1.7.1)
1. **Botí que es perd en reconnectar o ser expulsat a la masmorra cooperativa** (inventari i botí de terra). Només està fet a PvP.
2. **Marcador de la dreta amb jugadors que entren tard:** no reproduït (funciona amb 2); prova amb 3–4 persones.
3. **Enemics de mides diferents:** només hi ha causes a posta (elit +25 % de la sala amb columnes, guerrer d'escut més gran, líder dels llops 1,2×, i escales de prefab de 0,75 en alguns). Cal que Ferran diga quins veu més grans.
4. **Torreta rival:** comprovar jugant que es pot disparar, trencar i que et dispara.
5. **Volcà de Brases:** què era la roca/casella marcada en roig a la captura de Ferran.
6. **Skins de banderes:** cal ensenyar-les abans de posar-les.
7. **Hebreu:** revisar-lo amb algú que el llisca (dreta a esquerra, text mixt, menús).
8. **Enemics amb patrons complexos i nivells/classes** (ressenya de Marc): sense dissenyar.
9. **Masmorra repetitiva als pisos alts:** més temàtiques i algun ganxo. Sense dissenyar.
10. **Textura del tronc:** triar una de les 12 opcions de `Tools/V171/troncs/` (Drac de paper ja fet).
11. **Monedes PvP:** posició/kills només al battle royale; falta decidir límit per dia, quins modes paguen i comptador a part.
12. **Sniper «48»:** el número ja ve de l'amfitrió i dona 50 a les proves; falta mesurar-ho jugant amb i sense llibre.
13. **Vareta màgica en PvP en línia:** confirmar jugant (rivals, no companys).
14. **Provar amb persones, Internet, Linux Mint, Android;** compilar Linux i Android; cap commit de `alpha/v1.7.1` encara.
15. **Fluix:** la prova `fix170` nexe falla a vegades en «l'escut d'esquena no para el colp» i `solo` és inestable; sense causa trobada.

## Estat en acabar el 2/12/2026 (nit)
- **Última compilació:** `Builds\V171-h\Windows\CanicaAlphaReview.exe` (la `V171-g` és igual però sense la prova visual de la kippà; el text de canvis de la kippà s'ha afegit després de les dues, cal una compilació nova per veure'l dins del joc).
- **Fet avui:** escut de mirall i número de mal real; bloc battle royale i mapes; Sniper/Arc més lents, barra groga d'escut, torreta vs companys; preparació del 1 contra 1 dins de la partida (armes + loot); Escape invisible, botigues que no contesten, Ploma de fènix, estadístiques de mort, bosses sense repetir, Professor Infernal, monedes BR per posició; rectangle negre del lobby i text dels botons; kippà blava (rara) que s'abraça al cap.
- **Cap commit encara** a `alpha/v1.7.1` (tot sense commit al worktree). Res publicat, `main` i la release intactes.
- **Demà:** mirar el llistat de NO FET d'adalt; Ferran provarà tot el que ha eixit avui. Preguntes obertes: què era la roca marcada en roig del Volcà; quins enemics veu més grans; si fer commit de `alpha/v1.7.1` i compilar Linux i Android.

## Amulets amb client en línia (4/12/2026)
- **Nota de Ferran:** «els amulets no van als clients» (pedra afiladora, cor de dragó). 
- **Prova nova:** `-botAmuletsHit171` (amfitrió `-canicaBot host -botMode dungeon` + client `join`, `Net/NetBotAmuletsHit171.cs`). L'amfitrió equipa cada amulet al client; el client colpeja la còpia d'un enemic, es fa mal, etc.; l'amfitrió mesura el mal real. Ha passat amb 16 amulets: Pedra afiladora (7), Llibre (15), Cor de dragó (13), Gota de verí, Ferradura, Rellotge, Imant, Cor de pedra, Ull, Mirall, Dent (cura al client), Sort (cofre), Estrella, Espines, Escut de vidre, Ploma.
- **Conclusió:** per les dades **funcionen als clients**. El que no es veia era el **mal real**: el client només veu el mal de l'arma (el càlcul el fa l'amfitrió). **Arreglat:** l'amfitrió envia `CoopHitFx` al client amb el mal real i el client mostra un número daurat.
- **Panell «Amulets de l'equip»:** mogut més avall perquè no tape el marcador de la sala.
- **No provat:** amb persones, amb 6 jugadors, en PvP (allí els amulets els aplica `PvpMatch`) ni amulets agafats a terra o de cofre en partida real.
- Build: `Builds\V170Workspace\Builds\V171-k\Windows\CanicaAlphaReview.exe`. Passen també `duel`, `amulets150` solo i `-botAmulets150` en línia.

## Amulets al mapa lliure (4/12/2026)
- **Fet:** al mapa lliure (escena del Creatiu) ja hi ha amulets. El panell Creatiu té una pestanya **AMULETS**: clica per posar-te'l o llevar-te'l; amb les 3 ranures plenes canvia l'última. La hotbar mostra les ranures. Cada visita al mapa lliure comença sense amulets. També en línia: el client amb Creatiu demana l'amulet a l'amfitrió (`CreativeMode` acció 5, `RunAmulets.CreativeToggle`). L'Estrella caiguda cau sola (el Creatiu crida `RunAmulets.Tick`).
- **Codi:** `RunAmulets.FreeMap` (amb `Enabled`), `LocalPlayer` (ja no depén del generador de masmorres), `NetCoop` accepta l'estat d'amulets al mapa lliure.
- **Proves:** `-canicaBot freemap170` (solo, amb captures a `Tools/V171/out/freemap`) i `-botFreeAmulets171` (amfitrió `-botMode free` + client). Passen. També `-botAmuletsHit171`, `-botAmulets150` i `amulets150` solo.
- **Intermitent:** `amulets150` solo va fallar una vegada a «Escut de vidre: colp parat i 15 s» i després va passar 3 vegades seguides. Causa no trobada (no toca la zona del mapa lliure).
- **No fet:** activar PvP entre jugadors al mapa lliure (PvpMatch viu a l'escena de la masmorra; seria una versió «barata»: només que els tirs facen mal entre jugadors, sense rondes).
- Build: `Builds\V170Workspace\Builds\V171-m\Windows\CanicaAlphaReview.exe` (inclou la línia nova del text de canvis).

## PVP lliure al mapa lliure (4/12/2026)
- **Fet (versió barata):** en una sala de **mapa lliure**, l'amfitrió té al panell Creatiu un botó **PVP: NO/SÍ**. Actiu, els jugadors es fan mal entre ells amb tirs i cops (sense rondes, equips ni puntuació). Es veu «PVP ACTIVAT» a dalt i un avís a tots. Els que entren després reben l'estat.
- **Regles:** el mal l'amfitrió; **un cor = 20 punts del PvP** (vida de 100 repartida en 5 cors). Els amulets compten per a l'Escut de vidre i la Ploma (passen per `PlayerHealth`); **no** s'aplica Llibre ni Cor de dragó contra jugadors. Si caus (0 cors) reapareixes al punt inicial amb tota la vida (com al mapa lliure normal). El veneno no fa res especial.
- **Codi:** `Pvp/FreePvp.cs`, `PvpTarget` (diana també sense `PvpMatch`), `EnemyHealth.PvpColp` (guarda sense partida), `CreativeMode` (botó), `NetCoop` (`FreePvpState`=141, `FreePvpHitReq`=142; estat enviat en entrar tard).
- **Proves:** `-botFreePvp171` (amfitrió `-botMode free` + client): sense PVP no fa mal; amb PVP, client → amfitrió (1 cor) i amfitrió → client (2 cors); en desactivar-lo no passa res. També passen `-botFreeAmulets171`, `-botAmuletsHit171`, `freemap170`, `duel`, royale i nexe. Captura: `Tools/V171/out/freepvp/freepvp-panell.png`.
- **No provat:** amb persones, amb armes reals (minigun, flames...), amb més de dos jugadors. Falta decidir: missatge de qui ha matat a qui, equips o immunitat en reaparéixer, i si el Llibre/Cor de dragó han de comptar.
- Build: `Builds\V170Workspace\Builds\V171-p\Windows\CanicaAlphaReview.exe` (inclou tot el de hui i el text de canvis).

## Torreta i nerfs provats amb bots (4/12/2026)
- **Torreta en PvP, dos jocs al mateix PC** (`turrethost170` + `turretjoin170`, `Net/NetBotTurret171.cs`; l'amfitrió usa `-botCodeFile` i el client `-botJoin code-file:`): **passa**. La torreta de l'amfitrió dispara al rival i **mai al seu amo**; a la pantalla del client, la còpia no apunta a l'amo; el rival la trenca amb 3-4 trets de 20 i la torreta desapareix a les dos pantalles; la torreta del client dispara a l'amfitrió i no al seu amo. Mal: 6 per tret, ~2,4 trets/s, uns 15 per segon (un jugador de 100 cau en ~7 s d'exposició).
- **No provat:** torreta contra un company d'equip (cal 3 persones; hi ha una comprovació de codi), ni jugant amb persones.
- **Taula de mal per segon en PvP** (`-canicaBot dps170 -batchmode`, `Net/NetBotDps171.cs`; nominal, sense dispersió ni distància; l'amfitrió limita a **60 per segon** per atacant, `MaxDamagePerSecond`):
  Llançamines 96 · SMG 78 · Ballesta de cristall 57 · AK-47 47,5 · Escopeta 42 · Minigun 40 · Shuriken 40 · Espasa de vidre 34 · Llançaflames 30 · Ballesta/Làser 30 · Arc de llum 28,6 (amb càrrega lenta) · Sniper 21 (50 de mal).
- **Lectura:** Llançaflames i Minigun **ja no són els més forts** (30 i 40). Els que sobresurten són **Llançamines** (96, sols el topall de 60 el frena) i **SMG** (78, també topall). Cal decidir si nerfegem eixes dues.
- Build: `Builds\V170Workspace\Builds\V171-r\Windows\CanicaAlphaReview.exe`.

## Nerfs aplicats: SMG i Llançamines (4/12/2026)
- **SMG:** 4 de mal per impacte en PvP (abans 6): uns **52 per segon** (abans 78, que només frenava el topall de 60).
- **Llançamines:** **15 per explosió** en PvP (abans 24): uns **60 per segon** (abans 96). Codi: `PvpMatch.WeaponPvpDamage` i `Fx.Explode` (mines contra un rival). Els bots usen els mateixos valors.
- **Llançaflames (30) i Minigun (40)** no s'han tocat.
- **Provat amb bots:** taula de DPS (`dps170`), una mina fa exactament 15 a un rival en línia (a `turrethost170`), i passen `duel`, royale, nexe, bandera i `solo170`. **No provat amb persones.** Si passa que SMG o Llançamines queden fluixes, els valors estan en una sola línia.
- Build: `Builds\V170Workspace\Builds\V171-t\Windows\CanicaAlphaReview.exe`.

## Mal sobre 5, torreta rework, PVP lliure amb vida de 100, escut i kippà HD (4/12/2026, nit)
- **Mal de PvP sobre 5** (`PvpMatch.DamageScale` 6 → 5): una arma de mal 1 lleva 5, de 2 lleva 10, de 3 lleva 15. Ajustats: Pedra afiladora +5, Espines 5, veneno 10 en 3 s (2 ticks de 5), Rebotador rebotat 10. SMG 4 i Llançamines 15 (nerfs). El topall és **50 per segon** per atacant (no 60 com vaig dir abans).
- **Torreta en PvP (també al PVP lliure):** **barra de vida de 60 punts amb icona (cor) i el número**; en lloc de 5 cors. **Abast 3,5** (abans 4,5), **un tret cada 0,6 s** (abans 0,4), i **bales molt ràpides i visibles** (velocitat 30, 5 de mal) en lloc d'un raig instantani. Les bales les veuen tots (`Msg.TurretShot`), així la torreta **mira i dispara visiblement al rival** (el bug de «no em mira a mi»: la còpia remota no tenia el jugador local com a objectiu; ara l'amo emet cada tret i les còpies el mostren). Mai dispara al seu amo.
- **PVP lliure:** ara amb **barra de vida de 100** (com els modes PvP): barra a baix, barra damunt dels altres jugadors, sense cors; en caure a 0 reapareixes. Les torretes funcionen també al mapa lliure (dianes, bales i barra). L'Escut de vidre i la Ploma compten.
- **Escut de mirall:** revisat amb prova de bots: **para** els colps de front (±68°) i el veneno, **no para** de costat, d'esquena, amb l'escut abaixat ni amb altra arma. Té **5 s d'energia** (després s'esgota 1 s): per això «no tapa sempre». **Falta provar l'alçat real amb persones.**
- **Kippà HD:** nova de 32 píxels d'ample (el doble) segons la foto de Ferran: cuir blau amb panells cosits, vora de plata i estel de David de plata. Generada amb `Tools/V171/kippa-hd.ps1`.
- **Proposta de rework** del Làser i armes paregudes: `Docs/PROPOSTA_REWORK_ARMES_PVP.md` (només proposta).
- **Proves** (`Tools/V171/test-pairs.ps1`, dos jocs al mateix PC): `turret`, `shield`, `freepvp`, `freeamulets`, `hit` passen; `duel` passa. Pendents de repassar en aquesta build: royale/nexe/bandera i mapa lliure solo.
- Build: `Builds\V170Workspace\Builds\V171-w\Windows\CanicaAlphaReview.exe`.

## Ajustos d'armes, parpelleig de vida, AK i cofres verds (4/12/2026, nit)
- **Decisions de Ferran sobre la proposta de rework** (detall a `Docs/PROPOSTA_REWORK_ARMES_PVP.md`, secció 6): Ballesta de cristall 7 per bala i cadència 0,72 s (també a la masmorra); Arc de llum 40 en PvP i 7 a la masmorra; Minigun 3 per bala; Llançaflames 2 per impacte (mateix DPS nominal que la Minigun, 60); Vareta màgica 5 en PvP. Fets a `PvpMatch.WeaponPvpDamage`, `PlayerAttack.Special.FireCharged` i els assets `BallestaCristall`/`AK47`.
- **AK-47** més lenta: cadència 0,1263 → 0,15 s (també a la masmorra).
- **Arreglat:** al PVP lliure (`FreePvp.On`) les armes no usaven els mals fixos (només valien a `PvpMatch.Active`); ara sí (`Projectile.HitEnemy`).
- **Parpelleig de vida:** `Pvp/HudHitFlash.cs`: en rebre mal la barra de vida (PvP i PVP lliure) parpelleja en roig i es sacseja ~0,45 s. Els cors de la masmorra NO tenen aquest efecte (ho va demanar per a la barra de vida).
- **COFRES VERDS** (`ChestRarity.PocComu`, el «loot verd»): sprites `Cofre_PocComu(_Obert).png` (el comú amb les bandes de metall en verd), prefab i tile, i entrada al catàleg `NetContent`. El cofre verd dona només armes verdes; **el cofre comú ja no en dona**. A la masmorra, un 40 % dels cofres «comuns» que s'assignen a l'atzar són verds (`DungeonGenerator.GreenChestShare`; la sala inicial segueix amb cofres comuns). L'editor de mapes i el Creatiu també els tenen. L'ordre de qualitats és comú < verd < rar < èpic < llegendari: **no comparar `ChestRarity` amb `>=`**, usar `ChestTier.Tier/Next` (a `Chest.cs`).
- **Moneda de la sort:** puja una qualitat de veritat: comú → verd → rar → èpic → llegendari (abans comú → rar). Proves actualitzades.
- **Build:** `ChestPrefabCreator.CreateAll()` ara s'executa dins de `NetContentBuilder.Build()` (la fa servir el build) perquè prefabs, tiles i catàleg es regeneren sols.
- **Proves:** `solo` (inclou el cofre verd), `amulets150`, `catalog160`, parelles i els modes, a la build `V171-z`. `almanac150` falla en TOTES les builds, també a V171-k (és anterior: «veure blocs a la masmorra no els desbloqueja»); no té a veure amb això.
- **Cofres llegendaris del battle royale (a petició de Ferran):** torna la distribució de la 1.7: **UNA llegendària al centre** i la resta de cofres d'altres qualitats. S'ha tret el repartiment `SpreadLoot` de la 1.7.1 (3 llegendàries repartides) i els mapes de la 1.7 queden com estaven dissenyats. A la **Fortalesa dels Anells** (que en tenia 4 simètriques) `PvpArena.OneCenterLegendary` deixa només el cofre més al mig com a llegendari i les altres 4 baixen a èpic. Volcà de Brases ja tenia 1 al centre. La prova de mapes (`NetBot170Maps`) ara exigeix exactament 1 llegendària i prop del centre als mapes nous de royale. **Així se substituïx el que diu l'apartat 6 d'adalt («4 simètriques»).**
- **Aim tallat per les parets** (com al Brawl Stars): `PlayerAttack.ClipAimAtWall` retalla la longitud de l'aim a la primera cosa que aturaria la bala (arbres, cases, caixes...; NO enemics, rivals ni jugadors). No afecta cos a cos, armes de col·locar (Torreta, Mines) ni el Disc (que ja dibuixa els rebots). Prova `solo`: paret a 3 → aim a 2,86; sense paret arriba al final. **No provat amb mans reals** (només la mesura de la longitud).
- **Cofres verds als mapes de PvP:** `PvpArena.GreenSomeCommonChests`: uns 2 de cada 5 cofres «comuns» dels mapes passen a verds (càlcul fix per posició, simètric respecte a l'eix vertical perquè els equips tinguen el mateix). Els mapes d'equips amb cofres rars/èpics no canvien.
- **Kippà:** mida definitiva 57 % de la canica (`fitSize 56`); a Ferran li pareix bé («el kippa ya te el tamany bo»).
- **Build:** `Builds\V171-z6`. Passen `solo`, mapes royale/nexe/bandera, royale/nexe/bandera, parelles i duel (provats en builds anteriors, mateix codi llevat de l'aim i els cofres de mapes).
- **Pendent (demanat per Ferran):** MÉS MAPES NOUS basats en els que ja hi ha, amb la mateixa essència. Cal dissenyar-los (veure PROPOSTA al final de la conversa); les eines JS dels mapes no es poden executar (no hi ha node): caldria generar-los en C# o PowerShell.

## Més mapes PvP nous, 2a tanda: 11 mapes (4/12/2026)
**Encàrrec de Ferran:** «més mapes nous basant-se en els que ja tenim, pareguts amb la mateixa essència». Ara hi ha **11 mapes més** (en total 30 de la 1.7 + 7 + 11 = 48). Van **al final** de cada mode, així els números dels mapes antics no canvien. No s'ha tocat cap mapa existent.

| Mode | Mapes nous | Mida | Idea |
|---|---|---|---|
| **Battle royale** (3) | **Oasi perdut** · **El port vell** · **La vall nevada** | 54×54 | Oasi: llac amb illeta i 4 ponts + ruïnes. Port: dos canals amb ponts, magatzems i «caixa forta» al mig. Vall: poble de muntanya amb font gelada i 2 llacs glaçats. |
| **Nexe** (3) | **El pantà de les canyes** · **Camí de les caravanes** · **L'avinguda** | 60×40 | Riu pantanós amb 3 passarel·les · caravanserrall al mig amb 4 portes i murs de roca · avinguda amb rotonda i blocs de pisos. |
| **Bandera** (3) | **La granja del riu** · **El tauler d'escacs** · **El fort de neu** | 60×40 | Riu, graners i camps de gira-sols · tauler gegant amb peces blanques/negres · cada equip dins el seu fort de gel i un estany al mig. |
| **1 contra 1** (2) | **El jardí de bardisses** · **El cercle de pedra** | 33×22 | Laberint de bardisses · cercle de pedres amb entrada pels dos costats. |

- **Com es fan:** `Tools/V171/mapes172.py` (Python; reutilitza el motor de `mapes171.py`: catàleg de blocs, validació, miniatura amb textures). Escriu `PvpMaps.172.g.cs` (`Extra172`) i les miniatures `Assets/Resources/PvpMaps/mapa38…mapa48.png`. Per regenerar: `py Tools/V171/mapes172.py --install` (valida i, si tot va bé, copia el `.cs` i les miniatures; també escriu previsualitzacions a `Tools/V171/out/preview`). **Sí que hi ha Python** (`py`, 3.13) en este PC, malgrat el que deia l'encàrrec. `PvpMaps.171.cs` ara fa `Generated + Extra171 + Extra172` i `IsNew171` també val per als nous (lògica de «UNA llegendària al centre» i de cofres verds).
- **Temes nous:** desert, pantà, granja, ciutat i escacs (a `mapes172.py`); la resta reutilitzen els de la 1.7.1 (moll, hivern, gel, castells...). Les peces de l'escacs són `Castell_blocs` a un costat i `Castell_fosc` a l'altre.
- **Royale:** com els altres nous: 8 eixides a la vora, 8 comuns (2 de cada 5 es fan verds en jugar), 6 rars, 4 èpics i **UNA llegendària al centre**, 5 potenciadors, 3 mercaders + 3 màquines, línia de visió ≤9 caselles al quadrat central. **Nexe/bandera:** simètrics de mirall, 4 eixides per equip, 4 cofres (2 rars + 2 èpics), cures, 1 mercader + 1 màquina per costat, ≥3 rutes diferents fins a la base rival. **Duel:** simètric, 2 cures + 1 potenciador de mal al centre, 2-5 rutes.
- **Validació del generador:** els 11 passen (accessibilitat, cofres, mercaders, simetria, rutes, línia de visió).
- **Proves amb bots (build `Builds\V170Workspace\Builds\V171-maps5\Windows\CanicaAlphaReview.exe`, totes PASS):** `test-v171.ps1 -Only mapsroyale,mapsnexus,mapsflag,duel` (aigua original, cofres, mercaders, ombres de paret sense forats, camí dels bots, exactament 1 llegendària als royale nous) i `test-v170.ps1 -Only royale,nexus,flag`. **Prova nova per al 1 contra 1:** `Net/NetBot172Duel.cs` (rol `mapsduel172`, registrat a `NetBot.cs`) recorre els 5 mapes de duel (terra a totes les caselles, marques lliures, ombres, miniatura, el bot rival es mou): PASS. Ús: `-canicaBot mapsduel172 -botExpect 1`.
- **Captures amb finestra (`-botShots`):** a `Builds\V171-maps5\Shots` (vista general de cada mapa).
- **Troballa sobre els bots (no tocada):** a `PvpBots.Objective`, un bot amb la vida plena que passa a **menys de 3 caselles** d'una cura la té per objectiu i **no s'hi mou més** (la cura no es consumix). Per això en dos mapes nous les cures anaven just a la sortida de la base i la prova de nexe va fallar («bots quiets»); les vaig moure a racons i interiors lluny dels camins. Pot passar també als mapes antics amb cures prop de les rutes. **Pendent:** arreglar-ho al bot (p. ex. ignorar les cures si la vida és plena).
- **No provat amb persones.** Falta jugar-los per veure si l'equilibri i la mida agraden; les cobertures i la mida dels camins estan fixades per números, no per sensació.
- **Sense commit** (branca `alpha/v1.7.1`).

## Mapes PvP TEMÀTICS, 3a tanda: 9 mapes i 29 blocs nous (4/12/2026)
**Encàrrec de Ferran:** mapes amb temàtiques ben diferents (centre comercial, restaurant, nau espacial, laboratori...), amb blocs nous si cal. Ara hi ha **9 mapes més** (57 en total: 30 + 7 + 11 + 9), també **al final** de cada mode. No s'ha tocat cap mapa ni bloc existent.

| Mode | Mapes nous | Mida | Idea |
|---|---|---|---|
| **Battle royale** (3) | **El centre comercial** · **El palau de gel** · **La nau perduda** | 54×54 | Centre: 8 botigues amb prestatgeries, cafeteries, escales mecàniques i un quiosc de vidre al mig amb la llegendària. Palau: sala del tron amb la llegendària, fossat glaçat amb 4 ponts, 4 torres i jardí de glaç. Nau: pont de comandament amb finestres a l'espai, sala de màquines, hangar, criocàmeres, jardí hidropònic i el reactor al mig. |
| **Nexe** (2) | **El restaurant** · **El laboratori** | 60×40 | Restaurant: una cuina a cada punta (el nexe és dins), menjador amb 12 taules per costat, barra al centre, terrassa al nord i magatzem al sud. Laboratori: sales de control, labs amb bancs i centrifugadores, cambra de bobines Tesla al mig i tubs de cobertura. |
| **Bandera** (2) | **L'aparcament** · **L'hospital** | 60×40 | Aparcament: files de cotxes, pilars, carrer central amb passos de vianants. Hospital: habitacions amb llits, sala d'espera, passadís llarg i dos quiròfans a l'eix. |
| **1 contra 1** (2) | **La cuina** · **El passadís de la nau** | 33×22 | Cuina de restaurant (fogons, neveres, illes) · passadissos metàl·lics al voltant del reactor, amb airlocks. |

- **Com es fan:** `Tools/V171/mapes173.py` (reutilitza el motor de `mapes171.py` i `mapes172.py`) → `PvpMaps.173.g.cs` (`Extra173`) + miniatures `mapa49…mapa57.png`. `py Tools/V171/mapes173.py --install`. Primer crida `blocks173.py`, que **afig blocs al final de `Blocks` i `Alphabet`** de `PvpMaps.g.cs` (els índexs antics no canvien; l'`Alphabet` ja estava ple i ara continua per Latin Extended-A/B: 111 → 237 caràcters). `PvpMaps.171.cs` suma `Extra173` (també a `IsNew171`).
- **29 blocs nous al catàleg** (de 642 a 671; `BlockCatalogBuilder` els crea sols en cada build a partir de `ArtNou_v1.4/Blocs/<família>/`; cap bloc existent ha canviat). **Només els terres de la família `Terres` són caminables**, per això:
  - **14 dibuixats de nou** (`Tools/V171/blocs173.py`, 16×16 en l'estil dels altres): terres `Nau_placa`, `Nau_placa_fosca`, `Nau_pont`, `Nau_airlock`, `Escala_mecanica`; parets `Nau_casc`, `Nau_panell`, `Nau_finestra` (vidre amb estrelles); objectes `Nau_consola`, `Nau_consola_cap`, `Nau_reactor`, `Nau_motor`, `Nau_caixa_carrega`, `Nau_criopod`. Contacte: `Tools/V171/out/blocs173-sheet.png`.
  - **15 terres caminables copiats** d'altres famílies (el dibuix és el mateix, però ara a `Terres`): `Terrazzo`, `Moqueta_oficina`, `Linoleum_verd/blau`, `Rajola_cuina_negra`, `Rajola_cuina`, `Rajola_hospital`, `Rajola_quirofan`, `Passadis_linia`, `Rajola_lab_blanca`, `Sol_epoxi`, `Sol_reixa`, `Sol_perill`, `Nau_reixa`, `Nau_antilliscant`.
  - A més, els mapes fan servir ~100 blocs que ja existien al catàleg (Cuina, Laboratori, Hospital, Oficina, Moderns, Port...) i que ara també són a `Blocks`.
  - Col·lisions: un bloc fora de `Terres`/`Vegetacio` és sòlid i para les bales (`breakable` només és informatiu a l'Almanac), així que les prestatgeries, consoles, fogons, llits i cotxes es comporten com la resta d'objectes.
- **Proves actualitzades:** `catalog160` i `almanac150` tenien fixat «642 blocs»; ara «671».
- **Validació del generador:** els 9 passen, i a més una comprovació nova de **cures lluny dels camins dels bots** (vegeu la troballa de la tanda anterior).
- **Proves amb bots, build `Builds\V170Workspace\Builds\V171-maps6\Windows\CanicaAlphaReview.exe`, totes PASS:** `test-v171.ps1 -Only mapsroyale,mapsnexus,mapsflag,duel`, `test-v170.ps1 -Only royale,nexus,flag`, `mapsduel172` (ara 7 mapes de duel) i `catalog160` (671 blocs).
- **Captures amb finestra (`-botShots`)** de cada mapa nou a `Tools/V171/out/remot3` (vista general amb textures reals).
- **No provat amb persones.** Falta veure si l'equilibri i les mides agraden. `almanac150` continua amb el fallo que ja tenia (no és d'això).
- **Sense commit ni push** (la decisió és de Ferran).

## Retocs de Ferran (5/12/2026): torreta, vida en pausa, zona, tremolor i mapes
Ferran va provar el build `V171-maps6` i va demanar això (tot fet, sense commit ni push):
- **Torreta (PvP):** el canó **gira cap al rival més prop dins de l'abast** (3,5 caselles) i **ho veuen totes les pantalles** (cada còpia calcula el rival amb les posicions de la xarxa; mai mira un company d'equip). **Dispara a qualsevol rival dins de l'abast, es moga o no** (Ferran, 5/12/2026: la primera versió no disparava a qui estava quiet i era un error). `PlayerAttack.Special.cs` (`TrackRivals`, `BarrelAngle`, `WatchedRival`), `PvpMatch.AreOpponents`, `FreePvp.TryPosition` (també al PVP lliure). La prova `turrethost170`/`turretjoin170` comprova: client quiet → rep bales, canó apuntant (host i còpia remota), client bellugant-se → també.
- **Bug del menú de pausa:** la barra de vida del PvP eixia per damunt del menú perquè el HUD PvP i el menú de pausa tenien el mateix `sortingOrder` (90). Ara el HUD és 88.
- **Roig i sacseig de la barra de vida:** per defecte, **la meitat** que abans; a **Ajustos > OPCIONS > «Roig i sacseig de la vida (PvP)»** una barra de 0% (res) a 100% (com abans). `GameOptions.HitFlash` (`Opt_HitFlash`, defecte 0,5), `HudHitFlash` l'aplica a l'amplitud del sacseig i a l'alfa del roig.
- **Zona del battle royale ben centrada:** el centre era la casella `size/2`, que als mapes de mida parella (tots els de 54 i 56) cau mitja casella cap a dalt i a la dreta. Ara és el **mig exacte** (`PvpMatch.MapCentre`). La prova `maps170` comprova que `ZoneCentre` coincideix amb el mig geomètric del terra en tots els mapes de royale.
- **Mapes retocats** (`mapes172.py`/`mapes173.py`, nous ajudants `strip` i `fix_los_open`; la línia de visió es refà amb obstacles **sols i escampats**, no en fila):
  - **Oasi perdut:** fora tots els cactus fins a 12 caselles de l'illeta i 2 de cada 3 en la resta.
  - **El port vell:** el cofre del mig té **8 entrades** (sense la corona de caixes, només una caixa a cada diagonal i els 4 barrils de les cantonades).
  - **La vall nevada:** fora les pedres de les carreteres (a partir de 7 caselles del centre).
  - **El centre comercial:** fora els setos i 3 de cada 4 carrets fins a 20 caselles del centre.
  - **El palau de gel:** fora les pedres de la illa de marbre; la visió es refà amb glaç solt.
  - **La nau perduda:** la sala del reactor i els passadissos nord/sud ja no tenen la columna de consoles i caixes; es creua de costat a costat.
  - Els cactus/plantes **trencables** no s'han fet: `breakable` és només informatiu al catàleg i fer-ho vol dir sincronitzar-ho per xarxa (queda com a idea).

## Traducció completa del joc: castellà, anglés i hebreu (5/12/2026)
**Encàrrec de Ferran:** traduir TOT el joc als idiomes que té, i que tot text nou es traduïsca sempre. Abans la taula només tenia el menú principal.
- **Com funciona** (`Loc.cs`): cada text de TextMeshPro es busca, just abans de pintar-lo, a `Resources/Idiomes.txt` + `Resources/Traduccions/*.txt` (generats). Ara admet: frases exactes, **patrons** amb `{0} {1}` (noms i números; els trossos que tenen traducció exacta, com qualitats o noms d'armes, també es tradueixen), **llistes** separades per comes, **trossos** `~` dins de textos compostos, **vinyetes** (`·  `) i **etiquetes** (`<color>`, `<noparse>`, `<mark>`...) al voltant del text. Els textos que el codi torna a escriure en valencià a cada fotograma es retraduixen abans de pintar (`Loc.Sweep`, cridat des de `TypographyPump`).
- **Fonts de les traduccions:** `Tools/V171/loc/parts/*.txt` (format `valencià ## castellà ## anglés ## hebreu`): 01 interfície · 02 xarxa i PvP · 03 almanac/armes/enemics/cosmètics · 04 mapes · 05 editor i creatiu · 06 patrons · 07 novetats · 08 restes · 10 blocs (generat per `gen-blocs.py` a partir de `blocs-arrels.txt`). `py Tools/V171/loc/build.py` valida (4 columnes, mateixos `{n}`, sense repetits) i escriu `Assets/Resources/Traduccions/`. Unes **2.300 frases** (inclosos els 657 noms de blocs, els 57 mapes amb descripció i tot l'historial de novetats).
- **Comprovar què falta:** `py Tools/V171/loc/check.py` (frases del codi sense traducció; els noms interns de GameObject apareixen però no es veuen) i, amb el joc, `-canicaLang 1|2|3 -canicaLocLog <fitxer>` apunta cada text visible sense traduir. El bot `-canicaBot locwalk171` recorre menú, multijugador, personalitzar, almanac, ajustos, controls, novetats, triar partida, editor i masmorra amb pausa; amb `-botShots <carpeta>` fa captures (`Tools/V171/out/idiomes/lang1|2|3`). Els tres scripts de proves (`test-v170.ps1`, `test-v171.ps1`, `test-pairs.ps1`) accepten les variables d'entorn `CANICA_TEST_LANG` i `CANICA_LOC_LOG`.
- **Resultat:** el recorregut de pantalles deixa només textos d'escena amagats d'abans («Jugar», «Volver», «Enter text...») i dades de prova; les partides PvP (royale, nexe, bandera, 1 contra 1, torreta, PvP lliure, escut, amulets) tampoc deixen res sense traduir en anglés i hebreu.
- **Norma:** tot text nou es tradueix als tres idiomes (a `CLAUDE.md` i a la memòria). Dubtes de noms: preguntar a Ferran. Per a l'hebreu convé la revisió d'un parlant natiu.
- **Dubtes pendents per a Ferran:** «Rei Llim» en hebreu (`מלך הסליים`), l'enemic «Malo», «Esporer» i els noms inventats («Ciclotep», «Seme Inxo», «Cristall d'Escarcha»).
