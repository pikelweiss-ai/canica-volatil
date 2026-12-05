# -*- coding: utf-8 -*-
# Paraules soltes (una sola paraula) del codi que van a la pantalla: complementa lits2.py. Escriu out/lits-paraules.txt
import pickle, sys, re, os
sys.stdout.reconfigure(encoding='utf-8')
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
found = pickle.load(open(os.path.join(HERE, 'out', 'lits.pkl'), 'rb'))
src = {}
def line_of(rel, i):
    if rel not in src: src[rel] = open(os.path.join(ROOT, rel), encoding='utf-8', errors='ignore').read().split('\n')
    return src[rel][i - 1]
skip_file = ('Assets/Editor/', 'Assets/TextMesh Pro/', 'Assets/Scripts/Net/NetBot', 'Assets/Scripts/Net/Relay', 'Assets/Scripts/Net/UPnP', 'Assets/Scripts/Net/NetCloud')
ui = re.compile(r'UIKit\.(Text|Button|Input|Label)|\.text\s*=|SetLabel|Label\(|Toast|Notice|notice|Show\(|string\[\]\s*\w+\s*=|Text\(|Button\(|\.Show|\bTitle\b|banner|Caption')
word = re.compile(r"[A-ZÀ-Úa-zà-ú][A-Za-zÀ-ÿ·'’ \-!?.:,/()0-9]{1,60}")
out = []
for t, locs in found.items():
    if not word.fullmatch(t) or t.startswith(('Tilemap',)): continue
    if re.fullmatch(r'[a-z][A-Za-z0-9_]*', t): continue         # identificadors camelCase/minúscules
    keep = [(r, i) for r, i in locs if not r.startswith(skip_file) and ui.search(line_of(r, i))]
    if keep: out.append((t, keep[0]))
print(len(out))
with open(os.path.join(HERE, 'out', 'lits-paraules.txt'), 'w', encoding='utf-8') as f:
    for t, (r, i) in out: f.write(f'{r.split("/")[-1]}:{i}\t{t}\n')
