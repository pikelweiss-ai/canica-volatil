# -*- coding: utf-8 -*-
# Filtra les frases de lits.py que semblen text visible i les escriu a out/lits-visibles.txt (una per línia: fitxer:línia<TAB>frase)
import pickle, sys, re, os, collections
sys.stdout.reconfigure(encoding='utf-8')
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
found = pickle.load(open(os.path.join(HERE, 'out', 'lits.pkl'), 'rb'))
ROOT_SRC = {}
def line_of(rel, i):
    if rel not in ROOT_SRC: ROOT_SRC[rel] = open(os.path.join(ROOT, rel), encoding='utf-8', errors='ignore').read().split('\n')
    return ROOT_SRC[rel][i - 1]
skip_file = ('Assets/Editor/', 'Assets/TextMesh Pro/', 'Assets/Scripts/Net/NetBot', 'Assets/Scripts/Net/Relay', 'Assets/Scripts/Net/UPnP', 'Assets/Scripts/Net/NetCloud')
out = []
for t, locs in found.items():
    if re.fullmatch(r'[\w./\-:#{}\[\]()%,+*=<>|?!&~$@^]+', t) and ' ' not in t: continue
    keep = []
    for rel, i in locs:
        if rel.startswith(skip_file): continue
        l = line_of(rel, i)
        if re.search(r'Debug\.(Log|Warn|Error)|Exception\(|\[Header|\[Tooltip|Resources\.Load|PlayerPrefs|\.Find\(|name\s*=\s*"|GameObject\("|new GameObject|Shader\.Find|CompareTag|SetTrigger|Path\.', l) and not re.search(r'Text\(|Button\(|Label|Toast|Show\(|\.text\s*=|Notice|notice', l): continue
        keep.append((rel, i))
    if keep: out.append((t, keep))
print(len(out))
with open(os.path.join(HERE, 'out', 'lits-visibles.txt'), 'w', encoding='utf-8') as f:
    for t, keep in out:
        f.write(f'{keep[0][0].split("/")[-1]}:{keep[0][1]}\t{t}\n')
by = collections.Counter(k[0][0].split('/')[-1] for t, k in out)
print(by.most_common(25))
