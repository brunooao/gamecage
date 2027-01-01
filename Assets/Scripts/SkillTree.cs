using UnityEngine;

// Árvore de habilidades no estilo dos incrementais: seis ramos, cada nó abre os seguintes.
public static class SkillTree
{
    public const int Branches = 6, PerBranch = 8, Count = Branches * PerBranch;
    // Lugar de cada nó dentro do ramo: linha, coluna (-1, 0, 1) e de quem depende.
    public static readonly int[] Row = { 0, 1, 1, 2, 2, 3, 3, 4 };
    public static readonly int[] Column = { 0, -1, 1, -1, 1, -1, 1, 0 };
    static readonly int[] Parent = { -1, 0, 0, 1, 2, 3, 4, 5 };
    static readonly int[] BaseCost = { 80, 500, 3000, 18000, 400000 };
    const float Growth = 1.8f;

    public static readonly string[] BranchNames = { "BROCA", "CALOR", "RIQUEZA", "VEIOS", "INDÚSTRIA", "EXPLORADOR" };
    public static readonly Color[] BranchColors =
    {
        new Color(1f, 0.55f, 0.15f), new Color(1f, 0.25f, 0.25f), new Color(1f, 0.82f, 0.2f),
        new Color(0.75f, 0.35f, 1f), new Color(0.25f, 0.65f, 1f), new Color(0.3f, 1f, 0.45f),
    };

    public static readonly string[] Names =
    {
        "Força", "Ponto fraco", "Crítico", "Estilhaço", "Perfuração", "Combo", "Embalo", "Broca lendária",
        "Dissipador", "Refrigeração", "Fúria", "Têmpera", "Fôlego", "Cadência", "Canhão", "Coração frio",
        "Valor", "Sacola", "Comerciante", "Bônus", "Arqueólogo", "Fortuna", "Ligas raras", "Rei Midas",
        "Sorte", "Barril", "Espelho", "Eco", "Sintonia", "Garimpo", "Escudo", "Pólvora estelar",
        "Motores", "Canhões", "Enxame", "Escavação", "Metalurgia", "Oficina", "Empreiteiro", "Fábrica total",
        "Vitalidade", "Pernas", "Regeneração", "Tanque", "Couraça", "Esquiva", "Caçador", "Sobrevivente",
    };

    public static readonly string[] Effects =
    {
        "+8% de mineração", "+0,4x de dano no ponto fraco", "+4% de chance de golpe triplo", "+0,1 de raio na explosão do laser",
        "+8% de chance de furar o bloco de trás", "+0,3x no teto do combo", "+0,4 s antes de o combo cair", "+30% de mineração",
        "-5% de aquecimento", "+15% de velocidade de resfriamento", "+4 s de Fúria nas anomalias", "+6% de mineração com calor acima da metade",
        "sai do superaquecimento 10% mais cedo", "+5% de cadência do laser", "+20% de dano do canhão", "-30% de aquecimento",
        "+5% de valor do minério", "+40% de capacidade da sacola", "-3% nos preços da loja", "+8% a mais na sacola",
        "+30% nos prêmios de escavação e artefato", "+3% de chance de minério em dobro", "+0,4% de chance de liga ao minerar", "+30% de valor",
        "+25% de blocos especiais na próxima mina", "pólvora explode mais longe", "+1 de alcance do prisma", "+1 bloco na ressonância",
        "ressonância pede 1 veio a menos", "+2% de chance de carvão na rocha", "-20% de dano das suas explosões", "pólvora muito maior",
        "+8% de velocidade das máquinas", "+20% de dano das torres", "+20% de força dos drones", "+15% de força da escavadeira",
        "+8% de chance de liga extra na fundição", "-6% no preço da calibragem", "-6% no preço das obras", "+30% de velocidade das máquinas",
        "+15 de vida máxima", "+4% de velocidade ao andar", "+0,6 de vida por segundo", "+0,3 s de mochila a jato",
        "-5% de dano recebido", "-10% de recarga do dash", "+10% de dano em inimigos e guardiões", "+75 de vida e -10% de dano",
    };

    public static int Max(int node)
    {
        int slot = node % PerBranch;
        if (slot == 7) return 1;
        return node == 28 ? 3 : 5; // Sintonia não pode baixar demais a ressonância
    }

    public static int Level(int node) => Game.I ? Game.I.Save.tree[node] : 0;
    public static bool Maxed(int node) => Level(node) >= Max(node);
    public static int Cost(int node) => Mathf.RoundToInt(BaseCost[Row[node % PerBranch]] * Mathf.Pow(Growth, Level(node)));

    public static bool Open(int node)
    {
        int slot = node % PerBranch, start = node - slot;
        if (slot == 0) return true;
        if (slot == 7) return Level(start + 5) > 0 && Level(start + 6) > 0;
        return Level(start + Parent[slot]) > 0;
    }

    public static int Above(int node) => node % PerBranch == 0 ? -1 : node - node % PerBranch + Parent[node % PerBranch];

    public static bool CanBuy(int node) => Open(node) && !Maxed(node) && Game.I.Save.ore >= Cost(node);

    public static bool Buy(int node)
    {
        if (!CanBuy(node)) return false;
        Game.I.Save.ore -= Cost(node);
        Game.I.Save.tree[node]++;
        return true;
    }

    public static int Affordable
    {
        get
        {
            int n = 0;
            for (int i = 0; i < Count; i++)
                if (CanBuy(i)) n++;
            return n;
        }
    }

    public static bool Roll(float chance) => chance > 0 && Random.value < chance;

    // Broca
    public static float Mining => (1 + 0.08f * Level(0)) * (1 + 0.3f * Level(7));
    public static float WeakBonus => 0.4f * Level(1);
    public static float Crit => 0.04f * Level(2);
    public static float Splash => 0.1f * Level(3);
    public static float Drill => 0.08f * Level(4);
    public static float ComboCap => 0.3f * Level(5);
    public static float ComboTime => 0.4f * Level(6);
    // Calor
    public static float Heat => (1 - 0.05f * Level(8)) * (1 - 0.3f * Level(15));
    public static float Cooling => 1 + 0.15f * Level(9);
    public static float Fury => 4 * Level(10);
    public static float Temper(float heat) => heat > 0.5f ? 1 + 0.06f * Level(11) : 1;
    public static float Recover => 0.3f + 0.07f * Level(12);
    public static float FireRate => 1 - 0.05f * Level(13);
    public static float Cannon => 1 + 0.2f * Level(14);
    // Riqueza
    public static float Value => (1 + 0.05f * Level(16)) * (1 + 0.3f * Level(23));
    public static float BagSize => 1 + 0.4f * Level(17);
    public static float Discount => 1 - 0.03f * Level(18);
    public static float BagShare => 0.5f + 0.08f * Level(19);
    public static float Prizes => 1 + 0.3f * Level(20);
    public static float Fortune => 0.03f * Level(21);
    public static float AlloyFind => 0.004f * Level(22);
    // Veios
    public static float Luck => 1 + 0.25f * Level(24);
    public static int BlastArea => 5 + Level(25) + 6 * Level(31);
    public static int PrismReach => Level(26);
    public static int ResonanceReach => Level(27);
    public static int ResonanceCut => Level(28);
    public static float CoalFind => 0.02f * Level(29);
    public static float OwnBlast => 1 - 0.2f * Level(30);
    // Indústria
    public static float Machines => (1 + 0.08f * Level(32)) * (1 + 0.3f * Level(39));
    public static float Turrets => 1 + 0.2f * Level(33);
    public static float Drones => 1 + 0.2f * Level(34);
    public static float Excavator => 1 + 0.15f * Level(35);
    public static float ExtraAlloy => 0.08f * Level(36);
    public static float Calibration => 1 - 0.06f * Level(37);
    public static float WorksPrice => 1 - 0.06f * Level(38);
    // Explorador
    public static float Health => 15 * Level(40) + 75 * Level(47);
    public static float Speed => 1 + 0.04f * Level(41);
    public static float Regen => 0.6f * Level(42);
    public static float Fuel => 0.3f * Level(43);
    public static float Armor => (1 - 0.05f * Level(44)) * (1 - 0.1f * Level(47));
    public static float Dash => 1 - 0.1f * Level(45);
    public static float Hunter => 1 + 0.1f * Level(46);
}
