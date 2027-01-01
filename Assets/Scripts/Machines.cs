using UnityEngine;

[System.Serializable]
public class MachineData
{
    public int kind; // 0 = perfuratriz, 1 = torre, 2 = gerador, 3 = refinaria, 4 = esteira, 5 = escavadeira, 6 = extrator, 7 = fundição, 8 = tatu
    public int direction; // para onde a esteira leva (0 a 3)
    public int lane; // Tatu: lado para onde avançam as faixas
    public int level; // melhorias compradas (0 a 2)
    public int part, turn; // peça de esteira (ver Factory) e a vez do divisor
    public int spent; // minério gasto em melhorias, devolvido ao recolher
    public Vector3 position;
}

// O gerador queima carvão e dobra o ritmo das máquinas ao redor.
// Perfuratriz cava para baixo; torre atira em inimigos. Ambas descem se o chão sumir.
public partial class Machine : MonoBehaviour
{
    public const int Drill = 0, Turret = 1, Generator = 2, Refinery = 3, Belt = 4, Excavator = 5, Extractor = 6, Foundry = 7, Borer = 8;
    readonly Transform[] arrows = new Transform[3];
    public const int MaxLevel = 2;
    // 0 = sem limite. A pesquisa de Expansão industrial aumenta os limites.
    public static int Limit(int kind)
    {
        int limit = kind == Extractor ? 6 : kind == Excavator || kind == Foundry ? 4 : kind == Borer ? 2 : 0;
        return limit == 0 ? 0 : limit + 2 * Research.Level(Research.Industry);
    }

    public static bool UsesCopper(int kind) => kind == Turret || kind == Refinery || kind == Excavator || kind == Foundry || kind == Borer;
    public static int UpgradeCost(int level) => 200 * (level + 1) * Sector.Current.ValueMultiplier;
    float Power => 1 + Data.level;
    public const float PowerRange = 14;
    public static readonly System.Collections.Generic.List<Machine> All = new System.Collections.Generic.List<Machine>();
    public static readonly int[] Costs = { 120, 200, 150, 300, 10, 900, 500, 600, 1400 };
    public static readonly int[] Materials = { 10, 10, 20, 15, 0, 40, 30, 30, 50 }; // carvão, cobre, carvão, cobre, nada, cobre, carvão, cobre
    public MachineData Data;
    float timer, beamTime, fuel;
    public float FreeAt; // peça de fábrica: quando aceita o próximo item
    LineRenderer beam;
    MachineArt art;
    Color color;

    public bool Burning => fuel > 0;
    public bool Idle { get; private set; } // escavadeira sem carvão ou sem chão para cavar
    int charges; // blocos que a escavadeira ainda cava com o último carvão
    public Vector3? Target { get; private set; } // para onde a torre aponta

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    public bool Powered
    {
        get
        {
            foreach (var other in All)
                if (other.Data.kind == Generator && other.fuel > 0 && Vector3.Distance(transform.position, other.transform.position) < PowerRange) return true;
            return false;
        }
    }

    void Start()
    {
        if (Data.kind == Belt) { BuildBelt(); return; }
        color = MachineArt.Tint(Data.kind);
        art = gameObject.AddComponent<MachineArt>();
        art.Build(this, Data.kind);
        ShowLevel();
        beam = gameObject.AddComponent<LineRenderer>();
        beam.sharedMaterial = Game.Beam(color);
        beam.widthMultiplier = 0.05f;
        beam.enabled = false;
    }

    void BuildBelt()
    {
        transform.rotation = Quaternion.Euler(0, Data.direction * 90, 0);
        Part(PrimitiveType.Cube, Vector3.down * 0.13f, new Vector3(0.96f, 0.14f, 1f), new Color(0.12f, 0.13f, 0.17f), 0);
        foreach (int s in new[] { -1, 1 })
            Part(PrimitiveType.Cube, new Vector3(s * 0.46f, -0.04f, 0), new Vector3(0.08f, 0.1f, 1f), new Color(0.45f, 0.5f, 0.6f), 0);
        for (int i = 0; i < arrows.Length; i++)
            arrows[i] = Part(PrimitiveType.Cube, Vector3.zero, new Vector3(0.5f, 0.02f, 0.07f), new Color(1f, 0.6f, 0.15f), 0.7f);
        BuildPart();
        ShowLevel();
    }

    // Cada peça tem um corpo próprio por cima da esteira, com vão para o item passar.
    void BuildPart()
    {
        int part = Data.part;
        if (part == Factory.Plain) return;
        var steel = new Color(0.34f, 0.37f, 0.46f);
        var tint = PartColors[part];
        if (part == Factory.Splitter)
        {
            Part(PrimitiveType.Cube, Vector3.down * 0.06f, new Vector3(1.05f, 0.04f, 1.05f), tint, 0.6f);
            foreach (int x in new[] { -1, 1 })
                Part(PrimitiveType.Cube, new Vector3(x * 0.46f, 0.18f, 0.46f), new Vector3(0.1f, 0.4f, 0.1f), tint, 0.9f);
            return;
        }
        foreach (int s in new[] { -1, 1 })
            Part(PrimitiveType.Cube, new Vector3(s * 0.52f, 0.3f, 0), new Vector3(0.14f, 0.8f, 0.6f), steel, 0);
        Part(PrimitiveType.Cube, new Vector3(0, 0.76f, 0), new Vector3(1.18f, 0.2f, 0.7f), steel, 0);
        Part(PrimitiveType.Cube, new Vector3(0, 0.89f, 0), new Vector3(0.9f, 0.08f, 0.5f), tint, 1.1f);
        if (part == Factory.Smelter) Part(PrimitiveType.Cylinder, new Vector3(0.3f, 1.25f, 0), new Vector3(0.24f, 0.35f, 0.24f), steel, 0);
        if (part == Factory.Press) Part(PrimitiveType.Cube, new Vector3(0, 0.55f, 0), new Vector3(0.4f, 0.24f, 0.4f), tint, 0.5f);
        if (part == Factory.Assembler)
            foreach (int s in new[] { -1, 1 })
                Part(PrimitiveType.Cube, new Vector3(s * 0.3f, 1.12f, 0), new Vector3(0.16f, 0.36f, 0.16f), tint, 0.8f);
        if (part == Factory.Lift) Part(PrimitiveType.Cube, new Vector3(0, 2.4f, 0), new Vector3(0.18f, 3.2f, 0.18f), tint, 0.7f);
    }

    static readonly Color[] PartColors =
    {
        Color.white, new Color(1f, 0.85f, 0.2f), new Color(1f, 0.45f, 0.15f), new Color(0.3f, 0.7f, 1f),
        new Color(0.8f, 0.4f, 1f), new Color(0.3f, 1f, 0.6f),
    };

    public void Upgrade()
    {
        Data.level++;
        ShowLevel();
        Effects.Burst(transform.position + Vector3.up, Color.yellow, 20);
    }

    // Uma luz na base para cada melhoria.
    void ShowLevel()
    {
        for (int i = 0; i < Data.level; i++)
            Part(PrimitiveType.Cube, new Vector3(-0.15f + i * 0.3f, 0.01f, 0.37f), Vector3.one * 0.09f, new Color(1f, 0.95f, 0.3f), 1.6f);
    }

    Transform Part(PrimitiveType type, Vector3 position, Vector3 scale, Color color, float glow)
    {
        var part = Game.Shape(type, position, scale, color, glow, transform);
        Destroy(part.GetComponent<Collider>());
        return part.transform;
    }

    void Update()
    {
        if (Game.I.MenuOpen) return;
        float dt = Time.deltaTime;
        if (Data.kind == Belt)
        {
            Settle(dt);
            float speed = Powered ? 4 : 2;
            for (int i = 0; i < arrows.Length; i++)
                arrows[i].localPosition = new Vector3(0, -0.05f, Mathf.Repeat(Time.time * speed + i / 3f, 1) - 0.5f);
            return;
        }
        if (Data.kind == Borer) Crawl(dt);
        beamTime -= dt;
        if (beamTime <= 0) beam.enabled = false;
        bool powered = Powered;

        // A escavadeira fica apoiada nas bordas: não desce com o buraco.
        var hit = default(RaycastHit);
        bool ground = Data.kind != Excavator && Data.kind != Borer && Settle(dt, out hit);

        if (Data.kind == Generator)
        {
            fuel -= dt;
            if (fuel <= 0 && Game.I.Save.coal > 0) { Game.I.Save.coal--; Meter.Add(Meter.Coal, -1); fuel = 20 * Power; }
            return;
        }
        float overclock = (1 + Game.I.Save.overclock * 0.15f) * (Modules.Has(Modules.Foreman) ? 1.3f : 1) * Progression.Machines * Prototypes.Neighbors(this);
        timer -= (powered ? dt * 2 : dt) * (1 + Data.level * 0.5f) * overclock;
        if (timer > 0) return;
        if (Data.kind == Excavator) { Excavate(); return; }
        if (Data.kind == Borer) { Bore(); return; }
        if (Data.kind == Extractor)
        {
            // Puxa combustível e cobre dos veios fundos: alimenta todo o resto.
            timer = 6;
            int load = 1 + Data.level + Research.Level(Research.Deep);
            Game.I.Save.coal += load;
            Meter.Add(Meter.Coal, load);
            if (++charges % 2 == 0) { Game.I.Save.copper += load; Meter.Add(Meter.Copper, load); }
            art.Work(transform.position);
            Effects.Smoke(transform.position + Vector3.up * 1.6f);
            return;
        }
        if (Data.kind == Foundry)
        {
            timer = 10 / (1 + 0.3f * Research.Level(Research.Metallurgy));
            var save = Game.I.Save;
            Idle = save.coal < 2 || save.copper < 1;
            if (Idle) return;
            save.coal -= 2;
            save.copper--;
            int made = (Modules.Has(Modules.Alchemy) ? 2 : 1) + (SkillTree.Roll(SkillTree.ExtraAlloy) ? 1 : 0);
            save.alloy += made;
            Meter.Add(Meter.Coal, -2);
            Meter.Add(Meter.Copper, -1);
            Meter.Add(Meter.Alloy, made);
            art.Work(transform.position);
            Effects.Flash(transform.position + Vector3.up, new Color(1f, 0.6f, 0.2f), 4);
            return;
        }
        if (Data.kind == Refinery)
        {
            // Transforma carvão em minério: renda passiva.
            timer = 8;
            if (Game.I.Save.coal <= 0) return;
            Game.I.Save.coal--;
            int sold = Mathf.RoundToInt(15 * Power * Sector.Current.ValueMultiplier);
            Game.I.Save.ore += sold;
            Meter.Add(Meter.Coal, -1);
            Meter.Add(Meter.Ore, sold);
            Fire(transform.position + Vector3.up * 2.5f);
            return;
        }
        if (Data.kind == Drill)
        {
            timer = 1.5f;
            var block = ground && hit.collider ? hit.collider.GetComponent<Block>() : null;
            if (!block) return;
            Fire(block.transform.position);
            Game.I.Feeding = this;
            Game.I.World.Damage(block, (15 + Game.I.Save.laser * 4) * Power * SkillTree.Excavator, Research.Level(Research.WideDrill), false);
            Game.I.Feeding = null;
        }
        else
        {
            timer = 0.5f;
            Enemy target = null;
            float best = 14;
            foreach (var enemy in Enemy.All)
            {
                float distance = Vector3.Distance(transform.position, enemy.transform.position);
                if (distance < best) { best = distance; target = enemy; }
            }
            float damage = (8 + Game.I.Save.laser * 2) * Power * SkillTree.Turrets;
            Target = target ? target.transform.position
                : Game.I.Boss && Vector3.Distance(transform.position, Game.I.Boss.transform.position) < 20 ? Game.I.Boss.transform.position : (Vector3?)null;
            if (target) { Fire(target.transform.position); target.Hurt(damage); }
            else if (Game.I.Boss && Vector3.Distance(transform.position, Game.I.Boss.transform.position) < 20)
            {
                Fire(Game.I.Boss.transform.position);
                Game.I.Boss.Hurt(damage);
            }
        }
    }

    void Excavate()
    {
        timer = 0.7f;
        if (charges <= 0)
        {
            Idle = Game.I.Save.coal <= 0;
            if (Idle) return;
            Game.I.Save.coal--;
            Meter.Add(Meter.Coal, -1);
            charges = 14 + Data.level * 4;
        }
        Game.I.Feeding = this;
        Idle = !Game.I.World.Dig(transform.position, (25 + Game.I.Save.laser * 5) * Power, out var target);
        Game.I.Feeding = null;
        if (Idle) return;
        charges--;
        Fire(target);
    }

    void Settle(float dt) => Settle(dt, out _);

    // Desce até encontrar chão.
    bool Settle(float dt, out RaycastHit hit)
    {
        bool ground = Physics.Raycast(transform.position, Vector3.down, out hit, World.Depth + 5);
        if (ground && !(hit.collider is CharacterController) && !hit.collider.GetComponent<Enemy>())
        {
            var position = transform.position;
            position.y = Mathf.MoveTowards(position.y, hit.point.y + 0.2f, 6 * dt);
            transform.position = Data.position = position;
        }
        return ground;
    }

    void Fire(Vector3 target)
    {
        art.Work(target);
        beam.enabled = true;
        beam.SetPosition(0, art.Muzzle.position);
        beam.SetPosition(1, target);
        beamTime = 0.15f;
    }
}
