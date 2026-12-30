using UnityEngine;

// Partículas em volta do jogador (goteiras, poeira, brasas) e o estado do chão e da rocha no shader.
// Cada tipo é uma única malha de quadrados virados para a câmera: três desenhos no total.
public class Atmosphere : MonoBehaviour
{
    const int Drips = 0, Dust = 1, Embers = 2;
    static readonly int[] Full = { 220, 260, 140 };

    class Cloud
    {
        public Vector3[] points, vertices;
        public float[] seeds;
        public Mesh mesh;
        public GameObject view;
    }

    readonly Cloud[] clouds = new Cloud[3];
    float nextState;
    int level = -1, sector = -1;

    void Start()
    {
        var colors = new[] { new Color(0.35f, 0.55f, 0.75f), new Color(0.3f, 0.27f, 0.23f), new Color(1f, 0.4f, 0.06f) };
        var glows = new[] { 0f, 0f, 1.6f };
        for (int kind = 0; kind < clouds.Length; kind++)
        {
            int count = Full[kind];
            var cloud = clouds[kind] = new Cloud { points = new Vector3[count], vertices = new Vector3[count * 4], seeds = new float[count] };
            var triangles = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                cloud.seeds[i] = Random.value;
                cloud.points[i] = new Vector3(Random.Range(-14f, 14f), Random.Range(-6f, 9f), Random.Range(-14f, 14f));
                int v = i * 4, t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            cloud.mesh = new Mesh { vertices = cloud.vertices, triangles = triangles };
            cloud.mesh.MarkDynamic();
            cloud.view = new GameObject("Partículas");
            cloud.view.transform.SetParent(transform, false);
            cloud.view.AddComponent<MeshFilter>().sharedMesh = cloud.mesh;
            var renderer = cloud.view.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Game.Beam(colors[kind], glows[kind]);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    void OnDestroy()
    {
        foreach (var cloud in clouds)
            if (cloud != null && cloud.mesh) Destroy(cloud.mesh);
    }

    // Setores quentes trocam goteiras por brasas e secam o chão.
    void State()
    {
        int index = Sector.Index;
        if (level == GraphicsLevel.Current && sector == index) return;
        level = GraphicsLevel.Current;
        sector = index;
        bool hot = index >= 6;
        clouds[Drips].view.SetActive(!hot && level > GraphicsLevel.Low);
        clouds[Dust].view.SetActive(level > GraphicsLevel.Low);
        clouds[Embers].view.SetActive(hot);
        Shader.SetGlobalFloat("_Wet", level == GraphicsLevel.Low ? 0 : hot ? 0.15f : 0.9f);
        // Os veios só aparecem fundo, cada vez mais quentes.
        var veins = index < 2 ? Color.black : index < 4 ? new Color(0.02f, 0.25f, 0.3f) : index < 6 ? new Color(0.3f, 0.05f, 0.4f) : new Color(0.9f, 0.22f, 0.02f);
        Shader.SetGlobalColor("_VeinColor", veins);
    }

    void LateUpdate()
    {
        if (Time.unscaledTime >= nextState)
        {
            nextState = Time.unscaledTime + 0.5f;
            State();
        }
        var camera = Camera.main;
        if (!camera) return;
        var view = camera.transform;
        float dt = Game.I.MenuOpen ? 0 : Time.deltaTime;
        var right = view.right;
        var up = view.up;
        var eye = view.position;
        for (int kind = 0; kind < clouds.Length; kind++)
        {
            var cloud = clouds[kind];
            if (!cloud.view.activeSelf) continue;
            for (int i = 0; i < cloud.points.Length; i++)
            {
                float seed = cloud.seeds[i];
                var point = cloud.points[i];
                if (kind == Drips) point.y -= (7 + seed * 5) * dt;
                else if (kind == Dust) point += new Vector3(Mathf.Sin(Time.time * 0.3f + seed * 40), Mathf.Sin(Time.time * 0.23f + seed * 70), Mathf.Cos(Time.time * 0.27f + seed * 55)) * (0.12f * dt);
                else point += new Vector3(Mathf.Sin(Time.time * 2 + seed * 30) * 0.4f, 0.6f + seed, Mathf.Cos(Time.time * 1.7f + seed * 20) * 0.4f) * dt;

                // Saiu da caixa em volta do jogador: volta pelo lado oposto.
                point.x = eye.x + Mathf.Repeat(point.x - eye.x + 14, 28) - 14;
                point.z = eye.z + Mathf.Repeat(point.z - eye.z + 14, 28) - 14;
                point.y = eye.y + Mathf.Repeat(point.y - eye.y + 6, 15) - 6;
                cloud.points[i] = point;

                // Perto demais da câmera um ponto vira um borrão: some.
                float size = (point - eye).sqrMagnitude < 1.2f ? 0 : 1;
                var side = right * (size * (kind == Drips ? 0.006f : kind == Dust ? 0.007f + seed * 0.006f : 0.012f + seed * 0.014f));
                var tall = kind == Drips ? Vector3.up * (size * 0.16f) : up * (size * (kind == Dust ? 0.007f : 0.014f));
                int v = i * 4;
                cloud.vertices[v] = point - side - tall;
                cloud.vertices[v + 1] = point - side + tall;
                cloud.vertices[v + 2] = point + side + tall;
                cloud.vertices[v + 3] = point + side - tall;
            }
            cloud.mesh.vertices = cloud.vertices;
            cloud.mesh.bounds = new Bounds(eye, Vector3.one * 60);
        }
    }
}
