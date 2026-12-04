using TMPro;
using UnityEngine;
using UnityEngine.UI;

// v1.7.1: al lobby, «MAPA CREAT» obri la llista dels mapes que has fet al Creador. En triar-ne un passa a ser el mapa de la sala
// (i el mode de joc); amb CANCEL·LAR no canvia res.
public class CustomMapPickerUI : MonoBehaviour
{
    static CustomMapPickerUI instance;
    GameObject canvas;
    TextMeshProUGUI message;

    public static bool Open => instance != null;

    public static void Show(NetSession session)
    {
        if (instance != null || session == null || !NetSession.IsHost) return;
        var go = new GameObject("Triar mapa creat");
        instance = go.AddComponent<CustomMapPickerUI>();
        instance.Build(session);
    }

    void Build(NetSession session)
    {
        canvas = UIKit.Canvas("Mapes creats", 130);
        canvas.transform.SetParent(transform, false);
        UIKit.Box(canvas.transform, Vector2.zero, new Vector2(4000, 3000), new Color(0, 0, 0, .72f), "Fosc");
        var panel = UIKit.Box(canvas.transform, Vector2.zero, new Vector2(760, 680), new Color(.04f, .08f, .12f, .98f), "Panell");
        UIKit.Text(panel, "ELS TEUS MAPES", new Vector2(0, 300), new Vector2(700, 56), 38, TextAlignmentOptions.Center, UIKit.Gold);

        var names = MapStore.List();
        if (names.Length == 0)
        {
            UIKit.Text(panel, "Encara no tens cap mapa creat.\nFes-ne un al CREADOR (menú principal) i torna ací.", new Vector2(0, 40), new Vector2(660, 140), 24, TextAlignmentOptions.Center, UIKit.Muted);
        }
        else
        {
            var content = UIKit.ScrollList(panel, new Vector2(0, 30), new Vector2(690, 470), out _, 6);
            for (int i = 0; i < names.Length; i++)
            {
                string name = names[i];
                bool current = session.HasCustomMap && session.CustomMapName == name && session.Room.mode == RoomMode.CustomMap;
                var row = UIKit.ListRow(content, 56, current ? UIKit.RowSelected : (i % 2 == 0 ? UIKit.Row : UIKit.RowAlt));
                row.gameObject.AddComponent<Button>().onClick.AddListener(() => Choose(session, name));
                var label = UIKit.Text(row, NetSession.CleanName(name, 36) + (current ? "   (triat)" : ""), new Vector2(0, 0), new Vector2(640, 48), 24, TextAlignmentOptions.MidlineLeft, UIKit.TextColor);
                label.raycastTarget = false;
            }
        }
        message = UIKit.Text(panel, "", new Vector2(0, -270), new Vector2(700, 44), 19, TextAlignmentOptions.Center, UIKit.Red);
        UIKit.Button(panel, "CANCEL·LAR", new Vector2(0, -310), new Vector2(320, 52), Close, UIKit.Style.Normal, 24);
    }

    void Choose(NetSession session, string name)
    {
        if (!session.SetCustomMapFromStore(name, out string error)) { message.text = error ?? "No s'ha pogut triar eixe mapa."; return; }
        Close();
    }

    void Close()
    {
        if (instance == this) instance = null;
        Destroy(gameObject);
    }

    void OnDestroy() { if (instance == this) instance = null; }
}
