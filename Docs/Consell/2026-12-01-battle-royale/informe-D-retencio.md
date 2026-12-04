# Informe D · Retenció, economia, el Crític i el Fan · Battle Royale 1.7.1

Base: `CONTEXT.md`, `dossier-canica.md` i el codi llegit només en lectura (`PvpMatch.cs`, `RunAmulets.cs`, `NetProtocol.cs`, `Docs/Consell/2026-11-29-preus/SINTESI.md`).

**Dades del codi que fan servir els quatre:**
- El sostre de xarxa són **8 jugadors** (`NetProtocol.MaxPlayers = 8`). No hi ha «100 jugadors»: és un BR de 8.
- La zona és **sempre al centre del mapa** (`ZoneCentre = centre`, `PvpMatch.cs:220`). Comença a 45 s, es redueix **linealment** en 240 s (acaba a 4:45) i fa **5 de mal/s** constant (`ZoneDamagePerSecond = 5`).
- El dany és ×6, amb una reserva per atacant de 60 per segon. Amb 100 de vida això dona un TTK (temps per a matar) aproximat de:

| Arma | TTK en PvP |
|---|---|
| Pistola | 5,8 s |
| AK-47 | 2,1 s |
| Sniper | 1,7 s (2 trets) |
| Llançaflames, Minigun, SMG, Llançamines | 1,7 s (la reserva de 60 les iguala a totes) |

- En el BR comences amb la pistola (`RoyaleLoadout`). Els mapes tenen cofres fixos i un sol punt d'aparició per slot (`SpawnCell`).

---

## 🧲 Hugo Navarro · Retenció
> «Que no es tanque el joc quan acabes: que et pique el "una més". I sense trampes, que això és per a xiquets.»

### Primera impressió
El combat ja té cos, però **la partida acaba i et deixa fred**. El que mor als 40 s mira l'espectador i prou. Els bucles de sessió i setmana no existeixen. Descarte de entrada: loot boxes, ratxes diàries que castiguen, temporitzadors de «torna o ho perds».

### Sobre els problemes del Battle Royale
| Problema | Veredicte | Per què | Número |
|---|---|---|---|
| Meta del centre / sort | 👍 arreglar | El bucle de 30 s és «corre al mig» i no hi ha cap decisió | Aterratge triat (F1 del Fan) + airdrop |
| Tormenta lenta | 👍 | Mor el ritme de 5 min | Moviment real 145 s (−40 %) |
| Amulets/torreta | 🤔 | No toca la retenció, però un bug a la partida bona és el pitjor tancament | Arreglar abans |

### Les meues propostes
- **Bucle de 30 s (nota 5/10).** Primer cofre a ≤8 s de cada punt d'aparició, perquè ningú passe 30 s amb la pistola sense triar res. [M, risc baix]
- **Bucle de 5 min (6/10).** Partida objectiu **4:00–4:30** amb 8 jugadors. Les 8 min només tenen sentit amb 16 o amb ressuscitar; no ho faces en la 1.7.1. Zona en 4 fases (vegeu H1). [M]
- **Bucle de sessió (4/10).**
  - Botó **«Una més» d'1 clic** a la pantalla de final i també a l'espectador (sense tornar al menú). [S]
  - **Resum de 5 línies**: temps viu, dany, eliminacions, monedes, millor partida. [S]
  - **Mínim de 15 monedes** per partida acabada (≥1 dany o 1 cofre, per evitar AFK). [S]
- **Bucle de setmana (3/10).** 3 reptes de partida rotatius, p. ex. «guanya amb la pistola», «2 eliminacions amb Escopeta», «viu 3:30». Cada repte dona 20 monedes **dins del topall de 100**. Cap en caduca: **no hi ha ratxa que es perda**. [M]
- **Mort útil.** Quan mors ets espectador de qui t'ha matat i, si guanya, et du **+10 monedes de «tribut»**. És retenció positiva: segueixes mirant. [S]

### H1 · Zona en 4 fases (la meua palanca nº1)
Fracció del radi inicial R0 = 0,75·mida.x:

| Fase | Quan | Radi final | Mal fora |
|---|---|---|---|
| Gràcia | 0–0:40 | — | 0 |
| F1 | 0:40–1:15 | 0,55·R0 | 5/s |
| F2 | 1:35–2:10 | 0,30·R0 | 8/s |
| F3 | 2:30–3:05 | 0,14·R0 | 12/s |
| F4 | 3:15–3:55 | 3,5 caselles | 20/s |

Entre fases hi ha 20 s de pausa amb el nou cercle visible al minimapa. [M]

### El que més em preocupa
1. Que els reptes es note «feina». **[cal provar]** amb Laia i Pau.
2. Mal ritme si els morts primerencs esperen >90 s. Si hi ha espera, cal el botó «Una més» per a ells ja.
3. Ètica: no cobrar res per saltar-se el grind; només cosmètics.

### Nota del joc ara mateix: 6/10 · i amb els canvis: 8/10

---

## 💰 Sara Llinares · Economia
> «Si no pots explicar per què val 130, el preu és mentida.»

### Primera impressió
La taula de monedes (12 / 1 per 20 de mal / 8 cofre / 2 potenciador / 20 guanyar) és coherent. Però **està pensada per a partides llargues**: en un BR de 8 i 4–5 min **la llegendària de 130 és inassolible**.

### Dades: monedes per partida (estimació)
| Perfil | Càlcul | Total |
|---|---|---|
| Mor al 1:00, sense eliminacions | 100 de mal = 5; 1 cofre = 8 | **~13** |
| Mitjà (mor al 3:00) | 1 elim. 12 + 200 de mal = 10 + 3 cofres 24 + 2 potenc. 4 | **~50** |
| Guanyador | 3 elim. 36 + 300 de mal = 15 + 4 cofres 32 + 4 + 20 | **~107 → topall 100** |

Banc: `min(100, earned)`. Mitjana ≈55 monedes/partida. Amb un cosmètic de 300, són ~5–6 partides. **Pregunta per a Ferran:** quin preu tenen els cosmètics?

### Sobre els problemes del Battle Royale
| Problema | Veredicte | Per què | Número |
|---|---|---|---|
| Sort de la llegendària | 🤔 | Si la compres, passa de sort a decisió | Mercader: llegendària 130 → **90**, **només des de F2** |
| Amulet | 👍 | Molt barat cobrar-ne més | 35/45/55/80/120 → +20 per amulet ja equipat |

### Les meues propostes
- **Preus arma al mercader (BR):** 25/35/50/80/130 → **20/30/45/70/90**. Una única llegendària per mercader i per fase. Exemple: qui ha lluitat (≈45 coins a F2) pot comprar una èpica; la llegendària només és per a qui ha anat de cara. [S]
- **Recompensa de fase:** **+5 monedes per fase vivit dins de la zona** (màx 15). Així mor-se tard paga i no es premia el camping. [S]
- **Mínim 15** per partida acabada (vegeu Hugo). La mitjana puja a ~58 i el que perd no marxa amb zero. [S]
- **Recompensa al líder (bounty):** matar algú amb ≥3 eliminacions paga 12 + 3 per eliminació seua (màx 24). Frena la bola de neu. [S]
- **Màquines:** 3 usos per fase en lloc d'estoc de 30 s, perquè s'alinie amb la zona (cura 10 % més barata, es manté). [S]
- **Amulets al mercader:** màx 1 per partida i per jugador, 35 → 60 → 85 si en tens ja. Així el comprador no inunda de passives. [S]

### El que més em preocupa
1. **[cal provar]** Si la compra de l'èpica als 1:35 trenca el balanç.
2. La Moneda de la sort (+25 %) ix més prompte del topall de 100: ho accepte, però cal que la UI ho diga.
3. No barregem monedes de partida i totals: etiquetes diferents a la UI.

### Nota del joc ara mateix: 6,5/10 · i amb els canvis: 7,5/10

---

## 😒 El Crític (Ricard)
> «Està molt bé que vulgues el millor BR de la història. PERÒ tens bugs que ja ho són de la 1.7.0.»

### Primera impressió
Idees grans en un joc amb passives que «funcionen quan volen» (Marc ho diu i té raó). Cal **arreglar abans d'afegir**.

### Sobre els problemes del Battle Royale
| Problema | Veredicte | Per què | Número |
|---|---|---|---|
| Meta del centre | 👍 | Cal tocar spawn i zona | Aterratge triat |
| Llançaflames/Minigun | 🤔 | La reserva de 60 ja les iguala a totes (TTK 1,7 s) | Reserva 60 → **48** i ×0,6 / ×0,7 **[cal provar]** |
| Sniper/Arc de llum a 50 | 👍 mantenir | 2 trets, que és l'idea | — |
| Amulets, torreta, escut | 👎 sense arreglar | Són bugs, no balanç | Vegeu llista |

### Què arreglar ABANS (en aquest ordre)
1. **Amulets:** que caiguen en morir, que un mort no puga tirar-los, el llibre maleït. [S]
2. **Feedback de passives:** icona, so i text curt cada vegada que s'activa (p. ex. «Dent de vampir +30»). Respon a Marc. [S]
3. **Torreta:** abast 7 → **4,5**, vida 25 s, 1 per jugador, que el rival puga trencar-la i que no dispare al seu amo. [S–M]
4. **Escut de mirall** online: reproduir en 3 passos i arreglar. **[cal provar]** [M]
5. **Pistola inicial:** TTK 5,8 s contra 1,7–2,4 s de qualsevol cofre és el vertader motor de «córrer al mig». Cooldown **0,35 → 0,30** (~20 dany/s, TTK 4,9 s). [S]

### Riscos de fer massa
- Airdrop + aterratge + mutadors + bounty alhora: **no**. Fes 3 coses a la 1.7.1 i prova a mà amb 8 (bots inclosos).
- El netcode és de l'amfitrió: tot el que afecte la zona o l'airdrop s'ha de calcular a l'amfitrió i enviar-se. Si no, el client veu coses diferents. **[cal provar]** amb 2 PC.
- Nombre de jugadors: no el passes de 8 (L).
- Marc demana classes, nivells i boss: **ni pensar-hi** ara.

### El que més em preocupa
1. Fer nous modes amb bugs vells.
2. Cada canvi numèric sense prova a mà.
3. Mapes sense simetria + zona aleatòria: algun mapa pot quedar injust. **[cal provar]** els 10 mapes.

### Nota del joc ara mateix: 5,5/10 · i amb els canvis: 7,5/10

---

## 🎬 El Fan (Bru)
> «Imagineu guanyar amb una pedra i que et caiga un tro. ESO és un clip!»

### Primera impressió
Ja hi ha matolls, tormenta, espectador i una torreta. Falta que passen **coses que es conten**. Totes les idees d'avall són factibles amb el que existeix.

### Sobre els problemes del Battle Royale
| Problema | Veredicte | Per què | Número |
|---|---|---|---|
| Tothom al centre | 👍 | Es converteix en espectacle | Salt amb sombra |
| Tormenta | 👍 | Més ràpida = més drama | Vegeu H1 |

### Les meues propostes (atrevides, factibles)
1. **Aterratge triat [M]:** 10 s de compte enrere amb el mapa gran, tria on caure (en lloc d'un punt fix). Sombra que creix, i en aterrar fa **10 de mal d'àrea (r 1,5)** a qui hi haja a sota. Dos que trien el mateix punt = clip. Sense «mig» fix.
2. **Airdrop de la tempesta [M]:** a F2 cau un **cofre de subministraments** amb **1 llegendària**, en un punt aleatori dins de la zona, amb fanal al minimapa, 12 s de caiguda i 8 s abans que s'òbriga. Treu les llegendàries dels cofres del centre. És el moment de la partida.
3. **Corona del líder [S]:** qui arriba a **3 eliminacions** porta una corona visible i un punt al minimapa. Matar-lo paga 12 + 3 per eliminació seua. Persecució garantida.
4. **Raigs de la tempesta [M]:** a F3, 3 cercles (r 2,5) amb avís de 2 s i **30 de mal**. Fa que els jugadors s'hagen de moure.
5. **Mutadors de sala [S–M]:** en crear la sala per codi, un marcador: **«Guerra de pedres»** (tots els cofres donen la Pedra), **«Només Escopetes»**, **«Zona ràpida»** (fases a la meitat), **«Matolls enormes»**. Cada codi és un repte de la comunitat.
6. **Moment èpic [S]:** anunci «DOBLE!» per 2 eliminacions en 8 s i «DUEL FINAL» quan queden 2: zoom, música, barres de vida dels dos. Botó **«Captura»** que desa una imatge amb el resum. [S–M]
7. **Tribut del fantasma [S]:** si el teu botxí guanya, +10 monedes (és d'Hugo). Mirar la final després de morir importa.

### El que més em preocupa
Res, jo gaudiria tot. Però el temps de Ferran: faig un pas cada vegada.

### Nota del joc ara mateix: 7/10 · i amb els canvis: 9/10

---

## Les 8 propostes més fortes (resum)
1. **Zona en 4 fases amb centre aleatori** (0:40 gràcia, radis 0,55/0,30/0,14 de R0, 3,5 caselles, mal 5/8/12/20 s, moviment −40 %). [M]
2. **Aterratge triat** amb compte enrere de 10 s i mal d'àrea de 10 en aterrar. [M]
3. **Airdrop** de llegendària a F2; les llegendàries fora dels cofres del centre. [M]
4. **Corona/bounty:** 3 eliminacions, mata el líder = 12 + 3 per eliminació (màx 24). [S]
5. **Ajust de TTK:** reserva 60 → 48, Llançaflames ×0,6, Minigun ×0,7 **[cal provar]**; pistola cooldown 0,35 → 0,30. [S]
6. **Arreglar abans:** amulets (caure en morir), feedback de passives, torreta (abast 4,5, 25 s, trencable). [S–M]
7. **Bucle de sessió:** «Una més» d'1 clic, resum de 5 línies, mínim 15 monedes, 3 reptes, +5 per fase vivit. [S–M]
8. **Mutadors de sala** (Guerra de pedres, Només Escopetes, Zona ràpida) i anuncis de «DOBLE!/DUEL FINAL». [S–M]

Preus (Sara): armes 20/30/45/70/90, llegendària només des de F2.
