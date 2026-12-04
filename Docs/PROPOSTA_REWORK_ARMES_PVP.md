# Proposta: rework del Làser i de les armes que s'assemblen (PvP) · 4/12/2026

**Estat:** només proposta. Res d'això està fet. Cal que Ferran trie què es fa.
**Per què:** en PvP moltes armes són «una bala recta que lleva X cada Y segons». Canvien els números, però no es juga diferent. A més, ara el mal de PvP va **sobre 5** (una arma de mal 1 lleva 5; abans 6).

## 1. Com estan ara (PvP, mal sobre 5, topall de 50 per segon per atacant)

| Arma | Mal per impacte | Cadència (s) | DPS nominal | Què la fa diferent ara |
|---|---|---|---|---|
| Pistola | 5 | 0,35 | 14 | res |
| Revòlver | 10 | 0,45 | 22 | un poc més de mal |
| AK-47 | 5 | 0,13 | 40 | cadència |
| SMG | 4 (nerf) | 0,08 | 52 | cadència i dispersió |
| Minigun | 2 | 0,05 | 40 | cadència i dispersió |
| Rebotador | 5 (10 si ha rebotat) | 0,28 | 18 | rebota |
| Ballesta | 15 | 0,6 | 25 | travessa 2 |
| **Làser** | **15** | **0,6** | **25** | **travessa tot, bala molt ràpida (35), abast 12** |
| Vareta màgica | 10 | 0,41 | 24 | persegueix |
| Projector de polsos | 15 | 0,73 | 21 | lent, efecte |
| Sniper | 50 | 1,7 (x1,4) | 21 | un colp |
| Arc de llum | 50 carregat | càrrega x1,4 | 29 | càrrega |
| Escopeta | 5 x 6 bales | 0,85 | 35 | curt, ventall |
| Ballesta de cristall | 10 x 3 | 0,63 | 47 | ventall, ralentix |
| Shurikens | 5 x 3 | 0,45 | 33 | ventall, travessa 1 |
| Llançaflames | 1 x 2 (per impacte) | 0,07 | 30 | molt curt |
| Llançamines | 15 explosió | 0,25 | 60 | mines |
| Sabre de corall / Espasa de vidre | 20 / 20 | 0,65 / 0,7 | 31 / 29 | **quasi iguals** |

## 2. Làser (el que Ferran vol repensar)
Ara és «una Ballesta que travessa tot i va més ràpida»: mateix mal, mateixa cadència, sense identitat pròpia. Opcions:

- **A (recomanada) · Raig continu.** Mantens el botó i surt un raig visible (abast 9). El mal **creix mentre toques el mateix rival**: 2, 4, 6... per segon fins a un màxim, i es reinicia si el perds de vista. Té **energia** (com l'escut): s'esgota i cal esperar. **El para l'Escut de mirall** i les parets. És ràpid de veure i d'esquivar (trencar la línia).
- **B · Raig carregat.** Com l'Arc, però sense travessar res: manté 1 s, dispara un raig de 40 que es veu abans (línia roja que avisa).
- **C · Rebot.** El raig rebota una vegada en una paret (angles). Molt tàctic, difícil de llegir.

## 3. Grups d'armes que s'assemblen i com separar-les
1. **Bala recta (Pistola, Revòlver, AK-47, SMG, Minigun):**
   - AK-47: **ràfegues de 3** amb pausa (precisa, ritme).
   - SMG: la **dispersió creix** mentre dispares (de prop és bona, de lluny no).
   - Minigun: **s'escalfa** (0,6 s per arrancar) i et **frena** mentre dispara.
   - Revòlver: **6 trets** i una recàrrega curta; molt precís.
2. **Mal alt precís (Ballesta, Sniper, Arc, Làser):** Ballesta = travessa 2 i **marca** el rival; Sniper = 50 i s'**avisa** amb un punt roig; Arc = càrrega; Làser = raig (punt 2). Així cadascuna té un joc.
3. **Ventall (Escopeta, Ballesta de cristall, Shurikens, Vareta d'espores):** Escopeta = **mal que baixa amb la distància**; Cristall = ralentix; Shurikens = **tornen** (colpegen dos cops); Espores = veneno i **núvol**.
4. **Cos a cos (Sabre de corall, Espasa de vidre, Llança, Martell, Escut):** el Sabre i l'Espasa són quasi iguals. Sabre = **combo de 2 colps ràpids**; Espasa = **un colp lent i fort** (30) amb arc ample; Llança = abast; Martell = ona de xoc; Escut = pare i empeny.
5. **Àrea (Llançaflames, Llançagranades, Llançamines):** funcionen. Llançamines ja nerfejat (15).

## 4. Ordre proposat
1. Decidir Làser (A, B o C).
2. Separar AK-47, SMG, Minigun (punt 3.1): és el més sentit en jugar.
3. Sabre / Espasa (3.4), que és fàcil.
4. La resta, si els bots i les proves no ho desaconsellen.
Cada canvi: prova de bots, taula de DPS i, abans de publicar, una partida amb persones.

## 5. Notes
- El **topall de 50 per segon** fa que el SMG i el Llançamines no puguen passar de 50, per molt que el número nominal siga més alt.
- Ara el mal de PvP és `ScaleDamage(mal) = mal x 5` (mínim 4). Les excepcions fixes són a `PvpMatch.WeaponPvpDamage`.

## 6. Decisions de Ferran (4/12/2026) · APLICADES
Ferran ha respost a la proposta amb números concrets. Ja estan fets (build V171-x):

| Arma | Abans | Ara |
|---|---|---|
| Ballesta de cristall | 10 per bala (x3), cadència 0,63 s | **7 per bala** (x3), cadència **0,72 s** (també a la masmorra) |
| Arc de llum | 50 a càrrega total, a la masmorra 8 | **40** en PvP i **7** a la masmorra (càrrega de 2 a 7) |
| Minigun | 2 per bala | **3 per bala** (60 nominals; el topall de 50 per segon la frena) |
| Llançaflames | 1 per impacte | **2 per impacte** (2 bales x ~15 per segon = 60 nominals, el mateix DPS que la Minigun) |
| Vareta màgica | 10 | **5** (a la masmorra no canvia) |

- El Làser i el rework de la resta d'armes (punts 2-4) **continuen pendents**: Ferran només ha tocat els números.
- Detall: l'Arc fa 40 només a càrrega total (7); amb menys càrrega fa `mal x 5`. En DPS real tarda 1,2 s x 1,4 en PvP, per això són ~24 per segon, no els 95 nominals de la taula del bot.
- També s'ha arreglat que al **PVP lliure** (mapa lliure) les armes ara usen els mateixos mals fixos que als modes PvP (abans només valien als modes de ronda).
