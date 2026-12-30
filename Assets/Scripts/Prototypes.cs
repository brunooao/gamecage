using UnityEngine;

// Protótipos: upgrades únicos que mudam o jeito de minerar, não só os números.
// Cada um é comprado uma vez, fica para sempre e abre conforme os guardiões caem.
public static class Prototypes
{
    public const int Forge = 0, Transmuter = 1, Echo = 2, Grid = 3, Arc = 4, Swarm = 5, Nova = 6;
    public const int Count = 7, TransmuteEvery = 12, EchoEvery = 8;

    public static readonly string[] Names = { "Forja Térmica", "Transmutador", "Eco Sísmico", "Malha Industrial", "Arco Voltaico", "Enxame Focado", "Nova de Calor" };
    public static readonly string[] Effects =
    {
        "Laser quente minera até 2x mais: viva no limite do calor",
        "Cada 12ª rocha que você quebra conta como minério do objetivo",
        "Cada 8º disparo explode numa área enorme",
        "Máquinas vizinhas (5 m) aceleram 15% cada, até 3",
        "Minério quebrado solta um raio em até 3 veios por tiro",
        "Drones atacam o bloco que você mira, com o dobro da força",
        "Superaquecer vira arma: explode tudo à sua volta",
    };
    static readonly int[] Ore = { 2000, 6000, 10000, 20000, 30000, 50000, 80000 };
    static readonly int[] Alloys = { 0, 4, 5, 8, 10, 10, 15 };
    static readonly int[] Guardians = { 0, 1, 1, 1, 2, 2, 3 };

    public static bool Has(int prototype) => (Game.I.Save.prototypes & (1 << prototype)) != 0;
    public static bool Unlocked(int prototype) => Game.I.Save.bossTier >= Guardians[prototype];
    public static bool CanBuy(int p) => !Has(p) && Unlocked(p) && Game.I.Save.ore >= Ore[p] && Game.I.Save.alloy >= Alloys[p];

    public static string Price(int p) =>
        Has(p) ? "INSTALADO" : !Unlocked(p) ? $"vença {Guardians[p]} guardião(ões)" : Ore[p] + " minério" + (Alloys[p] > 0 ? $" + {Alloys[p]} ligas" : "");

    public static bool Buy(int p)
    {
        if (!CanBuy(p)) return false;
        Game.I.Save.ore -= Ore[p];
        Game.I.Save.alloy -= Alloys[p];
        Game.I.Save.prototypes |= 1 << p;
        return true;
    }

    // Quantos dá para comprar agora, para chamar atenção no botão.
    public static int Affordable
    {
        get
        {
            int total = 0;
            for (int p = 0; p < Count; p++)
                if (CanBuy(p)) total++;
            return total;
        }
    }

    public static float HeatBonus(float heat) => Has(Forge) ? 1 + heat : 1;

    public static float Neighbors(Machine machine)
    {
        if (!Has(Grid)) return 1;
        int near = 0;
        foreach (var other in Machine.All)
            if (other != machine && (other.transform.position - machine.transform.position).sqrMagnitude < 25) near++;
        return 1 + 0.15f * Mathf.Min(near, 3);
    }
}
