using System.Collections.Generic;
using UnityEngine;

// Flora e formações da mina: cogumelos que brilham, estalactites e cristais gigantes.
// Os cogumelos das grutas curam quando colhidos com o laser.
public static class Flora
{
    public const float Heal = 35;
    static readonly Mesh[] spikes = new Mesh[3];
    static readonly Color[] Glows =
    {
        new Color(0.2f, 0.95f, 0.7f), new Color(1f, 0.6f, 0.2f), new Color(0.3f, 0.65f, 1f), new Color(0.75f, 0.35f, 1f),
        new Color(1f, 0.3f, 0.45f), new Color(0.6f, 1f, 0.25f), new Color(1f, 0.2f, 0.15f), new Color(0.85f, 0.9f, 1f),
    };

    public static Color Glow => Glows[Sector.Index];

    // Cone torto de sete lados, base em y=0 e ponta em y=1. Três variações, feitas uma vez.
    public static Mesh Spike(int variant)
    {
        variant = Mathf.Abs(variant) % spikes.Length;
        if (spikes[variant]) return spikes[variant];
        const int Sides = 7, Rings = 4;
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var triangles = new List<int>();
        for (int r = 0; r <= Rings; r++)
        for (int s = 0; s <= Sides; s++)
        {
            float t = r / (float)Rings, a = s * Mathf.PI * 2 / Sides;
            float bumpy = 1 + Mathf.Sin((s % Sides) * 2.7f + r * 1.9f + variant * 4) * 0.22f;
            float radius = 0.5f * (1 - t) * bumpy;
            float bend = Mathf.Sin(t * 2.2f + variant * 2) * 0.12f * t;
            vertices.Add(new Vector3(Mathf.Cos(a) * radius + bend, t, Mathf.Sin(a) * radius));
            uv.Add(new Vector2(s / (float)Sides, t));
        }
        for (int r = 0; r < Rings; r++)
        for (int s = 0; s < Sides; s++)
        {
            int v = r * (Sides + 1) + s, up = v + Sides + 1;
            triangles.Add(v); triangles.Add(up); triangles.Add(v + 1);
            triangles.Add(v + 1); triangles.Add(up); triangles.Add(up + 1);
        }
        var mesh = new Mesh { name = "Espinho" + variant };
        mesh.vertices = vertices.ToArray();
        mesh.uv = uv.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return spikes[variant] = mesh;
    }

    static GameObject Part(Transform parent, Mesh mesh, Vector3 at, Vector3 scale, Color color, float glow, Skin skin)
    {
        var part = Game.Shape(PrimitiveType.Cube, Vector3.zero, scale, color, glow, parent, skin);
        Object.Destroy(part.GetComponent<Collider>());
        part.GetComponent<MeshFilter>().sharedMesh = mesh;
        part.transform.localPosition = at;
        return part;
    }

    // Pedra pontuda: do teto para baixo (hanging) ou do chão para cima.
    public static GameObject Stone(Transform parent, Vector3 at, float height, bool hanging)
    {
        var color = Color.Lerp(new Color(0.34f, 0.3f, 0.28f), Glow, 0.12f);
        var stone = Part(parent, Spike(Random.Range(0, 3)), at, new Vector3(height * 0.34f, height, height * 0.34f), color, 0, Skin.Rock);
        stone.transform.localRotation = Quaternion.Euler(hanging ? 180 : 0, Random.Range(0, 360f), Random.Range(-7f, 7f));
        return stone;
    }

    // Cristal alto e aceso, em leque.
    public static void Crystal(Transform parent, Vector3 at, float height)
    {
        for (int i = 0; i < 4; i++)
        {
            float tall = height * (i == 0 ? 1 : Random.Range(0.35f, 0.65f));
            var shard = Part(parent, Spike(i), at, new Vector3(tall * 0.24f, tall, tall * 0.24f), Glow, i == 0 ? 0.7f : 1f, Skin.Metal);
            shard.transform.localRotation = Quaternion.Euler(i == 0 ? 6 : Random.Range(20f, 48f), i * 120 + Random.Range(0, 40f), 0);
        }
    }

    // Cogumelo de chapéu luminoso. Devolve a raiz.
    public static Transform Mushroom(Transform parent, Vector3 at, float size)
    {
        var root = new GameObject("Cogumelo").transform;
        root.SetParent(parent, false);
        root.localPosition = at;
        root.localRotation = Quaternion.Euler(Random.Range(-9f, 9f), Random.Range(0, 360f), Random.Range(-9f, 9f));
        Part(root, Spike(0), Vector3.zero, new Vector3(size * 0.28f, size * 1.25f, size * 0.28f), new Color(0.7f, 0.66f, 0.55f), 0.1f, Skin.Floor);
        Part(root, Models.Blob(0), Vector3.up * size * 0.85f, new Vector3(size * 0.9f, size * 0.38f, size * 0.9f), Glow, 0.8f, Skin.Floor);
        for (int i = 0; i < 3; i++)
        {
            var spot = Quaternion.Euler(0, i * 120 + 30, 0) * new Vector3(size * 0.25f, size * 1.02f, 0);
            Part(root, Models.Blob(2), spot, Vector3.one * size * 0.14f, Color.white, 1.1f, Skin.Metal);
        }
        return root;
    }

    // Moitas em volta do poço: a primeira coisa que se vê.
    public static void Surround(Transform parent, float half)
    {
        for (int i = 0; i < 22; i++)
        {
            float a = i * Mathf.PI * 2 / 22 + Random.Range(-0.12f, 0.12f);
            float distance = half + Random.Range(7f, 13f);
            var at = new Vector3(Mathf.Cos(a) * distance, 0, Mathf.Sin(a) * distance);
            if (i % 3 == 0) Crystal(parent, at, Random.Range(1.1f, 2.4f));
            else if (i % 3 == 1) Stone(parent, at, Random.Range(1.2f, 2.6f), false);
            else
                for (int k = 0; k < 3; k++)
                    Mushroom(parent, at + new Vector3(Random.Range(-0.8f, 0.8f), 0, Random.Range(-0.8f, 0.8f)), Random.Range(0.3f, 0.75f));
        }
    }
}

// O cogumelo colhível das grutas. O gatilho deixa o jogador passar por dentro.
public class Glowcap : Breakable
{
    public static Glowcap Create(Transform floor)
    {
        var at = new Vector3(Random.Range(-0.25f, 0.25f), 0.5f, Random.Range(-0.25f, 0.25f));
        var root = Flora.Mushroom(floor, at, 0.55f);
        var body = new GameObject("Chapéu");
        body.transform.SetParent(root, false);
        body.transform.localPosition = Vector3.up * 0.4f;
        var trigger = body.AddComponent<SphereCollider>();
        body.transform.localScale = Vector3.one * 0.84f;
        trigger.isTrigger = true;
        var cap = body.AddComponent<Glowcap>();
        cap.Health = 1;
        return cap;
    }

    public override void Hurt(float damage)
    {
        if (Health <= 0) return;
        var player = Game.I.Player;
        // Com a vida cheia o cogumelo fica guardado para depois.
        if (player.Health >= player.MaxHealth) return;
        Health = 0;
        player.Health = Mathf.Min(player.MaxHealth, player.Health + Flora.Heal);
        Effects.Burst(transform.position, Flora.Glow, 30, 3);
        Effects.Flash(transform.position, Flora.Glow, 5);
        Game.I.Announce($"COGUMELO COLHIDO: +{Flora.Heal} DE VIDA");
        transform.parent.gameObject.SetActive(false);
        Destroy(transform.parent.gameObject);
    }
}
