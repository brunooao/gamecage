using System.Collections.Generic;
using UnityEngine;

public class Block : MonoBehaviour
{
    public Vector3Int Cell;
}

public class BlockType
{
    public string Name;
    public Color Color;
    public float Health, Glow;
    public int Value;
    public bool Ore, Gas, Lava, Treasure, Anchor, Core, Geode;
    public bool Artifact; // o segredo no fundo de cada setor
    public int Blast; // 1 = pólvora (esfera), 2 = prisma (raios nas seis direções)
    public const int Powder = 1, Prism = 2;
    public int Relic = -1; // qual bônus guarda, se for uma relíquia

    public BlockType(string name, Color color, float health, int value, float glow = 0, bool ore = false, bool gas = false)
    {
        Name = name; Color = color; Health = health; Value = value; Glow = glow; Ore = ore; Gas = gas;
    }
}

// A mina inteira existe como dados; só os blocos expostos viram objetos na cena.
public partial class World : MonoBehaviour
{
    public const int Size = 24, Depth = 50, LayerHeight = 10;
    public readonly HashSet<Block> Blocks = new HashSet<Block>(); // conjunto: remover é imediato

    static readonly BlockType[] Rocks =
    {
        new BlockType("Terra", new Color(0.36f, 0.24f, 0.15f), 20, 1),
        new BlockType("Rocha", new Color(0.30f, 0.32f, 0.37f), 45, 1),
        new BlockType("Basalto", new Color(0.18f, 0.18f, 0.24f), 80, 2),
        new BlockType("Geodo", new Color(0.10f, 0.25f, 0.30f), 130, 2),
        new BlockType("Manto", new Color(0.28f, 0.08f, 0.12f), 200, 3),
    };
    public static readonly BlockType Keg = new BlockType("Pólvora (explode em volta)", new Color(1f, 0.2f, 0.05f), 35, 2, 0.8f) { Blast = BlockType.Powder };
    public static readonly BlockType Mirror = new BlockType("Prisma (corta em seis direções)", new Color(0.95f, 0.75f, 1f), 70, 3, 0.9f) { Blast = BlockType.Prism };
    public const int PrismReach = 6;
    static readonly BlockType Idol = new BlockType("Artefato do fundo", new Color(1f, 0.88f, 0.35f), 220, 0, 1.5f) { Artifact = true };
    static readonly BlockType[] Ores =
    {
        new BlockType("Carvão", new Color(0.05f, 0.05f, 0.05f), 30, 4, 0, true),
        new BlockType("Cobre", new Color(0.90f, 0.45f, 0.15f), 60, 9, 0.3f, true),
        new BlockType("Ouro", new Color(1f, 0.82f, 0.15f), 100, 18, 0.5f, true),
        new BlockType("Cristal neon", new Color(0.15f, 0.9f, 1f), 160, 35, 0.9f, true),
        new BlockType("Núcleo cósmico", new Color(0.75f, 0.2f, 1f), 260, 80, 1.2f, true),
        // Os três últimos só aparecem como objetivo dos setores finais, no fundo da mina.
        new BlockType("Ferro estelar", new Color(0.65f, 0.8f, 1f), 260, 90, 0.8f, true),
        new BlockType("Rubi vivo", new Color(1f, 0.08f, 0.2f), 260, 100, 1.1f, true),
        new BlockType("Matéria primordial", new Color(1f, 0.95f, 0.85f), 260, 120, 1.4f, true),
    };
    static readonly BlockType Gas = new BlockType("Gás", new Color(0.45f, 0.9f, 0.1f), 10, 0, 0.6f, false, true);
    // Blocos próprios de setor.
    static readonly BlockType Obsidian = new BlockType("Obsidiana", new Color(0.12f, 0.05f, 0.2f), 300, 15, 0.1f);
    static readonly BlockType Unstable = new BlockType("Cristal instável", new Color(1f, 0.3f, 0.8f), 60, 25, 1f, false, true);
    static readonly BlockType Lava = new BlockType("Lava", new Color(1f, 0.3f, 0.02f), 90, 0, 1.6f) { Lava = true };
    float lavaTimer;
    static readonly BlockType[] RelicBlocks =
    {
        new BlockType(Relics.Names[0], Relics.Colors[0], 220, 100, 1.5f) { Relic = 0 },
        new BlockType(Relics.Names[1], Relics.Colors[1], 220, 100, 1.5f) { Relic = 1 },
        new BlockType(Relics.Names[2], Relics.Colors[2], 220, 100, 1.5f) { Relic = 2 },
    };
    static readonly BlockType Chest = new BlockType("Arca de cristal", new Color(1f, 0.95f, 0.7f), 160, 60, 1.4f, true) { Treasure = true };
    static readonly Vector3Int[] Sides =
    {
        Vector3Int.left, Vector3Int.right, Vector3Int.up, Vector3Int.down,
        new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1),
    };

    class Cell
    {
        public BlockType Type;
        public float Health, MaxHealth;
        public Block View;
    }

    Cell[,,] cells;
    readonly Dictionary<(BlockType, int), Material> materials = new Dictionary<(BlockType, int), Material>();

    void Start()
    {
        BuildArena();
        Build();
        gameObject.AddComponent<OreGlow>();
    }

    // Encostar em lava queima.
    void Update()
    {
        if (Game.I.MenuOpen) return;
        lavaTimer -= Time.deltaTime;
        if (lavaTimer > 0) return;
        lavaTimer = 0.5f;
        var player = Game.I.Player.transform.position;
        foreach (var block in Blocks)
        {
            var cell = Get(block.Cell);
            if (cell == null || !cell.Type.Lava || Vector3.Distance(player, block.transform.position) > 1.6f) continue;
            Game.I.Player.Hurt(12);
            return;
        }
    }

    void BuildArena()
    {
        var floor = new Color(0.16f, 0.19f, 0.27f);
        float half = Size / 2f;
        foreach (int s in new[] { -1, 1 })
        {
            // Borda, muralhas e painéis para wall run.
            Slab(new Vector3(s * (half + 6), -0.5f, 0), new Vector3(12, 1, Size + 24), floor);
            Slab(new Vector3(0, -0.5f, s * (half + 6)), new Vector3(Size, 1, 12), floor);
            // Cada muralha tem um portão no meio, que leva a um distrito.
            float length = (Size + 25 - Districts.Gate) / 2, middle = (Districts.Gate + length) / 2;
            foreach (int half_ in new[] { -1, 1 })
            {
                Slab(new Vector3(s * (half + 12), 4, half_ * middle), new Vector3(1, 10, length), floor * 1.3f);
                Slab(new Vector3(half_ * middle, 4, s * (half + 12)), new Vector3(length, 10, 1), floor * 1.3f);
            }
            // Painel de wall run: chapa escura com trilhos de luz.
            Game.Shape(PrimitiveType.Cube, new Vector3(s * (half + 3), 3, 0), new Vector3(0.5f, 4, 10), new Color(0.2f, 0.25f, 0.36f), 0, transform);
            var light = new Color(0.2f, 0.75f, 1f);
            foreach (float y in new[] { 1.15f, 2.4f, 4.85f })
                Object.Destroy(Game.Shape(PrimitiveType.Cube, new Vector3(s * (half + 3), y, 0), new Vector3(0.56f, 0.07f, 9.6f), light, 0.9f, transform).GetComponent<Collider>());
            foreach (float z in new[] { -5.05f, 5.05f })
                Object.Destroy(Game.Shape(PrimitiveType.Cube, new Vector3(s * (half + 3), 3, z), new Vector3(0.62f, 4.1f, 0.16f), light * 0.6f, 0.4f, transform).GetComponent<Collider>());
            // Paredes do poço.
            var wallY = -(Depth + 1) / 2f;
            var deep = new Color(0.14f, 0.13f, 0.16f);
            Game.Shape(PrimitiveType.Cube, new Vector3(s * (half + 0.5f), wallY, 0), new Vector3(1, Depth - 1, Size + 2), deep, 0, transform, Skin.Rock);
            Game.Shape(PrimitiveType.Cube, new Vector3(0, wallY, s * (half + 0.5f)), new Vector3(Size, Depth - 1, 1), deep, 0, transform, Skin.Rock);
        }
        Game.Shape(PrimitiveType.Cube, new Vector3(0, -Depth - 0.5f, 0), new Vector3(Size + 2, 1, Size + 2), floor, 0, transform, Skin.Rock);
        Scenery.Build(transform, half);
    }

    void Slab(Vector3 position, Vector3 size, Color color) =>
        Game.Shape(PrimitiveType.Cube, position, size, color, 0, transform, Skin.Floor);

    public void Build()
    {
        foreach (var b in Blocks) if (b) Destroy(b.gameObject);
        Blocks.Clear();
        cells = new Cell[Size, Depth, Size];
        Resonating = null;
        Resonance = 0;
        float tier = Sector.Current.Hardness;
        RenderSettings.fogColor = Sector.Current.Fog;
        if (Camera.main) Camera.main.backgroundColor = Sector.Current.Fog;
        Scenery.Tint(Sector.Current.Fog);
        for (int x = 0; x < Size; x++)
        for (int y = 0; y < Depth; y++)
        for (int z = 0; z < Size; z++)
        {
            int layer = y / LayerHeight;
            var type = y > 3 && Random.value < 0.025f ? Gas : Rocks[layer];
            // Basalto: obsidiana. Geodo: cristais que explodem. Manto e Núcleo: lava.
            var special = Sector.Index == 1 ? Obsidian : Sector.Index == 2 ? Unstable : Sector.Index >= 3 ? Lava : null;
            if (special != null && y > 2 && Random.value < (special == Unstable ? 0.025f : 0.04f)) type = special;
            // Blocos especiais: raros, e mudam o caminho de quem está cavando.
            float luck = Random.value;
            if (y > 2 && luck < 0.004f * SkillTree.Luck) type = Keg;
            else if (y > 5 && luck < 0.0065f * SkillTree.Luck && luck >= 0.004f * SkillTree.Luck) type = Mirror;
            cells[x, y, z] = new Cell { Type = type, Health = type.Health * tier, MaxHealth = type.Health * tier };
        }
        // Veios: passeios aleatórios do minério de cada camada (e, raro, o da camada de baixo).
        for (int v = 0; v < 650; v++)
        {
            var p = new Vector3Int(Random.Range(0, Size), Random.Range(0, Depth), Random.Range(0, Size));
            int layer = p.y / LayerHeight;
            if (Random.value < 0.1f) layer = Mathf.Min(layer + 1, Rocks.Length - 1);
            var ore = Ores[layer];
            for (int n = Random.Range(3, 9); n > 0; n--)
            {
                if (Inside(p)) cells[p.x, p.y, p.z] = new Cell { Type = ore, Health = ore.Health * tier, MaxHealth = ore.Health * tier };
                p += Sides[Random.Range(0, Sides.Length)];
            }
        }
        // Abre os vazios antes de garantir objetivo, arcas e relíquias, para não perdê-los.
        Carve();
        // Garante, com folga, o minério do objetivo na camada do setor. Sem isso,
        // a cota dos setores fundos não cabia numa mina só.
        var goal = Ores[Sector.Index];
        int have = 0;
        foreach (var cell in cells)
            if (cell != null && cell.Type == goal) have++;
        while (have < Sector.Current.Quota * 13 / 10)
        {
            var p = new Vector3Int(Random.Range(0, Size), Mathf.Min(Sector.Index, Rocks.Length - 1) * LayerHeight + Random.Range(0, LayerHeight), Random.Range(0, Size));
            for (int n = Random.Range(3, 9); n > 0; n--)
            {
                if (Inside(p) && cells[p.x, p.y, p.z] != null && cells[p.x, p.y, p.z].Type != goal)
                {
                    cells[p.x, p.y, p.z] = new Cell { Type = goal, Health = goal.Health * tier, MaxHealth = goal.Health * tier };
                    have++;
                }
                p += Sides[Random.Range(0, Sides.Length)];
            }
        }
        // Poucas arcas por mina, longe da superfície: valem a exploração (e o scanner).
        for (int i = 0; i < 14; i++)
        {
            var p = new Vector3Int(Random.Range(0, Size), Random.Range(6, Depth), Random.Range(0, Size));
            if (hollow.ContainsKey(p)) { i--; continue; }
            cells[p.x, p.y, p.z] = new Cell { Type = Chest, Health = Chest.Health * tier, MaxHealth = Chest.Health * tier };
        }
        // Relíquias que ainda faltam neste setor, cada uma numa faixa de profundidade.
        for (int k = 0; k < Relics.PerSector; k++)
        {
            if (Relics.Has(Sector.Index, k)) continue;
            var p = new Vector3Int(Random.Range(0, Size), 12 + k * 13 + Random.Range(0, 10), Random.Range(0, Size));
            while (hollow.ContainsKey(p)) p = new Vector3Int(Random.Range(0, Size), 12 + k * 13 + Random.Range(0, 10), Random.Range(0, Size));
            cells[p.x, p.y, p.z] = new Cell { Type = RelicBlocks[k], Health = RelicBlocks[k].Health * tier, MaxHealth = RelicBlocks[k].Health * tier };
        }
        PlaceHeart();
        PlaceGeodes();
        PlaceArtifact(tier);
        for (int x = 0; x < Size; x++)
        for (int y = 0; y < Depth; y++)
        for (int z = 0; z < Size; z++)
            if (cells[x, y, z] is Cell hard)
                hard.Health = hard.MaxHealth *= Progression.Toughness(y);
        Total = 0;
        Dug = 0;
        foreach (var cell in cells)
            if (cell != null) Total++;
        for (int x = 0; x < Size; x++)
        for (int z = 0; z < Size; z++)
            Expose(new Vector3Int(x, 0, z));
    }

    public static int ArtifactBit => 1 << Mathf.Min(30, Sector.Index + Sector.Endless);

    void PlaceArtifact(float tier)
    {
        if ((Game.I.Save.artifacts & ArtifactBit) != 0) return;
        var p = new Vector3Int(Random.Range(2, Size - 2), Depth - 1 - Random.Range(0, 3), Random.Range(2, Size - 2));
        while (hollow.ContainsKey(p) || cells[p.x, p.y, p.z]?.Type.Core == true || cells[p.x, p.y, p.z]?.Type.Anchor == true)
            p = new Vector3Int(Random.Range(2, Size - 2), Depth - 1 - Random.Range(0, 3), Random.Range(2, Size - 2));
        cells[p.x, p.y, p.z] = new Cell { Type = Idol, Health = Idol.Health * tier, MaxHealth = Idol.Health * tier };
    }

    public static bool Inside(Vector3Int p) => p.x >= 0 && p.x < Size && p.y >= 0 && p.y < Depth && p.z >= 0 && p.z < Size;

    Cell Get(Vector3Int p) => Inside(p) ? cells[p.x, p.y, p.z] : null;

    static Vector3 Position(Vector3Int p) => new Vector3(p.x - Size / 2f + 0.5f, -p.y - 0.5f, p.z - Size / 2f + 0.5f);
    public static Vector3 CellPosition(Vector3Int p) => Position(p);
    public static Vector3Int CellAt(Vector3 position) => new Vector3Int(Mathf.FloorToInt(position.x + Size / 2f), Mathf.FloorToInt(-position.y), Mathf.FloorToInt(position.z + Size / 2f));
    public bool Has(Vector3Int p) => Get(p) != null && Get(p).Health > 0;

    void Expose(Vector3Int p)
    {
        var cell = Get(p);
        if (cell == null || cell.View) return;
        var key = (cell.Type, p.y / LayerHeight);
        if (!materials.TryGetValue(key, out var material))
        {
            // Minério é rocha tingida: quem brilha são os cristais, senão vira um quadrado de neon.
            var type = cell.Type;
            var color = type.Color;
            float glow = type.Glow;
            if (type.Ore && !type.Treasure)
            {
                var rock = Rocks[Mathf.Clamp(p.y / LayerHeight, 0, Rocks.Length - 1)].Color;
                color = Color.Lerp(rock, type.Color, 0.28f);
                glow = type.Glow * 0.04f;
            }
            else if (!type.Lava && glow > 0.3f)
            {
                color = type.Color * 0.6f;
                glow = 0.22f;
            }
            else if (type.Lava) glow = 0.9f;
            material = Models.Surface(color, glow, Skin.Rock);
            material.SetFloat("_Edge", 1);
            material.SetFloat("_Local", 0);
            if (type.Lava) material.SetFloat("_Flow", 1);
            materials[key] = material;
        }
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Position(p);
        go.transform.localScale = Vector3.one * 0.96f;
        go.GetComponent<Renderer>().sharedMaterial = material;
        // A colisão continua sendo a caixa; só o desenho vira pedra.
        go.GetComponent<MeshFilter>().sharedMesh = Models.Rock(p.x * 7 + p.y * 13 + p.z * 3);
        if (cell.Type.Relic >= 0 || cell.Type.Anchor) Models.Relic(go.transform, cell.Type.Color);
        else if (cell.Type.Treasure) Models.Chest(go.transform);
        else if (cell.Type.Ore || cell.Type.Core || cell.Type.Geode) Models.Crystals(go.transform, cell.Type.Color, cell.Type.Glow);
        cell.View = go.AddComponent<Block>();
        cell.View.Cell = p;
        Blocks.Add(cell.View);
    }

    // Retorna o nome do bloco mirado e quanto resta dele.
    public string Describe(Block block)
    {
        var cell = Get(block.Cell);
        if (cell == null) return "";
        if (Sealed(cell)) return $"{cell.Type.Name}  SELADO: rompa as {AnchorsLeft} âncoras";
        return $"{cell.Type.Name}  {Mathf.CeilToInt(100 * cell.Health / cell.MaxHealth)}%";
    }

    // Blocos que emitem luz (minérios, gás, lava).
    public bool Glows(Block block, out Color color)
    {
        var cell = block ? Get(block.Cell) : null;
        color = cell != null ? cell.Type.Color : Color.white;
        return cell != null && cell.Type.Glow >= 0.3f;
    }

    // Gás e cristal instável: explodem ao quebrar.
    public bool Explosive(Block block)
    {
        var cell = Get(block.Cell);
        return cell != null && cell.Type.Gas;
    }

    // Escavadeira: fere o bloco mais alto da área 3x3 abaixo do ponto. Trabalha direto
    // nos dados, então nada na frente (jogador, outra máquina) a atrapalha.
    public bool Dig(Vector3 origin, float amount, out Vector3 target)
    {
        int cx = Mathf.FloorToInt(origin.x + Size / 2f), cz = Mathf.FloorToInt(origin.z + Size / 2f);
        var best = new Vector3Int(0, Depth, 0);
        for (int x = cx - 1; x <= cx + 1; x++)
        for (int z = cz - 1; z <= cz + 1; z++)
        for (int y = 0; y < best.y; y++)
        {
            var cell = Get(new Vector3Int(x, y, z));
            if (cell == null || Sealed(cell)) continue;
            best = new Vector3Int(x, y, z);
            break;
        }
        target = Position(best);
        if (best.y == Depth) return false;
        DamageAt(best, amount, 0, false);
        return true;
    }

    public void Damage(Block block, float amount, float radius, bool byPlayer = true, float splash = 1) => DamageAt(block.Cell, amount, radius, byPlayer, splash);

    // splash: fração do dano que chega aos blocos em volta do centro.
    // Ressonância: o mesmo minério várias vezes seguidas faz o filão inteiro desabar.
    public const int ResonanceGoal = 8, ResonanceReach = 6;
    // O bloco sendo pago caiu pela ressonância: rende minério, mas não adianta a cota do guardião.
    public bool Echoing { get; private set; }
    public int Total { get; private set; } // blocos da mina recém-aberta
    public int Dug { get; private set; }
    public BlockType Resonating { get; private set; }
    public int Resonance { get; private set; }
    public static int Goal => ResonanceGoal - SkillTree.ResonanceCut;

    bool Resonate(Vector3Int from, BlockType type, Queue<Vector3Int> broken, HashSet<Vector3Int> echoed)
    {
        if (type != Resonating) { Resonating = type; Resonance = 0; }
        if (++Resonance < Goal) return false;

        // Segue o filão de vizinho em vizinho, só pelo mesmo minério.
        var open = new Queue<Vector3Int>();
        open.Enqueue(from);
        int found = 0;
        int reach = ResonanceReach + SkillTree.ResonanceReach;
        while (open.Count > 0 && found < reach)
        {
            var p = open.Dequeue();
            foreach (var side in Sides)
            {
                var next = p + side;
                var cell = Get(next);
                if (found >= reach || cell == null || cell.Health <= 0 || cell.Type != type || Sealed(cell)) continue;
                echoed.Add(next);
                Hit(next, cell.Health, broken);
                Spectacle.Bolt(Position(p), Position(next));
                open.Enqueue(next);
                found++;
            }
        }
        // Sem vizinhos para levar junto, a carga fica guardada para o próximo veio.
        if (found == 0) { Resonance = Goal - 1; return false; }
        Resonance = 0;
        return true;
    }

    public void DamageAt(Vector3Int center, float amount, float radius, bool byPlayer, float splash = 1)
    {
        var broken = new Queue<Vector3Int>();
        int arcs = byPlayer && Prototypes.Has(Prototypes.Arc) ? 3 : 0;
        var echoed = new HashSet<Vector3Int>(); // caídos pela ressonância: não carregam a próxima
        amount *= Progression.Mining * (byPlayer ? 1 : Progression.Automation);
        int r = Mathf.CeilToInt(radius);
        for (int x = -r; x <= r; x++)
        for (int y = -r; y <= r; y++)
        for (int z = -r; z <= r; z++)
        {
            var offset = new Vector3Int(x, y, z);
            if (offset != Vector3Int.zero && offset.magnitude > radius) continue;
            Hit(center + offset, offset == Vector3Int.zero ? amount : amount * splash, broken);
        }

        while (broken.Count > 0)
        {
            var p = broken.Dequeue();
            var cell = Get(p);
            if (cell == null) continue;
            cells[p.x, p.y, p.z] = null;
            Dug++;
            if (cell.View)
            {
                Blocks.Remove(cell.View);
                Destroy(cell.View.gameObject);
                Burst(Position(p), cell.Type.Color, cell.Type.Ore ? 10 : 4);
                if (cell.Type.Ore) Effects.Flash(Position(p), cell.Type.Color, 2.5f);
            }
            Echoing = echoed.Contains(p);
            Game.I.Reward(cell.Type, byPlayer, Position(p));
            Echoing = false;
            if (byPlayer && cell.Type.Ore && !cell.Type.Treasure && !echoed.Contains(p) && Resonate(p, cell.Type, broken, echoed))
                Game.I.Announce("RESSONÂNCIA: O FILÃO DESABOU");
            if (arcs > 0 && cell.Type.Ore && !cell.Type.Treasure && Zap(p, broken)) arcs--;
            foreach (var side in Sides)
            {
                if (hollow.TryGetValue(p + side, out var cavern)) Open(cavern);
                else Expose(p + side);
            }

            if (cell.Type.Gas)
            {
                // Só os 26 vizinhos: com um raio maior, um gás acendia outro e a mina inteira ia junto.
                for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                for (int z = -1; z <= 1; z++)
                {
                    var near = p + new Vector3Int(x, y, z);
                    // Só quem encosta de face acende junto: pela quina, a cadeia varria a mina.
                    if (Mathf.Abs(x) + Mathf.Abs(y) + Mathf.Abs(z) > 1 && Get(near)?.Type.Gas == true) continue;
                    Hit(near, 100 * Sector.Current.Hardness, broken);
                }
                Burst(Position(p), cell.Type.Color, 30);
                Game.I.Sound.BoomAt(Position(p));
                Effects.Flash(Position(p), cell.Type.Color, 6);
                Game.I.Player.Shake(0.3f);
                if (Vector3.Distance(Game.I.Player.transform.position, Position(p)) < 3.5f) Game.I.Player.Hurt(30);
            }
            if (cell.Type.Blast > 0) Detonate(p, cell.Type, broken, echoed);
            // Reação em cadeia: o veio inteiro racha junto.
            if (cell.Type.Ore && byPlayer)
                foreach (var side in Sides)
                {
                    var next = Get(p + side);
                    if (next != null && next.Type == cell.Type) Hit(p + side, next.MaxHealth * (Modules.Has(Modules.Unstable) ? 1.1f : 0.6f), broken);
                }
        }
    }

    bool sparing; // a Nova não acende gás: a arma não pode explodir na própria mão

    public void Nova(Vector3Int center, float damage)
    {
        sparing = true;
        DamageAt(center, damage, 2.5f, true);
        sparing = false;
    }

    // Arco Voltaico: salta para o minério mais perto, mesmo escondido atrás da rocha.
    bool Zap(Vector3Int from, Queue<Vector3Int> broken)
    {
        var best = from;
        int near = int.MaxValue;
        for (int x = -3; x <= 3; x++)
        for (int y = -3; y <= 3; y++)
        for (int z = -3; z <= 3; z++)
        {
            var cell = Get(from + new Vector3Int(x, y, z));
            if (cell == null || cell.Health <= 0 || !cell.Type.Ore || cell.Type.Treasure) continue;
            int distance = x * x + y * y + z * z;
            if (distance < near) { near = distance; best = from + new Vector3Int(x, y, z); }
        }
        if (near == int.MaxValue) return false;
        Effects.Flash(Position(best), new Color(0.5f, 0.8f, 1f), 3);
        Spectacle.Bolt(Position(from), Position(best));
        Hit(best, Get(best).Health, broken);
        return true;
    }

    // Pólvora e prisma derrubam rocha e minério, mas poupam o que precisa ser minerado à mão.
    void Detonate(Vector3Int p, BlockType type, Queue<Vector3Int> broken, HashSet<Vector3Int> echoed)
    {
        if (type.Blast == BlockType.Powder)
        {
            int area = SkillTree.BlastArea, span = (int)System.Math.Sqrt(area);
            for (int x = -span; x <= span; x++)
            for (int y = -span; y <= span; y++)
            for (int z = -span; z <= span; z++)
                if (x * x + y * y + z * z <= area) Shatter(p + new Vector3Int(x, y, z), broken, echoed);
            if (Vector3.Distance(Game.I.Player.transform.position, Position(p)) < 2.5f) Game.I.Player.Hurt(15 * SkillTree.OwnBlast);
        }
        else
            foreach (var side in Sides)
            {
                var at = p;
                for (int n = 0; n < PrismReach + SkillTree.PrismReach; n++)
                {
                    at += side;
                    Shatter(at, broken, echoed);
                }
                Spectacle.Bolt(Position(p), Position(at));
            }
        Burst(Position(p), type.Color, 40);
        Effects.Flash(Position(p), type.Color, 7);
        Game.I.Sound.BoomAt(Position(p));
        Game.I.Player.Shake(0.25f);
    }

    void Shatter(Vector3Int p, Queue<Vector3Int> broken, HashSet<Vector3Int> echoed)
    {
        var cell = Get(p);
        if (cell == null || cell.Health <= 0 || cell.Type.Anchor || cell.Type.Core || cell.Type.Treasure || cell.Type.Relic >= 0 || cell.Type.Gas || cell.Type.Artifact) return;
        // O que cai assim rende minério, mas não adianta a cota nem carrega a ressonância.
        echoed.Add(p);
        Hit(p, cell.Health, broken);
        if (cell.Health > 0) echoed.Remove(p);
    }

    void Hit(Vector3Int p, float amount, Queue<Vector3Int> broken)
    {
        var cell = Get(p);
        if (cell == null || cell.Health <= 0 || Sealed(cell) || (sparing && cell.Type.Gas)) return;
        cell.Health -= amount;
        if (cell.Health <= 0) broken.Enqueue(p);
        else if (cell.View) cell.View.transform.localScale = Vector3.one * Mathf.Lerp(0.7f, 0.96f, cell.Health / cell.MaxHealth);
    }

    // Minérios ao redor, inclusive os escondidos (usado pelo scanner).
    public List<(Vector3 position, BlockType type)> OresNear(Vector3 origin, float radius)
    {
        var found = new List<(Vector3, BlockType)>();
        for (int x = 0; x < Size; x++)
        for (int y = 0; y < Depth; y++)
        for (int z = 0; z < Size; z++)
        {
            var cell = cells[x, y, z];
            if (cell == null || !(cell.Type.Ore || cell.Type.Gas || cell.Type.Relic >= 0 || cell.Type.Anchor || cell.Type.Core || cell.Type.Geode || cell.Type.Blast > 0 || cell.Type.Artifact)) continue;
            var position = Position(new Vector3Int(x, y, z));
            if (Vector3.Distance(origin, position) < radius) found.Add((position, cell.Type));
        }
        return found;
    }

    public static void Burst(Vector3 pos, Color color, int count = 5) => Effects.Burst(pos, color, count);
}
