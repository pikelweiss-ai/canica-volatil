import json
from hatview import INK
from pngio import write_png
def fix(a, w=16): return [r.ljust(w, '.')[:w] for r in a]
OPT = {}
# (substituïts més avall)
# 1 · de perfil, mirant a la dreta
OPT[1] = ["....#y#.........", "...#yYy#........", "..#rRr#yy###....", ".#rRrr#vvVvv##..", "#rrRr#vVvvvvvv#.", "#rr#vvvvvwkvvvv#", ".##vvVvvvvvvvvV#", "..#vvvvvvvvvv#v#", "..#vVvvv#v#vvv#.", "...#vvvvvvvvvv#.", "....##.#rwrwr#..", ".........######."]
# 2 · banyes de cérvol ramificades i cara menuda
OPT[2] = ["#y#..#y..y#..#y#", "#yy#.#yyyy#.#yy#", ".#yy##yYYy##yy#.", "..#yyyyYYyyyy#..", "...##vvVVvv##...", "...#vVwkkwVv#...", "...#vvvVVvvv#...", "...#vv#vv#vv#...", "....#vVVVVv#....", "....#rwrrwr#....", ".....######....."]
# 3 · dragonet assegut amb ales
OPT[3] = ["#..............#", "#v#....##....#v#", "#vv#..#vv#..#vv#", ".#vV#.#vV#.#Vv#.", ".#vvV#wkvv#Vvv#.", "..#vvV#vvv#vv#..", "...#vvvVVvvv#...", "...#vVwvvVwv#...", "....#vvvvvv#.##.", ".....#rwwr#.#v#.", "......####..##.."]
# 4 · cresta dorsal de punxes (corona)
OPT[4] = ["...#...#..#.#...", "..#V#.#V##V#V#..", "..#vV#vVvvVvV#..", ".#vvvvvvvvvvvv#.", "#vvVvvvVVvvvVvv#", "#vVvvvvvvvvvvVv#", "#vv#kk#vv#kk#vv#", ".####yy####yy###", ".......yy......."]
# 5 · cara ampla amb ventalls laterals
OPT[5] = ["................", "..#y#......#y#..", ".#yYy##vv##yYy#.", "#V#yy#vVVv#yy#V#", "#VV#vvvvvvvv#VV#", "#vVVvwkvvkwvVVv#", ".#vvvvvVVvvvvv#.", "..#vvv#vv#vvv#..", "...#vvvVVvvv#...", "....#rwrrwr#....", ".....########..."]
# 6 · origami: cap angulós amb carasses planes
OPT[6] = ["......#yy#......", ".....#yVVy#.....", "....#vVVVVv#....", "...#vVvvvvVv#...", "..#vvvwkkwvvv#..", ".#vVvvvvvvvvVv#.", ".#vvVvvVVvvVvv#.", "..#vvVvvvvVvv#..", "...#vvvVVvvv#...", "....#vvrrvv#....", ".....#vrrv#.....", "......####......"]
# 7 · fanalet de festa amb borles
OPT[7] = ["....#y#..#y#....", "...#rRr####rRr#.", "...#rr#vVVv#rr#.", "....##vvVVvv##..", "...#vVvvvvvvVv#.", "..#vVwkvvvvkwVv#", "..#vvvvvVVvvvvv#", "...#vvvvvvvvvv#.", "..yy#vvVVVVvv#yy", ".yY.#rwrrrrwr#.Yy", "yY...########..Y"]
# 8 · serp ondulant (cos de llarg a llarg, cap a la dreta)
OPT[8] = ["................", "..##........##..", ".#vv#..##..#vv#.", "#vVvv##vv##vvVv#", "#vvvVvvVVvvVvvv#", ".#vv##vvvv##vv#.", "..##..#vv#...#y#", "..........#vwk##", "..........#vvv#.", "...........#rr#.", "............##.."]
# 9 · drac occidental: banyes tombades cap enrere i flames
OPT[9] = ["......#JJ#......", ".....#JjjJ#.....", "..#..#JJJJ#..#..", ".#y#.#rJJr#.#y#.", "#yYy##vVVv##yYy#", "#yy#vvvvvvvv#yy#", ".##vwkvvvvkwv##.", "...#vvvVVvvv#...", "...#vvv##vvv#...", "....#vvvvvv#....", ".....#rwwr#.....", "......####......"]
# 10 · fent foc cap amunt (boca oberta)
OPT[10] = ["..#.#..#J#..#.#.", "..#J#.#JjJ#.#J#.", "...#JJ#JJ#JJ#...", "....#vv####vv#..", "...#vVvJJJJvVv#.", "..#vvwkJrrJkwvv#", "..#vVvvJrrJvvVv#", "..#vvvvvJJvvvvv#", "...#vvVVVVVVvv#.", "....#v#v##v#v#..", ".....##.##.##..."]
# 11 · collaret de punxes i cara de calavera de drac
OPT[11] = ["..#..#..##..#..#.", ".#V#.#V#vv#V#.#V#"[:16], ".#vV##vVvvVv##Vv#", ".#vvvvvvvvvvvvv#."[:16], "#vVvwwvvvvwwvVv#", "#vvvwkvvvvkwvvv#", ".#vvvvvvvvvvvv#.", ".#vVv#v##v#vVv#.", "..#vvvvvvvvvv#..", "...#wvwvvwvw#...", "....########...."]
# 12 · dos caps de drac xicotets
OPT[12] = ["..#y#........#y#", ".#yYy#......#yYy#"[:16], ".#vvv#..##..#vvv#"[:16], "#vVwkv#vVVv#vkwVv"[:16], "#vvvvv#vvvv#vvvv#"[:16], ".#vvV#.#vv#.#Vvv#"[:16], "..#rr#..##..#rr#.", "...##..........##"]

OPT[3] = ["#..............#", "##............##", "#v#..#y##y#..#v#", "#vv#.#vVVv#.#vv#", ".#vv#vwkkwv#vv#.", ".#vvV#vvvv#Vvv#.", "..#vv#vVVv#vv#..", "...##.#rr#.##...", "......####......"]
OPT[8] = ["..#R#R#RR#R#R#..", ".#RrRrRRRRrRrR#.", "#RrR#vvvvvv#RrR#", "#RrvvVvvvvVvvrR#", "#RvvwwkvvkwwvvR#", "#RrvvvvVVvvvvrR#", ".#Rrvv#vv#vvrR#.", ".#RrvvvVVvvvrR#.", "..#RrrwrrwrrR#..", "...##########..."]
OPT[10] = [".....######.....", "....#vVvvVv#....", "....#v#vv#v#....", "....#vvvvvv#....", "...#vvwkkwvv#...", "..#vvvvvvvvvv#..", ".#yy#vvVVvv#yy#.", "#yY#.#vvvv#.#Yy#", ".##..#rrrr#..##.", "......####......"]
OPT[12] = ["..#y#......#y#..", ".#yYy######yYy#.", ".#yyvvVVVVvvyy#.", "..#vvwkvvkwvv#..", "..#vvvvVVvvvv#..", ".y#vv#vvvv#vv#y.", ".y.#vvVVVVvv#.y.", "y...#rwrrwr#...y", "y....######....y", ".y...........y..", ".y...........y.."]
for k in OPT: OPT[k] = fix(OPT[k])
H = 12; S = 11; cols = 4; rows = 3; cw = 16 * S + 16; chh = 12 * S + 44
W = cols * cw + 8; Ht = rows * chh + 8
img = [[(26, 52, 70, 255)] * W for _ in range(Ht)]
FONT = {'0':["111","1.1","1.1","1.1","111"],'1':[".1.","11.",".1.",".1.","111"],'2':["111","..1","111","1..","111"],'3':["111","..1","111","..1","111"],'4':["1.1","1.1","111","..1","..1"],'5':["111","1..","111","..1","111"],'6':["111","1..","111","1.1","111"],'7':["111","..1","..1","..1","..1"],'8':["111","1.1","111","1.1","111"],'9':["111","1.1","111","..1","111"]}
for n in range(1, 13):
    art = OPT[n]; ox = 8 + ((n - 1) % cols) * cw; oy = 8 + ((n - 1) // cols) * chh
    for y in range(12 * S + 8):
        for x in range(16 * S + 8): img[oy + 30 + y][ox + x] = (40, 76, 98, 255)
    for y, row in enumerate(art):
        for x, c in enumerate(row):
            if c in INK:
                for dy in range(S):
                    for dx in range(S): img[oy + 34 + y * S + dy][ox + 4 + x * S + dx] = INK[c] + (255,)
    tx = ox
    for ch in str(n):
        for ry, row in enumerate(FONT[ch]):
            for rx, v in enumerate(row):
                if v == '1':
                    for dy in range(4):
                        for dx in range(4): img[oy + 4 + ry * 4 + dy][tx + rx * 4 + dx] = (255, 214, 90, 255)
        tx += 16
write_png('troncs/drac_formes.png', W, Ht, img)
json.dump({str(k): v for k, v in OPT.items()}, open('troncs/drac_formes.json', 'w'))
print('ok')
