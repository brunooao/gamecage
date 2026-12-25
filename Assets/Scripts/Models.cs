using System.Collections.Generic;
using UnityEngine;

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

    // Cubo subdividido com vértices deslocados e faces chapadas (visual facetado).
    static Mesh BuildRock(int seed)
    {
        const int cuts = 3;
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        var normals = new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        foreach (var n in normals)
        {
            var u = new Vector3(n.y, n.z, n.x);
            var v = Vector3.Cross(n, u);
            for (int i = 0; i < cuts; i++)
            for (int j = 0; j < cuts; j++)
            {
                Vector2 a = new Vector2(i, j) / cuts, b = new Vector2(i + 1, j) / cuts;
                Vector2 c = new Vector2(i + 1, j + 1) / cuts, d = new Vector2(i, j + 1) / cuts;
                foreach (var triangle in new[] { new[] { a, b, c }, new[] { a, c, d } })
                {
                    var p = new Vector3[3];
                    for (int k = 0; k < 3; k++)
                        p[k] = Displace(n * 0.5f + u * (triangle[k].x - 0.5f) + v * (triangle[k].y - 0.5f), seed);
                    bool flip = Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), n) < 0;
                    foreach (int k in flip ? new[] { 0, 2, 1 } : new[] { 0, 1, 2 })
                    {
                        triangles.Add(vertices.Count);
                        vertices.Add(p[k]);
                        uvs.Add(triangle[k]);
                    }
                }
            }
        }
        var mesh = new Mesh { name = "Pedra" + seed };
        mesh.vertices = vertices.ToArray();
        mesh.uv = uvs.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    // Depende só da posição, então arestas vizinhas continuam fechadas.
    static Vector3 Displace(Vector3 p, int seed)
    {
        int x = Mathf.RoundToInt(p.x * 6), y = Mathf.RoundToInt(p.y * 6), z = Mathf.RoundToInt(p.z * 6);
        float h = Mathf.Sin(x * 12.9898f + y * 78.233f + z * 37.719f + seed * 4.71f) * 43758.5453f;
        h -= Mathf.Floor(h);
        int edges = (Mathf.Abs(x) == 3 ? 1 : 0) + (Mathf.Abs(y) == 3 ? 1 : 0) + (Mathf.Abs(z) == 3 ? 1 : 0);
        float bevel = edges == 3 ? 0.86f : edges == 2 ? 0.93f : 1f;
        return p * (bevel - h * 0.09f);
    }

    public static void Crystals(Transform block, Color color, float glow)
    {
        for (int i = 0; i < 5; i++)
        {
            var direction = Random.onUnitSphere;
            // Empurra o cristal até a face do bloco.
            float largest = Mathf.Max(Mathf.Abs(direction.x), Mathf.Max(Mathf.Abs(direction.y), Mathf.Abs(direction.z)));
            var shard = Game.Shape(PrimitiveType.Cube, direction * (0.48f / largest), new Vector3(0.1f, 0.26f, 0.1f), color, glow + 0.3f, block);
            shard.transform.localRotation = Quaternion.FromToRotation(Vector3.up, direction);
            Object.Destroy(shard.GetComponent<Collider>());
        }
    }

    // Ferramenta presa à câmera: corpo, empunhadura, cano e luzes.
    public static Transform Tool(Transform camera)
    {
        var root = new GameObject("Ferramenta").transform;
        root.SetParent(camera, false);
        var metal = new Color(0.22f, 0.25f, 0.32f);
        var accent = new Color(1f, 0.5f, 0.15f);
        Part(root, PrimitiveType.Cube, new Vector3(0, 0, 0), new Vector3(0.11f, 0.1f, 0.3f), metal, 0);
        Part(root, PrimitiveType.Cube, new Vector3(0, -0.1f, -0.08f), new Vector3(0.06f, 0.14f, 0.07f), metal * 0.6f, 0);
        Part(root, PrimitiveType.Cube, new Vector3(0, 0.06f, -0.02f), new Vector3(0.05f, 0.03f, 0.22f), accent, 0.2f);
        var barrel = Part(root, PrimitiveType.Cylinder, new Vector3(0, 0, 0.21f), new Vector3(0.07f, 0.08f, 0.07f), metal * 1.4f, 0);
        barrel.localRotation = Quaternion.Euler(90, 0, 0);
        for (int i = 0; i < 3; i++)
            Part(root, PrimitiveType.Cube, new Vector3(0, 0, 0.17f + i * 0.045f), new Vector3(0.095f, 0.095f, 0.012f), accent, 0.8f);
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
            var part = Game.Shape(PrimitiveType.Sphere, transform.position, Vector3.one * (0.55f - i * 0.08f), color * (1 - i * 0.1f), 0.4f);
            Object.Destroy(part.GetComponent<Collider>());
            parts[i] = part.transform;
        }
    }

    void Update()
    {
        var leader = transform.position;
        foreach (var part in parts)
        {
            if (!part) continue;
            var away = part.position - leader;
            if (away.magnitude > 0.3f) part.position = leader + away.normalized * 0.3f;
            leader = part.position;
        }
    }

    void OnDestroy()
    {
        foreach (var part in parts)
            if (part) Object.Destroy(part.gameObject);
    }
}
