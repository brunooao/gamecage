using UnityEngine;

// Cristalino: um bicho de minério que às vezes salta de um veio, foge cavando e
// some em poucos segundos. Quem o alcança leva um prêmio gordo.
public class Critter : Breakable
{
    public const float Lifetime = 12, Speed = 2.6f;
    const float Chance = 1f / 70;

    public static Critter Current { get; private set; }

    float born, chirp;
    Vector3 heading;
    int prize;
    readonly Transform[] legs = new Transform[4];

    // Chamado a cada veio que o jogador quebra.
    public static void MaybeWake(Vector3 position, int gain)
    {
        if (!Current && Game.I.Boss == null && position.y < -1 && Random.value < Chance) Spawn(position, gain);
    }

    public static Critter Spawn(Vector3 position, int gain)
    {
        var glow = Flora.Glow;
        var body = Game.Shape(PrimitiveType.Sphere, position, new Vector3(0.6f, 0.45f, 0.7f), Color.Lerp(glow, new Color(0.1f, 0.1f, 0.14f), 0.55f), 0.15f);
        body.GetComponent<MeshFilter>().sharedMesh = Models.Blob(3);
        body.GetComponent<Collider>().isTrigger = true;
        var critter = body.AddComponent<Critter>();
        critter.born = Time.time;
        critter.prize = Mathf.Max(1, gain) * 25;
        critter.Health = (10 + Game.I.Save.laser * 6) * Relics.Damage * 14; // uns dois segundos de laser
        critter.Flee();
        // Costas de cristal, olhos acesos e quatro patas.
        for (int i = 0; i < 4; i++)
        {
            var spine = Piece(body.transform, new Vector3((i % 2 - 0.5f) * 0.4f, 0.3f, (i / 2 - 0.5f) * 0.45f), new Vector3(0.28f, 0.8f, 0.25f), glow, 1f);
            spine.GetComponent<MeshFilter>().sharedMesh = Flora.Spike(i);
            spine.transform.localRotation = Quaternion.Euler(i < 2 ? -25 : 20, 0, i % 2 == 0 ? 28 : -28);
            critter.legs[i] = Piece(body.transform, new Vector3(i % 2 == 0 ? -0.5f : 0.5f, -0.45f, i < 2 ? -0.3f : 0.3f), new Vector3(0.14f, 0.6f, 0.14f), glow, 0.3f).transform;
        }
        Piece(body.transform, new Vector3(-0.18f, 0.12f, 0.5f), Vector3.one * 0.13f, Color.white, 2f);
        Piece(body.transform, new Vector3(0.18f, 0.12f, 0.5f), Vector3.one * 0.13f, Color.white, 2f);
        Current = critter;
        Game.I.Announce("UM CRISTALINO ACORDOU! PEGUE-O");
        Game.I.Sound.Sting();
        Effects.Burst(position, glow, 30, 5);
        return critter;
    }

    static GameObject Piece(Transform parent, Vector3 at, Vector3 scale, Color color, float glow)
    {
        var piece = Game.Shape(PrimitiveType.Cube, Vector3.zero, scale, color, glow, parent);
        Destroy(piece.GetComponent<Collider>());
        piece.transform.localPosition = at;
        return piece;
    }

    // Novo rumo: para longe do jogador, com um desvio.
    void Flee()
    {
        var away = transform.position - Game.I.Player.transform.position;
        away.y = 0;
        heading = Quaternion.Euler(0, Random.Range(-70f, 70f), 0) * (away.sqrMagnitude < 0.01f ? Vector3.forward : away.normalized);
    }

    void Update()
    {
        if (Game.I.MenuOpen) return;
        float t = Time.time - born;
        if (t > Lifetime)
        {
            Game.I.Announce("O CRISTALINO ESCAPOU");
            Effects.Burst(transform.position, Flora.Glow, 20, 3);
            Destroy(gameObject);
            return;
        }
        chirp -= Time.deltaTime;
        if (chirp <= 0) { chirp = 0.8f; Game.I.Sound.Chirp(transform.position); }
        var next = transform.position + heading * Speed * Time.deltaTime;
        var ahead = World.CellAt(next + heading * 0.4f);
        var world = Game.I.World;
        float limit = World.Size / 2f - 0.6f;
        if (Mathf.Abs(next.x) > limit || Mathf.Abs(next.z) > limit) Flee();
        else if (world.Has(ahead))
        {
            // Ele abre o próprio túnel; selo e gás o fazem desviar.
            if (world.IsSealed(ahead) || world.IsGas(ahead)) Flee();
            else world.DamageAt(ahead, 1e9f, 0, true);
        }
        else transform.position = next;
        transform.rotation = Quaternion.LookRotation(heading);
        for (int i = 0; i < legs.Length; i++)
            legs[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 16 + (i % 3 == 0 ? 0 : Mathf.PI)) * 35, 0, 0);
    }

    public override void Hurt(float damage)
    {
        if (Health <= 0) return;
        Health -= damage;
        Game.I.HitMarker();
        if (Health > 0) return;
        Game.I.Save.ore += prize;
        Game.I.Announce($"CRISTALINO CAPTURADO: +{prize} MINÉRIO");
        Effects.Burst(transform.position, Flora.Glow, 60, 8);
        Effects.Flash(transform.position, Flora.Glow, 8);
        Spectacle.Ring(transform.position, Flora.Glow, 3);
        Game.I.Sound.Boom();
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
