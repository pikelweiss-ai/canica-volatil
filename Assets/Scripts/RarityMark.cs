using UnityEngine;
using UnityEngine.UI;

// v1.7: la qualitat de les coses de l'inventari (armes i cures): una llum del color que puja des de baix i una
// franja. La vora de la casella es queda per a la selecció, perquè no es confonguen.
public class RarityMark
{
    static Sprite fade;
    readonly Image glow, strip;

    // S'ha de crear abans que la icona perquè quede darrere
    public RarityMark(Transform slot, float inset)
    {
        glow = Make(slot, "Llum de qualitat", new Vector2(0f, 0f), new Vector2(1f, .66f), new Vector2(inset, inset), new Vector2(-inset, 0f));
        glow.sprite = Fade();
        strip = Make(slot, "Franja de qualitat", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(inset, inset), new Vector2(-inset, inset + 5f));
        Hide();
    }

    public void Hide() => glow.enabled = strip.enabled = false;

    public void Show(ChestRarity rarity)
    {
        var color = ItemGraphics.RarityColor(rarity);
        bool common = rarity == ChestRarity.Comu;
        glow.color = new Color(color.r, color.g, color.b, common ? .22f : .72f);
        strip.color = new Color(color.r, color.g, color.b, common ? .75f : 1f);
        glow.enabled = strip.enabled = true;
    }

    // El color per a un text sobre fons fosc
    public static Color Text(ChestRarity rarity) => rarity == ChestRarity.Comu ? new Color(.92f, .93f, .95f) : Color.Lerp(ItemGraphics.RarityColor(rarity), Color.white, .38f);

    static Image Make(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        var rect = image.rectTransform;
        rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
        image.raycastTarget = false;
        return image;
    }

    static Sprite Fade()
    {
        if (fade != null) return fade;
        const int height = 32;
        var texture = new Texture2D(1, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < height; y++)
        {
            float k = 1f - y / (height - 1f);
            texture.SetPixel(0, y, new Color(1f, 1f, 1f, k * k));
        }
        texture.Apply(false, true);
        return fade = Sprite.Create(texture, new Rect(0, 0, 1, height), Vector2.one * .5f, height);
    }
}
