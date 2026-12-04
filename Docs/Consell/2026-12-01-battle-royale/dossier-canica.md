# Dossier de dades · Alpha v1.7 · 2026-12-01

Rareses (enum ChestRarity): 0 Comu · 4 PocComu · 1 Rar · 2 Epic · 3 Llegendari. Cooldown en segons. DPS teoric = damage*pellets/cooldown (sense explosio ni pierce).
Camera: si una arma no melee te range >= 9, la camera s'allunya per a veure tot l'abast (el 'amplificador de FOV').
Cooldown: per casella (cada arma el seu), es conserva en guardar-la, soltar-la i entre pisos.

## Armes
| Arma | Rar | Dany | Pellets | CD | DPS teoric | Abast | Vel. bala | V (graus) | Extres |
|---|---|---|---|---|---|---|---|---|---|
| AK47 | 4 | 1 | 1 | 0.1263 | 7.9 | 7 | 18 | 4 |  |
| ArcLlum | 2 | 2 | 1 | 0.3 | 6.7 | 10 | 26 | 0 | travessa 3;  |
| BaculTorreta | 1 | 1 | 1 | 10 | 0.1 | 7 | 9 | 0 |  |
| Ballesta | 1 | 3 | 1 | 0.6 | 5.0 | 8.5 | 20 | 0 | travessa 2;  |
| BallestaCristall | 2 | 2 | 3 | 0.631579 | 9.5 | 8.5 | 20 | 9 | travessa 3; patro fix; efecte alentir;  |
| Bumerang | 1 | 2 | 1 | 0.7 | 2.9 | 5.5 | 11 | 0 | torna;  |
| DiscCometa | 2 | 1 | 1 | 0.28 | 3.6 | 8 | 13 | 0 | rebots 4;  |
| Escopeta | 1 | 1 | 6 | 0.85 | 7.1 | 4 | 12 | 22 | patro fix; abast aleatori 0.3; +1 de prop <1.5;  |
| EscutMirall | 2 | 3 | 1 | 0.7 | 4.3 | 1.8 | 12 | 0 | melee arc 90;  |
| EspasaVidre | 4 | 4 | 1 | 0.7 | 5.7 | 2.4 | 12 | 0 | melee arc 70; colp alternat;  |
| Ganxo | 2 | 2 | 1 | 1.6 | 1.2 | 6 | 16 | 0 |  |
| Laser | 3 | 3 | 1 | 0.6 | 5.0 | 12 | 35 | 0 | travessa 99;  |
| LlancaTempesta | 2 | 3 | 1 | 0.85 | 3.5 | 3 | 12 | 0 | melee arc 25; dash 1.2; colp alternat;  |
| Llancaflames | 3 | 1 | 2 | 0.067 | 29.9 | 2.8 | 9 | 14 | abast aleatori 0.35; trets max 300;  |
| Llancagranades | 2 | 1 | 1 | 1 | 1.0 | 6 | 9 | 0 | explosio r1.6 dany 4;  |
| Llancamines | 1 | 4 | 1 | 0.25 | 16.0 | 6 | 9 | 0 |  |
| MartellOrbital | 2 | 5 | 1 | 1.262 | 4.0 | 2.2 | 12 | 0 | melee arc 160; radial;  |
| Minigun | 3 | 1 | 1 | 0.05 | 20.0 | 6.5 | 19 | 12 | arrancada 0.6s; calor 60 refreda 15/s bloqueig 2s;  |
| Pedra | 0 | 1 | 1 | 0.65 | 1.5 | 6 | 12 | 0 |  |
| Pistola | 0 | 1 | 1 | 0.35 | 2.9 | 6 | 16 | 3 |  |
| ProjectorPolsos | 1 | 3 | 1 | 0.727 | 4.1 | 6.5 | 8 | 0 | efecte cadena;  |
| Revolver | 0 | 2 | 1 | 0.45 | 4.4 | 7.5 | 18 | 0 |  |
| SMG | 2 | 1 | 1 | 0.077 | 13.0 | 4.05 | 17 | 16.5 | abast aleatori 0.1;  |
| SabreCorall | 1 | 4 | 1 | 0.65 | 6.2 | 2 | 12 | 0 | melee arc 130; dash 0.85;  |
| Shuriken | 4 | 1 | 3 | 0.45 | 6.7 | 6 | 15 | 12 | travessa 1; patro fix;  |
| Sniper | 3 | 8 | 1 | 1.7 | 4.7 | 12 | 32 | 0 |  |
| Vareta | 2 | 2 | 1 | 0.41 | 4.9 | 8.5 | 9 | 0 | seguiment 6;  |
| VaretaCurativa | 1 | 1 | 1 | 2.5 | 0.4 | 7 | 9 | 0 |  |
| VaretaEspores | 1 | 1 | 3 | 1 | 3.0 | 7 | 11 | 10 | patro fix; efecte veri;  |

## Enemics i bosses (prefabs de Assets/Prefabs/Enemics)
| Enemic | Vida | Vel. | Dany | Vel. bala | Cooldown |
|---|---|---|---|---|---|
| Aranya | 3 | 3 | 1 |  | 2 |
| Banshee | 5 | 2 | 0 |  |  |
| BoletVeri | 5 | 0 | 1 | 4 |  |
| Bombardier | 5 | 1.6 | 0 |  |  |
| CapHidra | 20 |  |  |  |  |
| CavallerCorrupte | 100 | 2 | 1 | 5 |  |
| CorCristall | 120 | 0 | 1 | 5 |  |
| Cranc | 9 | 1.5 | 1 |  |  |
| CucSorra | 110 | 1.4 | 1 | 5 |  |
| CuinerBoig | 80 | 1.5 | 1 | 5 |  |
| Escarabat | 7 | 1.6 | 1 |  |  |
| EscarabatDaurat | 28 | 2.2 | 1 |  |  |
| Escorpi | 8 | 1.7 | 1 |  |  |
| EscutGuerrer | 10 | 1.5 | 1 |  |  |
| Esporer | 3 | 1.2 |  | 4 |  |
| Esquelet | 4 | 2 |  | 7 |  |
| FantasmaGel | 5 | 2 |  | 5 | 3.2 |
| Fenix | 105 | 2.3 | 1 | 5 |  |
| FranctiradorCristall | 4 | 1.6 | 0 |  |  |
| Gargola | 8 | 0 | 1 | 5.5 |  |
| Golem | 12 | 1.3 | 1 |  | 3 |
| GolemGegant | 90 | 1.3 | 1 | 5 |  |
| GranotaGegant | 34 | 1.5 | 1 |  |  |
| HidraLlac | 100 | 0 | 1 | 5 |  |
| Kamikaze | 2 | 2.6 |  |  |  |
| Llim | 5 | 2.2 | 1 |  |  |
| LlimacAcid | 8 | 1 | 1 |  |  |
| LlopNeu | 4 | 2.2 | 1 |  |  |
| Mag | 4 | 2 |  | 5 | 3.2 |
| MagCendra | 32 | 1.5 | 0 |  |  |
| MagFosc | 65 | 2 | 1 | 5 |  |
| Malo | 4 | 2.6 | 1 |  |  |
| Mimic | 14 | 2.2 | 0 |  |  |
| OrbitaCristall | 6 |  |  |  |  |
| ProfessorInfernal | 85 | 1.65 | 1 | 5 |  |
| Ratpenat | 2 | 3.4 | 1 |  | 1.3 |
| ReiClavegueres | 95 | 1.55 | 1 | 5 |  |
| ReiGel | 85 | 1.5 | 1 | 5 |  |
| ReiLlim | 70 | 1.6 | 1 | 5 |  |
| ReinaAranya | 80 | 1.8 | 1 | 5 |  |
| Salamandra | 7 | 2.6 | 1 |  |  |
| Sanador | 6 | 1.8 | 0 |  |  |
| Talp | 6 | 2 | 0 |  |  |
| Tirador | 3 | 2.2 |  | 6 |  |
| TorretaAntiga | 12 | 0 | 0 |  |  |
| UllFlotant | 26 | 1.6 | 0 |  |  |
| ValvulaClavegueres | 5 |  |  |  |  |

## Jugador
- Vida maxima: 5 cors.
- Hotbar 4 armes (1-4), 4 cures (5-8). Dash. Cooperatiu fins a 4 amb amfitrio autoritari.
