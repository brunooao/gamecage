using UnityEngine;

// Conquistas pagam minério na hora: mais um motivo para continuar.
public partial class Game
{
    static readonly (string name, int goal, int reward)[] Feats =
    {
        ("Primeiros golpes: quebre 100 blocos", 100, 50),
        ("Britadeira: quebre 2.000 blocos", 2000, 400),
        ("Montanha abaixo: quebre 10.000 blocos", 10000, 2000),
        ("Dedetizador: elimine 25 vermes", 25, 150),
        ("Exterminador: elimine 200 vermes", 200, 1200),
        ("Embalado: combo de 30", 30, 150),
        ("Imparável: combo de 100", 100, 800),
        ("Industrial: 8 máquinas ativas", 8, 500),
        ("Caçador de arcas: abra 10", 10, 1000),
    };

    int FeatValue(int i) => i <= 2 ? Save.blocksMined : i <= 4 ? Save.kills : i <= 6 ? Save.bestCombo : i == 7 ? Save.machines.FindAll(m => m.kind != Machine.Belt).Count : Save.chests;

    void CheckFeats()
    {
        for (int i = 0; i < Feats.Length; i++)
        {
            if ((Save.feats & (1 << i)) != 0 || FeatValue(i) < Feats[i].goal) continue;
            Save.feats |= 1 << i;
            int reward = Feats[i].reward * Sector.Current.ValueMultiplier;
            Save.ore += reward;
            Banner($"CONQUISTA  +{reward}");
        }
    }
}
