using UnityEngine;

// Coração da jazida: um depósito gigante e selado em cada setor. Quatro âncoras espalhadas
// pela mina o trancam; rompidas as quatro, ele pode ser minerado. O guardião só vem depois.
public partial class World
{
    public const int Anchors = 4, CoreNeeded = 20;
    static readonly BlockType Anchor = new BlockType("Âncora do selo", new Color(0.25f, 1f, 0.65f), 180, 40, 1.4f) { Anchor = true };
    static readonly BlockType Core = new BlockType("Coração da jazida", new Color(1f, 0.25f, 0.45f), 140, 30, 1.2f) { Core = true };
    readonly Vector3Int[] anchors = new Vector3Int[Anchors];
    Vector3Int core;
    int coreBroken;

    public int AnchorsLeft
    {
        get
        {
            int left = 0;
            foreach (var p in anchors)
                if (Get(p)?.Type == Anchor) left++;
            return left;
        }
    }

    public float HealthOf(Vector3Int p) => Get(p)?.Health ?? 0;
    // 0 = intacto, 1 = quase quebrando.
    public float DamageOf(Vector3Int p) => Get(p) is Cell cell ? 1 - cell.Health / cell.MaxHealth : 0;
    public bool IsGas(Vector3Int p) => Get(p)?.Type.Gas == true;
    bool Sealed(Cell cell) => cell.Type.Core && AnchorsLeft > 0;
    public bool IsSealed(Vector3Int p) => Get(p) is Cell cell && Sealed(cell);

    void PlaceHeart()
    {
        coreBroken = 0;
        for (int i = 0; i < Anchors; i++) anchors[i] = new Vector3Int(-1, -1, -1);
        if (Game.I.Save.heart) return;
        int depth = Mathf.Min(8 + Sector.Index * 6, Depth - 5);
        do core = new Vector3Int(Random.Range(2, Size - 2), depth, Random.Range(2, Size - 2));
        while (!Free(core, 1));
        for (int x = -1; x <= 1; x++)
        for (int y = -1; y <= 1; y++)
        for (int z = -1; z <= 1; z++)
            Put(core + new Vector3Int(x, y, z), Core);
        // Uma âncora em cada quadrante: é preciso cavar a mina toda, não um canto só.
        for (int i = 0; i < Anchors; i++)
        {
            Vector3Int p;
            do p = new Vector3Int((i % 2) * Size / 2 + Random.Range(0, Size / 2),
                Mathf.Clamp(depth + Random.Range(-6, 5), 3, Depth - 1),
                (i / 2) * Size / 2 + Random.Range(0, Size / 2));
            while (!Free(p, 0) || Get(p)?.Type == Core);
            anchors[i] = p;
            Put(p, Anchor);
        }
    }

    // Sem vazio, arca ou relíquia no lugar.
    bool Free(Vector3Int center, int reach)
    {
        for (int x = -reach; x <= reach; x++)
        for (int y = -reach; y <= reach; y++)
        for (int z = -reach; z <= reach; z++)
        {
            var p = center + new Vector3Int(x, y, z);
            var cell = Get(p);
            if (hollow.ContainsKey(p) || cell == null || cell.Type.Treasure || cell.Type.Relic >= 0) return false;
        }
        return true;
    }

    void Put(Vector3Int p, BlockType type)
    {
        float health = type.Health * Sector.Current.Hardness;
        cells[p.x, p.y, p.z] = new Cell { Type = type, Health = health, MaxHealth = health };
    }

    public void AnchorBroken()
    {
        int left = AnchorsLeft;
        Game.I.Announce(left > 0 ? $"ÂNCORA ROMPIDA: FALTAM {left}" : "O CORAÇÃO DA JAZIDA SE ABRIU");
        Game.I.Sound.Sting();
    }

    public void CoreBroken()
    {
        if (Game.I.Save.heart || ++coreBroken < CoreNeeded) return;
        Game.I.Save.heart = true;
        Game.I.Announce("CORAÇÃO DA JAZIDA COLHIDO");
        Game.I.Sound.Sting();
    }

    public int CoreProgress => coreBroken;

    // Próximo ponto do objetivo: a âncora mais perto, depois o coração.
    public Vector3? HeartTarget(Vector3 from)
    {
        if (Game.I.Save.heart) return null;
        Vector3? best = null;
        float near = float.MaxValue;
        void Consider(Vector3Int p, BlockType type)
        {
            if (Get(p)?.Type != type) return;
            float distance = (Position(p) - from).sqrMagnitude;
            if (distance < near) { near = distance; best = Position(p); }
        }
        foreach (var p in anchors) Consider(p, Anchor);
        if (best != null) return best;
        for (int x = -1; x <= 1; x++)
        for (int y = -1; y <= 1; y++)
        for (int z = -1; z <= 1; z++)
            Consider(core + new Vector3Int(x, y, z), Core);
        return best;
    }
}
