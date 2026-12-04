using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed partial class MapEditor : MonoBehaviour
{
    enum EditTool { Paint, Erase, Fill, Rectangle, Line, Eyedropper, Copy, Paste, RotatePlaced, FlipPlaced, ClearZone }
    enum EditLayer { Ground, Objects, Overlay }
    enum PlaceMode { Blocks, Player, Enemy, Chest, Goal, Merchant }
    MapData map;
    BlockData selected;
    Transform grid, palette, uiRoot, mapListPanel;
    RectTransform palettePanel, paletteMoveHandle;
    TMP_InputField nameField, mapWidthField, mapHeightField, searchField;
    TMP_InputField sharePathField;
    TMP_Text status, enemyChoiceLabel, chestChoiceLabel, layerLabel;
    RectTransform helpPanel;
    GameObject[] enemyChoices = System.Array.Empty<GameObject>();
    int enemyChoiceIndex;
    ChestRarity[] chestChoices = { ChestRarity.Comu, ChestRarity.PocComu, ChestRarity.Rar, ChestRarity.Epic, ChestRarity.Llegendari }; // el verd = PocComu
    int chestChoiceIndex;
    int rotation;
    bool flip, eraseMode;
    bool filledRectangle;
    EditTool tool;
    EditLayer layer;
    PlaceMode placeMode;
    Vector2Int? dragStart;
    bool deferGridRedraw;
    MapLayers clipboard;
    bool dirty;
    bool gridVisible = true, hitboxesVisible;
    int paletteMode;
    bool[] layerVisible = { true, true, true };
    float autosaveAt;
    string currentSavedName;
    bool mousePainting;
    Vector2Int? lastDragCell, suppressGridClick;
    Vector2 middlePanPosition;
    RectTransform promptPanel;
    TMP_Text promptText;
    System.Action pendingConfirm;
    sealed class Snapshot { public MapCell[] ground, objects, overlay; public MapSpawn[] spawns; public MapChest[] chests; public MapGoal goal; }
    struct MultipartPart { public BlockData block; public Vector2Int offset; }
    readonly Stack<Snapshot> undo = new Stack<Snapshot>();
    readonly Stack<Snapshot> redo = new Stack<Snapshot>();
    internal bool GridVisibleForTest => gridVisible;
    internal bool HitboxesVisibleForTest => hitboxesVisible;
    internal Vector2Int MapSizeForTest => new Vector2Int(map.width, map.height);
    internal RectTransform PaletteMoveHandleForTest => paletteMoveHandle;
    internal Vector2 PalettePositionForTest => palettePanel != null ? palettePanel.anchoredPosition : Vector2.zero;
    internal void MovePaletteForTest(Vector2 position) => SetPalettePosition(position);
    internal bool IsPointerOverMapGridForTest(Vector2 screenPosition) => IsPointOverMapGrid(screenPosition);
    internal Vector2 GridCenterScreenPositionForTest => RectTransformUtility.WorldToScreenPoint(null,
        grid.TransformPoint(new Vector3(-150 + (map.width - 1) * Mathf.Min(650f / map.width, 540f / map.height) * .5f,
            130 - (map.height - 1) * Mathf.Min(650f / map.width, 540f / map.height) * .5f, 0)));

    void Update()
    {
        bool typing = EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null && EventSystem.current.currentSelectedGameObject.GetComponent<TMP_InputField>() != null;
        if (!typing)
        {
            if (Input.GetKeyDown(KeyCode.R)) rotation = (rotation + 1) % 4;
            if (Input.GetKeyDown(KeyCode.F)) flip = !flip;
            if (Input.GetKeyDown(KeyCode.E)) eraseMode = !eraseMode;
            if (Input.GetKeyDown(KeyCode.Z) && Input.GetKey(KeyCode.LeftControl)) Undo();
            if (Input.GetKeyDown(KeyCode.Y) && Input.GetKey(KeyCode.LeftControl)) Redo();
            if (Input.GetKeyDown(KeyCode.S) && Input.GetKey(KeyCode.LeftControl)) Save();
            if (Input.GetKeyDown(KeyCode.F1)) ToggleHelp();
        }
        UpdateToolbar();
        if (layerLabel != null)
        {
            string layerText = "CAPA: " + LayerName(EffectiveLayer()) + (eraseMode ? "  ·  ESBORRANT (E)" : "");
            if (layerLabel.text != layerText) layerLabel.text = layerText;
        }
        if (Time.unscaledTime >= autosaveAt)
        {
            autosaveAt = Time.unscaledTime + 60f;
            if (dirty) { MapStore.Save(map, "__autosave", out _); status.text = "Còpia automàtica guardada."; }
        }
        if (!typing && grid != null && EventSystem.current != null)
        {
            if (Input.GetMouseButtonDown(0))
            {
                bool overPaletteHandle = paletteMoveHandle != null && RectTransformUtility.RectangleContainsScreenPoint(paletteMoveHandle, Input.mousePosition, null);
                mousePainting = !overPaletteHandle;
                lastDragCell = null;
            }
            if (mousePainting && Input.GetMouseButton(0) && placeMode == PlaceMode.Blocks && (tool == EditTool.Paint || tool == EditTool.Erase) &&
                CellUnderPointer(out var next) && (!lastDragCell.HasValue || lastDragCell.Value != next))
            {
                suppressGridClick = next;
                deferGridRedraw = true;
                try
                {
                    foreach (var point in lastDragCell.HasValue ? TraceLine(lastDragCell.Value, next).Skip(1) : new[] { next })
                        Paint(point.x, point.y);
                }
                finally { deferGridRedraw = false; }
                DrawGrid();
                lastDragCell = next;
            }
            UpdateRightErase();
            if (Input.GetMouseButtonUp(0)) { mousePainting = false; lastDragCell = null; }
        }
        if (!typing && grid != null)
        {
            Vector3 pan = Vector3.zero;
            if (Input.GetKey(KeyCode.A)) pan.x += 5; if (Input.GetKey(KeyCode.D)) pan.x -= 5;
            if (Input.GetKey(KeyCode.W)) pan.y -= 5; if (Input.GetKey(KeyCode.S)) pan.y += 5;
            grid.localPosition += pan;
            float zoom = Mathf.Abs(Input.mouseScrollDelta.y) > .01f && WheelBelongsToGrid() ? Input.mouseScrollDelta.y : 0f;
            if (zoom != 0f) ZoomGrid(zoom, Input.mousePosition);
            UpdateShortcuts();
            if (Input.GetMouseButtonDown(2)) middlePanPosition = Input.mousePosition;
            if (Input.GetMouseButton(2))
            {
                Vector2 delta = (Vector2)Input.mousePosition - middlePanPosition;
                grid.localPosition += new Vector3(delta.x, delta.y, 0);
                middlePanPosition = Input.mousePosition;
            }
        }
    }

    void Start()
    {
        map = new MapData();
        if (MapPlaytest.ReturnToEditor && MapStore.Load(MapPlaytest.MapName, out var restored, out _)) { map = restored; currentSavedName = map.name; }
        MapPlaytest.ReturnToEditor = false;
        RunStats.DontSave = false;
        autosaveAt = Time.unscaledTime + 60f;
        var canvas = UIKit.Canvas("Creador UI", 20);
        uiRoot = canvas.transform;
        var contentCatalog = Resources.Load<NetContentCatalog>("NetContent");
        enemyChoices = contentCatalog != null && contentCatalog.enemies != null
            ? contentCatalog.enemies.Where(e => e != null && !(e.TryGetComponent<EnemyHealth>(out var h) && h.arenaPart)).ToArray()
            : System.Array.Empty<GameObject>();
        enemyChoiceIndex = System.Array.FindIndex(enemyChoices, e => e.name == "Llim");
        if (enemyChoiceIndex < 0) enemyChoiceIndex = 0;
        var background = UIKit.Box(canvas.transform, Vector2.zero, Vector2.zero, UIKit.Ink, "Fons");
        UIKit.Stretch(background);
        var filePanel = UIKit.Box(canvas.transform, new Vector2(650, -150), new Vector2(270, 180), UIKit.Panel, "Panell fitxers");
        UIKit.Text(filePanel, "COMPARTIR FITXER", new Vector2(0, 65), new Vector2(240, 28), 16, TextAlignmentOptions.Center, UIKit.Gold);
        sharePathField = UIKit.Input(filePanel, new Vector2(0, 30), new Vector2(245, 34), "Ruta .canicamap", 240, fontSize: 12);
        SideIcon(UIKit.Button(filePanel, "EXPORTAR", new Vector2(-60, -18), new Vector2(112, 36), ExportFile, UIKit.Style.Normal, 13), "EXPORTAR");
        SideIcon(UIKit.Button(filePanel, "IMPORTAR", new Vector2(60, -18), new Vector2(112, 36), ImportFile, UIKit.Style.Normal, 13), "IMPORTAR");
        UIKit.Text(filePanel, "Ruta buida: tria la carpeta. El fitxer és només dada; es valida en importar.", new Vector2(0, -60), new Vector2(250, 35), 11, TextAlignmentOptions.Center, UIKit.Muted);
        status = UIKit.Text(canvas.transform, "", new Vector2(0, -404), new Vector2(900, 28), 16, TextAlignmentOptions.Center, UIKit.Muted);
        BuildToolbar();
        var panel = UIKit.Box(canvas.transform, new Vector2(-470, -124), new Vector2(245, 580), UIKit.Panel, "Panell paleta");
        palettePanel = panel.GetComponent<RectTransform>();
        var moveHandle = UIKit.Box(panel.transform, new Vector2(0, 280), new Vector2(225, 22), UIKit.ButtonColor, "Mou la paleta");
        paletteMoveHandle = moveHandle.GetComponent<RectTransform>();
        moveHandle.gameObject.AddComponent<PaletteDragHandle>().Initialize(this);
        UIKit.Text(moveHandle.transform, "ARROSSEGA PER A MOURE", Vector2.zero, new Vector2(235, 20), 11, TextAlignmentOptions.Center, UIKit.TextColor);
        BuildPaletteControls(panel);
        // La graella viu dins d'un marc que la retalla per dalt (RectMask2D) i va DARRERE de tota la UI: en fer zoom o moure-la ja no tapa els botons.
        // El marc té el seu origen al centre del Canvas, així les coordenades de la graella no canvien.
        const float gridClipTop = 172f, gridClipDepth = 6000f;
        var gridViewport = new GameObject("Graella marc", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
        gridViewport.SetParent(canvas.transform, false);
        gridViewport.anchorMin = gridViewport.anchorMax = Vector2.one * .5f;
        gridViewport.sizeDelta = new Vector2(8000f, gridClipDepth + gridClipTop);
        gridViewport.pivot = new Vector2(.5f, gridClipDepth / (gridClipDepth + gridClipTop));
        gridViewport.anchoredPosition = Vector2.zero;
        gridViewport.SetSiblingIndex(background.GetSiblingIndex() + 1);
        var gridRect = UIKit.Empty(gridViewport, "Graella");
        gridRect.anchorMin = gridRect.anchorMax = gridViewport.pivot;
        gridRect.anchoredPosition = Vector2.zero; gridRect.sizeDelta = Vector2.zero;
        grid = gridRect;
        promptPanel = UIKit.Box(canvas.transform, Vector2.zero, new Vector2(420, 200), UIKit.Panel, "Confirmació");
        promptText = UIKit.Text(promptPanel, "", new Vector2(0, 45), new Vector2(380, 60), 20, TextAlignmentOptions.Center, UIKit.TextColor);
        UIKit.Button(promptPanel, "CONFIRMAR", new Vector2(-95, -55), new Vector2(160, 46), () => { var action = pendingConfirm; promptPanel.gameObject.SetActive(false); pendingConfirm = null; action?.Invoke(); }, UIKit.Style.Danger, 16);
        UIKit.Button(promptPanel, "CANCEL·LAR", new Vector2(95, -55), new Vector2(160, 46), () => { promptPanel.gameObject.SetActive(false); pendingConfirm = null; }, UIKit.Style.Normal, 16);
        promptPanel.gameObject.SetActive(false);
        helpPanel = UIKit.Box(canvas.transform, Vector2.zero, new Vector2(920, 660), UIKit.Panel, "Guia");
        UIKit.Text(helpPanel, "GUIA DEL CREADOR  (F1 per obrir i tancar)", new Vector2(0, 300), new Vector2(880, 40), 24, TextAlignmentOptions.Center, UIKit.Gold);
        var guideText = UIKit.Text(helpPanel, GuideText, new Vector2(0, 12), new Vector2(870, 540), 15, TextAlignmentOptions.TopLeft, UIKit.TextColor);
        guideText.overflowMode = TextOverflowModes.Overflow;
        guideText.enableAutoSizing = true; guideText.fontSizeMin = 11; guideText.fontSizeMax = 17;
        UIKit.Button(helpPanel, "TANCAR", new Vector2(0, -300), new Vector2(170, 42), ToggleHelp, UIKit.Style.Primary, 16);
        helpPanel.gameObject.SetActive(false);
        BuildLayerSelector();
        BuildPalette();
        DrawGrid();
        BuildHints();
        promptPanel.SetAsLastSibling(); helpPanel.SetAsLastSibling();
        if (MapStore.Load("__autosave", out _, out _)) ShowPrompt("Hi ha una còpia automàtica. La vols recuperar?", RecoverAutosave);
    }

    sealed class PaletteDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        MapEditor owner;
        Vector2 offset;
        public void Initialize(MapEditor editor) => owner = editor;
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (owner != null && RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)owner.uiRoot, eventData.position, eventData.pressEventCamera, out var pointer))
                offset = owner.palettePanel.anchoredPosition - pointer;
        }
        public void OnDrag(PointerEventData eventData)
        {
            if (owner != null && RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)owner.uiRoot, eventData.position, eventData.pressEventCamera, out var pointer))
                owner.SetPalettePosition(pointer + offset);
        }
    }

    bool IsPointOverMapGrid(Vector2 screenPosition)
    {
        if (grid == null || map == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)grid, screenPosition, null, out var local)) return false;
        float cell = Mathf.Min(650f / map.width, 540f / map.height);
        float left = -150f - cell * .5f, right = -150f + (map.width - .5f) * cell;
        float top = 130f + cell * .5f, bottom = 130f - (map.height - .5f) * cell;
        return local.x >= left && local.x <= right && local.y >= bottom && local.y <= top;
    }

    void SetPalettePosition(Vector2 position)
    {
        if (palettePanel == null || uiRoot == null) return;
        Rect bounds = ((RectTransform)uiRoot).rect;
        Vector2 half = palettePanel.rect.size * .5f;
        position.x = Mathf.Clamp(position.x, bounds.xMin + half.x, bounds.xMax - half.x);
        position.y = Mathf.Clamp(position.y, bounds.yMin + half.y, bounds.yMax - half.y);
        palettePanel.anchoredPosition = position;
    }

    void NewMap(int width, int height)
    {
        currentSavedName = null; dirty = false;
        undo.Clear(); redo.Clear();
        map = new MapData { width = width, height = height, layers = new MapLayers() };
        mapWidthField.text = width.ToString();
        mapHeightField.text = height.ToString();
        DrawGrid();
        CentreView();
        status.text = "Mapa nou " + width + "×" + height;
    }

    void ToggleFavorite(string id)
    {
        var ids = ReadPaletteIds("Canica.MapEditor.Favorites");
        if (!ids.Add(id)) ids.Remove(id);
        PlayerPrefs.SetString("Canica.MapEditor.Favorites", string.Join("|", ids)); PlayerPrefs.Save();
        BuildPalette();
    }

    void RememberRecent(string id)
    {
        var ids = ReadPaletteIds("Canica.MapEditor.Recent");
        ids.Remove(id);
        var ordered = new List<string> { id };
        ordered.AddRange(ids.Take(11));
        PlayerPrefs.SetString("Canica.MapEditor.Recent", string.Join("|", ordered)); PlayerPrefs.Save();
        if (paletteMode == 2) BuildPalette();
    }

    static HashSet<string> ReadPaletteIds(string key) => new HashSet<string>(PlayerPrefs.GetString(key, "")
        .Split(new[] { '|' }, System.StringSplitOptions.RemoveEmptyEntries), System.StringComparer.Ordinal);

    // v1.7.1: els blocs es veuen igual de plens en un mapa de 64x64 que en un de 16x16. Abans la separació entre caselles era sempre de 2 píxels
    // i, amb caselles xicotetes, el bloc quedava menut dins de la casella: ara el buit i el marge són proporcionals a la mida de la casella.
    static float Gap(float cell) => Mathf.Max(.4f, cell * .06f);
    static float TileSize(float cell) => (cell - Gap(cell)) * .97f;

    // Dibuixa només l'sprite (girat/voltejat) d'una cel·la d'una capa de sota, sense hitbox ni «?».
    void DrawLayerSprite(RectTransform parent, MapCell item, float cell)
    {
        var block = BlockCatalog.Instance.blocks.FirstOrDefault(b => b != null && b.id == item.blockId);
        if (block == null) return;
        var image = UIKit.Picture(parent, item.resolvedSprite != null ? item.resolvedSprite : block.sprite, Vector2.zero, new Vector2(TileSize(cell), TileSize(cell)));
        image.rectTransform.localEulerAngles = new Vector3(0, 0, -90 * item.rot);
        image.rectTransform.localScale = new Vector3(item.flip ? -1 : 1, 1, 1);
        image.raycastTarget = false;
    }

    void DrawGrid()
    {
        if (deferGridRedraw) return;
        UIKit.Clear(grid);
        float cell = Mathf.Min(650f / map.width, 540f / map.height);
        var cells = VisibleCells();
        var cellsByPosition = MapAutoTile160.Index(cells);
        // Eix Y: la fila 0 va a BAIX i la Y puja cap amunt, igual que al món del joc. Abans la fila 0 anava dalt i el mapa jugat eixia girat de dalt a baix.
        // Un índex per capa: la graella ensenya la capa de dalt de tot, però ara també dibuixa les de sota (p. ex. el terra sota d'un carro).
        var layerArrays = new[] { map.layers.ground, map.layers.objects, map.layers.overlay };
        var layerIndexes = new MapAutoTile160.CellIndex[3];
        for (int i = 0; i < 3; i++) layerIndexes[i] = layerVisible[i] ? MapAutoTile160.Index(layerArrays[i]) : null;
        var markers = GameObjectMarkers();
        for (int y = 0; y < map.height; y++)
        for (int x = 0; x < map.width; x++)
        {
            int cx = x, cy = y;
            var cellRect = UIKit.Box(grid, new Vector2(-150 + x * cell, 130 - (map.height - 1 - y) * cell),
                new Vector2(cell - Gap(cell), cell - Gap(cell)), gridVisible ? UIKit.ButtonColor : Color.clear, "Cel·la " + cx + "," + cy);
            var cellImage = cellRect.GetComponent<Image>();
            var input = cellRect.gameObject.AddComponent<Button>();
            input.transition = Selectable.Transition.None;
            input.onClick.AddListener(() =>
            {
                bool handledByDrag = suppressGridClick == new Vector2Int(cx, cy);
                suppressGridClick = null;
                if (!handledByDrag) Paint(cx, cy);
            });
            cellsByPosition.TryGetValue(new Vector2Int(cx, cy), out var source);
            var item = MapAutoTile160.Resolve(source, cellsByPosition);
            var cellPosition = new Vector2Int(cx, cy);
            int topLayer = -1;
            for (int l = 2; l >= 0 && topLayer < 0; l--) if (layerIndexes[l] != null && layerIndexes[l].TryGetValue(cellPosition, out _)) topLayer = l;
            for (int l = 0; l < topLayer; l++)
                if (layerIndexes[l] != null && layerIndexes[l].TryGetValue(cellPosition, out var lower))
                    DrawLayerSprite(cellRect, MapAutoTile160.Resolve(lower, layerIndexes[l]), cell);
            if (!string.IsNullOrEmpty(item.blockId))
            {
                var block = BlockCatalog.Instance.blocks.FirstOrDefault(b => b.id == item.blockId);
                if (block != null)
                {
                    var image = UIKit.Picture(cellRect, item.resolvedSprite != null ? item.resolvedSprite : block.sprite, Vector2.zero, new Vector2(TileSize(cell), TileSize(cell)));
                    image.rectTransform.localEulerAngles = new Vector3(0, 0, -90 * item.rot);
                    image.rectTransform.localScale = new Vector3(item.flip ? -1 : 1, 1, 1);
                    image.raycastTarget = false;
                    bool stops = MapCell.Solid(item, block);
                    if (stops && IsWholeBlock(block)) WallFrame(cellRect, cell - Gap(cell));
                    if (hitboxesVisible && stops && (block.hitbox.width > 0f && block.hitbox.height > 0f || item.mode == MapCell.Wall))
                    {
                        Rect hitbox = item.mode == MapCell.Wall ? new Rect(-.5f, -.5f, 1f, 1f) : MapAutoTile160.TransformHitbox(block.hitbox, item.rot, item.flip);
                        var visual = UIKit.Box(cellRect, new Vector2(hitbox.center.x * cell, -hitbox.center.y * cell),
                            new Vector2(hitbox.width * cell, hitbox.height * cell), new Color(.95f, .15f, .12f, .32f), "Hitbox depuració");
                        visual.GetComponent<Image>().raycastTarget = false;
                    }
                }
                else
                {
                    cellImage.color = new Color(.55f, .18f, .55f);
                    UIKit.Text(cellRect, "?", Vector2.zero, new Vector2(TileSize(cell), TileSize(cell)), Mathf.Max(10, cell * .55f), TextAlignmentOptions.Center, Color.white);
                }
            }
            // Marcadors dels objectes de joc (spawn, enemics, cofres, final, mercader): abans es posaven però no es veien enlloc.
            if (markers.TryGetValue(cellPosition, out var marker))
            {
                float size = Mathf.Max(8f, cell * .62f);
                var tag = UIKit.Box(cellRect, Vector2.zero, new Vector2(size, size), marker.color, "Marcador " + marker.text);
                tag.GetComponent<Image>().raycastTarget = false;
                UIKit.Text(tag, marker.text, Vector2.zero, new Vector2(size, size), Mathf.Max(8f, size * .72f), TextAlignmentOptions.Center, Color.white);
            }
        }
    }

    // Contorn negre i cara fosca davall: «açò és una paret»
    static void WallFrame(RectTransform cell, float size)
    {
        float line = Mathf.Max(1f, size * .07f), face = Mathf.Max(2f, size * .22f);
        void Strip(Vector2 at, Vector2 dim, Color color)
        {
            var strip = UIKit.Box(cell, at, dim, color, "Vora de paret");
            strip.GetComponent<Image>().raycastTarget = false;
        }
        Strip(new Vector2(0, -size / 2f + face / 2f), new Vector2(size, face), new Color(0f, 0f, 0f, .38f));
        var ink = new Color(.05f, .04f, .08f, .95f);
        Strip(new Vector2(0, size / 2f - line / 2f), new Vector2(size, line), ink);
        Strip(new Vector2(0, -size / 2f + line / 2f), new Vector2(size, line), ink);
        Strip(new Vector2(-size / 2f + line / 2f, 0), new Vector2(line, size), ink);
        Strip(new Vector2(size / 2f - line / 2f, 0), new Vector2(line, size), ink);
    }

    // Una lletra per tipus d'objecte de joc; si n'hi ha més d'un a la mateixa cel·la, se sumen les lletres.
    Dictionary<Vector2Int, (string text, Color color)> GameObjectMarkers()
    {
        var markers = new Dictionary<Vector2Int, (string text, Color color)>();
        void Mark(int mx, int my, string letter, Color color)
        {
            var key = new Vector2Int(mx, my);
            markers[key] = markers.TryGetValue(key, out var old) ? (old.text + letter, color) : (letter, color);
        }
        foreach (var s in map.spawns)
        {
            if (s.kind == "player") Mark(s.x, s.y, "J", new Color(.16f, .62f, .26f));
            else if (s.kind == "merchant") Mark(s.x, s.y, "M", new Color(.50f, .30f, .72f));
            else Mark(s.x, s.y, "E", new Color(.75f, .18f, .16f));
        }
        foreach (var c in map.chests) Mark(c.x, c.y, "C", new Color(.78f, .58f, .10f));
        if (map.goal != null) Mark(map.goal.x, map.goal.y, "F", new Color(.10f, .55f, .70f));
        return markers;
    }

    void ToggleGrid()
    {
        gridVisible = !gridVisible;
        var button = FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.gameObject.name == "Boto GRAELLA: SÍ" || b.gameObject.name == "Boto GRAELLA: NO");
        if (button != null) button.GetComponentInChildren<TMP_Text>().text = "GRAELLA: " + (gridVisible ? "SÍ" : "NO");
        DrawGrid();
    }

    void ToggleHitboxes()
    {
        hitboxesVisible = !hitboxesVisible;
        var button = FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.gameObject.name == "Boto HITBOXES: SÍ" || b.gameObject.name == "Boto HITBOXES: NO");
        if (button != null) button.GetComponentInChildren<TMP_Text>().text = "HITBOXES: " + (hitboxesVisible ? "SÍ" : "NO");
        DrawGrid();
    }

    void Paint(int x, int y)
    {
        if (placeMode != PlaceMode.Blocks) { PlaceObject(x, y); return; }
        if (!eraseMode && selected != null && (tool == EditTool.Paint || tool == EditTool.Fill || tool == EditTool.Rectangle || tool == EditTool.Line))
            layer = LayerOf(selected);
        if (tool == EditTool.Copy) { CopyRegion(x, y); return; }
        if (tool == EditTool.Paste) { PasteRegion(x, y); return; }
        if (tool == EditTool.ClearZone) { ClearZone(x, y); return; }
        if (tool == EditTool.RotatePlaced || tool == EditTool.FlipPlaced) { TransformPlaced(x, y); return; }
        if (tool == EditTool.Fill) { Fill(x, y); return; }
        if (tool == EditTool.Eyedropper)
        {   // agafa el bloc de la casella i la manera com estava posat
            var found = ActiveCells().FirstOrDefault(c => c.x == x && c.y == y);
            if (found.blockId == null) found = VisibleCells().FirstOrDefault(c => c.x == x && c.y == y);
            selected = found.blockId == null ? null : BlockCatalog.Instance.blocks.FirstOrDefault(b => b.id == found.blockId);
            if (selected != null) chosenMode = found.mode == MapCell.Wall ? PlaceLayer.Paret : found.mode == MapCell.Floor ? PlaceLayer.Terra : DefaultMode(selected);
            MarkSelectedTile();
            return;
        }
        if ((tool == EditTool.Rectangle || tool == EditTool.Line) && dragStart.HasValue)
        {
            DrawShape(dragStart.Value, new Vector2Int(x, y), tool == EditTool.Rectangle);
            dragStart = null;
            return;
        }
        if (tool == EditTool.Rectangle || tool == EditTool.Line) { dragStart = new Vector2Int(x, y); status.text = "Tria el segon cantó."; return; }
        if ((tool == EditTool.Fill || tool == EditTool.Rectangle || tool == EditTool.Line) && selected != null && selected.multiPart)
        { status.text = "Les peces multipart es pinten com un objecte sencer."; return; }
        var cells = new List<MapCell>(ActiveCells());
        Vector2Int anchorOffset = Vector2Int.zero;
        List<MultipartPart> multipart = selected != null && selected.multiPart && tool != EditTool.Erase && !eraseMode
            ? MultipartParts(selected, out anchorOffset) : null;
        var placed = new List<MapCell>();
        if (multipart != null && multipart.Count > 1)
        {
            foreach (var part in multipart)
            {
                var offset = TransformOffset(part.offset - anchorOffset, rotation, flip);
                int px = x + offset.x, py = y + offset.y;
                if (px < 0 || py < 0 || px >= map.width || py >= map.height)
                { status.text = "No cap l'objecte sencer dins del mapa."; return; }
                placed.Add(new MapCell { x = px, y = py, blockId = part.block.id, rot = rotation, flip = flip, mode = MapCell.AsBlock });
            }
        }
        PushUndo();
        RemovePlacedAt(cells, x, y);
        if (placed.Count == 0 && tool != EditTool.Erase && !eraseMode && selected != null)
            placed.Add(new MapCell { x = x, y = y, blockId = selected.id, rot = rotation, flip = flip, mode = ModeToStore(selected) });
        foreach (var part in placed)
        {
            RemovePlacedAt(cells, part.x, part.y);
            cells.RemoveAll(c => c.x == part.x && c.y == part.y);
            cells.Add(part);
        }
        SetActiveCells(cells.ToArray());
        DrawGrid();
    }

    List<MultipartPart> MultipartParts(BlockData block, out Vector2Int selectedOffset)
    {
        selectedOffset = Vector2Int.zero;
        var result = new List<MultipartPart>();
        if (block == null || !block.multiPart) return result;
        int split = block.id.LastIndexOf('_');
        if (split < 0) { result.Add(new MultipartPart { block = block }); return result; }
        string stem = block.id.Substring(0, split);
        var byPart = BlockCatalog.Instance.blocks.Where(b => b != null && b.multiPart && b.id.StartsWith(stem + "_", System.StringComparison.Ordinal))
            .ToDictionary(b => b.id.Substring(stem.Length + 1), b => b, System.StringComparer.OrdinalIgnoreCase);
        string[] layout;
        Vector2Int[] offsets;
        if (byPart.ContainsKey("esq") && byPart.ContainsKey("mig") && byPart.ContainsKey("dre"))
        { layout = new[] { "esq", "mig", "dre" }; offsets = new[] { Vector2Int.zero, Vector2Int.right, Vector2Int.right * 2 }; }
        else if (byPart.ContainsKey("esq") && byPart.ContainsKey("dre"))
        { layout = new[] { "esq", "dre" }; offsets = new[] { Vector2Int.zero, Vector2Int.right }; }
        else if (byPart.ContainsKey("cap") && byPart.ContainsKey("peus"))
        { layout = new[] { "peus", "cap" }; offsets = new[] { Vector2Int.zero, Vector2Int.up }; }
        else if (byPart.ContainsKey("cap") && byPart.ContainsKey("popa"))
        { layout = new[] { "cap", "popa" }; offsets = new[] { Vector2Int.zero, Vector2Int.right }; }
        else { result.Add(new MultipartPart { block = block }); return result; }
        for (int i = 0; i < layout.Length; i++)
        {
            result.Add(new MultipartPart { block = byPart[layout[i]], offset = offsets[i] });
            if (byPart[layout[i]].id == block.id) selectedOffset = offsets[i];
        }
        return result;
    }

    static Vector2Int TransformOffset(Vector2Int offset, int rotation, bool flip)
    {
        if (flip) offset.x = -offset.x;
        for (int i = 0; i < ((rotation % 4) + 4) % 4; i++) offset = new Vector2Int(offset.y, -offset.x);
        return offset;
    }

    void RemovePlacedAt(List<MapCell> cells, int x, int y)
    {
        var clicked = cells.FirstOrDefault(c => c.x == x && c.y == y);
        if (clicked.blockId == null) return;
        var block = BlockCatalog.Instance.blocks.FirstOrDefault(b => b != null && b.id == clicked.blockId);
        var group = block != null && block.multiPart ? FindPlacedMultipartGroup(cells, clicked, block) : new List<MapCell> { clicked };
        foreach (var member in group) cells.RemoveAll(c => c.x == member.x && c.y == member.y);
    }

    List<MapCell> FindPlacedMultipartGroup(List<MapCell> cells, MapCell clicked, BlockData block)
    {
        var parts = MultipartParts(block, out var clickedOffset);
        if (parts.Count <= 1) return new List<MapCell> { clicked };
        var group = new List<MapCell>();
        foreach (var part in parts)
        {
            var offset = TransformOffset(part.offset - clickedOffset, clicked.rot, clicked.flip);
            var placed = cells.FirstOrDefault(c => c.x == clicked.x + offset.x && c.y == clicked.y + offset.y && c.blockId == part.block.id);
            if (placed.blockId != null) group.Add(placed);
        }
        if (group.Count == parts.Count) return group;

        var expectedIds = new HashSet<string>(parts.Select(p => p.block.id), System.StringComparer.Ordinal);
        var foundIds = new HashSet<string>(group.Select(c => c.blockId), System.StringComparer.Ordinal);
        var visited = new HashSet<Vector2Int>();
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(new Vector2Int(clicked.x, clicked.y));
        while (queue.Count > 0 && foundIds.Count < expectedIds.Count)
        {
            var position = queue.Dequeue();
            if (!visited.Add(position)) continue;
            var candidate = cells.FirstOrDefault(c => c.x == position.x && c.y == position.y && expectedIds.Contains(c.blockId));
            if (candidate.blockId == null) continue;
            if (foundIds.Add(candidate.blockId) && !group.Any(c => c.x == candidate.x && c.y == candidate.y)) group.Add(candidate);
            queue.Enqueue(position + Vector2Int.up); queue.Enqueue(position + Vector2Int.down);
            queue.Enqueue(position + Vector2Int.left); queue.Enqueue(position + Vector2Int.right);
        }
        return group.Count > 0 ? group : new List<MapCell> { clicked };
    }

    static EditLayer LayerFor(BlockData block)
    {
        if (block.layer == BlockData.DrawLayer.OverPlayer && !block.fullBlock) return EditLayer.Overlay;
        if (!block.passable) return EditLayer.Objects;
        return EditLayer.Ground;
    }

    MapCell[] ActiveCells() => layer == EditLayer.Ground ? map.layers.ground :
        layer == EditLayer.Objects ? map.layers.objects : map.layers.overlay;
    MapCell[] VisibleCells()
    {
        var visible = new List<MapCell>();
        if (layerVisible[0]) visible.AddRange(map.layers.ground);
        if (layerVisible[1]) visible.AddRange(map.layers.objects);
        if (layerVisible[2]) visible.AddRange(map.layers.overlay);
        return visible.GroupBy(c => c.x + "," + c.y).Select(g => g.Last()).ToArray();
    }
    void SetActiveCells(MapCell[] cells)
    {
        if (layer == EditLayer.Ground) map.layers.ground = cells;
        else if (layer == EditLayer.Objects) map.layers.objects = cells;
        else map.layers.overlay = cells;
    }
    const string GuideText =
        "<color=#FFD35A><b>EL TEU PRIMER MAPA EN 6 PASSOS</b></color>\n" +
        "<b>1.</b> Escriu l'ample i l'alt i clica <b>NOU MAPA</b>.\n" +
        "<b>2.</b> TERRA: tria un bloc de terra i clica <b>OMPLIR</b> en qualsevol casella.\n" +
        "<b>3.</b> PARETS: tria un bloc, marca <b>PARET</b> al selector de l'esquerra i fes la vora amb <b>RECTANGLE</b> (buit).\n" +
        "<b>4.</b> ADORNS: barrils, mobles i flors són <b>OBJECTES</b>: van damunt del terra.\n" +
        "<b>5.</b> Posa <b>JUGADOR</b> (obligatori), enemics, cofres i el portal <b>FINAL</b>.\n" +
        "<b>6.</b> <b>HITBOXES</b> per a vore què para el pas, i <b>PROVAR SOL</b>.\n" +
        "\n" +
        "<color=#FFD35A><b>EL SELECTOR DE CAPA</b></color>  Un bloc sencer es pot posar com a <b>PARET</b> (para el pas, es veu alçat) o com a <b>TERRA</b> (es trepitja). Un objecte només com a <b>OBJECTE</b>. En ESBORRAR, el selector tria quina capa llevar.\n" +
        "<color=#FFD35A><b>EINES</b></color>  Les de dos clics (rectangle, línia, copiar, netejar) et diuen a baix quin pas toca; el <b>clic dret</b> les cancel·la. Si no, el clic dret <b>esborra</b>. Teclat: 1–7 eines, E esborrar, R girar, F espill, 0 centrar, Ctrl+Z / Ctrl+Y.\n" +
        "<color=#FFD35A><b>VISTA</b></color>  La roda acosta cap al ratolí (fins a la mateixa mida en tots els mapes). WASD o el botó del mig la mouen. La paleta i el selector es poden arrossegar per la barra de dalt.\n" +
        "<color=#FFD35A><b>OBJECTES DEL JOC</b></color>  A la graella: J jugador, E enemic, C cofre, F final, M mercader. El bloc <b>màquina vending</b> funciona com a màquina expenedora allà on el poses.\n" +
        "<color=#FFD35A><b>COMPARTIR</b></color>  COPIAR CODI / IMPORTAR CODI, o el panell de fitxers de la dreta (ruta buida: s'obri el selector). Importa només mapes de gent que conegues.\n" +
        "\n" +
        "Deixa el ratolí damunt d'un botó per a vore com s'usa.";

    static string LayerName(EditLayer value) => value == EditLayer.Ground ? "TERRA" : value == EditLayer.Objects ? "OBJECTES" : "DAMUNT";

    // La capa on anirà el bloc: en pintar, es tria sola segons el bloc triat; si no, és la capa activa.
    EditLayer EffectiveLayer() =>
        placeMode == PlaceMode.Blocks && !eraseMode && selected != null &&
        (tool == EditTool.Paint || tool == EditTool.Fill || tool == EditTool.Rectangle || tool == EditTool.Line)
            ? LayerOf(selected) : layer;

    void ToggleHelp()
    {
        if (helpPanel != null) helpPanel.gameObject.SetActive(!helpPanel.gameObject.activeSelf);
    }

    void SelectTool(string name)
    {
        if (name == "R. PLE/BUIT") { filledRectangle = !filledRectangle; status.text = filledRectangle ? "Rectangle ple" : "Rectangle buit"; return; }
        if (name == "JUGADOR") { placeMode = PlaceMode.Player; status.text = "Posa el punt inicial"; return; }
        if (name == "ENEMIC") { placeMode = PlaceMode.Enemy; status.text = "Posa un Llim"; return; }
        if (name == "COFRE") { placeMode = PlaceMode.Chest; status.text = "Posa un cofre comú"; return; }
        if (name == "FINAL") { placeMode = PlaceMode.Goal; status.text = "Posa o mou el portal final"; return; }
        if (name == "MERCADER") { placeMode = PlaceMode.Merchant; status.text = "Posa un mercader"; return; }
        if (name == "V. CAPA") { placeMode = PlaceMode.Blocks; layerVisible[(int)layer] = !layerVisible[(int)layer]; DrawGrid(); status.text = "Visibilitat " + layer + ": " + (layerVisible[(int)layer] ? "activa" : "oculta"); return; }
        placeMode = PlaceMode.Blocks;
        if (name != "CAPA" && name != "DESFER" && name != "REFER") eraseMode = false;
        dragStart = null; // si havies començat una selecció (rectangle, línia, copiar...) i canvies d'eina, no s'arrossega a la nova
        if (name == "NETEJAR ZONA")
        {
            tool = EditTool.ClearZone;
            status.text = "NETEJAR ZONA: clica dos cantons (la mateixa cel·la dues vegades per a una de sola). Esborra TOT: blocs, enemics, cofres, spawn, final i mercader.";
            return;
        }
        tool = name switch
        {
            "ESBORRAR" => EditTool.Erase, "OMPLIR" => EditTool.Fill, "RECTANGLE" => EditTool.Rectangle,
            "LÍNIA" => EditTool.Line, "COMPTAGOTES" => EditTool.Eyedropper,
            "COPIAR" => EditTool.Copy, "ENGANXAR" => EditTool.Paste,
            "ROTAR POSAT" => EditTool.RotatePlaced, "VOLTEJAR POSAT" => EditTool.FlipPlaced,
            "DESFER" => EditTool.Paint, "REFER" => EditTool.Paint, _ => EditTool.Paint
        };
        if (name == "DESFER") Undo();
        if (name == "REFER") Redo();
        if (name == "CAPA") layer = (EditLayer)(((int)layer + 1) % 3);
        status.text = "Eina: " + name + (name == "CAPA" ? " · " + layer : "");
    }

    void TransformPlaced(int x, int y)
    {
        var cells = ActiveCells().ToArray();
        int index = System.Array.FindIndex(cells, c => c.x == x && c.y == y);
        if (index < 0)
        {
            var layers = new[] { map.layers.ground, map.layers.objects, map.layers.overlay };
            for (int i = layers.Length - 1; i >= 0; i--)
            {
                if (!layerVisible[i]) continue;
                index = System.Array.FindIndex(layers[i], c => c.x == x && c.y == y);
                if (index < 0) continue;
                layer = (EditLayer)i;
                cells = layers[i].ToArray();
                break;
            }
            if (index < 0) { status.text = "No hi ha cap bloc visible en esta cel·la."; return; }
        }
        var clicked = cells[index];
        var block = BlockCatalog.Instance.blocks.FirstOrDefault(b => b != null && b.id == clicked.blockId);
        if (block != null && block.multiPart)
        {
            var list = new List<MapCell>(cells);
            var group = FindPlacedMultipartGroup(list, clicked, block);
            if (group.Count > 1)
            {
                bool rotate = tool == EditTool.RotatePlaced;
                var groupCoordinates = new HashSet<Vector2Int>(group.Select(c => new Vector2Int(c.x, c.y)));
                var transformed = new List<MapCell>();
                foreach (var member in group)
                {
                    var offset = TransformOffset(new Vector2Int(member.x - clicked.x, member.y - clicked.y), rotate ? 1 : 0, !rotate);
                    int nx = clicked.x + offset.x, ny = clicked.y + offset.y;
                    if (nx < 0 || ny < 0 || nx >= map.width || ny >= map.height ||
                        list.Any(c => c.x == nx && c.y == ny && !groupCoordinates.Contains(new Vector2Int(c.x, c.y))))
                    { status.text = "No hi ha espai per transformar l'objecte multipart."; return; }
                    var moved = member;
                    moved.x = nx; moved.y = ny;
                    if (rotate) moved.rot = (moved.rot + 1) % 4; else moved.flip = !moved.flip;
                    transformed.Add(moved);
                }
                PushUndo();
                list.RemoveAll(c => groupCoordinates.Contains(new Vector2Int(c.x, c.y)));
                list.AddRange(transformed);
                SetActiveCells(list.ToArray()); DrawGrid(); return;
            }
        }
        PushUndo();
        if (tool == EditTool.RotatePlaced) cells[index].rot = (cells[index].rot + 1) % 4;
        else cells[index].flip = !cells[index].flip;
        SetActiveCells(cells);
        DrawGrid();
    }
    // Esborra TOT el que hi haja dins d'una zona rectangular: les 3 capes de blocs i també els objectes de joc (spawn, enemics, mercader, cofres, final).
    // Dos clics (dos cantons); Ctrl+Z ho desfà perquè PushUndo guarda també els objectes de joc.
    void ClearZone(int x, int y)
    {
        if (!dragStart.HasValue)
        {
            dragStart = new Vector2Int(x, y);
            status.text = "Tria l'altre cantó de la zona a netejar (la mateixa cel·la per a una de sola).";
            return;
        }
        var first = dragStart.Value; dragStart = null;
        int minX = Mathf.Min(first.x, x), maxX = Mathf.Max(first.x, x), minY = Mathf.Min(first.y, y), maxY = Mathf.Max(first.y, y);
        PushUndo();
        int blocksBefore = map.layers.ground.Length + map.layers.objects.Length + map.layers.overlay.Length;
        int gameBefore = map.spawns.Length + map.chests.Length + (map.goal != null ? 1 : 0);
        MapCell[] RemoveInZone(MapCell[] source)
        {
            var list = new List<MapCell>(source);
            for (int cy = minY; cy <= maxY; cy++)
                for (int cx = minX; cx <= maxX; cx++) RemovePlacedAt(list, cx, cy); // un moble de diverses peces s'esborra sencer
            return list.ToArray();
        }
        bool Inside(int px, int py) => px >= minX && px <= maxX && py >= minY && py <= maxY;
        map.layers.ground = RemoveInZone(map.layers.ground);
        map.layers.objects = RemoveInZone(map.layers.objects);
        map.layers.overlay = RemoveInZone(map.layers.overlay);
        map.spawns = map.spawns.Where(s => !Inside(s.x, s.y)).ToArray();
        map.chests = map.chests.Where(c => !Inside(c.x, c.y)).ToArray();
        if (map.goal != null && Inside(map.goal.x, map.goal.y)) map.goal = null;
        int blocksAfter = map.layers.ground.Length + map.layers.objects.Length + map.layers.overlay.Length;
        int gameAfter = map.spawns.Length + map.chests.Length + (map.goal != null ? 1 : 0);
        DrawGrid();
        status.text = "Zona netejada: " + (blocksBefore - blocksAfter) + " blocs i " + (gameBefore - gameAfter) + " objectes de joc. Ctrl+Z ho desfà.";
    }

    void PlaceObject(int x, int y)
    {
        PushUndo();
        if (placeMode == PlaceMode.Player)
        {
            map.spawns = map.spawns.Where(s => s.kind != "player").Concat(new[] { new MapSpawn { x = x, y = y, kind = "player" } }).ToArray();
            status.text = "Punt d'inici (J) a " + x + "," + y + ". Torna a clicar en una altra cel·la per moure'l.";
        }
        else if (placeMode == PlaceMode.Enemy)
            map.spawns = map.spawns.Concat(new[] { new MapSpawn { x = x, y = y, kind = "enemy", id = SelectedEnemyId() } }).ToArray();
        else if (placeMode == PlaceMode.Chest)
            map.chests = map.chests.Concat(new[] { new MapChest { x = x, y = y, rarity = chestChoices[chestChoiceIndex].ToString() } }).ToArray();
        else if (placeMode == PlaceMode.Goal) map.goal = new MapGoal { x = x, y = y };
        else if (placeMode == PlaceMode.Merchant)
            map.spawns = map.spawns.Concat(new[] { new MapSpawn { x = x, y = y, kind = "merchant", id = "Mercader" } }).ToArray();
        DrawGrid();
    }

    string SelectedEnemyId() => enemyChoices.Length == 0 ? "Llim" : enemyChoices[Mathf.Clamp(enemyChoiceIndex, 0, enemyChoices.Length - 1)].name;
    void CycleEnemy(int delta)
    {
        if (enemyChoices.Length == 0) { status.text = "No hi ha enemics al catàleg."; return; }
        enemyChoiceIndex = (enemyChoiceIndex + delta + enemyChoices.Length) % enemyChoices.Length;
        UpdateObjectChoices();
    }
    void CycleChest(int delta)
    {
        chestChoiceIndex = (chestChoiceIndex + delta + chestChoices.Length) % chestChoices.Length;
        UpdateObjectChoices();
    }
    void UpdateObjectChoices()
    {
        if (enemyChoiceLabel != null) enemyChoiceLabel.text = "Enemic: " + SelectedEnemyId();
        if (chestChoiceLabel != null) chestChoiceLabel.text = "Cofre: " + ChestTier.Label(chestChoices[chestChoiceIndex]);
    }
    void Playtest()
    {
        string target = string.IsNullOrWhiteSpace(nameField.text) ? "Mapa" : nameField.text.Trim();
        if (MapStore.List().Contains(target) && target != currentSavedName)
        { ShowPrompt("Ja existeix un mapa amb este nom. Vols sobreescriure'l abans de provar-lo?", () => { if (SaveAs(target)) BeginPlaytest(); }); return; }
        if (SaveAs(target)) BeginPlaytest();
    }

    void HostOnline()
    {
        if (!MapStore.Validate(map, out var error)) { status.text = error; return; }
        string label = string.IsNullOrWhiteSpace(nameField.text) ? "Mapa" : nameField.text.Trim();
        map.name = label;
        RoomBrowserUI.OpenCreateForMapData(map, label);
    }

    void BeginPlaytest()
    {
        if (!MapStore.Load(map.name, out var saved, out var error) || !MapStore.ValidateForPlay(saved, out error)) { status.text = error; return; }
        MapPlaytest.MapName = map.name;
        MapPlaytest.StartInDungeon = true;
        MapPlaytest.DeleteMapAfterConsume = false;
        RunStats.DontSave = true;
        SceneManager.LoadScene("Dungeon");
    }
    void CopyRegion(int x, int y)
    {
        if (!dragStart.HasValue) { dragStart = new Vector2Int(x,y); status.text = "Tria l'altre cantó de la selecció."; return; }
        int minX=Mathf.Min(x,dragStart.Value.x), maxX=Mathf.Max(x,dragStart.Value.x), minY=Mathf.Min(y,dragStart.Value.y), maxY=Mathf.Max(y,dragStart.Value.y);
        bool expanded;
        do
        {
            expanded = false;
            foreach (var layerCells in new[] { map.layers.ground, map.layers.objects, map.layers.overlay })
            foreach (var cell in layerCells.Where(c => c.x >= minX && c.x <= maxX && c.y >= minY && c.y <= maxY).ToArray())
            {
                var block = BlockCatalog.Instance.blocks.FirstOrDefault(b => b != null && b.id == cell.blockId);
                if (block == null || !block.multiPart) continue;
                foreach (var part in FindPlacedMultipartGroup(layerCells.ToList(), cell, block))
                {
                    if (part.x < minX) { minX = part.x; expanded = true; }
                    if (part.x > maxX) { maxX = part.x; expanded = true; }
                    if (part.y < minY) { minY = part.y; expanded = true; }
                    if (part.y > maxY) { maxY = part.y; expanded = true; }
                }
            }
        } while (expanded);
        clipboard = new MapLayers { ground=Crop(map.layers.ground,minX,minY,maxX,maxY), objects=Crop(map.layers.objects,minX,minY,maxX,maxY), overlay=Crop(map.layers.overlay,minX,minY,maxX,maxY) };
        dragStart = null; status.text = "Regió copiada.";
    }
    static MapCell[] Crop(MapCell[] cells,int minX,int minY,int maxX,int maxY) => cells.Where(c=>c.x>=minX&&c.x<=maxX&&c.y>=minY&&c.y<=maxY)
        .Select(c=> { c.x-=minX; c.y-=minY; return c; }).ToArray();
    void PasteRegion(int x,int y)
    {
        if (clipboard == null) { status.text="Copia una regió primer."; return; }
        PushUndo();
        map.layers.ground=PasteCells(map.layers.ground,clipboard.ground,x,y); map.layers.objects=PasteCells(map.layers.objects,clipboard.objects,x,y); map.layers.overlay=PasteCells(map.layers.overlay,clipboard.overlay,x,y);
        DrawGrid(); status.text="Regió enganxada.";
    }
    MapCell[] PasteCells(MapCell[] target,MapCell[] source,int x,int y)
    {
        var result = new List<MapCell>(target);
        var pasted = new List<MapCell>();
        foreach (var sourceCell in source)
        {
            var cell = sourceCell; cell.x += x; cell.y += y;
            if (cell.x < 0 || cell.y < 0 || cell.x >= map.width || cell.y >= map.height) continue;
            pasted.Add(cell);
        }
        foreach (var cell in pasted) RemovePlacedAt(result, cell.x, cell.y);
        foreach (var cell in pasted) { result.RemoveAll(v => v.x == cell.x && v.y == cell.y); result.Add(cell); }
        return result.ToArray();
    }
    void PlaceKit(string wallId,string floorId,params string[] decorIds)
    {
        var wall=BlockCatalog.Instance.blocks.FirstOrDefault(b=>b.id==wallId); var floor=BlockCatalog.Instance.blocks.FirstOrDefault(b=>b.id==floorId);
        if(wall==null||floor==null){ status.text="Falta una peça del kit."; return; }
        PushUndo(); int w=Mathf.Min(9,map.width), h=Mathf.Min(9,map.height), sx=(map.width-w)/2, sy=(map.height-h)/2;
        var ground=map.layers.ground.Where(c=>c.x<sx||c.x>=sx+w||c.y<sy||c.y>=sy+h).ToList();
        var objects=map.layers.objects.Where(c=>c.x<sx||c.x>=sx+w||c.y<sy||c.y>=sy+h).ToList();
        for(int y=0;y<h;y++) for(int x=0;x<w;x++) { int px=sx+x,py=sy+y; bool edge=x==0||y==0||x==w-1||y==h-1; var cell=new MapCell{x=px,y=py,blockId=edge?wall.id:floor.id}; (edge?objects:ground).Add(cell); }
        Vector2Int[] decorSpots = { new Vector2Int(sx + 2, sy + 2), new Vector2Int(sx + w - 3, sy + 2), new Vector2Int(sx + 2, sy + h - 3), new Vector2Int(sx + w - 3, sy + h - 3) };
        for (int i = 0; i < decorIds.Length && i < decorSpots.Length; i++)
        {
            var decor = BlockCatalog.Instance.blocks.FirstOrDefault(b => b != null && b.id == decorIds[i]);
            if (decor == null) continue;
            var p = decorSpots[i];
            objects.RemoveAll(c => c.x == p.x && c.y == p.y);
            objects.Add(new MapCell { x = p.x, y = p.y, blockId = decor.id });
        }
        map.layers.ground=ground.ToArray(); map.layers.objects=objects.ToArray(); DrawGrid(); status.text="Kit col·locat: "+wallId;
    }
    void Fill(int x, int y)
    {
        if (selected != null && selected.multiPart) { status.text = "No es pot omplir amb un bloc multipart."; return; }
        if (selected == null) return;
        var cells = new List<MapCell>(ActiveCells());
        string original = cells.FirstOrDefault(c => c.x == x && c.y == y).blockId;
        if (original == selected.id) return;
        PushUndo();
        var sourceCells = cells.ToArray();
        var visited = new HashSet<Vector2Int>(); var queue = new Queue<Vector2Int>(); queue.Enqueue(new Vector2Int(x, y));
        while (queue.Count > 0)
        {
            var p = queue.Dequeue(); if (!visited.Add(p) || p.x < 0 || p.y < 0 || p.x >= map.width || p.y >= map.height) continue;
            string id = sourceCells.FirstOrDefault(c => c.x == p.x && c.y == p.y).blockId;
            if (id != original) continue;
            cells.RemoveAll(c => c.x == p.x && c.y == p.y);
            if (selected != null) cells.Add(new MapCell { x = p.x, y = p.y, blockId = selected.id, rot = rotation, flip = flip, mode = ModeToStore(selected) });
            queue.Enqueue(p + Vector2Int.up); queue.Enqueue(p + Vector2Int.down); queue.Enqueue(p + Vector2Int.left); queue.Enqueue(p + Vector2Int.right);
        }
        SetActiveCells(cells.ToArray()); DrawGrid();
    }
    void DrawShape(Vector2Int start, Vector2Int end, bool rectangle)
    {
        if (selected != null && selected.multiPart) { status.text = "No es pot dibuixar una forma amb un bloc multipart."; return; }
        if (selected == null) return;
        var cells = new List<MapCell>(ActiveCells());
        PushUndo();
        int minX = Mathf.Min(start.x, end.x), maxX = Mathf.Max(start.x, end.x);
        int minY = Mathf.Min(start.y, end.y), maxY = Mathf.Max(start.y, end.y);
        var points = new List<Vector2Int>();
        if (rectangle)
        {
            for (int y = minY; y <= maxY; y++) for (int x = minX; x <= maxX; x++)
                if (filledRectangle || x == minX || x == maxX || y == minY || y == maxY) points.Add(new Vector2Int(x,y));
        }
        else
            points.AddRange(TraceLine(start, end));
        foreach (var p in points) { int x=p.x,y=p.y; cells.RemoveAll(c => c.x == x && c.y == y); cells.Add(new MapCell { x = x, y = y, blockId = selected.id, rot = rotation, flip = flip, mode = ModeToStore(selected) }); }
        SetActiveCells(cells.ToArray()); DrawGrid();
    }

    internal static Vector2Int[] TraceLine(Vector2Int start, Vector2Int end)
    {
        var points = new List<Vector2Int>();
        int x = start.x, y = start.y, dx = Mathf.Abs(end.x - x), sx = x < end.x ? 1 : -1;
        int dy = -Mathf.Abs(end.y - y), sy = y < end.y ? 1 : -1, error = dx + dy;
        while (true)
        {
            points.Add(new Vector2Int(x, y));
            if (x == end.x && y == end.y) break;
            int twice = 2 * error;
            if (twice >= dy) { error += dy; x += sx; }
            if (twice <= dx) { error += dx; y += sy; }
        }
        return points.ToArray();
    }

    void Undo()
    {
        if (undo.Count == 0) return;
        redo.Push(Capture()); Restore(undo.Pop());
        DrawGrid();
    }

    void Redo()
    {
        if (redo.Count == 0) return;
        undo.Push(Capture()); Restore(redo.Pop());
        DrawGrid();
    }

    Snapshot Capture() => new Snapshot { ground = map.layers.ground.ToArray(), objects = map.layers.objects.ToArray(), overlay = map.layers.overlay.ToArray(), spawns=map.spawns.ToArray(), chests=map.chests.ToArray(), goal=map.goal == null ? null : new MapGoal { x=map.goal.x,y=map.goal.y } };
    void Restore(Snapshot s) { map.layers.ground = s.ground; map.layers.objects = s.objects; map.layers.overlay = s.overlay; map.spawns=s.spawns; map.chests=s.chests; map.goal=s.goal; }
    void PushUndo() { undo.Push(Capture()); if (undo.Count > 50) { var keep = undo.Reverse().Take(50).Reverse().ToArray(); undo.Clear(); foreach (var s in keep) undo.Push(s); } redo.Clear(); dirty = true; }

    void Save()
    {
        string target = string.IsNullOrWhiteSpace(nameField.text) ? "Mapa" : nameField.text.Trim();
        if (MapStore.List().Contains(target) && target != currentSavedName)
        { ShowPrompt("Ja existeix un mapa amb este nom. Vols sobreescriure'l?", () => SaveAs(target)); return; }
        SaveAs(target);
    }
    // En guardar de debò, la còpia automàtica ja no fa falta: si es quedara, el Creador preguntaria «recuperar-la?» cada vegada que s'obri.
    bool SaveAs(string target) { map.name = target; if (MapStore.Save(map, map.name, out var error)) { currentSavedName=map.name; dirty=false; MapStore.Delete("__autosave"); status.text = "Guardat: " + map.name; return true; } status.text = error; return false; }
    void ShowPrompt(string message, System.Action action) { pendingConfirm=action; promptText.text=message; promptPanel.gameObject.SetActive(true); }
    void ConfirmNewMap()
    {
        if (!int.TryParse(mapWidthField.text, out int width) || !int.TryParse(mapHeightField.text, out int height) ||
            width < 1 || height < 1 || width > MapStore.MaxDimension || height > MapStore.MaxDimension)
        { status.text = "La mida ha d'estar entre 1 i 64 blocs."; return; }
        if (dirty) ShowPrompt("Hi ha canvis sense guardar. Vols començar un mapa nou?", () => NewMap(width, height));
        else NewMap(width, height);
    }
    void RecoverAutosave() { if (MapStore.Load("__autosave",out var recovered,out var error)) { map=recovered; nameField.text=map.name; mapWidthField.text=map.width.ToString(); mapHeightField.text=map.height.ToString(); currentSavedName=null; dirty=true; DrawGrid(); status.text="Còpia automàtica recuperada; guarda-la amb un nom."; } else status.text=error; }
    void ConfirmExit() { if (dirty) ShowPrompt("Hi ha canvis sense guardar. Vols eixir igualment?", LeaveEditor); else LeaveEditor(); }
    void LeaveEditor() { MapStore.Delete("__autosave"); SceneManager.LoadScene("MainMenu"); } // eixir a consciència: la còpia automàtica és per a quan el joc es tanca de cop
    void ExportCode()
    {
        if (!MapShare160.Encode(map, out var code, out var error)) { status.text = error; return; }
        GUIUtility.systemCopyBuffer = code; status.text = "Codi CVM1 copiat al portapapers.";
    }
    void ImportCode()
    {
        if (!MapShare160.Decode(GUIUtility.systemCopyBuffer, out var imported, out var error)) { status.text = error; return; }
        map = imported; nameField.text = map.name; mapWidthField.text=map.width.ToString(); mapHeightField.text=map.height.ToString(); currentSavedName=null; dirty=true; undo.Clear(); redo.Clear(); DrawGrid(); status.text = "Codi importat. Guarda'l per conservar-lo.";
    }
    string SharePath()
    {
        string path = sharePathField.text.Trim();
        if (string.IsNullOrEmpty(path)) path = System.IO.Path.Combine(Application.persistentDataPath, "Mapes", map.name + ".canicamap");
        if (System.IO.Path.GetExtension(path).Length == 0) path += ".canicamap";
        return path;
    }
    bool fileDialogOpen;
    // Ruta buida i selector del sistema disponible (Windows/Linux): s'obri el selector. Amb la ruta escrita, es fa directament (com sempre).
    void ExportFile()
    {
        if (string.IsNullOrWhiteSpace(sharePathField.text) && MapFileDialog160.Available) { StartCoroutine(ChooseFileThen(true)); return; }
        ExportToPath(SharePath());
    }
    void ImportFile()
    {
        if (string.IsNullOrWhiteSpace(sharePathField.text) && MapFileDialog160.Available) { StartCoroutine(ChooseFileThen(false)); return; }
        ImportFromPath(SharePath());
    }
    System.Collections.IEnumerator ChooseFileThen(bool save)
    {
        if (fileDialogOpen) yield break;
        fileDialogOpen = true;
        status.text = save ? "Tria on guardar el fitxer (finestra del sistema; pot quedar darrere)..." : "Tria el fitxer a importar (finestra del sistema)...";
        string chosen = null;
        yield return MapFileDialog160.Run(save, map.name, p => chosen = p);
        fileDialogOpen = false;
        if (chosen == null) { status.text = "No s'ha pogut obrir el selector del sistema. Escriu la ruta a mà."; yield break; }
        if (chosen.Length == 0) { status.text = save ? "Exportació cancel·lada." : "Importació cancel·lada."; yield break; }
        if (save && System.IO.Path.GetExtension(chosen).Length == 0) chosen += ".canicamap";
        sharePathField.text = chosen;
        if (save) ExportToPath(chosen); else ImportFromPath(chosen);
    }
    void ExportToPath(string path)
    {
        if (MapShare160.ExportFile(map, path, out var error)) status.text = "Exportat: " + path; else status.text = error;
    }
    void ImportFromPath(string path)
    {
        if (!MapShare160.ImportFile(path, out var imported, out var error)) { status.text = error; return; }
        map = imported; nameField.text = map.name; mapWidthField.text=map.width.ToString(); mapHeightField.text=map.height.ToString(); currentSavedName=null; dirty=true; undo.Clear(); redo.Clear(); DrawGrid(); status.text = "Fitxer importat: " + map.name;
    }

    void Load()
    {
        var names = MapStore.List();
        if (names.Length == 0) { status.text = "Encara no hi ha mapes guardats."; return; }
        if (mapListPanel != null) Destroy(mapListPanel.gameObject);
        mapListPanel = UIKit.Box(uiRoot, Vector2.zero, new Vector2(720, 620), new Color(.04f, .06f, .09f, .98f), "Llista mapes guardats");
        UIKit.Text(mapListPanel, "OBRIR MAPA", new Vector2(0, 270), new Vector2(620, 38), 24, TextAlignmentOptions.Center, UIKit.Gold);
        var content = UIKit.ScrollList(mapListPanel, new Vector2(0, -5), new Vector2(660, 500), out _, 4);
        int i = 0;
        foreach (string savedName in names)
        {
            string captured = savedName;
            if (!MapStore.Load(captured, out var savedMap, out _)) continue;
            var row = UIKit.ListRow(content, 52, i++ % 2 == 0 ? UIKit.Row : UIKit.RowAlt);
            row.name = "Mapa guardat " + captured;
            var button = row.gameObject.AddComponent<Button>();
            button.onClick.AddListener(() => LoadSavedMap(captured));
            var modified = MapStore.LastModifiedUtc(captured);
            string date = modified == System.DateTime.MinValue ? "data desconeguda" : modified.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
            var label = UIKit.Text(row, captured + "  ·  " + savedMap.width + "×" + savedMap.height + "  ·  " + date,
                Vector2.zero, new Vector2(620, 46), 16, TextAlignmentOptions.MidlineLeft, UIKit.TextColor);
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }
        UIKit.Button(mapListPanel, "TANCAR", new Vector2(0, -275), new Vector2(150, 42), () => { Destroy(mapListPanel.gameObject); mapListPanel = null; }, UIKit.Style.Normal, 15);
    }

    void LoadSavedMap(string savedName)
    {
        if (mapListPanel != null) { Destroy(mapListPanel.gameObject); mapListPanel = null; }
        if (MapStore.Load(savedName, out map, out var error)) { nameField.text = savedName; mapWidthField.text=map.width.ToString(); mapHeightField.text=map.height.ToString(); currentSavedName = savedName; dirty = false; DrawGrid(); CentreView(); status.text = "Obert: " + savedName; }
        else status.text = error;
    }
}
