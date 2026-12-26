using UnityEngine;

// Pós-processamento do pipeline padrão: oclusão de ambiente, bloom em 4 níveis e cor de cinema.
public class Post : MonoBehaviour
{
    Material material;
    readonly RenderTexture[] levels = new RenderTexture[4];

    void OnEnable() => GetComponent<Camera>().depthTextureMode = DepthTextureMode.DepthNormals;

    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (!material) material = new Material(Resources.Load<Shader>("Post"));

        // Oclusão em meia resolução, suavizada antes de aplicar.
        int w = Mathf.Max(1, source.width / 2), h = Mathf.Max(1, source.height / 2);
        var raw = RenderTexture.GetTemporary(w, h, 0);
        var soft = RenderTexture.GetTemporary(w, h, 0);
        Graphics.Blit(source, raw, material, 4);
        Graphics.Blit(raw, soft, material, 1);

        for (int i = 0; i < levels.Length; i++)
        {
            levels[i] = RenderTexture.GetTemporary(Mathf.Max(1, source.width >> (i + 1)), Mathf.Max(1, source.height >> (i + 1)), 0, source.format);
            Graphics.Blit(i == 0 ? source : levels[i - 1], levels[i], material, i == 0 ? 0 : 1);
        }
        for (int i = levels.Length - 2; i >= 0; i--) Graphics.Blit(levels[i + 1], levels[i], material, 2);
        material.SetTexture("_Bloom", levels[0]);
        material.SetTexture("_AO", soft);
        material.SetFloat("_Grain", Time.unscaledTime % 10);
        Graphics.Blit(source, destination, material, 3);
        foreach (var level in levels) RenderTexture.ReleaseTemporary(level);
        RenderTexture.ReleaseTemporary(raw);
        RenderTexture.ReleaseTemporary(soft);
    }
}
