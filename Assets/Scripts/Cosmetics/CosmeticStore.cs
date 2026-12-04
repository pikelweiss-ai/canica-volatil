using System;
using UnityEngine;

public enum CosmeticKind { Skins, Hats, Trails }

public static class CosmeticStore
{
    const string Migrated = "Cosmetics_Store_v1";
    public static string Key(CosmeticKind kind) => kind switch
    {
        CosmeticKind.Skins => CosmeticsDatabase.KeySkin,
        CosmeticKind.Hats => CosmeticsDatabase.KeyHat,
        CosmeticKind.Trails => CosmeticsDatabase.KeyTrail,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    public static int Count(CosmeticKind kind)
    {
        var db = CosmeticsDatabase.Instance;
        return kind switch
        {
            CosmeticKind.Skins => db?.skins?.Length ?? 0,
            CosmeticKind.Hats => db?.hats?.Length ?? 0,
            CosmeticKind.Trails => db?.trails?.Length ?? 0,
            _ => 0
        };
    }

    public static int Equipped(CosmeticKind kind)
    {
        int index = CosmeticsDatabase.Get(Key(kind), Count(kind));
        return kind == CosmeticKind.Trails ? PlayableTrail(index) : index;
    }

    public static bool Retired(CosmeticKind kind, int index) =>
        kind == CosmeticKind.Trails && Valid(kind, index) && Name(kind, index) == "Foc";

    // Reservem l'índex antic per a les preferències i els missatges de xarxa.
    public static int PlayableTrail(int index)
    {
        if (!Retired(CosmeticKind.Trails, index)) return index;
        int replacement = Array.FindIndex(CosmeticsDatabase.Instance.trails, trail => trail.name == "Espurnes");
        return Mathf.Max(0, replacement);
    }

    public static string Name(CosmeticKind kind, int index)
    {
        var db = CosmeticsDatabase.Instance;
        return kind switch
        {
            CosmeticKind.Skins => index == 0 ? "Original" : db.skins[index].name,
            CosmeticKind.Hats => string.IsNullOrEmpty(db.hats[index].name) ? "Cap" : db.hats[index].name,
            CosmeticKind.Trails => db.trails[index].name,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }

    static bool Valid(CosmeticKind kind, int index) => index >= 0 && index < Count(kind);

    static string OwnershipKey(CosmeticKind kind, int index)
    {
        var db = CosmeticsDatabase.Instance;
        string id = kind switch
        {
            CosmeticKind.Skins => db.skins[index].sprite != null ? db.skins[index].sprite.name : db.skins[index].name,
            CosmeticKind.Hats => db.hats[index].sprite != null ? db.hats[index].sprite.name : db.hats[index].name,
            _ => Name(kind, index)
        };
        return "Cos_Owned_" + kind + "_" + id;
    }

    static void ImportLegacyEquipment()
    {
        if (PlayerPrefs.GetInt(Migrated) != 0 || CosmeticsDatabase.Instance == null) return;
        foreach (var kind in new[] { CosmeticKind.Skins, CosmeticKind.Hats, CosmeticKind.Trails })
        {
            int index = Equipped(kind);
            if (Valid(kind, index)) PlayerPrefs.SetInt(OwnershipKey(kind, index), 1);
        }
        PlayerPrefs.SetInt(Migrated, 1);
        PlayerPrefs.Save();
    }

    public static bool Owned(CosmeticKind kind, int index)
    {
        if (!Valid(kind, index) || Retired(kind, index)) return false;
        ImportLegacyEquipment();
        if (kind == CosmeticKind.Trails && Name(kind, index) == "Espurnes" &&
            (PlayerPrefs.GetInt("Cos_Owned_Trails_Foc") != 0 || Retired(kind, PlayerPrefs.GetInt(Key(kind))))) return true;
        return (Price(kind, index) == 0 && !IsExclusive(kind, index)) || PlayerPrefs.GetInt(OwnershipKey(kind, index)) != 0;
    }

    public static bool IsExclusive(CosmeticKind kind, int index) =>
        kind == CosmeticKind.Skins && Valid(kind, index) &&
        (Name(kind, index) == NightSkinReward.Skin || Name(kind, index) == SemeInxoSkin.Name);

    // Les exclusives són secretes: fins que no la tens no ix enlloc, ni a la tenda ni a l'armari
    public static bool Hidden(CosmeticKind kind, int index) => IsExclusive(kind, index) && !Owned(kind, index);

    static System.Collections.Generic.Dictionary<string, ChestRarity> hatQuality, trailQuality;
    static System.Collections.Generic.Dictionary<string, ChestRarity> Assigned(CosmeticKind kind)
    {
        if (hatQuality == null)
        {
            hatQuality = Table(
                "Cap|Gorra|Flor",
                "Bolet|Cuiner|Explorador|Enginyer|Orelles de gat|Antenes|Cowboy|Gorra de repartidor",
                "Banyes|Copalta|Viking|Capità|Bruixa|Con de trànsit|Kippà",
                "Samurai|Cristall|Mag|Casc d'astronauta|Sultà|Pirata|Barret de medusa|Antena parabòlica",
                "Corona|Aureola|Turban|Copa amb trenes|Drac de paper");
            trailQuality = Table(
                "Cap|Blanc",
                "Punts de pluja|Menta|Bombolles|Fulles|Petjades|Corall",
                "Gel|Toxic|Espurnes|Ziga-zaga|Cors|Obsidiana|Petjades d'ànec",
                "Elèctric|Or|Flamarada|Floc de neu|Pols d'estrelles|Diamants|Segell lunar|Engranatges|Glifs de neó|Notes de música",
                "Arc de Sant Martí|Cosmos|Estrelles de colors|Planetes de butxaca");
        }
        return kind == CosmeticKind.Hats ? hatQuality : trailQuality;
    }
    static System.Collections.Generic.Dictionary<string, ChestRarity> Table(string common, string special, string rare, string epic, string legendary)
    {
        var table = new System.Collections.Generic.Dictionary<string, ChestRarity>(StringComparer.OrdinalIgnoreCase);
        void Add(string names, ChestRarity quality) { foreach (var n in names.Split('|')) table[n] = quality; }
        Add(common, ChestRarity.Comu); Add(special, ChestRarity.PocComu); Add(rare, ChestRarity.Rar);
        Add(epic, ChestRarity.Epic); Add(legendary, ChestRarity.Llegendari);
        return table;
    }

    public static ChestRarity Quality(CosmeticKind kind, int index)
    {
        if (index == 0) return ChestRarity.Comu;
        string name = Name(kind, index);
        // v1.7: barrets i esteles tenen la qualitat escrita un a un (consell del 28/11), no segons la posició
        if (kind != CosmeticKind.Skins && Assigned(kind).TryGetValue(name, out var assigned)) return assigned;
        if (kind == CosmeticKind.Skins)
        {
            switch (name)
            {
                case "Bombolla": case "Glaçó": case "Ninja":
                    return ChestRarity.PocComu;
                case "Coure": case "Caramel": case "Llima":
                    return ChestRarity.Rar;
                case "Robot": case "Aurora": case "Cosmos": case "Canica d'or": case "Canica de vidre":
                    return ChestRarity.Epic;
                case "Capvespre": case SemeInxoSkin.Name: case "Llop": case MarbleAuras.Frost: case MarbleAuras.Ember: case MarbleAuras.Eclipse:
                    return ChestRarity.Llegendari;
            }
        }
        if (index < 2) return ChestRarity.Comu;
        if (name.Contains("Arc de Sant Martí", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Univers", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Diamant", StringComparison.OrdinalIgnoreCase)) return ChestRarity.Llegendari;
        float fraction = (float)index / Mathf.Max(2, Count(kind) - 1);
        return fraction >= .91f ? ChestRarity.Llegendari : fraction >= .62f ? ChestRarity.Epic : ChestRarity.Rar;
    }

    // L'ordre de veritat de les qualitats: PocComu («Especial») va entre Comú i Rar, encara que al codi tinga el número 4
    public static int Rank(ChestRarity quality) => quality == ChestRarity.PocComu ? 1 : quality == ChestRarity.Comu ? 0 : (int)quality + 1;

    public static string QualityName(ChestRarity quality) => quality switch
    {
        ChestRarity.Llegendari => "Llegendari",
        ChestRarity.Epic => "Èpic",
        ChestRarity.Rar => "Rar",
        ChestRarity.PocComu => "Especial",
        _ => "Comú"
    };

    public static int Price(CosmeticKind kind, int index) =>
        IsExclusive(kind, index) ? 0 : Quality(kind, index) switch
    {
        ChestRarity.Llegendari => 260,
        ChestRarity.Epic => 120,
        ChestRarity.Rar => 55,
        ChestRarity.PocComu => 25,
        _ => 0
    };

    // Si portes posat un d'estos barrets sense haver-lo comprat (al pilot eren gratis), te'l lleva
    public static void TakeOffUnpaidHats(System.Func<string, bool> wasFree)
    {
        int worn = PlayerPrefs.GetInt(CosmeticsDatabase.KeyHat, 0);
        if (worn <= 0 || !Valid(CosmeticKind.Hats, worn) || !wasFree(Name(CosmeticKind.Hats, worn))) return;
        if (PlayerPrefs.GetInt(OwnershipKey(CosmeticKind.Hats, worn)) != 0) return;
        PlayerPrefs.SetInt(CosmeticsDatabase.KeyHat, 0);
        PlayerPrefs.Save();
    }

    // Regala una peça pel seu nom (els premis que no es compren). Cert només si encara no la tenies.
    public static bool Unlock(CosmeticKind kind, string name)
    {
        if (CosmeticsDatabase.Instance == null) return false;
        for (int index = 0; index < Count(kind); index++)
        {
            if (Name(kind, index) != name) continue;
            if (Owned(kind, index)) return false;
            PlayerPrefs.SetInt(OwnershipKey(kind, index), 1);
            PlayerPrefs.Save();
            AchievementPopup.Show(kind, index);
            return true;
        }
        return false;
    }

    public static bool Buy(CosmeticKind kind, int index)
    {
        if (!Valid(kind, index) || Retired(kind, index) || IsExclusive(kind, index) || Owned(kind, index) || !CoinBank.TrySpend(Price(kind, index))) return false;
        PlayerPrefs.SetInt(OwnershipKey(kind, index), 1);
        PlayerPrefs.Save();
        return true;
    }

    public static bool Use(CosmeticKind kind, int index)
    {
        if (!Owned(kind, index)) return false;
        PlayerPrefs.SetInt(Key(kind), index);
        PlayerPrefs.Save();
        return true;
    }

    public static int RandomOwned(CosmeticKind kind)
    {
        var options = new System.Collections.Generic.List<int>();
        for (int i = 0; i < Count(kind); i++) if (Owned(kind, i)) options.Add(i);
        return options.Count == 0 ? 0 : options[UnityEngine.Random.Range(0, options.Count)];
    }

}

