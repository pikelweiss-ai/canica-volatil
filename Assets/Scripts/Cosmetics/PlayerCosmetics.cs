using UnityEngine;

// Aplica la personalització al jugador en jugar: skin, barret i rastre.
// S'afig sol al jugador (veure PlayerHazards.AttachToPlayer), no cal posar-lo a mà.
public class PlayerCosmetics : MonoBehaviour
{
    private SpriteRenderer body;
    private SpriteRenderer hat, aura;
    private Sprite[] auraFrames;
    internal const string TrailSortingLayer = "Shadows";
    bool animated;
    SkinFrames headFrames;                 // skins animades: el barret seguix el cap de cada dibuix
    Vector2 headHatOffset; float headHatScale;
    private TrailRenderer trail;
    private bool rainbow;
    private RemoteAvatar remote;
    private Material trailMaterial;
    private Vector3 previousTrailPosition;
    private float lastTrailMotion;

    // Online: per a un company, les seues tries en lloc de les d'aquest PC (-1 = les d'aquest PC)
    [System.NonSerialized] public int skinOverride = -1, hatOverride = -1, trailOverride = -1;
    int Pick(int over, string key, int count) => over >= 0 && over < count ? over : CosmeticsDatabase.Get(key, count);

    void Start()
    {
        CosmeticsDatabase db = CosmeticsDatabase.Instance;
        body = GetComponent<SpriteRenderer>();
        remote = GetComponent<RemoteAvatar>();
        if (db == null || body == null) return;

        // Skin (si és l'original, el sprite està buit i no es canvia res)
        if (db.skins != null && db.skins.Length > 0)
        {
            var skin = db.skins[Pick(skinOverride, CosmeticsDatabase.KeySkin, db.skins.Length)];
            if (skin.sprite != null) body.sprite = skin.sprite;
            if (skin.animation != null)
            {
                gameObject.AddComponent<SkinAnimator>().Init(body, skin.animation);
                animated = true;
                headFrames = skin.animation;
                // És més alta que la canica: el nom puja perquè no la tape
                var nameTag = GetComponent<PlayerNameTag>();
                if (nameTag != null && nameTag.playerNameText != null)
                    nameTag.playerNameText.transform.localPosition += Vector3.up * (.48f / Mathf.Max(.01f, transform.lossyScale.y));
            }
            auraFrames = skin.auraFrames;
            if (auraFrames != null)
            {
                aura = new GameObject("Aura de la canica").AddComponent<SpriteRenderer>();
                aura.transform.SetParent(transform, false);
                aura.sprite = auraFrames[0];
                aura.sortingLayerID = body.sortingLayerID;
            }
        }

        // Barret
        if (db.hats != null && db.hats.Length > 0)
        {
            var definition = db.hats[Pick(hatOverride, CosmeticsDatabase.KeyHat, db.hats.Length)];
            if (definition.sprite != null) CreateHat(definition);
        }

        // Rastre
        if (db.trails != null && db.trails.Length > 0)
        {
            var selected = db.trails[CosmeticStore.PlayableTrail(Pick(trailOverride, CosmeticsDatabase.KeyTrail, db.trails.Length))];
            if (selected.color.a > 0f)
            {
                if(selected.shape==TrailShape.Ribbon)CreateTrail(selected.color);
                else gameObject.AddComponent<TrailParticleEmitter>().Init(selected.shape,selected.color);
            }
        }
    }

    void CreateHat(CosmeticsDatabase.Hat definition)
    {
        Sprite s=definition.sprite;
        GameObject go = new GameObject("Barret");
        go.transform.SetParent(transform, false);
        hat = go.AddComponent<SpriteRenderer>();
        hat.sprite = s;
        hat.sortingLayerID = body.sortingLayerID;
        hat.sortingOrder = body.sortingOrder + 1;

        float parentScale=Mathf.Max(0.01f,transform.lossyScale.y);
        if (animated)
        {
            HatFit.PlaceOnHead(definition, headFrames.headSize, out headHatScale, out headHatOffset);
            FollowHead(body.sprite, body.flipX);
            GetComponent<SkinAnimator>().Shown = FollowHead;
        }
        else
        {
            HatFit.Place(definition, body.sprite, out float localScale, out Vector2 offset);
            go.transform.localScale=Vector3.one*localScale;
            go.transform.localPosition=offset;
        }
        if (definition.danglers != null)
        {   // v1.7: les trenes van a part perquè es balancegen en moure't
            hat.sprite = definition.bodySprite;
            HatSway.Attach(hat, transform, definition);
        }
        // v1.7.1: el nom puja fins a la punta del barret (l'últim píxel opac) i queda sempre a la mateixa distància d'ella
        // que del cap sense barret. Així cap barret, per alt que siga, tapa el nom.
        float raise = 0.3f / parentScale; // skins animades: com abans
        if (!animated)
        {
            float bodyTop = (HatFit.Top(body.sprite) - .5f) * body.sprite.bounds.size.y;
            float hatTop = go.transform.localPosition.y + (HatFit.Top(s) - .5f) * s.bounds.size.y * go.transform.localScale.y;
            raise = Mathf.Max(0f, hatTop - bodyTop) + .06f / parentScale;
        }
        PlayerNameTag tag = GetComponent<PlayerNameTag>();
        if (tag != null && tag.playerNameText != null)
        {
            var nameTransform = tag.playerNameText.transform;
            if (float.IsNaN(tag.baseY)) tag.baseY = nameTransform.localPosition.y;
            nameTransform.localPosition = new Vector3(nameTransform.localPosition.x, tag.baseY + raise, nameTransform.localPosition.z);
        }
        // Els companys: el seu nom és una còpia (vegeu NetAvatars) i puja pel seu propi barret
        if (remote != null && remote.NameText != null)
        {
            var nameTransform = remote.NameText.transform;
            nameTransform.localPosition = new Vector3(nameTransform.localPosition.x, remote.NameBaseY + raise, nameTransform.localPosition.z);
        }
    }

    // El barret va on té el cap este dibuix, amb la mateixa inclinació, i en espill quan la skin ho està
    void FollowHead(Sprite shown, bool mirrored)
    {
        if (hat == null) return;
        HatFit.Pose(headFrames.Head(shown), headHatOffset, mirrored, out Vector2 position, out float angle);
        hat.transform.localPosition = position;
        hat.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        hat.transform.localScale = new Vector3(mirrored ? -headHatScale : headHatScale, headHatScale, 1f);
    }

    void CreateTrail(Color c)
    {
        rainbow = CosmeticsDatabase.IsRainbow(c);
        trail = gameObject.AddComponent<TrailRenderer>();
        trail.time = 0.25f;
        trail.startWidth = 0.35f;
        trail.endWidth = 0f;
        trail.minVertexDistance = 0.05f;
        Shader sh = Shader.Find("Sprites/Default");
        if (sh != null)
        {
            trailMaterial = new Material(sh);
            trail.sharedMaterial = trailMaterial;
        }
        previousTrailPosition = transform.position;
        lastTrailMotion = Time.time;
        trail.sortingLayerName = TrailSortingLayer;
        trail.sortingOrder = 1;
        SetTrailColor(c);
    }

    void SetTrailColor(Color c)
    {
        Color start = c; start.a = 0.7f;
        Color end = c; end.a = 0f;
        trail.startColor = start;
        trail.endColor = end;
    }

    // v1.7: l'ombra tenia una capa fixa i, segons on estigueres, es pintava damunt de la skin
    SpriteRenderer[] shadows;
    void KeepShadowBehind()
    {
        if (shadows == null)
        {
            var found = new System.Collections.Generic.List<SpriteRenderer>();
            foreach (var renderer in GetComponentsInChildren<SpriteRenderer>(true))
            {
                string n = renderer.name.ToLowerInvariant();
                if (renderer != body && (n.Contains("ombra") || n.Contains("shadow"))) found.Add(renderer);
            }
            shadows = found.ToArray();
        }
        foreach (var shadow in shadows)
        {
            if (shadow == null) continue;
            shadow.sortingLayerID = body.sortingLayerID;
            shadow.sortingOrder = body.sortingOrder - 3;
        }
    }

    public static int BodyOrder(float y) => Mathf.Clamp(Mathf.RoundToInt(-y * 16f) * 8, -30000, 30000);

    void Update()
    {
        if (trail != null && rainbow)
            SetTrailColor(Color.HSVToRGB(Time.time * 0.5f % 1f, 0.8f, 1f));

        // Mentre el jugador parpelleja (invulnerable), el barret també
        if (body != null)
        {
            body.sortingOrder = BodyOrder(transform.position.y);
            KeepShadowBehind();
            if (aura != null)
            {
                aura.sortingOrder = body.sortingOrder - 1;
                aura.enabled = body.enabled && (remote == null || !remote.Down);
                aura.sprite = MarbleAuras.Frame(auraFrames, Time.time);
                aura.color = new Color(1f, 1f, 1f, body.color.a);
            }
            if (hat != null)
            {
                hat.sortingOrder = body.sortingOrder + 1;
                hat.enabled = body.enabled;
            }
        }
    }
    void LateUpdate()
    {
        if (trail == null) return;
        Vector3 position = transform.position;
        bool down = remote != null && remote.Down;
        float motion = (position - previousTrailPosition).sqrMagnitude;
        if (motion > .000001f) lastTrailMotion = Time.time;
        bool settled = Time.time - lastTrailMotion >= trail.time;
        if (down || settled || motion >= 9f) trail.Clear();
        trail.emitting = !down && !settled;
        previousTrailPosition = position;
    }

    void OnDisable()
    {
        if (trail != null) trail.Clear();
        previousTrailPosition = transform.position;
    }

    void OnDestroy()
    {
        if (trailMaterial != null) Destroy(trailMaterial);
    }
}

// Mesura la base opaca; els marges transparents no compten com a barret.
public static class HatFit
{
    // On va un barret respecte a la canica, en les unitats del dibuix de la canica.
    // El fan servir la partida i la vista prèvia de PERSONALITZAR, perquè es veja igual en els dos llocs.
    public static void Place(CosmeticsDatabase.Hat definition, Sprite body, out float scale, out Vector2 offset)
    {
        Sprite s = definition.sprite;
        float bodyWidth = body.bounds.size.x;
        if (definition.fitSize > 0)
        {
            float unit = bodyWidth / definition.fitSize; // mida d'un píxel del barret
            scale = s.rect.width * unit / s.bounds.size.x;
            float middleX = definition.fitX + definition.fitSize * .5f, middleY = definition.fitY + definition.fitSize * .5f;
            offset = (Vector2)body.bounds.center + new Vector2((s.rect.width * .5f - middleX) * unit, -(s.rect.height * .5f - middleY) * unit);
            return;
        }
        scale = bodyWidth * (definition.fullHelmet ? 1.18f : 1.05f) / s.bounds.size.x;
        if (definition.fullHelmet) { offset = new Vector2(0f, body.bounds.center.y); return; }
        float bottom = (Bottom(s) - .5f) * s.bounds.size.y;
        float lift = (s.name.Contains("Aureola") ? .2f : 0f) + RaisedBy(s) * bodyWidth;
        float bodyTop = (Top(body) - .5f) * body.bounds.size.y;
        offset = new Vector2(0f, bodyTop - .025f + lift - bottom * scale);
    }

    // El mateix sobre el cap d'una skin animada: com si el cap fora una canica de diàmetre «size» centrada al 0,0
    public static void PlaceOnHead(CosmeticsDatabase.Hat definition, float size, out float scale, out Vector2 offset)
    {
        Sprite s = definition.sprite;
        if (definition.fitSize > 0)
        {
            float unit = size / definition.fitSize;
            scale = s.rect.width * unit / s.bounds.size.x;
            float middleX = definition.fitX + definition.fitSize * .5f, middleY = definition.fitY + definition.fitSize * .5f;
            offset = new Vector2((s.rect.width * .5f - middleX) * unit, -(s.rect.height * .5f - middleY) * unit);
            return;
        }
        scale = size * (definition.fullHelmet ? 1.18f : 1.05f) / s.bounds.size.x;
        if (definition.fullHelmet) { offset = Vector2.zero; return; }
        float bottom = (Bottom(s) - .5f) * s.bounds.size.y;
        float lift = (s.name.Contains("Aureola") ? .2f * size : 0f) + RaisedBy(s) * size;
        offset = new Vector2(0f, size * .475f + lift - bottom * scale);
    }

    // v1.7.1 (consell): uns barrets s'enganxaven massa a la canica. Es pugen una fracció de l'ample de la canica perquè respiren
    // (el Sultà i el Drac de paper deixen un píxel d'aire; la Medusa, que té tentacles que pengen, vola una mica més).
    public static float RaisedBy(Sprite hat)
    {
        string name = hat != null ? hat.name : "";
        return name.Contains("Sult") ? .11f : name.Contains("Drac de paper") ? .10f : name.Contains("medusa") ? .14f : name.Contains("Kippà") ? -.16f : 0f;
    }

    // head: centre del cap i inclinació d'un dibuix (SkinFrames.Head)
    public static void Pose(Vector3 head, Vector2 offset, bool mirrored, out Vector2 position, out float angle)
    {
        Vector2 centre = head;
        angle = head.z;
        if (mirrored) { centre.x = -centre.x; offset.x = -offset.x; angle = -angle; }
        position = centre + (Vector2)(Quaternion.Euler(0f, 0f, angle) * offset);
    }

    static readonly System.Collections.Generic.Dictionary<Sprite,float> tops=new System.Collections.Generic.Dictionary<Sprite,float>();
    public static float Top(Sprite sprite)
    {
        if (sprite == null || !sprite.texture.isReadable) return 1f;
        if(tops.TryGetValue(sprite,out float top))return top;Rect r=sprite.rect;
        for(int y=(int)r.height-1;y>=0;y--)for(int x=0;x<(int)r.width;x++)
            if(sprite.texture.GetPixel((int)r.x+x,(int)r.y+y).a>0.1f){top=(y+1)/r.height;tops[sprite]=top;return top;}
        return 1;
    }
    static readonly System.Collections.Generic.Dictionary<Sprite,float> cache=new System.Collections.Generic.Dictionary<Sprite,float>();
    public static float Bottom(Sprite sprite)
    {
        if (sprite == null || !sprite.texture.isReadable) return 0f;
        if(cache.TryGetValue(sprite,out float bottom))return bottom;
        Rect rect=sprite.rect;
        for(int y=0;y<(int)rect.height;y++) for(int x=0;x<(int)rect.width;x++)
            if(sprite.texture.GetPixel((int)rect.x+x,(int)rect.y+y).a>0.1f) {bottom=y/rect.height;cache[sprite]=bottom;return bottom;}
        return 0f;
    }
}
