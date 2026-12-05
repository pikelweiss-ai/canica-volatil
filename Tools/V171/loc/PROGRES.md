# Traducció completa del joc (5/12/2026) · progrés

Encàrrec de Ferran: traduir TOT el joc al castellà, anglés i hebreu, i que tot text nou es traduïsca sempre. Si hi ha dubtes de noms, preguntar-li.

## Com funciona
- `Loc.cs` tradueix cada text de TextMeshPro just abans de pintar-lo, buscant-lo a `Resources/Idiomes.txt` + `Resources/Traduccions/*.txt` (generats).
- Edita `Tools/V171/loc/parts/*.txt` (format `valencià ## castellà ## anglés ## hebreu`) i passa `py Tools/V171/loc/build.py`.
- Claus que comencen per `~` = trossos dins de textos compostos; `␣` = espai; `{0}` = tros variable (patró).
- Blocs: `blocs-arrels.txt` + `py Tools/V171/loc/dump-blocs.py` + `py Tools/V171/loc/gen-blocs.py` → `parts/10-blocs.txt` (657 noms).
- Provar: exe amb `-canicaLang 1|2|3 -canicaLocLog <fitxer>` apunta tot el que falta.
- Llistes de literals del codi: `py Tools/V171/lits.py; py Tools/V171/lits2.py; py Tools/V171/lits3.py` → out/lits-visibles.txt i lits-paraules.txt.

## Fet
01 interfície · 02 xarxa/PvP · 03 almanac/armes/enemics/cosmètics/paraules · 04 mapes PvP · 10 blocs.

## Per fer
05 editor de mapes · 06 mode creatiu/miscel·lània/«SÍ/NO» · 07 novetats (Changelog.cs) · recorregut amb bots (-canicaLocLog) per a les frases compostes · prova automàtica `locreport` · norma al CLAUDE.md · dubtes per a Ferran (Rei Llim en hebreu: «מלך הסליים»?, enemic «Malo», «Esporer»...).

## Estat final (5/12/2026)
Fet: 01-08 i 10 (≈2.300 frases), `Loc.cs` amb patrons/trossos/llistes/vinyetes/etiquetes/Sweep, bot `locwalk171`, `check.py`, norma al CLAUDE.md. Recorreguts de pantalles i partides PvP sense pendents reals. Falta: revisió de l'hebreu per un parlant natiu i respostes de Ferran als dubtes de noms.

## Decisions de Ferran sobre noms (5/12/2026)
- «Ciclotep», «Seme Inxo» i «Capvespre» es queden igual en els 3 idiomes (no es tradueixen).
- «Malo» és l'enemic morat; castellà «Malo», anglés «Baddie», hebreu «הרשע».
- «Rei Llim»: castellà «Rey limo», anglés «King Slime», hebreu «מלך הסליים» (pendent de revisió per un parlant d'hebreu).
