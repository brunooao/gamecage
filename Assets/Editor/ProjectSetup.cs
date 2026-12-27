using UnityEditor;
using UnityEngine;

// Ajustes que o Unity só aceita pelo editor: cor linear e importação das texturas.
public class ProjectSetup : AssetPostprocessor
{
    [InitializeOnLoadMethod]
    static void Linear()
    {
        if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;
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
