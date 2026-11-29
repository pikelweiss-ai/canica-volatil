# Continuar Canica Volàtil en un altre PC

**Estat a les 19:50 del 29/11:** vareta teledirigida també contra rivals i vida pegada a la hotbar, programades (els scripts compilen, **sense provar en partida**). `productName` torna a ser «Canica Alpha». **Windows compilat i empaquetat** amb el pedaç. **Android i Linux s'estaven compilant** quan Ferran se'n va anar: el resultat està en `Builds\V170-final` d'este PC; no dones per fet que han acabat bé sense mirar-ho.

Estat: **Alpha v1.7** (29/11/2026), branca `alpha/v1.7`, protocol online 35. Encara **no hi ha release ni etiqueta**, i `main` no s'ha tocat.

## 1. Instal·lar
- **Git** i **GitHub CLI** (`gh auth login` amb el teu compte; ho has de fer tu).
- **Unity Hub** amb sessió iniciada i llicència personal, i l'editor **6000.0.53f1** amb els mòduls **Windows**, **Linux Build Support (Mono)** i **Android Build Support** (SDK, NDK i OpenJDK).
- **Node.js** (eines de `Tools/`). Per a regenerar els dibuixos de les skins, també ffmpeg.
- **Obsidian** per a les notes.

## 2. Baixar
**Millor amb Git** (així pots tornar a pujar canvis). Si vas amb el ZIP `CanicaVolatil-1.7-per-a-emportar.zip`, extrau-lo: `codi.zip` és el projecte (sense `.git`) i `notes-obsidian.zip` el vault. El ZIP servix per a obrir i compilar, però per a continuar amb historial fes el `clone`.

```powershell
git clone --branch alpha/v1.7 https://github.com/pikelweiss-ai/canica-volatil.git "Canica Alpha"
```
```powershell
gh repo clone pikelweiss-ai/memoria-claude "$env:USERPROFILE\memoria-claude"
```
Obri la carpeta del joc des d'Unity Hub (**Add → Add project from disk**). La primera vegada tarda: Unity ha de crear `Library`. Obri `memoria-claude` com a vault d'Obsidian.

## 3. Compilar
Amb Unity tancat, des de la carpeta del joc:
```powershell
.\Tools\Build\build-alpha.ps1 -Target Windows -BuildRoot Builds\V170
```
Per a les altres versions, canvia `Windows` per `Android` i després `Linux` (en eixe orde: Linux deixa el projecte en mode PC).

- Comprovació ràpida dels scripts, després d'haver obert el projecte una vegada (Git Bash): `bash Tools/V170/check.sh`.
- Proves amb bots: `Tools\V170\test-bots.ps1 -Exe <exe> -Out <carpeta> -Role masmorra170 -Cases @('solo:0')`.
- ⚠️ **Les proves amb bots escriuen en les preferències del joc** (`HKCU\Software\DefaultCompany\Canica Alpha`). Abans, exporta la clau, o canvia temporalment `productName` per a provar en un perfil a banda. No ho deixes canviat en una versió per a publicar.

## 4. Abans de repartir un paquet
- **Pedaç de seguretat d'Unity (CVE-2025-59489)** en Windows i Android, amb *Unity Application Patcher* (es baixa de security-patches.unity.com; no està al repo). Linux no en necessita.
  - Windows: `UnityApplicationPatcherCLI.exe -windows -unityPlayerLibrary <UnityPlayer.dll>`
  - Android: `UnityApplicationPatcherCLI.exe -android -applicationPath <apk> -versionCode 0`
- L'APK se signa amb la **clau de depuració de cada PC**. Un APK compilat en l'altre PC pot no instal·lar-se damunt d'un d'este: caldrà desinstal·lar l'anterior (es perd el progrés del mòbil). No puges cap clau al repo.
- Els paquets d'este PC estan en `Builds\V170-final\Paquets` i **no estan al git**.

## 5. On està la informació
- [PILOT_V170.md](PILOT_V170.md): què porta la 1.7 i què s'ha provat.
- [TRASPAS_CODEX_V170.md](TRASPAS_CODEX_V170.md): detalls tècnics; l'apartat 0 mana.
- [Docs/ROADMAP.md](Docs/ROADMAP.md) i `Docs/Consell/`.
- Vault: «Canica Volàtil - Alpha 1.7.md».

## 6. Pendent
- Provar la 1.7 final: vareta teledirigida al PvP (també vista des del rival), la vida damunt de la hotbar, i repetir la regressió i l'online amb protocol 35.
- Provar Android en un mòbil i Linux en un Mint o Ubuntu.
- Propostes del consell en `Docs/Consell/2026-11-29-interficie`.
- Abans de la release: confirmar que es poden usar el vídeo del menú i els dibuixos trets del vídeo (el repositori és **públic**).
- Publicar: etiqueta i `gh release create`, només quan Ferran ho demane.
