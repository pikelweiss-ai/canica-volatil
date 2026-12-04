# 🎲 Consell de Canica · Battle Royale · Alpha 1.7.1 · 1/12/2026

Consell «impulsiu» de 18 perfils (Clara, la de jocs oberts, no va fer falta) en 5 grups. Els informes complets són `informe-A…E`.
Els números del consell són propostes: ací diu què s'ha fet a la 1.7.1 i què queda. **Res d'açò s'ha provat amb persones**; marca **[cal provar]** el que depén de jugar.

## En 30 segons
1. **El BR és un «Showdown» de 8 jugadors, no un PUBG de 100** (`MaxPlayers = 8`, 7 bots com a màxim): el repte és fer-lo decidir-se per habilitat, no per sort. Mapes de ~54 caselles.
2. **La tormenta era massa lenta i no feia res fins al segon ~60–158**: el radi inicial (40) era més gran que el mapa. Per això «tothom corre al mig».
3. **9 de 10 mapes tenien la llegendària al centre** i la zona sempre es tancava al centre. Resultat: cap decisió.
4. **El topall de mal de 60 per segon igualava** Llançaflames, Minigun, SMG i Llançamines (179, 120, 78, 96 de DPS teòric): les armes «s'assemblaven» (Marc) perquè el sostre les igualava.
5. **Les passives no es notaven** (Marc, i ho confirmen Noa, Júlia, Jordi i Aina): cap dels amulets amb «proc» avisava.

## ✅ Fet a la 1.7.1
| Proposta | Qui | Com ha quedat |
|---|---|---|
| Zona en fases, cada cercle dins de l'anterior, centre que canvia | Oriol, Iker, Hugo, Marta | Comença als **30 s**; 3 fases de tancament (40, 40 i 35 s) amb pauses de 15 s; mal **5 / 8 / 12 per segon**; arriba al radi final als **175 s** (abans 285 s: **−39 %**). El radi inicial és el 62 % de l'ample. El centre de cada cercle cau a l'atzar dins de l'anterior |
| Cercle blanc de la zona següent | Oriol, Júlia | Al món i al minimapa |
| Avís de la zona | Aina, Júlia | Missatge «La zona es tanca en 5 s» i «LA ZONA ES TANCA!» amb la fase i el mal; el marcador diu la fase i quan arriba la següent |
| Llegendàries repartides | Oriol, Marta | El joc llig els cofres del mapa i fica **3 llegendàries** entre el 22 % i el 38 % de l'ample (separades), i **cap al centre** (el centre només té èpics). Igual a tots els PCs |
| Amulets que es noten | Noa, Júlia, Jordi, Aina | Cada «proc» (Pedra, Verí, Espines, Escut de vidre, Ploma, Dent de vampir, Cor de dragó, Llibre) fa eixir **nom + text + icona + so** a qui el porta. Les descripcions diuen **SEMPRE** o **QUAN PASSA** |
| Amulet nou: avís més llarg | Aina | De 3,5 a 5 s |
| Pity timer d'amulets | Noa | Cada cofre sense amulet suma un **8 %** al següent d'eixe jugador |
| Llibre prohibit | Dani, Noa | Ara el +30 % de mal també puja el topall (abans es perdia contra el sostre) |
| Botí i amulets en morir | Dani, Marta, Jordi | Al BR els amulets **cauen on mors**. Si ix de la partida, deixa armes i cures (si ix ell) i els amulets (ho fa l'amfitrió). Un jugador **mort no pot tocar els amulets** |
| Torreta | Dani, Marta, Hugo, Iker | **Abast 4,5** (abans 7), **25 s de vida** a PvP; **un rival la pot trencar** (1–3 cors segons el mal del tret); **no apunta mai al seu amo** a cap pantalla; no apunta a altres torretes |
| Mal per arma a PvP | Marta, Àlex | Topall **60 → 50 per segon**. **Llançaflames 1 per impacte (~30/s)**, **Minigun 2 (~40/s)**, **Sniper 50 de colp** (calen dos) |
| Empat de zona | Dani | Si els últims moren en el mateix instant, guanya qui tenia més vida |
| Llançaflames: combustible | Marc, Noa | **300 → 450 trets** (la barra de combustible ja existia) |
| Fantasma en fase | Ferran | Transparent = **no es pot colpejar** |
| Vareta curativa | Ferran | Cura **tots** els ferits de la trajectòria; en solitari ja no ix dels microbosses ni Mímics |

## 🆕 Mode nou: 1 contra 1 (versió primerenca)
Al millor de 3 rondes. L'amfitrió tria de 1 a 4 armes (16 possibles); qui no és l'amfitrió **en suggerix** i l'amfitrió decidix. Es pot jugar contra un bot. Mapes propis. Detall a `RELEASE_NOTES.md`.

## ⏭️ Proposat pel consell i NO fet (per a la 1.8 o després)
| Proposta | Esforç | Per què no ara |
|---|---|---|
| Caiguda de subministrament (llegendària que cau dins del cercle següent) | M | Cal crear un cofre en marxa i sincronitzar-lo |
| Super «Ràbia» per famílies d'arma; buffs de zona (1 carta de 3); sinergies elementals | M | Disseny gran: millor parlar-ho amb Ferran |
| Aterratge triat / spawns barrejats | M | Toca el compte enrere i el protocol |
| Escut d'aparició de 4 s i cofre de benvinguda | S/M | Cal provar l'equilibri |
| Senyals / pings i duos amb revifada | M / L | Format nou |
| Gas violeta (es confon el verd amb les mates), trama per a daltònics, pilar de llum de la llegendària | S | Art: s'ha d'ensenyar a Ferran |
| Ajustos de mòbil (disparar arrossegant, `Screen.sleepTimeout`, rendiment de la zona) | S/M | Cal provar en un Android real |
| Antitrampes de l'amfitrió (comprovar abast i línia de visió) | S/M | El mal el posa el client; en partides entre amics és tolerable |
| Preu de la llegendària del mercader (130 > banc màxim de 100) | S | Cal decidir els preus amb Ferran |
| Mutadors de sala, recompenses de «Una més», reptes | S/M | Disseny de progressió |

## 🧭 Direcció (desacords)
- **Iker** vol una *super* i *senyals* (Showdown); **el Crític (Ricard)** i **Dani** diuen «arreglar abans d'afegir». S'ha seguit el segon: primer bugs i claredat, després novetats.
- **Marta** vol nerfejar el DPS; **Iker** diu que el problema és la sort de la llegendària, no el DPS. S'ha fet les dos coses poc a poc: topall 50 i repartiment de llegendàries.
- **Jordi** avisa: amb 16 jugadors un host de casa no aguanta (~1,15 Mbit/s) → **màxim 8 jugadors** a la 1.7.1.

## 🧪 Pla de proves (Ferran, a mà)
1. BR amb 1 humà + 7 bots, 3 partides per mapa: acaba en ≤ 4 min? Hi ha guanyador i cap excepció al log?
2. Dos humans: un recull amulets i mor / ix: cauen? L'altre els pot agafar?
3. Torreta: posar-la, que el rival la trenque i que no dispare al seu amo (des dels dos PCs).
4. Cada amulet amb efecte: surt l'avís?
5. Zona: es veu el cercle blanc? Sap on anar el jugador? **[cal provar]** que el cercle 1 no deixa un costat massa lluny.
6. 1 contra 1: triar armes, suggerir-ne una des de l'altre PC, jugar 3 rondes i comprovar que acaba.

## Notes del consell (abans → amb els canvis proposats)
| Perfil | Ara | Amb canvis |
|---|---|---|
| Iker (Brawl Stars) | 5 | 8 |
| Noa (Soul Knight) | 5 | 8 |
| Dani (tester) | 4 | 7 (5 si no s'arreglen els bugs) |
| Oriol (nivells) | 5 | 8 |
| Júlia (art) | 6 | 8,5 |
| Jordi (xarxa) | 6 | 8 |
