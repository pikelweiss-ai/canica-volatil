using System;
using System.Runtime.InteropServices;
using UnityEngine;

// v1.7: la finestra diu «Canica Volàtil Alpha 1.7» (GameVersion.WindowTitle).
// El nom intern del projecte continua sent «Canica Alpha»: canviar-lo mouria la carpeta on es guarden
// els mapes, les monedes i els cosmètics. Per això només es canvia el text de la finestra (a Windows).
public class WindowTitle : MonoBehaviour
{
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string title);
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool SetWindowText(IntPtr window, string text);
    [DllImport("kernel32.dll")]
    static extern uint GetCurrentProcessId();

    float next;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (Application.isBatchMode) return;
        var go = new GameObject("Títol de la finestra", typeof(WindowTitle));
        DontDestroyOnLoad(go);
    }

    // Es repassa de tant en tant: passar a pantalla completa o a finestra pot tornar el títol d'abans
    void Update()
    {
        if (Time.unscaledTime < next) return;
        next = Time.unscaledTime + 2f;
        uint mine = GetCurrentProcessId();
        for (IntPtr window = FindWindowEx(IntPtr.Zero, IntPtr.Zero, "UnityWndClass", null); window != IntPtr.Zero;
             window = FindWindowEx(IntPtr.Zero, window, "UnityWndClass", null))
        {
            GetWindowThreadProcessId(window, out uint owner);
            if (owner == mine) SetWindowText(window, GameVersion.WindowTitle);
        }
    }
#endif
}
