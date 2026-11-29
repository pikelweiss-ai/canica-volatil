# Canica Volàtil · Alpha 1.7 · LLIG-ME PER A CONTINUAR EN UN ALTRE PC

Escrit el 29/11/2026 cap a les 19:55.

## ⭐ SI ETS CLAUDE (o un altre assistent) EN L'ALTRE PC: COMENÇA PER ACÍ

Ferran t'ha passat el ZIP `CanicaVolatil-1.7-per-a-emportar.zip` o este repositori. L'altre Claude ho va deixar així el 29/11/2026. **No tens la conversa ni la seua memòria: tot el que cal està escrit.**

### Com parlar i normes de Ferran
- Valencià informal. Ferran està aprenent: **explica pas a pas** les mecàniques i les animacions. Respostes clares i curtes.
- En este compte també pot parlar Víctor, el seu pare; si no està clar qui és, pregunta.
- Projecte **Canica Alpha**, mai «Canica 1». El joc 2D usa **TextMeshPro**.
- **Mai** contrasenyes, tokens ni claus al repo. Els inicis de sessió (GitHub, Unity) els fa Ferran.
- **No publiques** cap release, etiqueta ni toques `main` sense que ell ho diga.
- Les **skins noves s'ensenyen a Ferran abans** de posar-les.
- No tanques ni sobreescrigues el joc si l'està jugant. No esborres dades seues.
- No digues que una cosa està provada si no l'has executada. Les estimacions de temps, amb marge: Android va tardar molt més del que s'havia dit.
- Vault: `git pull --rebase` abans de llegir; després de modificar, `add`, `commit` i `push`.

### Què has de fer, en este orde
1. **Llig:** esta guia sencera → [TRASPAS_CODEX_V170.md](TRASPAS_CODEX_V170.md) (apartat 0 i la nota abans de l'apartat 1; **si alguna cosa antiga contradiu esta guia, mana la guia**) → [PILOT_V170.md](PILOT_V170.md) → [Docs/ROADMAP.md](Docs/ROADMAP.md). En el vault: «Perfil.md», «Canica Alpha.md» i «Canica Volàtil - Alpha 1.7.md».
2. **Posa't al dia:** si Ferran et dona el ZIP, el codi de dins pot ser una còpia vella. Fes el `git clone` del §3.2 (o `git pull` si ja hi és) i usa **la guia del repositori**. El `codi.zip` és només per si no hi ha Internet.
3. **Comprova l'equip** (Unity 6000.0.53f1 i mòduls, Git, `gh`, Node) i digues a Ferran què falta. Els programes i descàrregues, amb el seu permís. No dones per fet les rutes `C:\Users\Usuario\...`: són de l'altre PC.
4. **Pregunta a Ferran què vol fer primer.** El que quedava per fer per a tancar la 1.7 era:
   - compilar **Android** i després **Linux** (§3.5), amb Windows en el mateix `-BuildRoot` si has de fer `check-crossplay.ps1`;
   - posar el pedaç a l'APK i empaquetar (veges baix);
   - afegir-los a la release **en esborrany**;
   - provar la vareta al PvP i la vida damunt de la hotbar.

### Empaquetar i afegir a l'esborrany
- **Linux:** copia `<BuildRoot>\Linux` en una carpeta nova **sense** el que continga `DoNotShip` o `BackUpThisFolder`, ni `*.pdb`, `*.log` o `build-result.txt`. Afig un LLEGIR curt (**sense explicar les skins secretes**) i executa:
  `node Tools/Release/package-linux.mjs <carpeta> CanicaVolatil-Alpha-v1.7-Linux-x86_64.tar.gz`
- **Android:** posa el pedaç (§3.6) i anomena el resultat `CanicaVolatil-Alpha-v1.7-Android.apk`. L'eina l'has de baixar de security-patches.unity.com **demanant permís abans**.
- **Sumes:** baixa o localitza el ZIP de Windows ja pujat (**no el recomprimisques**) i fes `SHA256SUMS.txt` amb les tres, amb finals de línia LF.
- **Pujar:** `gh release upload v1.7.0-alpha <fitxers> --repo pikelweiss-ai/canica-volatil`. L'esborrany ha de continuar sent esborrany.
- ⚠️ L'esborrany apunta al commit amb què es va compilar Windows (només han canviat documents després). Si canvies **codi**, cal recompilar i substituir també Windows, i actualitzar el commit de destí abans de publicar.

## 0. Resum en 1 minut
- **Què és:** joc 2D pixel art de caniques fet amb **Unity 6000.0.53f1** (projecte «Canica Alpha»). Té masmorra procedural, cooperatiu online, modes PvP, creador de mapes i personalització.
- **Versió:** Alpha v1.7 (`1.7.0-alpha`), **protocol online 35**. Tots els jugadors necessiten la mateixa versió.
- **Branca:** `alpha/v1.7` en `github.com/pikelweiss-ai/canica-volatil` (**repo públic**). Sense etiqueta, sense release i sense tocar `main`.
- **Notes:** `github.com/pikelweiss-ai/memoria-claude` (privat), branca `main`.
- **Windows:** compilat i empaquetat amb el pedaç de seguretat; també pujat a GitHub en una **release en esborrany** «Alpha v1.7» (sense publicar). **Android i Linux:** Ferran va parar la compilació a les 20:0x; **s'han de compilar a l'altre PC** (§3.5) i afegir-los a l'esborrany amb `gh release upload v1.7.0-alpha <fitxers> --repo pikelweiss-ai/canica-volatil`.

## 1. Què hi ha dins del ZIP `CanicaVolatil-1.7-per-a-emportar.zip`
| Fitxer | Què és |
|---|---|
| `LLEGIR-PRIMER.md` | Esta guia. |
| `codi.zip` | Tot el projecte d'Unity (Assets, Packages, ProjectSettings, Tools, Docs), tal com està al git. **Sense** `Library`, `Builds` ni historial de git. |
| `notes-obsidian.zip` | El vault d'Obsidian. **Notes personals: no compartisques l'enllaç del Drive.** |
| `CanicaVolatil-Alpha-v1.7-Windows-x86_64.zip` | El joc per a Windows, llest per a jugar o passar a Carles. |

**No hi va:** el progrés del joc (monedes, skins, opcions), els mapes que has creat (`%USERPROFILE%\AppData\LocalLow\DefaultCompany\Canica Alpha\Mapes`; copia'ls a mà si els vols), la memòria de Claude, l'eina del pedaç de seguretat, cap clau de signatura, i les compilacions d'Android i Linux.

## 2. Només jugar
Extrau `CanicaVolatil-Alpha-v1.7-Windows-x86_64.zip` en una carpeta nova i obri `CanicaAlphaReview.exe`. Per a jugar junts: JUGAR > ONLINE; un crea la sala i l'altre entra amb el codi.

## 3. Continuar desenvolupant

### 3.1 Instal·lar
- **Git** i **GitHub CLI**. Inicia sessió tu amb `gh auth login`.
- **Unity Hub** amb sessió iniciada i llicència personal, i l'editor **6000.0.53f1** amb els mòduls **Windows**, **Linux Build Support (Mono)** i **Android Build Support** (SDK, NDK, OpenJDK).
- **Node.js** (eines de `Tools/`). Per a regenerar els dibuixos de les skins, també ffmpeg (les rutes d'eixes eines són les d'este PC i s'han de canviar).
- **Obsidian**.

### 3.2 Baixar (opció bona: Git)
```powershell
git clone --branch alpha/v1.7 https://github.com/pikelweiss-ai/canica-volatil.git "Canica Alpha"
```
```powershell
gh repo clone pikelweiss-ai/memoria-claude "$env:USERPROFILE\memoria-claude"
```
**Sense Internet (només amb el ZIP):** extrau `codi.zip` en una carpeta nova «Canica Alpha» i `notes-obsidian.zip` en `memoria-claude`. Podràs obrir i compilar, però sense historial: no treballes així si després has de pujar canvis; fes el `clone`.

### 3.3 Obrir
Unity Hub → **Add → Add project from disk** → carpeta «Canica Alpha». La primera vegada tarda molt perquè crea `Library`. En Obsidian, obri la carpeta `memoria-claude` com a vault. Usa sempre este projecte, mai «Canica 1».

### 3.4 Si treballes amb Claude o un altre assistent
Digues-li: **«Llig CONTINUAR_EN_ALTRE_PC.md, TRASPAS_CODEX_V170.md (apartat 0) i PILOT_V170.md abans de tocar res.»**

### 3.5 Compilar
Amb Unity tancat, des de la carpeta del joc (canvia `Windows` per `Android` o `Linux`; fes Android abans que Linux, perquè Linux deixa el projecte en mode PC):
```powershell
.\Tools\Build\build-alpha.ps1 -Target Windows -BuildRoot Builds\V170
```
En este PC: Windows va tardar 4 minuts. **Canviar a Android va tardar molt més de 20 minuts**; compta-ho.
- Comprovació ràpida dels scripts (Git Bash, després d'obrir el projecte una vegada): `bash Tools/V170/check.sh`.
- Proves amb bots: `Tools\V170\test-bots.ps1 -Exe <exe> -Out <carpeta> -Role masmorra170 -Cases @('solo:0')`.
- ⚠️ **Les proves escriuen en les preferències del joc** (`HKCU\Software\DefaultCompany\Canica Alpha`). Exporta la clau abans, o prova amb un `productName` distint i torna'l a «Canica Alpha» abans de repartir res.

### 3.6 Abans de repartir
- **Pedaç CVE-2025-59489** en Windows i Android amb *Unity Application Patcher* (de security-patches.unity.com). Linux no en necessita.
  - Windows: `UnityApplicationPatcherCLI.exe -windows -unityPlayerLibrary <UnityPlayer.dll>`
  - Android: `UnityApplicationPatcherCLI.exe -android -applicationPath <apk> -versionCode 0`
- L'APK se signa amb la clau de depuració de cada PC: el compilat en l'altre PC pot no instal·lar-se damunt d'un d'este (caldria desinstal·lar i es perdria el progrés del mòbil).

### 3.7 Guardar la faena
`git add` només dels teus canvis, `git commit` i `git push`. Unity canvia molts fitxers sol en compilar: mira `git status` abans. En el vault: `git pull --rebase` abans, i `commit` + `push` després.

## 4. Com està el joc

### Què porta la 1.7
- **PvP:** battle royale, destruir el nexe i atrapa la bandera, 10 mapes per mode, bots, botigues, 100 de vida. Barra dels rivals davall de la canica. La teua vida es pot col·locar en 6 llocs (AJUSTOS → INTERFÍCIE). Potenciadors actius amb icona i barra de temps.
- **Masmorra:** clau del boss dins d'un cofre (flota), emboscades que tanquen les portes, amulets que es poden tirar; Matcha i Lean només al PvP; ombres que no cauen al buit.
- **Vareta màgica:** persegueix enemics i, al PvP, els rivals que veu (no els amagats; els bots no tenen eixa persecució).
- **Cosmètics:** barrets, esteles i caniques noves, amb preu; skins secretes (com s'aconseguixen: `PILOT_V170.md`), una d'elles animada i compatible amb tots els barrets.
- Creador de mapes refet, menú nou amb vídeo, castellà, anglés i hebreu (en proves).

### Què està provat
- **En Windows, amb bots, sobre compilacions anteriors del mateix dia:** masmorra nova, 30 mapes, Creador, online de clau i amulets amb dos jocs en un PC (protocol 34), i després barres, icona de velocitat, skin amb barret i estela i preus (protocol 35).
- Dos partides PvP van fallar una vegada i van passar les repeticions; **causa desconeguda**. La prova `solo` és inestable.
- **Sense provar en partida:** la vareta contra jugadors i la vida pegada a la hotbar (només es va comprovar que compilen). Al Windows final no s'ha passat cap prova.
- **No provat:** Linux, mòbil, partides amb persones, Internet entre dues cases, Batoi.

## 5. Pendent
1. **Bug:** alguns enemics ixen més grans que altres.
2. **Canviar la textura del tronc.**
3. Provar la vareta al PvP (també des del rival) i la vida damunt de la hotbar.
4. Repetir la regressió i l'online amb protocol 35.
5. Compilar, pedaçar, afegir a l'esborrany i provar Android i Linux. Generar `SHA256SUMS.txt` amb les tres.
6. Propostes del consell: `Docs/Consell/2026-11-29-interficie/SINTESI.md`.
7. Abans de fer la release: confirmar que es poden usar el vídeo del menú i els dibuixos trets d'un vídeo (el repo és públic).
8. Etiqueta i release de GitHub, només quan Ferran ho demane.

## 6. Més informació
`PILOT_V170.md` (què porta i proves) · `TRASPAS_CODEX_V170.md` (detalls tècnics; mana l'apartat 0) · `Docs/ROADMAP.md` · `Docs/PENDENTS_APUNTATS.md` · `RELEASE_NOTES.md` · al vault, «Canica Volàtil - Alpha 1.7.md».

## 7. El que es queda en el PC de casa de la mare
`C:\Users\Usuario\Documents\Unity\Canica Alpha\Builds`: les compilacions i paquets (`V170-final`), el ZIP pilot antic i còpies de seguretat. El worktree de treball és `Builds\V162V2-worktree`. `Builds\SecurityPatch` té l'eina del pedaç.
