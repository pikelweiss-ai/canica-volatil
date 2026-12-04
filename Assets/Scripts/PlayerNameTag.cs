using UnityEngine;
using TMPro;

public class PlayerNameTag : MonoBehaviour
{
    public TextMeshPro playerNameText;
    // v1.7.1: l'alçada del nom sense barret (el barret el fa pujar fins a deixar-lo sempre a la mateixa distància de la seua punta)
    [System.NonSerialized] public float baseY = float.NaN;

    void Start()
    {
        string playerName = PlayerPrefs.GetString("PlayerName", "Usuario");
        playerNameText.text = playerName;
    }
}