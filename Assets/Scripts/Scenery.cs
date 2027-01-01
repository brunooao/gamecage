using System.Collections.Generic;
using UnityEngine;

// Cenário ao redor da mina: céu, colunas, luminárias e picos de rocha além das muralhas.
public static class Scenery
{
    static Material sky;

    public static void Tint(Color color)
    {
        if (!sky) return;
        sky.color = color;
        RenderSettings.skybox = sky;
        Reflect(color);
    }

    static Cubemap reflection;

    // A cena não tem iluminação pré-calculada: sem um reflexo próprio, o metal sai quase preto.
    static void Reflect(Color fog)
    {
        const int size = 16;
        if (!reflection) reflection = new Cubemap(size, TextureFormat.RGBA32, true);
        var sides = new[] { CubemapFace.PositiveX, CubemapFace.NegativeX, CubemapFace.PositiveY, CubemapFace.NegativeY, CubemapFace.PositiveZ, CubemapFace.NegativeZ };
        var sky = new Color(0.45f, 0.5f, 0.6f);
        foreach (var face in sides)
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // Claro em cima, escuro embaixo, com a cor do setor.
                    float height = face == CubemapFace.PositiveY ? 1 : face == CubemapFace.NegativeY ? 0 : 1 - y / (size - 1f);
                    reflection.SetPixel(face, x, y, Color.Lerp(fog * 2, sky, height * height));
                }
        reflection.Apply();
        RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = reflection;
    }

    public static void Build(Transform parent, float half)
    {
        sky = new Material(Resources.Load<Shader>("Sky"));
        Tint(Sector.Current.Fog);
        var steel = new Color(0.24f, 0.28f, 0.38f);
        float wall = half + 11.2f;

        // Colunas com faixas de luz ao longo das muralhas.
        for (int i = -2; i <= 2; i++)
            if (i != 0) // no meio fica o portão
            foreach (int s in new[] { -1, 1 })
                foreach (bool alongX in new[] { true, false })
                {
                    float t = i * 8.5f;
                    var position = alongX ? new Vector3(t, 4.5f, s * wall) : new Vector3(s * wall, 4.5f, t);
                    var column = Deco(Game.Shape(PrimitiveType.Cube, position, new Vector3(1.1f, 9, 1.1f), steel, 0, parent));
                    var inward = alongX ? new Vector3(0, 0, -s) : new Vector3(-s, 0, 0);
                    var color = (i & 1) == 0 ? new Color(1f, 0.55f, 0.18f) : new Color(0.2f, 0.75f, 1f);
                    Deco(Game.Shape(PrimitiveType.Cube, position + inward * 0.6f + Vector3.up, new Vector3(0.14f, 3.2f, 0.14f), color, 1.4f, parent));
                    Deco(Game.Shape(PrimitiveType.Cube, position + Vector3.up * 4.7f, new Vector3(1.5f, 0.4f, 1.5f), steel * 1.3f, 0, parent));
                }

        // Luzes coloridas nos cantos.
        foreach (int x in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
            {
                var lamp = new GameObject("Luminária").AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.range = 16;
                lamp.intensity = 1.6f;
                lamp.color = x * z > 0 ? new Color(1f, 0.6f, 0.25f) : new Color(0.3f, 0.7f, 1f);
                lamp.transform.SetParent(parent, false);
                lamp.transform.localPosition = new Vector3(x * (half + 7), 4, z * (half + 7));
            }

        // Guarda-corpo baixo na boca do poço, só nos cantos.
        foreach (int x in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
            {
                Deco(Game.Shape(PrimitiveType.Cube, new Vector3(x * (half + 0.45f), 0.08f, z * (half - 1.5f)), new Vector3(0.25f, 0.16f, 3), new Color(1f, 0.6f, 0.1f), 0.35f, parent));
                Deco(Game.Shape(PrimitiveType.Cube, new Vector3(x * (half - 1.5f), 0.08f, z * (half + 0.45f)), new Vector3(3, 0.16f, 0.25f), new Color(1f, 0.6f, 0.1f), 0.35f, parent));
            }

        // Bandeiras de pano em volta do poço e as partículas do ar.
        var cloth = new[] { new Color(0.75f, 0.2f, 0.06f), new Color(0.08f, 0.35f, 0.55f) };
        int raised = 0;
        foreach (int side in new[] { -1, 1 })
            foreach (int offset in new[] { -6, 6 })
            {
                Flag.Raise(parent, new Vector3(side * (half + 5), 0, offset), 90, cloth[raised++ % 2]);
                Flag.Raise(parent, new Vector3(offset, 0, side * (half + 5)), 0, cloth[raised++ % 2]);
            }
        Flora.Surround(parent, half);
        Districts.Build(parent, half + 12);
        var silo = new GameObject("Silo");
        silo.transform.SetParent(parent, false);
        silo.transform.localPosition = new Vector3(half + 6.5f, 0, -half - 6.5f);
        silo.AddComponent<Silo>();
        var monuments = new GameObject("Monumentos");
        monuments.transform.SetParent(parent, false);
        monuments.AddComponent<Monuments>();
        var air = new GameObject("Atmosfera");
        air.transform.SetParent(parent, false);
        air.AddComponent<Atmosphere>();
        air.AddComponent<AnomalyDirector>();
        if (GraphicsLevel.Current > 0)
        {
            var shafts = new GameObject("Feixes de luz");
            shafts.transform.SetParent(parent, false);
            shafts.AddComponent<LightShafts>();
        }

        // Picos de rocha no horizonte, maiores quanto mais longe.
        for (int i = 0; i < 26; i++)
        {
            float a = i * 2 * Mathf.PI / 26 + Random.Range(-0.08f, 0.08f);
            float distance = Random.Range(50f, 70f);
            var size = new Vector3(Random.Range(6f, 12f), Random.Range(16f, 34f), Random.Range(6f, 12f));
            var peak = Deco(Game.Shape(PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * distance, size.y * 0.3f, Mathf.Sin(a) * distance), size, new Color(0.13f, 0.14f, 0.2f), 0, parent, Skin.Rock));
            peak.GetComponent<MeshFilter>().sharedMesh = Models.Rock(i);
            peak.transform.localRotation = Quaternion.Euler(Random.Range(-10f, 10f), Random.Range(0f, 360f), Random.Range(-10f, 10f));
        }
    }

    // Peça só visual, sem colisão.
    static GameObject Deco(GameObject piece)
    {
        Object.Destroy(piece.GetComponent<Collider>());
        return piece;
    }
}

// Os minérios expostos mais próximos acendem a caverna com a própria cor.
public class OreGlow : MonoBehaviour
{
    const int Count = 6;
    readonly Light[] lights = new Light[Count];
    readonly List<(float distance, Block block)> near = new List<(float, Block)>();
    World world;
    float timer;
    static readonly System.Comparison<(float distance, Block block)> Closest = (a, b) => a.distance.CompareTo(b.distance);

    void Start()
    {
        world = GetComponent<World>();
        for (int i = 0; i < Count; i++)
        {
            lights[i] = new GameObject("Brilho").AddComponent<Light>();
            lights[i].type = LightType.Point;
            lights[i].range = 4.5f;
            lights[i].intensity = 0;
        }
    }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0) return;
        timer = 0.25f;
        var player = Game.I.Player.transform.position;
        near.Clear();
        foreach (var block in world.Blocks)
        {
            float distance = (player - block.transform.position).sqrMagnitude;
            if (distance < 14 * 14 && world.Glows(block, out _)) near.Add((distance, block));
        }
        near.Sort(Closest);
        for (int i = 0; i < Count; i++)
        {
            if (i >= near.Count) { lights[i].intensity = 0; continue; }
            world.Glows(near[i].block, out var color);
            // Um pouco acima do bloco, para a luz não ficar presa dentro dele.
            lights[i].transform.position = near[i].block.transform.position + (player - near[i].block.transform.position).normalized * 0.8f;
            lights[i].color = color;
            lights[i].intensity = 1.3f;
        }
    }
}
