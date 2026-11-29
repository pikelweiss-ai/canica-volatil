using UnityEngine;

// Item de cura (poma, bena, poció, farmaciola).
// Es crea amb: clic dret a Project -> Create -> Canica -> Item de cura
// Els que estan a Assets/Resources/Items els troben sols els cofres i els enemics.
[CreateAssetMenu(fileName = "NouItemCura", menuName = "Canica/Item de cura")]
public class HealItem : ScriptableObject
{
    public string itemName = "Poma";
    public Sprite icon;
    public int healAmount = 1;               // Cors que torna
    public ChestRarity rarity = ChestRarity.Comu;
    [Header("v1.7: cures que donen velocitat (el Lean)")]
    public float speedMultiplier = 1f;
    public float speedSeconds = 0f;
    public bool GivesSpeed => speedSeconds > 0f && speedMultiplier > 1f;
    [Header("v1.7: cures que continuen curant (el Batut verd)")]
    public int regenAmount = 0;      // cors que tornen més tard
    public float regenDelay = 0f;
    public bool Regenerates => regenAmount > 0 && regenDelay > 0f;
    public int TotalHeal => healAmount + (Regenerates ? regenAmount : 0);
    public bool IsMatcha => name == "BatutVerd";
    // v1.7: el Matcha i el Lean són només dels modes PvP; a la masmorra no ixen (ni cofres, ni botigues, ni botí)
    public bool PvpOnly => IsMatcha || name == "Lean";
    public bool CanDrop => !PvpOnly || PvpMatch.Active || RunAmulets.PvpGame;

    void OnEnable()
    {
        if (IsMatcha) itemName = "Matcha";
    }

    static HealItem[] all;

    public static HealItem[] All
    {
        get
        {
            if (all == null || all.Length == 0) all = Resources.LoadAll<HealItem>("Items");
            return all;
        }
    }

    // Item a l'atzar fins a una raresa (els comuns surten més)
    public static HealItem Random(ChestRarity maxRarity = ChestRarity.Llegendari)
    {
        HealItem[] items = All == null ? null : System.Array.FindAll(All, i => i != null && i.CanDrop);
        if (items == null || items.Length == 0) return null;

        float total = 0f;
        foreach (HealItem i in items) if (CosmeticStore.Rank(i.rarity) <= CosmeticStore.Rank(maxRarity)) total += Weight(i.rarity);
        float r = UnityEngine.Random.value * total;
        foreach (HealItem i in items)
        {
            if (CosmeticStore.Rank(i.rarity) > CosmeticStore.Rank(maxRarity)) continue;
            r -= Weight(i.rarity);
            if (r <= 0f) return i;
        }
        return items[0];
    }

    public static HealItem RandomCommon() => Random(ChestRarity.Rar);

    static float Weight(ChestRarity r) => r == ChestRarity.PocComu ? 4.5f : r == ChestRarity.Comu ? 6f : r == ChestRarity.Rar ? 3f : r == ChestRarity.Epic ? 1.5f : 0.6f;
}
