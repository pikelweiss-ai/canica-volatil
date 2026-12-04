# -*- coding: utf-8 -*-
# Mapes PvP nous de l'Alpha 1.7.1 (8 mapes). Autocontingut: llig la llista de blocs i l'alfabet de
# Assets/Scripts/Pvp/PvpMaps.g.cs i si cada bloc és passable dels .asset de Assets/Blocks (el mateix criteri que
# Tools/V170/blocks.js). Escriu Tools/V171/out/PvpMaps.171.g.cs i una previsualització PNG per mapa a out/preview.
#
# Coordenades: dins d'este script es treballa com en mapkit.js, amb y cap avall (fila 0 = DALT de la imatge).
# En escriure el .cs es giren les files i les y (fila 0 del joc = BAIX), igual que Tools/V170/exportar.js.
# Ús: py Tools/V171/mapes171.py   (torna codi 1 si algun mapa no passa la validació)
import os, re, sys, math, random, zlib, struct
from collections import deque

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
ASSETS = os.path.join(ROOT, 'Assets')
SRC = os.path.join(ASSETS, 'Scripts', 'Pvp', 'PvpMaps.g.cs')
OUT = os.path.join(HERE, 'out')
PREVIEW = os.path.join(OUT, 'preview')


# ------------------------------------------------------------------ catàleg
def parse_catalog():
    t = open(SRC, encoding='utf-8').read()
    blk = re.search(r'static readonly string\[\] Blocks =\s*\{(.*?)\};', t, re.S).group(1)
    blocks = re.findall(r'"([^"]+)"', blk)
    alpha = re.search(r'const string Alphabet = "([^"]*)";', t).group(1)
    if len(alpha) < len(blocks):
        raise SystemExit('Alphabet més curt que Blocks')
    return blocks, alpha


def parse_props():
    props = {}
    for d, _, fs in os.walk(os.path.join(ASSETS, 'Blocks')):
        for f in fs:
            if not f.endswith('.asset'):
                continue
            t = open(os.path.join(d, f), encoding='utf-8', errors='ignore').read()
            m = re.search(r'^  id: (.*)$', t, re.M)
            if not m:
                continue
            bid = m.group(1).strip().strip('"').strip()
            props[bid] = {'passable': 'passable: 1' in t, 'full': 'fullBlock: 1' in t, 'breakable': 'breakable: 1' in t}
    return props


BLOCKS, ALPHA = parse_catalog()
PROPS = parse_props()
INDEX = {b: i for i, b in enumerate(BLOCKS)}


def need(bid):
    if bid not in INDEX:
        raise SystemExit('Bloc que no és a la llista Blocks de PvpMaps.g.cs: ' + bid)
    if bid not in PROPS:
        raise SystemExit('Bloc sense .asset a Assets/Blocks: ' + bid)
    return bid


def is_water(b): return b is not None and 'Aigua' in b
def is_bush(b): return b is not None and b.startswith('Vegetacio/Seto')
def is_solid(b): return b is not None and not PROPS[b]['passable']


N = lambda n: need('Natura/' + n)
T = lambda n: need('Terres/' + n)
PA = lambda n: need('Parets/' + n)
PO = lambda n: need('Port/' + n)
TR = lambda n: need('Troncs/' + n)
V = lambda n: need('Vegetacio/' + n)
OB = lambda n: need('Objectes/' + n)

GRASS_PATCH = [N('Gespa_trevols'), N('Gespa_alta')]
GRASS_SPECK = [N('Gespa_flors_margarides'), N('Gespa_flors_grogues'), N('Gespa_flors_blaves')]
THEMES = {
    'moll': dict(floor=T('Vorera'), patch=[T('Formigo')], speck=[], path=T('Parquet'), indoor=T('Formigo'), base=T('Rajola_blava'),
                 wall=PA('Paret_fusta_vertical'), wall2=[PA('Paret_roig_fosc')], bush=[V('Seto_alt')],
                 props=[PO('Barril_centre'), PO('Caixa_fusta_centre'), PO('Caixa_peix_centre'), PO('Corda_enrotllada_centre')],
                 water=N('Aigua_fosca'), bridge=T('Parquet'), border=PA('Paret_fusta_vertical'), decor=[]),
    'volca': dict(floor=T('Formigo_fosc'), patch=[T('Grava')], speck=[], path=T('Grava'), indoor=T('Formigo'), base=T('Rajola_blava'),
                  wall=PA('Castell_fosc'), wall2=[N('Roca_cova_magma'), N('Roca_cova_magma'), N('Roca_cova_marro')], bush=[V('Seto_tardor')],
                  props=[TR('Roca_gran'), N('Roca_cova_magma'), N('Roca_cova_marro'), N('Mineral_robi'), N('Mineral_carbo')],
                  water=N('Aigua_nit'), bridge=T('Grava'), border=PA('Castell_fosc'), decor=[]),
    'castells': dict(floor=N('Gespa_1'), patch=GRASS_PATCH, speck=GRASS_SPECK, path=T('Vorera'), indoor=T('Marbre'), base=T('Rajola_blava'),
                     wall=PA('Castell_blocs'), wall2=[N('Fulles_verd')], bush=[V('Seto_flors_blanques'), V('Seto_flors_roses'), V('Seto_verd')],
                     props=[TR('Roca_gran'), TR('Roca_musgo'), TR('Soca'), PO('Barril_centre')],
                     water=N('Aigua_profunda'), bridge=T('Parquet'), border=PA('Castell_blocs'),
                     decor=[V('Flor_rosa'), V('Flor_tulipa_vermella'), V('Flor_tulipa_groga')]),
    'placa': dict(floor=T('Vorera'), patch=[T('Formigo')], speck=[], path=T('Formigo'), indoor=T('Marbre'), base=T('Rajola_blava'),
                  wall=PA('Totxo_blanc'), wall2=[PA('Castell_blocs')], bush=[V('Seto_verd')], props=[OB('Taula_blanca')],
                  water=N('Aigua_profunda'), bridge=T('Parquet'), border=PA('Totxo_blanc'), decor=[V('Flor_rosa')]),
    'pont': dict(floor=T('Vorera'), patch=[T('Formigo')], speck=[], path=T('Formigo'), indoor=T('Parquet'), base=T('Rajola_blava'),
                 wall=PA('Paret_fusta_vertical'), wall2=[PA('Paret_roig_fosc')], bush=[V('Seto_alt')],
                 props=[PO('Caixa_fusta_centre'), PO('Caixa_peix_centre'), PO('Barril_centre')],
                 water=N('Aigua_fosca'), bridge=T('Parquet'), border=PA('Paret_fusta_vertical'), decor=[]),
    'gel': dict(floor=T('Neu_1'), patch=[T('Neu_2')], speck=[T('Neu_pisada')], path=T('Grava'), indoor=T('Parquet'), base=T('Rajola_blava'),
                wall=PA('Castell_blocs'), wall2=[N('Gel_glacera')], bush=[V('Seto_neu')], props=[TR('Roca_gran')],
                water=N('Aigua_fosca'), bridge=T('Parquet'), border=PA('Castell_blocs'), decor=[]),
    'cap': dict(floor=N('Gespa_1'), patch=GRASS_PATCH, speck=GRASS_SPECK, path=T('Terra'), indoor=T('Parquet'), base=T('Rajola_blava'),
                wall=PA('Castell_blocs'), wall2=[N('Fulles_verd')], bush=[V('Seto_verd'), V('Seto_dens')],
                props=[TR('Roca_musgo'), TR('Soca'), TR('Roca_gran'), TR('Tronc_caigut')],
                water=N('Aigua_profunda'), bridge=T('Parquet'), border=N('Roca_cova_gran'), decor=[V('Flor_margarida'), V('Flor_mata_mixta')]),
    'hivern': dict(floor=T('Neu_1'), patch=[T('Neu_2')], speck=[T('Neu_pisada')], path=T('Grava'), indoor=T('Parquet'), base=T('Rajola_blava'),
                   wall=PA('Totxo_vermell'), wall2=[N('Gel_glacera')], bush=[V('Seto_neu')],
                   props=[PO('Caixa_fusta_centre'), PO('Barril_centre'), TR('Roca_gran')],
                   water=N('Aigua_fosca'), bridge=T('Parquet'), border=PA('Castell_blocs'), decor=[]),
}
RED_SWAP = {T('Rajola_blava'): T('Catifa_vermella'), PA('Teulada_blava'): PA('Teulada_vermella')}
D4 = ((1, 0), (-1, 0), (0, 1), (0, -1))


# ------------------------------------------------------------------ mapa
class Map:
    def __init__(s, name, mode, w, h, theme, info, seed, sym=None):
        s.name, s.mode, s.w, s.h, s.t, s.info, s.sym = name, mode, w, h, THEMES[theme], info, sym
        s.rng = random.Random(seed)
        s.g = [[s.t['floor']] * w for _ in range(h)]
        s.o = [[None] * w for _ in range(h)]
        s.keep = [[False] * w for _ in range(h)]   # no s'hi posa decoració
        s.lock = [[False] * w for _ in range(h)]   # no s'hi posa res (portes, ponts, marques)
        s.spawns, s.red_spawns, s.chests, s.items, s.merchants, s.nexus, s.flags = [], [], [], [], [], [], []
        s.notes = []
        s._unreach = None

    # --- primitives
    def inb(s, x, y): return 0 <= x < s.w and 0 <= y < s.h
    def cells(s, x0, y0, x1, y1):
        for y in range(max(0, y0), min(s.h - 1, y1) + 1):
            for x in range(max(0, x0), min(s.w - 1, x1) + 1):
                yield x, y
    def ground(s, x, y, b):
        if s.inb(x, y): s.g[y][x] = need(b)
    def obj(s, x, y, b):
        if s.inb(x, y): s.o[y][x] = need(b) if b else None
    def floor(s, x0, y0, x1, y1, b):
        for x, y in s.cells(x0, y0, x1, y1): s.g[y][x] = need(b)
    def fill(s, x0, y0, x1, y1, b):
        for x, y in s.cells(x0, y0, x1, y1): s.o[y][x] = need(b)
    def frame(s, x0, y0, x1, y1, b):
        for x, y in s.cells(x0, y0, x1, y1):
            if x in (x0, x1) or y in (y0, y1): s.o[y][x] = need(b)
    def clear(s, x0, y0, x1, y1, lock=False):
        for x, y in s.cells(x0, y0, x1, y1):
            s.o[y][x] = None; s.keep[y][x] = True
            if lock: s.lock[y][x] = True
    def ellipse(s, cx, cy, rx, ry, wob=0.0):
        out = []
        for x, y in s.cells(int(cx - rx - 2), int(cy - ry - 2), int(cx + rx + 2), int(cy + ry + 2)):
            if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1 + ((s.rng.random() - .5) * wob if wob else 0):
                out.append((x, y))
        return out
    def border_frame(s, b=None):
        b = b or s.t['border']
        for x, y in s.cells(0, 0, s.w - 1, s.h - 1):
            if x in (0, s.w - 1) or y in (0, s.h - 1):
                if is_water(s.g[y][x]): s.g[y][x] = s.t['floor']
                s.o[y][x] = need(b); s.keep[y][x] = True; s.lock[y][x] = True
    def house(s, x0, y0, x1, y1, wall, flr, doors, inside=()):
        s.floor(x0, y0, x1, y1, flr)
        for x, y in s.cells(x0, y0, x1, y1):
            s.o[y][x] = None; s.keep[y][x] = True
        s.frame(x0, y0, x1, y1, wall)
        for dx, dy in doors:
            s.o[dy][dx] = None; s.lock[dy][dx] = True
            for ox, oy in D4:
                X, Y = dx + ox, dy + oy
                if s.inb(X, Y):
                    if not (x0 <= X <= x1 and y0 <= Y <= y1) and not is_water(s.g[Y][X]):
                        s.o[Y][X] = None; s.keep[Y][X] = True; s.lock[Y][X] = True
                    elif x0 < X < x1 and y0 < Y < y1:
                        s.lock[Y][X] = True
        for ix, iy, b in inside:
            s.obj(ix, iy, b)
    def path(s, pts, width, b):
        for (ax, ay), (bx, by) in zip(pts, pts[1:]):
            n = max(abs(bx - ax), abs(by - ay), 1)
            for k in range(n + 1):
                x, y = round(ax + (bx - ax) * k / n), round(ay + (by - ay) * k / n)
                for px, py in s.cells(x, y, x + width - 1, y + width - 1):
                    s.g[py][px] = need(b); s.o[py][px] = None; s.keep[py][px] = True

    # --- marques
    def _mark(s, x, y):
        if not s.inb(x, y): raise SystemExit(f'{s.name}: marca fora del mapa {x},{y}')
        s.o[y][x] = None; s.keep[y][x] = True; s.lock[y][x] = True
    def chest(s, x, y, r): s._mark(x, y); s.chests.append((x, y, r))
    def item(s, x, y, k): s._mark(x, y); s.items.append((x, y, k))
    def spawn(s, x, y, clear=True):
        if clear:
            s.clear(x - 1, y - 1, x + 1, y + 1)
            for ox, oy in D4: s.lock[y + oy][x + ox] = True
        s._mark(x, y); s.spawns.append((x, y))

    # --- textura del terra (taques i motes), com mapkit.texture()
    def texture(s, area=None, keep_ok=False):
        t = s.t
        x0, y0, x1, y1 = area or (0, 0, s.w - 1, s.h - 1)
        if t['patch']:
            for _ in range(int((x1 - x0 + 1) * (y1 - y0 + 1) / 55)):
                cx, cy = x0 + s.rng.random() * (x1 - x0), y0 + s.rng.random() * (y1 - y0)
                pid = s.rng.choice(t['patch'])
                for x, y in s.ellipse(cx, cy, 1 + s.rng.random() * 2.2, .8 + s.rng.random() * 1.6, .7):
                    if x0 <= x <= x1 and y0 <= y <= y1 and s.g[y][x] == t['floor']: s.g[y][x] = pid
        for x, y in s.cells(x0, y0, x1, y1):
            if s.g[y][x] == t['floor'] and t['speck'] and s.rng.random() < (.012 if 'Neu_pisada' in t['speck'][0] else .05): s.g[y][x] = s.rng.choice(t['speck'])

    # --- simetria (copia la meitat esquerra a la dreta)
    def mirror(s, x, y): return (s.w - 1 - x, y)
    def symmetrize(s):
        for y in range(s.h):
            for x in range((s.w + 1) // 2):
                X, _ = s.mirror(x, y)
                s.g[y][X] = RED_SWAP.get(s.g[y][x], s.g[y][x])
                s.o[y][X] = RED_SWAP.get(s.o[y][x], s.o[y][x]) if s.o[y][x] else None
                s.keep[y][X] = s.keep[y][x]; s.lock[y][X] = s.lock[y][x]
        s.red_spawns = [s.mirror(*p) for p in s.spawns]
        s.nexus = s.nexus[:1] + [s.mirror(*s.nexus[0])] if s.nexus else []
        s.flags = s.flags[:1] + [s.mirror(*s.flags[0])] if s.flags else []
        its = []
        for x, y, k in s.items:
            its.append((x, y, k))
            X, Y = s.mirror(x, y)
            if (X, Y) != (x, y): its.append((X, Y, k))
        s.items = its
        ch = []
        for x, y, r in s.chests:
            ch.append((x, y, r)); X, Y = s.mirror(x, y)
            if (X, Y) != (x, y): ch.append((X, Y, r))
        s.chests = ch

    # --- caminar i BFS
    def shop_cells(s):
        return {c for x, y in s.merchants for c in ((x, y), (x, y + 1))}
    def walk(s, x, y, shops=None, blocked=None):
        if not s.inb(x, y): return False
        if is_water(s.g[y][x]) or is_solid(s.o[y][x]): return False
        if shops and (x, y) in shops: return False
        if blocked and (x, y) in blocked: return False
        return True
    def bfs(s, starts, blocked=None):
        shops = s.shop_cells()
        dist = {}
        q = deque()
        for p in starts:
            if p not in dist: dist[p] = 0; q.append(p)
        while q:
            x, y = q.popleft(); d = dist[(x, y)] + 1
            for ox, oy in D4:
                X, Y = x + ox, y + oy
                if (X, Y) not in dist and s.walk(X, Y, shops, blocked):
                    dist[(X, Y)] = d; q.append((X, Y))
        return dist
    def unreachable(s):
        reach = s.bfs([s.spawns[0]])
        shops = s.shop_cells()
        total = sum(1 for y in range(s.h) for x in range(s.w) if s.walk(x, y, shops))
        return total - len(reach)
    def guarded(s, placements, merchant=None):
        """Posa objectes sòlids (o un mercader) i ho desfà si algun lloc caminable queda aïllat."""
        if s._unreach is None: s._unreach = s.unreachable()
        old = [(x, y, s.o[y][x]) for x, y, _ in placements]
        for x, y, b in placements: s.o[y][x] = b
        if merchant: s.merchants.extend(merchant)
        u = s.unreachable()
        if u > s._unreach:
            for x, y, b in old: s.o[y][x] = b
            if merchant: del s.merchants[-len(merchant):]
            return False
        s._unreach = u
        return True
    def free(s, x, y, keep_ok=False):
        return (s.inb(x, y) and not s.lock[y][x] and (keep_ok or not s.keep[y][x]) and s.o[y][x] is None
                and not is_water(s.g[y][x]))
    def marks(s):
        return ([(x, y) for x, y in s.spawns + s.red_spawns + s.nexus + s.flags + s.merchants]
                + [(c[0], c[1]) for c in s.chests] + [(i[0], i[1]) for i in s.items])

    # --- decoració
    def bushes(s, count, area, ok=None):
        x0, y0, x1, y1 = area; made = 0
        for _ in range(count * 30):
            if made >= count: break
            cx, cy = s.rng.randint(x0, x1), s.rng.randint(y0, y1)
            if not s.free(cx, cy) or (ok and not ok(cx, cy)): continue
            for x, y in s.ellipse(cx, cy, 1 + s.rng.random() * 1.4, .8 + s.rng.random() * 1.1, .5):
                if s.free(x, y) and (not ok or ok(x, y)): s.o[y][x] = s.t['bush'][(x + y) % len(s.t['bush'])]
            made += 1
    def props(s, count, area, ids=None, ok=None, group=1, pair=False):
        ids = ids or s.t['props']; x0, y0, x1, y1 = area; made = 0
        for _ in range(count * 40):
            if made >= count: break
            cx, cy = s.rng.randint(x0, x1), s.rng.randint(y0, y1)
            cl = [(cx, cy)]
            for _ in range(group - 1):
                bx, by = s.rng.choice(cl); ox, oy = s.rng.choice(D4); cl.append((bx + ox, by + oy))
            cl = list(dict.fromkeys(cl))
            if pair: cl = list(dict.fromkeys(cl + [s.mirror(x, y) for x, y in cl]))
            if not all(s.free(x, y) and (not ok or ok(x, y)) for x, y in cl): continue
            b = s.rng.choice(ids)
            pl = [(x, y, b if not pair else RED_SWAP.get(b, b)) for x, y in cl]
            if s.guarded(pl): made += 1
        return made

    # --- línies de visió al quadrat central
    def los_runs(s, x0, y0, x1, y1, limit=9):
        lines = []
        for y in range(y0, y1 + 1): lines.append([(x, y) for x in range(x0, x1 + 1)])
        for x in range(x0, x1 + 1): lines.append([(x, y) for y in range(y0, y1 + 1)])
        n = x1 - x0
        for k in range(-n, n + 1):
            lines.append([(x0 + i, y0 + i + k) for i in range(n + 1) if y0 <= y0 + i + k <= y1])
            lines.append([(x0 + i, y1 - i - k) for i in range(n + 1) if y0 <= y1 - i - k <= y1])
        bad = []
        for line in lines:
            run = []
            for x, y in line:
                if is_solid(s.o[y][x]):
                    if len(run) > limit: bad.append(run)
                    run = []
                else:
                    run.append((x, y))
            if len(run) > limit: bad.append(run)
        return bad
    def fix_los(s, x0, y0, x1, y1, limit=9, ids=None):
        ids = ids or s.t['props']; skip = set(); placed = 0
        for _ in range(600):
            bad = [r for r in s.los_runs(x0, y0, x1, y1, limit) if tuple(r) not in skip]
            if not bad: break
            run = max(bad, key=len)
            mid = (len(run) - 1) / 2
            order = sorted(range(len(run)), key=lambda i: abs(i - mid))
            ok = False
            for i in order:
                if i in (0, len(run) - 1): continue
                x, y = run[i]
                if not s.free(x, y, keep_ok=True): continue
                if any(abs(px - x) + abs(py - y) <= 1 for px, py in s.marks()): continue
                if s.guarded([(x, y, s.rng.choice(ids))]): ok = True; placed += 1; break
            if not ok: skip.add(tuple(run))
        return placed

    # --- botigues (mercaders + màquines expenedores), com mapkit.addShops()
    def shops(s, merchants, machines, spread_m, spread_v, area=None, near=0, far=999):
        team = s.sym == 'mirror'
        def solid(x, y): return not s.inb(x, y) or is_solid(s.o[y][x]) or is_water(s.g[y][x])
        def ok_cell(x, y):
            return (s.inb(x, y) and not s.lock[y][x] and s.o[y][x] is None and not is_water(s.g[y][x])
                    and s.g[y][x] not in (s.t['base'], T('Catifa_vermella')))
        def far_from(x, y, lst, d): return all(abs(px - x) + abs(py - y) >= d for px, py in lst)
        for kind, count, spread in (('merchant', merchants, spread_m), ('vending', machines, spread_v)):
            dist = s.bfs(s.spawns)
            opts = []
            x0, y0, x1, y1 = area or (2, 2, (s.w // 2 - 3) if team else s.w - 3, s.h - 4)
            for x, y in s.cells(x0, y0, x1, y1):
                d = dist.get((x, y))
                if d is None or not ok_cell(x, y) or (team and not near <= d <= far): continue
                if kind == 'merchant' and not ok_cell(x, y + 1): continue
                if team:
                    X, Y = s.mirror(x, y)
                    if not ok_cell(X, Y) or (kind == 'merchant' and not ok_cell(X, Y + 1)): continue
                if not far_from(x, y, s.marks(), 3): continue
                if not far_from(x, y, [(c[0], c[1]) for c in s.chests if c[2] == 'Llegendari'], 7): continue
                backed = (6 if solid(x, y - 1) else 0) + (2 if solid(x - 1, y) else 0) + (2 if solid(x + 1, y) else 0)
                if not backed: continue
                opts.append((backed + s.rng.random() * (3 if team else 8) - (abs(d - (near + far) / 2) * .4 if team else 0), x, y))
            opts.sort(reverse=True)
            chosen = []
            for _, x, y in opts:
                if len(chosen) >= count: break
                if not far_from(x, y, chosen, spread) or not far_from(x, y, s.marks(), 3): continue
                spots = [(x, y)] + ([s.mirror(x, y)] if team else [])
                if kind == 'merchant':
                    if not s.guarded([], merchant=spots): continue
                    for px, py in spots: s.lock[py][px] = s.lock[py + 1][px] = True
                else:
                    if not s.guarded([(px, py, OB('Maquina_vending')) for px, py in spots]): continue
                    for px, py in spots: s.lock[py][px] = True
                chosen.append((x, y))
            if len(chosen) < count:
                s.notes.append(f'només {len(chosen)} llocs per a {kind}')


# ------------------------------------------------------------------ mapa dibuixat a mà (mig mapa + mirall)
# # paret del tema  % paret 2  o objecte  " matoll  ~ aigua  = pont  . terra  , camí  : interior  b base
# S eixida  + cura  v velocitat  d mal  e escut  N nexe  F bandera  E/R cofre èpic/rar  f flor
def drawn(name, mode, theme, w, art, seed, info):
    rows = art
    half, h = len(rows[0]), len(rows)
    for i, r in enumerate(rows):
        if len(r) != half: raise SystemExit(f'{name}: la fila {i} fa {len(r)} i n\'esperava {half}: {r}')
    if half != (w + 1) // 2: raise SystemExit(f'{name}: mig mapa de {half} per a amplària {w}')
    m = Map(name, mode, w, h, theme, info, seed, sym='mirror')
    t = m.t
    floors = {'.': t['floor'], ',': t['path'], ':': t['indoor'], 'b': t['base'], '=': t['bridge'], '~': t['water']}
    def under(x, y):
        cnt = {}
        for ox, oy in D4:
            yy, xx = y + oy, x + ox
            if 0 <= yy < h and 0 <= xx < half:
                c = rows[yy][xx]
                if c in floors and c != '~': cnt[c] = cnt.get(c, 0) + 1
        return floors[max(cnt, key=cnt.get)] if cnt else t['floor']
    later = []
    for y in range(h):
        for x in range(half):
            c = rows[y][x]
            if c in floors:
                m.g[y][x] = floors[c]
                if c != '.': m.keep[y][x] = True
                if c in '=~': m.lock[y][x] = True
                continue
            m.g[y][x] = under(x, y)
            if c == '#': m.o[y][x] = t['wall'] if (0 < x and 0 < y < h - 1) else t['border']
            elif c == '%': m.o[y][x] = m.rng.choice(t['wall2'])
            elif c == '"': m.o[y][x] = t['bush'][(x + y) % len(t['bush'])]
            elif c == 'o': m.o[y][x] = m.rng.choice(t['props'])
            elif c == 'f': m.o[y][x] = m.rng.choice(t['decor'])
            else: later.append((x, y, c))
    m.texture((0, 0, half - 1, h - 1))
    for x, y, c in later:
        if c == 'S': m.spawn(x, y, clear=False)
        elif c in '+vde': m.item(x, y, '+vde'.index(c))
        elif c == 'N': m._mark(x, y); m.nexus = [(x, y)]
        elif c == 'F': m._mark(x, y); m.flags = [(x, y)]
        elif c == 'E': m.chest(x, y, 'Epic')
        elif c == 'R': m.chest(x, y, 'Rar')
        else: raise SystemExit(f'{name}: símbol desconegut «{c}» a {x},{y}')
    m.symmetrize()
    return m


# ================================================================== BATTLE ROYALE
def ring(cx, cy, r0, r1, m):
    return [(x, y) for x, y in m.cells(int(cx - r1 - 1), int(cy - r1 - 1), int(cx + r1 + 1), int(cy + r1 + 1))
            if r0 <= math.hypot(x - cx, y - cy) < r1]
def angle(x, y, cx, cy): return math.degrees(math.atan2(y - cy, x - cx)) % 360
def angdiff(a, b): return abs((a - b + 180) % 360 - 180)
def put_chests(m, spec):
    R = {'C': 'Comu', 'R': 'Rar', 'E': 'Epic', 'L': 'Llegendari'}
    for tok in spec.split():
        x, y, r = tok.split(','); m.chest(int(x), int(y), R[r])
def put_items(m, spec):
    for tok in spec.split():
        x, y, k = tok.split(','); m.item(int(x), int(y), int(k))
def put_spawns(m, spec):
    for tok in spec.split():
        x, y = tok.split(','); m.spawn(int(x), int(y))
def thick_line(m, pts, half_w, wob_rng=None):
    out = set()
    for (ax, ay), (bx, by) in zip(pts, pts[1:]):
        n = int(max(abs(bx - ax), abs(by - ay)) * 3) + 1
        for k in range(n + 1):
            px, py = ax + (bx - ax) * k / n, ay + (by - ay) * k / n
            for x, y in m.cells(int(px - half_w - 1), int(py - half_w - 1), int(px + half_w + 1), int(py + half_w + 1)):
                if math.hypot(x - px, y - py) <= half_w: out.add((x, y))
    return out


def volca_brases():
    m = Map('Volcà de Brases', 'BattleRoyale', 54, 54, 'volca',
            'Un cràter al mig i dos rius de lava que parteixen el mapa. Creua pels guals o pel cràter.', 172)
    t = m.t
    m.border_frame()
    m.texture((1, 1, 52, 52))
    cx, cy = 27, 26
    # rius de lava (NE i SO), del cràter a la vora
    ne = thick_line(m, [(33, 23), (40, 21), (46, 19), (52, 18)], 1.35)
    so = thick_line(m, [(21, 30), (14, 34), (7, 36), (1, 38)], 1.35)
    for x, y in ne | so:
        if math.hypot(x - cx, y - cy) >= 6.3 and 0 < x < 53 and 0 < y < 53:
            m.ground(x, y, t['water']); m.o[y][x] = None; m.lock[y][x] = True
    # 3 guals per riu
    fords = set()
    for px, py in ((38, 22), (45, 19), (50, 18), (17, 32), (10, 35), (4, 37)):
        for x, y in m.cells(px - 2, py - 2, px + 2, py + 2):
            if is_water(m.g[y][x]) and math.hypot(x - px, y - py) <= 1.6:
                m.ground(x, y, T('Grava')); m.lock[y][x] = True; fords.add((x, y))
    # per a la comprovació: sense guals ni cràter, els dos costats han de quedar separats
    m.partition = (fords | {(x, y) for x, y in m.cells(cx - 8, cy - 8, cx + 8, cy + 8) if math.hypot(x - cx, y - cy) < 7.7},
                   (2, 10), (51, 40))
    # cràter: vora de roca de radi 7 amb 3 obertures, dins grava
    for x, y in m.cells(cx - 8, cy - 8, cx + 8, cy + 8):
        d = math.hypot(x - cx, y - cy)
        if d < 6.3: m.ground(x, y, T('Grava')); m.keep[y][x] = True
        elif d < 7.7:
            a = angle(x, y, cx, cy)
            m.ground(x, y, T('Grava'))
            if min(angdiff(a, g) for g in (30, 200, 270)) <= 12: m.o[y][x] = None; m.lock[y][x] = True
            else: m.o[y][x] = N('Roca_cova_magma') if (x * 7 + y) % 3 else PA('Castell_fosc')
    for x, y in ((25, 23), (29, 23), (24, 27), (30, 26), (27, 29)): m.obj(x, y, N('Roca_cova_marro'))
    # Forja (2 portes)
    m.house(11, 11, 19, 18, PA('Castell_fosc'), T('Formigo'), [(15, 18), (19, 14)],
            [(12, 12, N('Mineral_carbo')), (18, 12, N('Mineral_carbo')), (13, 16, PO('Barril_centre')), (17, 16, TR('Roca_gran'))])
    # Cova: butxaca darrere de roques, entrada tapada per un matoll
    for x, y in m.cells(34, 11, 42, 19):
        if is_water(m.g[y][x]): continue   # la lava ja tanca
        if x in (34, 42) or y in (11, 19) or x in (35, 41) and y in (12, 18):
            m.o[y][x] = N('Roca_cova_marro') if (x + y) % 2 else N('Roca_cova_magma'); m.keep[y][x] = True
        elif 35 <= x <= 41 and 12 <= y <= 18:
            m.ground(x, y, T('Grava')); m.o[y][x] = None; m.keep[y][x] = True
    for x, y in ((36, 13), (40, 17), (40, 13)): m.obj(x, y, N('Roca_cova_magma'))
    m.obj(34, 15, V('Seto_tardor')); m.obj(33, 15, V('Seto_tardor')); m.obj(33, 14, V('Seto_tardor')); m.lock[15][34] = True
    for x, y in ((33, 14), (33, 15)): m.keep[y][x] = True
    # Observatori: plataforma amb una sola escala
    m.house(22, 38, 32, 46, PA('Castell_fosc'), T('Marbre'), [(27, 46)])
    m.ground(27, 46, T('Parquet')); m.ground(27, 47, T('Parquet'))
    for x, y in ((24, 40), (30, 40), (24, 44), (30, 44)): m.obj(x, y, PA('Castell_fosc'))
    put_spawns(m, '2,10 2,30 2,47 14,51 36,51 51,40 51,8 26,2')
    put_chests(m, '25,25,E 29,28,E 45,33,E 8,25,E '
                  '27,26,L '
                  '6,6,R 48,6,R 47,46,R 6,47,R 21,10,R 37,46,R '
                  '12,24,C 19,20,C 35,7,C 46,26,C 40,36,C 17,41,C 9,44,C 26,6,C')
    put_items(m, '28,28,2 25,28,1 9,19,0 44,40,0 33,9,3')
    m.bushes(16, (2, 2, 51, 51))
    # roques grans en grups de 3-4
    m.props(22, (2, 2, 51, 51), ids=[TR('Roca_gran'), N('Roca_cova_magma'), N('Roca_cova_marro')], group=4)
    m.props(10, (2, 2, 51, 51), ids=[N('Mineral_robi'), N('Mineral_carbo')])
    m.fix_los(17, 17, 36, 36)
    m.shops(3, 3, 18, 14)
    return m


def fortalesa_anells():
    m = Map('Fortalesa dels Anells', 'BattleRoyale', 54, 54, 'castells',
            'Tres anells: les ruïnes de fora, els jardins de bardisses i la torre del mig. Cap porta en línia recta.', 173)
    t = m.t
    m.border_frame()
    m.texture((1, 1, 52, 52))
    cx, cy = 26, 26
    hedge = N('Fulles_verd')
    for x, y in m.cells(1, 1, 52, 52):
        d, a = math.hypot(x - cx, y - cy), angle(x, y, cx, cy)
        if 22.4 <= d < 23.8 and int(a // 10) % 3 != 0 and m.rng.random() > .12:   # Ruïnes: mur trencat
            m.o[y][x] = PA('Castell_blocs'); m.keep[y][x] = True
        elif 17.4 <= d < 18.8:                                                        # Jardins: bardissa de fora
            if min(angdiff(a, g) for g in (20, 110, 200, 290)) > 7: m.o[y][x] = hedge
            else: m.o[y][x] = None; m.lock[y][x] = True; m.ground(x, y, T('Vorera'))
            m.keep[y][x] = True
        elif 10.5 <= d < 11.9:                                                        # Jardins: bardissa de dins
            if min(angdiff(a, g) for g in (65, 155, 245, 335)) > 10: m.o[y][x] = hedge
            else: m.o[y][x] = None; m.lock[y][x] = True; m.ground(x, y, T('Vorera'))
            m.keep[y][x] = True
    # Torre (4 portes, 2 èpics)
    m.house(21, 21, 31, 31, PA('Castell_blocs'), T('Marbre'), [(26, 21), (31, 26), (26, 31), (21, 26)])
    for x, y in ((23, 25), (29, 27), (25, 29), (27, 23)): m.obj(x, y, PA('Castell_blocs'))
    # glorietes de les llegendàries
    for lx, ly in ((26, 11), (41, 26), (26, 41), (11, 26)):
        for x, y in m.cells(lx - 2, ly - 2, lx + 2, ly + 2):
            if 1.4 < math.hypot(x - lx, y - ly) < 2.5 and m.o[y][x] is None and (x - lx, y - ly) not in ((0, 2), (0, -2), (2, 0), (-2, 0)):
                m.o[y][x] = t['bush'][(x + y) % 2]
            m.keep[y][x] = True
    put_spawns(m, '2,10 2,42 51,10 51,42 10,2 42,2 10,51 42,51')
    put_chests(m, '23,23,E 29,29,E 10,22,E 42,22,E '
                  '26,11,L 41,26,L 26,41,L 11,26,L '
                  '5,5,R 48,5,R 5,48,R 48,48,R 26,50,R 50,26,R '
                  '8,14,C 44,14,C 8,38,C 44,38,C 16,4,C 36,48,C 3,34,C 49,18,C')
    put_items(m, '26,26,2 19,14,0 33,38,0 12,26,1 40,26,3')
    for x, y in m.cells(1, 1, 52, 52):
        if m.o[y][x] is None and not m.keep[y][x] and m.g[y][x] == t['floor'] and m.rng.random() < .03:
            m.o[y][x] = m.rng.choice(t['decor'])
    m.bushes(20, (2, 2, 51, 51))
    m.props(30, (2, 2, 51, 51), ids=[TR('Roca_gran'), TR('Roca_musgo'), PA('Castell_blocs')], group=2,
            ok=lambda x, y: math.hypot(x - cx, y - cy) > 19)
    m.props(10, (2, 2, 51, 51), ids=[TR('Soca'), PO('Barril_centre')], ok=lambda x, y: math.hypot(x - cx, y - cy) < 17.3)
    m.fix_los(17, 17, 36, 36, ids=[TR('Soca'), TR('Roca_musgo'), PO('Barril_centre')])
    m.shops(3, 3, 18, 14)
    return m


# ================================================================== DUEL 1 contra 1 (33x22, mirall)
def arena_placa():
    art = ["#################",
           "#................",
           "#..%.....oo......",
           "#.........,,,,,,,",
           '#.."".....,......',
           '#.."".....,..%...',
           "#.........,......",
           "#...oo....,...o..",
           "#.........%......",
           "#..%......,..%...",
           "#..S......,..%..d",
           "#..%......,..%...",
           "#.........%......",
           "#...oo....,...o..",
           "#.........,......",
           "#.........,..%...",
           "#...+.....,......",
           "#.........,,,,,,,",
           "#..%.....oo......",
           "#................",
           "#................",
           "#################"]
    return drawn('Arena de la plaça', 'Duel', 'placa', 33, art, 174,
                 'Una plaça amb pilars i bancs. El potenciador de mal és al mig, darrere de dos murets.')


def pont_trencat():
    art = ["#################",
           "#......,,,,,=====",
           "#..o......o.~~~~~",
           "#...........~~~~~",
           '#..""....o..~~~~~',
           '#..""...oo..~~~~~',
           "#.......,,,,=====",
           "#.....o.....~~~~=",
           "#..o.......o~~~~=",
           "#...........~~~..",
           "#..S.....,,,==~.v",
           "#...........~~~..",
           "#..o.......o~~~~=",
           "#.....o.....~~~~=",
           "#...+.......~~~~=",
           "#.......,,,,=====",
           '#..""...oo..~~~~~',
           '#..""....o..~~~~~',
           "#...........~~~~~",
           "#..o......o.~~~~~",
           "#..........o~~~~~",
           "#################"]
    return drawn('El pont trencat', 'Duel', 'pont', 33, art, 175,
                 'Aigua al mig: dos ponts estrets que passen per l\'illot, la passarel·la de dalt i el pont trencat.')


def laberint_gel():
    art = ["#################",
           "#.......%........",
           "#.%%%%..%..%%%%..",
           "#....%.....%.....",
           '#."".%%%%..%..%%%',
           '#.""...........%.',
           "#.%%%%%..%%%%..%.",
           "#.....%..%.......",
           "#..%..%..%..%%%..",
           "#..%.....%..%....",
           "#..%S.......%...d",
           "#..%.....%..%....",
           "#..%..%..%..%%%..",
           "#.....%..%.......",
           "#.%%%%%..%%%%..%.",
           '#.""...........%.',
           '#."".%%%%..%..%%%',
           "#....%.....%.....",
           "#.%%%%..%..%%%%..",
           "#.......%...+....",
           "#................",
           "#################"]
    return drawn('Laberint de gel', 'Duel', 'gel', 33, art, 176,
                 'Parets de glaç en ziga-zaga. Cap camí recte: qui coneix el laberint, guanya.')


# ================================================================== EQUIPS (60x40, mirall)
def far_del_cap():
    m = Map('El far del cap', 'Nexus', 60, 40, 'cap',
            'Una illa llarga amb un nexe a cada punta. El far talla el mig: cal triar entre la costa nord i la sud.', 177, sym='mirror')
    t = m.t
    m.floor(0, 0, 59, 39, t['water'])
    for x, y in m.ellipse(29.5, 19.5, 28.4, 16.6): m.ground(x, y, T('Sorra'))
    for x, y in m.ellipse(29.5, 19.5, 26, 14.6, .08): m.ground(x, y, t['floor'])
    for x, y in m.ellipse(6, 19.5, 5.4, 8.6): m.ground(x, y, T('Sorra'))
    for x, y in m.ellipse(7, 19.5, 4.6, 7.4): m.ground(x, y, t['floor'])
    for cxx, cyy in ((17, 1.5), (17, 37.5)):
        for x, y in m.ellipse(cxx, cyy, 3.3, 7.6): m.ground(x, y, t['water'])
    for x, y in m.cells(0, 0, 59, 39):
        if is_water(m.g[y][x]): m.lock[y][x] = True
    m.texture((1, 1, 29, 38))
    for x, y in m.ellipse(5, 19.5, 3.3, 3.8): m.ground(x, y, t['base']); m.keep[y][x] = True
    # far al mig (bloc sòlid) i esplanada de marbre
    m.floor(25, 14, 29, 25, T('Marbre')); m.fill(28, 16, 29, 23, PA('Totxo_blanc'))
    for x, y in ((26, 15), (26, 24)): m.obj(x, y, TR('Roca_gran'))
    # murets de la caseta del guarda i tanques
    m.fill(20, 15, 20, 17, PA('Castell_blocs')); m.fill(20, 22, 20, 24, PA('Castell_blocs'))
    m.fill(13, 9, 14, 9, TR('Tronc_caigut')); m.fill(13, 30, 14, 30, TR('Tronc_caigut'))
    m.path([(9, 19), (19, 19)], 2, t['path'])
    m._mark(5, 19); m.nexus = [(5, 19)]
    m.clear(4, 18, 6, 21, lock=True)
    for p in ((8, 16), (8, 23), (3, 15), (3, 24)): m.spawn(*p)
    m.chest(22, 7, 'Epic'); m.chest(21, 32, 'Rar')
    m.item(11, 11, 0); m.item(11, 28, 0); m.item(24, 12, 1); m.item(24, 27, 2)
    m.border_frame()
    m.symmetrize()
    m.bushes(9, (2, 2, 28, 37))
    # matolls mirallats
    for y in range(m.h):
        for x in range(m.w // 2):
            X, _ = m.mirror(x, y)
            if is_bush(m.o[y][x]) and m.o[y][X] is None and m.free(X, y): m.o[y][X] = m.o[y][x]
            elif is_bush(m.o[y][X]) and m.o[y][x] is None: m.o[y][X] = None
    m.props(10, (2, 2, 27, 37), pair=True, group=2)
    m.shops(1, 1, 8, 6, near=5, far=16)
    return m


def mercat_hivern():
    m = Map("El mercat d'hivern", 'Flag', 60, 40, 'hivern',
            'Una plaça nevada plena de parades. Pel mig hi ha la font gelada; per dalt i per baix, carrers estrets.', 178, sym='mirror')
    t = m.t
    m.texture((1, 1, 29, 38))
    m.floor(1, 14, 7, 25, t['base']); m.clear(1, 14, 7, 25)
    m.fill(9, 11, 9, 15, PA('Totxo_vermell')); m.fill(9, 24, 9, 28, PA('Totxo_vermell'))
    m.house(11, 1, 18, 7, PA('Totxo_vermell'), T('Parquet'), [(15, 7), (11, 4)], [(13, 2, PO('Barril_centre'))])
    m.house(11, 32, 18, 38, PA('Totxo_vermell'), T('Parquet'), [(15, 32), (11, 35)], [(13, 37, PO('Barril_centre'))])
    m.fill(22, 2, 26, 4, PA('Teulada_vermella')); m.fill(22, 35, 26, 37, PA('Teulada_vermella'))
    m.path([(8, 9), (29, 9)], 2, t['path']); m.path([(8, 29), (29, 29)], 2, t['path']); m.path([(8, 19), (29, 19)], 2, t['path'])
    m.floor(20, 12, 29, 27, t['path'])
    # parades del mercat i la font gelada al mig
    for x, y, roof in ((21, 13, 'Teulada_blava'), (21, 26, 'Teulada_blava'), (25, 16, 'Teulada_vermella'), (25, 23, 'Teulada_vermella')):
        m.obj(x, y, PA(roof)); m.obj(x + 1, y, PA(roof)); m.obj(x + 2, y, PO('Caixa_fusta_centre'))
    m.fill(29, 18, 29, 21, N('Gel_glacera'))
    m.fill(16, 17, 16, 18, PO('Caixa_fusta_centre')); m.fill(16, 21, 16, 22, PO('Barril_centre'))
    m._mark(3, 19); m.flags = [(3, 19)]
    for p in ((5, 16), (5, 23), (2, 16), (2, 23)): m.spawn(*p, clear=False)
    m.chest(16, 3, 'Epic'); m.chest(16, 36, 'Rar')
    m.item(8, 8, 0); m.item(8, 31, 0); m.item(20, 18, 1); m.item(28, 10, 3)
    m.border_frame()
    m.symmetrize()
    m.bushes(8, (2, 2, 28, 37))
    for y in range(m.h):
        for x in range(m.w // 2):
            X, _ = m.mirror(x, y)
            if is_bush(m.o[y][x]) and m.o[y][X] is None and m.free(X, y): m.o[y][X] = m.o[y][x]
            elif is_bush(m.o[y][X]) and m.o[y][x] is None: m.o[y][X] = None
    m.props(8, (2, 2, 27, 37), pair=True)
    m.shops(1, 1, 8, 6, near=5, far=16)
    return m


# ================================================================== validació
def game_xy(m, x, y): return x, m.h - 1 - y

def routes(m, a, b):
    n, blocked = 0, set()
    for _ in range(5):
        dist = m.bfs([a], blocked)
        if b not in dist: break
        # refà el camí
        path, cur = [b], b
        while cur != a:
            x, y = cur
            cur = next((x + ox, y + oy) for ox, oy in D4 if dist.get((x + ox, y + oy), -9) == dist[cur] - 1)
            path.append(cur)
        n += 1
        for x, y in path:
            if m.w * .3 < x < m.w * .7:
                for dx in (-1, 0, 1):
                    for dy in (-1, 0, 1): blocked.add((x + dx, y + dy))
    return n

def validate(m):
    E, R = [], []
    # blocs i terra
    for y in range(m.h):
        for x in range(m.w):
            g, o = m.g[y][x], m.o[y][x]
            if g not in INDEX or (o and o not in INDEX): E.append(f'bloc fora de la llista a {x},{y}')
            if not PROPS[g]['passable']: E.append(f'terra sòlid {g} a {x},{y}')
            if o and is_water(g): E.append(f'objecte damunt de l\'aigua a {x},{y}')
    # vora tancada
    open_edge = [(x, y) for x, y in m.cells(0, 0, m.w - 1, m.h - 1)
                 if (x in (0, m.w - 1) or y in (0, m.h - 1)) and not is_solid(m.o[y][x])]
    if open_edge: E.append(f'vora oberta a {len(open_edge)} caselles (p. ex. {open_edge[0]})')
    # marques
    shops = m.shop_cells()
    pts = m.spawns + m.red_spawns + m.nexus + m.flags + [(c[0], c[1]) for c in m.chests] + [(i[0], i[1]) for i in m.items]
    seen = set()
    for p in pts + m.merchants:
        if p in seen: E.append(f'dues marques a {p}')
        seen.add(p)
    for x, y in pts:
        if not m.inb(x, y) or m.o[y][x] is not None or is_water(m.g[y][x]) or (x, y) in shops:
            E.append(f'marca damunt d\'obstacle/aigua a {x},{y} ({m.o[y][x] if m.inb(x, y) else "fora"})')
    for x, y in m.merchants:
        for X, Y in ((x, y), (x, y + 1)):
            if not m.inb(X, Y) or m.o[Y][X] is not None or is_water(m.g[Y][X]) or (X, Y) in seen - {(x, y)}:
                E.append(f'mercader mal posat a {x},{y}')
    # accessibilitat a peu des de cada eixida
    starts = m.spawns + m.red_spawns
    reach0 = m.bfs([starts[0]])
    for s in starts:
        if s not in reach0: E.append(f'eixida {s} no comunicada amb la primera')
    for p in pts:
        if p not in reach0: E.append(f'inaccessible {p}')
    for x, y in m.merchants:
        if not any((X + ox, Y + oy) in reach0 for X, Y in ((x, y), (x, y + 1)) for ox, oy in D4):
            E.append(f'mercader inaccessible {x},{y}')
    pockets = m.unreachable()
    R.append(f'accessibilitat: {len(starts)} eixides, {len(m.chests)} cofres, {len(m.items)} objectes i {len(m.merchants)} mercaders accessibles a peu'
             + ('' if not E else ' (AMB ERRORS)') + f'; caselles caminables aïllades: {pockets}')
    cnt = {r: sum(1 for c in m.chests if c[2] == r) for r in ('Comu', 'Rar', 'Epic', 'Llegendari')}
    vend = sum(1 for row in m.o for b in row if b == 'Objectes/Maquina_vending')
    bushes = sum(1 for row in m.o for b in row if is_bush(b))
    R.append(f'cofres: {cnt["Comu"]} Comu, {cnt["Rar"]} Rar, {cnt["Epic"]} Epic, {cnt["Llegendari"]} Llegendari · objectes: '
             + ', '.join(f'{["cura","velocitat","mal","escut"][k]}×{sum(1 for i in m.items if i[2]==k)}' for k in range(4) if any(i[2]==k for i in m.items))
             + f' · mercaders {len(m.merchants)} · màquines {vend} · matolls {bushes}')
    if m.mode == 'BattleRoyale':
        nl = cnt['Llegendari']
        want = {'Comu': 8, 'Rar': 6, 'Epic': 4, 'Llegendari': nl}
        if cnt != want or nl not in (1, 4): E.append(f'cofres {cnt}: 8 Comu, 6 Rar, 4 Epic i 1 (al mig) o 4 (simètriques) Llegendari')
        if len(m.spawns) != 8 or m.red_spawns: E.append('han de ser 8 eixides blaves i cap roja')
        if not 4 <= len(m.items) <= 6: E.append(f'{len(m.items)} objectes (4-6)')
        if len(m.merchants) != 3: E.append(f'{len(m.merchants)} mercaders (3)')
        if vend < 3: E.append(f'{vend} màquines expenedores (3)')
        for x, y in m.spawns:
            if min(x, y, m.w - 1 - x, m.h - 1 - y) > 3: E.append(f'eixida {x},{y} massa lluny de la vora')
        # v1.7.1 (Ferran): llegendàries justes per a tots: UNA al mig o QUATRE simètriques (gir de 90° al voltant del centre)
        gc = ((m.w - 1) / 2, (m.h - 1) / 2)
        L = [(c[0], c[1]) for c in m.chests if c[2] == 'Llegendari']
        if nl == 1:
            if math.dist(L[0], gc) > 1.6: E.append(f'la llegendària {L[0]} no és al mig {gc}')
        elif nl == 4:
            rot = lambda p: (gc[0] - (p[1] - gc[1]), gc[1] + (p[0] - gc[0]))
            for p in L:
                if min(math.dist(rot(p), q) for q in L) > 1.6: E.append(f'llegendària {p} sense parella simètrica (gir de 90°)')
            radii = [math.dist(p, gc) for p in L]
            if max(radii) - min(radii) > 1.6: E.append(f'llegendàries a radis diferents {radii}')
        R.append('llegendàries (coord. del script): ' + ', '.join(str(p) for p in L) + (' · al mig' if nl == 1 else ' · 4 simètriques (gir de 90°)'))
        if hasattr(m, 'partition'):
            blocked, a, b = m.partition
            split = b not in m.bfs([a], blocked)
            if not split: E.append('els rius no parteixen el mapa (es pot passar sense guals ni cràter)')
            else: R.append(f'rius: sense els {len([1 for _ in blocked])} caselles de guals+cràter el mapa queda partit en dos (OK)')
        bad = m.los_runs(17, 17, 36, 36, 9)
        if bad: E.append(f'{len(bad)} línies de visió >9 al quadrat central (la més llarga {max(map(len, bad))}, p. ex. {bad[0][0]}→{bad[0][-1]})')
        else: R.append('línia de visió: cap tram >9 caselles (files, columnes i diagonals) al quadrat central 20x20')
    else:
        # simetria
        asym = 0
        for y in range(m.h):
            for x in range(m.w):
                X, Y = m.mirror(x, y)
                a, b = m.g[y][x], m.g[Y][X]
                if RED_SWAP.get(a, a) != RED_SWAP.get(b, b) and a != RED_SWAP.get(b, b) and b != RED_SWAP.get(a, a): asym += 1
                a, b = m.o[y][x], m.o[Y][X]
                if (a is None) != (b is None) or (a and RED_SWAP.get(a, a) != RED_SWAP.get(b, b) and a != RED_SWAP.get(b, b) and b != RED_SWAP.get(a, a)): asym += 1
        if asym: E.append(f'{asym} caselles no simètriques')
        ms = lambda lst: sorted(lst) == sorted(m.mirror(*p[:2]) + tuple(p[2:]) for p in lst)
        if not ms(m.items) or not ms(m.chests) or not ms(m.merchants): E.append('marques no simètriques')
        inner_solid = sum(1 for y in range(1, m.h - 1) for x in range(1, m.w - 1) if is_solid(m.o[y][x]))
        if m.mode == 'Duel':
            if len(m.spawns) != 1 or len(m.red_spawns) != 1 or not m.spawns[0][0] < m.w / 2 < m.red_spawns[0][0]:
                E.append('duel: 1 eixida blava a l\'esquerra i 1 roja a la dreta')
            if m.nexus or m.flags or m.chests or m.merchants or vend: E.append('duel: sense nexes, banderes, cofres ni botigues')
            heals = [i for i in m.items if i[2] == 0]; pw = [i for i in m.items if i[2] in (1, 2)]
            if len(heals) != 2 or len(pw) != 1 or len(m.items) != 3: E.append(f'duel: objectes {m.items}')
            elif pw[0][0] != m.w // 2 or abs(pw[0][1] - (m.h - 1) / 2) > 1: E.append(f'duel: potenciador fora del centre {pw[0]}')
            n = routes(m, m.spawns[0], m.red_spawns[0])
            if n < 2: E.append(f'duel: {n} ruta entre eixides')
            R.append(f'duel: {n} rutes diferents entre eixides · {inner_solid} caselles de cobertura sòlida · simetria mirall OK' if not asym else '')
        else:
            goal = m.nexus or m.flags
            if len(goal) != 2: E.append('falta l\'objectiu blau/roig')
            if len(m.spawns) != 4 or len(m.red_spawns) != 4: E.append('4 eixides per equip')
            if len(m.chests) != 4: E.append(f'{len(m.chests)} cofres (4)')
            if sum(1 for i in m.items if i[2] == 0) < 2: E.append('falten cures')
            if not bushes: E.append('sense matolls')
            if len(m.merchants) != 2 or vend != 2: E.append(f'{len(m.merchants)} mercaders i {vend} màquines (2 i 2)')
            n = routes(m, goal[0], goal[1]) if len(goal) == 2 else 0
            if n < 2: E.append(f'{n} ruta cap a la base rival')
            R.append(f'equips: {n} rutes diferents fins a l\'objectiu rival · simetria mirall ' + ('OK' if not asym else 'MAL'))
    if m.notes: R.append('notes: ' + '; '.join(m.notes))
    return E, [r for r in R if r]


# ================================================================== eixides
CAT_GROUND = {
    'Terres/Vorera': (196, 188, 170), 'Terres/Formigo': (165, 165, 160), 'Terres/Formigo_fosc': (105, 100, 96),
    'Terres/Grava': (150, 138, 124), 'Terres/Parquet': (170, 120, 72), 'Terres/Sorra': (232, 212, 152),
    'Terres/Marbre': (222, 222, 228), 'Terres/Neu_1': (236, 241, 246), 'Terres/Neu_2': (222, 230, 240),
    'Terres/Neu_pisada': (200, 208, 218), 'Terres/Rajola_blava': (95, 135, 225), 'Terres/Catifa_vermella': (205, 75, 75),
    'Terres/Terra': (150, 110, 72),
}
def color_ground(b):
    if is_water(b): return (40, 70, 150) if 'nit' in b else (45, 105, 205)
    if b.startswith('Natura/Gespa'): return (112, 170, 84)
    return CAT_GROUND.get(b, (200, 185, 150))
def color_obj(b):
    if is_bush(b): return (30, 92, 44)
    if b.startswith('Vegetacio/Flor'): return None
    if b == 'Natura/Fulles_verd': return (52, 128, 58)
    if b == 'Natura/Gel_glacera': return (150, 212, 238)
    if b in ('Natura/Roca_cova_magma',): return (160, 62, 40)
    if b == 'Objectes/Maquina_vending': return (240, 70, 170)
    if b.startswith('Parets/'): return (112, 112, 124)
    if b.startswith('Natura/Roca') or b.startswith('Troncs/Roca') or b.startswith('Natura/Mineral'): return (88, 84, 82)
    if b == 'Port/Contenidor_verd_mig': return (64, 132, 74)
    if b.startswith('Port/') or b.startswith('Troncs/'): return (128, 88, 50)
    return (128, 96, 70)
MARK = {'spawn': (255, 255, 255), 'Comu': (205, 205, 205), 'Rar': (60, 120, 255), 'Epic': (175, 80, 255), 'Llegendari': (255, 190, 30),
        0: (60, 230, 90), 1: (70, 220, 250), 2: (255, 125, 50), 3: (255, 235, 80), 'merchant': (255, 120, 210),
        'blau': (60, 110, 255), 'roig': (235, 50, 50)}

def write_png(path, w, h, px):
    raw = b''.join(b'\x00' + bytes(px[y * w * 3:(y + 1) * w * 3]) for y in range(h))
    def chunk(tag, data): return struct.pack('>I', len(data)) + tag + data + struct.pack('>I', zlib.crc32(tag + data) & 0xffffffff)
    with open(path, 'wb') as f:
        f.write(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 2, 0, 0, 0))
                + chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b''))

def render(m, path, S=8):
    W, H = m.w * S, m.h * S
    px = bytearray(W * H * 3)
    marks = {}
    for p in m.spawns + m.red_spawns: marks[p] = ('spawn', 1)
    for x, y, r in m.chests: marks[(x, y)] = (r, 0)
    for x, y, k in m.items: marks[(x, y)] = (k, 2)
    for p in m.merchants: marks[p] = ('merchant', 1)
    for i, p in enumerate(m.nexus + m.flags): marks[p] = (['blau', 'roig'][i % 2], 1)
    for y in range(m.h):
        for x in range(m.w):
            base = color_ground(m.g[y][x])
            oc = color_obj(m.o[y][x]) if m.o[y][x] else None
            flower = m.o[y][x] and m.o[y][x].startswith('Vegetacio/Flor')
            mk = marks.get((x, y))
            for j in range(S):
                for i in range(S):
                    c = base
                    if oc: c = oc if not (i in (0, S - 1) or j in (0, S - 1)) or not is_bush(m.o[y][x]) else (20, 60, 30)
                    if flower and 3 <= i <= 4 and 3 <= j <= 4: c = (230, 120, 190)
                    if mk:
                        kind, shape = mk
                        if 1 <= i <= S - 2 and 1 <= j <= S - 2:
                            c = (10, 10, 16) if i in (1, S - 2) or j in (1, S - 2) else MARK[kind]
                            if shape == 2 and abs(i - S / 2 + .5) + abs(j - S / 2 + .5) > S / 2 - 1: c = base
                    o = ((y * S + j) * W + x * S + i) * 3
                    px[o:o + 3] = bytes(c)
        if m.merchants:
            pass
    for x, y in m.merchants:   # taulell del mercader
        for j in range(S // 2 - 1, S // 2 + 1):
            for i in range(1, S - 1):
                o = (((y + 1) * S + j) * W + x * S + i) * 3
                px[o:o + 3] = bytes((150, 60, 130))
    write_png(path, W, H, px)

def cs_rows(m, grid, obj):
    out = []
    for y in range(m.h - 1, -1, -1):
        out.append('"' + ''.join('.' if (obj and grid[y][x] is None) else ALPHA[INDEX[grid[y][x]]] for x in range(m.w)) + '"')
    return out

def cs_list(m, pts):
    if not pts: return 'System.Array.Empty<Vector2Int>()'
    return 'new[] { ' + ', '.join(f'new Vector2Int({x}, {m.h - 1 - y})' for x, y in pts) + ' }'

def cs_str(s): return '"' + s.replace('\\', '\\\\').replace('"', '\\"') + '"'

def write_cs(maps, path):
    L = ['using UnityEngine;', '// GENERAT per Tools/V171/mapes171.py (v1.7.1). Fila 0 = baix del mapa; fa servir Blocks i Alphabet de PvpMaps.g.cs.',
         'public static partial class PvpMaps', '{', '    static readonly Definition[] Extra171 =', '    {']
    for n, m in enumerate(maps):
        items = ', '.join(f'new Vector3Int({x}, {m.h - 1 - y}, {k})' for x, y, k in m.items)
        chests = ', '.join(f'new MapChest {{ x = {x}, y = {m.h - 1 - y}, rarity = "{r}" }}' for x, y, r in m.chests)
        L += ['        new Definition', '        {',
              f'            name = {cs_str(m.name)}, mode = RoomMode.{m.mode}, thumbnail = "mapa{31 + n}",',
              f'            info = {cs_str(m.info)},',
              '            ground = new[] { ' + ',\n                '.join(cs_rows(m, m.g, False)) + ' },',
              '            objects = new[] { ' + ',\n                '.join(cs_rows(m, m.o, True)) + ' },',
              f'            nexus = {cs_list(m, m.nexus)},',
              f'            flags = {cs_list(m, m.flags)},',
              f'            spawnsBlue = {cs_list(m, m.spawns)},',
              f'            spawnsRed = {cs_list(m, m.red_spawns)},',
              '            items = new Vector3Int[] { ' + items + ' },',
              '            chests = new MapChest[] { ' + chests + ' },',
              f'            merchants = {cs_list(m, m.merchants)}',
              '        },']
    L += ['    };', '}', '']
    with open(path, 'w', encoding='utf-8', newline='\r\n') as f:
        f.write('\n'.join(L))


# ------------------------------------------------------------------ miniatura amb les textures reals (com Tools/V170/mapkit.js · render, 6 px per casella, sense marques)
def _guid_files():
    g = {}
    for d, _, fs in os.walk(ASSETS):
        for f in fs:
            if f.endswith('.png.meta'):
                mm = re.search(r'guid: (\w+)', open(os.path.join(d, f), encoding='utf-8', errors='ignore').read())
                if mm: g[mm.group(1)] = os.path.join(d, f[:-5])
    return g

_TEX = {}
def _block_info():
    if 'info' in _TEX: return _TEX['info']
    guids, info = _guid_files(), {}
    for d, _, fs in os.walk(os.path.join(ASSETS, 'Blocks')):
        for f in fs:
            if not f.endswith('.asset'): continue
            t = open(os.path.join(d, f), encoding='utf-8', errors='ignore').read()
            mid = re.search(r'^  id: (.*)$', t, re.M)
            if not mid: continue
            sp = re.search(r'^  sprite: \{fileID: -?\d+, guid: (\w+)', t, re.M)
            dm = re.search(r'damage: ([\d.]+)', t)
            info[mid.group(1).strip().strip('"').strip()] = {'file': guids.get(sp.group(1)) if sp else None, 'damage': float(dm.group(1)) if dm else 0.0}
    _TEX['info'] = info
    return info

def _image(bid):
    import pngio
    cache = _TEX.setdefault('img', {})
    if bid not in cache:
        if bid == 'Terres/Rajola_blava': f = os.path.join(ASSETS, 'Resources', 'Pixel', 'PvpTerres', 'CatifaBlava.png')
        else: f = _block_info().get(bid, {}).get('file')
        cache[bid] = pngio.read_png(f) if f and os.path.exists(f) else None
    return cache[bid]

def _cover(bid):
    c = _TEX.setdefault('cover', {})
    if bid not in c:
        im = _image(bid)
        c[bid] = 0 if im is None else sum(1 for row in im[2] for p in row if p[3] > 100) / (im[0] * im[1])
    return c[bid]

def render_tex(m, path, S=6):
    import pngio
    water = _TEX.setdefault('water', pngio.read_png(os.path.join(ASSETS, 'Sprites', 'auia new 2.png')))
    info = _block_info()
    def wet(x, y):
        b = m.g[y][x] if m.inb(x, y) else None
        return b is not None and is_water(b) and info.get(b, {}).get('damage', 0) <= 0
    def full_wall(x, y):
        if not m.inb(x, y): return False
        b = m.o[y][x]
        return bool(b) and not PROPS[b]['passable'] and _cover(b) >= .9
    marks = []
    for i, p in enumerate(m.nexus + m.flags): marks.append((p[0], p[1], (90, 170, 255) if i % 2 == 0 else (255, 90, 80), 2))
    W, H = m.w * S, m.h * S
    rows = []
    for Y in range(H):
        y, ly = Y // S, (Y % S) / S
        row = []
        for X in range(W):
            x, lx = X // S, (X % S) / S
            out = None
            for mx, my, col, size in marks:
                dx, dy = abs((X + .5) / S - mx - .5), abs((Y + .5) / S - my - .5)
                if dx + dy <= .95:
                    out = (12, 10, 18, 255) if dx + dy > .77 else col + (255,); break
            if out is None and wet(x, y) and not m.o[y][x]:
                px, py = int(lx * 16), int(ly * 16)
                edge = ((not (m.inb(x - 1, y) and wet(x - 1, y))) and px < 2) or ((not (m.inb(x + 1, y) and wet(x + 1, y))) and px > 13) \
                    or ((not (m.inb(x, y - 1) and wet(x, y - 1))) and py < 2) or ((not (m.inb(x, y + 1) and wet(x, y + 1))) and py > 13)
                if edge: out = (8, 8, 12, 255)
                else:
                    p = water[2][int(ly * water[1])][int(lx * water[0])]; out = (p[0], p[1], p[2], 255)
            if out is None and full_wall(x, y):
                px, py, line = int(lx * S), int(ly * S), max(1, round(S / 14))
                if (not full_wall(x - 1, y) and px < line) or (not full_wall(x + 1, y) and px >= S - line) or (not full_wall(x, y - 1) and py < line) or (not full_wall(x, y + 1) and py >= S - line):
                    out = (14, 12, 20, 255)
            if out is None:
                out = (30, 30, 40, 255)
                for b in (m.g[y][x], m.o[y][x]):
                    if not b: continue
                    im = _image(b)
                    if im is None: continue
                    p = im[2][int(ly * im[1])][int(lx * im[0])]
                    if p[3] > 100: out = (p[0], p[1], p[2], 255)
            row.append(out)
        rows.append(row)
    pngio.write_png(path, W, H, rows)


def main():
    os.makedirs(PREVIEW, exist_ok=True)
    builders = [volca_brases, fortalesa_anells, arena_placa, pont_trencat, laberint_gel, far_del_cap, mercat_hivern]
    maps, bad = [], 0
    for n, build in enumerate(builders):
        m = build()
        E, R = validate(m)
        print(f'\n=== mapa{31 + n} · {m.name} · {m.mode} · {m.w}x{m.h} ===')
        for r in R: print('  ' + r)
        if E:
            bad += 1
            print(f'  ERRORS ({len(E)}):')
            for e in E[:15]: print('   - ' + e)
        else:
            print('  VALIDACIÓ OK')
        render(m, os.path.join(PREVIEW, f'marques-mapa{31 + n}.png'), 14)   # amb marques (cofres, eixides...) per a revisar
        render_tex(m, os.path.join(PREVIEW, f'mapa{31 + n}.png'))            # la miniatura del joc, amb textures
        maps.append(m)
    write_cs(maps, os.path.join(OUT, 'PvpMaps.171.g.cs'))
    print(f'\nEscrit out/PvpMaps.171.g.cs ({len(maps)} mapes) i out/preview/*.png · mapes amb errors: {bad}')
    return 1 if bad else 0


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    sys.exit(main())
