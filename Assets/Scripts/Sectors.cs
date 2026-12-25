using UnityEngine;

// Cada boss derrotado abre um setor: mais valioso, mais duro e com inimigos novos.
public class Sector
{
    public string Name;
    public Color Fog;
    public float Hardness;
    public int ValueMultiplier;

    Sector(string name, Color fog, float hardness, int value)
    {
        Name = name; Fog = fog; Hardness = hardness; ValueMultiplier = value;
    }

    public static readonly Sector[] All =
    {
        new Sector("Crosta", new Color(0.03f, 0.05f, 0.08f), 1f, 1),
        new Sector("Basalto", new Color(0.07f, 0.05f, 0.04f), 2.2f, 2),
        new Sector("Geodo", new Color(0.02f, 0.08f, 0.09f), 4f, 4),
        new Sector("Manto", new Color(0.11f, 0.03f, 0.02f), 7f, 7),
        new Sector("Núcleo", new Color(0.07f, 0.02f, 0.11f), 11f, 12),
    };

    public static int Index => Mathf.Min(Game.I.Save.bossTier, All.Length - 1);
    public static Sector Current => All[Index];
}
