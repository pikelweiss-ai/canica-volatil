from hatview import sheet
K = [
 ".....######.....",
 "...##NMnnMN##...",
 "..#NMNNnnNNMN#..",
 "..#wlwaleelwl#..".replace("e","a"),
 "..#nn######nn#..",
 "..#wa......aw#..",
 "..###......###..",
]
# banda de plata amb estrelles blaves (fila 4) i vora marí
K[3] = "..#lwawwaawwal#.."[:16]
for r in K: print(len(r), r)
sheet(r"out/kippa-final.png", [K], S=26)
