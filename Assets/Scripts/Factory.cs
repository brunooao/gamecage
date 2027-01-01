using UnityEngine;

// Peças da linha de produção, no espírito do Satisfactory: são trechos de esteira que fazem algo.
public static class Factory
{
    public const int Plain = 0, Splitter = 1, Smelter = 2, Press = 3, Assembler = 4, Lift = 5;
    public static readonly string[] Names = { "Esteira", "Divisor", "Fundidora", "Prensa", "Montadora", "Elevador" };
    public static readonly string[] Hints =
    {
        "leva o minério", "reveza entre frente, direita e esquerda", "minério vira barra (+30%)",
        "barra vira placa (+30%)", "placa vira peça (+40%)", "manda para a esteira da frente em qualquer altura",
    };
    public static readonly int[] Costs = { 10, 60, 300, 1500, 6000, 250 };
    public static readonly int[] Copper = { 0, 0, 20, 60, 150, 15 };
    // Segundos que cada peça leva por item; o que passa enquanto ela está ocupada segue sem mudar.
    public const float Cycle = 1.5f;
    static readonly float[] Gain = { 1.3f, 1.3f, 1.4f };

    // Cada máquina só aceita o que saiu da anterior: a ordem da linha importa.
    public static bool Process(int part, ref int stage, ref int value)
    {
        int step = part - Smelter;
        if (step < 0 || step > 2 || stage != step) return false;
        value = Mathf.RoundToInt(value * Gain[step]);
        stage++;
        return true;
    }
}
