using System.Collections.Generic;
using UnityEngine;

// Peças próprias de cada guardião e as animações que avisam o que ele vai fazer.
public class BossArt : MonoBehaviour
{
    public float Charging, Slamming;
    Boss boss;
    Transform shell, orb;
    float age, open, raise;
    readonly List<Transform> plates = new List<Transform>(), eyes = new List<Transform>(), crown = new List<Transform>();
    readonly List<(Transform arm, float side)> claws = new List<(Transform, float)>();

    public void Build(Boss owner, Transform spikes, int tier)
    {
        boss = owner;
        shell = spikes;
        var color = Boss.Tints[tier];
        var armor = new Color(0.22f, 0.2f, 0.3f);
        orb = Piece(PrimitiveType.Sphere, transform, Vector3.zero, Vector3.zero, new Color(1f, 0.75f, 0.3f), 2);

        // A partir do segundo: placas orbitando.
        if (tier >= 1)
            for (int i = 0; i < 4; i++)
            {
                var plate = new GameObject("Placa").transform;
                plate.SetParent(transform, false);
                Piece(PrimitiveType.Cube, plate, Vector3.zero, new Vector3(1.1f, 1.5f, 0.22f), armor, 0);
                Piece(PrimitiveType.Cube, plate, new Vector3(0, 0, 0.13f), new Vector3(0.16f, 1.1f, 0.06f), color, 1.3f);
                plates.Add(plate);
            }
        // Terceiro: olhos extras.
        if (tier >= 2)
            for (int i = 0; i < 4; i++)
                eyes.Add(Piece(PrimitiveType.Sphere, transform, Vector3.zero, Vector3.one * 0.32f, new Color(0.4f, 1f, 0.8f), 1.7f));
        // Quarto: garras que se erguem antes do impacto.
        if (tier >= 3)
            foreach (int s in new[] { -1, 1 })
            {
                var arm = new GameObject("Garra").transform;
                arm.SetParent(transform, false);
                arm.localPosition = new Vector3(2.6f * s, -0.3f, 0);
                Piece(PrimitiveType.Cube, arm, new Vector3(0.3f * s, -0.4f, 0), new Vector3(0.45f, 1.5f, 0.45f), armor, 0);
                for (int f = -1; f <= 1; f++)
                {
                    var finger = Piece(PrimitiveType.Cube, arm, new Vector3(0.3f * s + f * 0.22f, -1.5f, 0.2f), new Vector3(0.24f, 0.9f, 0.24f), color, 0.8f);
                    finger.GetComponent<MeshFilter>().sharedMesh = Models.Shard();
                    finger.localRotation = Quaternion.Euler(155, 0, f * 14);
                }
                claws.Add((arm, s));
            }
        // O último usa coroa.
        if (tier >= 4)
            for (int i = 0; i < 9; i++)
            {
                var point = Piece(PrimitiveType.Cube, transform, Vector3.zero, new Vector3(0.32f, i % 2 == 0 ? 1.3f : 0.8f, 0.32f), new Color(1f, 0.85f, 0.35f), 1.2f);
                point.GetComponent<MeshFilter>().sharedMesh = Models.Shard();
                crown.Add(point);
            }
        transform.localScale = Vector3.one * 0.05f;
    }

    static Transform Piece(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Color color, float glow)
    {
        var piece = Game.Shape(type, position, scale, color, glow, parent);
        Object.Destroy(piece.GetComponent<Collider>());
        return piece.transform;
    }

    void Update()
    {
        if (Game.I.MenuOpen) return;
        float dt = Time.deltaTime;
        age += dt;

        // Entrada: cresce girando.
        float grow = Mathf.Clamp01(age / 1.4f);
        transform.localScale = Vector3.one * (grow * grow * (3 - 2 * grow));
        if (age < 1.4f) Game.I.Player.Shake(0.06f);

        // Exposto, a carapaça se abre.
        open = Mathf.MoveTowards(open, boss.Exposed ? 1 : 0, 3 * dt);
        shell.localScale = Vector3.one * (1 + open * 0.55f + Mathf.Sin(age * 3) * 0.03f);

        var toPlayer = (Game.I.Player.transform.position - transform.position).normalized;
        orb.position = transform.position + toPlayer * 1.7f;
        orb.localScale = Vector3.one * Charging * 0.8f;

        for (int i = 0; i < plates.Count; i++)
        {
            float a = age * 0.9f + i * Mathf.PI / 2;
            var direction = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            plates[i].localPosition = direction * (2.3f + open * 1.4f) + Vector3.up * Mathf.Sin(age * 2 + i) * 0.25f;
            plates[i].localRotation = Quaternion.LookRotation(direction);
        }
        for (int i = 0; i < eyes.Count; i++)
        {
            float a = age * 1.7f + i * Mathf.PI / 2;
            eyes[i].localPosition = new Vector3(Mathf.Cos(a) * 1.5f, Mathf.Sin(a * 2) * 0.6f, Mathf.Sin(a) * 1.5f);
        }
        raise = Mathf.MoveTowards(raise, Slamming, 2.5f * dt);
        foreach (var (arm, side) in claws)
        {
            arm.localPosition = new Vector3(2.6f * side, -0.3f + raise * 1.6f + Mathf.Sin(age * 2.2f + side) * 0.15f, 0);
            arm.localRotation = Quaternion.Euler(-raise * 60, 0, side * (10 + raise * 40));
        }
        for (int i = 0; i < crown.Count; i++)
        {
            float a = -age * 0.6f + i * 2 * Mathf.PI / crown.Count;
            crown[i].localPosition = new Vector3(Mathf.Cos(a) * 1.1f, 2.1f + Mathf.Sin(age * 3 + i) * 0.1f, Mathf.Sin(a) * 1.1f);
        }
    }
}
