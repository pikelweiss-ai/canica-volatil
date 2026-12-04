using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// v1.7: la paleta de blocs en graella amb desplegable de famílies, i el selector de CAPA (paret · terra · objecte)
// (conclusions del consell: Docs/Consell/2026-11-29-creador)
public sealed partial class MapEditor
{
    const int TileColumns = 4;
    string familyChosen = "";                 // "" = totes les famílies
    RectTransform familyList;                 // el desplegable
    UIKit.UIButton familyButton, tabAll, tabFavorites, tabRecent;
    TMP_Text paletteCaption;
    string paletteHover;
    readonly Dictionary<string, Image> tileBacks = new Dictionary<string, Image>();

    internal MapData MapForTest => map;

    static BlockData[] AllBlocks => BlockCatalog.Instance.blocks.Where(b => b != null).ToArray();

    void BuildPaletteControls(RectTransform panel)
    {
        searchField = UIKit.Input(panel, new Vector2(0, 238), new Vector2(236, 36), "Busca un bloc...", 40, fontSize: 15);
        searchField.onValueChanged.AddListener(_ => BuildPalette());
        familyButton = UIKit.Button(panel, "FAMÍLIA", new Vector2(0, 197), new Vector2(236, 36), ToggleFamilyList, UIKit.Style.Normal, 14);
        tabAll = UIKit.Button(panel, "VISTA: TOTS", new Vector2(-80, 157), new Vector2(76, 32), () => SetPaletteMode(0), UIKit.Style.Normal, 11);
        tabFavorites = UIKit.Button(panel, "FAVORITS", new Vector2(0, 157), new Vector2(76, 32), () => SetPaletteMode(1), UIKit.Style.Normal, 11);
        tabRecent = UIKit.Button(panel, "RECENTS", new Vector2(80, 157), new Vector2(76, 32), () => SetPaletteMode(2), UIKit.Style.Normal, 11);
        tabAll.SetLabel("TOTS");
        Tip(familyButton.rect, "FAMÍLIA"); Tip(tabAll.rect, "TOTS"); Tip(tabFavorites.rect, "FAVORITS"); Tip(tabRecent.rect, "RECENTS");
        palette = UIKit.ScrollList(panel, new Vector2(0, -62), new Vector2(240, 398), out _, 4);
        var caption = UIKit.Box(panel, new Vector2(0, -278), new Vector2(240, 34), new Color(.02f, .05f, .08f, 1f), "Nom del bloc");
        caption.GetComponent<Image>().raycastTarget = false;
        paletteCaption = UIKit.Text(caption, "", Vector2.zero, new Vector2(232, 32), 13, TextAlignmentOptions.Center, UIKit.Gold);
        paletteCaption.enableAutoSizing = true; paletteCaption.fontSizeMin = 9; paletteCaption.fontSizeMax = 13;
        UpdateFamilyButton();
        UpdateTabs();
    }

    void SetPaletteMode(int mode)
    {
        paletteMode = mode;
        UpdateTabs();
        BuildPalette();
    }

    void UpdateTabs()
    {
        var tabs = new[] { tabAll, tabFavorites, tabRecent };
        for (int i = 0; i < tabs.Length; i++)
            if (tabs[i] != null) tabs[i].SetStyle(i == paletteMode ? UIKit.Style.Primary : UIKit.Style.Normal);
    }

    void UpdateFamilyButton()
    {
        if (familyButton != null) familyButton.SetLabel((string.IsNullOrEmpty(familyChosen) ? "TOTES LES FAMÍLIES" : familyChosen.ToUpperInvariant()) + "   ▼");
    }

    // El desplegable: cada família amb el dibuix d'un dels seus blocs i quants en té
    void ToggleFamilyList()
    {
        if (familyList != null) { Destroy(familyList.gameObject); familyList = null; return; }
        familyList = UIKit.Box(palettePanel, new Vector2(0, -52), new Vector2(240, 456), new Color(.02f, .04f, .07f, .99f), "Desplegable de famílies");
        var outline = familyList.gameObject.AddComponent<Outline>(); outline.effectColor = UIKit.Gold; outline.effectDistance = new Vector2(2, -2);
        var content = UIKit.ScrollList(familyList, Vector2.zero, new Vector2(232, 448), out _, 3);
        var families = AllBlocks.GroupBy(b => b.family).OrderBy(g => g.Key).ToList();
        FamilyRow(content, "", "TOTES LES FAMÍLIES", AllBlocks.Length, null);
        foreach (var family in families)
            FamilyRow(content, family.Key, family.Key, family.Count(), (family.FirstOrDefault(b => b.passable == false && b.fullBlock) ?? family.First()).sprite);
    }

    void FamilyRow(Transform content, string value, string label, int count, Sprite sprite)
    {
        var row = UIKit.ListRow(content, 38, familyChosen == value ? new Color(.45f, .34f, .1f) : UIKit.Row);
        row.name = "Família " + (value == "" ? "totes" : value);
        var button = row.gameObject.AddComponent<Button>();
        button.onClick.AddListener(() => { familyChosen = value; ToggleFamilyList(); UpdateFamilyButton(); BuildPalette(); });
        if (sprite != null) UIKit.Picture(row, sprite, new Vector2(-88, 0), new Vector2(28, 28));
        var text = UIKit.Text(row, label, new Vector2(8, 0), new Vector2(150, 32), 14, TextAlignmentOptions.MidlineLeft, UIKit.TextColor);
        text.textWrappingMode = TextWrappingModes.NoWrap; text.enableAutoSizing = true; text.fontSizeMin = 9; text.fontSizeMax = 14;
        UIKit.Text(row, count.ToString(), new Vector2(92, 0), new Vector2(40, 30), 12, TextAlignmentOptions.MidlineRight, UIKit.Muted);
    }

    void BuildPalette()
    {
        UIKit.Clear(palette);
        tileBacks.Clear();
        string search = searchField.text.Trim();
        var favorites = ReadPaletteIds("Canica.MapEditor.Favorites");
        var recent = ReadPaletteIds("Canica.MapEditor.Recent");
        var blocks = AllBlocks
            .Where(b => string.IsNullOrEmpty(search) || b.displayName.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) >= 0 || b.family.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) >= 0)
            .Where(b => string.IsNullOrEmpty(familyChosen) || b.family == familyChosen)
            .Where(b => paletteMode != 1 || favorites.Contains(b.id))
            .Where(b => paletteMode != 2 || recent.Contains(b.id))
            .OrderBy(b => b.family).ThenBy(b => b.displayName).ToList();
        if (blocks.Count == 0)
        {
            var empty = UIKit.ListRow(palette, 70, UIKit.Row);
            UIKit.Text(empty, paletteMode == 1 ? "Encara no tens favorits.\nClica l'estrella d'un bloc." : paletteMode == 2 ? "Encara no has usat cap bloc." : "Cap bloc amb eixe nom.",
                Vector2.zero, new Vector2(210, 66), 13, TextAlignmentOptions.Center, UIKit.Muted);
            return;
        }
        foreach (var family in blocks.GroupBy(b => b.family))
        {
            if (string.IsNullOrEmpty(familyChosen))
            {
                var title = UIKit.ListRow(palette, 22, new Color(.08f, .2f, .26f));
                UIKit.Text(title, family.Key.ToUpperInvariant() + "  ·  " + family.Count(), Vector2.zero, new Vector2(210, 20), 12, TextAlignmentOptions.Center, UIKit.Gold);
            }
            RectTransform row = null; int column = 0;
            foreach (var block in family)
            {
                if (row == null || column == TileColumns) { row = UIKit.ListRow(palette, 52, Color.clear); column = 0; }
                Tile(row, block, (column - (TileColumns - 1) / 2f) * 55f, favorites.Contains(block.id));
                column++;
            }
        }
        MarkSelectedTile();
    }

    void Tile(RectTransform row, BlockData block, float x, bool favorite)
    {
        var back = UIKit.Box(row, new Vector2(x, 0), new Vector2(51, 51), new Color(.12f, .22f, .28f), "Bloc " + block.id);
        tileBacks[block.id] = back.GetComponent<Image>();
        var button = back.gameObject.AddComponent<Button>();
        button.onClick.AddListener(() => { PickBlock(block); });
        var hover = back.gameObject.AddComponent<TileHover>(); hover.owner = this; hover.label = block.displayName + "  ·  " + block.family;
        UIKit.Picture(back, block.sprite, Vector2.zero, new Vector2(42, 42));
        var star = UIKit.Button(back, "", new Vector2(17, 17), new Vector2(17, 17), () => ToggleFavorite(block.id), UIKit.Style.Ghost, 12, false);
        star.rect.name = "Favorit " + block.id;
        star.image.color = favorite ? new Color(.3f, .22f, .02f, .95f) : new Color(0f, 0f, 0f, .45f);
        var mark = UIKit.Picture(star.rect, TrailParticleEmitter.SpriteFor(TrailShape.Stars), Vector2.zero, new Vector2(10, 10));
        mark.color = favorite ? UIKit.Gold : new Color(1f, 1f, 1f, .55f);
        star.button.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    sealed class TileHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public MapEditor owner;
        public string label;
        public void OnPointerEnter(PointerEventData e) => owner.paletteHover = label;
        public void OnPointerExit(PointerEventData e) { if (owner.paletteHover == label) owner.paletteHover = null; }
    }

    void PickBlock(BlockData block)
    {
        // v1.7.1: clicar un altre cop el bloc que ja tens triat el desselecciona
        if (selected != null && selected.id == block.id)
        {
            selected = null;
            status.text = "Cap bloc triat";
            MarkSelectedTile();
            return;
        }
        selected = block;
        chosenMode = DefaultMode(block);
        status.text = "";
        eraseMode = false;
        RememberRecent(block.id);
        MarkSelectedTile();
    }

    void MarkSelectedTile()
    {
        foreach (var entry in tileBacks)
            if (entry.Value != null) entry.Value.color = selected != null && entry.Key == selected.id ? UIKit.Gold : new Color(.12f, .22f, .28f);
    }

    // ---------------------------------------------------------------- selector de capa
    enum PlaceLayer { Paret, Terra, Objecte }
    PlaceLayer chosenMode = PlaceLayer.Terra;
    RectTransform layerPanel;
    TMP_Text layerTitle;
    readonly UIKit.UIButton[] layerButtons = new UIKit.UIButton[3];
    readonly TMP_Text[] layerNotes = new TMP_Text[3];

    // Un bloc que ompli la casella pot ser paret o terra; un objecte, només objecte
    static bool IsWholeBlock(BlockData block) => block != null && !block.multiPart && WallLook.Measure(block.sprite).IsWall;

    static List<PlaceLayer> ModesFor(BlockData block) => IsWholeBlock(block)
        ? new List<PlaceLayer> { PlaceLayer.Paret, PlaceLayer.Terra } : new List<PlaceLayer> { PlaceLayer.Objecte };

    static PlaceLayer DefaultMode(BlockData block) => !IsWholeBlock(block) ? PlaceLayer.Objecte : block.passable ? PlaceLayer.Terra : PlaceLayer.Paret;

    // Allò que es guarda a la casella: 0 = com és el bloc · 1 = paret · 2 = terra
    int ModeToStore(BlockData block)
    {
        if (!IsWholeBlock(block)) return 0;
        if (chosenMode == PlaceLayer.Paret) return block.passable ? MapCell.Wall : MapCell.AsBlock;
        return block.passable ? MapCell.AsBlock : MapCell.Floor;
    }

    EditLayer LayerOf(BlockData block)
    {
        if (!IsWholeBlock(block)) return LayerFor(block);
        return chosenMode == PlaceLayer.Paret ? EditLayer.Objects : EditLayer.Ground;
    }

    bool PaintingWithBlock => !eraseMode && selected != null && placeMode == PlaceMode.Blocks &&
        (tool == EditTool.Paint || tool == EditTool.Fill || tool == EditTool.Rectangle || tool == EditTool.Line);

    void BuildLayerSelector()
    {
        layerPanel = UIKit.Box(uiRoot, new Vector2(-692, -78), new Vector2(150, 436), UIKit.Panel, "Selector de capa");
        var handle = UIKit.Box(layerPanel, new Vector2(0, 205), new Vector2(140, 24), UIKit.ButtonColor, "Mou el selector");
        handle.gameObject.AddComponent<PanelDrag>().Initialize((RectTransform)uiRoot, layerPanel);
        UIKit.Text(handle, "ARROSSEGA PER A MOURE", Vector2.zero, new Vector2(138, 20), 9, TextAlignmentOptions.Center, UIKit.TextColor);
        layerTitle = UIKit.Text(layerPanel, "CAPA", new Vector2(0, 177), new Vector2(142, 28), 15, TextAlignmentOptions.Center, UIKit.Gold);
        string[] names = { "PARET", "TERRA", "OBJECTE" };
        for (int i = 0; i < 3; i++)
        {
            var mode = (PlaceLayer)i;
            var button = UIKit.Button(layerPanel, names[i], new Vector2(0, 98 - i * 128), new Vector2(136, 118), () => ChooseLayer(mode), UIKit.Style.Normal, 17);
            button.label.rectTransform.sizeDelta = new Vector2(130, 24);
            button.label.rectTransform.anchoredPosition = new Vector2(0, -23);
            CreatorIcons.Attach(button.rect, names[i], new Vector2(0, 20), 54f);
            layerNotes[i] = UIKit.Text(button.rect, "", new Vector2(0, -45), new Vector2(130, 20), 11, TextAlignmentOptions.Center, UIKit.Muted);
            layerButtons[i] = button;
            Tip(button.rect, names[i]);
        }
    }

    void ChooseLayer(PlaceLayer mode)
    {
        chosenMode = mode;
        if (PaintingWithBlock) layer = LayerOf(selected);
        else layer = mode == PlaceLayer.Paret ? EditLayer.Objects : mode == PlaceLayer.Terra ? EditLayer.Ground : EditLayer.Overlay;
        status.text = PaintingWithBlock ? "El bloc es posarà com a " + mode.ToString().ToUpperInvariant() : "Capa activa: " + LayerName(layer);
    }

    void UpdateLayerSelector()
    {
        if (layerPanel == null || !layerPanel.gameObject.activeSelf) return;
        bool painting = PaintingWithBlock;
        string title = painting ? "COM EL POSE?" : "CAPA ACTIVA";
        if (layerTitle.text != title) layerTitle.text = title;
        var allowed = painting ? ModesFor(selected) : new List<PlaceLayer> { PlaceLayer.Paret, PlaceLayer.Terra, PlaceLayer.Objecte };
        var current = painting ? chosenMode : layer == EditLayer.Objects ? PlaceLayer.Paret : layer == EditLayer.Ground ? PlaceLayer.Terra : PlaceLayer.Objecte;
        for (int i = 0; i < 3; i++)
        {
            var mode = (PlaceLayer)i;
            bool can = allowed.Contains(mode), on = can && mode == current;
            var button = layerButtons[i];
            if (button.button.interactable != can) button.button.interactable = can;
            var color = on ? UIKit.Gold : can ? new Color(.14f, .27f, .34f) : new Color(.07f, .1f, .13f);
            if (button.image.color != color) button.image.color = color;
            var ink = on ? UIKit.Ink : can ? UIKit.TextColor : UIKit.Dim;
            if (button.label.color != ink) button.label.color = ink;
            string note = !can ? "no disponible" : painting ? (mode == PlaceLayer.Paret ? "para el pas" : mode == PlaceLayer.Terra ? "es trepitja" : "damunt del terra")
                : (mode == PlaceLayer.Paret ? "parets" : mode == PlaceLayer.Terra ? "terres" : "coses de damunt");
            if (layerNotes[i].text != note) layerNotes[i].text = note;
            layerNotes[i].color = on ? UIKit.Ink : UIKit.Muted;
        }
        string caption = paletteHover ?? (selected != null ? selected.displayName : "Tria un bloc");
        if (paletteCaption != null && paletteCaption.text != caption) paletteCaption.text = caption;
    }

    sealed class PanelDrag : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        RectTransform root, panel;
        Vector2 offset;
        public void Initialize(RectTransform canvas, RectTransform target) { root = canvas; panel = target; }
        public void OnBeginDrag(PointerEventData e)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(root, e.position, e.pressEventCamera, out var pointer)) offset = panel.anchoredPosition - pointer;
        }
        public void OnDrag(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, e.position, e.pressEventCamera, out var pointer)) return;
            Vector2 at = pointer + offset, half = panel.rect.size * .5f;
            at.x = Mathf.Clamp(at.x, root.rect.xMin + half.x, root.rect.xMax - half.x);
            at.y = Mathf.Clamp(at.y, root.rect.yMin + half.y, root.rect.yMax - half.y);
            panel.anchoredPosition = at;
        }
    }
}
