using UnityEditor;

/// <summary>
/// Réglages d'import des images dessinées du carnet (icônes et logo) : compression de bonne qualité,
/// mipmaps pour rester nettes en petit, taille d'origine gardée.
/// </summary>
public class ImportDuCarnet : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        bool icone = assetPath.Contains("/Resources/IconesCarnet/");
        bool logo = assetPath.Contains("/Resources/Logo/");
        if (!icone && !logo) return;
        TextureImporter t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.alphaIsTransparency = true;
        t.npotScale = TextureImporterNPOTScale.None;
        t.mipmapEnabled = true;
        t.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
        t.maxTextureSize = 2048;
    }
}
