using System.Collections.Generic;
using UnityEngine;

// Anatomia e animação dos vermes: cada tipo tem silhueta própria, para ser reconhecido de longe.
public class Creature : MonoBehaviour
{
    Enemy enemy;
    Renderer body;
    Material skin, flash;
    Vector3 size;
    float age, hit, recoil;
    readonly List<(Transform part, float side)> jaws = new List<(Transform, float)>();
    readonly List<Transform> orbit = new List<Transform>();
    Transform sac, mouth;

    public void Build(Enemy owner, Color color, bool armored)
    {
        enemy = owner;
        size = transform.localScale;
        body = GetComponent<Renderer>();
        skin = body.sharedMaterial;
        flash = Game.Paint(Color.white, 1.2f);
        var dark = color * 0.45f;

        if (armored)
        {
            // Placas blindadas e chifres.
            foreach (int s in new[] { -1, 1 })
            {
                Part(PrimitiveType.Cube, new Vector3(s * 0.62f, 0, 0), new Vector3(0.16f, 0.75f, 0.8f), color * 0.8f, 0.1f, Skin.Metal);
                Spike(new Vector3(s * 0.3f, 0.55f, 0.35f), new Vector3(s * 0.4f, 1, 0.6f), 0.55f, new Color(0.8f, 0.82f, 0.9f), 0.1f);
            }
            Part(PrimitiveType.Cube, new Vector3(0, 0.6f, -0.1f), new Vector3(0.6f, 0.16f, 0.7f), color * 0.8f, 0.1f, Skin.Metal);
            Part(PrimitiveType.Cube, new Vector3(0, 0.1f, 0.52f), new Vector3(0.6f, 0.1f, 0.06f), new Color(1f, 0.3f, 0.2f), 1.4f, Skin.Metal);
        }
        else
        {
            body.GetComponent<MeshFilter>().sharedMesh = Models.Rock(Random.Range(0, 6));
            for (int i = 0; i < 5; i++)
            {
                var direction = new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(0.3f, 1f), Random.Range(-1f, 0.2f)).normalized;
                Spike(direction * 0.45f, direction, 0.36f, dark, 0.3f);
            }
            // Olhos, sempre voltados para onde o verme olha.
            foreach (int s in new[] { -1, 1 })
                Part(PrimitiveType.Sphere, new Vector3(0.2f * s, 0.17f, 0.44f), Vector3.one * 0.17f, new Color(1f, 0.95f, 0.5f), 1.6f, Skin.Metal);
        }

        // Mandíbulas que abrem e fecham.
        foreach (int s in new[] { -1, 1 })
        {
            var hinge = new GameObject("Mandíbula").transform;
            hinge.SetParent(transform, false);
            hinge.localPosition = new Vector3(0.24f * s, -0.16f, 0.38f);
            var fang = Spike(new Vector3(-0.03f * s, 0, 0.2f), new Vector3(-0.35f * s, 0, 1), 0.42f, new Color(0.9f, 0.85f, 0.75f), 0.1f);
            fang.SetParent(hinge, false);
            jaws.Add((hinge, s));
        }

        if (enemy.Bomber)
        {
            sac = Part(PrimitiveType.Sphere, new Vector3(0, 0.42f, -0.12f), Vector3.one * 0.62f, new Color(1f, 0.45f, 0.05f), 0.9f, Skin.Rock);
        }
        if (enemy.Spitter)
        {
            mouth = Part(PrimitiveType.Cylinder, new Vector3(0, -0.02f, 0.58f), new Vector3(0.28f, 0.16f, 0.28f), color * 0.8f, 0.3f, Skin.Rock);
            mouth.localRotation = Quaternion.Euler(90, 0, 0);
            Part(PrimitiveType.Sphere, new Vector3(0, -0.02f, 0.76f), Vector3.one * 0.18f, new Color(0.7f, 1f, 0.2f), 1.5f, Skin.Metal);
        }
        if (enemy.Splitter)
            for (int i = 0; i < 2; i++) orbit.Add(Spike(Vector3.zero, Vector3.up, 0.45f, new Color(0.4f, 0.95f, 1f), 1.2f));
        if (enemy.Phantom)
            for (int i = 0; i < 6; i++) orbit.Add(Spike(Vector3.zero, Vector3.up, 0.3f, new Color(0.8f, 0.5f, 1f), 1.3f));

        transform.localScale = size * 0.1f;
    }

    Transform Part(PrimitiveType type, Vector3 position, Vector3 scale, Color color, float glow, Skin material)
    {
        var part = Game.Shape(type, position, scale, color, glow, transform, material);
        Destroy(part.GetComponent<Collider>());
        return part.transform;
    }

    Transform Spike(Vector3 position, Vector3 direction, float length, Color color, float glow)
    {
        var spike = Part(PrimitiveType.Cube, position, new Vector3(length * 0.32f, length, length * 0.32f), color, glow, Skin.Metal);
        spike.localRotation = Quaternion.FromToRotation(Vector3.up, direction.normalized);
        spike.GetComponent<MeshFilter>().sharedMesh = Models.Shard();
        return spike;
    }

    public void Hit() => hit = 0.14f;
    public void Recoil() => recoil = 0.3f;

    void Update()
    {
        if (!enemy || Game.I.MenuOpen) return;
        float dt = Time.deltaTime, t = Time.time + size.x * 7;
        age += dt;
        hit -= dt;
        recoil -= dt;
        float near = Mathf.Clamp01(1 - (Vector3.Distance(transform.position, Game.I.Player.transform.position) - 1) / 6);

        // Nasce crescendo, respira e achata quando leva dano.
        float grow = Mathf.Clamp01(age * 2.5f);
        float breathe = Mathf.Sin(t * 5) * 0.05f;
        float squash = hit > 0 ? 0.25f : 0;
        transform.localScale = new Vector3(size.x * (1 + breathe + squash), size.y * (1 - breathe - squash * 0.5f), size.z * (1 + squash * 0.3f)) * grow;
        body.sharedMaterial = hit > 0 ? flash : skin;

        float bite = 12 + Mathf.Abs(Mathf.Sin(t * (4 + near * 10))) * (14 + near * 34);
        foreach (var (hinge, side) in jaws) hinge.localRotation = Quaternion.Euler(0, side * bite, 0);

        if (sac)
        {
            // O saco incha e pisca cada vez mais rápido perto do jogador.
            float pulse = Mathf.Abs(Mathf.Sin(t * (3 + near * 14)));
            sac.localScale = Vector3.one * (0.55f + pulse * (0.12f + near * 0.3f));
            sac.GetComponent<Renderer>().sharedMaterial = near > 0.5f && pulse > 0.7f
                ? Game.Paint(new Color(1f, 0.95f, 0.6f), 1.8f, Skin.Rock) : Game.Paint(new Color(1f, 0.45f, 0.05f), 0.9f, Skin.Rock);
        }
        if (mouth) mouth.localPosition = new Vector3(0, -0.02f, 0.58f - Mathf.Max(recoil, 0) * 0.6f);
        for (int i = 0; i < orbit.Count; i++)
        {
            float a = t * (enemy.Phantom ? 2.2f : 3.5f) + i * 2 * Mathf.PI / orbit.Count;
            var offset = new Vector3(Mathf.Cos(a), enemy.Phantom ? Mathf.Sin(a * 2 + i) * 0.35f : 0.3f, Mathf.Sin(a));
            orbit[i].localPosition = offset * (enemy.Phantom ? 0.95f : 0.8f);
            orbit[i].localRotation = Quaternion.Euler(a * 90, a * 57, 0);
        }
    }
}

// Explosão em etapas quando um guardião cai.
public class Wreck : MonoBehaviour
{
    float age, next;
    Color color;

    public static void Spawn(Vector3 position, Color color)
    {
        var wreck = new GameObject("Destroços").AddComponent<Wreck>();
        wreck.transform.position = position;
        wreck.color = color;
    }

    void Update()
    {
        age += Time.deltaTime;
        next -= Time.deltaTime;
        if (next <= 0)
        {
            next = 0.14f;
            var point = transform.position + Random.insideUnitSphere * 2.5f;
            Effects.Flash(point, color, 9);
            Effects.Burst(point, age % 0.3f < 0.15f ? color : new Color(1f, 0.85f, 0.4f), 16, 11, 0.34f);
            Game.I.Sound.Break(false);
            Game.I.Player.Shake(0.3f);
        }
        if (age > 2) Destroy(gameObject);
    }
}
