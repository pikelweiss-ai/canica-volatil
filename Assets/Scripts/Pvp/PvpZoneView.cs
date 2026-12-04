using System.Collections.Generic;
using UnityEngine;

// v1.7: la zona verinosa del battle royale. Fora del cercle hi ha un núvol de gas verd amb dos capes que es
// mouen a diferent velocitat, una vora que brilla i bombolles. Si estàs dins del verí, una fletxa que
// parpelleja al voltant teu assenyala cap a la zona segura.
public class PvpZoneView : MonoBehaviour
{
    const int Segments = 128;
    class Ring
    {
        public Mesh mesh;
        public Vector3[] points;
        public Vector2[] uv;
        public float[] radius;   // distància de cada anell respecte de la vora de la zona (o fix si és positiu gran)
        public Vector2 scroll;
        public float tile;
    }
    class Bubble { public SpriteRenderer view; public float born, life; public Vector2 from; public float size; }

    readonly List<Ring> clouds = new List<Ring>();
    Ring glow;
    LineRenderer edge;
    readonly List<Bubble> bubbles = new List<Bubble>();
    SpriteRenderer arrow;
    float nextBubble, reach = 90f;

    public static PvpZoneView Create(Transform parent, float mapSize)
    {
        var view = new GameObject("Zona verinosa").AddComponent<PvpZoneView>();
        view.transform.SetParent(parent, false);
        view.reach = mapSize * 1.6f + 40f;
        view.Build();
        return view;
    }

    void Build()
    {
        var gas = GasTexture(7);
        var wisps = GasTexture(23);
        clouds.Add(MakeRing("Gas", gas, new Color(.30f, .78f, .16f, .52f), 800, new[] { 0f, .7f, 9999f }, new[] { 0f, 1f, 1f }, 9f, new Vector2(.021f, .013f)));
        clouds.Add(MakeRing("Gas de damunt", wisps, new Color(.10f, .38f, .10f, .46f), 801, new[] { .25f, 1.8f, 9999f }, new[] { 0f, 1f, 1f }, 6.5f, new Vector2(-.034f, .027f)));
        glow = MakeRing("Vora brillant", Texture2D.whiteTexture, new Color(.72f, 1f, .28f, .8f), 802, new[] { -.35f, .04f, 1.3f }, new[] { 0f, 1f, 0f }, 1f, Vector2.zero);

        edge = new GameObject("Línia de la zona").AddComponent<LineRenderer>();
        edge.transform.SetParent(transform, false);
        edge.material = new Material(Shader.Find("Sprites/Default"));
        edge.loop = true; edge.positionCount = Segments; edge.useWorldSpace = true;
        edge.sortingLayerName = "PlayerName"; edge.sortingOrder = 803;

        var bubble = Pixels(new[] { ".####.", "#oo..#", "#o...#", "#....#", "#....#", ".####." },
            c => c == '#' ? new Color(.85f, 1f, .55f, .95f) : c == 'o' ? Color.white : new Color(.6f, 1f, .3f, .22f), 16f);
        for (int i = 0; i < 40; i++)
        {
            var sprite = Fx.MakeSprite("Bombolla de verí", Vector3.zero, bubble, Color.white, "PlayerName", 804);
            sprite.transform.SetParent(transform, true); sprite.enabled = false;
            bubbles.Add(new Bubble { view = sprite });
        }

        var pointer = Pixels(new[]
        {
            "..##.......", "..#w#......", "..#ww#.....", "..#gww#....", "..#ggww#...", "..#gggww#..",
            "..#gggg#...", "..#ggg#....", "..#gg#.....", "..#g#......", "..##.......",
        }, c => c == '#' ? new Color(.06f, .09f, .04f) : c == 'w' ? new Color(.97f, 1f, .75f) : c == 'g' ? new Color(.62f, 1f, .22f) : Color.clear, 16f);
        arrow = Fx.MakeSprite("Fletxa cap a la zona segura", Vector3.zero, pointer, Color.white, "PlayerName", 960);
        arrow.transform.SetParent(transform, true); arrow.enabled = false;
    }

    // player: on és el jugador local (null si no cal fletxa)
    // v1.7.1: el cercle blanc de ratlles marca cap a on es tancarà la zona
    LineRenderer nextEdge;
    void DrawNext(Vector2? centre, float radius, float time)
    {
        if (nextEdge == null)
        {
            nextEdge = new GameObject("Zona següent").AddComponent<LineRenderer>();
            nextEdge.transform.SetParent(transform, false);
            nextEdge.material = new Material(Shader.Find("Sprites/Default"));
            nextEdge.loop = true; nextEdge.positionCount = Segments; nextEdge.useWorldSpace = true;
            nextEdge.sortingLayerName = "PlayerName"; nextEdge.sortingOrder = 805;
            nextEdge.startWidth = nextEdge.endWidth = .08f;
        }
        nextEdge.enabled = centre.HasValue;
        if (!centre.HasValue) return;
        float pulse = .5f + .5f * Mathf.Sin(time * 3f);
        nextEdge.startColor = nextEdge.endColor = new Color(1f, 1f, 1f, .55f + .35f * pulse);
        for (int i = 0; i < Segments; i++)
        {
            float a = i * Mathf.PI * 2f / Segments;
            nextEdge.SetPosition(i, centre.Value + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
        }
    }

    public void Draw(Vector2 centre, float radius, Vector2? player, Vector2? next = null, float nextRadius = 0f)
    {
        float time = Time.time;
        DrawNext(next, nextRadius, time);
        foreach (var ring in clouds) Shape(ring, centre, radius, time);
        Shape(glow, centre, radius + Mathf.Sin(time * 3.1f) * .06f, time);
        float pulse = .5f + .5f * Mathf.Sin(time * 5f);
        edge.startWidth = edge.endWidth = .11f + .06f * pulse;
        edge.startColor = edge.endColor = Color.Lerp(new Color(.62f, 1f, .2f, .9f), new Color(.95f, 1f, .7f, 1f), pulse);
        for (int i = 0; i < Segments; i++)
        {
            float a = i * Mathf.PI * 2f / Segments;
            edge.SetPosition(i, centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
        }
        Bubbles(centre, radius, time);

        bool outside = player.HasValue && Vector2.Distance(player.Value, centre) > radius;
        arrow.enabled = outside && Mathf.Repeat(time, .5f) < .33f; // parpelleja
        if (!outside) return;
        Vector2 way = (centre - player.Value).normalized;
        arrow.transform.position = player.Value + way * (1.25f + .12f * pulse);
        arrow.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
    }

    public bool ArrowActive(Vector2 centre, float radius, Vector2 player) => Vector2.Distance(player, centre) > radius;

    void Bubbles(Vector2 centre, float radius, float time)
    {
        var camera = Camera.main;
        if (camera != null && time >= nextBubble)
        {
            nextBubble = time + .05f;
            float height = camera.orthographicSize, width = height * camera.aspect;
            Vector2 at = (Vector2)camera.transform.position + new Vector2(Random.Range(-width, width), Random.Range(-height, height));
            if (Vector2.Distance(at, centre) > radius + .3f)
                foreach (var bubble in bubbles)
                {
                    if (bubble.view.enabled) continue;
                    bubble.born = time; bubble.life = Random.Range(.7f, 1.5f); bubble.from = at; bubble.size = Random.Range(.35f, 1f);
                    bubble.view.enabled = true;
                    break;
                }
        }
        foreach (var bubble in bubbles)
        {
            if (!bubble.view.enabled) continue;
            float k = (time - bubble.born) / bubble.life;
            if (k >= 1f) { bubble.view.enabled = false; continue; }
            bubble.view.transform.position = bubble.from + new Vector2(Mathf.Sin((time + bubble.size * 7f) * 4f) * .08f, k * .75f);
            bubble.view.transform.localScale = Vector3.one * bubble.size * Mathf.Lerp(.6f, 1.15f, k);
            bubble.view.color = new Color(1f, 1f, 1f, k < .75f ? .9f : (1f - k) * 3.6f);
        }
    }

    Ring MakeRing(string name, Texture2D texture, Color color, int order, float[] radius, float[] alpha, float tile, Vector2 scroll)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(transform, false);
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.material = new Material(Shader.Find("Sprites/Default")) { mainTexture = texture };
        renderer.sortingLayerName = "PlayerName"; renderer.sortingOrder = order;
        int rows = radius.Length, columns = Segments + 1;
        var ring = new Ring { mesh = new Mesh { name = name }, points = new Vector3[rows * columns], uv = new Vector2[rows * columns], radius = radius, scroll = scroll, tile = tile };
        var colors = new Color[rows * columns];
        for (int r = 0; r < rows; r++)
            for (int i = 0; i < columns; i++) colors[r * columns + i] = new Color(color.r, color.g, color.b, color.a * alpha[r]);
        var triangles = new int[(rows - 1) * Segments * 6];
        int t = 0;
        for (int r = 0; r + 1 < rows; r++)
            for (int i = 0; i < Segments; i++)
            {
                int a = r * columns + i, b = a + columns;
                triangles[t++] = a; triangles[t++] = b; triangles[t++] = a + 1;
                triangles[t++] = a + 1; triangles[t++] = b; triangles[t++] = b + 1;
            }
        ring.mesh.MarkDynamic();
        ring.mesh.vertices = ring.points;
        ring.mesh.colors = colors;
        ring.mesh.triangles = triangles;
        go.GetComponent<MeshFilter>().mesh = ring.mesh;
        return ring;
    }

    void Shape(Ring ring, Vector2 centre, float radius, float time)
    {
        int columns = Segments + 1;
        for (int r = 0; r < ring.radius.Length; r++)
        {
            float distance = ring.radius[r] > 1000f ? Mathf.Max(reach, radius + 40f) : Mathf.Max(0f, radius + ring.radius[r]);
            for (int i = 0; i < columns; i++)
            {
                float a = i * Mathf.PI * 2f / Segments;
                Vector2 at = centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * distance;
                ring.points[r * columns + i] = at;
                ring.uv[r * columns + i] = at / ring.tile + ring.scroll * time;
            }
        }
        ring.mesh.vertices = ring.points;
        ring.mesh.uv = ring.uv;
        ring.mesh.RecalculateBounds();
    }

    // Núvols en píxel art que es repetixen sense costures: taques redones amb tres tons
    static Texture2D GasTexture(int seed)
    {
        const int size = 64;
        var density = new float[size * size];
        var random = new System.Random(seed);
        for (int blob = 0; blob < 46; blob++)
        {
            int cx = random.Next(size), cy = random.Next(size);
            float radius = 4f + (float)random.NextDouble() * 9f;
            for (int y = -13; y <= 13; y++)
                for (int x = -13; x <= 13; x++)
                {
                    float d = Mathf.Sqrt(x * x + y * y) / radius;
                    if (d < 1f) density[((cy + y + size) % size) * size + (cx + x + size) % size] += (1f - d) * .8f;
                }
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
        for (int i = 0; i < density.Length; i++)
        {
            float v = density[i];
            float light = v > 1.35f ? 1f : v > .8f ? .86f : v > .35f ? .72f : .6f;
            float alpha = v > 1.35f ? 1f : v > .8f ? .86f : v > .35f ? .7f : .56f;
            texture.SetPixel(i % size, i / size, new Color(light, light, light, alpha));
        }
        texture.Apply(false, true);
        return texture;
    }

    static Sprite Pixels(string[] rows, System.Func<char, Color> ink, float pixelsPerUnit)
    {
        var texture = new Texture2D(rows[0].Length, rows.Length, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++) texture.SetPixel(x, rows.Length - 1 - y, ink(rows[y][x]));
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f, pixelsPerUnit);
    }
}
