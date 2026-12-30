using UnityEngine;

// Bandeira de pano simulada (Verlet): presa no alto, balança com o vento e abre quando o jogador passa.
public class Flag : MonoBehaviour
{
    const int Wide = 7, Tall = 11;
    const float Cell = 0.22f, Step = 1f / 45;

    readonly Vector3[] now = new Vector3[Wide * Tall], before = new Vector3[Wide * Tall], vertices = new Vector3[Wide * Tall * 2];
    Mesh mesh;
    float pending, phase;

    public static void Raise(Transform parent, Vector3 foot, float yaw, Color color)
    {
        var root = new GameObject("Bandeira").transform;
        root.SetParent(parent, false);
        root.localPosition = foot;
        root.localRotation = Quaternion.Euler(0, yaw, 0);
        var steel = new Color(0.3f, 0.34f, 0.42f);
        float width = (Wide - 1) * Cell;
        foreach (var (position, size) in new[] { (new Vector3(-width / 2 - 0.12f, 1.9f, 0), new Vector3(0.12f, 3.8f, 0.12f)), (new Vector3(0, 3.7f, 0), new Vector3(width + 0.36f, 0.08f, 0.08f)) })
            Object.Destroy(Game.Shape(PrimitiveType.Cube, position, size, steel, 0, root).GetComponent<Collider>());

        var cloth = new GameObject("Pano");
        cloth.transform.SetParent(root, false);
        cloth.transform.localPosition = new Vector3(0, 3.65f, 0);
        cloth.AddComponent<Flag>().Build(color);
    }

    void Build(Color color)
    {
        phase = Random.value * 6;
        var uv = new Vector2[vertices.Length];
        var triangles = new int[(Wide - 1) * (Tall - 1) * 12];
        for (int y = 0; y < Tall; y++)
            for (int x = 0; x < Wide; x++)
            {
                int i = y * Wide + x;
                now[i] = before[i] = new Vector3((x - (Wide - 1) / 2f) * Cell, -y * Cell, 0);
                uv[i] = uv[i + now.Length] = new Vector2(x * Cell, y * Cell);
            }
        int t = 0;
        for (int y = 0; y < Tall - 1; y++)
            for (int x = 0; x < Wide - 1; x++)
            {
                int a = y * Wide + x, b = a + 1, c = a + Wide, d = c + 1, back = now.Length;
                // Frente e verso, cada um com os próprios vértices para iluminar certo.
                foreach (int corner in new[] { a, b, c, b, d, c, a + back, c + back, b + back, b + back, c + back, d + back })
                    triangles[t++] = corner;
            }
        CopyVertices();
        mesh = new Mesh { vertices = vertices, uv = uv, triangles = triangles };
        mesh.MarkDynamic();
        Refresh();
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        gameObject.AddComponent<MeshRenderer>().sharedMaterial = Game.Paint(color, 0.05f, Skin.Floor);
    }

    void OnDestroy()
    {
        if (mesh) Destroy(mesh);
    }

    void CopyVertices()
    {
        for (int i = 0; i < now.Length; i++) vertices[i] = vertices[i + now.Length] = now[i];
    }

    void Refresh()
    {
        mesh.vertices = vertices;
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
    }

    void Update()
    {
        if (Game.I.MenuOpen || GraphicsLevel.Current == GraphicsLevel.Low) return;
        var player = transform.InverseTransformPoint(Game.I.Player.transform.position);
        if (player.sqrMagnitude > 35 * 35) return;
        pending = Mathf.Min(pending + Time.deltaTime, Step * 3);
        if (pending < Step) return;
        while (pending >= Step)
        {
            pending -= Step;
            Simulate(player);
        }
        CopyVertices();
        Refresh();
    }

    void Simulate(Vector3 player)
    {
        float gust = 1.6f + Mathf.Sin(Time.time * 0.7f + phase) * 1.4f;
        for (int i = Wide; i < now.Length; i++)
        {
            var wind = new Vector3(0, -6, gust * (0.6f + Mathf.Sin(Time.time * 3 + now[i].x * 4 + now[i].y * 3 + phase)));
            var next = now[i] + (now[i] - before[i]) * 0.97f + wind * (Step * Step);
            before[i] = now[i];
            var away = next - player;
            if (away.sqrMagnitude < 0.6f) next = player + away.normalized * 0.78f;
            now[i] = next;
        }
        for (int pass = 0; pass < 4; pass++)
            for (int y = 0; y < Tall; y++)
                for (int x = 0; x < Wide; x++)
                {
                    int i = y * Wide + x;
                    if (x < Wide - 1) Keep(i, i + 1);
                    if (y < Tall - 1) Keep(i, i + Wide);
                }
    }

    // Mantém a distância entre dois pontos; a fileira de cima não se mexe.
    void Keep(int a, int b)
    {
        var between = now[b] - now[a];
        float length = between.magnitude;
        if (length < 0.0001f) return;
        var fix = between * (1 - Cell / length);
        if (a < Wide && b < Wide) return;
        if (a < Wide) now[b] -= fix;
        else { now[a] += fix * 0.5f; now[b] -= fix * 0.5f; }
    }
}
