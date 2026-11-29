using UnityEngine;

// v1.7: la clau del boss a terra. Es veu com les armes tirades: flota pujant i baixant,
// amb vora daurada i una ombra redona que s'encongix quan la clau puja.
// Qui l'arreplega ho decidix DungeonGenerator (TickBossKey): açò és només el dibuix.
public class BossKeyFloat : MonoBehaviour
{
    const float Height = .3f, Bob = .06f, Speed = 3f;
    Transform visual, shadow;
    Vector3 shadowScale, from, to;
    float popStart, popTime;

    public bool Popping => popTime > 0f && Time.time < popStart + popTime;
    public float VisualHeight => visual.localPosition.y;

    public static GameObject Create(Vector3 position, Sprite sprite)
    {
        var root = new GameObject("Clau del boss");
        root.transform.position = position;
        var key = root.AddComponent<BossKeyFloat>();

        var shadowGo = new GameObject("Ombra");
        shadowGo.transform.SetParent(root.transform, false);
        var shade = shadowGo.AddComponent<SpriteRenderer>();
        shade.sprite = ItemGraphics.RoundShadow;
        shade.color = new Color(0f, 0f, 0f, 130f / 255f);
        shade.sortingLayerName = "Shadows";
        key.shadow = shadowGo.transform;
        key.shadowScale = key.shadow.localScale;

        var visualGo = new GameObject("Sprite");
        visualGo.transform.SetParent(root.transform, false);
        visualGo.transform.localPosition = Vector3.up * Height;
        var renderer = visualGo.AddComponent<SpriteRenderer>();
        renderer.sprite = ItemGraphics.Outlined(sprite, ItemGraphics.RarityColor(ChestRarity.Llegendari));
        renderer.sortingLayerName = "Player";
        renderer.sortingOrder = 18;
        key.visual = visualGo.transform;
        return root;
    }

    // Bot en arc des del cofre fins a la casella on es queda
    public void Pop(Vector3 start, Vector3 end, float seconds)
    {
        from = start;
        to = end;
        popStart = Time.time;
        popTime = seconds;
        transform.position = start;
        visual.localPosition = Vector3.up * Height;
    }

    void OnDisable()
    {
        if (popTime <= 0f) return;
        popTime = 0f;
        transform.position = to;
    }

    void Update()
    {
        if (popTime > 0f)
        {
            float k = Mathf.Clamp01((Time.time - popStart) / popTime);
            transform.position = Vector3.Lerp(from, to, k);
            visual.localPosition = Vector3.up * (Height + Mathf.Sin(k * Mathf.PI) * .7f);
            if (k >= 1f) popTime = 0f;
            return;
        }
        float s = Mathf.Sin(Time.time * Speed);
        visual.localPosition = Vector3.up * (Height + s * Bob);
        shadow.localScale = shadowScale * (1f - .12f * (s + 1f) * .5f);
    }
}
