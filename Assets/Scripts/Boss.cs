using UnityEngine;

// Guardião geométrico: projéteis e, abaixo da metade da vida, ondas telegrafadas no chão.
public partial class Boss : MonoBehaviour
{
    public float Health;
    public bool Exposed => exposed > 0 && !Shielded;
    Transform arena;
    Pylon[] pylons;
    int phase;
    public bool Shielded
    {
        get
        {
            if (pylons != null)
                foreach (var pylon in pylons)
                    if (pylon && pylon.gameObject.activeSelf) return true;
            return false;
        }
    }
    public float MaxHealth => Mathf.Max(maxHealth, 1);
    float exposed;
    int volleys;
    Renderer core;
    Transform shell, eye;
    Material normal, open;
    float maxHealth, shotTimer = 2, slamTimer = 5, ringTimer = 6;
    Transform[] rings = new Transform[3];
    GameObject warning;
    Vector3 slamPoint;

    // Cada guardião tem a sua cor.
    public static readonly Color[] Tints =
    {
        new Color(1f, 0.15f, 0.3f), new Color(1f, 0.55f, 0.1f), new Color(0.2f, 0.9f, 0.55f), new Color(0.25f, 0.6f, 1f), new Color(0.85f, 0.2f, 1f),
        new Color(0.6f, 0.85f, 1f), new Color(1f, 0.1f, 0.15f), new Color(1f, 0.9f, 0.75f),
    };
    BossArt art;

    void Start()
    {
        maxHealth = Health = 7000 + 9000 * Game.I.Save.bossTier;
        transform.position = new Vector3(0, 6, 0);
        arena = Arena.Build(Game.I.Save.bossTier);
        core = Game.Shape(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 2.5f, Tints[Mathf.Min(Game.I.Save.bossTier, Tints.Length - 1)], 0.8f, transform).GetComponent<Renderer>();
        normal = core.sharedMaterial;
        var sample = Game.Shape(PrimitiveType.Cube, Vector3.down * 100, Vector3.one, new Color(1f, 0.95f, 0.4f), 1.6f);
        open = sample.GetComponent<Renderer>().sharedMaterial;
        Destroy(sample);
        // Espinhos girando e um olho que acompanha o jogador.
        shell = new GameObject("Espinhos").transform;
        shell.SetParent(transform, false);
        var directions = new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back,
            new Vector3(1, 1, 1), new Vector3(-1, 1, 1), new Vector3(1, -1, 1), new Vector3(1, 1, -1),
            new Vector3(-1, -1, 1), new Vector3(-1, 1, -1), new Vector3(1, -1, -1), new Vector3(-1, -1, -1) };
        foreach (var direction in directions)
        {
            var d = direction.normalized;
            var spike = Game.Shape(PrimitiveType.Cube, d * 1.4f, new Vector3(0.22f, 0.8f, 0.22f), new Color(0.2f, 0.08f, 0.25f), 0.1f, shell);
            spike.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d);
            spike.transform.localScale = new Vector3(0.4f, 1.3f, 0.4f);
            spike.GetComponent<MeshFilter>().sharedMesh = Models.Shard();
            Destroy(spike.GetComponent<Collider>());
        }
        var iris = Game.Shape(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.6f, new Color(0.3f, 1f, 1f), 1.8f, transform);
        Destroy(iris.GetComponent<Collider>());
        eye = iris.transform;

        for (int i = 0; i < rings.Length; i++)
        {
            rings[i] = new GameObject("Anel").transform;
            rings[i].SetParent(transform, false);
            for (int j = 0; j < 12; j++)
            {
                float a = j * Mathf.PI / 6;
                var piece = Game.Shape(PrimitiveType.Cube, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (2 + i * 0.5f), Vector3.one * 0.3f, new Color(0.5f, 0.3f, 1f), 0.6f, rings[i]);
                Destroy(piece.GetComponent<Collider>());
            }
        }
        art = gameObject.AddComponent<BossArt>();
        art.Build(this, shell, Mathf.Min(Game.I.Save.bossTier, Tints.Length - 1));
    }

    void Update()
    {
        if (Game.I.MenuOpen) return;
        var player = Game.I.Player.transform.position;
        for (int i = 0; i < rings.Length; i++)
            rings[i].Rotate(new Vector3(i == 0 ? 1 : 0, 1, i == 2 ? 1 : 0), (40 + 25 * i) * Time.deltaTime);
        transform.position = new Vector3(Mathf.Sin(Time.time * 0.5f) * 7, 6 + Mathf.Sin(Time.time) * 1.5f, Mathf.Cos(Time.time * 0.4f) * 7);

        shell.Rotate(new Vector3(0.3f, 1, 0.2f), (Health < maxHealth / 2 ? 90 : 30) * Time.deltaTime);
        eye.position = transform.position + (player - transform.position).normalized * 1.3f;
        bool enraged = Health < maxHealth / 2;
        exposed -= Time.deltaTime;
        core.sharedMaterial = Exposed ? open : normal;
        if (!Exposed) shotTimer -= Time.deltaTime;
        // Avisa o disparo com um brilho crescendo.
        if (art) { art.Charging = Exposed ? 0 : Mathf.Clamp01(1 - shotTimer / 0.45f); art.Slamming = warning ? 1 : 0; }
        if (shotTimer <= 0)
        {
            shotTimer = enraged ? 0.7f : 1.3f;
            if (++volleys % 5 == 0) { exposed = 3; return; }
            var aim = (player - transform.position).normalized;
            Fire(aim * 14);
            // Do terceiro guardião em diante, tiro triplo.
            if (Game.I.Save.bossTier >= 2)
                foreach (int s in new[] { -1, 1 })
                    Fire((aim + Vector3.Cross(Vector3.up, aim) * (0.3f * s)).normalized * 14);
        }

        // Do segundo em diante, um anel de projéteis lentos: passe entre eles ou use o dash.
        ringTimer -= Time.deltaTime;
        if (Game.I.Save.bossTier >= 1 && ringTimer <= 0)
        {
            ringTimer = 6;
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6;
                Fire(new Vector3(Mathf.Cos(a), (player.y - transform.position.y) / 10, Mathf.Sin(a)).normalized * 8);
            }
        }

        Specials(player);

        if (!enraged) return;
        slamTimer -= Time.deltaTime;
        if (slamTimer <= 1.2f && !warning)
        {
            slamPoint = player;
            warning = Game.Shape(PrimitiveType.Cylinder, slamPoint + Vector3.down * 0.85f, new Vector3(8, 0.05f, 8), Color.red, 1f);
            Destroy(warning.GetComponent<Collider>());
        }
        if (slamTimer > 0) return;
        slamTimer = Game.I.Save.bossTier >= 3 ? 2.5f : 4;
        if (Vector3.Distance(player, slamPoint) < 4) Game.I.Player.Hurt(35);
        World.Burst(slamPoint, Color.red, 25);
        Destroy(warning);
        warning = null;
    }

    void Fire(Vector3 velocity)
    {
        var shot = Game.Shape(PrimitiveType.Sphere, transform.position, Vector3.one * 0.7f, new Color(1f, 0.5f, 0.1f), 1f);
        Destroy(shot.GetComponent<Collider>());
        shot.AddComponent<Shot>().Velocity = velocity;
    }

    public void Hurt(float damage)
    {
        if (Health <= 0) return;
        if (Shielded) return;
        damage *= SkillTree.Hunter;
        Health -= Exposed ? damage * 3 : damage;
        bool final = Game.I.Save.bossTier >= Sector.All.Length - 1;
        if (final && Health > 0 && phase < 2 && Health < maxHealth * (2 - phase) / 3)
        {
            phase++;
            pylons = Arena.Pylons(arena, 600);
            Game.I.Announce("ESCUDO! DESTRUA OS CRISTAIS");
        }
        Game.I.HitMarker();
        if (Health > 0) return;
        World.Burst(transform.position, Color.magenta, 60);
        Wreck.Spawn(transform.position, Tints[Mathf.Min(Game.I.Save.bossTier, Tints.Length - 1)]);
        Destroy(gameObject);
        Game.I.BossDefeated();
    }

    void OnDestroy()
    {
        if (warning) Destroy(warning);
        ClearSpecials();
        if (arena) Destroy(arena.gameObject);
    }
}

public class Shot : MonoBehaviour
{
    public Vector3 Velocity;
    float life = 4;

    // Projéteis no ar não sobrevivem à queda do jogador nem à troca de mina.
    public static void Clear()
    {
        foreach (var shot in FindObjectsByType<Shot>(FindObjectsSortMode.None)) Destroy(shot.gameObject);
    }

    void Update()
    {
        if (Game.I.MenuOpen) return;
        var step = Velocity * Time.deltaTime;
        life -= Time.deltaTime;
        if (Physics.Raycast(transform.position, step.normalized, out var wall, step.magnitude)
            && !(wall.collider is CharacterController) && !wall.collider.GetComponentInParent<Boss>() && !wall.collider.GetComponent<Enemy>())
        {
            Effects.Burst(wall.point, new Color(1f, 0.5f, 0.1f), 3, 3, 0.08f);
            Destroy(gameObject);
            return;
        }
        transform.position += step;
        if (Vector3.Distance(transform.position, Game.I.Player.transform.position) < 0.9f)
        {
            Game.I.Player.Hurt(15);
            life = 0;
        }
        if (life <= 0) Destroy(gameObject);
    }
}
