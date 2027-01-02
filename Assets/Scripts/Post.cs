using System.Collections.Generic;
using UnityEngine;

// Pós-processamento do pipeline padrão: oclusão de ambiente, luz volumétrica, bloom, cor de cinema e FXAA.
public class Post : MonoBehaviour
{
    Material material;
    readonly RenderTexture[] levels = new RenderTexture[5];

    readonly Vector4[] lightPositions = new Vector4[8], lightColors = new Vector4[8];
    readonly List<Light> near = new List<Light>();
    float nextSearch;

    // As 8 lâmpadas pontuais mais próximas; a do próprio jogador fica de fora.
    int Lamps(Camera cam)
    {
        var eye = cam.transform.position;
        if (Time.unscaledTime >= nextSearch)
        {
            nextSearch = Time.unscaledTime + 1;
            near.Clear();
            foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.type == LightType.Point && light.intensity > 0.05f && light.range >= 10 && (light.transform.position - eye).sqrMagnitude > 2) near.Add(light);
            near.Sort((a, b) => (a.transform.position - eye).sqrMagnitude.CompareTo((b.transform.position - eye).sqrMagnitude));
        }
        int count = 0;
        var toView = cam.worldToCameraMatrix;
        foreach (var light in near)
        {
            if (count == 8) break;
            if (!light) continue;
            var p = toView.MultiplyPoint(light.transform.position);
            lightPositions[count] = new Vector4(p.x, p.y, p.z, light.range);
            var color = light.color.linear * light.intensity;
            lightColors[count] = new Vector4(color.r, color.g, color.b, 0);
            count++;
        }
        return count;
    }

    const int ShadowLamps = 4;
    readonly List<Light> shadowed = new List<Light>();
    float nextShadows;

    // No Ultra, as lâmpadas mais próximas também projetam sombra. Custa caro: só elas.
    void LampShadows()
    {
        if (Time.unscaledTime < nextShadows) return;
        nextShadows = Time.unscaledTime + 1;
        foreach (var light in shadowed)
            if (light) light.shadows = LightShadows.None;
        shadowed.Clear();
        if (!Settings.S.lampShadows) return;
        foreach (var light in near)
        {
            if (shadowed.Count == ShadowLamps) break;
            if (!light || light.shadows != LightShadows.None) continue;
            light.shadows = LightShadows.Soft;
            shadowed.Add(light);
        }
    }

    void OnEnable() => GetComponent<Camera>().depthTextureMode = DepthTextureMode.DepthNormals;

    readonly MotionBlur motion = new MotionBlur();
    readonly Vector4[] worldLamps = new Vector4[8];
    Light sun;
    int frame;
    public Vector2 Jitter { get; private set; }
    public RenderTexture Depth { get; private set; }
    public RenderTexture Motion { get; private set; }

    // Sequência de Halton: desloca a câmera por menos de um pixel, para o DLSS ganhar detalhe.
    static float Halton(int index, int radix)
    {
        float result = 0, fraction = 1f / radix;
        while (index > 0)
        {
            result += index % radix * fraction;
            index /= radix;
            fraction /= radix;
        }
        return result;
    }

#if !GAMECAGE_SIM
    void OnPreCull()
    {
        var cam = GetComponent<Camera>();
        cam.ResetProjectionMatrix();
        cam.nonJitteredProjectionMatrix = cam.projectionMatrix;
        if (!Dlss.Active || !scaled) { Jitter = Vector2.zero; return; }
        frame = (frame + 1) % 32;
        Jitter = new Vector2(Halton(frame + 1, 2) - 0.5f, Halton(frame + 1, 3) - 0.5f);
        var planes = cam.projectionMatrix.decomposeProjection;
        float x = Jitter.x * (planes.right - planes.left) / scaled.width, y = Jitter.y * (planes.top - planes.bottom) / scaled.height;
        planes.left += x;
        planes.right += x;
        planes.top += y;
        planes.bottom += y;
        cam.projectionMatrix = Matrix4x4.Frustum(planes);
        cam.useJitteredProjectionMatrixForTransparentRendering = true;
    }

    void OnPostRender() => GetComponent<Camera>().ResetProjectionMatrix();

    // O DLSS precisa da profundidade e do movimento depois que a câmera já terminou.
    void CopyForUpscale(RenderTexture source)
    {
        if (!Depth || Depth.width != source.width || Depth.height != source.height)
        {
            ReleaseCopies();
            Depth = new RenderTexture(source.width, source.height, 0, RenderTextureFormat.RFloat);
            Motion = new RenderTexture(source.width, source.height, 0, RenderTextureFormat.RGHalf);
        }
        Graphics.Blit((Texture)null, Depth, material, 7);
        Graphics.Blit((Texture)null, Motion, material, 8);
    }
#endif

    void ReleaseCopies()
    {
        if (Depth) { Depth.Release(); Destroy(Depth); }
        if (Motion) { Motion.Release(); Destroy(Motion); }
        Depth = Motion = null;
    }

    RenderTexture scaled;
    Camera presenter;

    // Escala de resolução: o 3D é desenhado num tamanho próprio e uma segunda câmera o leva à tela.
    // A interface continua na resolução do monitor.
    void LateUpdate()
    {
        var cam = GetComponent<Camera>();
        bool dlss = Dlss.Active;
        float ratio = dlss ? Dlss.Ratio : Settings.S.renderScale / 100f;
        int width = Mathf.RoundToInt(Screen.width * ratio), height = Mathf.RoundToInt(Screen.height * ratio);
        var wanted = DepthTextureMode.DepthNormals;
        if (dlss || MotionBlur.Wanted) wanted |= DepthTextureMode.Depth | DepthTextureMode.MotionVectors;
        cam.depthTextureMode = wanted;
        if (!dlss) Dlss.Release();
        if (ratio == 1 && !dlss || width < 1 || height < 1)
        {
            if (!scaled) return;
            cam.targetTexture = null;
            Release();
            presenter.enabled = false;
            return;
        }
        int samples = dlss ? 1 : Mathf.Max(1, Settings.Msaa);
        if (scaled && scaled.width == width && scaled.height == height && scaled.antiAliasing == samples) return;
        cam.targetTexture = null;
        Release();
        scaled = new RenderTexture(width, height, 24, RenderTextureFormat.DefaultHDR) { antiAliasing = samples };
        cam.targetTexture = scaled;
        if (!presenter)
        {
            presenter = new GameObject("Tela").AddComponent<Camera>();
            presenter.cullingMask = 0;
            presenter.clearFlags = CameraClearFlags.Nothing;
            presenter.depth = cam.depth + 1;
            presenter.gameObject.AddComponent<Presenter>().Source = this;
        }
        presenter.enabled = true;
    }

    public RenderTexture Scaled => scaled;

    void OnDestroy()
    {
        Dlss.Release();
        RayTracing.Release();
        ReleaseCopies();
        Release();
    }

    void Release()
    {
        if (!scaled) return;
        scaled.Release();
        Destroy(scaled);
        scaled = null;
    }

    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (!material) material = new Material(Resources.Load<Shader>("Post"));

        // Oclusão em meia resolução, suavizada antes de aplicar.
        int w = Mathf.Max(1, source.width / 2), h = Mathf.Max(1, source.height / 2);
        var raw = RenderTexture.GetTemporary(w, h, 0);
        var soft = RenderTexture.GetTemporary(w, h, 0);
        var s = Settings.S;
        bool occlusion = s.occlusion, haze = s.haze;

        var cam = GetComponent<Camera>();
        bool traced = false;
#if !GAMECAGE_SIM
        if (RayTracing.Active)
        {
            int lamps = Lamps(cam);
            var toWorld = cam.cameraToWorldMatrix;
            for (int i = 0; i < lamps; i++)
            {
                var at = toWorld.MultiplyPoint(lightPositions[i]);
                worldLamps[i] = new Vector4(at.x, at.y, at.z, lightPositions[i].w);
            }
            if (!sun)
                foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (light.type == LightType.Directional) sun = light;
            var rays = RenderTexture.GetTemporary(new RenderTextureDescriptor(w, h, RenderTextureFormat.ARGB32, 0) { enableRandomWrite = true });
            traced = RayTracing.Render(cam, rays, worldLamps, lamps, sun);
            if (traced) Graphics.Blit(rays, soft, material, 1);
            RenderTexture.ReleaseTemporary(rays);
        }
        else RayTracing.Release();
#endif
        if (occlusion && !traced)
        {
            Graphics.Blit(source, raw, material, 4);
            Graphics.Blit(raw, soft, material, 1);
        }

        var scatter = RenderTexture.GetTemporary(w, h, 0, source.format);
        var volume = RenderTexture.GetTemporary(w, h, 0, source.format);
        if (haze)
        {
            material.SetFloat("_LightCount", Lamps(GetComponent<Camera>()));
            material.SetVectorArray("_LightPos", lightPositions);
            material.SetVectorArray("_LightColor", lightColors);
            Graphics.Blit(source, scatter, material, 5);
            Graphics.Blit(scatter, volume, material, 1);
        }

        int mips = occlusion ? levels.Length : 3; // brilho mais curto no notebook
        LampShadows();
        for (int i = 0; i < mips; i++)
        {
            levels[i] = RenderTexture.GetTemporary(Mathf.Max(1, source.width >> (i + 1)), Mathf.Max(1, source.height >> (i + 1)), 0, source.format);
            Graphics.Blit(i == 0 ? source : levels[i - 1], levels[i], material, i == 0 ? 0 : 1);
        }
        for (int i = mips - 2; i >= 0; i--) Graphics.Blit(levels[i + 1], levels[i], material, 2);
        material.SetTexture("_Bloom", s.bloom ? (Texture)levels[0] : Texture2D.blackTexture);
        material.SetTexture("_AO", occlusion || traced ? (Texture)soft : Texture2D.whiteTexture);
        material.SetFloat("_Grain", Time.unscaledTime % 10);
        material.SetFloat("_GrainAmount", s.grain && !Dlss.Active ? 1 : 0); // o DLSS borraria o ruído
        material.SetFloat("_Vignette", s.vignette ? 1 : 0);
        material.SetFloat("_Sharp", s.sharpness * 1.2f);
        material.SetFloat("_Bright", s.brightness);
        material.SetFloat("_Gamma", s.gamma);
        material.SetFloat("_Contrast", s.contrast);
        material.SetFloat("_Saturation", s.saturation);
        material.SetFloat("_Blind", s.colorblind);
        material.SetTexture("_Volume", haze ? (Texture)volume : Texture2D.blackTexture);
        material.SetColor("_Grade", Color.Lerp(Color.white, Flora.Glow, 0.22f));
        material.SetFloat("_Fury", Anomaly.Furious ? s.reduceFlashes ? 0.35f : 0.6f + Mathf.Sin(Time.unscaledTime * 8) * 0.15f : 0);
        var graded = RenderTexture.GetTemporary(source.width, source.height, 0);
        Graphics.Blit(source, graded, material, 3);
        var blurred = RenderTexture.GetTemporary(source.width, source.height, 0);
        var picture = motion.Apply(cam, graded, blurred) ? blurred : graded;
        // Com DLSS o próprio DLSS suaviza as bordas.
        if (s.aa > 0 && !Dlss.Active) Graphics.Blit(picture, destination, material, 6); // FXAA: barato
        else Graphics.Blit(picture, destination);
#if !GAMECAGE_SIM
        if (Dlss.Active && scaled) CopyForUpscale(source);
        else ReleaseCopies();
#endif
        RenderTexture.ReleaseTemporary(blurred);
        RenderTexture.ReleaseTemporary(graded);
        RenderTexture.ReleaseTemporary(scatter);
        RenderTexture.ReleaseTemporary(volume);
        for (int i = 0; i < mips; i++) RenderTexture.ReleaseTemporary(levels[i]);
        RenderTexture.ReleaseTemporary(raw);
        RenderTexture.ReleaseTemporary(soft);
    }
}

