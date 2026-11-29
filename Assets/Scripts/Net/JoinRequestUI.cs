using TMPro;
using UnityEngine;

// v1.7: avís a l'amfitrió quan algú nou vol entrar a la partida en marxa.
// Es respon amb els botons o amb F5 (acceptar) i F6 (rebutjar).
public class JoinRequestUI : MonoBehaviour
{
    static JoinRequestUI instance;
    GameObject canvas;
    TextMeshProUGUI label;
    int shownTicket = -1;

    public static bool Visible => instance != null && instance.canvas != null;

    public static void Ensure()
    {
        if (instance != null) return;
        var go = new GameObject("Peticions per a unir-se");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<JoinRequestUI>();
    }

    void Update()
    {
        var session = NetSession.Instance;
        if (session == null || !NetSession.Active || session.JoinRequests.Count == 0)
        {
            if (canvas != null) { Destroy(canvas); canvas = null; shownTicket = -1; }
            return;
        }
        var request = session.JoinRequests[0];
        if (canvas == null || shownTicket != request.ticket) Build(request);
        int seconds = Mathf.Max(0, Mathf.CeilToInt(request.expires - Time.realtimeSinceStartup));
        int others = session.JoinRequests.Count - 1;
        label.text = "<b>" + NetSession.Safe(request.name) + "</b> vol unir-se a la partida\n<size=75%><color=#8AA4A8>Entrarà quan acabe la sala · " + seconds + " s" +
                     (others > 0 ? " · " + others + " més en espera" : "") + "</color></size>";
        if (Input.GetKeyDown(KeyCode.F5)) session.AnswerJoin(request.ticket, true);
        else if (Input.GetKeyDown(KeyCode.F6)) session.AnswerJoin(request.ticket, false);
    }

    void Build(NetSession.JoinRequest request)
    {
        if (canvas != null) Destroy(canvas);
        shownTicket = request.ticket;
        canvas = UIKit.Canvas("Unir-se a la partida", 120);
        DontDestroyOnLoad(canvas);
        var box = UIKit.Box(canvas.transform, Vector2.zero, new Vector2(620, 150), new Color(.03f, .07f, .1f, .94f), "Peticio");
        box.anchorMin = box.anchorMax = new Vector2(.5f, 1f); box.pivot = new Vector2(.5f, 1f); box.anchoredPosition = new Vector2(0, -90);
        label = UIKit.Text(box, "", new Vector2(0, 28), new Vector2(590, 80), 22, TextAlignmentOptions.Center);
        int ticket = request.ticket;
        UIKit.Button(box, "ACCEPTAR (F5)", new Vector2(-135, -42), new Vector2(240, 46), () => NetSession.Instance.AnswerJoin(ticket, true), UIKit.Style.Success, 17);
        UIKit.Button(box, "REBUTJAR (F6)", new Vector2(135, -42), new Vector2(240, 46), () => NetSession.Instance.AnswerJoin(ticket, false), UIKit.Style.Normal, 17);
    }
}
