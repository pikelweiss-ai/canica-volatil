# Esbossos de kippà (barret jueu) per a ensenyar a Ferran abans de posar-la al joc. No toca el joc.
from hatview import sheet
A = ["................", ".....######.....", "...##kkKKkk##...", "..#kkKKKKKkkk#..", "..#kKkkkkkkKk#..", "...##########..."]
B = ["................", ".....######.....", "...##ccCCcc##...", "..#ccCCwwCCcc#..", "..#cCCwCCwCCc#..", "..#ccCCwwCCcc#..", "...##########..."]
C = ["................", ".....######.....", "...##rryyrr##...", "..#ccvvrrvvcc#..", "..#yyccVVccyy#..", "..#rrvvyyvvrr#..", "...##########..."]
D = ["................", ".....######.....", "...##wwllww##...", "..#wwllwwllww#..", "..#llwwwwwwll#..", "...##########..."]
sheet(r"out/kippa-opcions.png", [A, B, C, D], S=18)
print("ok")
