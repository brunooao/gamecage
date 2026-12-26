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
        : BossReady;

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
