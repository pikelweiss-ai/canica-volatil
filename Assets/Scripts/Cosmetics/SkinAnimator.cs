using UnityEngine;

// Dibuixos d'una skin animada
public class SkinFrames
{
    public Sprite idle, blink, crouch;
    public Sprite[] walk, spin, like;

    // On té el cap en cada dibuix, per a posar-li barrets: centre (unitats del dibuix) i inclinació (graus, antihorari)
    public float headSize; // fa el paper de la mida de la canica
    public readonly System.Collections.Generic.Dictionary<Sprite, Vector3> heads = new System.Collections.Generic.Dictionary<Sprite, Vector3>();
    public Vector3 Head(Sprite shown) => shown != null && heads.TryGetValue(shown, out var head) ? head :
        heads.TryGetValue(idle, out var still) ? still : Vector3.zero;
}

// Decidix quin dibuix toca segons si la skin camina, acaba de parar o està quieta. No toca res de l'escena:
// el fan servir la partida (SkinAnimator) i la vista prèvia de PERSONALITZAR.
//  · Caminant: passos, en espill quan va cap a l'esquerra (els dibuixos miren a la dreta).
//  · En parar: la volantina i el like entre confeti.
//  · Quieta: parpelleja i de tant en tant fa un botet.
public class SkinMotion
{
    public enum State { Idle, Walk, Spin, Like }

    const float Fps = 12f;
    const float StopDelay = .12f;     // sense moure's este temps = parada (en xarxa la posició arriba a salts)
    const float MinWalk = .35f;       // les passetes molt curtes no fan volantina
    static readonly int[] LikeTicks = { 1, 1, 1, 2, 2, 5 }; // quant dura cada dibuix del like, en fotogrames

    public State Current { get; private set; } = State.Idle;
    public bool Mirrored { get; private set; }

    float sinceMove = 99f, walkTime, stateTime;

    // delta: quant s'ha mogut des de l'última vegada
    public Sprite Step(SkinFrames frames, float dt, Vector2 delta)
    {
        float distance = delta.magnitude;
        bool movedNow = distance > .004f && distance < 2f; // un salt de més de 2 caselles és un teletransport
        if (movedNow)
        {
            sinceMove = 0f;
            if (Mathf.Abs(delta.x) > distance * .3f) Mirrored = delta.x < 0f;
        }
        else sinceMove += dt;

        if (sinceMove < StopDelay)
        {
            if (Current != State.Walk) { Current = State.Walk; walkTime = 0f; }
            walkTime += dt;
        }
        else if (Current == State.Walk)
        {
            Current = walkTime >= MinWalk ? State.Spin : State.Idle;
            stateTime = 0f;
        }
        else stateTime += dt;

        if (Current == State.Walk) return frames.walk[(int)(walkTime * Fps) % frames.walk.Length];
        if (Current == State.Spin)
        {
            int index = (int)(stateTime * Fps);
            if (index < frames.spin.Length) return frames.spin[index];
            Current = State.Like;
            stateTime -= frames.spin.Length / Fps;
        }
        if (Current == State.Like)
        {
            float tick = stateTime * Fps;
            for (int i = 0; i < frames.like.Length; i++)
            {
                tick -= i < LikeTicks.Length ? LikeTicks[i] : 2;
                if (tick < 0f) return frames.like[i];
            }
            Current = State.Idle;
            stateTime = 0f;
        }
        if (stateTime % 3.2f > 3.02f) return frames.blink;
        if (stateTime % 8f > 7.83f) return frames.crouch;
        return frames.idle;
    }

    public void Reset()
    {
        Current = State.Idle; Mirrored = false; sinceMove = 99f; walkTime = stateTime = 0f;
    }
}

// Posa el dibuix que toca al jugador (el local, els companys i els bots: es mira com es mou)
public class SkinAnimator : MonoBehaviour
{
    SpriteRenderer body;
    SkinFrames frames;
    RemoteAvatar remote;
    Vector3 previous;
    public readonly SkinMotion Motion = new SkinMotion();
    public System.Action<Sprite, bool> Shown; // dibuix i espill que acaben de posar-se (el barret els seguix)

    public void Init(SpriteRenderer target, SkinFrames animation)
    {
        body = target; frames = animation; remote = GetComponent<RemoteAvatar>(); previous = transform.position;
    }

    void OnEnable() => previous = transform.position;

    void LateUpdate()
    {
        if (body == null || Time.deltaTime <= 0f) return; // en pausa es queda com està
        if (remote != null && remote.Down) { Motion.Reset(); body.sprite = frames.idle; body.flipX = false; previous = transform.position; Shown?.Invoke(body.sprite, false); return; }
        Vector3 position = transform.position;
        body.sprite = Motion.Step(frames, Time.deltaTime, position - previous);
        body.flipX = Motion.Mirrored;
        previous = position;
        Shown?.Invoke(body.sprite, body.flipX);
    }
}

// La mostra animada de PERSONALITZAR: quieta, camina, para (volantina i like) i el mateix cap a l'altre costat
public class SkinPreview : MonoBehaviour
{
    UnityEngine.UI.Image image;
    SkinFrames frames;
    float clock;
    readonly SkinMotion motion = new SkinMotion();
    public System.Action<Sprite> Shown; // per a moure el barret de la mostra

    public void Show(UnityEngine.UI.Image target, SkinFrames animation)
    {
        if (frames == animation) return;
        image = target; frames = animation; clock = 0f; motion.Reset();
        if (image != null) image.rectTransform.localScale = Vector3.one;
    }

    void Update()
    {
        if (frames == null || image == null) return;
        float dt = Time.unscaledDeltaTime;
        clock = (clock + dt) % 10f;
        float direction = clock > 1.5f && clock < 3.3f ? 1f : clock > 6f && clock < 7.8f ? -1f : 0f;
        image.sprite = motion.Step(frames, dt, new Vector2(direction * Mathf.Max(.005f, 4f * dt), 0f) * Mathf.Abs(direction));
        image.rectTransform.localScale = new Vector3(motion.Mirrored ? -1f : 1f, 1f, 1f);
        Shown?.Invoke(image.sprite);
    }
}
