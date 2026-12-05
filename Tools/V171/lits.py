# -*- coding: utf-8 -*-
# Extreu les frases entre cometes del codi C# (per a la traducció d'idiomes). Ús: py Tools/V171/lits.py
import re, glob, sys, collections, pickle, os
sys.stdout.reconfigure(encoding='utf-8')
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
lit = re.compile(r'(?<![\w@$])(\$?)"((?:[^"\\\n]|\\.)*)"')
words = re.compile(r"[A-Za-zÀ-ÿ·'’]{2,}")
found = collections.OrderedDict()
for f in glob.glob(os.path.join(ROOT, 'Assets', '**', '*.cs'), recursive=True):
    rel = os.path.relpath(f, ROOT).replace(os.sep, '/')
    if '/Net/NetBot' in rel or rel.startswith('Assets/Scripts/Pvp/PvpMaps.'): continue
    for i, l in enumerate(open(f, encoding='utf-8', errors='ignore'), 1):
        if l.strip().startswith('//'): continue
        for m in lit.finditer(l):
            t = m.group(2)
            if len(t) < 3 or not words.search(t): continue
            found.setdefault(t, []).append((rel, i))
print(len(found))
pickle.dump(found, open(os.path.join(ROOT, 'Tools', 'V171', 'out', 'lits.pkl'), 'wb'))
