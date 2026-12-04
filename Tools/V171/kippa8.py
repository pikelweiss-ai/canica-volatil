from hatview import sheet
K = [
 ".....nnnnnn.....",
 "...nnNMnnMNnn...",
 "..nNMNNnnNNMNn..",
 "..nlwawwwwawln..",
 "..nnnnnnnnnnnn..",
 "..nwa......awn..",
 "..nnn......nnn..",
]
for r in K: assert len(r)==16, r
sheet(r"out/kippa-final.png", [K], S=26)
