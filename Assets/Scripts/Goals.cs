using UnityEngine;

// Ideias dos jogos de "limpar tudo" e "juntar um milhão": sacola para vender na Loja,
// porcentagem escavada com prêmios e uma meta gigante que enche um silo no pátio.
public partial class Game
{
    public static readonly int[] DigStages = { 5, 10, 20, 35, 50 }; // % da mina
    static readonly int[] DigPrizes = { 400, 1000, 2500, 6000, 15000 };
    public static readonly long[] Targets = { 10000, 100000, 1000000, 10000000, 100000000 };
    public const float TargetBonus = 0.05f;

    public int BagCapacity => (int)(SkillTree.BagSize * 600) * (1 + 3 * Works.Level(Districts.Shop)) * Sector.Current.ValueMultiplier * (Sector.Index + 1);

    public int TargetsReached
    {
        get
        {
            int n = 0;
            while (n < Targets.Length && Save.lifetime >= Targets[n]) n++;
            return n;
        }
    }

    // Quanto já foi da próxima meta, de 0 a 1.
    public float TargetProgress => TargetsReached >= Targets.Length ? 1 : Mathf.Clamp01(Save.lifetime / (float)Targets[TargetsReached]);

    // Quantas etapas de escavação deste setor já foram pagas.
    public int DigStage => Save.digSector == Sector.Index + Sector.Endless ? Save.digStage : 0;

    public void Collect(int gain)
    {
        int before = TargetsReached;
        Save.lifetime += gain;
        if (TargetsReached > before) Banner($"META DE {Targets[before]:N0} MINÉRIOS: +5% DE VALOR");
    }

    // Só o que você mesmo minera vai para a sacola: um bônus que espera na Loja.
    public void Bag(int gain) => Save.bag = Mathf.Max(Save.bag, Mathf.Min(BagCapacity, Save.bag + (int)(gain * SkillTree.BagShare)));

    public int ArtifactPrize => (int)(3000 * SkillTree.Prizes) * Sector.Current.ValueMultiplier * (Sector.Index + 1) * (Sector.Index + 1);

    void Unearth(Vector3 position)
    {
        if ((Save.artifacts & World.ArtifactBit) != 0) return;
        Save.artifacts |= World.ArtifactBit;
        Save.ore += ArtifactPrize;
        Save.alloy += 3;
        Collect(ArtifactPrize);
        Banner($"ARTEFATO DO FUNDO  +{ArtifactPrize} e 3 ligas");
        Sound.Sting();
        Effects.Flash(position, new Color(1f, 0.88f, 0.35f), 10);
        Effects.Burst(position, new Color(1f, 0.88f, 0.35f), 70, 9);
        Persist();
    }

    void UpdateGoals()
    {
        if (Save.bag > 0 && Districts.Near(Player.transform.position) == Districts.Shop)
        {
            Save.ore += Save.bag;
            Banner($"SACOLA VENDIDA  +{Save.bag}");
            Collect(Save.bag);
            Save.bag = 0;
            Sound.Sting();
            Effects.Burst(Districts.Station(Districts.Shop) + Vector3.up * 2, new Color(1f, 0.85f, 0.3f), 50, 7);
        }

        int stage = DigStage;
        if (stage >= DigStages.Length || World.Dug * 100 < World.Total * DigStages[stage]) return;
        int prize = (int)(DigPrizes[stage] * SkillTree.Prizes) * Sector.Current.ValueMultiplier * (Sector.Index + 1);
        Save.digSector = Sector.Index + Sector.Endless;
        Save.digStage = stage + 1;
        Save.ore += prize;
        Collect(prize);
        Banner($"{DigStages[stage]}% DA MINA ESCAVADA  +{prize}");
    }
}
