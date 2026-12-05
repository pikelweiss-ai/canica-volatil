using UnityEngine;

// Opcions de joc (Ajustos > OPCIONS). Es guarden en PlayerPrefs i funcionen sense xarxa.
public static class GameOptions
{
    static bool GetBool(string key, bool fallback) { try { return PlayerPrefs.GetInt(key, fallback ? 1 : 0) != 0; } catch { return fallback; } }
    static void SetBool(string key, bool value) { try { PlayerPrefs.SetInt(key, value ? 1 : 0); PlayerPrefs.Save(); } catch { } }

    // Clic dret = cura intel·ligent (v1.3). Activada per defecte.
    public static bool SmartHeal { get => HealInventory.SmartHeal; set => HealInventory.SmartHeal = value; }
    // Números de dany que surten dels enemics
    public static bool DamageNumbers { get => GetBool("Opt_DamageNumbers", true); set => SetBool("Opt_DamageNumbers", value); }
    // L'aim del Disc de cometa ensenya els rebots
    public static bool BounceAim { get => GetBool("Opt_BounceAim", true); set => SetBool("Opt_BounceAim", value); }
    // Tremolor de càmera, de 0 (cap) a 1 (normal)
    public static float Shake
    {
        get { try { return Mathf.Clamp01(PlayerPrefs.GetFloat("Opt_Shake", 1f)); } catch { return 1f; } }
        set { try { PlayerPrefs.SetFloat("Opt_Shake", Mathf.Clamp01(value)); PlayerPrefs.Save(); } catch { } }
    }
    // v1.7.1: força del parpelleig roig i el sacseig de la barra de vida en rebre mal. De 0 (res) a 1 (com era abans); per defecte, la meitat.
    public const float DefaultHitFlash = .5f;
    public static float HitFlash
    {
        get { try { return Mathf.Clamp01(PlayerPrefs.GetFloat("Opt_HitFlash", DefaultHitFlash)); } catch { return DefaultHitFlash; } }
        set { try { PlayerPrefs.SetFloat("Opt_HitFlash", Mathf.Clamp01(value)); PlayerPrefs.Save(); } catch { } }
    }
    // v1.4.1: com de suau segueix la càmera al jugador, de 0 (enganxada) a 1 (suau, com abans)
    public static float CameraSmooth
    {
        get { try { return Mathf.Clamp01(PlayerPrefs.GetFloat("Opt_CameraSmooth", 1f)); } catch { return 1f; } }
        set { try { PlayerPrefs.SetFloat("Opt_CameraSmooth", Mathf.Clamp01(value)); PlayerPrefs.Save(); } catch { } }
    }
}
