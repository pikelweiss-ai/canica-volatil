# Consell de Canica · Battle Royale 1.7.1 · Informe B (referents)

Perfils: Iker Sanz (Brawl Stars), Noa Ribes (Soul Knight), Dani Vidal (tester).
Dades confirmades al codi (només lectura): `PvpMatch.cs`, `RunAmulets.cs`, `Chest.cs`, `PlayerAttack.Special.cs`, `NetSession.Pvp.cs`, `PvpMaps.g.cs`.

**Fets que condicionen tot (els he mirat al codi):**
- Màxim **8 jugadors** a la sala (`NetProtocol.MaxPlayers = 8`, `MaxBots = 7`). No és un BR de 100: és un BR de 8. Mapes de ~58 caselles d'ample amb 18–21 cofres cadascun (≈2,5 cofres per jugador).
- Zona: radi inicial = `size.x * 0,75` (≈43 caselles), comença als 45 s, final 3,5 caselles als 285 s. Es mou a **0,17 caselles/s** quan el jugador va a 5 caselles/s. Mal fora de zona: **5 per segon fix** (20 s per morir), igual a tota la partida.
- Mal PvP = mal de l'arma ×6 amb **reserva de 60 per segon** per atacant. Llançaflames (29,9 ×6 = 179), Minigun (120), Llancamines (96) i SMG (78) **toquen el sostre de 60**, així que per damunt de ~10 de DPS teòric tot rendeix igual. El sostre ja és un "balanç" implícit.
- Amulets de cofre al BR: 8 / 15 / 30 / 50 % (sense el +12 dels mapes d'equips). Amb ~20 cofres i 8 jugadors, **ixen uns 4 amulets per partida en total**.
- Torreta: 5 cors, sense límit de temps, `BlockEnemyBullet` només atura bales d'**enemics** (no de rivals). Per això el rival no la pot trencar.
- `PlayerLeft` només fa `DropFlagsOf` + `fighters.Remove`: no deixa armes, cures ni amulets.

---

## Iker Sanz · ve de Brawl Stars
> Tio, el teu BR té 8 jugadors i 5 minuts: això és un Showdown, no un PUBG. Deixa de voler ser PUBG i sigues el millor Showdown 2D.

### Primera impressió
El format és Showdown (Brawl Stars), no battle royale clàssic, i això és una **virtut**: partides de 4–5 min, mòbil, tot el món a la vista. Falta el que fa Showdown addictiu: super, cares de risc (caixes amb poder) i senyals. Ara guanya qui arriba al mig.

### Sobre els problemes del Battle Royale
| Problema | Veredicte | Per què | Número proposat |
|---|---|---|---|
| Meta: córrer al mig | 👎 | Tots amb la pistola i amb el mateix objectiu: sorteig | 8 spawns en anell (radi 0,7·R), cofres Èpics a la vora, 1 Llegendari al mig |
| Tormenta lenta | 👍 canviar | 0,17 c/s és caminar amb calma | 30 s inici + 150 s de tancament (−37 % de temps) |
| Llançaflames/Minigun | 🤔 | Ja topen el sostre de 60/s; el problema és la sort d'agafar-les | No nerfar DPS: nerf d'abast/precisió (veg. propostes) |
| Sniper/Arc a 50 | 👍 | 2 trets, bé | Deixar-ho; provar 55 |

### Les meues propostes
1. **Caiguda inicial i spawns en anell** (S). 8 punts equidistants a 0,7·R del centre, aleatoris per jugador, compte enrere de 3 s igual. Els cofres es reparteixen: 12 comuns/rars en anell, 5 èpics en cinturó mitjà (0,4·R), **1 llegendari** al centre. Mata el "tots al mig" perquè al centre només hi va qui vol risc.
2. **Tormenta en 4 fases amb dany creixent** (S/M). Inici 30 s. Fase 1: radi 0,55·size.x (≈32) en 40 s, 3 de mal/s. Fase 2: a 20 caselles en 40 s, 5/s. Fase 3: a 9 en 40 s, 8/s. Fase 4: a 3,5 en 30 s, 12/s. Final als ≈3:00 de joc (−37 % vs 4:45 ara). Cada fase s'avisa 5 s abans amb so i cercle blanc al minimapa. El radi inicial actual (43) és **més gran que el mapa** (mitja diagonal ≈39): la tormenta no fa res fins al segon ≈70. Cal que mossegue des del principi.
3. **Super "Ràbia" de càrrega** (M). Barra de 100. Carrega +1 per cada 3 de mal fet i +20 per eliminació. Per família d'arma: *Cos a cos*: dash de 4 caselles invulnerable 0,4 s i següent colp ×2. *Llarg abast* (Sniper, Làser): següent tret travessa parets i ×1,5. *Ràfega* (SMG, Minigun): 2 s sense calor ni sostre de 60. Això dona **identitat** (cosa que Marc diu que falta) sense tocar el DPS.
4. **Senyals/pings** (M). 4 icones (cofre, perill, ajuda, anar-hi), 1 cada 3 s, duren 5 s. Només tenen sentit amb **Duos** (4 parelles de 8): modo nou, L, però reaprofita `Teams`. Mentrestant, "emoticona ràpida" al mort (S).
5. **Mòbil** (M). Assist d'apuntat ±10° al joystick, botó únic de cura (gasta la millor), i que la partida acabe en ≤5 min. Meta: 4–5 min de mitjana.
6. **Airdrop** (M). Als 1:15, un cofre Llegendari cau en un punt visible (cercle groc al minimapa) dins de la zona fase 2. Fa que el combat final tinga motiu i dona cares al "córrer al mig".

### El que més em preocupa
- **[cal provar]** Si 8 spawns en anell creen dos jugadors a menys de 8 caselles i es maten en 10 s.
- La super pot trencar el sostre de 60/s: ha de ser la **única** excepció i només 2 s.
- Duos exigeix revifada de companys (4 s): ja existeix `RespawnTime = 4` als equips, però no al BR.

### Nota del BR ara: 5/10 · amb els canvis: 8/10

---

## Noa Ribes · ve de Soul Knight
> Soul Knight és efectes i sinergies. El teu BR té armes i amulets, però no els veig fer coses junts. I no sé quan s'activa el meu amulet. Això és el que et falta.

### Primera impressió
Hi ha 29 armes i 15 amulets: massa material per a tindre només 1 arma i 3 ranures sense interaccions. Tens els ingredients: **veri** (Vareta d'espores, Gota de verí), **alentir** (Ballesta de cristall), **cadena** (Projector de pols), **rebot** (Mirall trencat), **foc** (Llançaflames). Falta que reaccionen entre ells.

### Sobre els problemes del Battle Royale
| Problema | Veredicte | Per què | Número proposat |
|---|---|---|---|
| Amulets que no es noten (Marc) | 👎 | Sense avís visual/sonor no hi ha dopamina | Text flotant + icona + so a cada activació |
| Amulets rars | 🤔 | ~4 per partida, la major part no els veu | Garantit 1 per jugador (veg. baix) |
| Llibre prohibit no funciona | 👎 | Se suposa +30 % mal i −20 vida; la qualitat és molt fàcil de comprovar | Arreglar i mostrar-ho amb text |
| Armes semblants (Marc) | 👎 | Dues armes amb el mateix efecte | Efecte elemental per a cada llegendària |

### Les meues propostes
1. **Amulets que es noten** (S). Cada activació: icona de l'amulet (16 px) puja 0,6 s sobre la canica, so curt únic i **flash de color** de l'amulet. L'amulet de **temps** (Escut de vidre 15 s, Estrella) mostra un anell de recàrrega a la ranura. Números a mostrar: *Pedra afiladora* "+6" cada 3r impacte, *Gota de verí* "12 en 3 s" 25 %, *Espines* "6 de retorn". Marc diu que "funcionen quan els dona la gana": és que no es veuen. És el canvi amb millor relació cost/impacte de tot el BR.
2. **3 sinergies elementals de mal** (S cadascuna, total M):
   - **Veri + foc = Explosió tòxica**: un rival enverinat que rep Llançaflames fa 10 de mal d'àrea (radi 1,5) una vegada cada 4 s.
   - **Alentit + Sniper/Làser**: rival alentit rep +25 % de mal (veg. `BallestaCristall`: ja alenteix; falta pagar-ho).
   - **Cadena + Mirall trencat**: la cadena del Projector rebota un cop extra (+3 de mal a l'últim).
3. **Buffs de zona** (M). Cada vegada que la zona es tanca (4 fases), el jugador tria **1 de 3 cartes** (10 s per triar, la pausa no atura el joc): +10 % velocitat, +15 de vida màxima, +10 % de mal, cura 30, "el teu proper cofre és una qualitat millor". Són els buffs entre pisos de Soul Knight però adaptats a un BR de 5 minuts. Fa 3 buffs per partida i dona sensació de run.
4. **Amulets com a decisió** (S/M). Pity timer: cada cofre sense amulet suma +8 punts de probabilitat al següent d'aquell jugador (reinici en tindre-ne un). Amb 20 cofres i 8 jugadors cada humà veu un amulet segur abans del segon 3:00.
5. **L'amulet del mercader, visible i segur** (S). Hi ha un mercader d'amulet per mapa; marcar-lo al minimapa i **fixar el preu** (proposta: 60 de les ≤100 monedes màximes per partida, [cal provar] que s'arribe a juntar-les). Així tothom pot comprar-ne un amb una bona partida.
6. **Combustible amb sentit** (S). Marc diu que el Llançaflames té 300 trets: a PvP, en 20 s s'acaba (0,067 s de cooldown = 15 trets/s). Mostrar-ho amb **barra de combustible** a la hotbar i que al segon 10 comence a fallar. Sense nerf de DPS: nerf d'**autonomia**.
7. **Armes llegendàries amb efecte propi** (M). Laser: tir carregat 0,5 s que travessa. Llançaflames: crema (3/s durant 3 s). Minigun: arrancada 0,6 s (ja hi és) més visible. Sniper: marca vermella 1 s abans. Cada llegendària ha de **sentir-se** llegendària.

### El que més em preocupa
- Que les sinergies siguen massa: 3 màxim a la 1.7.1.
- **[cal provar]** que les cartes de buff no robben atenció en pantalla de mòbil.
- Equilibri de **llibre prohibit**: −20 de vida màxima i +30 % de mal és factible, però només si l'amulet funciona.

### Nota del BR ara: 5/10 · amb els canvis: 8/10

---

## Dani Vidal · tester
> Quan et diguen que el BR "va bé", comprova què passa en el segon 285 i quan un jugador es desconnecta a mitges.

### Primera impressió
La lògica del BR és prou neta (`CheckRoyale`, `Finish`, `TickRoyale`), però hi ha cantonades de **host vs client** i de **desconnexió** sense cobrir. Els bugs que Ferran ha marcat són reals i alguns els confirme al codi.

### Sobre els problemes del Battle Royale
| # | Gravetat | Problema | Passos per reproduir | Esperat |
|---|---|---|---|---|
| 1 | 🔴 | **Botí en eixir**: `PlayerLeft` només fa `DropFlagsOf` + `fighters.Remove`; no deixa armes, cures ni amulets | Dos jugadors, un recull armes, desconnecta | Tot cau al terra de la seua última posició |
| 2 | 🔴 | **Amulets del mort**: no cauen i, segons Ferran, un mort pot tirar-los (el `Discard`/`Swap` no comprova `alive`) **[cal provar]** | Morir amb 2 amulets, obrir la ranura | Cauen en la mort; un mort no pot gestionar ranures |
| 3 | 🔴 | **Torreta**: sense límit de temps, rivals no la poden trencar (`BlockEnemyBullet` ignora bales de rivals), abast 7 | Col·locar torreta, atacar-la amb altre jugador | Dura 20 s, rival li lleva cors, abast 5 |
| 4 | 🟠 | **Torreta apunta a l'amo a la pantalla del rival** (visual) **[cal provar]** | Veure-la des de client | Mai apunta al propietari |
| 5 | 🟠 | **Escut de mirall** no para bales de rivals **[cal provar]** | Sniper contra Escut de mirall | Para una bala en línia |
| 6 | 🟠 | **Llibre prohibit** no funciona (codi aplica ×1,3 al mal; la vida −20 a `PvpMaxHealth`: comprovar que arriba a tots els clients) | Equipar-lo i vore la vida màxima | −20 de vida màxima, +30 % de mal |
| 7 | 🟠 | **Menú invisible** (Ferran): pot ser el menú de Pausa/Equip sense fons **[cal provar]** | Obrir menú en BR mòbil i PC | Visible sempre |
| 8 | 🟠 | **Empat de zona**: dos jugadors moren al mateix tic de zona. El primer mort fa `alive==1` i `Finish(last)` guanya el segon, que mor en la mateixa iteració | Dos jugadors fora de zona amb 5 de vida | Empat o el que més viu |
| 9 | 🟢 | **Mode solo** (`participants < 2`): no hi ha victòria ni mal de zona abans de 60 s | Entrar sol | Esperat per a proves; documentar-ho |
| 10 | 🟢 | `RunAmulets.Reset` només s'executa a l'inici? Els amulets d'un jugador que es desconnecta queden a `loadouts` | Sortir i tornar | Es neteja amb `PlayerLeft` |

### Les meues propostes (arreglar abans d'afegir)
1. **Botí en eixir i amulets del mort** (S): una funció `DropAll(id, position)` que es crida des de `Damage` (mort) **i** `PlayerLeft`. Armes + cures + amulets en un cercle de 1,2 caselles. Ho comparteix la 1.7.1 amb el cas de la mort.
2. **Torreta**: `Expire` als 20 s, abast **5** (de 7), cors 5→3 en PvP, i `BlockRivalBullet` per a que la bala del rival la trenque (1 cor per impacte). S.
3. **Mort no gestiona ranures** (S): si `!fighter.alive` el servidor ignora `Choose/Discard/Swap`.
4. **Empat de zona** (S): al `TickRoyale`, acumular morts del mateix tic i resoldre després; si totes cauen, guanya el que tenia més vida abans del tic.
5. **Contador de bugs** (S): una línia al registre per cada `PlayerLeft`, `Finish`, `Winner = -1`.

### Pla de proves (a mà, per ordre)
1. **Smoke** 8 jugadors (1 humà + 7 bots), 3 partides per mapa nou (5 mapes + 5 d'ampliació). Comprovar: acaba en ≤5 min, hi ha guanyador, no hi ha excepcions al log.
2. **Host + 1 client**: desconnectar el client en 3 moments (compte enrere, 60 s, 3:00). Esperat: el botí cau i el BR continua.
3. **Host surt a mitges**: el client no es queda blocat en una pantalla negra.
4. **Mòbil vs PC** a la mateixa sala: menú visible, botó de cura, senyals.
5. **Torreta**: col·locar, atacar-la, deixar-la 20 s, matar-ne l'amo.
6. **Amulets**: 1 per cada un dels 15 (activació visible en 1 prova).
7. **Zona**: dos jugadors fora al mateix temps; dos que es maten a la vegada.
8. **Fantasma**: un jugador mort no pot tocar res.

### El que més em preocupa
- **[cal provar]** que `PlayerLeft` també es crida al host quan un client perd la xarxa sense desconnexió neta (timeout).
- Que els canvis de zona (4 fases) trenquen la sincronització del radi: ara es transmet `ZoneRadius` a cada estat; si passa a fases cal enviar també la fase.
- No afegir res nou (cartes, super, airdrop) abans de tancar els bugs 1–4.

### Nota del BR ara: 4/10 · amb els canvis: 7/10 (sense arreglar els bugs, no passa de 5)
