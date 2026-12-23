using UnityEditor;
using UnityEngine;

/// <summary>
/// 도트 그림의 임포트 설정 — 번지지 않게, 눌리지 않게. 도트 시트 · 무대 · 이펙트 · 화면 틀은 넣기만 하면 된다.
/// </summary>
internal sealed class DotImport : AssetPostprocessor
{
    private static readonly string[] Folders =
    {
        "Assets/Resources/Dots/", "Assets/Resources/Stage/Sets/", "Assets/Resources/Stage/Fx/", "Assets/Resources/Ui/",
    };

    private void OnPreprocessTexture()
    {
        if (!System.Array.Exists(Folders, assetPath.StartsWith)) return;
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
