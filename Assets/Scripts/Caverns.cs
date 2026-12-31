using System.Collections.Generic;
using UnityEngine;

// Grutas fechadas dentro da mina. Só aparecem quando um bloco encostado nelas quebra.
public partial class World
{
    public const int Crystal = 0, Fungus = 1, Lair = 2;

    class Cavern
    {
        public int Kind;
        public readonly List<Vector3Int> Cells = new List<Vector3Int>();
        public bool Open;
    }

    readonly List<Cavern> caverns = new List<Cavern>();
    readonly Dictionary<Vector3Int, Cavern> hollow = new Dictionary<Vector3Int, Cavern>();
    Transform grottoes;

    public int Caverns => caverns.Count;
    public int CavernKind(int i) => caverns[i].Kind;
    public bool CavernOpen(int i) => caverns[i].Open;

    // Um bloco que faz parede com a gruta (usado nos testes).
    public Vector3Int CavernWall(int i)
    {
        foreach (var cell in caverns[i].Cells)
            foreach (var side in Sides)
                if (Get(cell + side) != null) return cell + side;
        return caverns[i].Cells[0];
    }

    void Carve()
    {
        caverns.Clear();
        hollow.Clear();
        if (grottoes) Destroy(grottoes.gameObject);
        grottoes = new GameObject("Grutas").transform;
        grottoes.SetParent(transform, false);
        for (int i = 0; i < 9; i++)
        {
            // Os três tipos se alternam, para toda mina ter ninhos.
            var cavern = new Cavern { Kind = i % 3 };
            var c = new Vector3(Random.Range(4, Size - 4), Random.Range(8, Depth - 4), Random.Range(4, Size - 4));
            var r = new Vector3(Random.Range(2f, 3.4f), Random.Range(1.4f, 2.1f), Random.Range(2f, 3.4f));
            for (int x = -3; x <= 3; x++)
            for (int y = -2; y <= 2; y++)
            for (int z = -3; z <= 3; z++)
            {
                if (x * x / (r.x * r.x) + y * y / (r.y * r.y) + z * z / (r.z * r.z) > 1) continue;
                var p = new Vector3Int((int)c.x + x, (int)c.y + y, (int)c.z + z);
                if (!Inside(p) || hollow.ContainsKey(p)) continue;
                cells[p.x, p.y, p.z] = null;
                hollow[p] = cavern;
                cavern.Cells.Add(p);
            }
            if (cavern.Cells.Count > 0) caverns.Add(cavern);
        }
    }

    void Open(Cavern first)
    {
        var queue = new Queue<Cavern>();
        queue.Enqueue(first);
        while (queue.Count > 0)
        {
            var cavern = queue.Dequeue();
            if (cavern.Open) continue;
            cavern.Open = true;
            foreach (var p in cavern.Cells) hollow.Remove(p);
            foreach (var p in cavern.Cells)
                foreach (var side in Sides)
                {
                    // Grutas encostadas abrem juntas.
                    if (hollow.TryGetValue(p + side, out var next)) queue.Enqueue(next);
                    else Expose(p + side);
                }
            Decorate(cavern);
        }
        string[] names = { "GRUTA DE CRISTAIS", "JARDIM DE FUNGOS", "NINHO DE VERMES: destrua o casulo" };
        Game.I.Announce(names[first.Kind]);
        Game.I.Sound.Sting();
    }

    void Decorate(Cavern cavern)
    {
        var color = cavern.Kind == Crystal ? Color.Lerp(Sector.Current.Fog * 6, new Color(0.45f, 0.75f, 1f), 0.6f)
            : cavern.Kind == Fungus ? new Color(0.25f, 1f, 0.6f) : new Color(1f, 0.2f, 0.3f);
        var middle = Vector3.zero;
        foreach (var p in cavern.Cells) middle += Position(p);
        middle /= cavern.Cells.Count;

        var lamp = new GameObject("Luz da gruta").AddComponent<Light>();
        lamp.transform.SetParent(grottoes, false);
        lamp.transform.position = middle;
        lamp.type = LightType.Point;
        lamp.color = color;
        lamp.range = 8;
        lamp.intensity = 1.4f;

        Vector3Int? seat = null;
        float best = float.MaxValue;
        foreach (var p in cavern.Cells)
        {
            var below = Get(p + new Vector3Int(0, 1, 0));
            var above = Get(p + new Vector3Int(0, -1, 0));
            if (below != null && below.View)
            {
                float distance = (Position(p) - middle).sqrMagnitude;
                if (distance < best) { best = distance; seat = p; }
                // Os enfeites são filhos do bloco: somem junto quando ele quebra.
                if (Random.value < 0.45f) Models.Grow(below.View.transform, cavern.Kind, color, false);
                // Nas grutas de fungos há cogumelos que curam; nas de cristal, cristais gigantes.
                float roll = Random.value;
                var floor = new Vector3(Random.Range(-0.2f, 0.2f), 0.5f, Random.Range(-0.2f, 0.2f));
                if (cavern.Kind == Fungus && roll < 0.22f) Glowcap.Create(below.View.transform);
                else if (cavern.Kind == Crystal && roll < 0.14f) Flora.Crystal(below.View.transform, floor, Random.Range(0.8f, 1.5f));
                else if (roll > 0.88f) Flora.Stone(below.View.transform, floor, Random.Range(0.35f, 0.9f), false);
            }
            if (above != null && above.View)
            {
                if (Random.value < 0.25f) Models.Grow(above.View.transform, cavern.Kind, color, true);
                if (Random.value < 0.35f)
                    Flora.Stone(above.View.transform, new Vector3(Random.Range(-0.3f, 0.3f), -0.5f, Random.Range(-0.3f, 0.3f)), Random.Range(0.4f, 1.1f), true);
            }
        }
        if (cavern.Kind == Lair && seat.HasValue) Nest.Create(grottoes, seat.Value, Position(seat.Value));
    }

    public bool Solid(Vector3Int p) => Get(p) != null;
}
