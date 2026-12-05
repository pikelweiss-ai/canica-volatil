# -*- coding: utf-8 -*-
# Construeix les taules d'idiomes del joc a partir dels fitxers de Tools/V171/loc/parts/*.txt.
#   py Tools/V171/loc/build.py            -> valida i escriu Assets/Resources/Traduccions/<part>.txt (amb tabuladors, com demana Loc.cs)
#
# FORMAT de cada part (una frase per línia, 4 columnes separades per « ## »):
#     valencià ## castellà ## anglés ## hebreu
#   - Les línies buides i les que comencen per «#» (sense espai) són comentaris.
#   - «\n» (dos caràcters) = salt de línia dins del text.
#   - «␣» = un espai (per als trossos que comencen o acaben en espai).
#   - «{0}», «{1}»... = trossos variables (noms, números): la clau passa a ser un patró.
#   - Si la clau comença per «~», és un TROS: es canvia dins de qualsevol text compost que no tinga traducció exacta
#     (p. ex. «~␣ha capturat la bandera!»). Els trossos més llargs van primer.
# Norma (Ferran, 5/12/2026): tot text nou del joc es posa ací, en els tres idiomes, abans de donar la feina per acabada.
import os, re, sys, glob
sys.stdout.reconfigure(encoding='utf-8')
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, '..', '..', '..'))
PARTS = os.path.join(HERE, 'parts')
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Traduccions')
SEP = ' ## '
os.makedirs(OUT, exist_ok=True)
problems = 0
total = 0
keys = {}
for path in sorted(glob.glob(os.path.join(PARTS, '*.txt'))):
    name = os.path.basename(path)
    rows = []
    for n, raw in enumerate(open(path, encoding='utf-8').read().split('\n'), 1):
        line = raw.rstrip('\r')
        if not line.strip() or line.startswith('#'): continue
        cells = line.split(SEP)
        if len(cells) != 4:
            print(f'{name}:{n}: {len(cells)} columnes (calen 4): {line[:90]}'); problems += 1; continue
        cells = [c.replace('␣', ' ') for c in cells]
        if any(c == '' for c in cells):
            print(f'{name}:{n}: columna buida: {line[:90]}'); problems += 1; continue
        # una clau que comença o acaba en espai és un tros d'un text compost: es tracta com a «~tros»
        if not cells[0].startswith('~') and (cells[0] != cells[0].strip()) and '{' not in cells[0]:
            cells[0] = '~' + cells[0]
        # a les files de trosso («~») els valors no porten «~»: es llevaria de la traducció
        if cells[0].startswith('~'):
            cells = [cells[0]] + [c[1:] if c.startswith('~') else c for c in cells[1:]]
        ph = [sorted(re.findall(r'\{\d\}', c)) for c in cells]
        if not (ph[0] == ph[1] == ph[2] == ph[3]):
            print(f'{name}:{n}: els {{n}} no coincideixen: {line[:90]}'); problems += 1
        if cells[0] in keys:
            print(f'{name}:{n}: repetida (ja a {keys[cells[0]]}): {cells[0][:60]}'); problems += 1
        keys[cells[0]] = f'{name}:{n}'
        if any('\t' in c for c in cells):
            print(f'{name}:{n}: tabulador dins del text'); problems += 1
        rows.append('\t'.join(cells))
    total += len(rows)
    out = os.path.join(OUT, name)
    open(out, 'w', encoding='utf-8', newline='\n').write('\n'.join(rows) + '\n')
    print(f'{name}: {len(rows)} frases')
print(f'TOTAL {total} frases, {problems} problemes')
sys.exit(1 if problems else 0)
