using UnityEngine;

// Quatro níveis: de notebook com vídeo integrado até placa dedicada forte.
// Na primeira vez o jogo escolhe pela placa; depois vale o que for escolhido na pausa.
public static class GraphicsLevel
{
    public const int Low = 0, Medium = 1, High = 2, Ultra = 3;
    public static readonly string[] Names = { "Notebook", "Médios", "Altos", "Ultra" };
    public static int Current { get; private set; } = High;

    public static void Load()
    {
        int saved = PlayerPrefs.GetInt("graphics", -1);
        Apply(saved >= 0 ? saved : Detect(SystemInfo.graphicsDeviceName, SystemInfo.graphicsMemorySize));
    }

    public static void Next()
    {
        Apply((Current + Names.Length - 1) % Names.Length);
        PlayerPrefs.SetInt("graphics", Current);
    }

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
        Current = Mathf.Clamp(level, Low, Ultra);
        QualitySettings.shadows = Current == Low ? ShadowQuality.Disable : ShadowQuality.All;
        QualitySettings.shadowDistance = Current == Ultra ? 110 : Current == High ? 70 : 45;
        QualitySettings.shadowResolution = Current >= High ? ShadowResolution.VeryHigh : ShadowResolution.High;
        QualitySettings.shadowCascades = Current >= High ? 4 : 2;
        QualitySettings.pixelLightCount = Current == Ultra ? 32 : Current == High ? 12 : Current == Medium ? 8 : 3;
        QualitySettings.antiAliasing = Current == Ultra ? 8 : Current == High ? 4 : Current == Medium ? 2 : 0;
        QualitySettings.globalTextureMipmapLimit = Current == Low ? 1 : 0; // metade da resolução economiza memória
        // No notebook, 60 quadros fixos esquentam menos do que deixar a placa no talo.
        QualitySettings.vSyncCount = Current == Low ? 0 : 1;
        Application.targetFrameRate = Current == Low ? 60 : -1;
        Resolution();
    }

    // Só no .exe: no editor quem manda na resolução é a janela Game.
    static void Resolution()
    {
        if (Application.isEditor) return;
        int width = Display.main.systemWidth, height = Display.main.systemHeight;
        int limit = Current == Low ? 720 : Current == Medium ? 1080 : height;
        if (height > limit)
        {
            width = Mathf.RoundToInt(width * (limit / (float)height));
            height = limit;
        }
        Screen.SetResolution(width, height, FullScreenMode.FullScreenWindow);
    }
}
