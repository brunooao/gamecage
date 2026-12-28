// Laboratório: melhorias permanentes pagas com o que a automação produz.
// Cada pesquisa ocupa dois bits do save (níveis 0 a 3).
public static class Research
{
    public const int Logistics = 0, Industry = 1, Deep = 2, Metallurgy = 3, Swarm = 4, WideDrill = 5, Count = 6;

    public static readonly string[] Names = { "Logística", "Expansão industrial", "Extração profunda", "Metalurgia", "Enxame", "Broca larga" };
    public static readonly string[] Effects =
    {
        "Esteiras 50% mais rápidas por nível",
        "+2 no limite de extratores, escavadeiras e fundições",
        "Extratores puxam +1 de carvão e cobre por ciclo",
        "Fundições 30% mais rápidas por nível",
        "Drones atiram 40% mais rápido por nível",
        "Perfuratrizes quebram também os blocos ao redor",
    };

    static readonly int[] Ore = { 1500, 5000, 12000 }, Coal = { 60, 150, 300 }, Copper = { 30, 80, 200 }, Alloy = { 8, 25, 60 };

    public static int Max(int project) => project == WideDrill ? 1 : 3;
    public static int Level(int project) => (Game.I.Save.research >> (project * 2)) & 3;

    // A broca larga tem um nível só e custa como o segundo dos outros.
    static int Tier(int project) => project == WideDrill ? 1 : Level(project);

    public static string Cost(int project)
    {
        int t = Tier(project);
        return $"{Ore[t]} minério · {Coal[t]} carvão · {Copper[t]} cobre · {Alloy[t]} ligas";
    }

    public static bool CanBuy(int project)
    {
        if (Level(project) >= Max(project)) return false;
        var save = Game.I.Save;
        int t = Tier(project);
        return save.ore >= Ore[t] && save.coal >= Coal[t] && save.copper >= Copper[t] && save.alloy >= Alloy[t];
    }

    public static bool Buy(int project)
    {
        if (!CanBuy(project)) return false;
        var save = Game.I.Save;
        int t = Tier(project);
        save.ore -= Ore[t];
        save.coal -= Coal[t];
        save.copper -= Copper[t];
        save.alloy -= Alloy[t];
        save.research += 1 << (project * 2);
        return true;
    }
}
