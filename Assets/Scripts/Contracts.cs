using UnityEngine;

// Contratos curtos e sem fim: sempre há uma próxima recompensa à vista.
public partial class Game
{
    public const int Blocks = 0, Kills = 1, Combo = 2;

    int ContractKind => Save.contract % 3;

    int ContractTarget => ContractKind == Blocks ? 80 + Save.contract * 15
        : ContractKind == Kills ? Mathf.Min(4 + Save.contract / 3, 15)
        : Mathf.Min(20 + Save.contract * 2, 80);

    int ContractReward => (60 + Save.contract * 20) * Sector.Current.ValueMultiplier;

    string ContractText => (ContractKind == Blocks ? "Quebre blocos" : ContractKind == Kills ? "Elimine vermes" : "Alcance um combo")
        + $"  {Mathf.Min(Save.contractProgress, ContractTarget)}/{ContractTarget}";

    public void Progress(int kind, int amount)
    {
        if (kind != ContractKind) return;
        // Combo vale o maior alcançado; os outros somam.
        Save.contractProgress = kind == Combo ? Mathf.Max(Save.contractProgress, amount) : Save.contractProgress + amount;
        if (Save.contractProgress < ContractTarget) return;
        Save.ore += ContractReward;
        Save.coal += 4;
        Save.copper += 3;
        Banner($"CONTRATO CUMPRIDO  +{ContractReward}");
        Save.contract++;
        Save.contractProgress = 0;
    }

    // Primeira vez em cada camada de cada setor: bônus.
    void CheckDepth()
    {
        int layer = (int)(-Player.transform.position.y / World.LayerHeight);
        int reached = Sector.Index * 10 + layer;
        if (layer < 1 || reached <= Save.deepest) return;
        Save.deepest = reached;
        int bonus = 40 * layer * Sector.Current.ValueMultiplier;
        Save.ore += bonus;
        Banner($"NOVA PROFUNDIDADE: {layer * World.LayerHeight} m  +{bonus}");
    }
}
