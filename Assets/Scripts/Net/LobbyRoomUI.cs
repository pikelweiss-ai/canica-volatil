using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Pantalla de sala mentre s'espera: els jugadors es mouen pel lobby, xategen i es posen LLEST.
// L'amfitrio tria el mode i comença quan tots estan llestos (compte enrere de 3 segons).
public class LobbyRoomUI : MonoBehaviour
{
    NetSession s;
    TextMeshProUGUI roomTitle, roomSub, codeText, playersTitle, countdown, hint;
    RectTransform playerList, hostBox, addressRow;
    TextMeshProUGUI addressText;
    UIKit.UIButton mainButton, modeDungeon, modeFree, modeCustom, copyAddressButton, modeRoyale, modeNexus, modeFlag, modeDuel;
    float nextRefresh;
    int lastCountdown = -1;

    public static void Create()
    {
        var go = UIKit.Canvas("Sala online", 80);
        go.AddComponent<LobbyRoomUI>();
        TeamSelectUI.Ensure();
    }

    void Start()
    {
        s = NetSession.Instance;
        if (s == null || !NetSession.Active) { Destroy(gameObject); return; }
        Build();
        s.Changed += Refresh;
        Refresh();
    }

    void OnDestroy() { if (s != null) s.Changed -= Refresh; }

    void Build()
    {
        var root = transform;
        // Targeta de la sala (dalt al centre)
        var card = UIKit.Box(root, new Vector2(-40, 360), new Vector2(760, 150), new Color(.04f, .08f, .11f, .9f), "Sala");
        UIKit.Box(card, new Vector2(0, 72), new Vector2(760, 6), UIKit.Gold);
        roomTitle = UIKit.Text(card, "", new Vector2(-165, 40), new Vector2(400, 44), 28, TextAlignmentOptions.MidlineLeft, UIKit.Gold);
        roomSub = UIKit.Text(card, "", new Vector2(-165, -6), new Vector2(400, 50), 15, TextAlignmentOptions.TopLeft, UIKit.Muted);
        UIKit.Text(card, "CODI", new Vector2(150, 50), new Vector2(120, 26), 16, TextAlignmentOptions.MidlineLeft, UIKit.Muted);
        codeText = UIKit.Text(card, "", new Vector2(190, 10), new Vector2(180, 56), 36, TextAlignmentOptions.MidlineLeft, UIKit.TextColor);
        codeText.characterSpacing = 3;
        UIKit.Button(card, "COPIAR", new Vector2(327, 10), new Vector2(90, 44), CopyCode, UIKit.Style.Normal, 17);

        // Fila de connexió directa (només amfitrió): IP local i port TCP real que ha obert el joc
        addressRow = UIKit.Empty(card, "Adreça directa");
        UIKit.Box(addressRow, new Vector2(0, -52), new Vector2(740, 36), new Color(.02f, .04f, .06f, .8f), "Fons adreça").GetComponent<Image>().raycastTarget = false;
        addressText = UIKit.Text(addressRow, "", new Vector2(-75, -52), new Vector2(570, 32), 15, TextAlignmentOptions.MidlineLeft, UIKit.TextColor);
        addressText.textWrappingMode = TextWrappingModes.NoWrap;
        copyAddressButton = UIKit.Button(addressRow, "COPIAR IP", new Vector2(292, -52), new Vector2(130, 30), CopyAddress, UIKit.Style.Normal, 15);

        countdown = UIKit.Text(root, "", new Vector2(-40, 150), new Vector2(700, 220), 170, TextAlignmentOptions.Center, UIKit.Gold);
        countdown.outlineWidth = 0.22f; countdown.outlineColor = new Color32(10, 18, 26, 255);

        // Panell de jugadors (dreta)
        var panel = UIKit.Box(root, new Vector2(600, 20), new Vector2(380, 680), new Color(.04f, .08f, .11f, .92f), "Jugadors");
        playersTitle = UIKit.Text(panel, "", new Vector2(0, 305), new Vector2(340, 40), 23, TextAlignmentOptions.MidlineLeft, UIKit.TextColor);
        var listHolder = UIKit.Empty(panel, "Llista"); listHolder.anchorMin = new Vector2(0, 1); listHolder.anchorMax = new Vector2(1, 1); listHolder.pivot = new Vector2(.5f, 1); listHolder.sizeDelta = new Vector2(-20, 372); listHolder.anchoredPosition = new Vector2(0, -58);
        var vl = listHolder.gameObject.AddComponent<VerticalLayoutGroup>(); vl.spacing = 6; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false;
        playerList = listHolder;

        hostBox = UIKit.Empty(panel, "Amfitrio");
        UIKit.Text(hostBox, "MODE DE JOC", new Vector2(0, -90), new Vector2(340, 24), 17, TextAlignmentOptions.MidlineLeft, UIKit.Muted);
        modeRoyale = UIKit.Button(hostBox, "ROYALE", new Vector2(-129, -168), new Vector2(82, 40), () => s.SetMode(RoomMode.BattleRoyale), UIKit.Style.Normal, 13);
        modeNexus = UIKit.Button(hostBox, "NEXE", new Vector2(-43, -168), new Vector2(82, 40), () => s.SetMode(RoomMode.Nexus), UIKit.Style.Normal, 14);
        modeFlag = UIKit.Button(hostBox, "BANDERA", new Vector2(43, -168), new Vector2(82, 40), () => s.SetMode(RoomMode.Flag), UIKit.Style.Normal, 12);
        modeDuel = UIKit.Button(hostBox, "1 vs 1", new Vector2(129, -168), new Vector2(82, 40), () => s.SetMode(RoomMode.Duel), UIKit.Style.Normal, 14);
        modeDungeon = UIKit.Button(hostBox, "MASMORRA", new Vector2(-88, -122), new Vector2(166, 40), () => s.SetMode(RoomMode.Dungeon), UIKit.Style.Normal, 19);
        modeFree = UIKit.Button(hostBox, "MAPA LLIURE", new Vector2(88, -122), new Vector2(166, 40), () => s.SetMode(RoomMode.FreeMap), UIKit.Style.Normal, 19);
        modeCustom = UIKit.Button(hostBox, "MAPA CREAT", Vector2.zero, new Vector2(108, 42), () => CustomMapPickerUI.Show(s), UIKit.Style.Normal, 15);
        modeCustom.rect.anchoredPosition = new Vector2(0, -122);
        modeCustom.rect.gameObject.SetActive(false);

        mainButton = UIKit.Button(panel, "", new Vector2(0, -250), new Vector2(340, 60), MainAction, UIKit.Style.Primary, 23);
        UIKit.Button(panel, "EIXIR DE LA SALA", new Vector2(0, -308), new Vector2(340, 40), LeaveRoom, UIKit.Style.Danger, 17);

        UIKit.Box(root, new Vector2(-40, 264), new Vector2(760, 30), new Color(.02f, .04f, .06f, .7f), "Ajuda").GetComponent<Image>().raycastTarget = false;
        hint = UIKit.Text(root, MobileInput.Active ? "Joystick per moure't · Toca el xat i ESTIC LLEST" : "WASD per moure't · " + GameControls.Label(GameControls.OpenChat) + " per xatejar · R per estar llest", new Vector2(-40, 264), new Vector2(740, 26), 16, TextAlignmentOptions.Center, UIKit.Muted);

        ChatBox.Create(root, MobileInput.Active?new Vector2(-560,65):new Vector2(-560,-235), MobileInput.Active?new Vector2(460,240):new Vector2(460,300), false);
    }

    void CopyCode()
    {
        GUIUtility.systemCopyBuffer = s.Room.code;
        NetToast.Show("Codi " + s.Room.code + " copiat. Passa'l als teus amics!", 2.5f);
    }

    void CopyAddress()
    {
        if (s.IsCloudRoom || s.IsRelayRoom) { CopyCode(); return; } // a Internet no cal cap IP: n'hi ha prou amb el codi
        if (s.IsDirectRoom && s.PublicDirectEndpoint != null)
        {
            GUIUtility.systemCopyBuffer = s.PublicDirectEndpoint;
            NetToast.Show("Adreça " + s.PublicDirectEndpoint + " copiada. Els amics l'escriuen a UNIR-SE AMB CODI.", 3f);
            return;
        }
        string addr = s.DirectAddress;
        if (string.IsNullOrEmpty(addr)) return;
        GUIUtility.systemCopyBuffer = addr;
        NetToast.Show("Adreça " + addr + " copiada. Des d'una altra casa cal la IP pública i el port TCP " + s.DirectPort + " reenviat al router.", 4f);
    }

    void MainAction()
    {
        if (NetSession.IsHost)
        {
            if (s.Room.phase == RoomPhase.Countdown) s.CancelCountdown("L'amfitrió ha aturat el compte enrere.");
            else if (RoomModes.IsPvp(s.Room.mode)) s.OpenTeamSelect(); // equips, bots i mapa abans del compte enrere
            else s.StartCountdown();
        }
        else
        {
            var me = s.Local;
            if (me != null) s.SetReady(!me.ready);
        }
        Refresh();
    }

    void LeaveRoom()
    {
        s.Leave(null);
        NetSession.ReopenBrowser = true;
        SceneManager.LoadScene("MainMenu");
    }

    void Update()
    {
        if (s == null || !NetSession.Active) return;
        if (!GameControls.Blocked && Input.GetKeyDown(KeyCode.R)) MainAction();
        if (Time.unscaledTime >= nextRefresh) { nextRefresh = Time.unscaledTime + 1f; Refresh(); }
        int c = s.Room.phase == RoomPhase.Countdown ? Mathf.CeilToInt(s.CountdownLeft) : -1;
        if (c != lastCountdown)
        {
            lastCountdown = c;
            countdown.text = c > 0 ? c.ToString() : c == 0 ? "JA!" : "";
            if (c >= 0) countdown.transform.localScale = Vector3.one * 1.35f;
            Refresh();
        }
        countdown.transform.localScale = Vector3.Lerp(countdown.transform.localScale, Vector3.one, 1 - Mathf.Exp(-10 * Time.unscaledDeltaTime));
    }

    void Refresh()
    {
        if (this == null || s == null || !NetSession.Active || roomTitle == null) return;
        var room = s.Room;
        roomTitle.text = NetSession.Safe(room.name);
        string direct = s.DirectAddress;
        // Si es veu la fila IP DIRECTA, no repetim l'adreça local; sí que es mostra el servidor d'Internet
        bool labelIsLocal = s.NetworkLabel != null && s.NetworkLabel.StartsWith("XARXA LOCAL");
        // La fila de baix ja diu si la sala és a Internet (EN LÍNIA) o la IP directa: no ho repetim (i no es tapa)
        string netLine = (direct != null && labelIsLocal) || (NetSession.IsHost && s.IsCloudRoom) ? "" : "\n<size=90%>" + NetSession.Safe(s.NetworkLabel) + "</size>";
        roomSub.text = RoomModes.Label(room.mode) + (room.isPublic ? " · PÚBLICA" : " · PRIVADA") + (room.hasPassword ? " · CONTRASENYA" : "") + netLine;
        codeText.text = room.code;
        bool cloud = NetSession.IsHost && s.IsCloudRoom;
        bool relayRoom = NetSession.IsHost && s.IsRelayRoom;
        bool directRoom = s.IsDirectRoom;
        addressRow.gameObject.SetActive(direct != null || cloud || relayRoom);
        if (cloud)
        {
            bool ok = s.CloudStatus != null && s.CloudStatus.StartsWith("A Internet");
            // V3: el mètode usat («túnel», i «+ directe» si UPnP ha obert el port)
            string via = "túnel" + (s.PublicDirectEndpoint != null ? " + directe" : "");
            addressText.text = (ok ? "<color=#5CC772>EN LÍNIA · " + via + "</color>  " : "<color=#EBB347>CONNECTANT · " + via + "</color>  ") + NetSession.Safe(s.CloudStatus ?? "") +
                "  <size=85%><color=#8AA4A8>· sense IP ni ports</color></size>";
            if (copyAddressButton != null) copyAddressButton.SetLabel("COPIAR CODI");
        }
        else if (relayRoom)
        {
            addressText.text = "<color=#5CC772>EN LÍNIA · relay</color>  " + (room.isPublic ? "surt a la llista del relay" : "privada, només amb el codi") +
                "  <size=85%><color=#8AA4A8>· sense IP ni ports</color></size>";
            if (copyAddressButton != null) copyAddressButton.SetLabel("COPIAR CODI");
        }
        else if (directRoom)
        {
            string ep = s.PublicDirectEndpoint;
            addressText.text = ep != null
                ? "<color=#5CC772>EN LÍNIA · directe</color>  <color=#EBB347>" + ep + "</color>  <size=85%><color=#8AA4A8>· passa-la als amics</color></size>"
                : "<color=#EBB347>DIRECTE</color>  " + NetSession.Safe(s.UpnpStatus ?? "Buscant el router...") + "  <size=85%><color=#8AA4A8>· LAN: " + direct + "</color></size>";
            if (copyAddressButton != null) copyAddressButton.SetLabel("COPIAR IP");
        }
        else if (direct != null)
            addressText.text = "IP DIRECTA  <color=#EBB347>" + direct + "</color>  <size=85%><color=#8AA4A8>· de fora: IP pública, port TCP " + s.DirectPort + " obert</color></size>";
        playersTitle.text = "JUGADORS  <color=#8AA4A8>" + s.Players.Count + " / " + room.maxPlayers + "</color>";

        UIKit.Clear(playerList);
        foreach (var pl in s.Players.Values)
        {
            var row = UIKit.ListRow(playerList, 46, pl.id == s.LocalId ? new Color(.12f, .22f, .27f) : UIKit.Row);
            UIKit.Box(row, Vector2.zero, new Vector2(38, 38), UIKit.Ink).anchoredPosition = Vector2.zero;
            var icon = UIKit.Picture(row, UIKit.SkinSprite(pl.skin), Vector2.zero, new Vector2(32, 32));
            UIKit.AnchorLeft((RectTransform)icon.transform, 26);
            UIKit.AnchorLeft((RectTransform)row.GetChild(0), 26);
            string name = NetSession.Safe(pl.name) + (pl.id == s.LocalId ? " <color=#8AA4A8>(tu)</color>" : "");
            var nameCell = UIKit.Cell(row, name, 54, 190, 18);
            nameCell.rectTransform.sizeDelta = new Vector2(190, -22); nameCell.rectTransform.anchoredPosition = new Vector2(54, 8);
            string state = pl.isHost ? "<color=#EBB347>AMFITRIÓ</color>" : pl.ready ? "<color=#5CC772>LLEST</color>" : "<color=#8AA4A8>esperant...</color>";
            var stateCell = UIKit.Cell(row, state, 54, 190, 14);
            stateCell.rectTransform.sizeDelta = new Vector2(190, -26); stateCell.rectTransform.anchoredPosition = new Vector2(54, -11);
            if (pl.id != s.LocalId && !pl.isHost)
                UIKit.Cell(row, pl.ping + " ms", 246, 66, 14, TextAlignmentOptions.MidlineRight, UIKit.Dim);
            if (NetSession.IsHost && pl.id != s.LocalId)
            {
                int id = pl.id;
                var kick = UIKit.Button(row, "X", Vector2.zero, new Vector2(32, 32), () => s.Kick(id), UIKit.Style.Danger, 18, false);
                UIKit.AnchorRight(kick.rect, 26);
            }
        }

        bool host = NetSession.IsHost;
        hostBox.gameObject.SetActive(host);
        if (host)
        {
            bool customAvailable = true; // v1.7.1: sempre es pot triar un mapa del Creador (obri la llista dels teus mapes)
            modeCustom.rect.gameObject.SetActive(customAvailable);
            if (customAvailable)
            {
                modeDungeon.rect.anchoredPosition = new Vector2(-116, -122); modeDungeon.rect.sizeDelta = new Vector2(108, 40);
                modeFree.rect.anchoredPosition = new Vector2(0, -122); modeFree.rect.sizeDelta = new Vector2(108, 40);
                modeCustom.rect.anchoredPosition = new Vector2(116, -122);
                modeDungeon.SetLabel("MASMORRA"); modeFree.SetLabel("MAPA LLIURE");
            }
            else
            {
                modeDungeon.rect.anchoredPosition = new Vector2(-88, -122); modeDungeon.rect.sizeDelta = new Vector2(166, 40);
                modeFree.rect.anchoredPosition = new Vector2(88, -122); modeFree.rect.sizeDelta = new Vector2(166, 40);
                modeDungeon.SetLabel("MASMORRA"); modeFree.SetLabel("MAPA LLIURE");
            }
            modeDungeon.SetStyle(room.mode == RoomMode.Dungeon ? UIKit.Style.Primary : UIKit.Style.Normal);
            modeFree.SetStyle(room.mode == RoomMode.FreeMap ? UIKit.Style.Primary : UIKit.Style.Normal);
            modeCustom.SetStyle(room.mode == RoomMode.CustomMap ? UIKit.Style.Primary : UIKit.Style.Normal);
            bool lobby = room.phase == RoomPhase.Lobby;
            modeRoyale.SetStyle(room.mode == RoomMode.BattleRoyale ? UIKit.Style.Primary : UIKit.Style.Normal);
            modeNexus.SetStyle(room.mode == RoomMode.Nexus ? UIKit.Style.Primary : UIKit.Style.Normal);
            modeFlag.SetStyle(room.mode == RoomMode.Flag ? UIKit.Style.Primary : UIKit.Style.Normal);
            modeDuel.SetStyle(room.mode == RoomMode.Duel ? UIKit.Style.Primary : UIKit.Style.Normal);
            modeRoyale.SetInteractable(lobby); modeNexus.SetInteractable(lobby); modeFlag.SetInteractable(lobby); modeDuel.SetInteractable(lobby && s.HumanCount <= 2);
            modeDungeon.SetInteractable(lobby); modeFree.SetInteractable(lobby); modeCustom.SetInteractable(lobby && customAvailable && s.HumanCount <= s.Room.maxPlayers);
            if (room.phase == RoomPhase.Countdown) { mainButton.SetStyle(UIKit.Style.Normal); mainButton.SetLabel("ATURAR"); mainButton.SetInteractable(true); }
            else if (s.EveryoneReady) { mainButton.SetStyle(UIKit.Style.Primary); mainButton.SetLabel(RoomModes.IsPvp(room.mode) ? "EQUIPS I MAPA" : s.Players.Count == 1 ? "COMENÇAR (SOLO)" : "COMENÇAR PARTIDA"); mainButton.SetInteractable(true); }
            else { mainButton.SetStyle(UIKit.Style.Normal); mainButton.SetLabel("ESPERANT " + s.ReadyCount + "/" + s.Players.Count + " LLESTOS"); mainButton.SetInteractable(false); }
            hint.text = MobileInput.Active ? "Joystick per moure't · Toca COMENÇAR · Codi " + room.code : "WASD per moure't · " + GameControls.Label(GameControls.OpenChat) + " per xatejar · R per començar · Comparteix el codi " + room.code;
        }
        else
        {
            var me = s.Local;
            bool ready = me != null && me.ready;
            mainButton.SetStyle(ready ? UIKit.Style.Normal : UIKit.Style.Success);
            mainButton.SetLabel(room.phase == RoomPhase.Countdown ? "COMENÇANT..." : ready ? "JA NO ESTIC LLEST" : "ESTIC LLEST");
            mainButton.SetInteractable(true);
            hint.text = MobileInput.Active ? "Joystick per moure't · Toca ESTIC LLEST · Espera l'amfitrió" : "WASD per moure't · " + GameControls.Label(GameControls.OpenChat) + " per xatejar · R per estar llest · Espera que l'amfitrió comence";
        }
    }
}

// Xat reutilitzable (lobby i partida). Intro obri, Intro envia, Esc tanca.
public class ChatBox : MonoBehaviour
{
    TextMeshProUGUI log;
    TMP_InputField input;
    TextMeshProUGUI typing;
    CanvasGroup group;
    bool fade;
    float lastActivity;
    int submitFrame = -1;
    bool? mouseEnabled;
    string openHint;
    NetSession s;

    public static ChatBox Create(Transform parent, Vector2 pos, Vector2 size, bool fadeWhenIdle)
    {
        var root = UIKit.Box(parent, pos, size, new Color(.02f, .045f, .065f, fadeWhenIdle ? .55f : .78f), "Xat");
        root.GetComponent<Image>().raycastTarget = false;
        var box = root.gameObject.AddComponent<ChatBox>();
        box.fade = fadeWhenIdle;
        box.group = root.gameObject.AddComponent<CanvasGroup>();
        box.log = UIKit.Text(root, "", Vector2.zero, Vector2.zero, 18, TextAlignmentOptions.BottomLeft);
        UIKit.Stretch(box.log.rectTransform, 14, 58, 14, 10);
        box.log.overflowMode = TextOverflowModes.Masking;
        box.input = UIKit.Input(root, Vector2.zero, new Vector2(size.x - 16, 42), MobileInput.Active?"Toca per xatejar":"Prem Intro per xatejar", 120, false, 19);
        var ir = (RectTransform)box.input.transform; ir.anchorMin = ir.anchorMax = new Vector2(.5f, 0); ir.anchoredPosition = new Vector2(0, 29);
        if(MobileInput.Active)
        {
            ir.anchorMin=ir.anchorMax=new Vector2(0,0);ir.pivot=new Vector2(0,.5f);ir.anchoredPosition=new Vector2(8,29);ir.sizeDelta=new Vector2(size.x-108,42);
            var send=UIKit.Button(root,"ENVIA",Vector2.zero,new Vector2(84,42),()=>box.Submit(box.input.text),UIKit.Style.Normal,17,false);
            send.rect.anchorMin=send.rect.anchorMax=new Vector2(1,0);send.rect.pivot=new Vector2(1,.5f);send.rect.anchoredPosition=new Vector2(-8,29);
        }
        // "_" que parpelleja mentre escrius, perquè es veja que el xat està actiu (FIX-021)
        box.typing = UIKit.Text(box.input.transform, "_", Vector2.zero, Vector2.zero, 30, TextAlignmentOptions.MidlineRight, UIKit.Gold);
        UIKit.Stretch(box.typing.rectTransform, 8, 4, 12, 0); box.typing.raycastTarget = false; box.typing.enabled = false;
        box.input.onSubmit.AddListener(box.Submit);
        box.lastActivity = Time.unscaledTime;
        return box;
    }

    void Start()
    {
        s = NetSession.Instance;
        if (s != null) { s.ChatReceived += OnLine; Redraw(); }
    }

    void OnDestroy() { if (s != null) s.ChatReceived -= OnLine; }

    void OnLine(NetSession.ChatLine line) { lastActivity = Time.unscaledTime; Redraw(); }

    void Redraw()
    {
        if (log == null || s == null) return;
        var sb = new System.Text.StringBuilder();
        int start = Mathf.Max(0, s.Chat.Count - 9);
        for (int i = start; i < s.Chat.Count; i++)
        {
            var l = s.Chat[i];
            if (l.system) sb.Append("<color=#8AA4A8><i>").Append(NetSession.Safe(l.text)).Append("</i></color>");
            else
            {
                bool host = s.Players.TryGetValue(l.from, out var p) && p.isHost;
                sb.Append(host ? "<color=#EBB347>" : "<color=#9FD8E6>").Append(NetSession.Safe(l.name)).Append(":</color> ").Append(NetSession.Safe(l.text));
            }
            if (i < s.Chat.Count - 1) sb.Append('\n');
        }
        log.text = sb.ToString();
    }

    void Submit(string text)
    {
        if (s != null) s.SendChat(text);
        input.text = "";
        input.DeactivateInputField();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        TypingGuard.End(input);
        submitFrame = Time.frameCount;
        lastActivity = Time.unscaledTime;
    }

    void Update()
    {
        bool mouse = MobileInput.Active || GameControls.ChatMouse;
        if (mouseEnabled != mouse)
        {
            mouseEnabled = mouse;
            input.targetGraphic.raycastTarget = mouse;
            input.navigation = new Navigation { mode = Navigation.Mode.None };
        }
        string hint = MobileInput.Active ? "Toca per xatejar" : "Prem " + GameControls.Label(GameControls.OpenChat) + " per xatejar";
        if (openHint != hint && input.placeholder is TMP_Text placeholder)
        {
            openHint = hint;
            placeholder.text = hint;
        }
        if (Time.frameCount != submitFrame && GameControls.Down(GameControls.OpenChat) && !DisplaySettings.Pending)
        {
            input.Select(); input.ActivateInputField();
            lastActivity = Time.unscaledTime;
        }
        if (typing != null) typing.enabled = input.isFocused && ((int)(Time.unscaledTime * 2f) % 2 == 0);
        if (input.isFocused) lastActivity = Time.unscaledTime;
        if (fade)
        {
            float idle = Time.unscaledTime - lastActivity;
            group.alpha = Mathf.Lerp(group.alpha, idle > 8 ? 0.15f : 1f, 1 - Mathf.Exp(-6 * Time.unscaledDeltaTime));
        }
    }
}

// Durant la partida online: llista compacta de jugadors, xat i (amfitrio) tornar al lobby.
public class InGameNetUI : MonoBehaviour
{
    NetSession s;
    TextMeshProUGUI list;
    RectTransform panelRect, backButton, confirmation;
    Image keyIcon;
    readonly System.Collections.Generic.Dictionary<int, UIKit.UIButton> creativeButtons = new();
    float next;

    public string ListText => list != null ? list.text : ""; // per a les proves
    public static void Create()
    {
        var go = UIKit.Canvas("Partida online", 85);
        go.AddComponent<InGameNetUI>();
    }

    void Start()
    {
        s = NetSession.Instance;
        if (s == null || !NetSession.Active) { Destroy(gameObject); return; }
        var panel = UIKit.Box(transform, Vector2.zero, new Vector2(260, 210), new Color(.02f, .045f, .065f, .6f), "Jugadors online");
        panel.anchorMin = panel.anchorMax = new Vector2(1, .5f); panel.pivot = new Vector2(1, 1); panel.anchoredPosition = new Vector2(-14, 70); panelRect = panel;
        panel.GetComponent<Image>().raycastTarget = false;
        list = UIKit.Text(panel, "", Vector2.zero, Vector2.zero, 17, TextAlignmentOptions.TopLeft);
        UIKit.Stretch(list.rectTransform, 14, 10, NetSession.IsHost && s.Room.mode == RoomMode.FreeMap ? 54 : 14, 10);
        list.textWrappingMode = TextWrappingModes.NoWrap;
        if (NetSession.IsHost)
        {
            float size = MobileInput.Active ? 70 : 48;
            var b = UIKit.Button(transform, "←", Vector2.zero, new Vector2(size, size), ShowBackConfirmation, UIKit.Style.Normal, 30, false);
            b.rect.name = "Tornar tots al lobby";
            b.rect.anchorMin = b.rect.anchorMax = b.rect.pivot = Vector2.one;
            backButton = b.rect;
            PositionBackButton();
        }
        var chat = ChatBox.Create(transform, Vector2.zero, new Vector2(440, 220), true);
        var cr = (RectTransform)chat.transform; cr.anchorMin = cr.anchorMax = cr.pivot = new Vector2(0, 0); cr.anchoredPosition = new Vector2(14, MobileInput.Active?340:150);
        Refresh();
    }

    void Update()
    {
        PositionBackButton();
        if (Time.unscaledTime >= next) { next = Time.unscaledTime + 0.5f; Refresh(); }
    }

    void PositionBackButton()
    {
        if (backButton == null) return;
        float scale = GetComponent<Canvas>().scaleFactor;
        float insetX = MobileInput.Active ? (Screen.width - Screen.safeArea.xMax) / scale : 0;
        float insetY = MobileInput.Active ? (Screen.height - Screen.safeArea.yMax) / scale : 0;
        backButton.anchoredPosition = new Vector2((MobileInput.Active ? -115 : -84) - insetX, -20 - insetY);
    }

    void Refresh()
    {
        if (s == null || list == null || !NetSession.Active) return;
        int token = NetSession.SceneToken();
        var sb = new System.Text.StringBuilder();
        sb.Append("<color=#EBB347>SALA ").Append(s.Room.code).Append("</color>  <color=#8AA4A8>").Append(s.Players.Count).Append("/").Append(s.Room.maxPlayers).Append("</color>\n");
        var dungeon = DungeonGenerator.Instance;
        int keyNameEnd = -1;
        foreach (var p in s.Players.Values)
        {
            bool here = p.id == s.LocalId || p.scene == token;
            sb.Append(here ? "" : "<color=#5C7478>").Append(NetSession.Safe(p.name));
            if (p.id == s.LocalId) sb.Append(" (tu)");
            if (here && dungeon != null && dungeon.BossKeyLocked && dungeon.BossKeyOwner == p.id)
            {
                keyNameEnd = sb.Length - (p.id == s.LocalId ? 1 : "</noparse>".Length + 1);
                sb.Append("<space=22>");
            }
            if (here && p.maxHealth > 0 && Time.realtimeSinceStartupAsDouble - p.lastPos < 1)
                sb.Append(" · ").Append(p.health).Append('/').Append(p.maxHealth);
            if (!here) sb.Append(p.scene >= 0 && p.scene % 1000 > 0 ? " · pis " + (p.scene % 1000) : " · lluny");
            if (!here) sb.Append("</color>");
            sb.Append('\n');
        }
        list.text = sb.ToString();
        RefreshCreativeButtons();
        float h = 34 + 23 * (s.Players.Count + 1);
        panelRect.sizeDelta = new Vector2(260, h);
        if (keyIcon != null) keyIcon.enabled = false;
        if (keyNameEnd < 0) return;

        list.ForceMeshUpdate();
        for (int i = 0; i < list.textInfo.characterCount; i++)
        {
            var character = list.textInfo.characterInfo[i];
            if (character.index != keyNameEnd) continue;
            if (keyIcon == null)
                keyIcon = UIKit.Picture(list.rectTransform, DungeonGenerator.BossKeySprite, Vector2.zero, new Vector2(18, 18));
            keyIcon.rectTransform.localPosition = new Vector3(character.xAdvance + 11, (character.ascender + character.descender) * .5f);
            keyIcon.enabled = true;
            break;
        }
    }

    void RefreshCreativeButtons()
    {
        if (!NetSession.IsHost || CreativeMode.Instance == null) return;
        foreach (var pair in creativeButtons) pair.Value.rect.gameObject.SetActive(false);
        list.ForceMeshUpdate();
        int row = 1;
        foreach (var player in s.Players.Values)
        {
            int line = row++;
            if (player.id == s.LocalId || line >= list.textInfo.lineCount) continue;
            int id = player.id;
            if (!creativeButtons.TryGetValue(id, out var button))
            {
                button = UIKit.Button(list.rectTransform, "", Vector2.zero, new Vector2(34, 22),
                    () => { NetCoop.ToggleCreative(id); RefreshCreativeButtons(); }, UIKit.Style.Normal, 13, false);
                creativeButtons[id] = button;
            }
            bool allowed = NetCoop.CanUseCreative(id);
            button.SetLabel(allowed ? "−C" : "+C");
            button.rect.name = allowed ? "Retirar Creatiu" : "Donar Creatiu";
            button.rect.localPosition = new Vector3(list.rectTransform.rect.xMax + 22, list.textInfo.lineInfo[line].baseline + 5);
            button.rect.gameObject.SetActive(true);
        }
    }

    void ShowBackConfirmation()
    {
        if (confirmation != null) return;
        var dim = UIKit.Box(transform, Vector2.zero, Vector2.zero, new Color(0, .01f, .02f, .78f), "Confirmar tornada al lobby");
        UIKit.Stretch(dim);
        confirmation = UIKit.Box(dim, Vector2.zero, new Vector2(560, 250), new Color(.06f, .115f, .15f), "Confirmació");
        UIKit.Box(confirmation, new Vector2(0, 122), new Vector2(560, 6), UIKit.Gold);
        UIKit.Text(confirmation, "TORNAR TOTS AL LOBBY?", new Vector2(0, 65), new Vector2(520, 55), 27, TextAlignmentOptions.Center, UIKit.Gold);
        UIKit.Text(confirmation, "Tots eixiran de la partida actual.", new Vector2(0, 15), new Vector2(500, 35), 19, TextAlignmentOptions.Center, UIKit.TextColor);
        UIKit.Button(confirmation, "CANCEL·LAR", new Vector2(-135, -65), new Vector2(220, 56), CloseBackConfirmation, UIKit.Style.Normal, 20);
        UIKit.Button(confirmation, "TORNAR", new Vector2(135, -65), new Vector2(220, 56), () =>
        {
            CloseBackConfirmation();
            if (s != null && NetSession.Active && NetSession.IsHost) s.BackToLobby();
        }, UIKit.Style.Danger, 20);
    }

    void CloseBackConfirmation()
    {
        if (confirmation == null) return;
        Destroy(confirmation.parent.gameObject);
        confirmation = null;
    }
}
