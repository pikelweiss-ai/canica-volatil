# -*- coding: utf-8 -*-
# Mapes PvP nous de l'Alpha 1.7.1 (segona tanda, 11 mapes). Reutilitza el motor de mapes171.py (catàleg de blocs, validació,
# miniatura amb textures) i escriu Tools/V171/out/PvpMaps.172.g.cs (Extra172) + miniatures mapa38..mapa48.
# Ús: py Tools/V171/mapes172.py            (només valida i escriu a out/)
#     py Tools/V171/mapes172.py --install  (a més copia el .cs a Assets/Scripts/Pvp i les miniatures a Assets/Resources/PvpMaps)
# Coordenades com a mapes171.py: y cap avall (fila 0 = dalt); en escriure el .cs es giren.
import os, sys, math, shutil
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import mapes171 as M
from mapes171 import (Map, T, N, PA, PO, TR, V, OB, is_water, is_bush, is_solid, D4, THEMES, RED_SWAP, GRASS_PATCH, GRASS_SPECK,
                      drawn, put_chests, put_items, put_spawns, thick_line, angle, angdiff, validate, render, render_tex,
                      cs_rows, cs_list, cs_str, ASSETS, OUT, PREVIEW)

FIRST_THUMB = 38

# ------------------------------------------------------------------ temes nous
THEMES['desert'] = dict(floor=T('Sorra'), patch=[T('Terra')], speck=[], path=T('Terra'), indoor=T('Rajola_blanca'), base=T('Rajola_blava'),
                        wall=PA('Totxo_blanc'), wall2=[PA('Paret_roig_fosc'), PA('Castell_blocs')], bush=[V('Seto_tardor')],
                        props=[TR('Cactus'), TR('Roca_gran'), TR('Cactus'), N('Roca_cova_marro')],
                        water=N('Aigua_profunda'), bridge=T('Parquet'), border=PA('Totxo_blanc'), decor=[V('Flor_gira_sol')])
THEMES['pantan'] = dict(floor=N('Gespa_seca'), patch=[N('Gespa_alta'), T('Terra')], speck=[], path=T('Terra'), indoor=T('Parquet'), base=T('Rajola_blava'),
                        wall=PA('Paret_fusta_vertical'), wall2=[N('Fulles_verd')], bush=[V('Seto_dens'), V('Seto_tardor')],
                        props=[TR('Soca'), TR('Tronc_caigut'), TR('Roca_musgo'), TR('Falguera')],
                        water=N('Aigua_fosca'), bridge=T('Parquet'), border=N('Roca_cova_gran'), decor=[V('Flor_mata_mixta')])
THEMES['granja'] = dict(floor=N('Gespa_1'), patch=GRASS_PATCH, speck=GRASS_SPECK, path=T('Terra'), indoor=T('Parquet'), base=T('Rajola_blava'),
                        wall=PA('Paret_fusta_vertical'), wall2=[PA('Bala_palla')], bush=[V('Seto_verd'), V('Seto_alt')],
                        props=[PA('Bala_palla'), PO('Barril_centre'), PO('Caixa_fusta_centre'), TR('Soca')],
                        water=N('Aigua_profunda'), bridge=T('Parquet'), border=PA('Paret_fusta_vertical'),
                        decor=[V('Flor_gira_sol'), V('Flor_lavanda'), V('Flor_margarida')])
THEMES['ciutat'] = dict(floor=T('Vorera'), patch=[T('Formigo')], speck=[], path=T('Asfalt'), indoor=T('Rajola_blanca'), base=T('Rajola_blava'),
                        wall=PA('Totxo_vermell'), wall2=[PA('Totxo_blanc'), PA('Castell_blocs')], bush=[V('Seto_verd')],
                        props=[PO('Caixa_fusta_centre'), PO('Barril_centre'), OB('Taula_blanca')],
                        water=N('Aigua_profunda'), bridge=T('Parquet'), border=PA('Totxo_vermell'), decor=[V('Flor_rosa')])
THEMES['escacs'] = dict(floor=T('Marbre'), patch=[T('Rajola_blanca')], speck=[], path=T('Escacs'), indoor=T('Escacs'), base=T('Rajola_blava'),
                        wall=PA('Totxo_blanc'), wall2=[PA('Castell_blocs')], bush=[V('Seto_lila')],
                        props=[PA('Castell_blocs'), PO('Barril_centre')],
                        water=N('Aigua_profunda'), bridge=T('Parquet'), border=PA('Totxo_blanc'), decor=[V('Flor_lavanda')])
# les peces blanques es fan negres a l'altre costat
RED_SWAP[PA('Castell_blocs')] = PA('Castell_fosc')


# ------------------------------------------------------------------ ajudes
def house_facing(m, x0, y0, x1, y1, tx, ty, wall, flr, inside=(), second=True):
    """Casa amb una porta cap al punt (tx,ty) i una segona porta cap a l'altre eix."""
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    dx, dy = tx - cx, ty - cy
    side = (x1 if dx > 0 else x0, (y0 + y1) // 2)
    vert = ((x0 + x1) // 2, y1 if dy > 0 else y0)
    doors = [side, vert] if abs(dx) >= abs(dy) else [vert, side]
    if not second: doors = doors[:1]
    m.house(x0, y0, x1, y1, wall, flr, doors, inside)
    return doors

def mirror_bushes(m):
    for y in range(m.h):
        for x in range(m.w // 2):
            X, _ = m.mirror(x, y)
            if is_bush(m.o[y][x]) and m.o[y][X] is None and m.free(X, y): m.o[y][X] = m.o[y][x]
            elif is_bush(m.o[y][X]) and m.o[y][x] is None: m.o[y][X] = None

def finish_team(m, bushes=9, props=10, group=2, ids=None, merch_near=5, merch_far=16):
    m.border_frame()
    m.symmetrize()
    m.bushes(bushes, (2, 2, m.w // 2 - 2, m.h - 3))
    mirror_bushes(m)
    m.props(props, (2, 2, m.w // 2 - 3, m.h - 3), pair=True, group=group, ids=ids)
    m.shops(1, 1, 8, 6, near=merch_near, far=merch_far)

def team_base(m, nexus=True):
    """Base a l'esquerra: catifa blava, nexe o bandera, 4 eixides."""
    m.floor(1, 14, 7, 25, m.t['base']); m.clear(1, 14, 7, 25)
    if nexus:
        for x, y in m.ellipse(4, 19.5, 3.6, 4.4): m.ground(x, y, m.t['base']); m.keep[y][x] = True
        m._mark(5, 19); m.nexus = [(5, 19)]
        m.clear(4, 18, 6, 21, lock=True)
        for p in ((8, 16), (8, 23), (3, 15), (3, 24)): m.spawn(*p)
    else:
        m._mark(3, 19); m.flags = [(3, 19)]
        for p in ((5, 16), (5, 23), (2, 16), (2, 23)): m.spawn(*p, clear=False)

def lake(m, cells, water=None):
    w = water or m.t['water']
    for x, y in cells:
        if 0 < x < m.w - 1 and 0 < y < m.h - 1:
            m.ground(x, y, w); m.o[y][x] = None; m.lock[y][x] = True

def deck(m, x0, y0, x1, y1, b=None):
    """Pont: terra de pont sobre l'aigua (o terra normal), lliure d'objectes."""
    b = b or m.t['bridge']
    for x, y in m.cells(x0, y0, x1, y1):
        m.ground(x, y, b); m.o[y][x] = None; m.keep[y][x] = True; m.lock[y][x] = True


def strip(m, pred, region=None):
    """Lleva els objectes (m.o) que complixen pred(x, y, bloc) dins de la regió (x0,y0,x1,y1). Torna quants n'ha llevat."""
    n = 0
    for x, y in (m.cells(*region) if region else m.cells(0, 0, m.w - 1, m.h - 1)):
        b = m.o[y][x]
        if b is not None and not m.lock[y][x] and pred(x, y, b):
            m.o[y][x] = None; n += 1
    return n

def fix_los_open(m, x0, y0, x1, y1, ids, limit=9, avoid=None):
    """Com m.fix_los, però els obstacles van ben escampats: sempre sols (cap veí sòlid, ni en diagonal) i prop del mig del tram,
    perquè no es facen murs ni files de caixes que tapen el pas (Ferran, 5/12). Els trams que no es poden arreglar així els deixa."""
    skip = set(); placed = 0
    for _ in range(900):
        bad = [r for r in m.los_runs(x0, y0, x1, y1, limit) if tuple(r) not in skip]
        if not bad: break
        run = max(bad, key=len)
        L = len(run)
        lo, hi = max(1, L - 1 - limit), min(L - 2, limit)      # un sol obstacle aquí deixa els dos trossos dins del límit
        if lo <= hi: near = list(range(lo, hi + 1))
        else: near = [i for t in (1 / 3, 2 / 3) for i in range(round((L - 1) * t) - 1, round((L - 1) * t) + 2) if 1 <= i <= L - 2]
        m.rng.shuffle(near)
        ok = False
        for i in near:
            x, y = run[i]
            if not m.free(x, y, keep_ok=True) or (avoid and avoid(x, y)): continue
            if any(abs(px - x) + abs(py - y) <= 1 for px, py in m.marks()): continue
            if any(m.inb(x + ox, y + oy) and is_solid(m.o[y + oy][x + ox]) for ox in (-1, 0, 1) for oy in (-1, 0, 1) if ox or oy): continue
            if m.guarded([(x, y, m.rng.choice(ids))]): ok = True; placed += 1; break
        if not ok: skip.add(tuple(run))
    return placed


# ================================================================== BATTLE ROYALE (54x54)
def oasi_perdut():
    m = Map('Oasi perdut', 'BattleRoyale', 54, 54, 'desert',
            "Un llac amb una illeta al mig i quatre ponts. Ruïnes pels racons i parades de caravana: qui té l'illeta té el millor cofre.", 201)
    t = m.t
    m.border_frame()
    m.texture((1, 1, 52, 52))
    cx = cy = 26
    grass = N('Gespa_1')
    for x, y in m.cells(1, 1, 52, 52):
        d = math.hypot(x - cx, y - cy)
        if d < 3.4: m.ground(x, y, grass); m.keep[y][x] = True
        elif d < 5.6: m.ground(x, y, t['water']); m.o[y][x] = None; m.lock[y][x] = True
        elif d < 9.0: m.ground(x, y, grass); m.keep[y][x] = True
    for x, y in m.cells(1, 1, 52, 52):
        d = math.hypot(x - cx, y - cy)
        if 2.4 <= d <= 6.4 and (cy <= y <= cy + 1 or cx <= x <= cx + 1): deck(m, x, y, x, y)
    for pts in (((26, 2), (26, 19)), ((26, 33), (26, 51)), ((2, 26), (19, 26)), ((33, 26), (51, 26))):
        m.path(list(pts), 2, t['path'])
    for x, y in ((24, 24), (28, 24), (24, 28), (28, 28)): m.obj(x, y, TR('Roca_gran'))
    for x, y in ((26, 22), (26, 29)): m.obj(x, y, TR('Roca_gran'))   # roques al pont: trenquen la línia de visió
    lake(m, m.ellipse(12, 33, 2.6, 2.1))
    lake(m, m.ellipse(41, 20, 2.6, 2.1))
    house_facing(m, 6, 7, 14, 14, cx, cy, PA('Totxo_blanc'), T('Rajola_blanca'), [(8, 12, PO('Caixa_fusta_centre')), (12, 12, PO('Barril_centre'))])
    house_facing(m, 39, 7, 47, 14, cx, cy, PA('Totxo_blanc'), T('Rajola_blanca'), [(41, 12, PO('Caixa_fusta_centre')), (45, 12, PO('Barril_centre'))])
    house_facing(m, 6, 39, 14, 46, cx, cy, PA('Totxo_blanc'), T('Rajola_blanca'), [(8, 41, PO('Caixa_fusta_centre')), (12, 41, PO('Barril_centre'))])
    house_facing(m, 39, 39, 47, 46, cx, cy, PA('Totxo_blanc'), T('Rajola_blanca'), [(41, 41, PO('Caixa_fusta_centre')), (45, 41, PO('Barril_centre'))])
    # parades de la caravana
    m.fill(21, 4, 24, 5, PA('Teulada_vermella')); m.fill(29, 48, 32, 49, PA('Teulada_blava'))
    m.fill(4, 28, 5, 31, PA('Teulada_blava')); m.fill(48, 22, 49, 25, PA('Teulada_vermella'))
    put_spawns(m, '2,10 2,43 51,10 51,43 10,2 43,2 10,51 43,51')
    put_chests(m, '26,26,L 8,9,E 45,9,E 8,44,E 45,44,E '
                  '26,24,R 26,28,R 26,13,R 26,40,R 13,26,R 40,26,R '
                  '4,18,C 4,35,C 49,18,C 49,35,C 18,4,C 35,4,C 18,49,C 35,49,C')
    put_items(m, '27,25,2 25,27,1 17,10,0 36,43,0 26,9,3')
    m.bushes(14, (2, 2, 51, 51))
    m.props(24, (2, 2, 51, 51), ids=[TR('Cactus'), TR('Roca_gran'), N('Roca_cova_marro')], group=3)
    m.props(8, (2, 2, 51, 51), ids=[PO('Caixa_fusta_centre'), PO('Barril_centre')])
    # v1.7.1 (Ferran, 5/12): els cactus tapaven el pas. Fora els de l'illeta i el seu voltant, i només 1 de cada 3 en la resta
    cactus = TR('Cactus')
    strip(m, lambda x, y, b: b == cactus and (math.hypot(x - cx, y - cy) < 12 or (x * 3 + y * 5) % 3 != 0))
    m.guarded([(27, 24, TR('Roca_gran'))])      # una roca a l'illeta que talla les dues diagonals que travessen el llac
    fix_los_open(m, 17, 17, 36, 36, [TR('Roca_gran'), N('Roca_cova_marro')])
    m.fix_los(17, 17, 36, 36, ids=[TR('Roca_gran')])
    m.shops(3, 3, 18, 14)
    return m


def port_vell():
    m = Map('El port vell', 'BattleRoyale', 54, 54, 'moll',
            'Dos canals de dalt a baix, magatzems a les vores i una caixa forta al mig del moll. Els ponts són pocs: busca el teu pas.', 202)
    t = m.t
    m.border_frame()
    m.texture((1, 1, 52, 52))
    lake(m, [(x, y) for x, y in m.cells(13, 10, 15, 52)])
    lake(m, [(x, y) for x, y in m.cells(38, 10, 40, 52)])
    for y0 in (30, 44):
        deck(m, 12, y0, 16, y0 + 1); deck(m, 37, y0, 41, y0 + 1)
    # camins del moll
    m.path([(18, 4), (35, 4)], 2, t['path']); m.path([(26, 4), (26, 24)], 2, t['path'])
    m.path([(2, 28), (11, 28)], 2, t['path']); m.path([(42, 28), (51, 28)], 2, t['path'])
    m.floor(21, 21, 31, 31, T('Marbre')); m.clear(21, 21, 31, 31)
    m.frame(24, 24, 28, 28, PO('Caixa_fusta_centre'))
    for x, y in ((26, 24), (24, 26), (28, 26), (26, 28)): m.o[y][x] = None
    for x, y in ((22, 22), (30, 22), (22, 30), (30, 30)): m.obj(x, y, PO('Barril_centre'))
    # magatzems
    house_facing(m, 3, 12, 11, 19, 15, 26, PA('Paret_fusta_vertical'), T('Parquet'), [(5, 14, PO('Caixa_peix_centre')), (10, 17, PO('Caixa_fusta_centre'))])
    house_facing(m, 3, 34, 11, 41, 15, 26, PA('Paret_roig_fosc'), T('Parquet'), [(5, 39, PO('Barril_centre')), (10, 36, PO('Caixa_fusta_centre'))])
    house_facing(m, 42, 13, 50, 21, 39, 26, PA('Paret_roig_fosc'), T('Parquet'), [(48, 15, PO('Caixa_peix_centre')), (44, 19, PO('Barril_centre'))])
    house_facing(m, 41, 35, 50, 42, 39, 26, PA('Paret_fusta_vertical'), T('Parquet'), [(48, 40, PO('Caixa_fusta_centre')), (43, 37, PO('Caixa_peix_centre'))])
    house_facing(m, 22, 40, 30, 48, 26, 26, PA('Paret_roig_fosc'), T('Marbre'), [(24, 46, PO('Barril_centre')), (28, 46, PO('Caixa_fusta_centre'))], second=False)
    put_spawns(m, '2,10 2,43 51,10 51,43 10,2 43,2 10,51 43,51')
    put_chests(m, '26,26,L 5,13,E 48,14,E 26,45,E 6,40,E '
                  '22,23,R 30,29,R 26,7,R 9,26,R 44,26,R 20,36,R '
                  '4,5,C 20,4,C 33,4,C 49,5,C 4,49,C 49,49,C 20,34,C 33,34,C')
    put_items(m, '9,23,0 44,29,0 26,17,1 24,31,2 30,34,3')
    m.bushes(12, (2, 2, 51, 51))
    m.props(24, (2, 2, 51, 51), ids=[PO('Caixa_fusta_centre'), PO('Caixa_peix_centre'), PO('Barril_centre'), PO('Corda_enrotllada_centre')], group=4)
    m.props(8, (2, 2, 51, 51), ids=[TR('Roca_gran')])
    # v1.7.1 (Ferran, 5/12): el cofre del mig estava tancat per caixes. Ara tot el voltant és lliure (8 entrades) i només
    # queden 4 caixes soles a les diagonals i els 4 barrils de les cantonades del moll
    barrels = {(22, 22), (30, 22), (22, 30), (30, 30)}
    strip(m, lambda x, y, b: (x, y) not in barrels and b in (PO('Caixa_fusta_centre'), PO('Barril_centre'), PO('Caixa_peix_centre'), PO('Corda_enrotllada_centre')), (21, 21, 31, 31))
    for x, y in ((24, 24), (28, 24), (24, 28), (28, 28)): m.obj(x, y, PO('Caixa_fusta_centre'))
    for x, y in m.cells(24, 24, 28, 28): m.lock[y][x] = True       # sense res més a l'entorn del cofre
    fix_los_open(m, 17, 17, 36, 36, [PO('Caixa_fusta_centre'), PO('Barril_centre')])
    m.fix_los(17, 17, 36, 36, ids=[PO('Caixa_fusta_centre'), PO('Barril_centre')])
    m.shops(3, 3, 18, 14)
    # Ferran (5/12, 2a): quatre caixes de la banda oest de l'atri no deixaven passar. Es lleven (la resta del mapa queda igual)
    gone = [(23, 24), (23, 26), (23, 27), (23, 28)]
    for x, y in gone: m.o[y][x] = None; m.lock[y][x] = True
    m.fix_los(17, 17, 36, 36, ids=[PO('Caixa_fusta_centre'), PO('Barril_centre')])
    return m


def vall_nevada():
    m = Map('La vall nevada', 'BattleRoyale', 54, 54, 'hivern',
            "Un poble de muntanya amb la font gelada a la plaça i dos llacs glaçats. Les cases tenen dues portes: ningú no t'arraconarà.", 203)
    t = m.t
    m.border_frame()
    m.texture((1, 1, 52, 52))
    cx = cy = 26
    lake(m, m.ellipse(12, 40, 6.5, 4.3, .12)); lake(m, m.ellipse(41, 13, 6.5, 4.3, .12))
    m.path([(26, 2), (26, 51)], 2, t['path']); m.path([(2, 26), (51, 26)], 2, t['path'])
    for x, y in m.cells(1, 1, 52, 52):
        d = math.hypot(x - cx, y - cy)
        if d < 6.2: m.ground(x, y, t['path']); m.keep[y][x] = True; m.o[y][x] = None
        if 2.2 <= d < 3.3 and min(angdiff(angle(x, y, cx, cy), g) for g in (0, 90, 180, 270)) > 26:
            m.o[y][x] = N('Gel_glacera'); m.keep[y][x] = True
    for hx in ((6, 6, 14, 12), (17, 5, 23, 11), (30, 3, 37, 7), (43, 21, 49, 29), (4, 30, 10, 37),
               (19, 41, 25, 48), (31, 40, 39, 47), (43, 38, 49, 48), (4, 15, 10, 22)):
        x0, y0, x1, y1 = hx
        house_facing(m, x0, y0, x1, y1, cx, cy, PA('Totxo_vermell'), T('Parquet'),
                     [(x0 + 1, y0 + 1, PO('Barril_centre')), (x1 - 1, y1 - 1, PO('Caixa_fusta_centre'))])
    put_spawns(m, '2,10 2,43 51,10 51,43 10,2 43,2 10,51 43,51')
    put_chests(m, '26,26,L 7,7,E 33,5,E 46,26,E 8,33,E '
                  '24,24,R 28,28,R 21,9,R 22,45,R 6,19,R 47,42,R '
                  '4,24,C 4,45,C 49,5,C 49,31,C 20,2,C 34,50,C 14,26,C 40,26,C')
    put_items(m, '29,23,2 23,29,1 30,12,0 20,37,0 26,18,3')
    m.bushes(16, (2, 2, 51, 51))
    m.props(22, (2, 2, 51, 51), ids=[TR('Roca_gran')], group=3)
    m.props(10, (2, 2, 51, 51), ids=[PO('Caixa_fusta_centre'), PO('Barril_centre')])
    # v1.7.1 (Ferran, 5/12): pedres en fila a la carretera de l'est, davant del pas. Fora totes les de les carreteres (a ≥7 del centre)
    rock = TR('Roca_gran')
    strip(m, lambda x, y, b: b == rock and ((25 <= y <= 28 and abs(x - cx) >= 7) or (25 <= x <= 28 and abs(y - cy) >= 7)))
    on_road = lambda x, y: (25 <= y <= 28 and abs(x - cx) >= 7) or (25 <= x <= 28 and abs(y - cy) >= 7)
    fix_los_open(m, 17, 17, 36, 36, [rock, PO('Barril_centre')], avoid=on_road)
    m.fix_los(17, 17, 36, 36, ids=[rock, PO('Barril_centre')])
    m.shops(3, 3, 18, 14)
    return m


# ================================================================== NEXE (60x40, mirall)
def pantan_canyes():
    m = Map('El pantà de les canyes', 'Nexus', 60, 40, 'pantan',
            "Un riu pantanós parteix el mapa. Tres passarel·les de fusta, tolles i cabanyes de caça per a qui vulga vigilar.", 211, sym='mirror')
    t = m.t
    for y in range(1, 39):
        w = 25 + int(round(1.7 * math.sin(y / 3.3)))
        lake(m, [(x, y) for x in range(w, 30)])
    m.texture((1, 1, 29, 38))
    lake(m, m.ellipse(13, 8, 3.4, 2.2)); lake(m, m.ellipse(14, 31, 3.6, 2.4))
    team_base(m)
    for y0 in (6, 19, 32): deck(m, 19, y0, 29, y0 + 1)
    m.path([(8, 19), (19, 19)], 2, t['path'])
    house_facing(m, 12, 2, 18, 8, 29, 7, PA('Paret_fusta_vertical'), T('Parquet'), [(13, 3, TR('Soca'))], second=False)
    m.house(12, 31, 18, 37, PA('Paret_fusta_vertical'), T('Parquet'), [(18, 32), (15, 31)], [(13, 36, TR('Soca'))])
    m.o[7][18] = None; m.lock[7][18] = True   # cabanya del nord: l'altra porta a la passarel·la
    m.fill(18, 16, 20, 16, TR('Tronc_caigut')); m.fill(18, 23, 20, 23, TR('Tronc_caigut'))
    m.fill(11, 11, 12, 11, TR('Tronc_caigut')); m.fill(11, 28, 12, 28, TR('Tronc_caigut'))
    m.chest(22, 12, 'Epic'); m.chest(22, 27, 'Rar')
    m.item(5, 5, 0); m.item(5, 34, 0); m.item(18, 19, 1); m.item(22, 21, 2)   # cures als racons, lluny dels camins dels bots
    finish_team(m, bushes=10, props=12)
    return m


def cami_caravanes():
    m = Map('Camí de les caravanes', 'Nexus', 60, 40, 'desert',
            "Dos carrers entre dunes i un caravanserrall al mig, amb quatre portes. Els murs de roca partixen el camí del nord i del sud.", 212, sym='mirror')
    t = m.t
    m.texture((1, 1, 29, 38))
    team_base(m)
    # murs de roca: passos diferents al nord i al sud
    for x0, x1 in ((10, 14), (17, 20), (22, 26)): m.fill(x0, 11, x1, 11, PA('Paret_roig_fosc'))
    for x0, x1 in ((9, 12), (15, 21), (24, 27)): m.fill(x0, 28, x1, 28, PA('Castell_blocs'))
    # caravanserrall (obert a l'eix, mirall)
    m.floor(22, 14, 29, 25, t['indoor'])
    m.frame(22, 14, 29, 25, PA('Totxo_blanc'))
    for y in range(15, 25): m.o[y][29] = None
    for p in ((22, 17), (22, 22), (26, 14), (26, 25)): m.o[p[1]][p[0]] = None; m.lock[p[1]][p[0]] = True
    for x, y in ((25, 18), (25, 21), (28, 17), (28, 22)): m.obj(x, y, PA('Castell_blocs'))
    m.clear(22, 17, 22, 17, lock=True); m.clear(22, 22, 22, 22, lock=True)
    for y in range(14, 26): m.keep[y][22] = True
    # oasis petits
    lake(m, m.ellipse(16, 5, 2.8, 1.8)); lake(m, m.ellipse(16, 34, 2.8, 1.8))
    m.path([(8, 19), (22, 19)], 2, t['path'])
    m.fill(18, 2, 21, 3, PA('Teulada_vermella')); m.fill(18, 36, 21, 37, PA('Teulada_blava'))
    m.chest(24, 16, 'Epic'); m.chest(12, 31, 'Rar')
    m.item(11, 8, 0); m.item(11, 31, 0); m.item(25, 12, 1); m.item(25, 27, 2)
    finish_team(m, bushes=8, props=12, ids=[TR('Cactus'), TR('Roca_gran'), N('Roca_cova_marro')])
    return m


def avinguda():
    m = Map("L'avinguda", 'Nexus', 60, 40, 'ciutat',
            "Una avinguda ampla amb rotonda al mig i blocs de pisos pels costats. Els carrers de través et deixen eixir per darrere.", 213, sym='mirror')
    t = m.t
    m.texture((1, 1, 29, 38))
    team_base(m)
    m.path([(8, 18), (29, 18)], 4, t['path'])
    m.path([(8, 19), (29, 19)], 1, T('Asfalt_linia'))
    m.path([(19, 1), (19, 38)], 3, t['path'])
    for x, y in m.cells(18, 8, 29, 31):
        d = math.hypot(x - 29.5, y - 19.5)
        if d < 6.2: m.ground(x, y, t['path']); m.o[y][x] = None; m.keep[y][x] = True
        if d < 2.4: m.o[y][x] = PA('Totxo_blanc'); m.keep[y][x] = True
    m.ground(29, 19, T('Asfalt'));
    for x, y in ((29, 18), (29, 21)): m.ground(x, y, T('Asfalt'))
    for x0, y0, x1, y1 in ((9, 3, 17, 11), (22, 3, 28, 10), (9, 28, 17, 36), (22, 29, 28, 36)):
        house_facing(m, x0, y0, x1, y1, 20, 19, PA('Totxo_vermell'), T('Rajola_blanca'),
                     [(x0 + 1, y0 + 1, OB('Taula_blanca')), (x1 - 1, y1 - 1, PO('Caixa_fusta_centre'))])
    m.chest(11, 6, 'Epic'); m.chest(26, 33, 'Rar')
    m.item(15, 5, 0); m.item(15, 34, 0); m.item(24, 14, 1); m.item(24, 25, 3)   # cures dins dels pisos, lluny dels camins dels bots
    finish_team(m, bushes=8, props=12)
    return m


# ================================================================== BANDERA (60x40, mirall)
def granja_riu():
    m = Map('La granja del riu', 'Flag', 60, 40, 'granja',
            "Un riu amb tres passarel·les, graners i camps de gira-sols. Les bales de palla donen cobertura i el blat no et cobrix.", 221, sym='mirror')
    t = m.t
    m.texture((1, 1, 29, 38))
    for y in range(1, 39):
        w = 27 + int(round(0.9 * math.sin(y / 2.7)))
        lake(m, [(x, y) for x in range(w, 30)])
    team_base(m, nexus=False)
    for y0 in (7, 19, 31): deck(m, 24, y0, 29, y0 + 1)
    m.path([(8, 19), (26, 19)], 2, t['path'])
    house_facing(m, 10, 3, 17, 9, 29, 19, PA('Paret_fusta_vertical'), T('Parquet'), [(11, 4, PA('Bala_palla')), (16, 8, PO('Barril_centre'))])
    house_facing(m, 10, 30, 17, 36, 29, 19, PA('Paret_fusta_vertical'), T('Parquet'), [(11, 35, PA('Bala_palla')), (16, 31, PO('Barril_centre'))])
    # camps de gira-sols i lavanda (passables)
    for y in range(12, 28):
        if y in (19, 20): continue
        for x in range(12, 22):
            if m.o[y][x] is None and not m.lock[y][x]:
                m.ground(x, y, T('Terra')) if y % 2 == 0 else None
                if y % 2 == 0: m.o[y][x] = V('Flor_gira_sol') if (y // 2) % 2 else V('Flor_lavanda'); m.keep[y][x] = True
    for x, y in ((22, 13), (22, 26), (23, 22), (23, 17)): m.obj(x, y, PA('Bala_palla'))
    m.fill(9, 10, 9, 11, PA('Paret_fusta_vertical')); m.fill(9, 28, 9, 29, PA('Paret_fusta_vertical'))
    m.chest(21, 9, 'Epic'); m.chest(21, 30, 'Rar')
    m.item(8, 9, 0); m.item(8, 30, 0); m.item(20, 19, 1); m.item(23, 5, 3)
    finish_team(m, bushes=9, props=12)
    return m


def tauler_escacs():
    m = Map("El tauler d'escacs", 'Flag', 60, 40, 'escacs',
            "Un tauler gegant amb peces de pedra: les blanques a un costat i les negres a l'altre. Cada passa compta.", 222, sym='mirror')
    t = m.t
    m.texture((1, 1, 29, 38))
    m.floor(9, 5, 29, 34, T('Escacs'))
    for x, y in m.cells(9, 5, 29, 34): m.keep[y][x] = True
    team_base(m, nexus=False)
    # peces: quadrícula de pilars (blancs ací, negres a l'altre costat)
    for gx in (12, 16, 20, 24):
        for gy in (7, 11, 15, 24, 28, 32):
            if (gx // 4 + gy // 4) % 2 == 0 or gy in (15, 24):
                m.obj(gx, gy, PA('Castell_blocs')); m.keep[gy][gx] = True
    # torres als racons del tauler i rei/reina a l'eix
    for x, y in ((10, 6), (10, 33)):
        m.obj(x, y, PA('Castell_blocs')); m.obj(x + 1, y, PA('Castell_blocs'))
    m.fill(29, 10, 29, 13, PA('Castell_blocs')); m.fill(29, 26, 29, 29, PA('Castell_blocs'))
    m.path([(8, 19), (20, 19)], 2, T('Marbre'))
    for y in (19, 20):
        for x in range(8, 29): m.ground(x, y, T('Escacs')) if x >= 9 else None
    m.chest(26, 8, 'Epic'); m.chest(26, 31, 'Rar')
    m.item(12, 9, 0); m.item(12, 30, 0); m.item(27, 19, 1); m.item(20, 4, 3)
    finish_team(m, bushes=7, props=6, ids=[PO('Barril_centre')])
    return m


def fort_neu():
    m = Map('El fort de neu', 'Flag', 60, 40, 'gel',
            "Cada equip té el seu fort de gel, i al mig un estany glaçat amb dos passos. Cuida't les boles de neu... i el gel que es trenca.", 223, sym='mirror')
    t = m.t
    m.texture((1, 1, 29, 38))
    lake(m, [(x, y) for x, y in m.ellipse(29.5, 19.5, 5.2, 7.0) if x <= 29])
    team_base(m, nexus=False)
    ice = N('Gel_glacera')
    m.frame(1, 11, 10, 28, ice)
    for y in (14, 15, 23, 24): m.o[y][10] = None; m.lock[y][10] = True
    for x in range(1, 11):
        for y in (11, 28): m.keep[y][x] = True
    for y in range(11, 29): m.keep[y][10] = True
    deck(m, 23, 14, 29, 15); deck(m, 23, 24, 29, 25)
    m.path([(11, 14), (23, 14)], 2, t['path']); m.path([(11, 23), (23, 23)], 2, t['path'])
    for x, y in ((14, 8), (14, 31), (18, 19), (18, 20), (21, 6), (21, 33), (17, 12), (17, 27)): m.obj(x, y, ice)
    for x, y in ((24, 9), (24, 30)): m.obj(x, y, TR('Roca_gran'))
    m.chest(18, 5, 'Epic'); m.chest(18, 34, 'Rar')
    m.item(13, 18, 0); m.item(13, 21, 0); m.item(22, 19, 1); m.item(26, 10, 3)
    finish_team(m, bushes=12, props=8, ids=[TR('Roca_gran'), N('Gel_glacera')])
    return m


# ================================================================== 1 CONTRA 1 (33x22, mirall)
def flip_rows(top, mid):
    return top + mid + top[::-1][:len(top)]

def duel_art(top, mid, plus):
    rows = [list(r) for r in flip_rows(top, mid)]
    if plus: rows[plus[1]][plus[0]] = '+'
    return [''.join(r) for r in rows]

def jardi_bardisses():
    top = ["#################",
           "#................",
           "#.%%%%%.%%%%%%.%%",
           "#.%.....%.....%..",
           "#.%.%%%.%.%%%....",
           "#...%.....%..%%..",
           '#.%%%.%%%.%..""..',
           "#.....%...%......",
           "#.%%%.%.%%%.%%%..",
           "#.....%.........."]
    mid = ["#..S.......%....d", "#................"]
    art = duel_art(top, mid, (4, 20))
    return drawn('El jardí de bardisses', 'Duel', 'castells', 33, art, 231,
                 'Un laberint de bardisses amb dos camins ben diferents. El potenciador de mal és al mig, al costat de la clariana.')

def cercle_pedra():
    art = ["#################",
           "#................",
           '#..""............',
           '#..""........ooo.',
           "#..........oo....",
           "#.........o......",
           "#........o.......",
           "#........o.....o.",
           "#.......o.....o..",
           "#.......o........",
           "#..S....o.......d",
           "#.......o........",
           "#.......o........",
           "#.......o.....o..",
           "#........o.....o.",
           "#........o.......",
           "#.........o......",
           "#...+.....oo.....",
           '#..""........ooo.',
           '#..""............',
           "#................",
           "#################"]
    # fila 10 és l'única amb 'S' i 'd': ja són al lloc
    return drawn('El cercle de pedra', 'Duel', 'cap', 33, art, 232,
                 "Un cercle de pedres al mig d'una clariana. Pots entrar pels dos costats o voltar-lo pels matolls.")


# ================================================================== escriptura
def write_cs172(maps, path):
    L = ['using UnityEngine;', '// GENERAT per Tools/V171/mapes172.py (v1.7.1, segona tanda). Fila 0 = baix del mapa; fa servir Blocks i Alphabet de PvpMaps.g.cs.',
         'public static partial class PvpMaps', '{', '    static readonly Definition[] Extra172 =', '    {']
    for n, m in enumerate(maps):
        items = ', '.join(f'new Vector3Int({x}, {m.h - 1 - y}, {k})' for x, y, k in m.items)
        chests = ', '.join(f'new MapChest {{ x = {x}, y = {m.h - 1 - y}, rarity = "{r}" }}' for x, y, r in m.chests)
        L += ['        new Definition', '        {',
              f'            name = {cs_str(m.name)}, mode = RoomMode.{m.mode}, thumbnail = "mapa{FIRST_THUMB + n}",',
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


BUILDERS = [oasi_perdut, port_vell, vall_nevada, pantan_canyes, cami_caravanes, avinguda,
            granja_riu, tauler_escacs, fort_neu, jardi_bardisses, cercle_pedra]


def main():
    install = '--install' in sys.argv
    only = [a for a in sys.argv[1:] if not a.startswith('--')]
    os.makedirs(PREVIEW, exist_ok=True)
    maps, bad = [], 0
    for n, build in enumerate(BUILDERS):
        m = build()
        E, R = validate(m)
        num = FIRST_THUMB + n
        print(f'\n=== mapa{num} · {m.name} · {m.mode} · {m.w}x{m.h} ===')
        for r in R: print('  ' + r)
        if E:
            bad += 1
            print(f'  ERRORS ({len(E)}):')
            for e in E[:15]: print('   - ' + e)
        else:
            print('  VALIDACIÓ OK')
        render(m, os.path.join(PREVIEW, f'marques-mapa{num}.png'), 14)
        render_tex(m, os.path.join(PREVIEW, f'mapa{num}.png'))
        maps.append(m)
    outcs = os.path.join(OUT, 'PvpMaps.172.g.cs')
    write_cs172(maps, outcs)
    print(f'\nEscrit out/PvpMaps.172.g.cs ({len(maps)} mapes) · mapes amb errors: {bad}')
    if install:
        if bad: print('NO s\'instal·la: hi ha errors'); return 1
        shutil.copyfile(outcs, os.path.join(ASSETS, 'Scripts', 'Pvp', 'PvpMaps.172.g.cs'))
        for n in range(len(maps)):
            shutil.copyfile(os.path.join(PREVIEW, f'mapa{FIRST_THUMB + n}.png'), os.path.join(ASSETS, 'Resources', 'PvpMaps', f'mapa{FIRST_THUMB + n}.png'))
        print('Instal·lat a Assets/Scripts/Pvp i Assets/Resources/PvpMaps')
    return 1 if bad else 0


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    sys.exit(main())
