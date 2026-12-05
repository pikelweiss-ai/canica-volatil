# -*- coding: utf-8 -*-
# Genera parts/10-blocs.txt: els noms dels blocs del catàleg = arrel (blocs-arrels.txt) + sufix de la peça traduït.
# Cal tindre Tools/V171/out/blocs-noms.txt (py Tools/V171/loc/dump-blocs.py). Si entren blocs nous, s'afig l'arrel a blocs-arrels.txt i es torna a passar.
import sys, os, re
sys.stdout.reconfigure(encoding='utf-8')
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.normpath(os.path.join(HERE, '..', '..', '..'))
sys.path.insert(0, HERE)
from roots import split
SUF = {  # sufix: (es, en, he)
    'NE': ('NE', 'NE', 'צפון-מזרח'), 'NO': ('NO', 'NW', 'צפון-מערב'), 'SE': ('SE', 'SE', 'דרום-מזרח'), 'SO': ('SO', 'SW', 'דרום-מערב'),
    'centre': ('centro', 'centre', 'מרכז'), 'dre': ('der.', 'right', 'ימין'), 'esq': ('izq.', 'left', 'שמאל'), 'mig': ('medio', 'middle', 'אמצע'),
    'cap': ('cabecera', 'head', 'ראש'), 'peus': ('pies', 'foot', 'רגליים'), 'popa': ('popa', 'stern', 'ירכתיים'), 'creu': ('cruz', 'cross', 'צלב'),
    'H': ('H', 'H', 'H'), 'V': ('V', 'V', 'V'), 'T': ('T', 'T', 'T'), 'recte H': ('recto H', 'straight H', 'ישר H'), 'recte V': ('recto V', 'straight V', 'ישר V'),
}
for corner in ('NE', 'NO', 'SE', 'SO'):
    es, en, he = SUF[corner]
    SUF['canto ' + corner] = ('esquina ' + es, 'corner ' + en, 'פינה ' + he)
OVERRIDE = {  # nom complet que no es compon bé
    'Senyal creu': ('Señal de cruz', 'Cross sign', 'שלט צלב'),
}
arrels = {}
for l in open(os.path.join(HERE, 'blocs-arrels.txt'), encoding='utf-8').read().split('\n'):
    if not l.strip() or l.startswith('#'): continue
    c = l.split(' ## ')
    assert len(c) == 4, l
    arrels[c[0]] = c[1:]
lines, missing, seen = [], [], set()
for l in open(os.path.join(ROOT, 'Tools', 'V171', 'out', 'blocs-noms.txt'), encoding='utf-8').read().split('\n'):
    fam, name = l.split('\t')
    if name in seen: continue
    seen.add(name)
    if name in OVERRIDE: es, en, he = OVERRIDE[name]
    else:
        root, suf = split(name)
        if root not in arrels: missing.append(root); continue
        a = arrels[root]
        if suf:
            s = SUF[suf]
            es, en, he = a[0] + ' ' + s[0], a[1] + ' ' + s[1], a[2] + ' ' + s[2]
        else: es, en, he = a
    lines.append(f'{name} ## {es} ## {en} ## {he}')
if missing:
    print('FALTEN ARRELS:', sorted(set(missing))); sys.exit(1)
out = os.path.join(HERE, 'parts', '10-blocs.txt')
open(out, 'w', encoding='utf-8', newline='\n').write('# 10 · Noms dels blocs (GENERAT per gen-blocs.py: no s\'edita a mà; edita blocs-arrels.txt)\n' + '\n'.join(lines) + '\n')
print(len(lines), 'noms de blocs')
