using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// v1.7: la skin Capvespre es guanya jugant de matinada. Cal estar dins d'una partida
// (masmorra, PvP, mapa lliure o un mapa del Creador) entre les 00:00 i les 05:59 del rellotge del PC.
// No es pot comprar. Una vegada guanyada, ja és teua.
public class NightSkinReward : MonoBehaviour
{
    public const string Skin = "Capvespre";
    public const int FromHour = 0, ToHour = 6;
    float nextCheck;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-canicaBot") >= 0) return; // les proves no la regalen
        var go = new GameObject("Premi de matinada");
        DontDestroyOnLoad(go);
        go.AddComponent<NightSkinReward>();
    }

    public static bool IsNight(DateTime time) => time.Hour >= FromHour && time.Hour < ToHour;

    public static bool IsGameScene(string scene) => scene == "Dungeon" || scene == "GameScene";

    // Cert només la vegada que s'acaba de guanyar
    public static bool TryAward(DateTime time, string scene) =>
        IsNight(time) && IsGameScene(scene) && CosmeticStore.Unlock(CosmeticKind.Skins, Skin);

    void Update()
    {
        if (Time.unscaledTime < nextCheck) return; // l'avís d'assoliment el trau CosmeticStore.Unlock
        nextCheck = Time.unscaledTime + 2f;
        string scene = SceneManager.GetActiveScene().name;
        if (!IsGameScene(scene) || FindFirstObjectByType<PlayerHealth>() == null) return;
        TryAward(DateTime.Now, scene);
    }
}
