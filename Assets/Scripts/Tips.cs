using UnityEngine;

// Uma linha de ajuda por vez, só quando faz sentido e só uma vez.
public partial class Game
{
    static readonly string[] TipTexts =
    {
        "Segure o botão esquerdo para minerar. Solte antes de superaquecer.",
        "Botão direito solta o gancho: use para sair do poço (ou aperte R).",
        "Tab abre os upgrades. Seu minério nunca se perde.",
        "Mire o chão e aperte 1 para instalar uma perfuratriz.",
        "Segure 5 perto da perfuratriz para criar uma esteira. Termine numa refinaria (4).",
        "Blocos verdes explodem. Eles abrem caminho, mas fique longe.",
        "Prepare-se: torres (2) e kits (H) ajudam contra o guardião.",
        "Falta carvão? Instale um extrator (7) fora da mina: ele produz sozinho.",
        "O guardião pede ligas. A fundição (8) faz ligas com carvão e cobre.",
        "A escavadeira (6) cava sozinha sobre a mina. Deixe-a abastecida de carvão.",
        "Há grutas escondidas lá embaixo. Algumas têm ninhos com prêmio.",
        "Sobrando recursos? Tab > Laboratório: pesquisas permanentes para as máquinas.",
        "O guardião só vem depois do coração: rompa as 4 âncoras. O topo mostra onde.",
        "Tab > Calibrar a broca: minere muito mais forte a rocha deste setor.",
        "Tudo que as máquinas entregam conta para marcos que as aceleram para sempre.",
        "Tab > Protótipos: upgrades únicos que mudam o jeito de minerar.",
        "Mire no brilho do bloco: o ponto fraco quebra três vezes mais rápido.",
        "Atrás dos portões há quatro distritos. Aperte E no balcão.",
        "Sua sacola tem um bônus: leve até o balcão da Loja para vender.",
        "Blocos vermelhos explodem e os lilases cortam em cruz. Use a seu favor.",
        "Plataformas nos distritos: fique em cima para pagar uma obra permanente.",
        "Mochila a jato: segure Espaço no ar.",
        "Há um artefato escondido no fundo de cada setor.",
        "Aperte T: a árvore de habilidades já tem o que comprar.",
        "Linha de produção: G escolhe a peça, 0 instala na esteira. Fundidora, prensa, montadora.",
    };

    int tip = -1;
    float tipTime;

    bool TipReady(int i) =>
        i == 0 ? true
        : i == 1 ? Player.transform.position.y < -4
        : i == 2 ? Save.ore >= 20
        : i == 3 ? Save.ore >= 120 && Save.coal >= 10
        : i == 4 ? Save.machines.Count > 0 && Save.ore >= 60
        : i == 5 ? Player.transform.position.y < -5
        : i == 6 ? BossReady
        : i == 7 ? Save.ore >= 500 && Save.coal < 8
        : i == 8 ? Sector.Current.Alloy > 0
        : i == 9 ? Save.ore >= 900 && Save.copper >= 40
        : i == 10 ? Player.transform.position.y < -8
        : i == 11 ? Save.alloy >= 8 && Save.ore >= 1500 && Save.research == 0
        : i == 12 ? !Save.heart && Player.transform.position.y < -3
        : i == 13 ? Progression.CanCalibrate
        : i == 14 ? Save.autoOre > 0
        : i == 15 ? Prototypes.Affordable > 0
        : i == 16 ? Player.Weak && Player.Weak.Visible
        : i == 17 ? Save.ore >= 250 && Player.transform.position.y > -1
        : i == 18 ? Save.bag >= 150
        : i == 19 ? Player.transform.position.y < -6
        : i == 20 ? Save.ore >= Works.Costs[0]
        : i == 21 ? Player.MaxFuel > 0
        : i == 22 ? Player.transform.position.y < -25
        : i == 23 ? SkillTree.Affordable > 0
        : Save.machines.Count > 2 && Save.ore >= 400 && Save.copper >= 20;

    void CheckTips()
    {
        if (tip >= 0 && Time.time < tipTime) return;
        tip = -1;
        for (int i = 0; i < TipTexts.Length; i++)
        {
            if ((Save.tips & (1 << i)) != 0 || !TipReady(i)) continue;
            Save.tips |= 1 << i;
            tip = i;
            tipTime = Time.time + 7;
            return;
        }
    }
}
