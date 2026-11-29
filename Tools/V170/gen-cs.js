// Escriu Assets/Scripts/Cosmetics/CosmeticsV170.cs amb els dibuixos generats per hats.js
const fs = require('fs');
const art = JSON.parse(fs.readFileSync(__dirname + '/barrets.json', 'utf8'));
const file = 'C:/Users/Usuario/Documents/Unity/Canica Alpha/Builds/V162V2-worktree/Assets/Scripts/Cosmetics/CosmeticsV170.cs';
const block = (name, rows) => `    static readonly string[] ${name} =\n    {\n${rows.map(r => `        "${r}",`).join('\n')}\n    };\n`;
const sultan = [
  '......####......', '....##bbbb##....', '...#bbbbBBbb#...', '..#bbBBbbbbBB#..', '.#BBbbbyybbbbb#.',
  '.#bbbbyrryBBbb#.', '#bbBBbbyybbbBBb#', '#BBbbbbbbBBbbbb#', '.##############.'];
const code = `using System.Collections.Generic;
using UnityEngine;

// v1.7: barrets nous dibuixats en codi. S'afigen al final de la llista en arrancar el joc: l'asset original
// no es toca. «Turban» i «Copa amb trenes» van al doble de resolució (la canica hi fa 32 px) i es col·loquen
// amb «fit»: quin quadrat del dibuix ha de coincidir amb la canica. En el pilot són gratuïts.
public static class CosmeticsV170
{
    public const string Sultan = "Sultà", Turban = "Turban", Braids = "Copa amb trenes";

    public static bool IsPilotHat(string name) => name == Sultan || name == Turban || name == Braids;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        var db = CosmeticsDatabase.Instance;
        if (db == null || db.hats == null) return;
        var hats = new List<CosmeticsDatabase.Hat>(db.hats);
        if (hats.Exists(h => h != null && h.name == Sultan)) return;
        hats.Add(new CosmeticsDatabase.Hat { name = Sultan, sprite = Paint(Sultan, SultanArt) });
        hats.Add(new CosmeticsDatabase.Hat { name = Turban, sprite = Paint(Turban, TurbanArt), fitX = ${art.turban.fx}, fitY = ${art.turban.fy}, fitSize = 32 });
        const int bx = ${art.braids.fx}, by = ${art.braids.fy};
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
        db.hats = hats.ToArray();
    }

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
            default: return Color.clear;
        }
    }

    static Color Hex(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);

${block('SultanArt', sultan)}
    // Mocador estampat fent de caputxa, gorro negre davant, volta al coll i punta amb serrells
${block('TurbanArt', art.turban.rows)}
    // Barret de copa ample amb dos trenes que baixen pels costats de la canica
${block('BraidsArt', art.braids.rows)}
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
`;
fs.writeFileSync(file, code.replace(/\n/g, '\r\n'), 'utf8');
console.log('CosmeticsV170.cs escrit: Turban ' + art.turban.rows[0].length + 'x' + art.turban.rows.length + ', trenes ' + art.braids.rows[0].length + 'x' + art.braids.rows.length);
