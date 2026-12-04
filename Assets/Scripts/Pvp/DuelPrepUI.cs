using TMPro;
using UnityEngine;
using UnityEngine.UI;

// v1.7.1 · 1 contra 1: la PREPARACIÓ, dins de la partida i abans de la ronda 1. Un panell com el del mode Creatiu
// (llista amb icones) per triar les armes (de 1 a 4) i posar o llevar el loot que hi ha a terra.
// Mana l'amfitrió; l'altre jugador ho veu en directe i pot suggerir armes amb una estrela.
public class DuelPrepUI : MonoBehaviour
{
    PvpMatch match;
    GameObject canvas;
    RectTransform list;
    ScrollRect scroll;
    string shown;

    public static DuelPrepUI Attach(PvpMatch owner)
    {
        var ui = owner.gameObject.AddComponent<DuelPrepUI>();
        ui.match = owner;
        return ui;
    }

    public bool Visible => canvas != null;

    void OnDestroy() { if (canvas != null) Destroy(canvas); }

    void Update()
    {
        var s = NetSession.Instance;
        if (match == null || s == null || !match.Prep || match.State != PvpMatch.Phase.Countdown)
        {
            if (canvas != null) { Destroy(canvas); canvas = null; shown = null; }
            return;
        }
        if (canvas == null) Build();
        string signature = s.DuelPicks + "|" + s.DuelSuggest + "|" + match.LootOn;
        if (signature == shown) return;
        shown = signature;
        Fill(s);
    }

    TextMeshProUGUI countText, lootLabel;
    UIKit.UIButton lootButton;

    void Build()
    {
        bool host = NetSession.IsHost;
        canvas = UIKit.Canvas("Preparació 1 contra 1", 105);
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; scaler.matchWidthOrHeight = .5f;
        var panel = UIKit.Box(canvas.transform, Vector2.zero, new Vector2(470, 700), new Color(.03f, .065f, .095f, .96f), "Panell de preparació");
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(1f, .5f);
        panel.anchoredPosition = new Vector2(-24, 0);
        panel.gameObject.AddComponent<Outline>().effectColor = new Color(.25f, .42f, .48f);
        UIKit.Text(panel, "PREPARACIÓ · 1 CONTRA 1", new Vector2(0, 322), new Vector2(440, 40), 26, TextAlignmentOptions.Center, UIKit.Gold);
        UIKit.Text(panel, host ? "Tria les armes de la partida i el loot. Quan estigues llest, comença." : "L'amfitrió tria les armes. Toca una arma per suggerir-la (★).",
            new Vector2(0, 288), new Vector2(440, 40), 15, TextAlignmentOptions.Center, UIKit.Muted).textWrappingMode = TextWrappingModes.Normal;
        countText = UIKit.Text(panel, "", new Vector2(0, 252), new Vector2(440, 28), 19, TextAlignmentOptions.Center, UIKit.TextColor);
        list = UIKit.ScrollList(panel, new Vector2(0, 8), new Vector2(440, 440), out scroll, 4);
        lootButton = UIKit.Button(panel, "", new Vector2(0, -246), new Vector2(430, 44),
            () => { if (host && match != null) match.SetLoot(!match.LootOn); }, UIKit.Style.Normal, 18);
        lootButton.SetInteractable(host);
        if (host) UIKit.Button(panel, "COMENÇAR", new Vector2(0, -302), new Vector2(430, 54), () => match.StartDuel(), UIKit.Style.Primary, 28);
        else UIKit.Text(panel, "Esperant que l'amfitrió comence…", new Vector2(0, -302), new Vector2(430, 40), 19, TextAlignmentOptions.Center, UIKit.Muted);
    }

    void Fill(NetSession s)
    {
        if (list == null) return;
        bool host = NetSession.IsHost;
        float scrolled = list.anchoredPosition.y;
        UIKit.Clear(list);
        for (int i = 0; i < NetSession.DuelPool.Length; i++)
        {
            int index = i;
            var weapon = NetCoop.Weapon(NetSession.DuelPool[i]);
            string label = weapon != null && !string.IsNullOrEmpty(weapon.weaponName) ? weapon.weaponName : NetSession.DuelPool[i];
            bool picked = (s.DuelPicks & (1 << i)) != 0, suggested = (s.DuelSuggest & (1 << i)) != 0;
            var row = UIKit.ListRow(list, 54, picked ? UIKit.RowSelected : i % 2 == 0 ? UIKit.Row : UIKit.RowAlt);
            var button = row.gameObject.AddComponent<Button>();
            var colors = button.colors; colors.highlightedColor = new Color(1.5f, 1.5f, 1.3f); colors.pressedColor = new Color(.7f, .8f, .8f); button.colors = colors;
            button.onClick.AddListener(() => { if (host) s.ToggleDuelPick(index); else s.ToggleDuelSuggestion(index); });
            if (weapon != null && weapon.icon != null)
            {
                var picture = UIKit.Picture(row, weapon.icon, Vector2.zero, new Vector2(42, 42));
                UIKit.AnchorLeft(picture.rectTransform, 32);
            }
            UIKit.Cell(row, label, 64, 190, 19, TextAlignmentOptions.MidlineLeft, weapon != null ? ItemGraphics.RarityColor(weapon.rarity) : UIKit.TextColor);
            UIKit.Cell(row, weapon != null ? RarityName(weapon.rarity) : "", 210, 130, 14, TextAlignmentOptions.MidlineRight, UIKit.Muted);
            string mark = picked ? "<color=#5CC873>[X]</color>" : suggested ? "<color=#EBB347>★</color>" : "";
            UIKit.Cell(row, mark, 345, 70, 20, TextAlignmentOptions.MidlineRight, UIKit.TextColor);
        }
        Canvas.ForceUpdateCanvases();
        list.anchoredPosition = new Vector2(list.anchoredPosition.x, scrolled);
        countText.text = "ARMES: " + NetSession.BitCount(s.DuelPicks) + "/" + NetSession.DuelMaxPicks;
        lootButton.SetLabel("LOOT A TERRA: " + (match.LootOn ? "SÍ" : "NO") + (host ? "" : "  (ho tria l'amfitrió)"));
        lootButton.SetStyle(match.LootOn ? UIKit.Style.Success : UIKit.Style.Danger);
    }

    static string RarityName(ChestRarity r) =>
        r == ChestRarity.Rar ? "Rara" : r == ChestRarity.Epic ? "Èpica" : r == ChestRarity.Llegendari ? "Llegendària" : r == ChestRarity.PocComu ? "Poc comuna" : "Comuna";
}
