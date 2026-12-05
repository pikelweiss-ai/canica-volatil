# -*- coding: utf-8 -*-
# Noms i descripcions dels mapes PvP (name/info de PvpMaps*.cs) -> Tools/V171/out/mapes-textos.txt
import re, glob, sys, os
sys.stdout.reconfigure(encoding='utf-8')
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..'))
rows = []
for f in sorted(glob.glob(os.path.join(ROOT, 'Assets', 'Scripts', 'Pvp', 'PvpMaps*.cs'))):
    t = open(f, encoding='utf-8').read()
    for m in re.finditer(r'name = "((?:[^"\\]|\\.)*)", mode = RoomMode\.(\w+)', t):
        seg = t[m.end():m.end() + 3000]
        inf = re.search(r'info = "((?:[^"\\]|\\.)*)"', seg)
        rows.append((m.group(2), m.group(1), inf.group(1) if inf else ''))
with open(os.path.join(ROOT, 'Tools', 'V171', 'out', 'mapes-textos.txt'), 'w', encoding='utf-8') as out:
    for mode, name, info in rows: out.write(f'{mode}\t{name}\t{info}\n')
print(len(rows))
for mode, name, info in rows: print(f'[{mode[:3]}] {name} :: {info}')
