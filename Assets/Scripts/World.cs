using System.Collections.Generic;
using UnityEngine;

public class Block : MonoBehaviour
{
    public float Health;
    public int Value;
}

public class World : MonoBehaviour
{
    public const int Size = 14, Depth = 8;
    public readonly List<Block> Blocks = new List<Block>();

    static readonly Color[] Layers =
    {
        new Color(0.40f, 0.26f, 0.15f), // Terra
        new Color(0.35f, 0.37f, 0.42f), // Rocha
        new Color(0.75f, 0.42f, 0.20f), // Cobre
        new Color(0.15f, 0.85f, 0.95f), // Cristal neon
        new Color(0.60f, 0.20f, 0.90f), // Núcleo cósmico
    };

    void Start()
    {
        BuildArena();
        Build();
    }

    void BuildArena()
    {
        var floor = new Color(0.09f, 0.11f, 0.17f);
        float half = Size / 2f;
        // Borda ao redor do poço e fundo.
        foreach (int s in new[] { -1, 1 })
        {
            Game.Shape(PrimitiveType.Cube, new Vector3(s * (half + 6), -0.5f, 0), new Vector3(12, 1, Size + 24), floor, 0, transform);
            Game.Shape(PrimitiveType.Cube, new Vector3(0, -0.5f, s * (half + 6)), new Vector3(Size, 1, 12), floor, 0, transform);
            // Muralhas e painéis para wall run.
            Game.Shape(PrimitiveType.Cube, new Vector3(s * (half + 12), 4, 0), new Vector3(1, 10, Size + 25), floor * 1.5f, 0, transform);
            Game.Shape(PrimitiveType.Cube, new Vector3(0, 4, s * (half + 12)), new Vector3(Size + 25, 10, 1), floor * 1.5f, 0, transform);
            Game.Shape(PrimitiveType.Cube, new Vector3(s * (half + 3), 3, 0), new Vector3(0.5f, 4, 10), new Color(0.1f, 0.5f, 0.8f), 0.4f, transform);
        }
        Game.Shape(PrimitiveType.Cube, new Vector3(0, -Depth - 0.5f, 0), new Vector3(Size, 1, Size), floor, 0, transform);
    }

    public void Build()
    {
        foreach (var b in Blocks) if (b) Destroy(b.gameObject);
        Blocks.Clear();
        for (int y = 0; y < Depth; y++)
        for (int x = 0; x < Size; x++)
        for (int z = 0; z < Size; z++)
        {
            int layer = Mathf.Min(y * Layers.Length / Depth, Layers.Length - 1);
            var pos = new Vector3(x - Size / 2f + 0.5f, -y - 0.5f, z - Size / 2f + 0.5f);
            var color = Layers[layer] * Random.Range(0.85f, 1.1f);
            var block = Game.Shape(PrimitiveType.Cube, pos, Vector3.one * 0.96f, color, layer >= 3 ? 0.5f : 0, transform).AddComponent<Block>();
            block.Health = 20 * (layer + 1) * (1 + Game.I.Save.bossTier * 0.5f);
            block.Value = layer + 1;
            Blocks.Add(block);
        }
    }

    public void Damage(Block block, float amount, float radius)
    {
        Vector3 center = block.transform.position;
        for (int i = Blocks.Count - 1; i >= 0; i--)
        {
            var b = Blocks[i];
            if (b != block && Vector3.Distance(b.transform.position, center) > radius) continue;
            b.Health -= amount;
            if (b.Health > 0) continue;
            Game.I.Save.ore += b.Value;
            if (Game.I.Boss == null) Game.I.Charge = Mathf.Min(1, Game.I.Charge + 0.01f);
            Burst(b.transform.position, b.GetComponent<Renderer>().material.color);
            Blocks.RemoveAt(i);
            Destroy(b.gameObject);
            Game.I.PlayMine();
        }
    }

    public static void Burst(Vector3 pos, Color color, int count = 5)
    {
        for (int i = 0; i < count; i++)
        {
            var p = Game.Shape(PrimitiveType.Cube, pos + Random.insideUnitSphere * 0.3f, Vector3.one * 0.15f, color, 0.6f);
            Destroy(p.GetComponent<Collider>());
            var body = p.AddComponent<Rigidbody>();
            body.linearVelocity = Random.insideUnitSphere * 5 + Vector3.up * 3;
            Destroy(p, 1f);
        }
    }
}
