using UnityEngine;
using UnityEngine.Rendering;
#if ENABLE_NVIDIA && UNITY_STANDALONE_WIN && !GAMECAGE_SIM && !GAMECAGE_NO_DLSS
using NV = UnityEngine.NVIDIA;
#endif

// DLSS pela API de baixo nível do Unity. Só em Windows com placa RTX.
// Se algo der errado, o jogo volta sozinho à imagem normal.
public static class Dlss
{
    public static readonly string[] Modes = { "Desligado", "Qualidade", "Equilibrado", "Desempenho", "Ultra desempenho" };
    // Fração da resolução em que o 3D é desenhado, em cada modo.
    static readonly float[] Ratios = { 1, 1 / 1.5f, 1 / 1.72f, 0.5f, 1 / 3f };

    public static bool Active => Settings.S.dlss > 0 && Available;
    public static float Ratio => Ratios[Mathf.Clamp(Settings.S.dlss, 0, Ratios.Length - 1)];

#if ENABLE_NVIDIA && UNITY_STANDALONE_WIN && !GAMECAGE_SIM && !GAMECAGE_NO_DLSS
    static bool tried, ok, failed;
    static NV.GraphicsDevice device;
    static NV.DLSSContext context;
    static CommandBuffer commands;
    static RenderTexture output;
    static (int, int, int, int, int) shape;

    public static bool Available
    {
        get
        {
            if (failed) return false;
            if (tried) return ok;
            tried = true;
            try
            {
                if (!SystemInfo.graphicsDeviceVendor.ToUpperInvariant().Contains("NVIDIA")) return ok = false;
                if (!NV.NVUnityPlugin.IsLoaded() && !NV.NVUnityPlugin.Load()) return ok = false;
                device = NV.GraphicsDevice.CreateGraphicsDevice();
                ok = device != null && device.IsFeatureAvailable(NV.GraphicsDeviceFeature.DLSS);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("DLSS indisponível: " + e.Message);
                ok = false;
            }
            return ok;
        }
    }

    // Devolve a imagem ampliada, ou null se não deu.
    public static Texture Upscale(Texture color, Texture depth, Texture motion, int width, int height, Vector2 jitter)
    {
        if (!Active || !color || !depth || !motion) return null;
        try
        {
            if (commands == null) commands = new CommandBuffer { name = "DLSS" };
            commands.Clear();
            var now = (color.width, color.height, width, height, Settings.S.dlss);
            bool fresh = context == null || shape != now;
            if (fresh)
            {
                Release();
                shape = now;
                output = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32) { enableRandomWrite = true };
                output.Create();
                var init = new NV.DLSSCommandInitializationData();
                init.SetFlag(NV.DLSSFeatureFlags.MVLowRes, true);
                init.SetFlag(NV.DLSSFeatureFlags.DepthInverted, true);
                init.SetFlag(NV.DLSSFeatureFlags.DoSharpening, true);
                init.inputRTWidth = (uint)color.width;
                init.inputRTHeight = (uint)color.height;
                init.outputRTWidth = (uint)width;
                init.outputRTHeight = (uint)height;
                int mode = Settings.S.dlss;
                init.quality = mode == 1 ? NV.DLSSQuality.MaximumQuality : mode == 2 ? NV.DLSSQuality.Balanced
                    : mode == 3 ? NV.DLSSQuality.MaximumPerformance : NV.DLSSQuality.UltraPerformance;
                context = device.CreateFeature(commands, init);
            }
            context.executeData.sharpness = Settings.S.sharpness;
            context.executeData.mvScaleX = -color.width;
            context.executeData.mvScaleY = -color.height;
            context.executeData.subrectOffsetX = 0;
            context.executeData.subrectOffsetY = 0;
            context.executeData.subrectWidth = (uint)color.width;
            context.executeData.subrectHeight = (uint)color.height;
            context.executeData.jitterOffsetX = -jitter.x;
            context.executeData.jitterOffsetY = -jitter.y;
            context.executeData.preExposure = 1;
            context.executeData.invertYAxis = 1u;
            context.executeData.invertXAxis = 0u;
            context.executeData.reset = fresh ? 1 : 0;
            var textures = new NV.DLSSTextureTable { colorInput = color, colorOutput = output, depth = depth, motionVectors = motion };
            device.ExecuteDLSS(commands, context, textures);
            Graphics.ExecuteCommandBuffer(commands);
            return output;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("DLSS desligado depois de um erro: " + e.Message);
            failed = true;
            return null;
        }
    }

    public static void Release()
    {
        if (context != null && device != null && commands != null)
        {
            device.DestroyFeature(commands, context);
            Graphics.ExecuteCommandBuffer(commands);
            commands.Clear();
        }
        context = null;
        if (output) { output.Release(); Object.Destroy(output); }
        output = null;
    }
#else
    public static bool Available => false;
    public static Texture Upscale(Texture color, Texture depth, Texture motion, int width, int height, Vector2 jitter) => null;
    public static void Release() { }
#endif
}
