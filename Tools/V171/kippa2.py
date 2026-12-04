from hatview import sheet
A = [".....######.....", "...##wwwwwl##...", "..#wwwwwwwwwwl#.", "..#wwwwyywwwwl#.", "..#CcCcCcCcCcl#.", "..##############"]
# versions amb simetria exacta (16 columnes)
V1 = [
 ".....######.....",
 "...##wwwwwl##...",
 "..#wwwwwwwwwwl#.",
 "..#wwwwyywwwwl#.",
 "..#CcCcCcCcCcl#.",
 "...############.",
]
V2 = [
 ".....######.....",
 "...##wwwwwl##...",
 "..#wwwwyywwwwl#.",
 "..#wwwyYYywwwl#.",
 "..#CcCcyyCcCcl#.",
 "...############.",
]
V3 = [
 "......####......",
 "....##wwwwl##...",
 "...#wwwyywwwl#..",
 "..#wwwyYYywwwl#.",
 "..#wwwwyywwwwl#.",
 "..#CcCcCcCcCcl#.",
 "...############.",
]
sheet(r"out/kippa-opcions2.png", [V1, V2, V3], S=22)
print("ok")
