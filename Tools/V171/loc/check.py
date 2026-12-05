# -*- coding: utf-8 -*-
# Comprova quines frases del codi (entre cometes) NO tenen traducció a les parts: exacta, patró {0} o tros «~».
# Ús: py Tools/V171/loc/check.py [--all]      (--all inclou també els noms interns que probablement no es veuen)
# Norma: tot text visible nou ha d'eixir ací amb 0 pendents (o s'ha d'afegir a parts/*.txt).
import os, re, sys, glob, subprocess
sys.stdout.reconfigure(encoding='utf-8')
HERE = os.path.dirname(os.path.abspath(__file__)); V = os.path.dirname(HERE); ROOT = os.path.normpath(os.path.join(V, '..', '..'))
for s in ('lits.py', 'lits2.py', 'lits3.py'):
    subprocess.run([sys.executable, os.path.join(V, s)], stdout=subprocess.DEVNULL, check=True)
exact, patterns, frags = set(), [], []
for f in sorted(glob.glob(os.path.join(HERE, 'parts', '*.txt'))):
    for l in open(f, encoding='utf-8').read().split('\n'):
        if not l.strip() or l.startswith('#'): continue
        c = l.split(' ## ')
        if len(c) != 4: continue
        k = c[0].replace('␣', ' ').replace('\\n', '\n')
        if k != k.strip() and not k.startswith('~') and '{' not in k: k = '~' + k
        if k.startswith('~'): frags.append(k[1:])
        elif '{0}' in k: patterns.append(re.compile('^' + re.sub(r'\\\{\d\\\}', '(.+?)', re.escape(k)) + '$', re.S))
        else: exact.add(k)
main = os.path.join(ROOT, 'Assets', 'Resources', 'Idiomes.txt')
for l in open(main, encoding='utf-8').read().split('\n'):
    if l and not l.startswith('#') and '\t' in l: exact.add(l.split('\t')[0].replace('\\n', '\n'))
def covered(t):
    if t in exact: return True
    if any(p.match(t) for p in patterns): return True
    if any(f in t for f in frags): return True
    if '\n' in t: return all(covered(x) or not re.search(r'[A-Za-zÀ-ÿ]', x) for x in t.split('\n'))
    return False
rows = []
for name in ('lits-visibles.txt', 'lits-paraules.txt'):
    for l in open(os.path.join(V, 'out', name), encoding='utf-8').read().split('\n'):
        if '\t' not in l: continue
        w, t = l.split('\t', 1)
        rows.append((w, t.replace('\\n', '\n').replace('\\"', '"').replace('\\\\', '\\')))
seen, missing = set(), []
INTERNAL = re.compile(r'^(Boto |Fons|Panell|Marc |Barra |Cercle|Ombra|Llista |Cos |Camp |Text|Mapa prova|Canica/|Tilemap|Ignore|Avis |Rastre|Quadr|Vora |Targeta|Banda|Selector|Preu|Viewport|Contingut|Pista|Linia)')
for w, t in rows:
    if t in seen: continue
    seen.add(t)
    if not re.search(r'[A-Za-zÀ-ÿ]{3}', t) or re.fullmatch(r'[\w.:/\-]+', t) and ' ' not in t and t[0].islower(): continue
    if '--all' not in sys.argv and (INTERNAL.match(t) or '{' in t and '}' in t and t.startswith('{')): continue
    if not covered(t): missing.append((w, t))
print(f'{len(missing)} frases del codi sense traducció (de {len(seen)}).')
for w, t in missing: print(f'  {w}\t{t[:140]!r}')
sys.exit(1 if missing else 0)
