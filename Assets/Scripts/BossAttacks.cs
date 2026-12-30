using UnityEngine;

// Ataques próprios dos três últimos guardiões. Todos avisam antes e têm uma saída:
// 6º varredura (pule), 7º chuva de meteoros (saia das marcas), 8º colapso (corra para fora).
public partial class Boss
{
    public const int SweepTier = 5, MeteorTier = 6, CollapseTier = 7;
    const float SweepWarning = 1.2f, SweepTime = 4, SweepSpeed = 100, SweepLength = 24;
    const float PullTime = 2.5f, PullSpeed = 4, CollapseRadius = 7;

    public int Attack { get; private set; } = -1; // qual ataque especial está em andamento
    float specialTimer = 5, attackTime, sweepStart;
    int specials;
    bool swept;
    GameObject beam, pit;

    void Specials(Vector3 player)
    {
        int tier = Game.I.Save.bossTier;
        if (tier < SweepTier) return;
        if (Attack < 0)
        {
            specialTimer -= Time.deltaTime;
            if (specialTimer > 0) return;
            // Cada guardião alterna entre o seu ataque e os dos anteriores.
            int known = Mathf.Min(tier, CollapseTier) - SweepTier + 1;
            Begin(Mathf.Min(tier, CollapseTier) - specials++ % known, player);
            return;
        }
        attackTime += Time.deltaTime;
        if (Attack == SweepTier) Sweep(player);
        else if (Attack == CollapseTier) Collapse(player);
        else if (attackTime > 1.6f) Finish();
    }

    void Begin(int attack, Vector3 player)
    {
        Attack = attack;
        attackTime = 0;
        if (attack == SweepTier)
        {
            // Começa atrás do jogador: dá tempo de ver o feixe chegando.
            sweepStart = Mathf.Atan2(player.z, player.x) * Mathf.Rad2Deg - 120;
            swept = false;
            beam = Game.Shape(PrimitiveType.Cube, Vector3.zero, new Vector3(SweepLength, 0.1f, 0.1f), new Color(1f, 0.2f, 0.3f), 2f);
            Destroy(beam.GetComponent<Collider>());
            Aim(sweepStart);
            Game.I.Announce("VARREDURA: PULE O FEIXE");
        }
        else if (attack == MeteorTier)
        {
            for (int i = 0; i < 7; i++)
            {
                // O primeiro cai onde o jogador está; os outros fecham as saídas fáceis.
                var offset = i == 0 ? Vector2.zero : Random.insideUnitCircle * 7;
                var marker = Game.Shape(PrimitiveType.Cylinder, new Vector3(player.x + offset.x, 0.05f, player.z + offset.y),
                    new Vector3(2.4f, 0.03f, 2.4f), new Color(1f, 0.4f, 0f), 1.4f);
                Destroy(marker.GetComponent<Collider>());
                marker.AddComponent<Danger>().FromBoss = true;
            }
            Game.I.Announce("CHUVA DE METEOROS");
        }
        else
        {
            pit = Game.Shape(PrimitiveType.Cylinder, Vector3.up * 0.04f, new Vector3(CollapseRadius * 2, 0.03f, CollapseRadius * 2), new Color(0.6f, 0.1f, 0.9f), 1f);
            Destroy(pit.GetComponent<Collider>());
            Game.I.Announce("COLAPSO: CORRA PARA FORA");
        }
    }

    void Aim(float degrees)
    {
        float a = degrees * Mathf.Deg2Rad;
        var direction = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
        beam.transform.position = direction * (SweepLength / 2) + Vector3.up * 0.5f;
        beam.transform.rotation = Quaternion.FromToRotation(Vector3.right, direction);
    }

    void Sweep(Vector3 player)
    {
        if (attackTime < SweepWarning) return;
        float degrees = sweepStart + (attackTime - SweepWarning) * SweepSpeed;
        Aim(degrees);
        var flat = new Vector2(player.x, player.z);
        float off = Mathf.DeltaAngle(degrees, Mathf.Atan2(player.z, player.x) * Mathf.Rad2Deg);
        // Largura em metros, não em graus: perto do centro o feixe cobre mais ângulo.
        float width = Mathf.Atan2(0.6f, flat.magnitude) * Mathf.Rad2Deg;
        if (!swept && player.y < 1.6f && flat.magnitude < SweepLength && Mathf.Abs(off) < width)
        {
            swept = true;
            Game.I.Player.Hurt(40);
        }
        if (Mathf.Abs(off) > 40) swept = false;
        if (attackTime > SweepWarning + SweepTime) Finish();
    }

    void Collapse(Vector3 player)
    {
        var flat = new Vector3(player.x, 0, player.z);
        if (attackTime < PullTime)
        {
            if (flat.magnitude > 0.5f) Game.I.Player.Drag(-flat.normalized * PullSpeed * Time.deltaTime);
            return;
        }
        if (flat.magnitude < CollapseRadius) Game.I.Player.Hurt(50);
        World.Burst(Vector3.up, new Color(0.6f, 0.1f, 0.9f), 50);
        Finish();
    }

    void Finish()
    {
        ClearSpecials();
        Attack = -1;
        specialTimer = 7;
    }

    void ClearSpecials()
    {
        if (beam) Destroy(beam);
        if (pit) Destroy(pit);
    }
}
