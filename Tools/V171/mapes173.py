# -*- coding: utf-8 -*-
# Mapes PvP TEMÀTICS de l'Alpha 1.7.1 (3a tanda, 9 mapes): centre comercial, palau de gel, nau espacial, restaurant, laboratori,
# aparcament, hospital i dos 1 contra 1 (cuina i passadís de la nau). Reutilitza el motor de mapes171.py/mapes172.py.
# Primer afig els blocs nous a Blocks/Alphabet (blocks173.py) i després genera Tools/V171/out/PvpMaps.173.g.cs (Extra173)
# i les miniatures mapa49..mapa57. Ús: py Tools/V171/mapes173.py [--install]
import os, sys, math, shutil
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import blocks173
blocks173.patch()
import mapes171 as M
from mapes171 import (Map, need, T, N, PA, PO, TR, V, OB, is_water, is_bush, is_solid, D4, THEMES, RED_SWAP, GRASS_PATCH, GRASS_SPECK,
                      put_chests, put_items, put_spawns, angle, angdiff, validate, render, render_tex, cs_rows, cs_list, cs_str,
                      ASSETS, OUT, PREVIEW, INDEX, PROPS)
import mapes172 as P
from mapes172 import house_facing, finish_team, team_base, lake, deck, mirror_bushes, strip, fix_los_open
RED_SWAP.pop(PA('Castell_blocs'), None)   # (mapes172 el posa per a l'escacs) ací no cal

FIRST_THUMB = 49
CU = lambda n: need('Cuina/' + n)
LA = lambda n: need('Laboratori/' + n)
HO = lambda n: need('Hospital/' + n)
MO = lambda n: need('Moderns/' + n)
OF = lambda n: need('Oficina/' + n)
NA = lambda n: need('Parets/Nau_' + n)

# ------------------------------------------------------------------ temes
THEMES['mall'] = dict(floor=T('Terrazzo'), patch=[], speck=[], path=T('Rajola_blanca'), indoor=T('Rajola_supermercat'), base=T('Rajola_blava'),
                      wall=MO('Paret_supermercat'), wall2=[MO('Paret_cortina_vidre')], bush=[V('Seto_verd'), V('Seto_flors_blanques')],
                      props=[OB('Carro_compra'), OB('Planta_test'), OB('Paperera')], water=N('Aigua_profunda'), bridge=T('Parquet'),
                      border=MO('Paret_supermercat'), decor=[])
THEMES['palau'] = dict(floor=T('Neu_1'), patch=[T('Neu_2')], speck=[T('Neu_pisada')], path=T('Marbre'), indoor=T('Marbre'), base=T('Rajola_blava'),
                       wall=PA('Castell_blocs'), wall2=[N('Gel_glacera')], bush=[V('Seto_neu')], props=[TR('Roca_gran'), N('Gel_glacera')],
                       water=N('Aigua_fosca'), bridge=T('Marbre'), border=PA('Castell_blocs'), decor=[])
THEMES['nau'] = dict(floor=T('Nau_placa'), patch=[T('Nau_placa_fosca')], speck=[], path=T('Nau_antilliscant'), indoor=T('Nau_pont'), base=T('Rajola_blava'),
                     wall=NA('casc'), wall2=[NA('panell')], bush=[V('Seto_verd')],
                     props=[OB('Nau_caixa_carrega'), OB('Nau_criopod'), OB('Nau_motor')], water=N('Aigua_nit'), bridge=T('Nau_pont'),
                     border=NA('casc'), decor=[])
THEMES['restaurant'] = dict(floor=T('Parquet'), patch=[T('Fusta_clara')], speck=[], path=T('Catifa_vermella'), indoor=T('Rajola_cuina_negra'), base=T('Rajola_blava'),
                            wall=PA('Paret_roig_fosc'), wall2=[CU('Paret_cuina_blanca')], bush=[V('Seto_flors_blanques'), V('Seto_flors_roses')],
                            props=[OB('Planta_test'), CU('Cadira_cuina_centre')], water=N('Aigua_profunda'), bridge=T('Parquet'),
                            border=PA('Paret_roig_fosc'), decor=[V('Flor_rosa')])
THEMES['cuina'] = dict(floor=T('Rajola_cuina_negra'), patch=[], speck=[], path=T('Rajola_cuina'), indoor=T('Rajola_cuina'), base=T('Rajola_blava'),
                       wall=CU('Paret_cuina_blanca'), wall2=[CU('Encimera_granit')], bush=[V('Seto_flors_blanques')],
                       props=[CU('Olla_centre'), CU('Cistella_fruita_centre')], water=N('Aigua_profunda'), bridge=T('Parquet'),
                       border=CU('Paret_cuina_blanca'), decor=[])
THEMES['lab'] = dict(floor=T('Sol_epoxi'), patch=[T('Rajola_lab_blanca')], speck=[], path=T('Sol_reixa'), indoor=T('Rajola_lab_blanca'), base=T('Rajola_blava'),
                     wall=LA('Paret_lab_blanca'), wall2=[LA('Paret_lab_metall')], bush=[V('Seto_verd')],
                     props=[LA('Cuba_verda'), LA('Cuba_blava'), LA('Armari_reactius'), OB('Armari_metal')], water=N('Aigua_nit'), bridge=T('Sol_reixa'),
                     border=LA('Paret_lab_metall'), decor=[])
THEMES['aparcament'] = dict(floor=T('Asfalt'), patch=[T('Formigo_fosc')], speck=[], path=T('Formigo'), indoor=T('Formigo'), base=T('Rajola_blava'),
                            wall=PA('Castell_fosc'), wall2=[PA('Castell_blocs')], bush=[V('Seto_verd')],
                            props=[OB('Paperera'), PO('Barril_centre'), PO('Caixa_fusta_centre')], water=N('Aigua_fosca'), bridge=T('Formigo'),
                            border=PA('Castell_fosc'), decor=[])
THEMES['hospital'] = dict(floor=T('Rajola_hospital'), patch=[T('Linoleum_blau')], speck=[], path=T('Passadis_linia'), indoor=T('Rajola_quirofan'), base=T('Rajola_blava'),
                          wall=MO('Paret_hospital'), wall2=[HO('Paret_quirofan')], bush=[V('Seto_verd')],
                          props=[OB('Planta_test'), HO('Carro_medicaments_centre'), HO('Cadira_rodes_centre')], water=N('Aigua_profunda'), bridge=T('Parquet'),
                          border=MO('Paret_hospital'), decor=[])


# ------------------------------------------------------------------ ajudes
def put(m, x, y, b, lock=False):
    if m.inb(x, y):
        m.o[y][x] = need(b) if b else None
        m.keep[y][x] = True
        if lock: m.lock[y][x] = True

def hline(m, x0, x1, y, b):
    for x in range(x0, x1 + 1): put(m, x, y, b)

def vline(m, x, y0, y1, b):
    for y in range(y0, y1 + 1): put(m, x, y, b)

def shelf_rows(m, x0, y0, x1, y1, ids, y_from=2, y_step=2, seg=3):
    """Prestatgeries en fileres amb passadissos, dins d'una botiga (x0..x1, y0..y1 són les parets)."""
    k = 0
    for y in range(y0 + y_from, y1 - 1, y_step):
        for x in range(x0 + 2, x1 - 1):
            if (x - x0 - 2) % (seg + 1) == seg: continue
            if m.o[y][x] is None and not m.lock[y][x]:
                m.guarded([(x, y, ids[(x + y + k) % len(ids)])])
        k += 1

def clear_marks_around(m, cells):
    for x, y in cells: m.keep[y][x] = True

def floor_rect(m, x0, y0, x1, y1, b, keep=True):
    for x, y in m.cells(x0, y0, x1, y1):
        m.g[y][x] = need(b)
        if keep: m.keep[y][x] = True

def open_door(m, x, y):
    m.o[y][x] = None; m.lock[y][x] = True; m.keep[y][x] = True
    for ox, oy in D4:
        X, Y = x + ox, y + oy
        if m.inb(X, Y) and m.o[Y][X] is None: m.lock[Y][X] = True


# ================================================================== BATTLE ROYALE (54x54)
def centre_comercial():
    m = Map('El centre comercial', 'BattleRoyale', 54, 54, 'mall',
            "Passadissos, escales mecàniques i vuit botigues al voltant d'un quiosc de vidre. El cofre bo és dins del quiosc, al mig de l'atri.", 301)
    t = m.t
    m.border_frame()
    m.texture((1, 1, 52, 52))
    put_spawns(m, '2,10 2,43 51,10 51,43 10,2 43,2 10,51 43,51')
    cx = cy = 26
    for x, y in m.cells(1, 1, 52, 52):                      # atri de marbre
        if math.hypot(x - cx, y - cy) < 9.5: m.ground(x, y, T('Marbre')); m.keep[y][x] = True
    for rect in ((25, 14, 27, 19), (25, 33, 27, 38), (14, 25, 19, 27), (33, 25, 38, 27)):   # escales mecàniques
        for x, y in m.cells(*rect): m.ground(x, y, T('Escala_mecanica')); m.o[y][x] = None; m.keep[y][x] = True; m.lock[y][x] = True
    # botigues grans (4 racons) i cafeteries (4 mitjos)
    shops = (
        ((3, 3, 17, 14), [OB('Estanteria_fruita'), OB('Estanteria_llaunes'), OB('Estanteria_begudes'), OB('Estanteria_pa')], 'super'),
        ((36, 3, 50, 14), [OB('Monitor'), OB('Televisio'), OB('Armari_metal')], 'tech'),
        ((3, 39, 17, 50), [OB('Armari_metal'), OB('Estanteria_snacks'), OB('Neo_cartell')], 'moda'),
        ((36, 39, 50, 50), [OB('Estanteria_neteja'), OB('Estanteria_pa'), OB('Taula_fusta')], 'llar'),
        ((20, 3, 33, 9), None, 'cafe'), ((20, 44, 33, 50), None, 'cafe'),
        ((3, 19, 9, 34), [OB('Estanteria_snacks'), OB('Planta_test')], 'joguines'), ((44, 19, 50, 34), [OB('Estanteria_begudes'), OB('Estanteria_llaunes')], 'quiosc'),
    )
    for (x0, y0, x1, y1), ids, kind in shops:
        house_facing(m, x0, y0, x1, y1, cx, cy, MO('Paret_supermercat'), T('Rajola_supermercat'))
    m.house(22, 22, 30, 30, MO('Paret_cortina_vidre'), T('Marbre'), [(26, 22), (30, 26), (26, 30), (22, 26)])
    for x, y in ((24, 24), (28, 24), (24, 28), (28, 28)): m.obj(x, y, OB('Taulell_blanc'))
    put_chests(m, '26,26,L 4,4,E 49,4,E 4,49,E 49,49,E '
                  '22,4,R 22,49,R 4,21,R 49,32,R 22,19,R 30,33,R '
                  '13,18,C 40,18,C 13,35,C 40,35,C 26,11,C 26,41,C 11,26,C 41,26,C')
    put_items(m, '27,21,2 24,31,1 17,20,0 36,32,0 22,14,3')
    m._unreach = None
    for (x0, y0, x1, y1), ids, kind in shops:
        if ids: shelf_rows(m, x0, y0, x1, y1, ids)
        else:   # cafeteria: taules amb cadires
            for tx in range(x0 + 3, x1 - 2, 4):
                for ty in ((y0 + 3) if y0 < 20 else (y1 - 3),):
                    m.guarded([(tx, ty, OB('Taula_blanca')), (tx - 1, ty, OF('Cadira_oficina_negra_centre')), (tx + 1, ty, OF('Cadira_oficina_negra_centre'))])
    m.bushes(10, (2, 2, 51, 51))
    m.props(16, (2, 2, 51, 51), ids=[OB('Carro_compra'), OB('Planta_test'), OB('Paperera')], group=2)
    # v1.7.1 (Ferran, 5/12): al voltant del centre hi havia massa carrets i setos junts i es tapava el pas.
    # Fora els setos i 3 de cada 4 carrets fins a 20 caselles del centre; la línia de visió es refà amb plantes i papereres soles.
    cart = OB('Carro_compra')
    strip(m, lambda x, y, b: (is_bush(b) or b == cart and (x + y) % 4 != 0) and math.hypot(x - cx, y - cy) < 20)
    fix_los_open(m, 17, 17, 36, 36, [OB('Planta_test'), OB('Paperera')])
    m.fix_los(17, 17, 36, 36, ids=[OB('Planta_test'), OB('Paperera')])
    m.shops(3, 3, 18, 14)
    return m


def palau_gel():
    m = Map('El palau de gel', 'BattleRoyale', 54, 54, 'palau',
            "Un palau de marbre amb fossat glaçat i quatre ponts. Les torres dels racons guarden els cofres; la sala del tron, el millor.", 302)
    t = m.t
    m.border_frame()
    m.texture((1, 1, 52, 52))
    put_spawns(m, '2,10 2,43 51,10 51,43 10,2 43,2 10,51 43,51')
    cx = cy = 26
    for x, y in m.cells(1, 1, 52, 52):
        d = math.hypot(x - cx, y - cy)
        if d < 16.5: m.ground(x, y, T('Marbre')); m.keep[y][x] = True
        elif d < 20: m.ground(x, y, t['water']); m.o[y][x] = None; m.lock[y][x] = True
    for x, y in m.cells(1, 1, 52, 52):
        d = math.hypot(x - cx, y - cy)
        if 15 <= d <= 21 and (abs(y - cy) <= 1 or abs(x - cx) <= 1): deck(m, x, y, x, y, T('Marbre'))
    m.house(19, 19, 33, 33, PA('Castell_blocs'), T('Marbre'), [(26, 19), (33, 26), (26, 33), (19, 26)],
            [(22, 22, PA('Castell_blocs')), (30, 22, PA('Castell_blocs')), (22, 30, PA('Castell_blocs')), (30, 30, PA('Castell_blocs'))])
    for tw in ((3, 3, 10, 10), (43, 3, 50, 10), (3, 43, 10, 50), (43, 43, 50, 50)):
        house_facing(m, *tw, cx, cy, PA('Castell_blocs'), T('Marbre'))
    put_chests(m, '26,26,L 20,20,E 32,20,E 20,32,E 32,32,E '
                  '5,5,R 48,5,R 5,48,R 48,48,R 4,26,R 49,26,R '
                  '16,16,C 37,16,C 16,37,C 37,37,C 26,4,C 26,49,C 12,26,C 41,26,C')
    put_items(m, '24,15,1 29,37,2 15,22,0 38,31,0 26,45,3')
    m._unreach = None
    ice = N('Gel_glacera')
    for sx, sy in ((1, 1), (-1, 1), (1, -1), (-1, -1)):      # jardí de glaç a cada racó: murs en L al voltant de la torre
        def pt(dx, dy): return (cx + sx * (cx - 2 - dx) if sx > 0 else cx - (cx - 2 - dx), cy + sy * (cy - 2 - dy))
        for k in range(5):
            for (dx, dy) in ((13 + k, 6), (13, 6 + k), (6, 13 + k), (6 + k, 13)):
                x = (cx - (cx - 2 - dx)) if sx < 0 else (cx + (cx - 2 - dx))
                y = (cy - (cy - 2 - dy)) if sy < 0 else (cy + (cy - 2 - dy))
                if 1 < x < 52 and 1 < y < 52 and m.o[y][x] is None and not m.lock[y][x] and not is_water(m.g[y][x]): m.guarded([(x, y, ice)])
    m.bushes(14, (2, 2, 51, 51))
    m.props(22, (2, 2, 51, 51), ids=[TR('Roca_gran'), N('Gel_glacera')], group=3)
    # v1.7.1 (Ferran, 5/12): massa pedres al mig. Fora totes les del terra de marbre (la illa del centre); la línia de visió es refà amb glaç sol
    rock = TR('Roca_gran')
    strip(m, lambda x, y, b: b == rock and math.hypot(x - cx, y - cy) < 17)
    fix_los_open(m, 17, 17, 36, 36, [N('Gel_glacera')])
    m.fix_los(17, 17, 36, 36, ids=[N('Gel_glacera'), rock])
    m.shops(3, 3, 18, 14)
    return m


def nau_perduda():
    m = Map('La nau perduda', 'BattleRoyale', 54, 54, 'nau',
            "Una nau a la deriva: pont de comandament, sala de màquines, hangar i criocàmeres. El nucli del reactor, al mig, guarda el millor botí.", 303)
    t = m.t
    m.border_frame()
    m.texture((1, 1, 52, 52))
    put_spawns(m, '2,10 2,43 51,10 51,43 10,2 43,2 10,51 43,51')
    for x, y in ((2, 10), (2, 43), (51, 10), (51, 43), (10, 2), (43, 2), (10, 51), (43, 51)):     # airlocks: bases de les eixides
        for X, Y in m.cells(x - 1, y - 1, x + 1, y + 1):
            if 0 < X < 53 and 0 < Y < 53: m.ground(X, Y, T('Nau_airlock'))
    cx = cy = 26
    wall, panel = NA('casc'), NA('panell')
    # pont de comandament (nord), amb finestres cap a l'espai
    m.house(17, 2, 36, 11, panel, T('Nau_pont'), [(26, 11), (17, 6), (36, 6)])
    for x in range(18, 36): m.o[2][x] = NA('finestra')
    for x in range(20, 34, 2): m.obj(x, 4, OB('Nau_consola'))
    m.obj(26, 3, OB('Nau_consola_cap')); m.obj(23, 8, OB('Nau_consola')); m.obj(29, 8, OB('Nau_consola'))
    # sala de màquines (sud)
    m.house(15, 43, 38, 51, wall, T('Nau_placa_fosca'), [(26, 43), (15, 47), (38, 47)])
    for x, y in m.cells(16, 45, 37, 45): m.ground(x, y, T('Sol_perill'))
    for x, y in m.cells(16, 49, 37, 49): m.ground(x, y, T('Sol_perill'))
    for x in range(18, 37, 3): m.obj(x, 47, OB('Nau_motor'))
    # reactor (centre)
    m.house(19, 19, 34, 34, panel, T('Nau_placa_fosca'), [(26, 19), (34, 26), (26, 34), (19, 26)])
    for x, y in ((22, 22), (31, 22), (22, 31), (31, 31)): m.obj(x, y, OB('Nau_reactor'))
    m.obj(26, 22, OB('Nau_consola')); m.obj(26, 31, OB('Nau_consola'))
    # hangar (oest), criocàmeres i jardí hidropònic (est), quatre cambres als racons
    m.house(3, 17, 13, 36, wall, T('Nau_placa_fosca'), [(13, 26), (8, 17), (8, 36)])
    for x, y in m.cells(5, 24, 11, 29): m.ground(x, y, T('Sol_perill'))
    for x, y in ((5, 21), (7, 21), (5, 33), (7, 33), (10, 20), (10, 33), (11, 22)): m.obj(x, y, OB('Nau_caixa_carrega'))
    m.house(40, 17, 50, 26, wall, T('Nau_pont'), [(40, 21), (45, 26)])
    for y in (19, 21, 23):
        for x in (42, 44, 46, 48): m.obj(x, y, OB('Nau_criopod'))
    m.house(40, 28, 50, 36, wall, T('Linoleum_verd'), [(40, 32), (45, 28)])
    for x, y in ((42, 30), (43, 30), (47, 30), (48, 30), (42, 34), (43, 34), (47, 34), (48, 34)): m.obj(x, y, V('Seto_verd'))
    for rect in ((3, 3, 11, 11), (42, 3, 50, 11), (3, 42, 11, 50), (42, 42, 50, 50)):
        house_facing(m, *rect, cx, cy, wall, T('Nau_placa_fosca'), [(rect[0] + 2, rect[1] + 2, OB('Nau_caixa_carrega')), (rect[2] - 2, rect[3] - 2, OB('Nau_motor'))])
    # mampares (parets baixes) als passadissos
    for x0, x1, y in ((14, 17, 13), (36, 39, 13), (14, 17, 40), (36, 39, 40)): hline(m, x0, x1, y, 'Parets/Nau_panell')
    for x, y0, y1 in ((16, 20, 22), (38, 31, 33)): vline(m, x, y0, y1, 'Parets/Nau_panell')
    put_chests(m, '26,26,L 5,5,E 48,5,E 5,48,E 48,48,E '
                  '20,9,R 33,9,R 20,49,R 33,49,R 5,32,R 48,33,R '
                  '16,15,C 37,15,C 16,38,C 37,38,C 15,26,C 38,26,C 26,15,C 26,39,C')
    put_items(m, '24,16,2 29,38,1 14,22,0 39,31,0 20,14,3')
    m._unreach = None
    m.props(18, (2, 2, 51, 51), ids=[OB('Nau_caixa_carrega'), OB('Nau_criopod')], group=2)
    # v1.7.1 (Ferran, 5/12): no es podia creuar el centre de costat a costat (columna de consoles i caixes). Fora tot el que no són
    # parets ni reactors a la sala del reactor i els passadissos del nord i del sud; la línia de visió es refà amb caixes soles.
    loose = {OB('Nau_caixa_carrega'), OB('Nau_consola'), OB('Nau_criopod')}
    strip(m, lambda x, y, b: b in loose, (20, 12, 33, 41))
    fix_los_open(m, 17, 17, 36, 36, [OB('Nau_caixa_carrega'), OB('Nau_consola')])
    m.fix_los(17, 17, 36, 36, ids=[OB('Nau_caixa_carrega'), OB('Nau_consola')])
    m.shops(3, 3, 18, 14)
    return m


# ================================================================== NEXE (60x40, mirall)
def restaurant():
    m = Map('El restaurant', 'Nexus', 60, 40, 'restaurant',
            "Dos cuines als extrems i una sala plena de taules al mig, amb la barra al centre. Pots passar per la terrassa, pel menjador o pel magatzem.", 311, sym='mirror')
    t = m.t
    m.texture((1, 1, 29, 38))
    team_base(m)
    kw = CU('Paret_cuina_blanca')
    # cuina (x 1..12, y 8..31)
    floor_rect(m, 1, 8, 12, 31, 'Terres/Rajola_cuina_negra')
    for x, y in m.cells(1, 14, 7, 25): m.ground(x, y, t['base']); m.keep[y][x] = True
    for x, y in m.cells(8, 14, 12, 25): m.ground(x, y, T('Rajola_cuina_negra'))
    hline(m, 1, 12, 8, 'Cuina/Paret_cuina_blanca'); hline(m, 1, 12, 31, 'Cuina/Paret_cuina_blanca'); vline(m, 12, 8, 31, 'Cuina/Paret_cuina_blanca')
    for y in (13, 14, 19, 20, 25, 26): put(m, 12, y, None, lock=True)
    for x in (2, 3, 4): put(m, x, 9, 'Cuina/Encimera_granit')
    put(m, 5, 9, 'Cuina/Fogons_encesos_centre'); put(m, 6, 9, 'Cuina/Fogons_apagats_centre'); put(m, 7, 9, 'Cuina/Fogons_encesos_centre')
    for x in (8, 9, 10): put(m, x, 9, 'Cuina/Encimera_marbre')
    put(m, 11, 9, 'Cuina/Nevera_dalt_centre')
    put(m, 2, 30, 'Cuina/Fregadora_centre'); put(m, 3, 30, 'Cuina/Rentadora_centre')
    for x in (4, 5, 6, 7, 8): put(m, x, 30, 'Cuina/Encimera_fusta')
    put(m, 9, 30, 'Cuina/Olla_centre'); put(m, 10, 30, 'Cuina/Cistella_fruita_centre'); put(m, 11, 30, 'Cuina/Nevera_dalt_centre')
    put(m, 9, 12, 'Cuina/Taula_cuina_fusta_centre'); put(m, 10, 12, 'Cuina/Taula_cuina_fusta_centre')
    put(m, 9, 27, 'Cuina/Taula_cuina_fusta_centre'); put(m, 10, 27, 'Cuina/Taula_cuina_fusta_centre')
    put(m, 3, 12, 'Cuina/Olla_centre'); put(m, 3, 27, 'Cuina/Paella_centre')
    # menjador (x 13..29, y 5..34), terrassa (y 1..4) i magatzem (y 35..38)
    floor_rect(m, 13, 1, 29, 4, 'Terres/Fusta_clara'); floor_rect(m, 13, 35, 29, 38, 'Terres/Rajola_cuina')
    floor_rect(m, 1, 1, 12, 7, 'Terres/Fusta_clara'); floor_rect(m, 1, 32, 12, 38, 'Terres/Rajola_cuina')
    for x in range(13, 30):
        if x not in (17, 18, 25, 26): put(m, x, 5, 'Parets/Paret_roig_fosc'); put(m, x, 34, 'Parets/Paret_roig_fosc')
    for x, y in ((17, 5), (18, 5), (25, 5), (26, 5), (17, 34), (18, 34), (25, 34), (26, 34)): m.lock[y][x] = True
    for tx in (16, 20, 24):
        for ty in (9, 13, 26, 30):
            for dx, dy, b in ((0, 0, 'Cuina/Taula_cuina_mantell_centre'), (-1, 0, 'Cuina/Cadira_cuina_centre'), (1, 0, 'Cuina/Cadira_cuina_centre'),
                               (0, -1, 'Cuina/Cadira_cuina_centre'), (0, 1, 'Cuina/Cadira_cuina_centre')):
                put(m, tx + dx, ty + dy, b)
    # barra del centre (queda mirallada: barra de 12 de llarg a l'eix)
    for x in range(24, 30): put(m, x, 19, 'Objectes/Taulell_fusta'); put(m, x, 20, 'Cuina/Encimera_marbre')
    for x in (25, 27, 29): put(m, x, 18, 'Oficina/Cadira_oficina_negra_centre')
    put(m, 24, 21, 'Objectes/Planta_test')
    # terrassa: jardineres; magatzem: caixes i neveres
    for x in range(14, 30, 3): put(m, x, 2, 'Vegetacio/Seto_flors_roses')
    for x in (15, 21, 27): put(m, x, 37, 'Port/Caixa_fusta_centre'); put(m, x + 1, 37, 'Port/Barril_centre')
    put(m, 14, 36, 'Cuina/Nevera_dalt_centre'); put(m, 19, 36, 'Cuina/Nevera_dalt_centre')
    m.chest(22, 19, 'Epic'); m.chest(20, 37, 'Rar')
    m.item(2, 2, 0); m.item(2, 37, 0); m.item(24, 23, 1); m.item(24, 16, 2)
    finish_team(m, bushes=6, props=4, ids=[OB('Planta_test')])
    return m


def laboratori():
    m = Map('El laboratori', 'Nexus', 60, 40, 'lab',
            "Dos laboratoris enfrontats i una cambra de bobines Tesla al mig. Els passadissos de tubs donen cobertura i els prestatges, amagatalls.", 312, sym='mirror')
    t = m.t
    m.texture((1, 1, 29, 38))
    team_base(m)
    lw = LA('Paret_lab_blanca')
    # sala de control de l'equip (x 1..10, y 11..28)
    floor_rect(m, 1, 11, 10, 28, 'Terres/Rajola_lab_blanca')
    for x, y in m.cells(1, 14, 8, 25): m.ground(x, y, t['base'])
    for x, y in m.ellipse(4, 19.5, 3.6, 4.4): m.ground(x, y, t['base'])
    hline(m, 1, 10, 11, 'Laboratori/Paret_lab_blanca'); hline(m, 1, 10, 28, 'Laboratori/Paret_lab_blanca'); vline(m, 10, 11, 28, 'Laboratori/Paret_lab_blanca')
    for y in (15, 16, 23, 24): put(m, 10, y, None, lock=True)
    put(m, 8, 12, 'Laboratori/Cuba_lila'); put(m, 8, 27, 'Laboratori/Cuba_taronja')
    for x, y in ((2, 12), (3, 12), (2, 27), (3, 27)): put(m, x, y, 'Laboratori/Armari_reactius')
    # laboratori nord i sud (x 13..22)
    for (y0, y1) in ((2, 9), (30, 37)):
        m.house(13, y0, 22, y1, lw, T('Rajola_lab_blanca'), [(17, y1 if y0 < 15 else y0), (22, (y0 + y1) // 2)])
        for x, bench in ((15, 'Laboratori/Banc_blanc_esq'), (16, 'Laboratori/Banc_blanc_mig'), (17, 'Laboratori/Banc_blanc_dre')):
            put(m, x, y0 + 2, bench)
        put(m, 20, y0 + 3 if y0 < 15 else y1 - 3, 'Laboratori/Centrifuga_centre'); put(m, 15, y1 - 2 if y0 < 15 else y0 + 2, 'Laboratori/Microscopi_centre')
        put(m, 21, y0 + 1 if y0 < 15 else y1 - 1, 'Laboratori/Tanc_mostra_verd_centre')
    # cambra de les bobines (x 23..29, y 10..29, oberta a l'eix)
    for x, y in m.cells(23, 10, 29, 29): m.ground(x, y, T('Sol_reixa')); m.keep[y][x] = True
    for x, y in m.cells(23, 10, 29, 10): m.ground(x, y, T('Sol_perill'))
    for x, y in m.cells(23, 29, 29, 29): m.ground(x, y, T('Sol_perill'))
    hline(m, 23, 29, 9, 'Laboratori/Paret_lab_metall'); hline(m, 23, 29, 30, 'Laboratori/Paret_lab_metall')
    for x in (26,): m.o[9][x] = None; m.o[30][x] = None; m.lock[9][x] = True; m.lock[30][x] = True
    for x, y in ((24, 12), (24, 27), (28, 14), (28, 25)): put(m, x, y, 'Laboratori/Bobina_tesla_centre')
    put(m, 29, 19, 'Laboratori/Cuba_verda'); put(m, 29, 20, 'Laboratori/Cuba_blava')
    # tubs de cobertura i senyals
    for x in range(14, 20): put(m, x, 14, 'Laboratori/Tuberia_H')
    for x in range(14, 20): put(m, x, 25, 'Laboratori/Tuberia_H')
    put(m, 20, 14, 'Laboratori/Tuberia_creu'); put(m, 20, 25, 'Laboratori/Tuberia_creu')
    for y in range(15, 18): put(m, 20, y, 'Laboratori/Tuberia_V')
    for y in range(22, 25): put(m, 20, y, 'Laboratori/Tuberia_V')
    put(m, 13, 19, 'Laboratori/Senyal_biologic'); put(m, 13, 20, 'Laboratori/Senyal_radioactiu')
    m.path([(11, 19), (22, 19)], 2, T('Sol_perill'))
    m.chest(25, 18, 'Epic'); m.chest(16, 34, 'Rar')
    m.item(1, 1, 0); m.item(1, 38, 0); m.item(27, 22, 1); m.item(27, 17, 2)
    finish_team(m, bushes=3, props=6, ids=[LA('Cuba_verda'), LA('Armari_reactius')])
    return m


# ================================================================== BANDERA (60x40, mirall)
def aparcament():
    m = Map("L'aparcament", 'Flag', 60, 40, 'aparcament',
            "Un aparcament de dues plantes: files de cotxes, pilars de formigó i un carrer ample al mig. Els cotxes donen cobertura i els pilars, més.", 321, sym='mirror')
    t = m.t
    m.texture((1, 1, 29, 38))
    team_base(m, nexus=False)
    for x, y in m.cells(1, 14, 7, 25): m.ground(x, y, t['base']); m.keep[y][x] = True
    # carrer central (y 15..24) amb passos de vianants i línia
    for x, y in m.cells(8, 15, 29, 24): m.ground(x, y, T('Asfalt')); m.keep[y][x] = True
    for x in range(9, 29): m.ground(x, 19, T('Asfalt_linia')); m.ground(x, 20, T('Asfalt_linia'))
    for x, y in m.cells(20, 15, 21, 24): m.ground(x, y, T('Passos_vianants'))
    # zones d'aparcament nord (y 2..12) i sud (y 27..37): cotxes verticals (cap + peus), pilars
    colors = ('blanc', 'blau', 'groc', 'roig')
    rng = m.rng
    for band in ((3, 4), (10, 11), (27, 28), (34, 35)):
        for x in range(10, 29, 3):
            if rng.random() < .22: continue
            c = rng.choice(colors)
            m.obj(x, band[0], 'Moderns/CotxeVertical_' + c + '_cap')
            m.obj(x, band[1], 'Moderns/CotxeVertical_' + c + '_peus')
            m.keep[band[0]][x] = m.keep[band[1]][x] = True
    for x, y in m.cells(8, 1, 29, 37):
        if y in (7, 31) and (x - 8) % 6 == 0: m.obj(x, y, PA('Castell_fosc')); m.keep[y][x] = True
    # cotxes horitzontals (esq + dre) a les vores del carrer
    for x, y, c in ((12, 13, 'roig'), (16, 14, 'blau'), (24, 13, 'groc'), (12, 26, 'blau'), (24, 26, 'roig'), (17, 25, 'blanc')):
        m.obj(x, y, 'Moderns/Cotxe_' + c + '_esq'); m.obj(x + 1, y, 'Moderns/Cotxe_' + c + '_dre')
        m.keep[y][x] = m.keep[y][x + 1] = True
    for y in (13, 26): put(m, 9, y, 'Port/Barana_V')
    m.chest(18, 8, 'Epic'); m.chest(18, 31, 'Rar')
    m.item(2, 3, 0); m.item(2, 36, 0); m.item(26, 19, 1); m.item(14, 7, 3)
    finish_team(m, bushes=5, props=8, ids=[OB('Paperera'), PO('Barril_centre')])
    return m


def hospital():
    m = Map("L'hospital", 'Flag', 60, 40, 'hospital',
            "Plantes, habitacions amb llits, sala d'espera i dos quiròfans amb bandera. Els llits i les cortines tapen, però el passadís és llarg.", 322, sym='mirror')
    t = m.t
    m.texture((1, 1, 29, 38))
    team_base(m, nexus=False)
    for x, y in m.cells(1, 14, 7, 25): m.ground(x, y, t['base']); m.keep[y][x] = True
    hw = MO('Paret_hospital')
    # habitacions amb llits (nord i sud)
    for (y0, y1) in ((2, 11), (28, 37)):
        m.house(10, y0, 21, y1, hw, T('Linoleum_blau'), [(15, y1 if y0 < 15 else y0), (21, (y0 + y1) // 2)])
        for x in (12, 14, 17, 19):
            yy = y0 + 2 if y0 < 15 else y1 - 3
            put(m, x, yy, 'Hospital/Llit_hospital_cap'); put(m, x, yy + 1, 'Hospital/Llit_hospital_peus')
        put(m, 11, y0 + 5 if y0 < 15 else y1 - 5, 'Hospital/Cortina_hospital'); put(m, 20, y0 + 5 if y0 < 15 else y1 - 5, 'Hospital/Gotejador_centre')
    # passadís llarg amb sala d'espera
    for x, y in m.cells(8, 14, 29, 25): m.ground(x, y, T('Rajola_hospital')); m.keep[y][x] = True
    for x in range(8, 30): m.ground(x, 19, T('Passadis_linia')); m.ground(x, 20, T('Passadis_linia'))
    for x, bench in ((12, 'Hospital/Banc_espera_esq'), (13, 'Hospital/Banc_espera_mig'), (14, 'Hospital/Banc_espera_dre')): put(m, x, 16, bench)
    for x, bench in ((12, 'Hospital/Banc_espera_esq'), (13, 'Hospital/Banc_espera_mig'), (14, 'Hospital/Banc_espera_dre')): put(m, x, 23, bench)
    for x, c in ((24, 'Hospital/Mostrador_esq'), (25, 'Hospital/Mostrador_mig'), (26, 'Hospital/Mostrador_mig'), (27, 'Hospital/Mostrador_mig')): put(m, x, 17, c)
    put(m, 28, 17, 'Hospital/Senyal_creu'); put(m, 28, 22, 'Hospital/Armariet_medicaments')
    # quiròfan (a l'eix, dalt i baix): paret als tres costats i obert al mig
    for (y0, y1) in ((2, 11), (28, 37)):
        floor_rect(m, 25, y0, 29, y1, 'Terres/Rajola_quirofan')
        hline(m, 24, 29, y0, 'Hospital/Paret_quirofan'); hline(m, 24, 29, y1, 'Hospital/Paret_quirofan'); vline(m, 24, y0, y1, 'Hospital/Paret_quirofan')
        door_y = y1 if y0 < 15 else y0
        m.o[door_y][27] = None; m.o[door_y][28] = None; m.lock[door_y][27] = m.lock[door_y][28] = True
        ty = (y0 + y1) // 2
        put(m, 29, ty, 'Hospital/Taula_quirurgica_centre'); put(m, 28, ty - 1 if y0 < 15 else ty + 1, 'Hospital/Llum_quirurgic_centre')
        put(m, 26, y0 + 1 if y0 < 15 else y1 - 1, 'Hospital/Monitor_constants_centre')
    m.chest(16, 7, 'Epic'); m.chest(16, 32, 'Rar')
    m.item(3, 3, 0); m.item(3, 36, 0); m.item(26, 22, 1); m.item(9, 20, 3)
    finish_team(m, bushes=4, props=6, ids=[OB('Planta_test'), HO('Carro_medicaments_centre')])
    return m


# ================================================================== 1 CONTRA 1 (33x22, mirall)
def drawn2(name, mode, theme, w, art, seed, info, objs=None, floors=None):
    """Com drawn() de mapes171 però amb símbols propis: objs {símbol: bloc d'objecte}, floors {símbol: bloc de terra}."""
    objs, floors = objs or {}, floors or {}
    rows = art
    half, h = len(rows[0]), len(rows)
    for i, r in enumerate(rows):
        if len(r) != half: raise SystemExit(f'{name}: la fila {i} fa {len(r)} i n\'esperava {half}: {r}')
    if half != (w + 1) // 2: raise SystemExit(f'{name}: mig mapa de {half} per a amplària {w}')
    m = Map(name, mode, w, h, theme, info, seed, sym='mirror')
    t = m.t
    fl = {'.': t['floor'], ',': t['path'], ':': t['indoor'], 'b': t['base'], '=': t['bridge'], '~': t['water']}
    fl.update({k: need(v) for k, v in floors.items()})
    def under(x, y):
        cnt = {}
        for ox, oy in D4:
            yy, xx = y + oy, x + ox
            if 0 <= yy < h and 0 <= xx < half:
                c = rows[yy][xx]
                if c in fl and c != '~': cnt[c] = cnt.get(c, 0) + 1
        return fl[max(cnt, key=cnt.get)] if cnt else t['floor']
    later = []
    for y in range(h):
        for x in range(half):
            c = rows[y][x]
            if c in fl:
                m.g[y][x] = fl[c]
                if c != '.': m.keep[y][x] = True
                if c in '=~': m.lock[y][x] = True
                continue
            m.g[y][x] = under(x, y)
            if c == '#': m.o[y][x] = t['wall'] if (0 < x and 0 < y < h - 1) else t['border']
            elif c == '%': m.o[y][x] = m.rng.choice(t['wall2'])
            elif c == '"': m.o[y][x] = t['bush'][(x + y) % len(t['bush'])]
            elif c == 'o': m.o[y][x] = m.rng.choice(t['props'])
            elif c in objs: m.o[y][x] = need(objs[c])
            else: later.append((x, y, c))
    m.texture((0, 0, half - 1, h - 1))
    for x, y, c in later:
        if c == 'S': m.spawn(x, y, clear=False)
        elif c in '+vde': m.item(x, y, '+vde'.index(c))
        else: raise SystemExit(f'{name}: símbol desconegut «{c}» a {x},{y}')
    m.symmetrize()
    return m


def cuina_duel():
    art = ["#################",
           "#................",
           "#.NFFFN.O.CC.T.T.",
           "#................",
           "#.CC..CC...CCC...",
           "#..W..........T..",
           "#.CC..CC.........",
           "#.......T.T.CCC..",
           "#.......T.T......",
           "#.O.......C.....T",
           "#..S....CC......d",
           "#.O.......C......",
           "#.......T.T......",
           "#.......T.T.CCC..",
           "#.CC..CC.........",
           "#..W..........T..",
           "#.CC..CC...CCC...",
           "#................",
           "#.NFFFN.O.CC.T.T.",
           "#................",
           "#..+.............",
           "#################"]
    objs = {'C': 'Cuina/Encimera_granit', 'F': 'Cuina/Fogons_encesos_centre', 'N': 'Cuina/Nevera_dalt_centre', 'T': 'Cuina/Taula_cuina_fusta_centre',
            'O': 'Cuina/Olla_centre', 'W': 'Cuina/Fregadora_centre'}
    return drawn2('La cuina', 'Duel', 'cuina', 33, art, 331,
                  "Una cuina de restaurant en plena hora punta: fogons, neveres i illes de treball. Dos camins de dalt i de baix i el potenciador al mig.", objs)


def passadis_nau():
    art = ["#################",
           "#hhhh............",
           "#hAh.#########...",
           "#hhh.#mmmm...#...",
           "#....#.......#.K.",
           "#.##.#.#####.#...",
           "#.#..#.#...#.....",
           "#.#.##.#.R.#.###.",
           "#.#....#...#...#.",
           "#.####.#####.#.#.",
           "#..S.........#.#d",
           "#.####.#####.#.#.",
           "#.#....#...#...#.",
           "#.#.##.#.R.#.###.",
           "#.#..#.#...#.....",
           "#.##.#.#####.#...",
           "#....#.......#.K.",
           "#hhh.#mmmm...#...",
           "#hAh.#########...",
           "#hhhh............",
           "#...+............",
           "#################"]
    objs = {'m': 'Objectes/Nau_motor', 'R': 'Objectes/Nau_reactor', 'K': 'Objectes/Nau_consola'}
    floors = {'h': 'Terres/Sol_perill', 'A': 'Terres/Nau_airlock'}
    return drawn2('El passadís de la nau', 'Duel', 'nau', 33, art, 332,
                  "Passadissos metàl·lics al voltant del reactor, amb l'airlock a cada punta. Pots entrar pel passadís ample o per les tubs del costat.", objs, floors)


# ================================================================== validació addicional: cures i camins dels bots
def bot_trap_check(m):
    """Els bots amb la vida plena es queden clavats a menys de 3 caselles d'una cura (PvpBots.Objective): cap cura prop dels seus camins."""
    if m.mode == 'BattleRoyale': return []
    heals = [(x, y) for x, y, k in m.items if k == 0]
    goal = (m.nexus or m.flags)
    if len(goal) < 2: return []
    out = []
    lanes = []
    for f in (.2, .5, .8):
        gy = round((m.h - 1) * f)           # RoundToInt (banker's) com Unity
        sy = m.h - 1 - gy
        lanes.append((m.w // 2 - 2, sy))
    def near_free(p):
        if m.walk(*p, shops=m.shop_cells()): return p
        best = None
        for r in range(1, 7):
            for dx in range(-r, r + 1):
                for dy in range(-r, r + 1):
                    q = (p[0] + dx, p[1] + dy)
                    if m.walk(*q, shops=m.shop_cells()): return q
        return p
    def path(a, b):
        dist = m.bfs([a])
        if b not in dist: return []
        cells, cur = [b], b
        while cur != a:
            x, y = cur
            cur = next((x + ox, y + oy) for ox, oy in D4 if dist.get((x + ox, y + oy), -9) == dist[cur] - 1)
            cells.append(cur)
        return cells
    route = set()
    for s in m.spawns:
        for L in lanes:
            L = near_free(L)
            route.update(path(s, L)); route.update(path(L, goal[1]))
        route.add(s)
    route.update(path(goal[0], goal[0]))
    for hx, hy in heals:
        d = min((math.hypot(hx - x, hy - y) for x, y in route), default=99)
        if d < 4.2: out.append(f'cura {hx},{hy} a {d:.1f} caselles dels camins dels bots (<4,2): s\'hi queden clavats')
        if m.mode == 'Flag' or m.mode == 'Nexus':
            gd = min(math.hypot(hx - gx, hy - gy) for gx, gy in goal)
            if gd < 5: out.append(f'cura {hx},{hy} massa a prop de la base ({gd:.1f})')
    return out


# ================================================================== escriptura
def write_cs173(maps, path):
    L = ['using UnityEngine;', '// GENERAT per Tools/V171/mapes173.py (v1.7.1, 3a tanda: mapes temàtics). Fila 0 = baix del mapa; fa servir Blocks i Alphabet de PvpMaps.g.cs.',
         'public static partial class PvpMaps', '{', '    static readonly Definition[] Extra173 =', '    {']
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


BUILDERS = [centre_comercial, palau_gel, nau_perduda, restaurant, laboratori, aparcament, hospital, cuina_duel, passadis_nau]


def main():
    install = '--install' in sys.argv
    os.makedirs(PREVIEW, exist_ok=True)
    maps, bad = [], 0
    for n, build in enumerate(BUILDERS):
        m = build()
        E, R = validate(m)
        E += bot_trap_check(m)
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
        try: render_tex(m, os.path.join(PREVIEW, f'mapa{num}.png'))
        except Exception as e: print('  (miniatura amb textures no feta: ' + repr(e) + ')'); bad += 0
        maps.append(m)
    outcs = os.path.join(OUT, 'PvpMaps.173.g.cs')
    write_cs173(maps, outcs)
    print(f'\nEscrit out/PvpMaps.173.g.cs ({len(maps)} mapes) · mapes amb errors: {bad}')
    if install:
        if bad: print("NO s'instal·la: hi ha errors"); return 1
        shutil.copyfile(outcs, os.path.join(ASSETS, 'Scripts', 'Pvp', 'PvpMaps.173.g.cs'))
        for n in range(len(maps)):
            shutil.copyfile(os.path.join(PREVIEW, f'mapa{FIRST_THUMB + n}.png'), os.path.join(ASSETS, 'Resources', 'PvpMaps', f'mapa{FIRST_THUMB + n}.png'))
        print('Instal·lat a Assets/Scripts/Pvp i Assets/Resources/PvpMaps')
    return 1 if bad else 0


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    sys.exit(main())
