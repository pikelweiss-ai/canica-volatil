using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// v1.7: el Creador nou. No guarda res ni toca les preferències.  -canicaBot creator170
public partial class NetBot
{
    static Rect ScreenRect(RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    IEnumerator Creator170()
    {
        yield return WaitFor(() => Scene == "MainMenu", 20, "menú principal");
        if (failed) yield break;
        ClickButton("JUGAR");
        yield return WaitFor(() => FindFirstObjectByType<MapSelectUI>() != null, 5, "selector de partida");
        if (failed) yield break;
        var card = FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.gameObject.name == "Mapa Creador");
        if (!Expect(card != null, "targeta del Creador")) yield break;
        card.onClick.Invoke();
        yield return WaitFor(() => Scene == "Creador" && FindFirstObjectByType<MapEditor>() != null, 8, "el Creador s'obri");
        if (failed) yield break;
        yield return new WaitForSecondsRealtime(.8f);
        var editor = FindFirstObjectByType<MapEditor>();
        var cancel = FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.gameObject.name == "Boto CANCEL·LAR");
        if (cancel != null) cancel.onClick.Invoke(); // la pregunta de recuperar la còpia automàtica
        yield return null;
        yield return Shot("creador");

        // Cap botó en tapa un altre (els de la llista de blocs van dins d'una llista que es desplaça)
        var buttons = FindObjectsByType<Button>(FindObjectsSortMode.None)
            .Where(b => b.gameObject.name.StartsWith("Boto ") && b.gameObject.activeInHierarchy).Select(b => (b.gameObject.name, rect: ScreenRect((RectTransform)b.transform))).ToList();
        var clashes = new List<string>();
        for (int i = 0; i < buttons.Count; i++)
            for (int j = i + 1; j < buttons.Count; j++)
            {
                Rect a = buttons[i].rect, b = buttons[j].rect;
                float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
                if (w > 1f && h > 1f) clashes.Add(buttons[i].name + " / " + buttons[j].name);
            }
        if (!Expect(clashes.Count == 0, buttons.Count + " botons sense tapar-se" + (clashes.Count > 0 ? ": " + string.Join(" · ", clashes.Take(8)) : ""))) yield break;
        var icons = FindObjectsByType<Image>(FindObjectsSortMode.None).Count(i => i.gameObject.name == "Icona" && i.transform.parent.name.StartsWith("Boto "));
        if (!Expect(icons >= 36, icons + " botons amb icona")) yield break;
        if (!Expect(buttons.Where(b => b.name.Contains("KIT ")).All(b => GameObject.Find(b.name).transform.Find("Icona") == null), "els kits no porten icona")) yield break;

        Button Named(string name) => FindObjectsByType<Button>(FindObjectsSortMode.None).First(b => b.gameObject.name == "Boto " + name);
        bool Gold(string name) => ((Color)Named(name).GetComponent<Image>().color - (Color)UIKit.Gold).maxColorComponent < .02f && Mathf.Abs(Named(name).GetComponent<Image>().color.b - UIKit.Gold.b) < .02f;

        // L'eina triada es veu i la pista canvia amb el pas
        Named("RECTANGLE").onClick.Invoke();
        yield return null; yield return null;
        if (!Expect(Gold("RECTANGLE") && !Gold("PINTAR") && editor.CurrentHint().StartsWith("RECTANGLE"), "l'eina triada es marca en daurat · pista: " + editor.CurrentHint())) yield break;
        Named("JUGADOR").onClick.Invoke();
        yield return null; yield return null;
        if (!Expect(Gold("JUGADOR") && !Gold("RECTANGLE"), "en posar objectes es marca JUGADOR i no cap eina de pintar")) yield break;

        // La mateixa mida màxima de casella en un mapa menut i en un de gran
        var width = FindObjectsByType<TMP_InputField>(FindObjectsSortMode.None).First(f => f.gameObject.name == "Camp An.");
        var height = FindObjectsByType<TMP_InputField>(FindObjectsSortMode.None).First(f => f.gameObject.name == "Camp Alt.");
        var sizes = new List<float>();
        foreach (int side in new[] { 16, 64, 32 })
        {
            width.text = side.ToString(); height.text = side.ToString(); Named("NOU MAPA").onClick.Invoke();
            yield return null; yield return null;
            Vector2 middle = new Vector2(Screen.width * .55f, Screen.height * .35f);
            for (int i = 0; i < 60; i++) editor.ZoomForTest(1f, middle);
            sizes.Add(editor.CellOnScreenForTest);
            Named("CENTRAR").onClick.Invoke();
        }
        if (!Expect(sizes.All(v => Mathf.Abs(v - MapEditor.MaxCellOnScreen) < .5f),
            "zoom màxim igual en 16×16, 64×64 i 32×32: caselles de " + string.Join(", ", sizes.Select(v => v.ToString("0.0"))))) yield break;
        Named("CENTRAR").onClick.Invoke();

        // Selector de capa: un bloc sencer, paret o terra; un objecte, només objecte
        bool Can(string name) => Named(name).interactable;
        Button Tile(string id) => FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.gameObject.name == "Bloc " + id);
        Button Cell0(int x, int y) => FindObjectsByType<Button>(FindObjectsSortMode.None).First(b => b.gameObject.name == "Cel·la " + x + "," + y);
        if (!Expect(Tile("Terres/Formigo") != null && Tile("Natura/Roca_cova_1") != null && Tile("Troncs/Soca") != null, "la graella de la paleta té tots els blocs")) yield break;
        Named("PINTAR").onClick.Invoke();
        Tile("Terres/Formigo").onClick.Invoke();
        yield return null; yield return null;
        if (!Expect(Can("PARET") && Can("TERRA") && !Can("OBJECTE"), "un terra sencer: paret o terra")) yield break;
        Named("PARET").onClick.Invoke(); Cell0(4, 4).onClick.Invoke();
        yield return null;
        Named("TERRA").onClick.Invoke(); Cell0(5, 4).onClick.Invoke();
        yield return null;
        Tile("Natura/Roca_cova_1").onClick.Invoke(); yield return null;
        Named("TERRA").onClick.Invoke(); Cell0(6, 4).onClick.Invoke();
        yield return null;
        var data = editor.MapForTest;
        bool asWall = data.layers.objects.Any(c => c.x == 4 && c.y == 4 && c.mode == MapCell.Wall) && !MapPlaytest.CellIsPassable(data, 4, 4);
        bool asFloor = data.layers.ground.Any(c => c.x == 5 && c.y == 4 && c.mode == MapCell.AsBlock) && MapPlaytest.CellIsPassable(data, 5, 4);
        bool rockFloor = data.layers.ground.Any(c => c.x == 6 && c.y == 4 && c.mode == MapCell.Floor) && MapPlaytest.CellIsPassable(data, 6, 4);
        if (!Expect(asWall && asFloor && rockFloor, "formigó com a paret (para) i com a terra · roca de paret posada com a terra (es trepitja): " + asWall + " " + asFloor + " " + rockFloor)) yield break;
        if (!Expect(MapShare160.Encode(data, out var code, out _) && MapShare160.Decode(code, out var back, out _) && back.layers.objects.Any(c => c.x == 4 && c.y == 4 && c.mode == MapCell.Wall),
            "el codi per a compartir guarda si és paret o terra")) yield break;
        Tile("Troncs/Soca").onClick.Invoke(); yield return null; yield return null;
        if (!Expect(!Can("PARET") && !Can("TERRA") && Can("OBJECTE"), "una soca és un objecte: només objecte")) yield break;
        // El desplegable de famílies
        int everything = FindObjectsByType<Button>(FindObjectsSortMode.None).Count(b => b.gameObject.name.StartsWith("Bloc "));
        Named("FAMÍLIA").onClick.Invoke(); yield return null;
        var family = FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.gameObject.name == "Família Port");
        if (!Expect(family != null, "el desplegable de famílies s'obri")) yield break;
        family.onClick.Invoke(); yield return null; yield return null;
        var shownTiles = FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b => b.gameObject.name.StartsWith("Bloc ")).ToArray();
        if (!Expect(shownTiles.Length > 0 && shownTiles.Length < everything && shownTiles.All(b => b.gameObject.name.StartsWith("Bloc Port/")), "filtra per família: " + shownTiles.Length + " de " + everything)) yield break;
        yield return Shot("creador-paleta");

        // Pintar amb un bloc i esborrar-lo amb el camí del clic dret
        var row = FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.gameObject.name.StartsWith("Bloc "));
        if (!Expect(row != null, "la paleta té blocs")) yield break;
        row.onClick.Invoke();
        Named("PINTAR").onClick.Invoke();
        yield return null;
        Button Cell(int x, int y) => FindObjectsByType<Button>(FindObjectsSortMode.None).First(b => b.gameObject.name == "Cel·la " + x + "," + y);
        int Filled(int x, int y) => Cell(x, y).transform.childCount;
        Cell(3, 3).onClick.Invoke();
        yield return null;
        int painted = Filled(3, 3);
        editor.EraseCells(new[] { new Vector2Int(3, 3) });
        yield return null; yield return null;
        if (!Expect(painted > 0 && Filled(3, 3) == 0 && Gold("PINTAR"), "el clic dret esborra i continues amb PINTAR")) yield break;
        yield return Shot("creador-eines");
        Pass();
    }
}
