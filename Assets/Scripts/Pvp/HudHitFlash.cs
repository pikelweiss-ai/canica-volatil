using UnityEngine;
using UnityEngine.UI;

// v1.7.1: quan reps mal, la teua barra de vida parpelleja en roig i es sacseja un poc.
// Es posa damunt d'una barra del HUD (PvP o PVP lliure): Pulse() la fa tremolar uns 0,45 s.
// No toca els colors ni la posició que posen els altres: el roig és una capa pròpia, i el sacseig
// es resta de la posició que tinga la barra en acabar (si algú la mou mentrestant, ho respecta).
public class HudHitFlash : MonoBehaviour
{
    public const float Duration = .45f, Amplitude = 5f;
    Image overlay;
    float until = -1f;
    Vector2 applied, posAfter;
    int pulses;

    public static float StrengthOverride = -1f; // proves: força fixa (si és negativa, la de les opcions)
    static float Strength => StrengthOverride >= 0f ? StrengthOverride : GameOptions.HitFlash;
    public int Pulses => pulses;
    public bool Active => Time.unscaledTime < until;

    public static HudHitFlash Attach(RectTransform bar)
    {
        var flash = bar.GetComponent<HudHitFlash>();
        if (flash != null) return flash;
        flash = bar.gameObject.AddComponent<HudHitFlash>();
        var layer = UIKit.Box(bar, Vector2.zero, bar.sizeDelta, new Color(1f, .12f, .1f, 0f), "Parpelleig de mal");
        layer.anchorMin = Vector2.zero; layer.anchorMax = Vector2.one; layer.offsetMin = layer.offsetMax = Vector2.zero;
        layer.SetAsLastSibling();
        flash.overlay = layer.GetComponent<Image>();
        flash.overlay.raycastTarget = false;
        return flash;
    }

    public void Pulse() { until = Time.unscaledTime + Duration; pulses++; }

    void LateUpdate()
    {
        var rt = (RectTransform)transform;
        // Posició de la barra sense el sacseig anterior (si l'han recolocat, és la que té ara)
        Vector2 basePosition = rt.anchoredPosition == posAfter ? posAfter - applied : rt.anchoredPosition;
        float left = until - Time.unscaledTime;
        if (left <= 0f)
        {
            applied = Vector2.zero;
            rt.anchoredPosition = posAfter = basePosition;
            if (overlay != null && overlay.color.a != 0f) overlay.color = new Color(1f, .12f, .1f, 0f);
            return;
        }
        float k = left / Duration, strength = Strength;   // Ajustos > Opcions: 1 = com abans, 0 = res
        applied = Random.insideUnitCircle * Amplitude * k * strength;
        rt.anchoredPosition = posAfter = basePosition + applied;
        float blink = .5f + .5f * Mathf.Sin(Time.unscaledTime * 42f);
        if (overlay != null) overlay.color = new Color(1f, .12f, .1f, k * strength * (.18f + .42f * blink));
    }
}
