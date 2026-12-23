using UnityEditor;
using UnityEngine;

/// <summary>
/// 도트 그림의 임포트 설정 — 번지지 않게, 눌리지 않게. 도트 시트와 무대 그림은 넣기만 하면 된다.
/// </summary>
internal sealed class DotImport : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        bool set = assetPath.StartsWith("Assets/Resources/Stage/Sets/");
        if (!set && !assetPath.StartsWith("Assets/Resources/Dots/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = true;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 4096;
        importer.wrapMode = assetPath.EndsWith("/floor.png") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        importer.mipmapEnabled = assetPath.EndsWith("/floor.png");   // 비스듬히 멀어지는 바닥만 자글거린다
    }
}
