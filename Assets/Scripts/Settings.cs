using System.Collections.Generic;
using UnityEngine;

// Todas as opções do jogo. Ficam separadas do save: valem para qualquer espaço.
[System.Serializable]
public class SettingsData
{
    // Tela
    public int windowMode; // 0 janela sem bordas, 1 tela cheia exclusiva, 2 janela
    public int width, height, hz; // 0 = o do monitor
    public int monitor;
    public bool vsync = true, showFps;
    public int fpsCap, menuCap = 60; // 0 = sem limite
    // Gráficos
    public bool custom;
    public int renderScale = 100, aa = 3, shadows = 2, lamps = 2, distance = 1, particles = 2;
    public bool fullTextures = true, occlusion = true, haze = true, bloom = true, lampShadows;
    public float sharpness = 0.5f;
    public int dlss, rayTracing;
    public float blurCamera, blurObjects;
    public string audioDevice = "";
    // Imagem e conforto
    public float brightness = 1, gamma = 1, contrast = 1, saturation = 1, shake = 1, fov = 75;
    public int colorblind;
    public bool grain = true, vignette = true, reduceFlashes, speedFov = true, tilt = true;
    // Áudio
    public float master = 0.8f, music = 1, effects = 1, ambient = 1, interfaceSound = 1;
    public bool muteUnfocused = true;
    public int dynamics; // 0 padrão, 1 fones, 2 TV, 3 noturno
    // Controles
    public float sensitivity = 1, smoothing;
    public bool invertX, invertY, toggleSprint, toggleSlide, toggleFire, toggleHook;
    public int[] keys, altKeys;
    // Controle (gamepad)
    public float padSensitivity = 1, deadzone = 0.15f, padCurve = 1.6f;
    public bool padInvertY, vibration = true;
    // Interface
    public float hudScale = 1, hudOpacity = 1;
    public bool minimalHud, popups = true, tips = true, captions, captionBack = true;
    public int crosshair, crossColor, captionSize = 1;
    // Jogo
    public bool pauseOnFocus = true, skipTitle;
    public int slot;
}

public static class Settings
{
    public static SettingsData S = new SettingsData();
    const string Key = "settings";

    public static void Load()
    {
        S = null;
        var json = PlayerPrefs.GetString(Key, "");
        if (json.Length > 0)
        {
            try { S = JsonUtility.FromJson<SettingsData>(json); }
            catch (System.Exception e) { Debug.LogWarning("Opções ilegíveis: " + e.Message); }
        }
        bool first = S == null;
        if (first)
        {
            // Quem já jogava traz as escolhas antigas.
            S = new SettingsData
            {
                master = PlayerPrefs.GetFloat("volume", 0.8f),
                sensitivity = PlayerPrefs.GetFloat("sensitivity", 1),
                fov = PlayerPrefs.GetFloat("fov", 75),
                invertY = PlayerPrefs.GetInt("invertY", 0) != 0,
            };
        }
        Controls.Bind(S);
        if (first)
        {
            int old = PlayerPrefs.GetInt("graphics", -1);
            GraphicsLevel.Apply(old >= 0 ? old : GraphicsLevel.Detect(SystemInfo.graphicsDeviceName, SystemInfo.graphicsMemorySize));
        }
        else
        {
            GraphicsLevel.Restore(PlayerPrefs.GetInt("graphics", GraphicsLevel.High));
            ApplyVideo();
        }
        ApplyDisplay();
        AudioListener.volume = S.master;
    }

    public static void Save() => PlayerPrefs.SetString(Key, JsonUtility.ToJson(S));

    public static void ApplyVideo()
    {
        QualitySettings.shadows = S.shadows == 0 ? ShadowQuality.Disable : ShadowQuality.All;
        QualitySettings.shadowDistance = S.shadows >= 3 ? 110 : S.shadows == 2 ? 70 : 45;
        QualitySettings.shadowResolution = S.shadows >= 2 ? ShadowResolution.VeryHigh : ShadowResolution.High;
        QualitySettings.shadowCascades = S.shadows >= 2 ? 4 : 2;
        QualitySettings.pixelLightCount = S.lamps >= 3 ? 32 : S.lamps == 2 ? 12 : S.lamps == 1 ? 8 : 3;
        QualitySettings.antiAliasing = Msaa;
        QualitySettings.globalTextureMipmapLimit = S.fullTextures ? 0 : 1;
        QualitySettings.vSyncCount = S.vsync ? 1 : 0;
        LimitFrames(false);
    }

    public static int Msaa => S.aa >= 4 ? 8 : S.aa == 3 ? 4 : S.aa == 2 ? 2 : 0;

    // Menus têm limite próprio: ninguém precisa de 300 quadros numa tela parada.
    public static void LimitFrames(bool menu)
    {
        int cap = menu && S.menuCap > 0 && (S.fpsCap == 0 || S.menuCap < S.fpsCap) ? S.menuCap : S.fpsCap;
        Application.targetFrameRate = cap > 0 ? cap : -1;
    }

    // Só no .exe: no editor quem manda na resolução é a janela Game.
    public static void ApplyDisplay()
    {
        if (Application.isEditor) return;
        int width = S.width > 0 ? S.width : Display.main.systemWidth, height = S.height > 0 ? S.height : Display.main.systemHeight;
        var mode = S.windowMode == 1 ? FullScreenMode.ExclusiveFullScreen : S.windowMode == 2 ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
        var rate = Screen.currentResolution.refreshRateRatio;
        foreach (var option in Screen.resolutions)
            if (S.hz > 0 && option.width == width && option.height == height && Mathf.RoundToInt((float)option.refreshRateRatio.value) == S.hz)
                rate = option.refreshRateRatio;
        Screen.SetResolution(width, height, mode, rate);
    }

    public static List<Vector2Int> Resolutions()
    {
        var list = new List<Vector2Int> { new Vector2Int(0, 0) };
        foreach (var option in Screen.resolutions)
        {
            var size = new Vector2Int(option.width, option.height);
            if (!list.Contains(size)) list.Add(size);
        }
        return list;
    }

    public static List<int> Rates()
    {
        var list = new List<int> { 0 };
        foreach (var option in Screen.resolutions)
        {
            int hz = Mathf.RoundToInt((float)option.refreshRateRatio.value);
            if (!list.Contains(hz)) list.Add(hz);
        }
        return list;
    }

    public static int Monitors()
    {
        var layout = new List<DisplayInfo>();
        Screen.GetDisplayLayout(layout);
        return Mathf.Max(1, layout.Count);
    }

    public static void MoveToMonitor(int index)
    {
        var layout = new List<DisplayInfo>();
        Screen.GetDisplayLayout(layout);
        if (index < 0 || index >= layout.Count) return;
        S.monitor = index;
        Screen.MoveMainWindowTo(layout[index], new Vector2Int(0, 0));
    }

    // Quanto cada tipo de som pesa conforme a dinâmica escolhida.
    public static float Loud => S.dynamics == 3 ? 0.4f : S.dynamics == 2 ? 0.85f : S.dynamics == 1 ? 0.8f : 1;
    public static float Quiet => S.dynamics == 3 ? 1.3f : S.dynamics == 2 ? 1.2f : 1;
}
