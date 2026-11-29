using UnityEngine;

// v1.7: el nexe. Pedestal de pedra amb vora daurada, un cristall de tres puntes que sura, fragments que
// li giren al voltant i esquerdes que apareixen quan li queda poca vida. Els dibuixos: NexusArt.g.cs.
public static partial class NexusArt
{
    static Sprite Paint(string[] rows, int team)
    {
        var tex = new Texture2D(rows[0].Length, rows.Length, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++) tex.SetPixel(x, rows.Length - 1 - y, Ink(rows[y][x], team));
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * .5f, 22f);
    }

    static Color Ink(char c, int team)
    {
        bool red = team == 1;
        switch (c)
        {
            case '1': return Hex(red ? 0xffe0da : 0xd6f3ff);
            case '2': return Hex(red ? 0xff9184 : 0x7fd2ff);
            case '3': return Hex(red ? 0xe0443f : 0x3b8fe8);
            case '4': return Hex(red ? 0x9c2230 : 0x2456b4);
            case '#': return Hex(0x12101c);
            case 'w': return Color.white;
            case 'g': return Hex(0xd9a63a);
            case 'G': return Hex(0x8c6420);
            case 'y': return Hex(0xffe08a);
            case 's': return Hex(0xa9adbb);
            case 't': return Hex(0x6a6f80);
            case 'S': return Hex(0x4a4e5e);
            case 'u': return Hex(0xc9ced9);
            default: return Color.clear;
        }
    }

    static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

    public static NexusView Build(Transform parent, Vector2 position, int team)
    {
        var root = new GameObject("Nexe " + team);
        root.transform.SetParent(parent, false);
        root.transform.position = position;
        var view = root.AddComponent<NexusView>();
        var glow = Layer(root.transform, "Resplendor", Fx.Disc, new Vector3(0, .55f, 0), 3);
        glow.transform.localScale = Vector3.one * 2f;
        var tint = PvpMatch.TeamColors[team]; tint.a = .22f; glow.color = tint;
        var pedestal = Layer(root.transform, "Pedestal", Paint(Pedestal, team), new Vector3(0, -.28f, 0), 4);
        var floating = new GameObject("Surant").transform;
        floating.SetParent(root.transform, false);
        var crystal = Layer(floating, "Cristall", Paint(Crystal, team), new Vector3(0, .72f, 0), 6);
        var light = Layer(floating, "Esquerdes lleus", Paint(CracksLight, team), new Vector3(0, .72f, 0), 7);
        var heavy = Layer(floating, "Esquerdes fondes", Paint(CracksHeavy, team), new Vector3(0, .72f, 0), 8);
        var chips = new SpriteRenderer[4];
        var chipSprite = Paint(Chip, team);
        for (int i = 0; i < chips.Length; i++) chips[i] = Layer(root.transform, "Fragment", chipSprite, Vector3.zero, 9);
        view.Init(floating, crystal, light, heavy, glow, pedestal, chips);
        return view;
    }

    static SpriteRenderer Layer(Transform parent, string name, Sprite sprite, Vector3 offset, int order)
    {
        var renderer = Fx.MakeSprite(name, parent.position + offset, sprite, Color.white, "Player", order);
        renderer.transform.SetParent(parent, true);
        renderer.transform.localPosition = offset;
        return renderer;
    }
}

public class NexusView : MonoBehaviour
{
    Transform floating;
    SpriteRenderer crystal, cracksLight, cracksHeavy, glow, pedestal;
    SpriteRenderer[] chips;
    float health = 1f, hitUntil, glowAlpha;

    public void Init(Transform floatingRoot, SpriteRenderer c, SpriteRenderer light, SpriteRenderer heavy, SpriteRenderer g, SpriteRenderer p, SpriteRenderer[] orbit)
    {
        floating = floatingRoot; crystal = c; cracksLight = light; cracksHeavy = heavy; glow = g; pedestal = p; chips = orbit;
        glowAlpha = g.color.a;
        cracksLight.enabled = cracksHeavy.enabled = false;
    }

    public void SetHealth(float fraction)
    {
        if (fraction < health - .0001f) hitUntil = Time.time + .12f;
        health = fraction;
    }

    void Update()
    {
        bool alive = health > 0f;
        floating.localPosition = new Vector3(0f, alive ? Mathf.Sin(Time.time * 2f) * .09f : -.45f, 0f);
        cracksLight.enabled = health < .66f;
        cracksHeavy.enabled = health < .33f;
        var color = !alive ? new Color(.35f, .35f, .38f) : Time.time < hitUntil ? new Color(1f, .75f, .75f) : Color.white;
        crystal.color = color;
        var pulse = glow.color; pulse.a = alive ? glowAlpha * (1f + .45f * Mathf.Sin(Time.time * 3f)) : 0f; glow.color = pulse;
        for (int i = 0; i < chips.Length; i++)
        {
            chips[i].enabled = alive && i < Mathf.CeilToInt(health * chips.Length);
            float a = Time.time * .9f + i * Mathf.PI * 2f / chips.Length;
            chips[i].transform.localPosition = new Vector3(Mathf.Cos(a) * 1.05f, .62f + Mathf.Sin(a) * .3f + Mathf.Sin(Time.time * 3f + i) * .06f, 0f);
            chips[i].sortingOrder = Mathf.Sin(a) > 0f ? 5 : 9; // passen per darrere i per davant
        }
    }
}
