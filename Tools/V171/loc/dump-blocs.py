# -*- coding: utf-8 -*-
# Llista els noms (displayName) dels blocs del catàleg amb la família i el tema: Tools/V171/out/blocs-noms.txt
import re, glob, collections, sys, os
sys.stdout.reconfigure(encoding='utf-8')
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..'))
def un(s):
    s = s.strip()
    if s.startswith('"'):
        s = re.sub(r'\\x([0-9A-Fa-f]{2})', lambda x: chr(int(x.group(1), 16)), s).strip('"')
        s = re.sub(r'\\u([0-9A-Fa-f]{4})', lambda x: chr(int(x.group(1), 16)), s)
    elif s.startswith("'"): s = s.strip("'")
    return s
names = collections.OrderedDict(); fam = collections.Counter()
for f in sorted(glob.glob(os.path.join(ROOT, 'Assets', 'Blocks', '**', '*.asset'), recursive=True)):
    t = open(f, encoding='utf-8', errors='ignore').read()
    m = re.search(r'displayName: (.*)', t); fa = re.search(r'family: (.*)', t); th = re.search(r'theme: (.*)', t)
    if not m: continue
    names[un(m.group(1))] = (un(fa.group(1)) if fa else '', un(th.group(1)) if th else '')
    fam[un(fa.group(1)) if fa else ''] += 1
print(len(names)); print(fam.most_common())
print(collections.Counter(v[1] for v in names.values()).most_common())
open(os.path.join(ROOT, 'Tools', 'V171', 'out', 'blocs-noms.txt'), 'w', encoding='utf-8').write('\n'.join(f'{v[0]}\t{k}' for k, v in names.items()))
