using UnityEngine;

// Quanto a automação rendeu (ou gastou) no último minuto de jogo.
public static class Meter
{
    public const int Ore = 0, Coal = 1, Copper = 2, Alloy = 3;
    const int Slots = 12;
    const float SlotSeconds = 5;
    static readonly int[,] amounts = new int[4, Slots];
    static int last;

    public static void Reset()
    {
        System.Array.Clear(amounts, 0, amounts.Length);
        last = Now;
    }

    static int Now => (int)(Time.time / SlotSeconds);

    // Zera as fatias que ficaram para trás desde a última consulta.
    static int Advance()
    {
        int now = Now;
        for (int slot = Mathf.Max(last + 1, now - Slots + 1); slot <= now; slot++)
            for (int kind = 0; kind < 4; kind++) amounts[kind, slot % Slots] = 0;
        last = now;
        return now;
    }

    public static void Add(int kind, int amount)
    {
        amounts[kind, Advance() % Slots] += amount;
        if (kind == Ore && amount > 0) Progression.Produced(amount);
    }

    public static int PerMinute(int kind)
    {
        Advance();
        int total = 0;
        for (int i = 0; i < Slots; i++) total += amounts[kind, i];
        return total;
    }
}
