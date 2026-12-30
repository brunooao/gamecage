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
    public int Alloy; // ligas que a Fundição precisa ter produzido para o guardião aparecer

    Sector(string name, Color fog, float hardness, int value, string ore, int quota, int alloy)
    {
        Name = name; Fog = fog; Hardness = hardness; ValueMultiplier = value; Ore = ore; Quota = quota; Alloy = alloy;
    }

    public static readonly Sector[] All =
    {
        new Sector("Crosta", new Color(0.03f, 0.05f, 0.08f), 1f, 1, "Carvão", 300, 0),
        new Sector("Basalto", new Color(0.07f, 0.05f, 0.04f), 1.8f, 1, "Cobre", 500, 8),
        new Sector("Geodo", new Color(0.02f, 0.08f, 0.09f), 3f, 2, "Ouro", 750, 20),
        new Sector("Manto", new Color(0.11f, 0.03f, 0.02f), 4.5f, 2, "Cristal neon", 1000, 35),
        new Sector("Núcleo", new Color(0.07f, 0.02f, 0.11f), 6.5f, 3, "Núcleo cósmico", 1200, 50),
        new Sector("Abismo", new Color(0.01f, 0.03f, 0.1f), 9f, 4, "Ferro estelar", 1350, 70),
        new Sector("Fornalha", new Color(0.13f, 0.05f, 0.01f), 12.5f, 5, "Rubi vivo", 1500, 95),
        new Sector("Coração", new Color(0.09f, 0.01f, 0.05f), 17f, 6, "Matéria primordial", 1700, 120),
    };

    public static int Index => Mathf.Min(Game.I.Save.bossTier, All.Length - 1);
    // Depois do último guardião o Coração continua, cada vez mais duro e mais valioso.
    public static int Endless => Mathf.Max(0, Game.I.Save.bossTier - All.Length + 1);

    static Sector deep;
    static int deepLevel;

    public static Sector Current
    {
        get
        {
            int level = Endless;
            if (level == 0) return All[Index];
            if (deep == null || deepLevel != level)
            {
                var last = All[All.Length - 1];
                deep = new Sector($"{last.Name} +{level}", last.Fog, last.Hardness * (1 + 0.25f * level), last.ValueMultiplier + level, last.Ore, last.Quota, last.Alloy + 10 * level);
                deepLevel = level;
            }
            return deep;
        }
    }
}
