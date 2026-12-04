using System.Collections.Generic;
using UnityEngine;

// v1.7: barrets nous dibuixats en codi. S'afigen al final de la llista en arrancar el joc: l'asset original
// no es toca. «Turban» i «Copa amb trenes» van al doble de resolució (la canica hi fa 32 px) i es col·loquen
// amb «fit»: quin quadrat del dibuix ha de coincidir amb la canica. Al pilot eren gratis; ara tenen el preu de la seua qualitat.
public static class CosmeticsV170
{
    public const string Sultan = "Sultà", Turban = "Turban", Braids = "Copa amb trenes";

    public static bool WasFreeInPilot(string name) => name == Sultan || name == Turban || name == Braids;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        var db = CosmeticsDatabase.Instance;
        if (db == null || db.hats == null) return;
        var hats = new List<CosmeticsDatabase.Hat>(db.hats);
        if (hats.Exists(h => h != null && h.name == Sultan)) return;
        hats.Add(new CosmeticsDatabase.Hat { name = Sultan, sprite = Paint(Sultan, SultanArt) });
        hats.Add(new CosmeticsDatabase.Hat { name = Turban, sprite = Paint(Turban, TurbanArt), fitX = 7, fitY = 9, fitSize = 32 });
        const int bx = 8, by = 20;
        // Davall de l'ala, les columnes de cada costat són les trenes: van a part per a poder balancejar-les
        System.Func<int, int, int> part = (x, y) => y - by < 6 ? 0 : x - bx <= 3 ? 1 : x - bx >= 28 ? 2 : 0;
        var braids = new CosmeticsDatabase.Hat { name = Braids, sprite = Paint(Braids, BraidsArt), fitX = bx, fitY = by, fitSize = 32 };
        braids.bodySprite = Paint(Braids + " copa", Only(BraidsArt, part, 0));
        braids.danglers = new[]
        {
            Dangle(Braids + " esquerra", Only(BraidsArt, part, 1), new Vector2(bx - 1.5f, by + 6)),
            Dangle(Braids + " dreta", Only(BraidsArt, part, 2), new Vector2(bx + 33.5f, by + 6)),
        };
        hats.Add(braids);
        AddNewHats(hats);
        db.hats = hats.ToArray();
        CosmeticStore.TakeOffUnpaidHats(WasFreeInPilot);

        // Els índexs existents es guarden a les preferències i viatgen per la xarxa.
        var trails = new List<CosmeticsDatabase.Tint>(db.trails);
        foreach (var trail in trails)
        {
            trail.shape = trail.name switch
            {
                "Corall" => TrailShape.Wave,
                "Cosmos" => TrailShape.Helix,
                "Obsidiana" => TrailShape.Shards,
                _ => trail.shape
            };
        }
        trails.Add(new CosmeticsDatabase.Tint
        {
            name = "Segell lunar",
            color = new Color(.76f, .67f, 1f),
            shape = TrailShape.Pulse
        });
        trails.AddRange(new[]
        {
            new CosmeticsDatabase.Tint { name = "Engranatges", color = Hex(228, 165, 87), shape = TrailShape.Gears },
            new CosmeticsDatabase.Tint { name = "Glifs de neó", color = Hex(48, 250, 193), shape = TrailShape.Glyphs },
            new CosmeticsDatabase.Tint { name = "Petjades d'ànec", color = Hex(255, 201, 77), shape = TrailShape.DuckPrints },
            new CosmeticsDatabase.Tint { name = "Planetes de butxaca", color = Hex(180, 145, 255), shape = TrailShape.Planets },
            new CosmeticsDatabase.Tint { name = "Notes de música", color = Hex(255, 126, 185), shape = TrailShape.Notes }
        });
        db.trails = trails.ToArray();
        if (db.skins != null) { MarbleAuras.Register(db); SemeInxoSkin.Register(db); }
    }

    static void AddNewHats(List<CosmeticsDatabase.Hat> hats)
    {
        void Add(string name, params string[] rows) =>
            hats.Add(new CosmeticsDatabase.Hat { name = name, sprite = Paint(name, rows) });

        Add("Gorra de repartidor",
            "....#######.....", "...#ccCCCCc#....", "..#ccCCCwCCc#...",
            "..#cCCCCCCCc#...", ".#dk###########.", "..############..");
        Add("Con de trànsit",
            ".......##.......", "......#jj#......", "......#jJ#......", ".....#jJJj#.....",
            ".....#wllw#.....", "....#jJJJJj#....", "....#jJJJJj#....", "..###kkkkkk###..",
            ".##############.");
        Add("Barret de medusa",
            ".....######.....", "...##bbBBbb##...", "..#bwwbbBBbbw#..", ".#bbbbbBBbbbb#..",
            ".#bbBbbBBbbBb#..", "..##b##bb##b##..", "...#b..##..b#...", "...BB..BB..BB...",
            "....b.......b...");
        Add("Antena parabòlica",
            "..#w.........y..", "..#lw.......#Y..", "...#llw....#....",
            "...#mllww.#.....", "....#mllw#......", ".....####.......", ".......#k#......",
            "......#kKk#.....", "....########....");
        // v1.7.1: redibuixat (forma 2 triada per Ferran): banyes de cérvol ramificades daurades i cara de drac menuda
        Add("Drac de paper",
            "#y#..#y..y#..#y#",
            "#yy#.#yyyy#.#yy#",
            ".#yy##yYYy##yy#.",
            "..#yyyyYYyyyy#..",
            "...##vvVVvv##...",
            "...#vVwkkwVv#...",
            "...#vvvVVvvv#...",
            "...#vv#vv#vv#...",
            "....#vVVVVv#....",
            "....#rwrrwr#....",
            ".....######.....");
        // v1.7.1: kippà d'alta resolució (32 px d'ample = la canica), de cuir blau amb 8 panells cosits, vora de plata i estel de David de plata
        // (foto de referència de Ferran; generada amb Tools/V171/kippa-hd.ps1). «fit»: la canica ocupa 32 x 32 píxels i el barret s'hi enfonsa 4 px.
        hats.Add(new CosmeticsDatabase.Hat { name = "Kippà", sprite = Paint("Kippà", KippaArt), fitX = -12, fitY = 7, fitSize = 56 }); // v1.7.1: tamany de kippa (57 % de la canica, abans 100 %; Ferran: "ya té el tamany bo"): fitX = 16 - F/2, fitY = 16 - .16 * F
    }

    static readonly string[] KippaArt =
    {
        "...........zzzzzzzzzz...........",
        "........zzzMMMMMaaannzzz........",
        "......zzMMMMMnnMaanannnnzz......",
        ".....zMMMNNNNNawaaaaaannnnz.....",
        "....zMMMNNNnNnwasaanaannnnnz....",
        "...zMMMNNNNwwwwwwsssaaannnnnz...",
        "..zMMMMNNNnNwwaaasSnanannnnnnz..",
        "..zMMMMNNNNNwwaaasSaaaannnnnnz..",
        ".zMMMMNNnNNwsssssSSSnanannnnnnz.",
        ".zMMMMNNNNNNNNsaSaaaaaaannnnnnz.",
        ".zMMMMNnNNNnNNaSaaaaanaannnnnnz.",
        ".zMMMMNNNNNNNNaaaaaaaaaannnnnnz.",
        ".zwwwwwwwwwwwwwwwwwwwwwwwwwwwwz.",
        "..zSsSsSsSsSsSsSsSsSsSsSsSsSsz..",
        "...zznnnnnnnnnnnnnnnnnnnnnnzz...",
        ".....zzzzzzzzzzzzzzzzzzzzzz.....",
    };

    // # contorn · Sultà: b/B morat, y/Y daurat, r roig · Turban: w/l/m gris de la tela, d/D estampat
    // k/K/Q negre del gorro i de la copa · r/R cinta roja · h/H/i trena
    static Color Ink(char c)
    {
        switch (c)
        {
            case '#': return Hex(0x14, 0x10, 0x18);
            case 'b': return Hex(0x8c, 0x5c, 0xd6);
            case 'B': return Hex(0x5c, 0x36, 0x9c);
            case 'y': return Hex(0xff, 0xd3, 0x5a);
            case 'Y': return Hex(0xc9, 0x8a, 0x24);
            case 'w': return Hex(0xf2, 0xf2, 0xf4);
            case 'l': return Hex(0xcd, 0xcc, 0xd2);
            case 'm': return Hex(0x9b, 0x9a, 0xa4);
            case 'd': return Hex(0x55, 0x53, 0x5e);
            case 'D': return Hex(0x38, 0x36, 0x3f);
            case 'k': return Hex(0x1f, 0x1d, 0x26);
            case 'K': return Hex(0x46, 0x43, 0x4f);
            case 'Q': return Hex(0x15, 0x13, 0x1b);
            case 'r': return Hex(0xd9, 0x38, 0x44);
            case 'R': return Hex(0xf2, 0x62, 0x6b);
            case 'h': return Hex(0x7a, 0x4c, 0x2c);
            case 'H': return Hex(0x4a, 0x2c, 0x1a);
            case 'i': return Hex(0xa5, 0x6c, 0x40);
            case 'c': return Hex(0x19, 0x81, 0x9c);
            case 'C': return Hex(0x3f, 0xca, 0xe2);
            case 'j': return Hex(0xc7, 0x4b, 0x27);
            case 'J': return Hex(0xff, 0x87, 0x38);
            case 'v': return Hex(0x28, 0x84, 0x54);
            case 'V': return Hex(0x70, 0xdf, 0x83);
            case 'n': return Hex(0x14, 0x24, 0x6e); // kippà: blau marí de la vora
            case 'N': return Hex(0x1f, 0x56, 0xc9); // kippà: blau elèctric
            case 'M': return Hex(0x4a, 0x8a, 0xf0); // kippà: llum del vellut
            case 'a': return Hex(0x2a, 0x5c, 0xb8); // kippà: cuir blau
            case 'z': return Hex(0x0a, 0x10, 0x30); // kippà: contorn
            case 's': return Hex(0xd0, 0xd4, 0xde); // kippà: plata
            case 'S': return Hex(0x9b, 0xa1, 0xb4); // kippà: plata a l'ombra
            default: return Color.clear;
        }
    }

    static Color Hex(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);

    static readonly string[] SultanArt =
    {
        "......####......",
        "....##bbbb##....",
        "...#bbbbBBbb#...",
        "..#bbBBbbbbBB#..",
        ".#BBbbbyybbbbb#.",
        ".#bbbbyrryBBbb#.",
        "#bbBBbbyybbbBBb#",
        "#BBbbbbbbBBbbbb#",
        ".##############.",
    };

    // Mocador estampat fent de caputxa, gorro negre davant, volta al coll i punta amb serrells
    static readonly string[] TurbanArt =
    {
        "..............................................",
        "..............................................",
        "..............................................",
        ".................###########..................",
        "..............###ddlldllldll###...............",
        ".............#Dlldllldlllllddll##.............",
        "...........##DllllllmmmDDmldllldl#............",
        "..........#lmmlllmmDDmmDmmmmmlllld##..........",
        ".........#lmDllDDmwmwwwwwwwwmDDlldll#.........",
        "........#llDllmDwwwwwwmwwmmwwmmmllllm#........",
        ".......#llmDmmmwwmmKkkKkkKkwwwwmDmldDm#.......",
        "......#llmmlmDmwwkkKkkKkkKkkKwwmmmldmm#.......",
        ".....#lllDDmmmwwKkkKkkKkkKkkKkwmwmmmmDD#......",
        ".....#dlmDmmwwwkKkkKkkKkkKkkKkkwwmDmmDmm#.....",
        "....#dllmmmwmwkKkKkKkKkKkKkKkKkKwmwmmmmm#.....",
        "....#llDDmwmwKkKkKkKkKkKkKkKkKkKkwwwmmmDD#....",
        "...#dllDmmwm######################wmDmmDm#....",
        "...#llmmmmww#....................#wmmmmmm#....",
        "...#llmmmmm#......................#wwDDmmD#...",
        "..#llDDmmmw#......................#wwDmmmD#...",
        "..#lmDlmmww#......................#wwmmmmm#...",
        "..#lmmlDDww#......................#wwmmDDm#...",
        "..#DDmmDww#........................#mwmDmm#...",
        "..#Dmmmmww#........................#wwmmmm#...",
        "..#mmmmmwm#........................#wmDmmD#...",
        "..#mmDDmwm#........................#wmmmmD#...",
        "..#mmDmmmww#......................#wwmmmmm#...",
        "...#mmmDDww#......................#wwmmDDm#...",
        "...#Dmmdmww#......................#mmmmDmm#...",
        "..#Dmmmlmww#......................#mwmmmm#....",
        ".#mmmmmlmDmw#....................#wwmDDmm#....",
        ".#DmmwwllDww#....................#mwwwwwld#...",
        ".#mmldmwlmmwm#..................#mwwwmdlldl#..",
        "#Dmmldllwmmmww#............#####wmmlldlllll#..",
        ".#mDlllllwwDwww#.......####wwmwwwmlllllldll#..",
        ".#mDmmmDdlwmwmmw#######wwmwwwmlllllddlldlll#..",
        ".#mmmwmDmmmmmwwwwwmwwmwwwllllllddlldllldlll#..",
        "..#mwwwwwwDmmDDmmmwwwllllllddlldllllllllmDD#..",
        "...#mddlwmwwwmwmmmmmDmlddlldllllllmmmDDmmD#...",
        "....#dllldlllwwmmwwDmmmDmmlmmmDmmDDmmdlll#....",
        ".....#lllll#lmdwllmlllll#DDmmDmlldllllll#.....",
        "......##dll#lmwwllmlddll#mwwmDmmmmmDdll#......",
        "........#mm#lDwwdDmldlll#lwwwwwmmmmDm##.......",
        ".........##lDlwwdmmlllld#llddllmwww##.........",
        "..........#lDlwwlmddlldl#lldllll###...........",
        "..........#lmlmdlmdllldll#######..............",
        "..........#dmwmllmlllllld#....................",
        ".........#dmlwwlmmllddlld#....................",
        ".........#lmlmwlDDlldllll#....................",
        ".........#lmdwwlDlllllldl#....................",
        ".........#lmdwllmlddlldll#....................",
        "........#lmlwwddmldllldll#....................",
        "........#lDdwwdmmllllllld#....................",
        "........#lDlwwlmmlllddlld#....................",
        ".........#l#l#l#l#l#l#l#l#....................",
        ".........#m#l#m#l#m#l#m#l#....................",
        "..........##m###m###m###m#....................",
        "............#...#...#...#.....................",
    };

    // Barret de copa ample amb dos trenes que baixen pels costats de la canica
    static readonly string[] BraidsArt =
    {
        "................................................",
        ".............######################.............",
        "............#KKKKKKKKKKKKKKKKKKKKKK#............",
        "............#kkkKKKkkkkkkkkkkkkQQQQ#............",
        "............#kkkKKKkkkkkkkkkkkkQQQQ#............",
        "............#kkkKKKkkkkkkkkkkkkQQQQ#............",
        "............#kkkKKKkkkkkkkkkkkkQQQQ#............",
        "............#kkkKKKkkkkkkkkkkkkQQQQ#............",
        "............#kkkKKKkkkkkkkkkkkkQQQQ#............",
        "............#kkkKKKkkkkkkkkkkkkQQQQ#............",
        "............#kkkKKKkkkkkkkkkkkkQQQQ#............",
        "............#kkkKKKkkkkkkkkkkkkQQQQ#............",
        "............#kkkKKKkkkkkkkkkkkkQQQQ#............",
        "............#kkkKKKkkkkkkkkkkkkQQQQ#............",
        "............#kkkKKKkkkkkkkkkkkkQQQQ#............",
        "............#kkkKKKkkkkkkkkkkkkQQQQ#............",
        "............#RRRRRRRRRRRRRRRRRRRRRR#............",
        "............#rrrrrrrrrrrrrrrrrrrrrr#............",
        "............#rrrrrrrrrrrrrrrrrrrrrr#............",
        "............#rrrrrrrrrrrrrrrrrrrrrr#............",
        "............#kkkKKKkkkkkkkkkkkkQQQQ#............",
        "......#######kkkKKKkkkkkkkkkkkkQQQQ#######......",
        "....##KKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKKK##....",
        "...#kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk#...",
        "...#kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk#...",
        "....##QQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQ##....",
        "...#iiihh##############################iiihh#...",
        "...#iihhh#............................#iihhh#...",
        "...#ihhhH#............................#ihhhH#...",
        "...#hhhHH#............................#hhhHH#...",
        "....#hHH#..............................#hHH#....",
        "...#hhiii#............................#hhiii#...",
        "...#hhhii#............................#hhhii#...",
        "...#Hhhhi#............................#Hhhhi#...",
        "...#HHhhh#............................#HHhhh#...",
        "....#HHh#..............................#HHh#....",
        "...#iiihh#............................#iiihh#...",
        "...#iihhh#............................#iihhh#...",
        "...#ihhhH#............................#ihhhH#...",
        "...#hhhHH#............................#hhhHH#...",
        "....#hHH#..............................#hHH#....",
        "...#hhiii#............................#hhiii#...",
        "...#hhhii#............................#hhhii#...",
        "...#Hhhhi#............................#Hhhhi#...",
        "...#HHhhh#............................#HHhhh#...",
        "...#HHh##..............................##HHh#...",
        "..#iiihh#..............................#iiihh#..",
        "..#iihhh#..............................#iihhh#..",
        "..#ihhhH#..............................#ihhhH#..",
        "..#hhhHH#..............................#hhhHH#..",
        "..##hHH#................................#hHH##..",
        ".#hhiii#................................#hhiii#.",
        ".#yyyyy#................................#yyyyy#.",
        ".#YYYYY#................................#YYYYY#.",
        "..#hhh#..................................#hhh#..",
        "..#HhH#..................................#HhH#..",
    };

    static string[] Only(string[] rows, System.Func<int, int, int> part, int wanted)
    {
        var result = new string[rows.Length];
        for (int y = 0; y < rows.Length; y++)
        {
            var line = rows[y].ToCharArray();
            for (int x = 0; x < line.Length; x++) if (part(x, y) != wanted) line[x] = '.';
            result[y] = new string(line);
        }
        return result;
    }

    // El mateix dibuix, amb el pivot al punt per on penja
    static CosmeticsDatabase.Dangler Dangle(string name, string[] rows, Vector2 pivot)
    {
        var whole = Paint(name, rows);
        var normalized = new Vector2(pivot.x / whole.rect.width, 1f - pivot.y / whole.rect.height);
        var sprite = Sprite.Create(whole.texture, whole.rect, normalized, 16f);
        sprite.name = whole.name;
        return new CosmeticsDatabase.Dangler { sprite = sprite, pivot = pivot };
    }

    static Sprite Paint(string name, string[] rows)
    {
        int width = 0;
        foreach (var row in rows) width = Mathf.Max(width, row.Length);
        var texture = new Texture2D(width, rows.Length, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name };
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < width; x++)
                texture.SetPixel(x, rows.Length - 1 - y, x < rows[y].Length ? Ink(rows[y][x]) : Color.clear);
        texture.Apply();
        var sprite = Sprite.Create(texture, new Rect(0, 0, width, rows.Length), Vector2.one * .5f, 16f);
        sprite.name = "Barret170_" + name.Replace(" ", "_");
        return sprite;
    }
}
