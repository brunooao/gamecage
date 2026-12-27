using UnityEngine;

// Três relíquias enterradas em cada setor. Cada uma dá um bônus que nunca se perde.
public static class Relics
{
    public const int PerSector = 3, Total = 15;
    public static readonly string[] Names = { "Relíquia da Fúria", "Relíquia da Fortuna", "Relíquia do Gelo" };
    public static readonly string[] Effects = { "+10% de dano das suas armas", "+10% de valor do minério", "-8% de aquecimento do laser" };
    public static readonly Color[] Colors = { new Color(1f, 0.25f, 0.2f), new Color(1f, 0.85f, 0.3f), new Color(0.5f, 0.85f, 1f) };

    public static int Bit(int sector, int kind) => 1 << (sector * PerSector + kind);
    public static bool Has(int sector, int kind) => (Game.I.Save.relics & Bit(sector, kind)) != 0;

    public static int Count(int kind)
    {
        int count = 0;
        for (int s = 0; s < Sector.All.Length; s++)
            if (Has(s, kind)) count++;
        return count;
    }

    public static int Found => Count(0) + Count(1) + Count(2);
    public static float Damage => 1 + Count(0) * 0.1f;
    public static float Value => 1 + Count(1) * 0.1f;
    public static float Heat => 1 - Count(2) * 0.08f;
}
