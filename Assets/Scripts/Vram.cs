using UnityEngine;

// Estimativa da memória de vídeo que as opções escolhidas pedem. O Unity não informa o uso real no .exe.
public static class Vram
{
    const float MB = 1024 * 1024;

    public static float Estimate(SettingsData s, int width, int height, float scale, bool dlss, bool rayTracing)
    {
        float screen = width * height, render = screen * scale * scale;
        int samples = dlss ? 1 : Mathf.Max(1, Settings.Msaa);
        float total = screen * 4 * 3;                     // imagens da tela
        total += render * 12 * samples;                   // cor HDR e profundidade
        total += render * (4 + 4 + 5.5f);                 // normais, imagem final e brilho
        if (s.occlusion || rayTracing) total += render / 4 * 4 * 2;
        if (s.haze) total += render / 4 * 8 * 2;
        if (dlss || s.blurCamera > 0 || s.blurObjects > 0) total += render * 8; // movimento e profundidade
        if (dlss) total += screen * 28;                   // histórico do DLSS
        if (s.shadows > 0) total += (s.shadows >= 2 ? 4096f * 4096 : 2048f * 2048) * 4;
        if (s.lampShadows) total += 4 * 6 * 512f * 512 * 4;
        total += 6 * 1024f * 1024 * 1.34f / (s.fullTextures ? 1 : 4);
        total += 90 * MB;                                 // modelos, ícones e o próprio motor
        if (rayTracing) total += 120 * MB;                // estrutura de aceleração
        return total / MB;
    }
}
