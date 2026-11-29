using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// v1.7: el Creador més clar (conclusions del consell, Docs/Consell/2026-11-29-creador).
//  · Barres per grups amb icones · l'eina triada es veu en daurat · ajuda en passar el ratolí i pista a baix
//  · el zoom arriba a la MATEIXA mida de casella en tots els mapes i acosta cap al ratolí · clic dret esborra
public sealed partial class MapEditor
{
    // Mida màxima d'una casella en la interfície, siga quina siga la mida del mapa
    public const float MaxCellOnScreen = 96f;

    sealed class ToolButton { public UIKit.UIButton ui; public System.Func<bool> active; public bool toggle; }
    readonly List<ToolButton> toolbar = new List<ToolButton>();
    RectTransform tipPanel;
    TMP_Text tipText, hintText;
    RectTransform tipTarget;
    string tipWanted;
    float tipAt;
    bool rightErasing;

    // Cada ajuda: el nom (i la tecla) i, davall, com s'usa
    static readonly Dictionary<string, string> Tips = new Dictionary<string, string>
    {
        { "NOU MAPA", "<color=#FFD35A><b>NOU MAPA</b></color>\n1. Escriu l'ample i l'alt als dos quadres (1 a 64).\n2. Clica. Si tens canvis sense guardar, et pregunta." },
        { "OBRIR", "<color=#FFD35A><b>OBRIR</b></color>\nTria un dels mapes guardats de la llista." },
        { "GUARDAR", "<color=#FFD35A><b>GUARDAR  [Ctrl+S]</b></color>\n1. Posa-li un nom al quadre (no «Mapa»).\n2. Clica. Si el nom ja existix, et demana confirmar." },
        { "PROVAR SOL", "<color=#FFD35A><b>PROVAR SOL</b></color>\nGuarda i juga el mapa de veres. Cal haver posat JUGADOR.\nDins, el botó de tornar et du una altra vegada a l'editor." },
        { "HOST ONLINE", "<color=#FFD35A><b>HOST ONLINE</b></color>\nCrea una sala amb este mapa perquè hi entren els amics." },
        { "COPIAR CODI", "<color=#FFD35A><b>COPIAR CODI</b></color>\nCopia un codi del mapa. Apega'l en un xat per a compartir-lo." },
        { "IMPORTAR CODI", "<color=#FFD35A><b>IMPORTAR CODI</b></color>\n1. Copia el codi que t'han enviat.\n2. Clica ací. Després guarda'l amb un nom." },
        { "AJUDA", "<color=#FFD35A><b>AJUDA  [F1]</b></color>\nLa guia sencera, amb com fer el primer mapa." },
        { "EIXIR", "<color=#FFD35A><b>EIXIR</b></color>\nTorna al menú. Si no has guardat, et pregunta." },
        { "PINTAR", "<color=#FFD35A><b>PINTAR  [1]</b></color>\n1. Tria un bloc a la paleta.\n2. Al selector de l'esquerra: PARET, TERRA o OBJECTE.\n3. Clica o arrossega. El clic dret esborra sense canviar d'eina." },
        { "ESBORRAR", "<color=#FFD35A><b>ESBORRAR  [2]</b></color>\nClica o arrossega. Només lleva la CAPA ACTIVA del selector\n(parets, terres o coses de damunt). També val el clic dret." },
        { "OMPLIR", "<color=#FFD35A><b>OMPLIR  [3]</b></color>\n1. Tria un bloc.\n2. Clica una zona: canvia totes les caselles iguals que es toquen.\nÚtil per a posar el terra de colp en un mapa nou." },
        { "RECTANGLE", "<color=#FFD35A><b>RECTANGLE  [4]</b></color>\n1. Clica un cantó.\n2. Clica el cantó contrari. (Clic dret: cancel·lar.)\nAmb R. PLE/BUIT tries si va ple o només la vora." },
        { "R. PLE/BUIT", "<color=#FFD35A><b>RECTANGLE PLE o BUIT</b></color>\nVerd = ple (per a terres). Apagat = només la vora\n(perfecte per a les parets d'una habitació)." },
        { "LÍNIA", "<color=#FFD35A><b>LÍNIA  [5]</b></color>\n1. Clica on comença.\n2. Clica on acaba. Fa una línia recta o en diagonal." },
        { "COMPTAGOTES", "<color=#FFD35A><b>COMPTAGOTES  [6]</b></color>\nClica un bloc ja posat: l'agafes tal com està (paret o terra)\ni ja pots pintar amb ell." },
        { "COPIAR", "<color=#FFD35A><b>COPIAR  [7]</b></color>\n1. Clica un cantó de la zona.\n2. Clica el cantó contrari. Es copien totes les capes.\n3. Després usa ENGANXAR." },
        { "ENGANXAR", "<color=#FFD35A><b>ENGANXAR</b></color>\nClica on vols la còpia: la casella que cliques és el\ncantó de BAIX a l'ESQUERRA del que enganxes." },
        { "NETEJAR ZONA", "<color=#FFD35A><b>NETEJAR ZONA</b></color>\nClica dos cantons: s'esborra TOT el de dins (blocs de totes\nles capes, enemics, cofres...). Ctrl+Z ho recupera." },
        { "ROTAR POSAT", "<color=#FFD35A><b>ROTAR POSAT</b></color>\nClica un bloc que ja és al mapa per a girar-lo un quart." },
        { "VOLTEJAR POSAT", "<color=#FFD35A><b>VOLTEJAR POSAT</b></color>\nClica un bloc del mapa per a fer-ne l'espill." },
        { "DESFER", "<color=#FFD35A><b>DESFER  [Ctrl+Z]</b></color>\nDesfà l'últim canvi (fins a 50)." },
        { "REFER", "<color=#FFD35A><b>REFER  [Ctrl+Y]</b></color>\nTorna a fer el que acabes de desfer." },
        { "JUGADOR", "<color=#FFD35A><b>JUGADOR</b></color>\nClica la casella on comença la partida. Només n'hi ha un:\nsi cliques en un altre lloc, es mou. Sense ell no es pot jugar." },
        { "ENEMIC", "<color=#FFD35A><b>ENEMIC</b></color>\n1. Tria quin amb les fletxes < >.\n2. Clica on vols que estiga. Cada clic en posa un." },
        { "COFRE", "<color=#FFD35A><b>COFRE</b></color>\n1. Tria la qualitat amb les fletxes < >.\n2. Clica on vols el cofre. Dona armes i cures." },
        { "FINAL", "<color=#FFD35A><b>FINAL</b></color>\nEl portal que acaba el mapa. Posa'l lluny del jugador." },
        { "MERCADER", "<color=#FFD35A><b>MERCADER</b></color>\nVen cures, una arma i un amulet. Deixa lliure la casella\nde davall: hi va el seu taulell. (La màquina expenedora és un bloc.)" },
        { "CAPA", "<color=#FFD35A><b>CAPA ACTIVA</b></color>\nCanvia entre terres, parets i coses de damunt.\nÉs la capa que s'esborra, es gira o es copia." },
        { "V. CAPA", "<color=#FFD35A><b>VORE LA CAPA</b></color>\nAmaga o ensenya la capa activa, per a vore què hi ha davall." },
        { "ROTAR", "<color=#FFD35A><b>ROTAR  [R]</b></color>\nGira el bloc ABANS de posar-lo. Amb la tecla F, l'espill." },
        { "GRAELLA", "<color=#FFD35A><b>GRAELLA</b></color>\nEnsenya o amaga la quadrícula, per a vore com queda." },
        { "HITBOXES", "<color=#FFD35A><b>HITBOXES</b></color>\nPinta de roig el que para el pas. Revisa-ho abans de jugar." },
        { "CENTRAR", "<color=#FFD35A><b>CENTRAR  [0]</b></color>\nTorna a vore tot el mapa. La roda acosta cap al ratolí\ni amb WASD o el botó del mig mous la vista." },
        { "PARET", "<color=#FFD35A><b>PARET</b></color>\nEl bloc PARA EL PAS i es veu alçat, amb contorn negre.\nUsa-ho per a murs, encara que siga un bloc de terra." },
        { "TERRA", "<color=#FFD35A><b>TERRA</b></color>\nEl bloc ES TREPITJA i va davall de tot.\nTambé pots posar com a terra un bloc de paret." },
        { "OBJECTE", "<color=#FFD35A><b>OBJECTE</b></color>\nCoses que no omplin la casella (barrils, mobles, flors).\nVan damunt del terra: posa primer el terra." },
        { "KIT CASTELL", "<color=#FFD35A><b>KIT CASTELL</b></color>\nPosa al mig del mapa una sala de 9×9 ja feta.\nEsborra el que hi haja davall (Ctrl+Z ho desfà)." },
        { "KIT CASA", "<color=#FFD35A><b>KIT CASA</b></color>\nPosa al mig del mapa una casa de 9×9.\nEsborra el que hi haja davall (Ctrl+Z ho desfà)." },
        { "KIT SUPERMERCAT", "<color=#FFD35A><b>KIT SUPERMERCAT</b></color>\nPosa al mig del mapa un supermercat de 9×9.\nEsborra el que hi haja davall (Ctrl+Z ho desfà)." },
        { "FAMÍLIA", "<color=#FFD35A><b>FAMÍLIES</b></color>\nObri la llista de famílies de blocs per a trobar-los abans." },
        { "FAVORITS", "<color=#FFD35A><b>FAVORITS</b></color>\nEls blocs que has marcat amb l'estrella de la cantonada." },
        { "RECENTS", "<color=#FFD35A><b>RECENTS</b></color>\nEls últims blocs que has usat." },
        { "TOTS", "<color=#FFD35A><b>TOTS</b></color>\nTots els blocs, agrupats per família." },
    };

    void BuildToolbar()
    {
        UIKit.Text(uiRoot, "CREADOR DE MAPES", new Vector2(0, 430), new Vector2(900, 40), 28, TextAlignmentOptions.Center, UIKit.Gold);

        // ---------- Fila d'arxiu i prova ----------
        const float top = 386f;
        nameField = UIKit.Input(uiRoot, new Vector2(-689, top), new Vector2(146, 40), "Nom del mapa", 40, fontSize: 15);
        mapWidthField = UIKit.Input(uiRoot, new Vector2(-587, top), new Vector2(50, 40), "An.", 2, fontSize: 18);
        mapWidthField.text = map.width.ToString();
        UIKit.Text(uiRoot, "×", new Vector2(-552, top), new Vector2(18, 36), 20, TextAlignmentOptions.Center, UIKit.TextColor);
        mapHeightField = UIKit.Input(uiRoot, new Vector2(-517, top), new Vector2(50, 40), "Alt.", 2, fontSize: 18);
        mapHeightField.text = map.height.ToString();
        foreach (var size in new[] { mapWidthField, mapHeightField })
        {   // el quadre és menut: el marge normal només deixava vore mig número
            size.textViewport.offsetMin = new Vector2(3f, 2f); size.textViewport.offsetMax = new Vector2(-3f, -2f);
            size.textComponent.alignment = TextAlignmentOptions.Center;
            ((TMP_Text)size.placeholder).alignment = TextAlignmentOptions.Center;
        }
        TopButton("NOU MAPA", -420, 118, ConfirmNewMap, UIKit.Style.Normal);
        TopButton("OBRIR", -305, 100, Load, UIKit.Style.Normal);
        TopButton("GUARDAR", -188, 122, Save, UIKit.Style.Primary);
        TopButton("PROVAR SOL", -36, 140, Playtest, UIKit.Style.Primary);
        TopButton("HOST ONLINE", 114, 148, HostOnline, UIKit.Style.Success);
        TopButton("COPIAR CODI", 272, 144, ExportCode, UIKit.Style.Normal);
        TopButton("IMPORTAR CODI", 432, 164, ImportCode, UIKit.Style.Normal);
        TopButton("AJUDA", 574, 104, ToggleHelp, UIKit.Style.Normal);
        TopButton("EIXIR", 690, 100, ConfirmExit, UIKit.Style.Ghost);

        // ---------- Eines ----------
        const float tools = 300f;
        GroupBack("EINES DE PINTAR", -672, 640, tools);
        GroupBack("SELECCIÓ", 0, 460, tools);
        GroupBack("HISTORIAL", 488, 184, tools);
        float x = -626f;
        foreach (var name in new[] { "PINTAR", "ESBORRAR", "OMPLIR", "RECTANGLE", "R. PLE/BUIT", "LÍNIA", "COMPTAGOTES" })
        {
            string action = name;
            if (action == "R. PLE/BUIT") Tool(action, x, tools, 86, () => SelectTool(action), () => filledRectangle, toggle: true);
            else Tool(action, x, tools, 86, () => SelectTool(action), () => IsToolSelected(action));
            x += 92f;
        }
        x = 46f;
        foreach (var name in new[] { "COPIAR", "ENGANXAR", "NETEJAR ZONA", "ROTAR POSAT", "VOLTEJAR POSAT" })
        {
            string action = name;
            Tool(action, x, tools, 86, () => SelectTool(action), () => IsToolSelected(action));
            x += 92f;
        }
        Tool("DESFER", 534, tools, 86, () => SelectTool("DESFER"));
        Tool("REFER", 626, tools, 86, () => SelectTool("REFER"));

        // ---------- Objectes del joc ----------
        const float objects = 216f;
        GroupBack("OBJECTES DEL JOC", -672, 796, objects);
        GroupBack("CAPES I VISTA", 140, 532, objects);
        x = -628f;
        Tool("JUGADOR", x, objects, 80, () => SelectTool("JUGADOR"), () => placeMode == PlaceMode.Player); x += 84f;
        Tool("ENEMIC", x, objects, 80, () => SelectTool("ENEMIC"), () => placeMode == PlaceMode.Enemy); x += 56f;
        Stepper("ENEMIC −", "<", x, objects, () => CycleEnemy(-1));
        enemyChoiceLabel = Choice(x + 78f, objects, 124);
        Stepper("ENEMIC +", ">", x + 156f, objects, () => CycleEnemy(1)); x += 214f;
        Tool("COFRE", x, objects, 80, () => SelectTool("COFRE"), () => placeMode == PlaceMode.Chest); x += 56f;
        Stepper("COFRE −", "<", x, objects, () => CycleChest(-1));
        chestChoiceLabel = Choice(x + 71f, objects, 110);
        Stepper("COFRE +", ">", x + 142f, objects, () => CycleChest(1)); x += 200f;
        Tool("FINAL", x, objects, 78, () => SelectTool("FINAL"), () => placeMode == PlaceMode.Goal); x += 84f;
        Tool("MERCADER", x, objects, 82, () => SelectTool("MERCADER"), () => placeMode == PlaceMode.Merchant);

        x = 186f;
        Tool("CAPA", x, objects, 84, () => SelectTool("CAPA")); x += 88f;
        Tool("V. CAPA", x, objects, 84, () => SelectTool("V. CAPA"), () => !layerVisible[(int)layer], toggle: true); x += 88f;
        Tool("ROTAR", x, objects, 84, () => rotation = (rotation + 1) % 4); x += 88f;
        Tool("GRAELLA: SÍ", x, objects, 84, ToggleGrid, () => gridVisible, toggle: true, icon: "GRAELLA"); x += 88f;
        Tool("HITBOXES: NO", x, objects, 84, ToggleHitboxes, () => hitboxesVisible, toggle: true, icon: "HITBOXES"); x += 88f;
        Tool("CENTRAR", x, objects, 84, CentreView);
        UpdateObjectChoices();

        // ---------- Columna dreta: capa activa i kits (els kits, sense icona) ----------
        layerLabel = UIKit.Text(uiRoot, "", new Vector2(650, 138), new Vector2(270, 44), 16, TextAlignmentOptions.Center, UIKit.Gold);
        UIKit.Text(uiRoot, "KITS", new Vector2(650, 94), new Vector2(240, 24), 15, TextAlignmentOptions.Center, UIKit.Muted);
        TipOn("KIT CASTELL", UIKit.Button(uiRoot, "KIT CASTELL", new Vector2(650, 62), new Vector2(230, 34), () => PlaceKit("Parets/Castell_blocs", "Parets/Castell_fosc", "Vegetacio/Seto_verd", "Natura/Gespa_flors_grogues"), UIKit.Style.Normal, 14));
        TipOn("KIT CASA", UIKit.Button(uiRoot, "KIT CASA", new Vector2(650, 22), new Vector2(230, 34), () => PlaceKit("Parets/Paret_casa", "Terres/Terra", "Objectes/Planta_test"), UIKit.Style.Normal, 14));
        TipOn("KIT SUPERMERCAT", UIKit.Button(uiRoot, "KIT SUPERMERCAT", new Vector2(650, -18), new Vector2(230, 34), () => PlaceKit("Moderns/Paret_supermercat", "Terres/Rajola_supermercat", "Objectes/Carro_compra", "Objectes/Estanteria_fruita", "Natura/Gespa_flors_mixtes"), UIKit.Style.Normal, 14));
    }

    // La pista del pas i l'ajuda flotant van damunt de tot: es creen al final
    void BuildHints()
    {
        var bar = UIKit.Box(uiRoot, new Vector2(0, -434), new Vector2(1180, 30), new Color(.02f, .05f, .08f, .94f), "Barra de pista");
        bar.GetComponent<Image>().raycastTarget = false;
        hintText = UIKit.Text(bar, "", Vector2.zero, new Vector2(1160, 28), 17, TextAlignmentOptions.Center, UIKit.Gold);
        tipPanel = UIKit.Box(uiRoot, Vector2.zero, new Vector2(430, 52), new Color(.01f, .02f, .04f, .98f), "Ajuda flotant");
        tipPanel.GetComponent<Image>().raycastTarget = false;
        var outline = tipPanel.gameObject.AddComponent<Outline>(); outline.effectColor = UIKit.Gold; outline.effectDistance = new Vector2(2, -2);
        tipText = UIKit.Text(tipPanel, "", Vector2.zero, new Vector2(448, 60), 15, TextAlignmentOptions.Center, UIKit.TextColor);
        tipPanel.gameObject.SetActive(false);
    }

    void TopButton(string name, float x, float width, System.Action action, UIKit.Style style)
    {
        var button = UIKit.Button(uiRoot, name, new Vector2(x, 386), new Vector2(width, 40), () => action(), style, 14);
        button.label.rectTransform.sizeDelta = new Vector2(width - 40, 34);
        button.label.rectTransform.anchoredPosition = new Vector2(16, 0);
        button.label.enableAutoSizing = true; button.label.fontSizeMin = 9; button.label.fontSizeMax = 14;
        CreatorIcons.Attach(button.rect, name, new Vector2(-width / 2f + 21f, 0f), 28f);
        Tip(button.rect, name);
    }

    void Tool(string name, float x, float y, float width, System.Action action, System.Func<bool> active = null, bool toggle = false, string icon = null)
    {
        var button = UIKit.Button(uiRoot, name, new Vector2(x, y), new Vector2(width, 58), () => action(), UIKit.Style.Normal, 11);
        button.label.rectTransform.sizeDelta = new Vector2(width - 4, 18);
        button.label.rectTransform.anchoredPosition = new Vector2(0, -19);
        button.label.enableAutoSizing = true; button.label.fontSizeMin = 7; button.label.fontSizeMax = 12;
        CreatorIcons.Attach(button.rect, icon ?? name, new Vector2(0f, 9f), 34f);
        Tip(button.rect, icon ?? name);
        toolbar.Add(new ToolButton { ui = button, active = active, toggle = toggle });
    }

    // Fons i títol d'un grup de botons
    void GroupBack(string title, float left, float width, float y)
    {
        var back = UIKit.Box(uiRoot, new Vector2(left + width * .5f, y + 7f), new Vector2(width + 8f, 78f), new Color(.07f, .15f, .2f, .85f), "Grup " + title);
        back.GetComponent<Image>().raycastTarget = false;
        UIKit.Text(uiRoot, title, new Vector2(left + width * .5f, y + 38f), new Vector2(width, 15f), 11, TextAlignmentOptions.Center, UIKit.Muted);
    }

    void Stepper(string name, string arrow, float x, float y, System.Action action)
    {
        var button = UIKit.Button(uiRoot, name, new Vector2(x, y), new Vector2(28, 46), () => action(), UIKit.Style.Normal, 20);
        button.SetLabel(arrow); // el nom de l'objecte es queda; a la vista només la fletxa
        button.label.rectTransform.sizeDelta = new Vector2(24, 40);
    }

    TMP_Text Choice(float x, float y, float width)
    {
        var text = UIKit.Text(uiRoot, "", new Vector2(x, y), new Vector2(width, 46), 13, TextAlignmentOptions.Center, UIKit.TextColor);
        text.enableAutoSizing = true; text.fontSizeMin = 9; text.fontSizeMax = 13;
        return text;
    }

    bool IsToolSelected(string name)
    {
        if (placeMode != PlaceMode.Blocks) return false;
        if (eraseMode) return name == "ESBORRAR";
        switch (name)
        {
            case "PINTAR": return tool == EditTool.Paint;
            case "ESBORRAR": return tool == EditTool.Erase;
            case "OMPLIR": return tool == EditTool.Fill;
            case "RECTANGLE": return tool == EditTool.Rectangle;
            case "LÍNIA": return tool == EditTool.Line;
            case "COMPTAGOTES": return tool == EditTool.Eyedropper;
            case "COPIAR": return tool == EditTool.Copy;
            case "ENGANXAR": return tool == EditTool.Paste;
            case "NETEJAR ZONA": return tool == EditTool.ClearZone;
            case "ROTAR POSAT": return tool == EditTool.RotatePlaced;
            case "VOLTEJAR POSAT": return tool == EditTool.FlipPlaced;
            default: return false;
        }
    }

    // La instrucció del pas on estàs
    public string CurrentHint()
    {
        if (placeMode == PlaceMode.Player) return "JUGADOR · clica la casella on comença la partida";
        if (placeMode == PlaceMode.Enemy) return "ENEMIC · clica per a posar-ne un · tria quin amb les fletxes";
        if (placeMode == PlaceMode.Chest) return "COFRE · clica per a posar-ne un · tria la qualitat amb les fletxes";
        if (placeMode == PlaceMode.Goal) return "FINAL · clica on va el portal que acaba el mapa";
        if (placeMode == PlaceMode.Merchant) return "MERCADER · clica on va";
        string block = selected != null ? " · bloc: " + selected.displayName : "";
        if (eraseMode || tool == EditTool.Erase) return "ESBORRAR · clica o arrossega (capa " + LayerName(layer) + ")";
        switch (tool)
        {
            case EditTool.Paint: return selected == null ? "Primer tria un bloc a la paleta de l'esquerra" : "PINTAR · clica o arrossega · clic dret esborra" + block;
            case EditTool.Fill: return "OMPLIR · clica una zona" + block;
            case EditTool.Rectangle: return (dragStart.HasValue ? "RECTANGLE · ara clica l'ALTRE cantó (clic dret: cancel·lar)" : "RECTANGLE · clica el primer cantó") + block;
            case EditTool.Line: return (dragStart.HasValue ? "LÍNIA · ara clica el FINAL (clic dret: cancel·lar)" : "LÍNIA · clica el principi") + block;
            case EditTool.Eyedropper: return "COMPTAGOTES · clica un bloc del mapa per a agafar-lo" + block;
            case EditTool.Copy: return dragStart.HasValue ? "COPIAR · ara clica l'altre cantó (clic dret: cancel·lar)" : "COPIAR · clica el primer cantó de la zona";
            case EditTool.Paste: return "ENGANXAR · clica on vols posar la zona copiada";
            case EditTool.ClearZone: return dragStart.HasValue ? "NETEJAR · ara clica l'altre cantó (clic dret: cancel·lar)" : "NETEJAR ZONA · clica el primer cantó · s'esborra TOT el de dins";
            case EditTool.RotatePlaced: return "ROTAR POSAT · clica un bloc del mapa per a girar-lo";
            case EditTool.FlipPlaced: return "VOLTEJAR POSAT · clica un bloc del mapa per a fer-ne l'espill";
            default: return "";
        }
    }

    void TipOn(string name, UIKit.UIButton button) => Tip(button.rect, name);

    void Tip(RectTransform target, string name)
    {
        var tip = target.gameObject.AddComponent<HoverTip>();
        tip.owner = this; tip.key = name;
    }

    sealed class HoverTip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
    {
        public MapEditor owner;
        public string key;
        public void OnPointerEnter(PointerEventData e)
        {
            if (!Tips.TryGetValue(key, out var text)) return;
            owner.tipWanted = text; owner.tipTarget = (RectTransform)transform; owner.tipAt = Time.unscaledTime + .35f;
        }
        public void OnPointerExit(PointerEventData e) => owner.HideTip();
        public void OnPointerDown(PointerEventData e) => owner.HideTip();
    }

    void HideTip()
    {
        tipWanted = null;
        if (tipPanel != null) tipPanel.gameObject.SetActive(false);
    }

    // Cada fotograma: l'eina triada en daurat, la pista i l'ajuda flotant
    void UpdateToolbar()
    {
        if (layerPanel != null && layerPanel.gameObject.activeSelf != (placeMode == PlaceMode.Blocks)) layerPanel.gameObject.SetActive(placeMode == PlaceMode.Blocks);
        UpdateLayerSelector();
        foreach (var entry in toolbar)
        {
            bool on = entry.active != null && entry.active();
            var color = !on ? new Color(.14f, .27f, .34f) : entry.toggle ? new Color(.18f, .48f, .42f) : UIKit.Gold;
            var button = entry.ui;
            if (button.image.color != color) button.image.color = color;
            var text = on && !entry.toggle ? UIKit.Ink : UIKit.TextColor;
            if (button.label.color != text) button.label.color = text;
        }
        if (hintText != null)
        {
            string hint = CurrentHint();
            if (hintText.text != hint) hintText.text = hint;
        }
        if (tipWanted != null && tipTarget != null && !tipPanel.gameObject.activeSelf && Time.unscaledTime >= tipAt)
        {
            tipText.text = tipWanted;
            float height = tipText.GetPreferredValues(tipWanted, 448f, 0f).y + 18f;
            tipPanel.sizeDelta = new Vector2(466f, height);
            tipText.rectTransform.sizeDelta = new Vector2(448f, height - 8f);
            Vector2 at = (Vector2)uiRoot.InverseTransformPoint(tipTarget.position) + new Vector2(0f, -34f - height * .5f);
            if (tipTarget.position.x < Screen.width * .2f) at = (Vector2)uiRoot.InverseTransformPoint(tipTarget.position) + new Vector2(320f, 0f); // a la columna esquerra, al costat
            at.x = Mathf.Clamp(at.x, -560f, 560f);
            at.y = Mathf.Clamp(at.y, -440f + height * .5f, 440f - height * .5f);
            tipPanel.anchoredPosition = at;
            tipPanel.gameObject.SetActive(true);
            tipPanel.SetAsLastSibling();
        }
    }

    // ---------- Zoom: la mateixa mida màxima de casella en tots els mapes ----------
    float CellSize() => Mathf.Min(650f / map.width, 540f / map.height);
    float MaxZoom() => MaxCellOnScreen / CellSize();

    void ZoomGrid(float notches, Vector2 pointer)
    {
        float most = MaxZoom(), least = Mathf.Min(.5f, most * .5f);
        float next = Mathf.Clamp(grid.localScale.x * Mathf.Pow(1.18f, notches), least, most);
        Vector3 under = grid.InverseTransformPoint(pointer); // el punt del mapa que hi ha davall del ratolí es queda quiet
        grid.localScale = Vector3.one * next;
        grid.position += (Vector3)pointer - grid.TransformPoint(under);
    }

    void CentreView()
    {
        if (grid == null) return;
        grid.localScale = Vector3.one * Mathf.Min(1f, MaxZoom());
        grid.localPosition = Vector3.zero;
    }

    internal float CellOnScreenForTest => CellSize() * grid.localScale.x;
    internal void ZoomForTest(float notches, Vector2 pointer) => ZoomGrid(notches, pointer);

    // ---------- El que hi ha davall del ratolí ----------
    readonly List<RaycastResult> pointerHits = new List<RaycastResult>();

    // L'element de més amunt davall del ratolí. Abans s'agafava la primera CASELLA encara que tinguera
    // la paleta o un botó damunt, i en arrossegar-hi es pintava per davall.
    GameObject TopUnderPointer()
    {
        if (EventSystem.current == null) return null;
        pointerHits.Clear();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = Input.mousePosition }, pointerHits);
        return pointerHits.Count > 0 ? pointerHits[0].gameObject : null;
    }

    bool CellUnderPointer(out Vector2Int cell)
    {
        cell = default;
        var top = TopUnderPointer();
        if (top == null || !top.name.StartsWith("Cel·la ")) return false;
        string[] coords = top.name.Substring("Cel·la ".Length).Split(',');
        if (coords.Length != 2 || !int.TryParse(coords[0], out int x) || !int.TryParse(coords[1], out int y)) return false;
        cell = new Vector2Int(x, y);
        return true;
    }

    bool WheelBelongsToGrid()
    {
        var top = TopUnderPointer();
        return IsPointOverMapGrid(Input.mousePosition) && (top == null || top.name.StartsWith("Cel·la ") || top.name == "Fons" || top.name == "Graella");
    }

    Vector2Int? lastErased;

    // Clic dret: esborra (sense canviar d'eina). Si estaves a mitjan d'una eina de dos clics, la cancel·la.
    void UpdateRightErase()
    {
        if (Input.GetMouseButtonDown(1))
        {
            if (dragStart.HasValue) { dragStart = null; status.text = "Cancel·lat."; return; }
            rightErasing = placeMode == PlaceMode.Blocks; lastErased = null;
        }
        if (!Input.GetMouseButton(1)) { rightErasing = false; return; }
        if (!rightErasing || !CellUnderPointer(out var cell) || lastErased == cell) return;
        var path = lastErased.HasValue ? TraceLine(lastErased.Value, cell) : new[] { cell };
        EraseCells(path);
        lastErased = cell;
    }

    internal void EraseCells(IEnumerable<Vector2Int> cells)
    {
        var savedTool = tool; bool savedErase = eraseMode;
        tool = EditTool.Paint; eraseMode = true;
        deferGridRedraw = true;
        try { foreach (var point in cells) Paint(point.x, point.y); }
        finally { deferGridRedraw = false; tool = savedTool; eraseMode = savedErase; }
        DrawGrid();
    }

    void UpdateShortcuts()
    {
        string[] byNumber = { "PINTAR", "ESBORRAR", "OMPLIR", "RECTANGLE", "LÍNIA", "COMPTAGOTES", "COPIAR" };
        for (int i = 0; i < byNumber.Length; i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) SelectTool(byNumber[i]);
        if (Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0)) CentreView();
    }
}

public sealed partial class MapEditor
{
    // Botons menuts de la paleta i dels fitxers: icona a l'esquerra
    static void SideIcon(UIKit.UIButton button, string icon)
    {
        float width = button.rect.sizeDelta.x;
        button.label.rectTransform.sizeDelta = new Vector2(width - 34f, button.rect.sizeDelta.y - 4f);
        button.label.rectTransform.anchoredPosition = new Vector2(13f, 0f);
        button.label.enableAutoSizing = true; button.label.fontSizeMin = 8; button.label.fontSizeMax = 13;
        CreatorIcons.Attach(button.rect, icon, new Vector2(-width / 2f + 18f, 0f), 24f);
    }
}
