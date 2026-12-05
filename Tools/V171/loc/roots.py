# -*- coding: utf-8 -*-
# Arrels dels noms de blocs (sense el sufix de la peça: NE/NO/SE/SO/centre, dre/esq/mig, cap/peus, H/V/T/creu, canto...)
import sys, os, re, collections
sys.stdout.reconfigure(encoding='utf-8')
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..'))
SUF = r'( canto)?( (NE|NO|SE|SO|centre))$|( (dre|esq|mig|cap|peus|popa|H|V|T|creu|recte H|recte V))$'
def split(n):
    m = re.search(r'( canto NE| canto NO| canto SE| canto SO| NE| NO| SE| SO| centre| dre| esq| mig| cap| peus| popa| creu| recte H| recte V| H| V| T)$', n)
    return (n[:m.start()], m.group(1).strip()) if m else (n, '')
if __name__ == '__main__':
    roots = collections.OrderedDict(); sufs = collections.Counter()
    for l in open(os.path.join(ROOT, 'Tools', 'V171', 'out', 'blocs-noms.txt'), encoding='utf-8').read().split('\n'):
        fam, n = l.split('\t'); r, s = split(n); roots.setdefault(r, set()).add(s); sufs[s] += 1
    print(len(roots), sufs)
    print(' | '.join(roots))
