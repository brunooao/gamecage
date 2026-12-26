using UnityEngine;

[System.Serializable]
public class MachineData
{
    public int kind; // 0 = perfuratriz, 1 = torre, 2 = gerador, 3 = refinaria, 4 = esteira
    public int direction; // para onde a esteira leva (0 a 3)
    public int level; // melhorias compradas (0 a 2)
    public int spent; // minério gasto em melhorias, devolvido ao recolher
    public Vector3 position;
}

// O gerador queima carvão e dobra o ritmo das máquinas ao redor.
// Perfuratriz cava para baixo; torre atira em inimigos. Ambas descem se o chão sumir.
public class Machine : MonoBehaviour
{
    public const int Drill = 0, Turret = 1, Generator = 2, Refinery = 3, Belt = 4;
    readonly Transform[] arrows = new Transform[3];
    public const int MaxLevel = 2;
    public static bool UsesCopper(int kind) => kind == Turret || kind == Refinery;
    public static int UpgradeCost(int level) => 200 * (level + 1) * Sector.Current.ValueMultiplier;
    float Power => 1 + Data.level;
    public const float PowerRange = 14;
    public static readonly System.Collections.Generic.List<Machine> All = new System.Collections.Generic.List<Machine>();
    public static readonly int[] Costs = { 120, 200, 150, 300, 10 };
    public static readonly int[] Materials = { 10, 10, 20, 15, 0 }; // carvão, cobre, carvão, cobre, nada
    public MachineData Data;
    float timer, beamTime, fuel;
    LineRenderer beam;
    Transform head;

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
        bool drill = Data.kind == Drill;
        var color = drill ? new Color(1f, 0.7f, 0.1f) : Data.kind == Turret ? new Color(0.3f, 0.6f, 1f) : Data.kind == Refinery ? new Color(1f, 0.35f, 0.7f) : new Color(0.3f, 1f, 0.5f);
        Part(PrimitiveType.Cube, Vector3.zero, new Vector3(0.6f, 0.4f, 0.6f), color * 0.5f, 0);
        head = Part(drill ? PrimitiveType.Cylinder : PrimitiveType.Sphere, Vector3.up * 0.4f, Vector3.one * 0.35f, color, 0.6f);
        var steel = new Color(0.2f, 0.23f, 0.3f);
        // Quatro pés.
        foreach (int x in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
                Part(PrimitiveType.Cube, new Vector3(x * 0.32f, -0.12f, z * 0.32f), new Vector3(0.14f, 0.14f, 0.14f), steel, 0);
        if (Data.kind == Turret)
            foreach (int s in new[] { -1, 1 })
                Child(PrimitiveType.Cube, new Vector3(0.3f * s, 0, 0.8f), new Vector3(0.18f, 0.18f, 1.3f), steel);
        else
            for (int i = 0; i < 3; i++)
                Child(drill ? PrimitiveType.Cube : PrimitiveType.Cylinder, new Vector3(0, 0.6f + i * 0.45f, 0),
                    drill ? Vector3.one * (0.8f - i * 0.22f) : new Vector3(1.5f, 0.07f, 1.5f), drill ? steel : color);
        ShowLevel();
        beam = gameObject.AddComponent<LineRenderer>();
        beam.material = new Material(Resources.Load<Shader>("Beam")) { color = color };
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
    }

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
            Part(PrimitiveType.Cube, new Vector3(-0.15f + i * 0.3f, 0.05f, 0.34f), Vector3.one * 0.1f, new Color(1f, 0.95f, 0.3f), 1.6f);
    }

    void Child(PrimitiveType type, Vector3 position, Vector3 scale, Color color)
    {
        var part = Game.Shape(type, position, scale, color, 0.2f, head);
        Destroy(part.GetComponent<Collider>());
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
        beamTime -= dt;
        if (beamTime <= 0) beam.enabled = false;
        bool powered = Powered;
        if (Data.kind != Turret) head.Rotate(0, (powered ? 540 : 180) * dt, 0);

        bool ground = Settle(dt, out var hit);

        if (Data.kind == Generator)
        {
            fuel -= dt;
            if (fuel <= 0 && Game.I.Save.coal > 0) { Game.I.Save.coal--; fuel = 20 * Power; }
            return;
        }
        timer -= (powered ? dt * 2 : dt) * (1 + Data.level * 0.5f);
        if (timer > 0) return;
        if (Data.kind == Refinery)
        {
            // Transforma carvão em minério: renda passiva.
            timer = 8;
            if (Game.I.Save.coal <= 0) return;
            Game.I.Save.coal--;
            Game.I.Save.ore += Mathf.RoundToInt(15 * Power * Sector.Current.ValueMultiplier);
            Fire(transform.position + Vector3.up * 2.5f);
            return;
        }
        if (Data.kind == Drill)
        {
            timer = 1.5f;
            var block = ground ? hit.collider.GetComponent<Block>() : null;
            if (!block) return;
            Fire(block.transform.position);
            Game.I.Feeding = this;
            Game.I.World.Damage(block, (15 + Game.I.Save.laser * 4) * Power, 0, false);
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
            float damage = (8 + Game.I.Save.laser * 2) * Power;
            if (target) { Fire(target.transform.position); target.Hurt(damage); }
            else if (Game.I.Boss && Vector3.Distance(transform.position, Game.I.Boss.transform.position) < 20)
            {
                Fire(Game.I.Boss.transform.position);
                Game.I.Boss.Hurt(damage);
            }
        }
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
        if (Data.kind == Turret) head.LookAt(target);
        beam.enabled = true;
        beam.SetPosition(0, head.position);
        beam.SetPosition(1, target);
        beamTime = 0.15f;
    }
}
