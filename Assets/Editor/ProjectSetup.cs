using UnityEditor;
using UnityEngine;

// Ajustes que o Unity só aceita pelo editor: cor linear e importação das texturas.
public class ProjectSetup : AssetPostprocessor
{
    [InitializeOnLoadMethod]
    static void Linear()
    {
        if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;
        // DirectX 12 é necessário para o ray tracing; o 11 fica de reserva para placas antigas.
        const BuildTarget windows = BuildTarget.StandaloneWindows64;
        var apis = PlayerSettings.GetGraphicsAPIs(windows);
        if (PlayerSettings.GetUseDefaultGraphicsAPIs(windows) || apis.Length == 0 || apis[0] != UnityEngine.Rendering.GraphicsDeviceType.Direct3D12)
        {
            PlayerSettings.SetUseDefaultGraphicsAPIs(windows, false);
            PlayerSettings.SetGraphicsAPIs(windows, new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D12, UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 });
        }
    }

    void OnPreprocessTexture()
    {
        var importer = (TextureImporter)assetImporter;
        if (assetPath.StartsWith("Assets/Resources/Icons/"))
        {
            // Arte de interface: sem mipmaps, sem repetir e sem forçar potência de dois.
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            return;
        }
        if (!assetPath.StartsWith("Assets/Resources/Tex/")) return;
        // O mapa de normais/rugosidade é dado, não cor: não pode passar por conversão.
        importer.sRGBTexture = !assetPath.EndsWith("_N.png");
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = false;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.anisoLevel = 8;
        importer.maxTextureSize = 1024;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
