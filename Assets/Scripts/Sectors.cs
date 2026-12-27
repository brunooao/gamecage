using UnityEngine;

// Cada boss derrotado abre um setor: mais valioso, mais duro e com inimigos novos.
public class Sector
{
    public string Name;
    public Color Fog;
    public float Hardness;
    public int ValueMultiplier;
    public string Ore;
    public int Quota;

    Sector(string name, Color fog, float hardness, int value, string ore, int quota)
    {
        Name = name; Fog = fog; Hardness = hardness; ValueMultiplier = value; Ore = ore; Quota = quota;
    }

    public static readonly Sector[] All =
    {
        new Sector("Crosta", new Color(0.03f, 0.05f, 0.08f), 1f, 1, "Carvão", 240),
        new Sector("Basalto", new Color(0.07f, 0.05f, 0.04f), 1.8f, 1, "Cobre", 360),
        new Sector("Geodo", new Color(0.02f, 0.08f, 0.09f), 3f, 2, "Ouro", 500),
        new Sector("Manto", new Color(0.11f, 0.03f, 0.02f), 4.5f, 2, "Cristal neon", 650),
        new Sector("Núcleo", new Color(0.07f, 0.02f, 0.11f), 6.5f, 3, "Núcleo cósmico", 800),
    };

    public static int Index => Mathf.Min(Game.I.Save.bossTier, All.Length - 1);
    public static Sector Current => All[Index];
}
