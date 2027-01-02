using UnityEngine;

// Curva em dente de serra: cada setor começa mais pesado, a calibragem da broca acelera,
// e vencer o guardião dá um salto permanente antes da próxima rocha nova.
public static class Progression
{
    public const int CalibMax = 4;
    public const int GeodesPerStep = 5, GeodeSteps = 20;
    public static float Collection => 1 + 0.02f * Mathf.Min(Game.I.Save.geodes / GeodesPerStep, GeodeSteps);

    public static void FoundGeode()
    {
        int count = ++Game.I.Save.geodes;
        if (count / GeodesPerStep > GeodeSteps) return;
        Game.I.Announce(count % GeodesPerStep == 0
            ? $"COLEÇÃO DE GEODOS: MINERAÇÃO +{2 * count / GeodesPerStep}%"
            : $"GEODO {count % GeodesPerStep}/{GeodesPerStep} PARA +2% DE MINERAÇÃO");
    }
    public const int GiftLaser = 3; // níveis de laser que cada guardião entrega de graça
    public const float CalibStep = 1.35f;
    public const float Automation = 1.7f; // máquinas cavam firme, para valer a instalação
    const float GuardianMining = 0.15f, GuardianMachines = 0.25f;
    static readonly int[] CalibBase = { 60, 200, 600, 1500, 4000, 8000, 14000, 22000 };

    static int Guardians => Mathf.Min(Game.I.Save.bossTier, Sector.All.Length);

    public static float Overclock => (1 + Game.I.Save.overclock * 0.15f) * (Modules.Has(Modules.Foreman) ? 1.3f : 1);
    public static float Mining => Mathf.Pow(CalibStep, Game.I.Save.calib) * (1 + GuardianMining * Guardians) * (Anomaly.Furious ? 2 : 1) * Collection * Works.Mining * SkillTree.Mining;
    public static float Machines => (1 + GuardianMachines * Guardians) * (1 + 0.1f * Milestones) * Works.Machines * SkillTree.Machines;

    // De onde vem a velocidade das máquinas, fator por fator.
    public static string MachineBreakdown => $"guardiões {1 + GuardianMachines * Guardians:0.00} × marcos {1 + 0.1f * Milestones:0.00} × obras {Works.Machines:0.00} × árvore {SkillTree.Machines:0.00}";

    // Marcos de produção: o minério que as máquinas entregaram, somado desde o começo.
    // Calibrados com a base automática do simulador (cerca de 700/min na Crosta, 13 mil/min no Coração).
    static readonly long[] Targets = { 1000, 4000, 12000, 35000, 90000, 220000, 550000, 1200000 };
    public static int MilestoneCount => Targets.Length;
    public static long Target(int index) => Targets[index];

    public static int Milestones
    {
        get
        {
            int count = 0;
            while (count < MilestoneCount && Game.I.Save.autoOre >= Target(count)) count++;
            return count;
        }
    }

    public static void Produced(int amount)
    {
        int before = Milestones;
        Game.I.Save.autoOre += amount;
        for (int k = before; k < Milestones; k++)
        {
            // Cada marco paga carvão, o combustível da própria automação.
            Game.I.Save.coal += 10 * (k + 1);
            Game.I.Announce($"MARCO DE PRODUÇÃO {k + 1}: máquinas +10%, +{10 * (k + 1)} carvão");
            Game.I.Sound.Sting();
        }
    }

    // Os níveis presenteados não encarecem os próximos da loja.
    public static int LaserPriceLevel => Mathf.Max(0, Game.I.Save.laser - Game.I.Save.giftLaser);

    public static int Cost => CalibBase[Sector.Index] * (int)Mathf.Pow(3, Game.I.Save.calib) * (1 + Sector.Endless);
    public static bool CanCalibrate => Game.I.Save.calib < CalibMax && Game.I.Save.ore >= Cost;

    // Rocha já conhecida (camadas acima da do setor) desmancha; a nova resiste.
    public static float Toughness(int depth)
    {
        if (Sector.Index == 0) return 2f;
        return depth / World.LayerHeight < Mathf.Min(Sector.Index, 4) ? 0.35f : 3.8f;
    }
}
