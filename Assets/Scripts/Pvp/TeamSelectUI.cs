using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// v1.7: la pantalla d'abans d'una partida PvP: equips, bots i mapa. La veuen tots; mana l'amfitrió.
public class TeamSelectUI : MonoBehaviour
{
    static TeamSelectUI instance;
    GameObject canvas;
    string shown;

    public static bool Visible => instance != null && instance.canvas != null;

    public static void Ensure()
    {
        if (instance != null) return;
        var go = new GameObject("Tria d'equips");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<TeamSelectUI>();
    }

    void Update()
    {
        var s = NetSession.Instance;
        bool wanted = s != null && NetSession.Active && s.ChoosingTeams && s.Room.phase == RoomPhase.Lobby && RoomModes.IsPvp(s.Room.mode);
        if (!wanted)
        {
            if (canvas != null) { Destroy(canvas); canvas = null; shown = null; }
            return;
        }
        // Només es torna a dibuixar quan canvia alguna cosa
        var signature = new StringBuilder().Append((int)s.Room.mode).Append('|').Append(s.PvpMapChoice).Append('|').Append(s.EveryoneReady).Append('|').Append(s.DuelPicks).Append('|').Append(s.DuelSuggest);
        foreach (var p in s.Players.Values) signature.Append('|').Append(p.id).Append(p.team).Append(p.name).Append(p.ready);
        if (shown == signature.ToString() && canvas != null) return;
        shown = signature.ToString();
        Build(s);
    }

    void Build(NetSession s)
    {
        if (canvas != null) Destroy(canvas);
        canvas = UIKit.Canvas("Equips PvP", 110);
        bool host = NetSession.IsHost;
        bool teams = s.Room.mode != RoomMode.BattleRoyale;
        var dim = UIKit.Box(canvas.transform, Vector2.zero, new Vector2(4000, 3000), new Color(0, 0, 0, .72f), "Fosc");
        var panel = UIKit.Box(canvas.transform, Vector2.zero, new Vector2(880, 800), new Color(.04f, .08f, .12f, .98f), "Panell de mapes");
        UIKit.Text(panel, teams ? "TRIEU MAPA I EQUIPS" : "TRIEU EL MAPA", new Vector2(0, 362), new Vector2(900, 52), 36, TextAlignmentOptions.Center, UIKit.Gold);
        Gallery(panel, s, host);
        if (s.Room.mode == RoomMode.Duel)
            UIKit.Text(panel, "Les armes i el loot a terra es trien dins de la partida, abans de la ronda 1.", new Vector2(0, -322), new Vector2(840, 24), 16, TextAlignmentOptions.Center, UIKit.Muted);

        if (teams)
        {
            Column(canvas.transform, s, -606, 0, "EQUIP BLAU", host);
            Column(canvas.transform, s, 606, 1, "EQUIP ROIG", host);
        }
        else Column(canvas.transform, s, -606, -1, "JUGADORS", host);

        if (host)
        {
            bool canStart = s.EveryoneReady;
            var start = UIKit.Button(panel, canStart ? "COMENÇAR" : "ESPERANT QUE TOTS ESTIGUEN LLESTOS", new Vector2(120, -354), new Vector2(500, 60),
                () => { s.CloseTeamSelect(); s.StartCountdown(); }, UIKit.Style.Primary, canStart ? 28 : 19);
            start.SetInteractable(canStart);
            UIKit.Button(panel, "TORNAR", new Vector2(-264, -354), new Vector2(230, 60), s.CloseTeamSelect, UIKit.Style.Normal, 24);
        }
        else UIKit.Text(panel, "L'amfitrió triarà el mapa i començarà la partida.", new Vector2(0, -354), new Vector2(900, 50), 22, TextAlignmentOptions.Center, UIKit.Muted);
    }

    // Dues files de miniatures amb lloc per al nom sencer.
    void Gallery(RectTransform panel, NetSession s, bool host)
    {
        int count = PvpArena.MapCount(s.Room.mode);
        int columns = (count + 2) / 2;
        float step = 846f / columns, width = step - 8f;
        for (int number = 0; number <= count; number++)
        {
            var map = PvpArena.Info(s.Room.mode, number);
            bool chosen = s.PvpMapChoice == number;
            int row = number / columns, rowLength = Mathf.Min(columns, count + 1 - row * columns);
            float x = (number % columns - (rowLength - 1) * .5f) * step;
            var frame = UIKit.Box(panel, new Vector2(x, 292 - row * 80), new Vector2(width, 74), chosen ? UIKit.Gold : new Color(.16f, .26f, .33f), "Mapa " + number);
            var inner = UIKit.Box(frame, Vector2.zero, new Vector2(width - 8, 66), new Color(.02f, .05f, .08f), "Fons");
            inner.GetComponent<Image>().raycastTarget = false;
            if (map != null)
            {
                var texture = PvpMaps.Preview(map);
                if (texture != null)
                {
                    texture.filterMode = FilterMode.Bilinear;
                    var picture = new GameObject("Miniatura", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                    picture.transform.SetParent(inner, false);
                    picture.texture = texture; picture.raycastTarget = false;
                    float fit = Mathf.Min((width - 18) / map.Width, 43f / map.Height);
                    picture.rectTransform.sizeDelta = new Vector2(map.Width * fit, map.Height * fit);
                    picture.rectTransform.anchoredPosition = new Vector2(0, 9);
                }
            }
            else UIKit.Text(inner, "?", new Vector2(0, 9), new Vector2(width, 43), 34, TextAlignmentOptions.Center, UIKit.Gold);
            var label = UIKit.Text(inner, map != null ? map.name : "A l'atzar", new Vector2(0, -22), new Vector2(width - 12, 20), 17, TextAlignmentOptions.Center, chosen ? UIKit.Gold : UIKit.TextColor);
            label.enableAutoSizing = true; label.fontSizeMax = 17; label.fontSizeMin = 10; label.textWrappingMode = TextWrappingModes.NoWrap;
            if (!host) continue;
            int picked = number;
            frame.gameObject.AddComponent<Button>().onClick.AddListener(() => s.ChooseMap(picked));
        }
        var selected = PvpArena.Info(s.Room.mode, s.PvpMapChoice);
        UIKit.Text(panel, selected != null ? "<b>" + selected.name + "</b> · " + selected.info : "Es triarà un mapa a l'atzar en començar.",
            new Vector2(0, 148), new Vector2(818, 46), 18, TextAlignmentOptions.Center, UIKit.Muted);
        if (selected != null && PvpMaps.Preview(selected) is Texture2D preview)
        {
            var picture = new GameObject("Mapa seleccionat", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            picture.transform.SetParent(panel, false);
            picture.texture = preview;
            picture.raycastTarget = false;
            bool duel = false; // v1.7.1: les armes ja no es trien ací, la vista prèvia és la gran de sempre
            float fit = Mathf.Min(810f / selected.Width, (duel ? 150f : 430f) / selected.Height);
            picture.rectTransform.sizeDelta = new Vector2(selected.Width * fit, selected.Height * fit);
            picture.rectTransform.anchoredPosition = new Vector2(0, duel ? 50 : -91);
        }
    }

    void Column(Transform panel, NetSession s, float x, int team, string title, bool host)
    {
        var color = team < 0 ? UIKit.Gold : PvpMatch.TeamColors[team];
        var box = UIKit.Box(panel, new Vector2(x, -28), new Vector2(300, 430), new Color(color.r * .13f, color.g * .13f, color.b * .13f, 1f), title);
        var members = new List<NetPlayer>();
        foreach (var p in s.Players.Values) if (team < 0 || p.team == team) members.Add(p);
        members.Sort((a, b) => a.id.CompareTo(b.id));
        UIKit.Text(box, title + "  (" + members.Count + ")", new Vector2(0, 190), new Vector2(280, 36), 25, TextAlignmentOptions.Center, color);
        for (int i = 0; i < members.Count && i < 8; i++)
        {
            var player = members[i];
            float y = 146 - i * 38;
            var row = UIKit.Box(box, new Vector2(0, y), new Vector2(278, 35), new Color(.02f, .05f, .08f, .9f), "Fila");
            string tag = player.bot ? "  <color=#8AA4A8>bot</color>" : player.id == s.LocalId ? "  <color=#8AA4A8>(tu)</color>" : player.ready || player.isHost ? "" : "  <color=#EBB347>no llest</color>";
            var name = UIKit.Text(row, NetSession.Safe(player.name) + tag, new Vector2(-49, 0), new Vector2(160, 36), 18, TextAlignmentOptions.MidlineLeft, color);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            int id = player.id, other = 1 - player.team;
            if (team >= 0 && s.Room.mode != RoomMode.Duel && (host || player.id == s.LocalId))
                UIKit.Button(row, team == 0 ? "A ROIG >" : "< A BLAU", new Vector2(66, 0), new Vector2(68, 32), () => s.SetTeam(id, other), UIKit.Style.Normal, 13, false);
            if (host && player.bot)
                UIKit.Button(row, "X", new Vector2(119, 0), new Vector2(36, 32), () => s.RemoveBot(id), UIKit.Style.Danger, 15, false);
        }
        if (host)
        {
            int into = team < 0 ? 0 : team;
            var add = UIKit.Button(box, "+ AFEGIR BOT", new Vector2(0, -183), new Vector2(246, 40), () => s.AddBot(into), UIKit.Style.Success, 20);
            add.SetInteractable(s.Players.Count < (s.Room.mode == RoomMode.Duel ? 2 : 8));
        }
    }
}
