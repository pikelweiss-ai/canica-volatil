using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

// Menu de partida comu a Dungeon i al camp de proves.
public class GameplayMenu : MonoBehaviour
{
    GameObject globalPauseNotice;
    GameObject canvas,panel;TMP_FontAsset font;float previousScale;bool paused;RectTransform menuButton;
    void Start()
    {
        canvas=new GameObject("Menu de partida",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        var c=canvas.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=90;
        var sc=canvas.GetComponent<CanvasScaler>();sc.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;sc.referenceResolution=new Vector2(1600,900);sc.matchWidthOrHeight=0.5f;
        var any=Object.FindFirstObjectByType<TextMeshProUGUI>();if(any!=null)font=any.font;
        var button=Box("Menu",canvas.transform,MobileInput.Active?new Vector2(85,70):new Vector2(54,48),new Color(0.04f,0.09f,0.14f,0.8f));
        menuButton=button;
        button.anchorMin=button.anchorMax=button.pivot=Vector2.one;button.anchoredPosition=new Vector2(-20,-20);
        button.gameObject.AddComponent<Button>().onClick.AddListener(()=>Pause(!paused));
        for(int i=0;i<3;i++){var bar=Box("Barra",button,new Vector2(30,3),Color.white);bar.anchoredPosition=new Vector2(0,(i-1)*9);bar.GetComponent<Image>().raycastTarget=false;}
        var root=Box("Pausa",canvas.transform,Vector2.zero,new Color(0.02f,0.04f,0.07f,0.97f));panel=root.gameObject;
        root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
        Text("PARTIDA EN PAUSA",panel.transform,new Vector2(0,270),44);
        Button("Continuar",150,()=>Pause(false));
        Button("Ajustos",50,SettingsUI.Open);
        Button("Controls",-50,ControlsUI.Open);
        Button("Eixir al menú principal",-150,()=>{Pause(false);if(RunStats.Counting)RunStats.CommitRecords(NetCoop.Online);if(NetSession.Active)NetSession.Instance.Leave(null);RunState.Reset();SceneManager.LoadScene("MainMenu");});
        var notice = Box("Avís de pausa", canvas.transform, new Vector2(620, 72), new Color(.04f,.09f,.14f,.95f));
        notice.anchorMin = notice.anchorMax = new Vector2(.5f, 1f);
        notice.anchoredPosition = new Vector2(0f, -90f);
        notice.GetComponent<Image>().raycastTarget = false;
        globalPauseNotice = notice.gameObject;
        Text("L’AMFITRIÓ HA PAUSAT LA PARTIDA", notice, Vector2.zero, 27);
        globalPauseNotice.SetActive(false);
        panel.SetActive(false);
    }
    RectTransform Box(string name,Transform parent,Vector2 size,Color color)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);
        var r=(RectTransform)go.transform;r.sizeDelta=size;go.GetComponent<Image>().color=color;return r;
    }
    void Text(string label,Transform parent,Vector2 pos,float size)
    {
        var go=new GameObject("Text",typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(parent,false);
        var t=go.GetComponent<TextMeshProUGUI>();if(font!=null)t.font=font;t.text=label;t.fontSize=size;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;t.rectTransform.sizeDelta=new Vector2(1200,80);t.rectTransform.anchoredPosition=pos;
    }
    void Button(string label,float y,UnityEngine.Events.UnityAction action)
    {
        var r=Box(label,panel.transform,new Vector2(850,72),new Color(0.12f,0.28f,0.36f));r.anchoredPosition=new Vector2(0,y);r.gameObject.AddComponent<Button>().onClick.AddListener(action);Text(label,r,Vector2.zero,28);
    }
    public void PauseGame(){if(!GameControls.Editing)Pause(true);}
    void OnApplicationFocus(bool focused) { if (!focused && !paused && !NetCoop.Online) Pause(true); }
    bool scaleHeld;
    void Pause(bool value)
    {
        if (panel == null || paused == value) return;
        paused = value;
        GameControls.PauseMenuOpen = value;
        panel.SetActive(value);
        if (NetCoop.Online) NetCoop.VotePause(value);
        ApplyPauseScale();
        if (value) MobileInput.Clear();
    }

    void ApplyPauseScale()
    {
        bool stop = NetCoop.Online ? NetCoop.GroupPaused : paused;
        if (stop == scaleHeld) return;
        if (stop) { previousScale = Time.timeScale; Time.timeScale = 0; }
        else Time.timeScale = previousScale;
        scaleHeld = stop;
    }
    void Update()
    {
        if (MobileInput.Active && menuButton != null)
        {
            float scale = canvas.GetComponent<Canvas>().scaleFactor;
            menuButton.anchoredPosition = new Vector2(-20 - (Screen.width - Screen.safeArea.xMax) / scale,
                -20 - (Screen.height - Screen.safeArea.yMax) / scale);
        }
        if (NetCoop.Online) ApplyPauseScale();
        if (globalPauseNotice != null)
            globalPauseNotice.SetActive(NetCoop.GroupPaused && !paused);
        if (GameControls.Editing) return;
        bool pauseKey = !TypingGuard.CapturedInput &&
            (Input.GetKeyDown(GameControls.Key(8)) || Input.GetKeyDown(GameControls.Key(8, 1)));
        if (pauseKey || GameControls.Down(8)) Pause(!paused);
    }
    // v1.7.1: el jugador es desactiva en morir i es torna a activar en reviure o reconnectar. OnDisable amagava el menú i ningú el tornava a
    // mostrar: l'Escape «obria» el menú (bloquejava el moviment) però no es veia. Ara es torna a mostrar en reactivar-se.
    void OnEnable()
    {
        if (canvas != null) canvas.SetActive(true);
        if (panel != null) panel.SetActive(false);
    }
    void OnDisable()
    {
        if (canvas != null) canvas.SetActive(false);
        if (paused && NetCoop.Online) NetCoop.VotePause(false);
        if (scaleHeld) Time.timeScale = previousScale;
        scaleHeld = paused = false;
        GameControls.PauseMenuOpen = false;
    }
    void OnDestroy(){if(canvas!=null)Destroy(canvas);}
}
