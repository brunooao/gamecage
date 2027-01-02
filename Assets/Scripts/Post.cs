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

    RenderTexture scaled;
    Camera presenter;

    // Escala de resolução: o 3D é desenhado num tamanho próprio e uma segunda câmera o leva à tela.
    // A interface continua na resolução do monitor.
    void LateUpdate()
    {
        var cam = GetComponent<Camera>();
        int percent = Settings.S.renderScale;
        int width = Screen.width * percent / 100, height = Screen.height * percent / 100;
        if (percent == 100 || width < 1 || height < 1)
        {
            if (!scaled) return;
            cam.targetTexture = null;
            Release();
            presenter.enabled = false;
            return;
        }
        int samples = Mathf.Max(1, Settings.Msaa);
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
        if (occlusion)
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
        material.SetTexture("_AO", occlusion ? (Texture)soft : Texture2D.whiteTexture);
        material.SetFloat("_Grain", Time.unscaledTime % 10);
        material.SetFloat("_GrainAmount", s.grain ? 1 : 0);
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
        if (s.aa > 0) Graphics.Blit(graded, destination, material, 6); // FXAA: barato
        else Graphics.Blit(graded, destination);
        RenderTexture.ReleaseTemporary(graded);
        RenderTexture.ReleaseTemporary(scatter);
        RenderTexture.ReleaseTemporary(volume);
        for (int i = 0; i < mips; i++) RenderTexture.ReleaseTemporary(levels[i]);
        RenderTexture.ReleaseTemporary(raw);
        RenderTexture.ReleaseTemporary(soft);
    }
}

