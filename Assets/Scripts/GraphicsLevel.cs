using UnityEngine;

// Três níveis de qualidade, trocados na pausa, para o caso de o FPS cair.
public static class GraphicsLevel
{
    public const int Low = 0, Medium = 1, High = 2;
    public static readonly string[] Names = { "Baixos", "Médios", "Altos" };
    public static int Current { get; private set; } = High;

    public static void Load() => Apply(PlayerPrefs.GetInt("graphics", High));

    public static void Next()
    {
        Apply((Current + Names.Length - 1) % Names.Length);
        PlayerPrefs.SetInt("graphics", Current);
    }

    public static void Apply(int level)
    {
        Current = Mathf.Clamp(level, Low, High);
        QualitySettings.shadows = Current == Low ? ShadowQuality.Disable : ShadowQuality.All;
        QualitySettings.shadowDistance = Current == High ? 70 : 45;
        QualitySettings.shadowResolution = Current == High ? ShadowResolution.VeryHigh : ShadowResolution.High;
        QualitySettings.shadowCascades = Current == High ? 4 : 2;
        QualitySettings.pixelLightCount = Current == High ? 12 : Current == Medium ? 8 : 4;
        QualitySettings.antiAliasing = Current == High ? 4 : Current == Medium ? 2 : 0;
    }
}
