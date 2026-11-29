using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// v1.7: l'avís d'assoliment quan es descobrix una peça exclusiva. Baixa des de dalt amb confeti i fanfàrria,
// ensenya la peça (animada si en té) i se'n va a soles. No tapa els clics i seguix encara que es canvie d'escena.
public class AchievementPopup : MonoBehaviour
{
    public const float Duration = 5.5f;
    static AchievementPopup active;
    static readonly Queue<(CosmeticKind kind, int index)> waiting = new();
    static AudioClip fanfare;
    public static int Shown { get; private set; } // per a les proves

    RectTransform panel;
    Image picture;
    SkinFrames frames;
    float started;
    readonly List<(RectTransform rect, Vector2 from, Vector2 speed, float spin)> confetti = new();

    public static string Title(CosmeticKind kind) => kind == CosmeticKind.Hats ? "BARRET CONSEGUIT!!" :
        kind == CosmeticKind.Trails ? "ESTELA CONSEGUIDA!!" : "SKIN CONSEGUIDA!!";

    public static void Show(CosmeticKind kind, int index)
    {
        if (active != null) { waiting.Enqueue((kind, index)); return; }
        var canvas = UIKit.Canvas("Assoliment", 200);
        DontDestroyOnLoad(canvas);
        active = canvas.AddComponent<AchievementPopup>();
        active.Build(canvas.transform, kind, index);
        Shown++;
    }

    void Build(Transform root, CosmeticKind kind, int index)
    {
        started = Time.unscaledTime;
        var db = CosmeticsDatabase.Instance;
        var item = kind == CosmeticKind.Skins ? db.skins[index] : kind == CosmeticKind.Hats ? db.hats[index] : null;

        panel = UIKit.Box(root, new Vector2(0, 700), new Vector2(760, 188), UIKit.Gold, "Assoliment");
        var inner = UIKit.Box(panel, Vector2.zero, new Vector2(748, 176), UIKit.Ink, "Fons");
        var frame = UIKit.Box(inner, new Vector2(-280, 0), new Vector2(164, 164), UIKit.Row, "Marc");
        if (item != null && item.sprite != null)
        {
            picture = UIKit.Picture(frame, item.sprite, Vector2.zero, new Vector2(160, 160));
            frames = item.animation;
        }
        UIKit.Text(inner, Title(kind), new Vector2(88, 46), new Vector2(540, 52), 42, TextAlignmentOptions.Center, UIKit.Gold);
        UIKit.Text(inner, CosmeticStore.Name(kind, index), new Vector2(88, -6), new Vector2(540, 44), 34, TextAlignmentOptions.Center, UIKit.TextColor);
        UIKit.Text(inner, "Exclusiva secreta · ja la tens a PERSONALITZAR", new Vector2(88, -52), new Vector2(540, 32), 21,
            TextAlignmentOptions.Center, UIKit.Dim);

        Color[] colors = { UIKit.Gold, UIKit.Green, new Color(.98f, .17f, .69f), new Color(.3f, .6f, 1f), new Color(.93f, .19f, 0f), Color.white };
        for (int i = 0; i < 46; i++)
        {
            var piece = UIKit.Box(root, new Vector2(0, 900), Vector2.one * Random.Range(9f, 17f), colors[i % colors.Length], "Confeti");
            confetti.Add((piece, new Vector2(Random.Range(-400f, 400f), 360f + Random.Range(-30f, 30f)),
                new Vector2(Random.Range(-240f, 240f), Random.Range(60f, 420f)), Random.Range(-400f, 400f)));
        }
        foreach (var graphic in root.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
        GameAudio.Play(Fanfare(), .8f);
    }

    void Update()
    {
        float t = Time.unscaledTime - started;
        // Baixa amb un botet, es queda i torna a pujar
        float enter = Mathf.Clamp01(t / .45f), leave = Mathf.Clamp01((t - (Duration - .4f)) / .4f);
        float back = 1f + 2.2f * Mathf.Pow(enter - 1f, 3f) + 1.2f * Mathf.Pow(enter - 1f, 2f);
        panel.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(Mathf.LerpUnclamped(700f, 360f, back), 700f, leave * leave));
        foreach (var piece in confetti)
        {
            piece.rect.anchoredPosition = piece.from + piece.speed * t + Vector2.down * (260f * t * t);
            piece.rect.localRotation = Quaternion.Euler(0f, 0f, piece.spin * t);
            if (t > 2.6f) piece.rect.gameObject.SetActive(false);
        }
        if (frames != null && picture != null)
        {   // la skin animada celebra amb el like i es queda parpellejant
            int step = (int)(t * 7f);
            picture.sprite = step < frames.like.Length * 2 ? frames.like[step % frames.like.Length] : t % 2.4f > 2.2f ? frames.blink : frames.idle;
        }
        if (t < Duration) return;
        active = null;
        Destroy(gameObject);
        if (waiting.Count > 0) { var next = waiting.Dequeue(); Show(next.kind, next.index); }
    }

    void OnDestroy() { if (active == this) active = null; }

    // Fanfàrria curta generada per codi (do-mi-sol-do i un acord final)
    static AudioClip Fanfare()
    {
        if (fanfare != null) return fanfare;
        const int rate = 44100;
        (float start, float length, float note)[] notes =
        {
            (0f, .12f, 523.25f), (.11f, .12f, 659.25f), (.22f, .12f, 783.99f), (.33f, .26f, 1046.5f),
            (.62f, .7f, 783.99f), (.62f, .7f, 1046.5f), (.62f, .7f, 1318.5f)
        };
        var data = new float[(int)(rate * 1.4f)];
        foreach (var n in notes)
            for (int i = 0; i < (int)(n.length * rate); i++)
            {
                int at = (int)(n.start * rate) + i;
                if (at >= data.Length) break;
                float t = (float)i / rate, phase = 2f * Mathf.PI * n.note * t;
                float wave = Mathf.Sin(phase) * .6f + Mathf.Sign(Mathf.Sin(phase)) * .2f;
                data[at] = Mathf.Clamp(data[at] + wave * Mathf.Min(1f, t * 60f) * Mathf.Exp(-t * 3.5f) * .28f, -1f, 1f);
            }
        fanfare = AudioClip.Create("Assoliment", data.Length, 1, rate, false);
        fanfare.SetData(data, 0);
        return fanfare;
    }
}
