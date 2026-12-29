using System.Collections.Generic;
using UnityEngine;

// Modelo e movimento de cada máquina. A lógica fica em Machine; aqui é só o que se vê.
public class MachineArt : MonoBehaviour
{
    static readonly Color Steel = new Color(0.24f, 0.27f, 0.35f);
    static readonly Color Dark = new Color(0.12f, 0.13f, 0.17f);

    Machine machine;
    int kind;
    float age, recoil, puff, work;
    public Transform Muzzle { get; private set; }

    Transform bit, carriage, turret, rotor, lamp;
    readonly Transform[] pistons = new Transform[2], barrels = new Transform[2];
    Color color;

    public static Color Tint(int kind) => kind == Machine.Drill ? new Color(1f, 0.7f, 0.1f) : kind == Machine.Turret ? new Color(0.3f, 0.6f, 1f)
        : kind == Machine.Refinery ? new Color(1f, 0.35f, 0.7f) : kind == Machine.Excavator ? new Color(1f, 0.45f, 0.1f)
        : kind == Machine.Extractor ? new Color(0.3f, 0.9f, 1f) : kind == Machine.Foundry ? new Color(1f, 0.25f, 0.12f) : kind == Machine.Borer ? new Color(0.75f, 0.5f, 1f) : new Color(0.3f, 1f, 0.5f);

    public void Build(Machine owner, int type)
    {
        machine = owner;
        kind = type;
        color = Tint(kind);

        if (kind == Machine.Excavator) { Excavator(); transform.localScale = Vector3.one * 0.05f; return; }

        // Base comum: chapa, pés e uma faixa acesa na cor da máquina.
        Box(transform, new Vector3(0, -0.08f, 0), new Vector3(0.7f, 0.12f, 0.7f), Steel, 0);
        foreach (int x in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
                Box(transform, new Vector3(x * 0.34f, -0.12f, z * 0.34f), new Vector3(0.15f, 0.16f, 0.15f), Dark, 0);
        foreach (int s in new[] { -1, 1 })
            Box(transform, new Vector3(0, -0.07f, s * 0.355f), new Vector3(0.4f, 0.035f, 0.02f), color, 1.1f);

        if (kind == Machine.Drill) Drill();
        else if (kind == Machine.Turret) Turret();
        else if (kind == Machine.Generator) Generator();
        else if (kind == Machine.Refinery) Refinery();
        else if (kind == Machine.Extractor) Extractor();
        else if (kind == Machine.Borer) Borer();
        else Foundry();
        transform.localScale = Vector3.one * 0.05f;
    }

    void Drill()
    {
        foreach (int s in new[] { -1, 1 })
            Box(transform, new Vector3(s * 0.27f, 0.42f, 0), new Vector3(0.08f, 0.9f, 0.1f), Steel, 0);
        Box(transform, new Vector3(0, 0.9f, 0), new Vector3(0.68f, 0.09f, 0.16f), Dark, 0);
        // Carro que sobe e desce com o motor e a broca.
        carriage = Group("Carro", new Vector3(0, 0.45f, 0));
        Box(carriage, Vector3.zero, new Vector3(0.44f, 0.3f, 0.36f), color * 0.75f, 0.05f);
        Cylinder(carriage, new Vector3(0, 0.2f, 0), new Vector3(0.22f, 0.07f, 0.22f), Dark, 0);
        bit = Group("Broca", new Vector3(0, -0.18f, 0));
        bit.SetParent(carriage, false);
        for (int i = 0; i < 4; i++)
        {
            var blade = Shard(bit, new Vector3(0, -0.12f, 0), new Vector3(0.2f - i * 0.012f, 0.42f, 0.07f), new Color(0.8f, 0.83f, 0.9f), 0.05f);
            blade.localRotation = Quaternion.Euler(180, i * 45, 0);
        }
        Muzzle = bit;
    }

    void Turret()
    {
        Cylinder(transform, new Vector3(0, 0.08f, 0), new Vector3(0.42f, 0.1f, 0.42f), Dark, 0);
        turret = Group("Cabeça", new Vector3(0, 0.42f, 0));
        Box(turret, Vector3.zero, new Vector3(0.4f, 0.3f, 0.42f), color * 0.7f, 0.05f);
        Sphere(turret, new Vector3(0, 0.05f, 0.21f), Vector3.one * 0.14f, new Color(1f, 0.25f, 0.2f), 1.4f);
        for (int i = 0; i < 2; i++)
        {
            int s = i == 0 ? -1 : 1;
            barrels[i] = Group("Cano", new Vector3(s * 0.26f, 0, 0.1f));
            barrels[i].SetParent(turret, false);
            Box(barrels[i], new Vector3(0, 0, 0.14f), new Vector3(0.1f, 0.12f, 0.46f), Steel, 0);
            Box(barrels[i], new Vector3(0, 0, 0.4f), new Vector3(0.07f, 0.07f, 0.08f), color, 0.9f);
        }
        Muzzle = turret;
    }

    void Generator()
    {
        Cylinder(transform, new Vector3(0, 0.22f, 0), new Vector3(0.5f, 0.24f, 0.5f), Steel, 0);
        rotor = Group("Rotor", new Vector3(0, 0.55f, 0));
        Cylinder(rotor, Vector3.zero, new Vector3(0.14f, 0.16f, 0.14f), Dark, 0);
        for (int i = 0; i < 4; i++)
        {
            var blade = Box(rotor, Quaternion.Euler(0, i * 90, 0) * new Vector3(0.26f, 0.08f, 0), new Vector3(0.38f, 0.04f, 0.13f), color * 0.8f, 0.2f);
            blade.localRotation = Quaternion.Euler(0, i * 90, 0) * Quaternion.Euler(22, 0, 0);
        }
        lamp = Sphere(transform, new Vector3(0, 0.8f, 0), Vector3.one * 0.18f, color, 1.4f);
        Muzzle = rotor;
    }

    void Refinery()
    {
        Cylinder(transform, new Vector3(-0.12f, 0.32f, -0.08f), new Vector3(0.42f, 0.34f, 0.42f), Steel, 0);
        Sphere(transform, new Vector3(-0.12f, 0.66f, -0.08f), new Vector3(0.42f, 0.22f, 0.42f), color * 0.7f, 0.1f);
        Cylinder(transform, new Vector3(0.24f, 0.55f, -0.22f), new Vector3(0.14f, 0.55f, 0.14f), Dark, 0);
        Box(transform, new Vector3(-0.12f, 0.32f, 0.14f), new Vector3(0.18f, 0.22f, 0.04f), color, 1.2f);
        for (int i = 0; i < 2; i++)
        {
            float x = 0.14f + i * 0.17f;
            Cylinder(transform, new Vector3(x, 0.12f, 0.18f), new Vector3(0.13f, 0.14f, 0.13f), Dark, 0);
            pistons[i] = Cylinder(transform, new Vector3(x, 0.3f, 0.18f), new Vector3(0.08f, 0.1f, 0.08f), new Color(0.8f, 0.83f, 0.9f), 0);
        }
        Muzzle = transform;
    }

    // Pórtico 3x3: quatro pernas, duas vigas e um tambor central que gira.
    void Excavator()
    {
        foreach (int x in new[] { -1, 1 })
        {
            foreach (int z in new[] { -1, 1 })
            {
                Box(transform, new Vector3(x * 1.45f, 0.55f, z * 1.45f), new Vector3(0.18f, 1.5f, 0.18f), Steel, 0);
                Box(transform, new Vector3(x * 1.45f, -0.14f, z * 1.45f), new Vector3(0.38f, 0.12f, 0.38f), Dark, 0);
                Box(transform, new Vector3(x * 1.45f, 1.36f, z * 1.45f), Vector3.one * 0.14f, color, 1.6f);
            }
            Box(transform, new Vector3(x * 1.45f, 1.2f, 0), new Vector3(0.2f, 0.16f, 3.1f), color * 0.7f, 0.05f);
        }
        Box(transform, new Vector3(0, 1.3f, 0), new Vector3(3.1f, 0.18f, 0.34f), color * 0.75f, 0.05f);
        rotor = Group("Tambor", new Vector3(0, 1.05f, 0));
        Cylinder(rotor, Vector3.zero, new Vector3(0.75f, 0.2f, 0.75f), Dark, 0);
        for (int i = 0; i < 6; i++)
        {
            var tooth = Shard(rotor, Quaternion.Euler(0, i * 60, 0) * new Vector3(0.32f, -0.32f, 0), new Vector3(0.14f, 0.45f, 0.14f), new Color(0.8f, 0.83f, 0.9f), 0.05f);
            tooth.localRotation = Quaternion.Euler(180, 0, 0);
        }
        lamp = Sphere(transform, new Vector3(0, 1.55f, 0), Vector3.one * 0.22f, color, 1.5f);
        Muzzle = rotor;
    }

    // Bomba de extração: torre inclinada e um braço que sobe e desce.
    void Extractor()
    {
        foreach (int s in new[] { -1, 1 })
        {
            var leg = Box(transform, new Vector3(s * 0.17f, 0.45f, 0), new Vector3(0.08f, 1f, 0.12f), Steel, 0);
            leg.localRotation = Quaternion.Euler(0, 0, s * 14);
        }
        carriage = Group("Braço", new Vector3(0, 0.95f, 0));
        Box(carriage, Vector3.zero, new Vector3(0.12f, 0.12f, 1f), color * 0.75f, 0.1f);
        Box(carriage, new Vector3(0, -0.04f, 0.52f), new Vector3(0.2f, 0.3f, 0.16f), color * 0.6f, 0.1f);
        Cylinder(carriage, new Vector3(0, 0, -0.45f), new Vector3(0.26f, 0.1f, 0.26f), Dark, 0).localRotation = Quaternion.Euler(0, 0, 90);
        Cylinder(transform, new Vector3(0, 0.12f, 0.52f), new Vector3(0.14f, 0.18f, 0.14f), Dark, 0);
        lamp = Sphere(transform, new Vector3(0, 1.15f, 0), Vector3.one * 0.13f, color, 1.6f);
        Muzzle = transform;
    }

    // Forno com boca acesa, chaminés e um martelo que bate na bigorna.
    void Foundry()
    {
        Box(transform, new Vector3(-0.08f, 0.3f, -0.12f), new Vector3(0.56f, 0.64f, 0.44f), Steel, 0);
        Box(transform, new Vector3(-0.08f, 0.66f, -0.12f), new Vector3(0.64f, 0.1f, 0.5f), color * 0.7f, 0.1f);
        lamp = Box(transform, new Vector3(-0.08f, 0.24f, 0.11f), new Vector3(0.3f, 0.26f, 0.04f), new Color(1f, 0.55f, 0.1f), 1.8f);
        foreach (float x in new[] { -0.24f, 0.08f })
            Cylinder(transform, new Vector3(x, 0.9f, -0.22f), new Vector3(0.12f, 0.24f, 0.12f), Dark, 0);
        Box(transform, new Vector3(0.28f, 0.14f, 0.2f), new Vector3(0.2f, 0.2f, 0.22f), Dark, 0);
        carriage = Group("Martelo", new Vector3(0.28f, 0.62f, -0.08f));
        Box(carriage, new Vector3(0, 0, 0.14f), new Vector3(0.06f, 0.06f, 0.34f), Steel, 0);
        Box(carriage, new Vector3(0, -0.02f, 0.3f), new Vector3(0.18f, 0.18f, 0.14f), color, 0.6f);
        Muzzle = transform;
    }

    // Carapaça em gomos sobre esteiras, com uma broca deitada na frente.
    void Borer()
    {
        foreach (int s in new[] { -1, 1 })
            Box(transform, new Vector3(s * 0.33f, 0.04f, 0), new Vector3(0.16f, 0.22f, 0.84f), Dark, 0);
        for (int i = 0; i < 3; i++)
            Box(transform, new Vector3(0, 0.33f - i * 0.03f, -0.24f + i * 0.2f), new Vector3(0.6f - i * 0.05f, 0.34f, 0.18f), color * (0.8f - i * 0.1f), 0.08f);
        lamp = Box(transform, new Vector3(0, 0.54f, -0.2f), new Vector3(0.14f, 0.07f, 0.14f), color, 1.8f);
        bit = Group("Broca", new Vector3(0, 0.3f, 0.44f));
        for (int i = 0; i < 4; i++)
        {
            var blade = Shard(bit, Vector3.zero, new Vector3(0.3f, 0.36f, 0.08f), new Color(0.8f, 0.83f, 0.9f), 0.05f);
            blade.localRotation = Quaternion.Euler(90, 0, i * 45);
        }
        Muzzle = bit;
    }

    Transform Group(string label, Vector3 position)
    {
        var group = new GameObject(label).transform;
        group.SetParent(transform, false);
        group.localPosition = position;
        return group;
    }

    static Transform Piece(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Color tint, float glow)
    {
        var piece = Game.Shape(type, position, scale, tint, glow, parent);
        Object.Destroy(piece.GetComponent<Collider>());
        return piece.transform;
    }

    static Transform Box(Transform p, Vector3 at, Vector3 size, Color c, float glow) => Piece(PrimitiveType.Cube, p, at, size, c, glow);
    static Transform Cylinder(Transform p, Vector3 at, Vector3 size, Color c, float glow) => Piece(PrimitiveType.Cylinder, p, at, size, c, glow);
    static Transform Sphere(Transform p, Vector3 at, Vector3 size, Color c, float glow) => Piece(PrimitiveType.Sphere, p, at, size, c, glow);

    static Transform Shard(Transform parent, Vector3 position, Vector3 scale, Color tint, float glow)
    {
        var piece = Box(parent, position, scale, tint, glow);
        piece.GetComponent<MeshFilter>().sharedMesh = Models.Shard();
        return piece;
    }

    // Chamado quando a máquina age: dispara, perfura ou refina.
    public void Work(Vector3 target)
    {
        work = 0.6f;
        if (kind == Machine.Turret) recoil = 0.12f;
    }

    void Update()
    {
        if (!machine || Game.I.MenuOpen) return;
        float dt = Time.deltaTime;
        age += dt;
        work -= dt;
        recoil -= dt;

        // Surge com um pequeno exagero e assenta.
        float t = Mathf.Clamp01(age * 3);
        transform.localScale = Vector3.one * (t < 1 ? t * (1.6f - 0.6f * t) + Mathf.Sin(t * Mathf.PI) * 0.15f : 1);
        bool powered = machine.Powered;
        float rate = powered ? 2 : 1;

        if (kind == Machine.Drill)
        {
            bit.Rotate(0, (work > 0 ? 900 : 140) * rate * dt, 0);
            float stroke = work > 0 ? Mathf.Abs(Mathf.Sin(age * 14 * rate)) * 0.14f : 0;
            carriage.localPosition = new Vector3(0, 0.45f - stroke, 0);
        }
        else if (kind == Machine.Turret)
        {
            // Gira suave até o alvo; sem alvo, vigia em volta.
            var target = machine.Target;
            var wanted = target.HasValue ? Quaternion.LookRotation(target.Value - turret.position) : Quaternion.Euler(0, Mathf.Sin(age * 0.8f) * 70, 0);
            turret.rotation = Quaternion.Slerp(turret.rotation, wanted, 12 * dt);
            float back = Mathf.Max(recoil, 0) * 0.9f;
            for (int i = 0; i < 2; i++) barrels[i].localPosition = new Vector3(i == 0 ? -0.26f : 0.26f, 0, 0.1f - back);
        }
        else if (kind == Machine.Excavator)
        {
            rotor.Rotate(0, machine.Idle ? 0 : 260 * rate * dt, 0);
            rotor.localPosition = new Vector3(0, 1.05f + (work > 0 ? Mathf.Sin(age * 16) * 0.05f : 0), 0);
            lamp.GetComponent<Renderer>().sharedMaterial = machine.Idle ? Game.Paint(new Color(0.9f, 0.1f, 0.08f), 1.2f) : Game.Paint(color, 1.5f);
        }
        else if (kind == Machine.Borer)
        {
            if (!machine.Idle) bit.Rotate(0, 0, 420 * rate * dt);
            lamp.GetComponent<Renderer>().sharedMaterial = machine.Idle ? Game.Paint(new Color(0.9f, 0.1f, 0.08f), 1.2f) : Game.Paint(color, 1.8f);
        }
        else if (kind == Machine.Foundry)
        {
            bool on = !machine.Idle;
            // Bate rápido na descida e sobe devagar.
            float beat = Mathf.Repeat(age * rate, 1);
            carriage.localRotation = Quaternion.Euler(on ? (beat < 0.8f ? -55 * beat / 0.8f : -55 + 55 * (beat - 0.8f) * 5) : 0, 0, 0);
            lamp.GetComponent<Renderer>().sharedMaterial = on ? Game.Paint(new Color(1f, 0.55f, 0.1f), 1.8f) : Game.Paint(new Color(0.3f, 0.08f, 0.05f), 0.3f);
            puff -= dt * rate;
            if (on && puff <= 0)
            {
                puff = 1.2f;
                Effects.Smoke(transform.position + new Vector3(-0.24f, 1.3f, -0.22f));
            }
        }
        else if (kind == Machine.Extractor)
        {
            carriage.localRotation = Quaternion.Euler(Mathf.Sin(age * 2.4f * rate) * 18, 0, 0);
        }
        else if (kind == Machine.Generator)
        {
            bool on = machine.Burning;
            rotor.Rotate(0, on ? 620 * dt : 0, 0);
            float pulse = on ? 1 + Mathf.Sin(age * 8) * 0.18f : 0.6f;
            lamp.localScale = Vector3.one * 0.18f * pulse;
            lamp.GetComponent<Renderer>().sharedMaterial = on ? Game.Paint(color, 1.4f) : Game.Paint(new Color(0.5f, 0.1f, 0.08f), 0.5f);
        }
        else
        {
            bool on = Game.I.Save.coal > 0;
            for (int i = 0; i < 2; i++)
            {
                float y = on ? Mathf.Sin(age * 5 * rate + i * Mathf.PI) * 0.07f : 0;
                pistons[i].localPosition = new Vector3(0.14f + i * 0.17f, 0.3f + y, 0.18f);
            }
            puff -= dt * rate;
            if (on && puff <= 0)
            {
                puff = 0.9f;
                Effects.Smoke(transform.position + new Vector3(0.24f, 1.15f, -0.22f));
            }
        }
    }
}
