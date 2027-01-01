using UnityEngine;

// Anomalias: de tempos em tempos um cristal vivo surge perto do jogador e some logo.
// Dourada paga minério, vermelha dá fúria de mineração, azul traz suprimentos.
public class Anomaly : Breakable
{
    public const int Gold = 0, Fury = 1, Supply = 2;
    public const float Lifetime = 25, FuryTime = 30;
    static readonly int[] GoldPrize = { 400, 1000, 5000, 12000, 45000, 80000, 120000, 190000 };
    static readonly Color[] Colors = { new Color(1f, 0.78f, 0.15f), new Color(1f, 0.18f, 0.12f), new Color(0.2f, 0.65f, 1f) };
    static readonly string[] Names = { "ANOMALIA DOURADA", "ANOMALIA DE FÚRIA", "ANOMALIA DE SUPRIMENTOS" };

    public static Anomaly Current { get; private set; }
    public static float furyUntil;
    public static bool Furious => Time.time < furyUntil;

    public int Kind;
    float born;
    Vector3 home;
    Transform ringA, ringB;

    public float Left => Lifetime - (Time.time - born);
    public string Name => Names[Kind];
    public Color Tint => Colors[Kind];

    public static Anomaly Spawn(int kind, Vector3 position)
    {
        if (Current) Destroy(Current.gameObject);
        var color = Colors[kind];
        var body = Game.Shape(PrimitiveType.Sphere, position, Vector3.one * 0.55f, color, 1.3f);
        // O laser acerta, mas o jogador atravessa: nunca prende num corredor.
        body.GetComponent<Collider>().isTrigger = true;
        var orb = body.AddComponent<Anomaly>();
        orb.Kind = kind;
        orb.home = position;
        orb.born = Time.time;
        orb.Health = (10 + Game.I.Save.laser * 6) * 8; // cerca de um segundo de laser
        orb.ringA = orb.Ring(color);
        orb.ringB = orb.Ring(Color.white);
        var light = body.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.range = 7;
        light.intensity = 2;
        Current = orb;
        Game.I.Announce(Names[kind] + "! ATIRE ANTES QUE SUMA");
        Game.I.Sound.Sting();
        return orb;
    }

    // Anel de estilhaços girando em volta do núcleo.
    Transform Ring(Color color)
    {
        var ring = new GameObject("Anel").transform;
        ring.SetParent(transform, false);
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI / 3;
            var shard = Game.Shape(PrimitiveType.Cube, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.9f, Vector3.one * 0.14f, color, 1f, ring);
            Destroy(shard.GetComponent<Collider>());
        }
        return ring;
    }

    void Update()
    {
        if (Game.I.MenuOpen) return;
        float t = Time.time - born;
        transform.position = home + Vector3.up * Mathf.Sin(t * 2.2f) * 0.18f;
        ringA.localRotation = Quaternion.Euler(25, t * 140, 0);
        ringB.localRotation = Quaternion.Euler(-35, -t * 95, 20);
        if (Left > 0) return;
        Effects.Burst(transform.position, Tint, 20, 3);
        Destroy(gameObject);
    }

    public override void Hurt(float damage)
    {
        if (Health <= 0) return;
        Health -= damage;
        if (Health > 0) return;
        Collect();
        Destroy(gameObject);
    }

    void Collect()
    {
        var save = Game.I.Save;
        int sector = Sector.Index;
        if (Kind == Gold)
        {
            save.ore += GoldPrize[sector];
            Game.I.Announce($"+{GoldPrize[sector]} MINÉRIO");
        }
        else if (Kind == Fury)
        {
            furyUntil = Time.time + FuryTime + SkillTree.Fury;
            Game.I.Announce("FÚRIA: MINERAÇÃO EM DOBRO, SEM SUPERAQUECER");
        }
        else
        {
            int scale = 1 + sector / 3;
            save.coal += 30 * scale;
            save.copper += 15 * scale;
            save.alloy += 3 * scale;
            Game.I.Announce($"+{30 * scale} CARVÃO  +{15 * scale} COBRE  +{3 * scale} LIGAS");
        }
        Game.I.Sound.Sting();
        Effects.Flash(transform.position, Tint, 9);
        Effects.Burst(transform.position, Tint, 50, 7);
        Spectacle.Ring(transform.position, Tint, 3);
        Game.I.Persist();
    }
}

// Decide quando a próxima anomalia surge e onde: sempre em ar livre, à vista.
public class AnomalyDirector : MonoBehaviour
{
    float wait;

    void Start()
    {
        Anomaly.furyUntil = 0;
        wait = Random.Range(90f, 150f);
    }

    void Update()
    {
        var game = Game.I;
        if (game.MenuOpen || game.Boss != null || Anomaly.Current || game.Save.blocksMined < 80) return;
        wait -= Time.deltaTime;
        if (wait > 0) return;
        var eye = game.Player.transform.position + Vector3.up * 0.5f;
        for (int attempt = 0; attempt < 12; attempt++)
        {
            var way = new Vector3(Random.Range(-1f, 1f), Random.Range(0f, 0.6f), Random.Range(-1f, 1f)).normalized;
            float reach = Physics.Raycast(new Ray(eye, way), out var hit, 7) ? (hit.point - eye).magnitude - 0.8f : 6;
            if (reach < 1.6f && attempt < 11) continue;
            Anomaly.Spawn(Random.Range(0, 3), eye + way * Mathf.Max(reach, 1.2f));
            break;
        }
        wait = Random.Range(150f, 270f);
    }
}
