using UnityEngine;

// Feixes de luz que descem pela boca da mina: uma malha só, somada à cena.
public class LightShafts : MonoBehaviour
{
    const int Count = 7;
    Mesh mesh;
    Material material;

    void Start()
    {
        var vertices = new Vector3[Count * 4];
        var uv = new Vector2[Count * 4];
        var triangles = new int[Count * 6];
        var slant = new Vector3(3.5f, 0, -2);
        for (int i = 0; i < Count; i++)
        {
            float a = i * 2.4f;
            var top = new Vector3(Mathf.Cos(a) * (2 + i), 7, Mathf.Sin(a) * (2 + i));
            var bottom = top + slant + Vector3.down * (17 + i % 3 * 3);
            var side = new Vector3(Mathf.Sin(a), 0, -Mathf.Cos(a)) * (0.5f + i % 3 * 0.35f);
            int v = i * 4, t = i * 6;
            vertices[v] = bottom - side * 1.8f; vertices[v + 1] = top - side;
            vertices[v + 2] = top + side; vertices[v + 3] = bottom + side * 1.8f;
            uv[v] = new Vector2(0, 0); uv[v + 1] = new Vector2(0, 1); uv[v + 2] = new Vector2(1, 1); uv[v + 3] = new Vector2(1, 0);
            triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
            triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
        }
        mesh = new Mesh { vertices = vertices, uv = uv, triangles = triangles };
        material = new Material(Resources.Load<Shader>("Shaft"));
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void OnDestroy()
    {
        if (mesh) Destroy(mesh);
        if (material) Destroy(material);
    }
}
