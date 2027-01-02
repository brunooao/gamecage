using UnityEngine;

// Quatro predefinições: de notebook com vídeo integrado até placa dedicada forte.
// Na primeira vez o jogo escolhe pela placa; depois vale o que for escolhido nas opções.
public static class GraphicsLevel
{
    public const int Low = 0, Medium = 1, High = 2, Ultra = 3;
    public static readonly string[] Names = { "Notebook", "Médios", "Altos", "Ultra" };
    public static int Current { get; private set; } = High;

    public static void Restore(int level) => Current = Mathf.Clamp(level, Low, Ultra);

    public static void Next() => Apply((Current + 1) % Names.Length);

    // Vídeo integrado divide a memória do computador, então o nome vale mais que o tamanho.
    public static int Detect(string name, int memory)
    {
        name = (name ?? "").ToUpperInvariant();
        bool intel = name.Contains("INTEL") && !name.Contains("ARC(TM) A") && !name.Contains("ARC(TM) B");
        // Integradas AMD: "Radeon(TM) Graphics", "Radeon 780M", "Vega 8 Graphics". Dedicadas levam "RX".
        bool amd = name.Contains("RADEON") && !name.Contains("RX ") && (name.Contains("GRAPHICS") || name.EndsWith("M"));
        bool integrated = intel || amd || (name.Contains("VEGA") && name.Contains("GRAPHICS"));
        if (integrated) return Low;
        if (memory < 3500) return Medium;
        return memory >= 9500 ? Ultra : High;
    }

    public static void Apply(int level)
    {
        Restore(level);
        PlayerPrefs.SetInt("graphics", Current);
        var s = Settings.S;
        s.custom = false;
        s.shadows = Current;
        s.lamps = Current;
        s.aa = Current + 1;
        s.distance = 1;
        s.particles = Current == Low ? 1 : 2;
        s.fullTextures = Current != Low; // metade da resolução economiza memória
        s.occlusion = Current > Low;
        s.haze = Current >= High;
        s.bloom = true;
        s.lampShadows = Current == Ultra;
        // No notebook, 60 quadros fixos esquentam menos do que deixar a placa no talo.
        s.vsync = Current != Low;
        s.fpsCap = Current == Low ? 60 : 0;
        // Placas fracas desenham o 3D menor; a interface continua na resolução do monitor.
        int height = Display.main.systemHeight;
        int limit = Current == Low ? 720 : Current == Medium ? 1080 : height;
        s.renderScale = height > limit ? Mathf.Clamp(Mathf.RoundToInt(limit * 100f / height), 50, 100) : 100;
        Settings.ApplyVideo();
    }
}
