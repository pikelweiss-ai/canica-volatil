# -*- coding: utf-8 -*-
# Blocs nous per als mapes temàtics de l'Alpha 1.7.1 (3a tanda): la nau espacial + terres passables copiats d'altres famílies.
# Escriu PNG de 16x16 a ArtNou_v1.4/Blocs/<família>/ (la font que llig BlockCatalogBuilder, que crea els .asset i el catàleg en el build).
# NO toca cap bloc existent: només crea fitxers nous (si ja existeixen amb el mateix contingut, no fa res).
# Ús: py Tools/V171/blocs173.py
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import pngio

ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
SRC = os.path.join(ROOT, 'ArtNou_v1.4', 'Blocs')

def hexc(s, a=255):
    s = s.lstrip('#'); return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), a)

class Img:
    def __init__(s, fill=None):
        s.px = [[hexc(fill) if fill else (0, 0, 0, 0) for _ in range(16)] for _ in range(16)]
    def p(s, x, y, c, a=255):
        if 0 <= x < 16 and 0 <= y < 16: s.px[y][x] = hexc(c, a) if isinstance(c, str) else c
    def rect(s, x0, y0, x1, y1, c, a=255):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): s.p(x, y, c, a)
    def frame(s, x0, y0, x1, y1, c):
        for x in range(x0, x1 + 1): s.p(x, y0, c); s.p(x, y1, c)
        for y in range(y0, y1 + 1): s.p(x0, y, c); s.p(x1, y, c)
    def shadow(s, x0, x1, y):
        for x in range(x0, x1 + 1):
            if s.px[y][x][3] == 0: s.p(x, y, '000000', 80)

# ------------------------------------------------------------------ terres de la nau
def nau_placa():
    i = Img('#4a525e')
    i.frame(0, 0, 15, 15, '#353a42'); i.rect(1, 1, 14, 1, '#5a626e'); i.rect(1, 1, 1, 14, '#5a626e')
    i.rect(4, 4, 11, 11, '#525a66'); i.frame(4, 4, 11, 11, '#454c57')
    for x, y in ((2, 2), (13, 2), (2, 13), (13, 13)): i.p(x, y, '#8a94a2')
    return i

def nau_placa_fosca():
    i = Img('#2d3139')
    i.frame(0, 0, 15, 15, '#1c1f25'); i.rect(1, 1, 14, 1, '#383d46'); i.rect(1, 1, 1, 14, '#383d46')
    i.rect(7, 3, 8, 12, '#262a31'); i.rect(3, 7, 12, 8, '#262a31')
    for x, y in ((2, 2), (13, 2), (2, 13), (13, 13)): i.p(x, y, '#5a626e')
    return i

def nau_pont():
    i = Img('#1f2a3d')
    for k in (0, 8): i.rect(k, 0, k, 15, '#2c3b57'); i.rect(0, k, 15, k, '#2c3b57')
    for x, y in ((3, 3), (11, 3), (3, 11), (11, 11)): i.p(x, y, '#4a90d8')
    i.p(4, 4, '#7ab4f0'); i.p(12, 12, '#7ab4f0')
    return i

def nau_airlock():
    i = Img('#2a2e36')
    for y in range(16):
        for x in range(16):
            if x < 3 or x > 12 or y < 3 or y > 12:
                i.p(x, y, '#f2c020' if ((x + y) // 3) % 2 == 0 else '#2a2e36')
    i.rect(5, 5, 10, 10, '#3a3f47'); i.frame(5, 5, 10, 10, '#16191e'); i.rect(7, 7, 8, 8, '#d83a3a')
    return i

def escala_mecanica():
    i = Img('#6c7480')
    for y in range(16):
        c = '#9aa3b0' if y % 4 in (0, 1) else '#6c7480'
        i.rect(2, y, 13, y, c)
        if y % 4 == 3: i.rect(2, y, 13, y, '#3a3f47')
    i.rect(0, 0, 1, 15, '#2a2e36'); i.rect(14, 0, 15, 15, '#2a2e36')
    for y in range(0, 16, 4): i.p(0, y, '#f2c020'); i.p(15, y, '#f2c020')
    return i

# ------------------------------------------------------------------ parets de la nau
def nau_casc():
    i = Img('#2f343c')
    i.rect(0, 0, 15, 0, '#4a525e'); i.rect(0, 15, 15, 15, '#16191e')
    i.rect(0, 7, 15, 8, '#16191e'); i.rect(0, 6, 15, 6, '#3a3f47')
    for x, y in ((2, 3), (13, 3), (2, 11), (13, 11)): i.p(x, y, '#6c7480')
    i.rect(7, 1, 8, 5, '#383d46'); i.rect(7, 9, 8, 14, '#383d46')
    return i

def nau_panell():
    i = Img('#3a3f47')
    i.frame(0, 0, 15, 15, '#16191e'); i.rect(1, 1, 14, 1, '#4a525e')
    i.rect(2, 5, 13, 10, '#16191e')
    for k, x in enumerate(range(3, 13, 3)): i.rect(x, 6, x + 1, 9, ('#3ae0d8', '#7ab4f0', '#3ae08a')[k % 3])
    i.p(2, 2, '#8a94a2'); i.p(13, 2, '#8a94a2'); i.p(2, 13, '#8a94a2'); i.p(13, 13, '#8a94a2')
    return i

def nau_finestra():
    i = Img('#0a0f24')
    for x, y in ((3, 3), (11, 5), (6, 10), (13, 12), (2, 12), (9, 2)): i.p(x, y, '#ffffff')
    for x, y in ((5, 6), (12, 9), (7, 4)): i.p(x, y, '#9ac8ff')
    for k in range(5): i.p(2 + k, 8 - k, '#1c2a52')   # reflex
    i.frame(0, 0, 15, 15, '#4a525e'); i.frame(1, 1, 14, 14, '#16191e'); i.frame(2, 2, 13, 13, '#2a3a66')
    i.rect(0, 0, 15, 0, '#6c7480'); i.p(0, 0, '#8a94a2')
    return i

# ------------------------------------------------------------------ objectes de la nau (fons transparent)
def nau_consola():
    i = Img()
    i.rect(1, 6, 14, 13, '#4a525e'); i.frame(1, 6, 14, 13, '#16191e')
    i.rect(2, 7, 13, 10, '#0a1830')
    for x in range(3, 13): i.p(x, 9 - (x * 7 % 3), '#4a90d8')
    i.p(4, 8, '#3ae0d8'); i.p(10, 8, '#3ae08a')
    for x, c in ((3, '#f2c020'), (5, '#d83a3a'), (7, '#3ae08a'), (9, '#f2c020'), (11, '#7ab4f0')): i.p(x, 12, c)
    i.shadow(1, 14, 14)
    return i

def nau_consola_cap():
    i = Img()
    i.rect(2, 1, 13, 8, '#2a2e36'); i.frame(2, 1, 13, 8, '#16191e')
    i.rect(3, 2, 12, 7, '#06182c')
    for x in range(3, 13): i.p(x, 5 + ((x * 5) % 3) - 1, '#3ae0d8')
    i.rect(4, 3, 5, 3, '#7ab4f0'); i.rect(9, 3, 11, 3, '#3ae08a')
    i.rect(1, 9, 14, 13, '#4a525e'); i.frame(1, 9, 14, 13, '#16191e')
    i.rect(2, 10, 13, 10, '#6c7480')
    for x, c in ((3, '#f2c020'), (5, '#d83a3a'), (7, '#3ae08a'), (9, '#7ab4f0'), (11, '#f2c020')): i.p(x, 12, c)
    i.shadow(1, 14, 14)
    return i

def nau_reactor():
    i = Img()
    cx, cy = 7.5, 7.5
    for y in range(16):
        for x in range(16):
            d = ((x - cx) ** 2 + (y - cy) ** 2) ** .5
            if d <= 6.6: i.p(x, y, '#2a2e36')
            if d <= 6.0: i.p(x, y, '#6c7480')
            if d <= 5.0: i.p(x, y, '#3a3f47')
            if d <= 3.9: i.p(x, y, '#0e8a86')
            if d <= 2.8: i.p(x, y, '#3ae0d8')
            if d <= 1.4: i.p(x, y, '#e8ffff')
    for x, y in ((3, 3), (12, 3), (3, 12), (12, 12)): i.p(x, y, '#f2c020')
    i.shadow(4, 11, 15)
    return i

def nau_motor():
    i = Img()
    i.rect(1, 2, 14, 13, '#4a525e'); i.frame(1, 2, 14, 13, '#16191e')
    i.rect(2, 3, 13, 3, '#6c7480')
    for x in (3, 7, 11):
        i.rect(x, 5, x + 2, 10, '#1c1f25'); i.rect(x + 1, 6, x + 1, 9, '#f28020'); i.p(x + 1, 7, '#ffe070')
    i.rect(2, 12, 13, 12, '#2a2e36')
    i.shadow(1, 14, 14)
    return i

def nau_caixa_carrega():
    i = Img()
    i.rect(1, 3, 14, 13, '#5a7d9a'); i.frame(1, 3, 14, 13, '#2a4258')
    i.rect(2, 4, 13, 4, '#7a9db8'); i.rect(6, 3, 6, 13, '#3a5570'); i.rect(9, 3, 9, 13, '#3a5570')
    for k in range(4): i.p(2 + k, 11 - k % 2, '#f2c020')
    i.rect(10, 6, 13, 8, '#e8eef6'); i.p(11, 7, '#d83a3a')
    i.shadow(1, 14, 14)
    return i

def nau_criopod():
    i = Img()
    i.rect(4, 1, 11, 14, '#4a525e'); i.frame(4, 1, 11, 14, '#16191e')
    i.rect(5, 2, 10, 11, '#9ac8ff'); i.rect(6, 3, 9, 10, '#4a90d8'); i.rect(6, 3, 6, 7, '#bfe0ff')
    i.rect(6, 12, 9, 13, '#2a2e36'); i.p(7, 12, '#3ae08a'); i.p(8, 12, '#d83a3a')
    i.rect(7, 6, 8, 8, '#e8d0b0')
    i.shadow(4, 11, 15)
    return i

NEW = {
    'Terres/Nau_placa': nau_placa, 'Terres/Nau_placa_fosca': nau_placa_fosca, 'Terres/Nau_pont': nau_pont,
    'Terres/Nau_airlock': nau_airlock, 'Terres/Escala_mecanica': escala_mecanica,
    'Parets/Nau_casc': nau_casc, 'Parets/Nau_panell': nau_panell, 'Parets/Nau_finestra': nau_finestra,
    'Objectes/Nau_consola': nau_consola, 'Objectes/Nau_consola_cap': nau_consola_cap, 'Objectes/Nau_reactor': nau_reactor,
    'Objectes/Nau_motor': nau_motor, 'Objectes/Nau_caixa_carrega': nau_caixa_carrega, 'Objectes/Nau_criopod': nau_criopod,
}

# Terres passables = còpia del dibuix d'un bloc d'una altra família (només la família «Terres» és caminable). (origen, destí)
COPIES = {
    'Terres/Terrazzo': 'Moderns/Terrazzo',
    'Terres/Moqueta_oficina': 'Moderns/Moqueta_oficina',
    'Terres/Linoleum_verd': 'Moderns/Linoleum_verd',
    'Terres/Rajola_cuina_negra': 'Cuina/Rajola_cuina_negra',
    'Terres/Rajola_cuina': 'Moderns/Rajola_cuina',
    'Terres/Rajola_hospital': 'Moderns/Rajola_hospital',
    'Terres/Rajola_quirofan': 'Hospital/Rajola_quirofan',
    'Terres/Linoleum_blau': 'Hospital/Linoleum_blau',
    'Terres/Passadis_linia': 'Hospital/Passadis_linia',
    'Terres/Rajola_lab_blanca': 'Laboratori/Rajola_lab_blanca',
    'Terres/Sol_epoxi': 'Laboratori/Sol_epoxi',
    'Terres/Sol_reixa': 'Laboratori/Sol_reixa',
    'Terres/Sol_perill': 'Laboratori/Sol_perill',
    'Terres/Nau_reixa': 'Metall/Reixa_metall',
    'Terres/Nau_antilliscant': 'Metall/Antilliscant_fosc',
}

def write(rel, px):
    path = os.path.join(SRC, rel + '.png')
    os.makedirs(os.path.dirname(path), exist_ok=True)
    if os.path.exists(path):
        w, h, old = pngio.read_png(path)
        if old == px: return 'igual'
    pngio.write_png(path, 16, 16, px)
    return 'escrit'

def main():
    n = 0
    for rel, fn in NEW.items():
        r = write(rel, fn().px); n += r == 'escrit'; print(f'{rel}: {r}')
    for dest, src in COPIES.items():
        w, h, px = pngio.read_png(os.path.join(SRC, src + '.png'))
        assert (w, h) == (16, 16), src
        r = write(dest, px); n += r == 'escrit'; print(f'{dest} (còpia de {src}): {r}')
    print(f'{n} PNG escrits a ArtNou_v1.4/Blocs')

if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    main()
