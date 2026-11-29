using System.Collections;
using UnityEngine;

// v1.7: un amulet tirat a terra. Es veu com les armes i les cures: flota amb ombra i vora del color de la qualitat.
// L'arreplega qui passa per damunt amb una ranura lliure (i que no en porte ja un d'igual).
// Online decidix l'amfitrió: ell l'equipa al primer que li'l demana (NetShared, Kind.Amulet).
public class AmuletPickup : MonoBehaviour
{
    public Amulet amulet;
    public float pickupRange = 0.6f;

    private Transform visual, shadow;
    private Vector3 shadowScale;
    private Transform player;
    private bool ready;
    private bool waitForPlayerToLeave = true; // sempre ix d'una tirada: qui la té damunt s'ha d'apartar primer
    private float bob;

    public static AmuletPickup Spawn(Amulet amulet, Vector3 from, Vector3 to)
    {
        var info = RunAmulets.Info(amulet);
        if (info == null) return null;
        if (DungeonGenerator.Instance != null)
        {
            to = TileNav.DropDestination(from, to);
            to = DungeonGenerator.Instance.KeepDropClearOfPortals(to);
        }
        var go = new GameObject("Amulet " + info.name);
        go.transform.position = from;
        var pickup = go.AddComponent<AmuletPickup>();
        pickup.amulet = amulet;
        pickup.Build(info);
        pickup.StartCoroutine(pickup.PopOut(from, to));
        NetShared.Spawned(pickup, NetShared.Kind.Amulet, ((int)amulet).ToString(), from, to);
        return pickup;
    }

    void Build(AmuletInfo info)
    {
        bob = Random.Range(0f, 10f);

        var shadowGo = new GameObject("Ombra");
        shadowGo.transform.SetParent(transform, false);
        var shade = shadowGo.AddComponent<SpriteRenderer>();
        shade.sprite = ItemGraphics.RoundShadow;
        shade.color = new Color(0f, 0f, 0f, 130f / 255f);
        shade.sortingLayerName = "Shadows";
        shadow = shadowGo.transform;
        shadowScale = shadow.localScale;

        var visualGo = new GameObject("Sprite");
        visualGo.transform.SetParent(transform, false);
        visualGo.transform.localPosition = Vector3.up * 0.3f;
        var renderer = visualGo.AddComponent<SpriteRenderer>();
        var icon = info.Icon;
        if (icon != null) renderer.sprite = ItemGraphics.Outlined(icon, ItemGraphics.RarityColor(info.rarity));
        else { renderer.sprite = Fx.PixelCircle(6); renderer.color = ItemGraphics.RarityColor(info.rarity); }
        renderer.sortingLayerName = "Player";
        renderer.sortingOrder = 3;
        visual = visualGo.transform;
        visual.localScale = Vector3.one * ItemGraphics.WorldScale(icon, 0.75f);
    }

    IEnumerator PopOut(Vector3 from, Vector3 to)
    {
        float t = 0f;
        while (t < 0.4f)
        {
            float k = t / 0.4f;
            transform.position = Vector3.Lerp(from, to, k);
            visual.localPosition = Vector3.up * (0.3f + Mathf.Sin(k * Mathf.PI) * 0.6f);
            t += Time.deltaTime;
            yield return null;
        }
        transform.position = to;
        yield return new WaitForSeconds(0.2f);
        ready = true;
    }

    void Update()
    {
        if (!ready) return;
        float s = Mathf.Sin((Time.time + bob) * 3f);
        visual.localPosition = Vector3.up * (0.3f + s * 0.06f);
        shadow.localScale = shadowScale * (1f - 0.12f * (s + 1f) * 0.5f);

        if (player == null || !player.gameObject.activeInHierarchy)
        {
            var local = GameObject.FindWithTag("Player");
            if (local == null) return;
            player = local.transform;
        }
        float distance = Vector2.Distance(player.position, transform.position);
        if (waitForPlayerToLeave)
        {
            if (distance > pickupRange + 0.3f) waitForPlayerToLeave = false;
            return;
        }
        if (distance > pickupRange || !RunAmulets.CanTake(RunAmulets.LocalId, amulet)) return;
        // Online: el client ho demana a l'amfitrió i és ell qui li'l posa
        if (NetShared.Claim(this, Collect)) return;
        if (RunAmulets.PickUp(RunAmulets.LocalId, amulet)) Collect();
    }

    void Collect()
    {
        ItemGraphics.PlayPickupSound(transform.position);
        var info = RunAmulets.Info(amulet);
        if (info != null) Fx.Text(transform.position, info.name, Color.white, 3f);
        Destroy(gameObject);
    }
}
