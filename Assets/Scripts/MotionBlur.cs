using UnityEngine;

// Desfoque de movimento, separado entre o giro da câmera e o movimento dos objetos.
public class MotionBlur
{
    Material material;
#if !GAMECAGE_SIM
    Matrix4x4 previous;
    bool primed;
#endif

    public static bool Wanted => Settings.S.blurCamera > 0.01f || Settings.S.blurObjects > 0.01f;

    public bool Apply(Camera camera, RenderTexture source, RenderTexture destination)
    {
#if !GAMECAGE_SIM
        var current = GL.GetGPUProjectionMatrix(camera.nonJitteredProjectionMatrix, true) * camera.worldToCameraMatrix;
        var last = primed ? previous : current;
        previous = current;
        primed = true;
        if (!Wanted || !SystemInfo.supportsMotionVectors) return false;
        if (!material)
        {
            var shader = Resources.Load<Shader>("Motion");
            if (!shader || !shader.isSupported) return false;
            material = new Material(shader);
        }
        material.SetMatrix("_Previous", last);
        material.SetMatrix("_Current", current);
        material.SetMatrix("_Inverse", current.inverse);
        material.SetFloat("_CameraAmount", Settings.S.blurCamera);
        material.SetFloat("_ObjectAmount", Settings.S.blurObjects);
        Graphics.Blit(source, destination, material, 0);
        return true;
#else
        return false;
#endif
    }
}
