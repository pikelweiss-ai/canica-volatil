using UnityEngine;
using UnityEngine.UI;

// v1.7: els efectes actius del PvP. Una casella per efecte amb la icona del potenciador i una barra:
// la velocitat i el mal es buiden amb el temps, l'escut amb el que en queda i el matoll no en té.
// Només ixen les actives, centrades damunt de la hotbar.
public class PvpEffects
{
    public const int Speed = 0, Damage = 1, Shield = 2, Hidden = 3;
    const float Size = 48f, Gap = 8f, BarWidth = 38f;

    class Chip
    {
        public RectTransform root, back, fill;
        public float total, left, shown; // total: el temps que tenia en agafar-lo
    }

    readonly Chip[] chips = new Chip[4];

    public PvpEffects(Transform parent, float height, Sprite[] icons, Color[] colors)
    {
        for (int i = 0; i < chips.Length; i++)
        {
            var chip = chips[i] = new Chip();
            chip.root = UIKit.Box(parent, Vector2.zero, new Vector2(Size, Size + 8f), new Color(.04f, .07f, .11f, .88f), "Efecte " + i);
            chip.root.anchorMin = chip.root.anchorMax = chip.root.pivot = new Vector2(.5f, 0f);
            chip.root.anchoredPosition = new Vector2(0f, height);
            chip.root.GetComponent<Image>().raycastTarget = false;
            var icon = UIKit.Picture(chip.root, icons[i], new Vector2(0f, 5f), Vector2.one * 34f);
            icon.raycastTarget = false;
            chip.back = UIKit.Box(chip.root, new Vector2(0f, -21f), new Vector2(BarWidth + 2f, 8f), new Color(.2f, .2f, .26f, 1f), "Temps");
            chip.back.GetComponent<Image>().raycastTarget = false;
            chip.fill = UIKit.Box(chip.back, Vector2.zero, new Vector2(BarWidth, 6f), colors[i], "Queda");
            chip.fill.anchorMin = chip.fill.anchorMax = chip.fill.pivot = new Vector2(0f, .5f);
            chip.fill.anchoredPosition = new Vector2(1f, 0f);
            chip.fill.GetComponent<Image>().raycastTarget = false;
            chip.root.gameObject.SetActive(false);
        }
    }

    // Efecte amb temps: «seconds» és el que queda. Si en queda més que abans, s'ha tornat a agafar.
    public void Timed(int kind, float seconds)
    {
        var chip = chips[kind];
        if (seconds <= 0f) { chip.total = chip.left = chip.shown = 0f; return; }
        if (seconds > chip.left + .9f) chip.total = seconds; // marge ample: amb lag el temps que arriba pot pujar un poc
        chip.left = seconds;
        chip.shown = Mathf.Clamp01(seconds / Mathf.Max(.01f, chip.total));
    }

    // Efecte sense temps: la barra és la quantitat que queda (o no n'hi ha)
    public void Amount(int kind, float amount, bool withBar = true)
    {
        var chip = chips[kind];
        chip.shown = Mathf.Clamp01(amount);
        chip.back.gameObject.SetActive(withBar);
    }

    public void Arrange(float height)
    {
        int active = 0;
        foreach (var chip in chips) if (chip.shown > 0f) active++;
        float x = -(active - 1) * (Size + Gap) * .5f;
        foreach (var chip in chips)
        {
            bool on = chip.shown > 0f;
            if (chip.root.gameObject.activeSelf != on) chip.root.gameObject.SetActive(on);
            if (!on) continue;
            chip.root.anchoredPosition = new Vector2(x, height);
            chip.fill.sizeDelta = new Vector2(BarWidth * chip.shown, 6f);
            x += Size + Gap;
        }
    }

    // Per a les proves: quant de barra queda (0 = no es veu)
    public float Left(int kind) => chips[kind].root.gameObject.activeSelf ? chips[kind].shown : 0f;
}
