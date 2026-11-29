using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

// v1.7 (pilot): menú principal nou. Columna esquerra amb targetes (títol i explicació), accés directe
// al multijugador, botons de píxel propis i barra inferior amb novetats, idioma i eixir.
public class AlphaMainMenu : MonoBehaviour
{
    const string Art = "Pixel/Menu140/";
    const float Column = 310f; // centre de la columna de botons des de l'esquerra
    RectTransform safeContent;
    Rect lastSafeArea;
    Vector2Int lastScreenSize;
    GameObject languagePanel;
    VideoPlayer backgroundVideo;
    RawImage videoImage;
    int order;

    public static readonly Color Gold = new Color(.98f, .74f, .24f);
    static readonly Color Teal = new Color(.12f, .43f, .55f);
    static readonly Color Slate = new Color(.13f, .23f, .31f);
    static readonly Color Coral = new Color(.62f, .21f, .22f);

    public static void Create(MainMenuController controller)
    {
        var oldPlay = GameObject.Find("Jugar");
        var oldCanvas = oldPlay != null ? oldPlay.GetComponentInParent<Canvas>() : null;
        if (oldCanvas != null)
        {
            oldCanvas.enabled = false;
            var raycaster = oldCanvas.GetComponent<GraphicRaycaster>();
            if (raycaster != null) raycaster.enabled = false;
            foreach (var selectable in oldCanvas.GetComponentsInChildren<Selectable>(true))
                selectable.interactable = false;
        }

        var menu = UIKit.Canvas("Menu Alpha", 5);
        menu.AddComponent<AlphaMainMenu>().Build(controller);
    }

    void Build(MainMenuController controller)
    {
        var backdrop = UIKit.Box(transform, Vector2.zero, Vector2.zero, UIKit.Ink, "Fons del menú");
        UIKit.Stretch(backdrop);
        backdrop.GetComponent<Image>().raycastTarget = false;
        var marble = CosmeticsDatabase.Instance?.playerSprite ?? AlphaVisualStyle.Current?.player;
        var art = Resources.Load<Sprite>(Art + "Fons");
        if (art != null)
        {
            var background = UIKit.Picture(backdrop, art, Vector2.zero, Vector2.zero);
            var fitter = background.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectRatio = art.rect.width / art.rect.height;
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            // Coordenades sobre la imatge, perquè la canica conserve el lloc quan el fons es retalla.
            PlaceMarble(background.rectTransform, marble, "Canica del fons", new Vector2(.665f, .398f), .066f, art);
        }

        Shade(backdrop);
        PrepareVideoBackground(backdrop);
        safeContent = UIKit.Empty(transform, "Àrea segura del menú");
        UpdateSafeArea();
        var logo = Resources.Load<Sprite>(Art + "Logo");
        if (logo != null)
        {
            var image = UIKit.Picture(safeContent, logo, Vector2.zero, new Vector2(380, 285));
            PlaceFromLeft(image.rectTransform, Column, 148);
            PlaceMarble(image.rectTransform, marble, "Canica del logo", new Vector2(.773f, .568f), .116f, logo);
        }
        else
        {
            var title = UIKit.Text(safeContent, "CANICA VOLÀTIL", Vector2.zero, new Vector2(470, 200), 62, color: UIKit.Gold);
            PlaceFromLeft(title.rectTransform, Column, 150);
        }

        Card("JUGAR", "Masmorra, mapes i creador", Column, 345, 500, 104, Gold, true, controller.PlayGame, 46);
        Card("MULTIJUGADOR", "Cooperatiu i PvP en línia o en xarxa local", Column, 459, 500, 92, Teal, false, RoomBrowserUI.Open, 34);
        Card("PERSONALITZAR", "Skins, barrets i esteles", Column - 127, 560, 246, 84, Slate, false, controller.OpenCustomize, 23);
        Card("ALMANAC", "Armes, enemics i blocs", Column + 127, 560, 246, 84, Slate, false, AlmanacUI.Open, 23);
        Card("AJUSTOS", "So i pantalla", Column - 127, 654, 246, 84, Slate, false, SettingsUI.Open, 23);
        Card("CONTROLS", "Tecles i ratolí", Column + 127, 654, 246, 84, Slate, false, ControlsUI.Open, 23);

        var news = Card("NOVETATS", null, Column - 170, 760, 160, 62, Slate, false, Changelog.Open, 20);
        Card("IDIOMA", null, Column, 760, 160, 62, Slate, false, ToggleLanguages, 20);
        Card("EIXIR", null, Column + 170, 760, 160, 62, Coral, false, Quit, 20);
        if (Changelog.HasNew)
        {
            var badge = UIKit.Box(news.rect, new Vector2(66, 28), new Vector2(54, 24), Coral, "Avis nou");
            badge.GetComponent<Image>().raycastTarget = false;
            UIKit.Text(badge, "NOU", Vector2.zero, new Vector2(54, 24), 15, color: Color.white);
            news.button.onClick.AddListener(() => badge.gameObject.SetActive(false));
        }

        var version = UIKit.Text(safeContent, GameVersion.Label, Vector2.zero, new Vector2(420, 35), 22, TextAlignmentOptions.MidlineRight);
        version.rectTransform.anchorMin = version.rectTransform.anchorMax = new Vector2(1, 0);
        version.rectTransform.pivot = new Vector2(1, 0);
        version.rectTransform.anchoredPosition = new Vector2(-28, 16);
    }

    void PrepareVideoBackground(RectTransform parent)
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            return;

        var frame = UIKit.Empty(parent, "Vídeo del menú");
        videoImage = frame.gameObject.AddComponent<RawImage>();
        videoImage.raycastTarget = false;
        videoImage.enabled = false;

        var fitter = frame.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectRatio = 16f / 9f;
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

        backgroundVideo = frame.gameObject.AddComponent<VideoPlayer>();
        backgroundVideo.playOnAwake = false;
        backgroundVideo.source = VideoSource.Url;
        backgroundVideo.url = Application.streamingAssetsPath + "/Menu/Fons-Menu.mp4";
        backgroundVideo.renderMode = VideoRenderMode.APIOnly;
        backgroundVideo.audioOutputMode = VideoAudioOutputMode.None;
        backgroundVideo.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        backgroundVideo.isLooping = true;
        backgroundVideo.sendFrameReadyEvents = true;
        backgroundVideo.prepareCompleted += PlayVideoBackground;
        backgroundVideo.frameReady += ShowVideoBackground;
        backgroundVideo.errorReceived += RestoreStaticBackground;
        backgroundVideo.Prepare();
    }

    void PlayVideoBackground(VideoPlayer player) => player.Play();

    void ShowVideoBackground(VideoPlayer player, long frame)
    {
        if (player.texture == null) return;
        videoImage.texture = player.texture;
        videoImage.enabled = true;
        player.sendFrameReadyEvents = false;
        Debug.Log("Menu Alpha: fons de vídeo en reproducció.");
    }

    void RestoreStaticBackground(VideoPlayer player, string error)
    {
        videoImage.enabled = false;
        Debug.LogWarning("Menu Alpha: s'usa el fons estàtic. " + error);
    }

    void OnDestroy()
    {
        if (backgroundVideo == null) return;
        backgroundVideo.prepareCompleted -= PlayVideoBackground;
        backgroundVideo.frameReady -= ShowVideoBackground;
        backgroundVideo.errorReceived -= RestoreStaticBackground;
        backgroundVideo.Stop();
    }

    // Ombra suau darrere de la columna perquè els botons es lligen sobre qualsevol fons
    void Shade(RectTransform parent)
    {
        var tex = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int x = 0; x < 64; x++)
            tex.SetPixel(x, 0, new Color(.01f, .03f, .06f, .88f * Mathf.Clamp01(1.45f - x / 44f)));
        tex.Apply();
        var image = UIKit.Box(parent, Vector2.zero, Vector2.zero, Color.white, "Ombra de la columna").GetComponent<Image>();
        image.sprite = Sprite.Create(tex, new Rect(0, 0, 64, 1), Vector2.one * .5f);
        image.raycastTarget = false;
        var rect = image.rectTransform;
        rect.anchorMin = Vector2.zero; rect.anchorMax = new Vector2(.58f, 1f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    static void PlaceMarble(RectTransform parent, Sprite marble, string name, Vector2 position, float width, Sprite artwork)
    {
        if (marble == null) return;
        var image = UIKit.Picture(parent, marble, Vector2.zero, Vector2.zero);
        image.name = name;
        float height = width * artwork.rect.width / artwork.rect.height;
        var half = new Vector2(width, height) * .5f;
        var rect = image.rectTransform;
        rect.anchorMin = position - half;
        rect.anchorMax = position + half;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    UIKit.UIButton Card(string label, string hint, float x, float y, float width, float height, Color color, bool primary, UnityAction action, float size)
    {
        var button = UIKit.Button(safeContent, label, Vector2.zero, new Vector2(width, height), action, UIKit.Style.Normal, size, false);
        PlaceFromLeft(button.rect, x, y);
        var normal = Panel(color, 0);
        button.image.sprite = normal;
        button.image.type = Image.Type.Sliced;
        button.image.pixelsPerUnitMultiplier = .25f; // cada píxel del dibuix en són 4 a la pantalla
        button.image.color = Color.white;
        button.button.transition = Selectable.Transition.SpriteSwap;
        var hover = Panel(color, 1);
        button.button.spriteState = new SpriteState { highlightedSprite = hover, selectedSprite = hover, pressedSprite = Panel(color, 2) };

        button.label.name = GameTypography.MainMenuButtonText;
        button.label.characterSpacing = 3f;
        button.label.color = primary ? new Color(.16f, .07f, .02f) : Color.white;
        var labelRect = button.label.rectTransform;
        labelRect.sizeDelta = new Vector2(width - 34, height * (hint == null ? .8f : .55f));
        labelRect.anchoredPosition = new Vector2(0, hint == null ? 2f : height * .12f);
        button.label.enableAutoSizing = true;
        button.label.fontSizeMax = size;
        button.label.fontSizeMin = size * .55f;
        GameTypography.Apply(button.label);
        if (hint != null)
        {
            var sub = UIKit.Text(button.rect, hint, new Vector2(0, -height * .24f), new Vector2(width - 28, 24), primary ? 18 : 14,
                color: primary ? new Color(.3f, .15f, .04f) : new Color(.74f, .86f, .92f));
            sub.enableAutoSizing = true; sub.fontSizeMax = primary ? 18 : 14; sub.fontSizeMin = 9;
            sub.textWrappingMode = TextWrappingModes.NoWrap;
        }
        button.button.gameObject.AddComponent<MenuCardMotion>().Begin(order++);
        return button;
    }

    // Botó de píxel de 16x16 que s'estira sense deformar les vores. estat: 0 normal, 1 damunt, 2 premut
    static readonly Dictionary<(Color, int), Sprite> panels = new Dictionary<(Color, int), Sprite>();
    static Sprite Panel(Color color, int state)
    {
        if (panels.TryGetValue((color, state), out var cached) && cached != null) return cached;
        const int n = 16;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var body = state == 1 ? Color.Lerp(color, Color.white, .16f) : state == 2 ? Color.Lerp(color, Color.black, .18f) : color;
        var edge = new Color(.03f, .04f, .07f, 1f);
        var rim = state == 1 ? new Color(1f, .96f, .78f) : Color.Lerp(body, Color.white, .35f);
        var shade = Color.Lerp(body, Color.black, .42f);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int dx = Mathf.Min(x, n - 1 - x), dy = Mathf.Min(y, n - 1 - y);
                Color pixel;
                if (dx + dy < 2) pixel = Color.clear;                          // cantons retallats
                else if (dx == 0 || dy == 0 || dx + dy == 2) pixel = edge;      // contorn
                else if (state != 2 && y <= 2) pixel = shade;                   // base amb relleu
                else if (state == 2 && y >= n - 3) pixel = shade;               // premut: s'enfonsa
                else if (y == n - 2 || x == 1) pixel = rim;                     // llum de dalt i de l'esquerra
                else pixel = body;
                tex.SetPixel(x, y, pixel);
            }
        tex.Apply();
        var sprite = Sprite.Create(tex, new Rect(0, 0, n, n), Vector2.one * .5f, 100f, 0, SpriteMeshType.FullRect, new Vector4(5, 5, 5, 5));
        panels[(color, state)] = sprite;
        return sprite;
    }

    void ToggleLanguages()
    {
        if (languagePanel != null) { Destroy(languagePanel); return; }
        var box = UIKit.Box(safeContent, Vector2.zero, new Vector2(250, 270), new Color(.02f, .05f, .09f, .97f), "Idiomes");
        PlaceFromLeft(box, Column + 400, 650);
        languagePanel = box.gameObject;
        for (int i = 0; i < Loc.Names.Length; i++)
        {
            var language = (Loc.Language)i;
            // Cada nom s'escriu en el seu idioma (l'hebreu, ja girat per a vore's bé)
            var button = UIKit.Button(box, Loc.Visual(Loc.Names[i]), new Vector2(0, 96 - i * 64), new Vector2(214, 52),
                () => PickLanguage(language), Loc.Current == language ? UIKit.Style.Primary : UIKit.Style.Normal, 21, false);
            if (language == Loc.Language.Hebrew) GameTypography.Apply(button.label);
        }
    }

    void PickLanguage(Loc.Language language)
    {
        if (Loc.Current == language) { ToggleLanguages(); return; }
        Loc.Current = language;
        SceneManager.LoadScene("MainMenu"); // es torna a dibuixar tot en l'idioma nou
    }

    static void Quit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    static void PlaceFromLeft(RectTransform rect, float x, float y)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
    }

    void LateUpdate() => UpdateSafeArea();

    void UpdateSafeArea()
    {
        var size = new Vector2Int(Screen.width, Screen.height);
        var safeArea = Screen.safeArea;
        if (size == lastScreenSize && safeArea == lastSafeArea) return;
        lastScreenSize = size;
        lastSafeArea = safeArea;
        safeContent.anchorMin = new Vector2(safeArea.xMin / size.x, safeArea.yMin / size.y);
        safeContent.anchorMax = new Vector2(safeArea.xMax / size.x, safeArea.yMax / size.y);
    }
}

// Animació de les targetes: entren des de l'esquerra una darrere de l'altra i creixen un poc amb el ratolí damunt.
public class MenuCardMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    const float Slide = 70f, Duration = .28f, Stagger = .045f;
    RectTransform rect;
    Vector2 home;
    float start;
    bool arrived, hover;

    public void Begin(int index)
    {
        rect = (RectTransform)transform;
        home = rect.anchoredPosition;
        start = Time.unscaledTime + index * Stagger;
    }

    void Update()
    {
        if (rect == null) return;
        if (!arrived)
        {
            float k = Mathf.Clamp01((Time.unscaledTime - start) / Duration);
            float ease = 1f - (1f - k) * (1f - k) * (1f - k);
            rect.anchoredPosition = home + new Vector2(-Slide * (1f - ease), 0);
            if (k >= 1f) arrived = true;
        }
        float scale = Mathf.MoveTowards(rect.localScale.x, hover ? 1.035f : 1f, Time.unscaledDeltaTime * .6f);
        rect.localScale = new Vector3(scale, scale, 1f);
    }

    public void OnPointerEnter(PointerEventData e) => hover = true;
    public void OnPointerExit(PointerEventData e) => hover = false;
    public void OnSelect(BaseEventData e) => hover = true;
    public void OnDeselect(BaseEventData e) => hover = false;
}
