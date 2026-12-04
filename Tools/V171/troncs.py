# Opcions per a refer Tronc_caigut (esquerra, ha de ser RECTANGULAR) i Tronc_caigut_cap (dreta, amb l'anell).
# Cada opcio es la mateixa base amb uns quants pixels canviats. Eixida: troncs/opcions.png, troncs/LEGENDA.txt i troncs/L01.png ... R12.png (16x16).
import copy, os
from pngio import read_png, write_png

SRC = '../../Assets/Resources/Pixel/Blocs/'
OUT = 'troncs/'
orig_l = read_png(SRC + 'Tronc_caigut.png')[2]
orig_r = read_png(SRC + 'Tronc_caigut_cap.png')[2]

# ---------------------------------------------------------------- esquerra: tronc RECTANGULAR (files 3..12)
PAL_L = {'A': (90, 58, 32), 'B': (138, 90, 48), 'C': (60, 36, 18), 'D': (122, 82, 48), 'E': (106, 68, 38),
         'F': (46, 28, 14), 'G': (74, 46, 24), 'H': (58, 36, 18)}
BASE_L = [
    "AAAAAAAAAAAAAAAA",
    "BBBCCCBBBBBBBBBB",
    "DCCCCCDDDDDDCCCD",
    "EEEEEEEEEBFCEEEE",
    "EEEEEEEEEFFECCCE",
    "EEEEEEEEEEEEEEEE",
    "EEEEEEEEECCCEEEE",
    "AACCCAAAAAAAAAAA",
    "GGGGGGGGGGGGGGGG",
    "HHHHHHHHHHHHHHHH",
]
CLEAN = [(x, 3, 'E') for x in (9, 10, 11)] + [(x, 4, 'E') for x in (9, 10, 11)]   # lleva el nus original

def edit(grid, changes):
    g = [list(r) for r in grid]
    for (x, y, c) in changes: g[y][x] = c
    return [''.join(r) for r in g]

L = [
    ("Base: la de sempre, ara rectangular", []),
    ("Sense nusos, fibres llargues", CLEAN + [(x, 1, 'C') for x in (2, 3, 4, 5, 6)] + [(x, 2, 'D') for x in range(3, 9)] + [(x, 3, 'F') for x in range(3, 7)]),
    ("Un nus gran a l'esquerra", CLEAN + [(3, 3, 'F'), (4, 3, 'F'), (2, 4, 'F'), (3, 4, 'F'), (4, 4, 'F'), (5, 4, 'F'), (3, 5, 'F'), (4, 5, 'F'), (3, 2, 'C'), (4, 2, 'C')]),
    ("Un nus gran a la dreta", CLEAN + [(11, 3, 'F'), (12, 3, 'F'), (10, 4, 'F'), (11, 4, 'F'), (12, 4, 'F'), (13, 4, 'F'), (11, 5, 'F'), (12, 5, 'F'), (11, 2, 'C'), (12, 2, 'C')]),
    ("Dos nusos xicotets", CLEAN + [(3, 3, 'F'), (4, 3, 'F'), (3, 4, 'F'), (11, 4, 'F'), (12, 4, 'F'), (12, 5, 'F')]),
    ("Capcals foscos als dos caps", [(0, y, 'C') for y in range(1, 9)] + [(15, y, 'C') for y in range(1, 9)] + [(1, y, 'G') for y in range(2, 8)] + [(14, y, 'G') for y in range(2, 8)]),
    ("Capcals clars (tronc tallat)", [(0, y, 'B') for y in range(1, 9)] + [(15, y, 'B') for y in range(1, 9)] + [(1, y, 'D') for y in range(2, 8)] + [(14, y, 'D') for y in range(2, 8)]),
    ("Esquerdes verticals", CLEAN + [(5, y, 'C') for y in (2, 3, 4)] + [(10, y, 'C') for y in (4, 5, 6, 7)]),
    ("Fibres en diagonal", CLEAN + [(x, y, 'D') for (x, y) in ((2, 5), (3, 4), (4, 3), (8, 6), (9, 5), (10, 4), (13, 5), (14, 4))]),
    ("Vora de dalt molt clara", [(x, 0, 'B') for x in range(16)] + [(x, 1, 'D') for x in range(16)] + [(x, 7, 'C') for x in range(16)]),
    ("Segments (troncs apilats)", CLEAN + [(5, y, 'C') for y in range(1, 8)] + [(10, y, 'C') for y in range(1, 8)]),
    ("Rugos: pixels clars i foscos escampats", CLEAN + [(2, 3, 'D'), (6, 4, 'D'), (13, 3, 'D'), (4, 5, 'C'), (8, 4, 'C'), (14, 5, 'D'), (7, 6, 'D'), (1, 6, 'C'), (12, 6, 'C')]),
]

def left_pixels(grid):
    px = [[(0, 0, 0, 0)] * 16 for _ in range(16)]
    for ry, row in enumerate(grid):
        for x, c in enumerate(row): px[3 + ry][x] = PAL_L[c] + (255,)
    for y in (13, 14):                                   # l'ombra, igual que l'original
        for x in range(16): px[y][x] = orig_l[y][x]
    return px

# ---------------------------------------------------------------- dreta: l'original amb uns pocs pixels canviats
COL = {'a': (90, 58, 32), 'k': (60, 36, 18), 'c': (201, 154, 98), 'd': (138, 90, 48), 'e': (176, 127, 72),
       'f': (122, 82, 48), 'g': (106, 68, 38), 'h': (74, 46, 24), 'i': (58, 36, 18), '.': None}
R = [
    ("Base: l'actual", []),
    ("Centre de l'anell clar", [(2, 7, 'c'), (2, 8, 'c'), (3, 7, 'c'), (3, 8, 'c'), (2, 6, 'e'), (2, 9, 'e')]),
    ("Anell amb un nus al mig", [(2, 7, 'k'), (2, 8, 'k'), (3, 7, 'e'), (3, 8, 'e')]),
    ("Dos anells (mes anys)", [(2, 7, 'k'), (2, 8, 'k'), (1, 6, 'e'), (1, 7, 'e'), (1, 8, 'e'), (1, 9, 'e'), (3, 6, 'e'), (3, 9, 'e'), (2, 5, 'c'), (2, 10, 'c')]),
    ("Anell descentrat cap amunt", [(2, 7, 'e'), (2, 8, 'e'), (2, 9, 'e'), (2, 6, 'c'), (3, 6, 'c'), (1, 6, 'c')]),
    ("Esquerda a l'anell", [(2, 6, 'k'), (2, 7, 'k'), (2, 8, 'k'), (2, 9, 'k'), (3, 8, 'e')]),
    ("Extrem dret recte (rectangular)", [(15, 4, 'd'), (15, 10, 'a'), (15, 11, 'h'), (14, 3, 'a'), (15, 3, 'a')]),
    ("Extrem dret amb xicotet xamfra", [(15, 4, '.'), (15, 10, '.')]),
    ("Nus a la dreta", [(9, 7, 'k'), (10, 7, 'k'), (11, 7, 'k'), (10, 8, 'h'), (11, 6, 'f')]),
    ("Fibres clares a dalt", [(x, 6, 'f') for x in range(6, 12)] + [(x, 5, 'd') for x in (8, 9, 10, 11, 12)]),
    ("Escorca marcada", [(7, 8, 'k'), (8, 8, 'k'), (9, 8, 'h'), (12, 7, 'k'), (13, 7, 'k'), (6, 9, 'h'), (11, 9, 'h'), (14, 8, 'h')]),
    ("Vora clara dalt i anell brillant", [(x, 4, 'd') for x in range(5, 15)] + [(5, 5, 'f'), (6, 5, 'f'), (2, 5, 'c')]),
]

def right_pixels(changes):
    px = copy.deepcopy(orig_r)
    for (x, y, c) in changes: px[y][x] = (0, 0, 0, 0) if COL[c] is None else COL[c] + (255,)
    return px

# ---------------------------------------------------------------- full de comparacio
FONT = {'L': ["1..", "1..", "1..", "1..", "111"], 'R': ["11.", "1.1", "11.", "1.1", "1.1"], '0': ["111", "1.1", "1.1", "1.1", "111"],
        '1': [".1.", "11.", ".1.", ".1.", "111"], '2': ["111", "..1", "111", "1..", "111"], '3': ["111", "..1", "111", "..1", "111"],
        '4': ["1.1", "1.1", "111", "..1", "..1"], '5': ["111", "1..", "111", "..1", "111"], '6': ["111", "1..", "111", "1.1", "111"],
        '7': ["111", "..1", "..1", "..1", "..1"], '8': ["111", "1.1", "111", "1.1", "111"], '9': ["111", "1.1", "111", "..1", "111"]}
BG = (14, 28, 40, 255); CELL = (26, 52, 70, 255); S = 8

def draw_text(canvas, x, y, text, scale=4, color=(255, 214, 90, 255)):
    for ch in text:
        for ry, row in enumerate(FONT[ch]):
            for rx, v in enumerate(row):
                if v == '1':
                    for dy in range(scale):
                        for dx in range(scale): canvas[y + ry * scale + dy][x + rx * scale + dx] = color
        x += 4 * scale

def blit(canvas, x0, y0, px):
    for y in range(16):
        for x in range(16):
            r, g, b, a = px[y][x]
            k = a / 255.0
            col = (int(CELL[0] * (1 - k) + r * k), int(CELL[1] * (1 - k) + g * k), int(CELL[2] * (1 - k) + b * k), 255)
            for dy in range(S):
                for dx in range(S): canvas[y0 + y * S + dy][x0 + x * S + dx] = col

os.makedirs(OUT, exist_ok=True)
options_l = [left_pixels(edit(BASE_L, ch)) for (_, ch) in L]
options_r = [right_pixels(ch) for (_, ch) in R]
for i, px in enumerate(options_l, 1): write_png(f'{OUT}L{i:02d}.png', 16, 16, px)
for i, px in enumerate(options_r, 1): write_png(f'{OUT}R{i:02d}.png', 16, 16, px)

cols, rows, cw, chh = 4, 3, 16 * S + 24, 16 * S + 56
W = 2 * cols * cw + 60; H = rows * chh + 30
canvas = [[BG] * W for _ in range(H)]
for block, (opts, tag) in enumerate(((options_l, 'L'), (options_r, 'R'))):
    for i, px in enumerate(opts):
        cx = 20 + block * (cols * cw + 20) + (i % cols) * cw; cy = 15 + (i // cols) * chh
        for y in range(16 * S + 8):
            for x in range(16 * S + 8): canvas[cy + 30 + y][cx + x] = CELL
        blit(canvas, cx + 4, cy + 34, px)
        draw_text(canvas, cx, cy + 4, tag + str(i + 1), 4)
write_png(OUT + 'opcions.png', W, H, canvas)
with open(OUT + 'LLEGENDA.txt', 'w', encoding='utf-8') as f:
    for i, (n, _) in enumerate(L, 1): f.write(f'L{i}: {n}\n')
    for i, (n, _) in enumerate(R, 1): f.write(f'R{i}: {n}\n')
print(W, H, len(L), len(R))
