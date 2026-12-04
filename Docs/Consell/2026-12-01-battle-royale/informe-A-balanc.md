# Informe A · Balanç del Battle Royale · Alpha 1.7.1 · 2026-12-01
Perfils: Marta Ferrer (1), Àlex "Vortex" Gómez (4), Lucía Ferrándiz (19).

**Dades verificades al codi (només lectura):**
- `PvpMatch.cs`: vida 100; mal PvP = mal de l'arma x6 (mínim 4, màxim 60); topall per atacant 60/s amb reserva de 60. Zona: `ZoneStart` 45 s, `ZoneShrink` 240 s, radi inicial = amplària x 0,75 i radi final 3,5. Mal de zona 5/s, **igual tota la partida**.
- Els mapes de BR fan ~54x54 (L'illa 58). Radi inicial = 40,5. La cantonada és a 38,2 del centre, així que **la zona no toca ningú fins als ~60 s i no toca els laterals fins als ~133 s**. Es tanca a 0,154 caselles/s (el jugador corre a 5, els bots a 3,6).
- Màxim **8 jugadors** (`NetProtocol.MaxPlayers = 8`, màx. 7 bots). 13-19 cofres per mapa. **Hi ha 1 sol cofre llegendari i és al centre del mapa** (en 9 de 10 mapes).
- Taules dels prefabs de cofre (sense Pedra/Pistola/Vareta curativa): Comú = AK47, Revolver, Shuriken, Espasa de vidre. Rar = 7 armes. Èpic = 9. **Llegendari = Làser, Llançaflames, Minigun, Sniper.**
- Mercader PvP: arma llegendària 130 monedes, però el banc màxim és 100. **Una llegendària no es pot comprar mai.**
- No he trobat al codi el límit de "50" per a Sniper/Arc: el Sniper fa 8x6 = **48** (dos trets deixen 4 de vida) i l'Arc a càrrega total fa 8x6 = 48. Torreta: 5 cors, 7 d'abast, un tret cada 0,4 s, sense caducitat.

---

## 📊 Marta Ferrer · Desenvolupadora balancejadora
> El BR té una causa arrel de números: el topall de 60/s aplana tot i la zona no pressiona.

### Primera impressió
Amb el topall a 60/s, Llançaflames (179 DPS teòric), Minigun (120), SMG (78) i Llancamines (96) fan **tots 60**. Els 4 "dolents" de Ferran són en realitat l'AK47 comú amb altra cara. La reserva de 60 també és una ràfega: de reserva plena, 100 de vida cauen en 0,67 s.

### Sobre els problemes del Battle Royale
| Problema | Veredicte | Per què | Número proposat |
|---|---|---|---|
| Meta del centre | 👎 | 8 jugadors, 1 llegendària al centre: guanya el qui arriba | Caixa forta: s'obri als 75 s. Preu del mercader 95 |
| Tormenta lenta | 👎 | És una rampa contínua, sense fases | 5 fases (taula) |
| Llançaflames/Minigun | 👎 | Ho aplana el topall | Reserva 60 a 50, recàrrega 60/s a 40/s, munició limitada |
| Sniper/Arc | 🤔 | 48 no mata amb 2 trets | Sniper 50 (2 trets), Arc 36 |
| Torreta | 👎 | 7 d'abast > pistola (6) | Abast 5, 0,7 s, 25 s de vida |

### Les meues propostes
**Tormenta (S, canvia `TickRoyale`):**
| Fase | Inici | Tanca en | Radi final | Espera | Mal/s |
|---|---|---|---|---|---|
| 1 | 40 s | 25 s | 28 | 20 s | 3 |
| 2 | 85 s | 25 s | 18 | 15 s | 5 |
| 3 | 125 s | 20 s | 10 | 15 s | 8 |
| 4 | 160 s | 20 s | 4 | 10 s | 12 |
| 5 | 190 s | 30 s | 0,5 | - | 20 |

Acaba als 3:40, un ~25 % més ràpid que els 4:45 actuals i amb pressió real (0,3-0,5 caselles/s, 3 vegades la d'ara).

**TTK:** recàrrega de 60/s a 40/s i reserva de 60 a 50 (la mínima per al Sniper de 50). TTK sostingut d'un arma "alta" = 2,5 s i de reserva plena = 1,25 s. Pistola 5,9 s, Revolver 3,7 s. **[S]**

**Armes (BR):**
| Arma | Ara | Proposta | Rol que queda | Esforç |
|---|---|---|---|---|
| Llançaflames | 300 trets, abast 2,8 | 80 trets (5,3 s), abast 2,4, 70 % de velocitat disparant | Tancar espais, màx. 2 morts | M |
| Minigun | calor 60, bloqueig 2 s, abast 6,5 | calor 40, bloqueig 3 s, abast 5,5, arrancada 0,8 s | Ràfega de 2 s i finestra de 3 s | M |
| Sniper | 48, cd 1,7, abast 12 | 50, cd 2,4, abast 11 | 2 trets, risc alt | S |
| Arc de llum | 2-8 (12-48), travessa 3 | màx. 36, travessa 1, abast 9 | Càrrega visible | S |
| Torreta | abast 7, 0,4 s, sense límit | abast 5, 0,7 s, 25 s, cd 15 s | Control de zona, no franctirador | S |
| AK47 | cd 0,1263 (47 DPS) | cd 0,16 (37,5 DPS) | Comuna que no és la millor | S |
| Llancamines | cd 0,25 | cd 1,0, màx. 3 mines [cal provar] | Trampa | S |

**Loot menys sort (M):** sac per raresa. Cada cofre trau d'una "bossa" per partida (per exemple, 10 cofres comuns donen les 4 armes de la taula, 2-3 de cada) amb la llavor de la sala. Efecte: tothom veu el mateix repartiment.

### El que més em preocupa
- El topall és global: qualsevol arma nova s'hi estavella. Millor un multiplicador per arma (`pvpDamage` ja existeix al projectil). **[cal provar]**
- Qui gasta els 100 de banc primer pot comprar i qui arriba tard, no. Revisar-ho amb 8 jugadors.

### Nota del joc ara mateix: 5/10 · i amb els canvis: 8/10

---

## 🎯 Àlex "Vortex" Gómez · Jugador pro
> El meta és: córrer al centre, agafar la Minigun, guanyar. Això no és un battle royale, és una carrera.

### Primera impressió
Amb 8 jugadors i 1 sol cofre llegendari al centre, la partida es decidix als 8 segons. Després no cal moure's: la tormenta triga 133 s a tocar el costat.

### Sobre els problemes del Battle Royale
| Problema | Veredicte | Per què | Número proposat |
|---|---|---|---|
| Centre = llegendària | 👎 | El meta és una ruta | Caixa forta a 75 s i arma anunciada als 30 s |
| Zona | 👎 | 0,15 caselles/s no obliga a decidir | Fases amb centre aleatori ±8 |
| Armes DPS continu | 👎 | Esponja de bales | Munició/calor limitada |
| Torreta | 🤔 | Camper perfecte | Abast 5, 25 s |

### Tier list BR (amb la reserva a 40/s)
- **S:** Minigun i Llançaflames (ara). Amb el nerf passen a A.
- **A:** Sniper (2 trets), Escopeta de prop (72 per descàrrega), Làser, AK47.
- **B:** Shuriken, Ballesta, Revolver, Arc.
- **C:** Espasa de vidre, Bumerang, Disc cometa.
- **D:** Ganxo, Vareta curativa (no hauria de sortir als cofres).

### Exploits detectats
1. **Canviar d'arma per esquivar el cooldown:** el cooldown és per casella (`slotCooldown`) i es conserva, així que no. Però `sharedAttackCooldown` existeix: **[cal provar]** canviar Minigun/Pistola.
2. **Llancamines:** 24 de mal per mina cada 0,25 s = 96 DPS teòric. Pose 4 mines en 1 s i el rival no té eixida. cd 1,0 i màx. 3 mines.
3. **Torreta amb pistola darrere de paret:** el LineOfSight sí que es comprova.
4. **Escut de mirall:** si no para bales rivals, és un escut inútil. Arreglar abans de provar res.
5. **Matolls:** invisible fins a 2,3 caselles. En un mapa de 54x54 amb 8 jugadors, camper garantit. Proposta: el matoll revela 0,6 s si algú dispara dins (ara 1,2 s) **i** si et colpegen.

### Les meues propostes
- **Caixa forta (S):** el cofre llegendari del centre s'obri als 75 s (compte enrere visible). L'arma (de les 4) la fixa la llavor i s'anuncia als 30 s: "Caixa forta: SNIPER, 1:15". Decidix que lluites per ella, no que corres.
- **Mercader (S):** llegendària de 130 a 95 monedes (taula `PvpWeaponPrices` {20,30,45,70,95}). Compres amb habilitat: ~4 cofres (32) + 2 morts (24) + 300 de mal (15) + potenciadors.
- **Cercle amb centre aleatori (M):** el centre final es desvia fins a ±8 caselles per llavor. El centre del mapa deixa de ser sempre el millor lloc.
- **Caçador de ratxa (M):** qui té 3+ morts es veu al minimapa 2 s cada 20 s. El líder té un cost, i els altres, un objectiu.
- **Sniper amb avís (M):** llum làser 0,4 s abans del tret. Comparable a Valorant.

### El que més em preocupa
- Una partida de 8 és curta: **[cal provar]** que 3:40 no es queda curt amb els bots.
- Els bots amb `AimError 8` i `ReactionTime 0,4` fan la partida fàcil per a un pro.

### Nota del joc ara mateix: 5,5/10 · i amb els canvis: 8,5/10

---

## ⚔️ Lucía Ferrándiz · PvP competitiva
> Si no puc respondre a una arma, l'arma no és justa. I ara no puc respondre a res.

### Primera impressió
Falta un joc de lectura: cap arma avisa. Llançaflames i Minigun maten en 1,25-2,5 s sense ni la possibilitat de fugir, i la torreta dispara des de 7 sense que ningú la puga trencar.

### Sobre els problemes del Battle Royale
| Problema | Veredicte | Per què | Número proposat |
|---|---|---|---|
| Meta del centre | 👎 | No es pot revenjar | Caixa forta a 75 s |
| Zona | 👎 | Es nota tard | Fases + anell de la següent zona |
| Flame/Minigun | 👎 | Sense resposta | Velocitat 70 % mentre disparen |
| Sniper/Arc | 🤔 | Un tret mal pot ser decisiu | Telègraf 0,4 s |
| Torreta | 👎 | No es pot trencar (bug) | 5 cors, vulnerable, 25 s |

### Counterplay arma per arma
| Arma | Com la responc |
|---|---|
| Llançaflames (abast 2,4) | Corre: el tirador va a 3,5 caselles/s i tu a 5 |
| Minigun | 0,8 s d'arrancada i 3 s de bloqueig: surt de la línia o encarrega't del bloqueig |
| Sniper | Llum 0,4 s abans: gira la cantonada, deixa-li un cooldown de 2,4 s |
| Arc | Càrrega 1,2 s amb brillantor visible, a 9 d'abast |
| Torreta (abast 5) | La trenques amb 5 colps (0,35 s de protecció per colp) |
| Vareta (teledirigida) | Abast de lligam de 6 a 4,5: més enllà no et persegueix |

### Les meues propostes
- **Anell de la següent zona (S/M):** durant l'espera de cada fase es veu un cercle blanc de la zona que ve. Sense això, la zona és una sorpresa i no una decisió.
- **Mode Duos (L):** 4 equips de 2 (8 jugadors). Un jugador caigut té 15 s i el company el revifa amb 4 s mantenint el botó. Fa servir els equips que ja té el mode Nexe. Cal desactivar el foc amic (`Teams` ja ho fa).
- **Espectador útil (S):** quan mors, mires el que et va matar. Ara no sé si ho fa **[cal provar]**.
- **Revenja:** els que moren amb ratxa de 3+ deixen una caixa amb el 40 % de les seues monedes. Premia caçar-lo.
- **Amulets (S):** que caiguen en morir (és el bug de Ferran) amb 1 s de protecció contra l'agafar. Amb 3 ranures, el que mata té 3 coses més per decidir.

### El que més em preocupa
- **[cal provar]** El dash en BR: si té marcs d'invulnerabilitat, esquiva-ho tot.
- Moltes proves de ping a l'amfitrió: la reserva de 40/s ha d'anar al servidor, no al client.

### Nota del joc ara mateix: 5/10 · i amb els canvis: 8/10

---

## 🔟 Les 8 propostes més fortes (resum)
1. **Caixa forta (S):** el llegendari del centre s'obri als 75 s, arma anunciada als 30 s. Fi del meta "córrer al centre".
2. **Mercader (S):** llegendària de 130 a 95 monedes. Ara és impossible (banc màxim 100).
3. **Tormenta en 5 fases (S):** radi 40,5 a 28/18/10/4/0,5, mal 3/5/8/12/20 per segon, acaba als 3:40.
4. **Anell de la zona següent (S/M):** el cercle blanc durant l'espera de cada fase.
5. **TTK (S):** recàrrega de mal 60/s a 40/s i reserva de 60 a 50.
6. **Llançaflames i Minigun (M):** 80 trets i abast 2,4, o calor 40, bloqueig 3 s i abast 5,5. Els dos a 70 % de velocitat mentre disparen.
7. **Sniper/Arc/Torreta (S):** Sniper 50 amb cd 2,4 (2 trets), Arc màx. 36 sense travessar, torreta abast 5, 0,7 s i 25 s de vida.
8. **Bossa de loot i centre de zona aleatori (M):** repartiment igual per a tots i centre final amb ±8 caselles.
