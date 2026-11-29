using UnityEngine;
using TMPro;

// Comptador de monedes de la pantalla.
// - A la masmorra continua sumant entre pisos (no torna a 0 quan passes de pis).
// - Cada moneda també se suma al total guardat de totes les partides (CoinBank).
public class CoinCounter : MonoBehaviour
{
    public static CoinCounter instance;
    public TextMeshProUGUI coinText;
    public int currentCoins = 0;

    public AudioSource coinAudioSource;
    UnityEngine.UI.Image keyIcon;

    void LateUpdate()
    {
        var dungeon = DungeonGenerator.Instance;
        int localId = NetCoop.Online ? NetSession.Instance.LocalId : 0;
        bool showKey = coinText != null && dungeon != null && dungeon.BossKeyLocked &&
            dungeon.BossKeyOwner == localId;
        if (!showKey)
        {
            if (keyIcon != null) keyIcon.enabled = false;
            return;
        }

        if (keyIcon == null)
            keyIcon = UIKit.Picture(coinText.rectTransform, DungeonGenerator.BossKeySprite, Vector2.zero, new Vector2(24, 24));
        keyIcon.enabled = true;
        var bounds = coinText.textBounds;
        keyIcon.rectTransform.localPosition = new Vector3(bounds.max.x + 17, bounds.center.y);
    }

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        GameAudio.Track(coinAudioSource,SoundCategory.Effects);
        if (RunState.Active)
            currentCoins = RunState.Coins;
        UpdateText();
    }

    // v1.4.1: gastar monedes de la partida (mercader i màquina); no toca el total guardat per a cosmètics (CoinBank)
    public static bool Spend(int amount)
    {
        if (instance == null || instance.currentCoins < amount) return false;
        instance.currentCoins -= amount; RunState.Coins = instance.currentCoins; instance.UpdateText();
        return true;
    }

    // v1.7: el que et paguen per vendre una cosa a la màquina (no suma al total per a cosmètics)
    public static void Refund(int amount)
    {
        if (instance == null || amount <= 0) return;
        instance.currentCoins += amount; RunState.Coins = instance.currentCoins; instance.UpdateText();
    }

    public void AddCoin()
    {
        int value = RunAmulets.CoinValue();
        currentCoins += value;
        RunState.Coins = currentCoins;
        CoinBank.Add(value);
        for (int i = 0; i < value; i++) RunStats.Coin();
        UpdateText();
        if (coinAudioSource != null) coinAudioSource.Play();
    }

    void UpdateText()
    {
        if (coinText != null) coinText.text = currentCoins.ToString();
    }

    // La bossa de PvP la porta l'amfitrió. El comptador només la mostra.
    public void ShowPvpCoins(int value)
    {
        if (coinText == null) return;
        string shown = value.ToString();
        if (coinText.text != shown) coinText.text = shown;
    }
}

// Monedes guardades de totes les partides (per a una futura botiga de skins)
public static class CoinBank
{
    const string Key = "MonedesTotals";
    public static int Total => PlayerPrefs.GetInt(Key, 0);
    public static bool TrySpend(int amount)
    {
        if (amount < 0 || Total < amount) return false;
        PlayerPrefs.SetInt(Key, Total - amount);
        return true;
    }

    public static void Add(int n)
    {
        // Mapa lliure (amb el mode Creatiu): les monedes només compten dins de la partida, no al teu total
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == CreativeMode.Scene) return;
        PlayerPrefs.SetInt(Key, Total + n);
    }
}
