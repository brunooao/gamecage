using System.Collections.Generic;
using UnityEngine;

// Módulos permanentes: a cada guardião derrotado, o jogador escolhe um entre três.
public static class Modules
{
    public const int Pierce = 0, Cooling = 1, Siphon = 2, Unstable = 3, Jump = 4, Fortune = 5, Foreman = 6, Armor = 7, Alchemy = 8;

    public static readonly string[] Names =
    {
        "Laser perfurante: atinge também o bloco de trás",
        "Dissipador: o laser esquenta 40% menos",
        "Sifão: cada minério quebrado cura 2 de vida",
        "Veio instável: a reação em cadeia destrói o veio",
        "Propulsor: um pulo extra no ar",
        "Fortuna: 25% mais minério",
        "Mestre de obras: máquinas 30% mais rápidas",
        "Couraça: você recebe 25% menos dano",
        "Alquimia: cada fornada da Fundição rende 2 ligas",
    };

    public static bool Has(int module) => (Game.I.Save.modules & (1 << module)) != 0;

    public static List<int> Offer()
    {
        var pool = new List<int>();
        for (int i = 0; i < Names.Length; i++)
            if (!Has(i)) pool.Add(i);
        while (pool.Count > 3) pool.RemoveAt(Random.Range(0, pool.Count));
        return pool;
    }
}
