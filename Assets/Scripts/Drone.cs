using UnityEngine;

// Mini-drone: orbita o jogador e minera o bloco exposto mais próximo.
public class Drone : MonoBehaviour
{
    public int Index;
    float timer;
    LineRenderer beam;

    void Start()
    {
        Game.Shape(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.25f, new Color(0.3f, 1f, 0.6f), 0.8f, transform);
        Destroy(GetComponentInChildren<Collider>());
        beam = gameObject.AddComponent<LineRenderer>();
        beam.sharedMaterial = Game.Beam(new Color(0.3f, 1f, 0.6f));
        beam.widthMultiplier = 0.02f;
        beam.enabled = false;
    }

    void Update()
    {
        if (Game.I.MenuOpen) return;
        float a = Time.time * 1.5f + Index * 2.4f;
        Vector3 goal = Game.I.Player.transform.position + new Vector3(Mathf.Cos(a) * 1.8f, 0.8f, Mathf.Sin(a) * 1.8f);
        transform.position = Vector3.Lerp(transform.position, goal, 6 * Time.deltaTime);

        timer -= Time.deltaTime;
        if (timer > 0.6f) beam.SetPosition(0, transform.position);
        else beam.enabled = false;
        if (timer > 0) return;
        timer = 0.8f / (1 + 0.4f * Research.Level(Research.Swarm));

        Block best = null;
        float bestDistance = 8;
        foreach (var b in Game.I.World.Blocks)
        {
            float d = Vector3.Distance(transform.position, b.transform.position);
            if (d < bestDistance && !Game.I.World.Explosive(b) && !Game.I.World.IsSealed(b.Cell)) { best = b; bestDistance = d; }
        }
        // Enxame Focado: todos no mesmo alvo que você.
        float force = 1;
        var aimed = Game.I.Player.Aimed;
        if (Prototypes.Has(Prototypes.Swarm) && aimed && !Game.I.World.IsSealed(aimed.Cell) && !Game.I.World.Explosive(aimed))
        {
            best = aimed;
            force = 2;
        }
        if (!best) return;
        beam.enabled = true;
        beam.SetPosition(0, transform.position);
        beam.SetPosition(1, best.transform.position);
        Game.I.World.Damage(best, (8 + Game.I.Save.laser * 2) * force * SkillTree.Drones, 0, false);
    }
}
