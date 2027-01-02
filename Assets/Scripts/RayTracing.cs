using UnityEngine;
using UnityEngine.Rendering;

// Sombras e oclusão traçadas por raios (DXR 1.1). Precisa de DirectX 12 e placa com ray tracing.
// O resultado entra no lugar da oclusão de tela do pós-processamento.
public static class RayTracing
{
    public static readonly string[] Modes = { "Desligado", "Médio", "Alto" };

#if !GAMECAGE_SIM
    static ComputeShader shader;
    static RayTracingAccelerationStructure scene;
    static CommandBuffer commands;
    static bool failed;

    public static bool Available
    {
        get
        {
            if (failed || !SystemInfo.supportsInlineRayTracing) return false;
            if (!shader) shader = Resources.Load<ComputeShader>("RayTraced");
            return shader && shader.HasKernel("Trace");
        }
    }

    public static bool Active => Settings.S.rayTracing > 0 && Available;

    // Escreve em "target": 1 = iluminado, menos = sombra.
    public static bool Render(Camera camera, RenderTexture target, Vector4[] lamps, int lampCount, Light sun)
    {
        if (!Active) { Release(); return false; }
        try
        {
            if (scene == null)
                scene = new RayTracingAccelerationStructure(new RayTracingAccelerationStructure.Settings(
                    RayTracingAccelerationStructure.ManagementMode.Automatic, RayTracingAccelerationStructure.RayTracingModeMask.Everything, -1));
            if (commands == null) commands = new CommandBuffer { name = "Ray tracing" };
            commands.Clear();
            commands.BuildRayTracingAccelerationStructure(scene);
            int kernel = shader.FindKernel("Trace");
            bool high = Settings.S.rayTracing >= 2;
            var projection = camera.nonJitteredProjectionMatrix;
            commands.SetRayTracingAccelerationStructure(shader, kernel, "_Scene", scene);
            commands.SetComputeTextureParam(shader, kernel, "_DepthNormals", BuiltinRenderTextureType.DepthNormals);
            commands.SetComputeTextureParam(shader, kernel, "_Result", target);
            commands.SetComputeMatrixParam(shader, "_ToWorld", camera.cameraToWorldMatrix);
            commands.SetComputeVectorParam(shader, "_View", new Vector4(1 / projection.m00, 1 / projection.m11, camera.farClipPlane, 0));
            commands.SetComputeVectorParam(shader, "_Size", new Vector4(target.width, target.height, high ? 8 : 3, Mathf.Min(lampCount, high ? 8 : 4)));
            var direction = sun ? -sun.transform.forward : Vector3.up;
            commands.SetComputeVectorParam(shader, "_Sun", new Vector4(direction.x, direction.y, direction.z, 0));
            commands.SetComputeVectorArrayParam(shader, "_Lamps", lamps);
            commands.DispatchCompute(shader, kernel, (target.width + 7) / 8, (target.height + 7) / 8, 1);
            Graphics.ExecuteCommandBuffer(commands);
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Ray tracing desligado depois de um erro: " + e.Message);
            failed = true;
            return false;
        }
    }

    public static void Release()
    {
        if (scene == null) return;
        scene.Dispose();
        scene = null;
    }
#else
    public static bool Available => false;
    public static bool Active => false;
    public static bool Render(Camera camera, RenderTexture target, Vector4[] lamps, int lampCount, Light sun) => false;
    public static void Release() { }
#endif
}
