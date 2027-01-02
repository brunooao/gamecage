using UnityEngine;

// Qualquer coisa que leva tiro e não é bloco, verme nem guardião.
public abstract class Breakable : MonoBehaviour
{
    public float Health;
    public abstract void Hurt(float damage);
}

// Casulo no fundo de uma gruta: solta vermes até ser destruído e guarda um bom prêmio.
public class Nest : Breakable
{
    Vector3Int cell;
    float timer = 3, age, flinch;

    public static Nest Create(Transform parent, Vector3Int cell, Vector3 position)
    {
        var color = new Color(0.75f, 0.12f, 0.22f);
        var body = Game.Shape(PrimitiveType.Sphere, position, new Vector3(0.9f, 1.1f, 0.9f), color, 0.35f, parent);
        body.GetComponent<MeshFilter>().sharedMesh = Models.Blob(1);
        for (int i = 0; i < 6; i++)
        {
            var spot = Quaternion.Euler(0, i * 60, 0) * new Vector3(0.42f, i % 2 == 0 ? 0.12f : -0.18f, 0);
            var egg = Game.Shape(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.24f, new Color(1f, 0.75f, 0.3f), 1.3f, body.transform);
            egg.transform.localPosition = spot;
            Destroy(egg.GetComponent<Collider>());
        }
        var nest = body.AddComponent<Nest>();
        nest.cell = cell;
        nest.Health = 160 * Sector.Current.Hardness;
        return nest;
    }

    void Update()
    {
        if (Game.I.MenuOpen) return;
        age += Time.deltaTime;
        flinch -= Time.deltaTime;
        float beat = 1 + Mathf.Sin(age * 3.5f) * 0.07f - (flinch > 0 ? 0.15f : 0);
        transform.localScale = new Vector3(0.9f * beat, 1.1f / beat, 0.9f * beat);

        // Se cavarem o chão dele, desce.
        var world = Game.I.World;
        var below = cell + new Vector3Int(0, 1, 0);
        if (below.y < World.Depth && !world.Solid(below))
        {
            cell = below;
            transform.position += Vector3.down;
        }

        if (Game.I.Boss || Vector3.Distance(Game.I.Player.transform.position, transform.position) > 14) return;
        timer -= Time.deltaTime;
        if (timer > 0 || Enemy.All.Count >= 6) return;
        timer = 7;
        Spawner.Spawn(transform.position + Vector3.up * 0.8f, Mathf.Clamp(cell.y / World.LayerHeight, 0, 4));
    }

    public override void Hurt(float damage)
    {
        if (Health <= 0) return;
        Health -= damage;
        flinch = 0.1f;
        Game.I.HitMarker();
        if (Health > 0) return;
        var save = Game.I.Save;
        int ore = 60 * Sector.Current.ValueMultiplier * (1 + cell.y / World.LayerHeight);
        save.ore += ore;
        save.coal += 6;
        save.copper += 4;
        string bonus = "";
        if (Sector.Index > 0) { save.alloy += 2; bonus = ", 2 ligas"; }
        Game.I.Announce($"CASULO DESTRUÍDO: +{ore} minério, 6 carvão, 4 cobre{bonus}");
        Effects.Burst(transform.position, new Color(1f, 0.3f, 0.3f), 40, 7);
        Effects.Flash(transform.position, new Color(1f, 0.4f, 0.2f), 8);
        Game.I.Sound.BoomAt(transform.position);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
