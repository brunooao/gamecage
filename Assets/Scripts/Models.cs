using System.Collections.Generic;
using UnityEngine;

// Qual conjunto de texturas um material usa.
public enum Skin { Metal, Rock, Floor }

// Modelos gerados por código: pedras irregulares, cristais e a ferramenta na mão.
public static class Models
{
    static readonly Mesh[] rocks = new Mesh[6];

    public static Mesh Rock(int variant)
    {
        variant = Mathf.Abs(variant) % rocks.Length;
        if (!rocks[variant]) rocks[variant] = BuildRock(variant);
        return rocks[variant];
    }

    static readonly Mesh[] blobs = new Mesh[4];

    // Corpo dos vermes: uma esfera encaroçada, de raio perto de 0,5.
    public static Mesh Blob(int variant)
    {
        variant = Mathf.Abs(variant) % blobs.Length;
        if (blobs[variant]) return blobs[variant];
        const int cuts = 8;
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        foreach (var n in Faces)
        {
            var u = new Vector3(n.y, n.z, n.x);
            var v = Vector3.Cross(n, u);
            int first = vertices.Count;
            for (int i = 0; i <= cuts; i++)
            for (int j = 0; j <= cuts; j++)
            {
                float a = i / (float)cuts, b = j / (float)cuts;
                var d = (n * 0.5f + u * (a - 0.5f) + v * (b - 0.5f)).normalized;
                float bumps = Mathf.Sin(d.x * 7 + variant) * Mathf.Sin(d.y * 6 + variant * 2) * Mathf.Sin(d.z * 7 + variant * 3);
                vertices.Add(d * (0.5f + bumps * 0.07f));
                uvs.Add(new Vector2(a, b));
            }
            for (int i = 0; i < cuts; i++)
            for (int j = 0; j < cuts; j++)
            {
                int p = first + i * (cuts + 1) + j, q = p + cuts + 1;
                Triangle(vertices, triangles, p, q, q + 1, n);
                Triangle(vertices, triangles, p, q + 1, p + 1, n);
            }
        }
        return blobs[variant] = Finish("Bolha" + variant, vertices, uvs, triangles);
    }

    // Cubo subdividido, arredondado e amassado por ruído, com sombreamento suave.
    static Mesh BuildRock(int seed)
    {
        const int cuts = 6;
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        foreach (var n in Faces)
        {
            var u = new Vector3(n.y, n.z, n.x);
            var v = Vector3.Cross(n, u);
            int first = vertices.Count;
            for (int i = 0; i <= cuts; i++)
            for (int j = 0; j <= cuts; j++)
            {
                float a = i / (float)cuts, b = j / (float)cuts;
                vertices.Add(Displace(n * 0.5f + u * (a - 0.5f) + v * (b - 0.5f), seed));
                uvs.Add(new Vector2(a, b));
            }
            for (int i = 0; i < cuts; i++)
            for (int j = 0; j < cuts; j++)
            {
                int p = first + i * (cuts + 1) + j, q = p + cuts + 1;
                Triangle(vertices, triangles, p, q, q + 1, n);
                Triangle(vertices, triangles, p, q + 1, p + 1, n);
            }
        }
        return Finish("Pedra" + seed, vertices, uvs, triangles);
    }

    static readonly Vector3[] Faces = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

    // O Unity considera de frente o triângulo cuja normal (b-a)x(c-a) aponta para fora.
    static void Triangle(List<Vector3> vertices, List<int> triangles, int a, int b, int c, Vector3 outward)
    {
        bool flip = Vector3.Dot(Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]), outward) < 0;
        triangles.Add(a);
        triangles.Add(flip ? c : b);
        triangles.Add(flip ? b : c);
    }

    static Mesh Finish(string name, List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
    {
        var mesh = new Mesh { name = name };
        mesh.vertices = vertices.ToArray();
        mesh.uv = uvs.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    static float Hash(int x, int y, int z, int seed)
    {
        float h = Mathf.Sin(x * 12.9898f + y * 78.233f + z * 37.719f + seed * 4.71f) * 43758.5453f;
        return h - Mathf.Floor(h);
    }

    public static float Noise(Vector3 p, int seed)
    {
        int x = (int)Mathf.Floor(p.x), y = (int)Mathf.Floor(p.y), z = (int)Mathf.Floor(p.z);
        float fx = p.x - x, fy = p.y - y, fz = p.z - z;
        fx = fx * fx * (3 - 2 * fx);
        fy = fy * fy * (3 - 2 * fy);
        fz = fz * fz * (3 - 2 * fz);
        float a = Mathf.Lerp(Mathf.Lerp(Hash(x, y, z, seed), Hash(x + 1, y, z, seed), fx), Mathf.Lerp(Hash(x, y + 1, z, seed), Hash(x + 1, y + 1, z, seed), fx), fy);
        float b = Mathf.Lerp(Mathf.Lerp(Hash(x, y, z + 1, seed), Hash(x + 1, y, z + 1, seed), fx), Mathf.Lerp(Hash(x, y + 1, z + 1, seed), Hash(x + 1, y + 1, z + 1, seed), fx), fy);
        return Mathf.Lerp(a, b, fz);
    }

    // Depende só da posição, então arestas vizinhas continuam fechadas. Nunca passa da caixa.
    static Vector3 Displace(Vector3 p, int seed)
    {
        var round = Vector3.Lerp(p, p.normalized * 0.64f, 0.22f);
        float dent = Noise(p * 3.1f + Vector3.one * 7, seed) * 0.16f + Noise(p * 7.3f + Vector3.one * 3, seed) * 0.06f;
        var q = round * (1.04f - dent);
        return new Vector3(Mathf.Clamp(q.x, -0.5f, 0.5f), Mathf.Clamp(q.y, -0.5f, 0.5f), Mathf.Clamp(q.z, -0.5f, 0.5f));
    }

    static readonly Dictionary<Vector3, Mesh> boxes = new Dictionary<Vector3, Mesh>();

    static float Step(float v) => Mathf.Max(1, Mathf.RoundToInt(v * 10)) / 10f;
    public static int CachedBoxes => boxes.Count;

    // Caixa com quinas chanfradas. O chanfro é medido em metros, por isso depende da escala.
    public static Mesh Chamfered(Vector3 size)
    {
        // Arredonda a chave: com tamanhos sorteados, o cache crescia sem parar.
        size = new Vector3(Step(size.x), Step(size.y), Step(size.z));
        if (boxes.TryGetValue(size, out var cached) && cached) return cached;
        float bevel = Mathf.Min(0.06f, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.18f);
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        float ix = 0.5f - bevel / size.x, iy = 0.5f - bevel / size.y, iz = 0.5f - bevel / size.z;

        // Ponto do canto (sx,sy,sz) recuado em todos os eixos menos um.
        Vector3 Corner(int axis, int sx, int sy, int sz) => new Vector3(
            sx * (axis == 0 ? 0.5f : ix), sy * (axis == 1 ? 0.5f : iy), sz * (axis == 2 ? 0.5f : iz));

        void Polygon(Vector3 outward, params Vector3[] points)
        {
            int first = vertices.Count;
            foreach (var p in points)
            {
                vertices.Add(p);
                uvs.Add(Mathf.Abs(outward.x) > 0.5f ? new Vector2(p.z, p.y) : Mathf.Abs(outward.y) > 0.5f ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y));
            }
            for (int i = 1; i < points.Length - 1; i++) Triangle(vertices, triangles, first, first + i, first + i + 1, outward);
        }

        int[] signs = { -1, 1 };
        foreach (int s in signs)
        {
            Polygon(Vector3.right * s, Corner(0, s, -1, -1), Corner(0, s, 1, -1), Corner(0, s, 1, 1), Corner(0, s, -1, 1));
            Polygon(Vector3.up * s, Corner(1, -1, s, -1), Corner(1, 1, s, -1), Corner(1, 1, s, 1), Corner(1, -1, s, 1));
            Polygon(Vector3.forward * s, Corner(2, -1, -1, s), Corner(2, 1, -1, s), Corner(2, 1, 1, s), Corner(2, -1, 1, s));
        }
        foreach (int a in signs)
        foreach (int b in signs)
        {
            // Chanfros das 12 arestas.
            Polygon(new Vector3(a, b, 0).normalized, Corner(0, a, b, -1), Corner(0, a, b, 1), Corner(1, a, b, 1), Corner(1, a, b, -1));
            Polygon(new Vector3(a, 0, b).normalized, Corner(0, a, -1, b), Corner(0, a, 1, b), Corner(2, a, 1, b), Corner(2, a, -1, b));
            Polygon(new Vector3(0, a, b).normalized, Corner(1, -1, a, b), Corner(1, 1, a, b), Corner(2, 1, a, b), Corner(2, -1, a, b));
            foreach (int c in signs)
                Polygon(new Vector3(a, b, c).normalized, Corner(0, a, b, c), Corner(1, a, b, c), Corner(2, a, b, c));
        }
        var mesh = Finish("Caixa", vertices, uvs, triangles);
        boxes[size] = mesh;
        return mesh;
    }

    static Mesh shard;

    // Cristal: prisma de seis lados com ponta, em faces chapadas. Ocupa de -0,5 a 0,5.
    public static Mesh Shard()
    {
        if (shard) return shard;
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        void Face(params Vector3[] points)
        {
            int first = vertices.Count;
            var middle = Vector3.zero;
            foreach (var p in points)
            {
                vertices.Add(p);
                uvs.Add(new Vector2(p.x + p.z, p.y));
                middle += p;
            }
            var outward = middle / points.Length;
            for (int i = 1; i < points.Length - 1; i++) Triangle(vertices, triangles, first, first + i, first + i + 1, outward);
        }
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI / 3, b = (i + 1) * Mathf.PI / 3;
            Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.5f, q = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * 0.5f;
            Vector3 lowP = p * 0.7f + Vector3.down * 0.5f, lowQ = q * 0.7f + Vector3.down * 0.5f;
            Vector3 highP = p + Vector3.up * 0.2f, highQ = q + Vector3.up * 0.2f;
            Face(lowP, lowQ, highQ, highP);
            Face(highP, highQ, Vector3.up * 0.5f);
        }
        shard = Finish("Cristal", vertices, uvs, triangles);
        return shard;
    }

    static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();

    static Texture2D Load(string name)
    {
        if (!textures.TryGetValue(name, out var texture))
            textures[name] = texture = Resources.Load<Texture2D>("Tex/" + name);
        return texture;
    }

    public static Material Surface(Color color, float glow, Skin skin)
    {
        var material = new Material(Resources.Load<Shader>("Flat")) { color = color };
        string name = skin == Skin.Rock ? "Rocha" : skin == Skin.Floor ? "Piso" : "Metal";
        material.SetTexture("_MainTex", Load(name + "_A"));
        material.SetTexture("_DetailTex", Load(name + "_N"));
        material.SetFloat("_Tiling", skin == Skin.Rock ? 0.55f : skin == Skin.Floor ? 0.25f : 1.3f);
        material.SetFloat("_Metal", skin == Skin.Metal ? 0.65f : skin == Skin.Floor ? 0.25f : 0);
        material.SetFloat("_Glow", glow);
        material.enableInstancing = true;
        return material;
    }

    static readonly Mesh[] clusters = new Mesh[8];

    // Os 15 cristais de um bloco numa malha só: um desenho em vez de quinze.
    static Mesh Cluster(int variant)
    {
        if (clusters[variant]) return clusters[variant];
        var shard = Shard();
        var source = shard.vertices;
        var sourceUv = shard.uv;
        var sourceTriangles = shard.triangles;
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        for (int i = 0; i < 5; i++)
        {
            var direction = Random.onUnitSphere;
            // Cada ponto de cristal é um cacho: um grande e dois menores.
            float largest = Mathf.Max(Mathf.Abs(direction.x), Mathf.Max(Mathf.Abs(direction.y), Mathf.Abs(direction.z)));
            var root = direction * (0.45f / largest);
            for (int j = 0; j < 3; j++)
            {
                var lean = (direction + Random.insideUnitSphere * (j == 0 ? 0.2f : 0.9f)).normalized;
                var scale = new Vector3(0.13f, 0.34f, 0.13f) * (j == 0 ? 1f : 0.6f);
                var turn = Quaternion.FromToRotation(Vector3.up, lean);
                var at = root + Random.insideUnitSphere * 0.06f;
                int first = vertices.Count;
                foreach (var v in source) vertices.Add(at + turn * Vector3.Scale(v, scale));
                uvs.AddRange(sourceUv);
                foreach (int t in sourceTriangles) triangles.Add(first + t);
            }
        }
        return clusters[variant] = Finish("Cacho" + variant, vertices, uvs, triangles);
    }

    public static void Crystals(Transform block, Color color, float glow)
    {
        var cluster = Part(block, PrimitiveType.Cube, Vector3.zero, Vector3.one, color, glow + 0.35f);
        cluster.GetComponent<MeshFilter>().sharedMesh = Cluster(Random.Range(0, clusters.Length));
        NoShadow(cluster);
    }

    // Enfeites pequenos não projetam sombra: cada sombra é desenhar a peça de novo.
    public static void NoShadow(Transform piece) => piece.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

    // Ferramenta presa à câmera: corpo, empunhadura, cano, bobinas, tanque e luzes.
    public static Transform Tool(Transform camera)
    {
        var root = new GameObject("Laser").transform;
        root.SetParent(camera, false);
        root.localScale = Vector3.one * 0.8f;
        var metal = new Color(0.30f, 0.34f, 0.42f);
        var dark = new Color(0.11f, 0.12f, 0.15f);
        var accent = new Color(1f, 0.5f, 0.15f);
        Part(root, PrimitiveType.Cube, new Vector3(0, 0, -0.02f), new Vector3(0.11f, 0.1f, 0.24f), metal, 0);
        Part(root, PrimitiveType.Cube, new Vector3(0, -0.012f, 0.12f), new Vector3(0.085f, 0.075f, 0.1f), dark, 0);
        var grip = Part(root, PrimitiveType.Cube, new Vector3(0, -0.11f, -0.09f), new Vector3(0.055f, 0.15f, 0.07f), dark, 0);
        grip.localRotation = Quaternion.Euler(15, 0, 0);
        Part(root, PrimitiveType.Cube, new Vector3(0, -0.075f, -0.02f), new Vector3(0.015f, 0.015f, 0.1f), dark, 0);
        Part(root, PrimitiveType.Cube, new Vector3(0, 0.062f, -0.03f), new Vector3(0.045f, 0.028f, 0.19f), accent * 0.8f, 0);
        foreach (int s in new[] { -1, 1 })
        {
            Part(root, PrimitiveType.Cube, new Vector3(s * 0.062f, 0, -0.03f), new Vector3(0.016f, 0.06f, 0.17f), dark, 0);
            Part(root, PrimitiveType.Cube, new Vector3(s * 0.072f, 0.005f, -0.03f), new Vector3(0.004f, 0.012f, 0.12f), new Color(0.2f, 0.9f, 1f), 0.6f);
            var rail = Part(root, PrimitiveType.Cube, new Vector3(s * 0.045f, 0.035f, 0.22f), new Vector3(0.014f, 0.018f, 0.2f), metal, 0);
            rail.localRotation = Quaternion.Euler(0, -s * 6, 0);
        }
        var barrel = Part(root, PrimitiveType.Cylinder, new Vector3(0, 0, 0.23f), new Vector3(0.045f, 0.09f, 0.045f), metal * 1.3f, 0);
        barrel.localRotation = Quaternion.Euler(90, 0, 0);
        for (int i = 0; i < 3; i++)
        {
            var coil = Part(root, PrimitiveType.Cylinder, new Vector3(0, 0, 0.19f + i * 0.042f), new Vector3(0.076f, 0.007f, 0.076f), accent, 0.45f);
            coil.localRotation = Quaternion.Euler(90, 0, 0);
            coil.name = "Bobina";
        }
        var tank = Part(root, PrimitiveType.Cylinder, new Vector3(0, -0.055f, 0.06f), new Vector3(0.05f, 0.05f, 0.05f), accent * 0.7f, 0);
        tank.localRotation = Quaternion.Euler(90, 0, 0);
        Part(root, PrimitiveType.Cube, new Vector3(0, 0.083f, -0.1f), new Vector3(0.035f, 0.022f, 0.004f), new Color(0.3f, 1f, 0.6f), 1f);
        return root;
    }

    // Arca enterrada: cintas de metal, fecho e frestas acesas.
    // Relíquia: moldura dourada nas quinas e um cristal grande saindo de cada face de cima.
    public static void Relic(Transform block, Color color)
    {
        var gold = new Color(1f, 0.82f, 0.3f);
        foreach (int x in new[] { -1, 1 })
        foreach (int z in new[] { -1, 1 })
            Part(block, PrimitiveType.Cube, new Vector3(x * 0.48f, 0, z * 0.48f), new Vector3(0.12f, 1.08f, 0.12f), gold, 0.7f);
        var top = Part(block, PrimitiveType.Cube, new Vector3(0, 0.72f, 0), new Vector3(0.34f, 0.7f, 0.34f), color, 1.8f);
        top.GetComponent<MeshFilter>().sharedMesh = Shard();
    }

    // Vegetação das grutas, em cima (chão) ou embaixo (teto) de um bloco.
    public static void Grow(Transform block, int kind, Color color, bool hanging)
    {
        float side = hanging ? -1 : 1;
        var at = new Vector3(Random.Range(-0.3f, 0.3f), 0, Random.Range(-0.3f, 0.3f));
        if (kind == World.Fungus && !hanging)
        {
            float tall = Random.Range(0.18f, 0.5f);
            NoShadow(Part(block, PrimitiveType.Cylinder, at + Vector3.up * (0.5f + tall / 2), new Vector3(0.07f, tall / 2, 0.07f), new Color(0.75f, 0.8f, 0.7f), 0.15f));
            NoShadow(Part(block, PrimitiveType.Sphere, at + Vector3.up * (0.5f + tall), new Vector3(tall * 0.8f, tall * 0.35f, tall * 0.8f), color, 1.1f));
            return;
        }
        // Cristais brilham; nas outras grutas são estalagmites de pedra.
        bool shine = kind == World.Crystal;
        for (int i = 0; i < 2; i++)
        {
            float tall = Random.Range(0.25f, shine ? 0.8f : 0.55f) * (i == 0 ? 1 : 0.6f);
            var offset = at + new Vector3(i * 0.14f, side * (0.5f + tall / 2), i * 0.09f);
            var shard = Part(block, PrimitiveType.Cube, offset, new Vector3(0.14f, tall, 0.14f), shine ? color : new Color(0.22f, 0.18f, 0.2f), shine ? 1.2f : 0);
            shard.GetComponent<MeshFilter>().sharedMesh = Shard();
            NoShadow(shard);
            shard.localRotation = Quaternion.Euler((hanging ? 180 : 0) + Random.Range(-18f, 18f), Random.Range(0, 90), Random.Range(-18f, 18f));
        }
    }

    public static void Chest(Transform block)
    {
        var iron = new Color(0.22f, 0.18f, 0.16f);
        var gold = new Color(1f, 0.82f, 0.3f);
        foreach (int s in new[] { -1, 1 })
        {
            Part(block, PrimitiveType.Cube, new Vector3(s * 0.28f, 0, 0), new Vector3(0.12f, 1.04f, 1.04f), iron, 0);
            Part(block, PrimitiveType.Cube, new Vector3(0, 0.16f, s * 0.515f), new Vector3(0.96f, 0.05f, 0.02f), gold, 1.3f);
            Part(block, PrimitiveType.Cube, new Vector3(0, 0.1f, s * 0.53f), new Vector3(0.18f, 0.24f, 0.05f), gold, 0.4f);
        }
    }

    // Canhão de pulso: mais curto e grosso, com êmbolo que recua e três células de energia.
    public static Transform Cannon(Transform parent)
    {
        var root = new GameObject("Canhao").transform;
        root.SetParent(parent, false);
        root.localScale = Vector3.one * 0.8f;
        var metal = new Color(0.26f, 0.3f, 0.4f);
        var dark = new Color(0.1f, 0.11f, 0.15f);
        var energy = new Color(0.3f, 0.75f, 1f);
        Part(root, PrimitiveType.Cube, new Vector3(0, 0, -0.01f), new Vector3(0.15f, 0.12f, 0.24f), metal, 0);
        var grip = Part(root, PrimitiveType.Cube, new Vector3(0, -0.12f, -0.09f), new Vector3(0.06f, 0.15f, 0.075f), dark, 0);
        grip.localRotation = Quaternion.Euler(15, 0, 0);
        var mouth = Part(root, PrimitiveType.Cylinder, new Vector3(0, 0, 0.19f), new Vector3(0.14f, 0.08f, 0.14f), dark, 0);
        mouth.localRotation = Quaternion.Euler(90, 0, 0);
        var ring = Part(root, PrimitiveType.Cylinder, new Vector3(0, 0, 0.275f), new Vector3(0.155f, 0.012f, 0.155f), energy, 0.8f);
        ring.localRotation = Quaternion.Euler(90, 0, 0);
        var core = Part(root, PrimitiveType.Sphere, new Vector3(0, 0, 0.27f), Vector3.one * 0.07f, energy, 1.6f);
        core.name = "Nucleo";
        var pump = Part(root, PrimitiveType.Cube, new Vector3(0, 0.075f, 0.02f), new Vector3(0.09f, 0.035f, 0.14f), new Color(1f, 0.5f, 0.15f) * 0.8f, 0);
        pump.name = "Embolo";
        for (int i = 0; i < 3; i++)
            foreach (int s in new[] { -1, 1 })
                Part(root, PrimitiveType.Cube, new Vector3(s * 0.078f, -0.01f, -0.09f + i * 0.065f), new Vector3(0.01f, 0.05f, 0.04f), energy, 0.7f);
        return root;
    }

    static Transform Part(Transform root, PrimitiveType type, Vector3 position, Vector3 scale, Color color, float glow)
    {
        var part = Game.Shape(type, position, scale, color, glow, root);
        Object.Destroy(part.GetComponent<Collider>());
        return part.transform;
    }
}

// Poeira suspensa ao redor da câmera: dá volume à luz da lanterna.
public class Dust : MonoBehaviour
{
    const float Range = 7;
    readonly Transform[] motes = new Transform[70];

    void Start()
    {
        for (int i = 0; i < motes.Length; i++)
        {
            var mote = Game.Shape(PrimitiveType.Cube, transform.position + Random.insideUnitSphere * Range, Vector3.one * 0.014f, new Color(0.75f, 0.65f, 0.5f), 0.4f);
            Object.Destroy(mote.GetComponent<Collider>());
            motes[i] = mote.transform;
        }
    }

    void Update()
    {
        for (int i = 0; i < motes.Length; i++)
        {
            var mote = motes[i];
            if (!mote) continue;
            mote.position += new Vector3(Mathf.Sin(Time.time + i), -0.3f, Mathf.Cos(Time.time * 0.7f + i)) * 0.15f * Time.deltaTime;
            if (Vector3.Distance(mote.position, transform.position) > Range)
                mote.position = transform.position + Random.insideUnitSphere * Range;
        }
    }
}

// Cauda segmentada dos vermes: cada gomo persegue o anterior.
public class Tail : MonoBehaviour
{
    readonly Transform[] parts = new Transform[5];

    public void Build(Color color)
    {
        for (int i = 0; i < parts.Length; i++)
        {
            var part = Game.Shape(PrimitiveType.Sphere, transform.position, Vector3.one * (0.55f - i * 0.08f), color * (1 - i * 0.1f), 0.3f, null, Skin.Rock);
            Object.Destroy(part.GetComponent<Collider>());
            parts[i] = part.transform;
        }
    }

    void Update()
    {
        var leader = transform.position;
        var side = transform.right;
        for (int i = 0; i < parts.Length; i++)
        {
            var part = parts[i];
            if (!part) continue;
            var away = part.position - leader;
            if (away.magnitude > 0.3f) part.position = leader + away.normalized * 0.3f;
            // Ondulação que corre da cabeça para a ponta.
            part.position += side * (Mathf.Sin(Time.time * 9 - i * 1.3f) * 0.45f * Time.deltaTime);
            part.Rotate(0, 0, 90 * Time.deltaTime);
            leader = part.position;
        }
    }

    void OnDestroy()
    {
        foreach (var part in parts)
            if (part) Object.Destroy(part.gameObject);
    }
}
