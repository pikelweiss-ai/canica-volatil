# Consell de Canica · interfície de l'Alpha 1.7 · 29/11/2026

> **Límit:** és una **simulació feta per Claude en una sola passada**. **Ningú ha jugat.** S'ha mirat el codi, les mides del HUD i una composició dels barrets feta fora del joc. **Estos canvis no s'han vist en pantalla**: el joc no s'ha tornat a compilar (ordre de Ferran).

## Veredicte
**Al codi quadra; encara no es pot donar per correcte.** Els scripts compilen en les dos configuracions sense errors. Falta compilar, passar les proves i mirar-ho en pantalla, sobretot en mòbil.

## Què s'ha revisat
| Canvi | Resultat de la revisió |
|---|---|
| Barra dels rivals | Torna a −0,55 (davall de la canica), com abans de la vesprada de Codex. |
| La teua vida | 6 opcions en AJUSTOS → INTERFÍCIE. La nova, «Fina davall teu, com els rivals», amaga el panell gran. |
| Barra davall del nom | Més curta: 214 en lloc de 296. No es deformen les lletres ni les icones. |
| Efectes | Icona + barra: velocitat i mal (temps), escut (quant en queda), matoll (sense barra). Canvia el que s'envia per xarxa: **protocol 35**. |
| Seme Inxo | Porta els 29 barrets, que seguixen el cap als 22 dibuixos. Les esteles no tenien cap bloqueig al codi. |
| Preus | Els 8 barrets nous tenen preu. Els 3 que eren gratis es lleven si els portaves sense comprar-los. |

## Trobat i corregit durant la revisió
- **Mòbil:** les icones d'efectes quedaven damunt del nom de l'arma.
- **Ja d'abans:** «vida damunt de la hotbar» xafava les cures en mòbil, i el nom de l'arma si les monedes anaven damunt de la hotbar. Ara l'altura es calcula. Comprovat **per càlcul** en 8 combinacions: cap solape vertical.
- **Lag:** la barra d'un efecte podia tornar-se a omplir sola si l'estat arribava amb retard.

## Què diuen (no aplicat; ho decidix Ferran)
| Qui | Opinió | Proposta |
|---|---|---|
| Pauet | «Una barra sense número no diu quants segons queden.» | Afegir els segons dins de la icona. |
| Júlia | Amb el panell gran, l'escut es veu dos vegades: al panell i com a icona. | Amagar la icona d'escut quan el panell es veu. |
| Laia | En el mode fi no veus el número de la teua vida. | Deixar-ho així (és «com els rivals») o posar un número xicotet. |
| Vortex | La barra davall pot tapar qui tens just baix. Abans ja era així. | Provar-ho jugant. |
| Marta | **Mòbil, pitjor cas** (monedes i vida damunt de la hotbar): les icones arriben prop del centre, on està la teua canica (fins a 410 de 900). | Provar-ho en un mòbil abans de publicar l'APK. |
| Noa | En la volantina el barret gira en angles que fan el píxel una mica dentat. | Deixar-ho: dura menys de mig segon. |
| Ricard | El protocol 35 deixa fora el ZIP pilot. | Passar a Carles el ZIP oficial. |

## Falta comprovar en la pròxima compilació
1. Veure les 6 posicions de la vida i les icones d'efectes en una partida PvP.
2. Seme Inxo amb barret i estela, en joc, en PERSONALITZAR i des d'un altre jugador.
3. PvP online amb dos jocs: la barra de temps des del jugador que no és amfitrió.
4. Android en un mòbil de veritat (no en tenim ací).
