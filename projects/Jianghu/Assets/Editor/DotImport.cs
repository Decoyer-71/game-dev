using UnityEditor;
using UnityEngine;

/// <summary>
/// 도트 그림의 임포트 설정 — 번지지 않게, 눌리지 않게. 도트 시트 · 무대 · 이펙트 · 화면 틀은 넣기만 하면 된다.
/// </summary>
internal sealed class DotImport : AssetPostprocessor
{
    /// <summary>땅을 그 자리에서 칠하느라 코드가 점을 읽는다(GroundPainter).</summary>
    private const string Tiles = "Assets/Resources/Stage/Tiles/";

    /// <summary>굴곡(노멀맵). 색이 아니라 방향이라 감마를 걸지 않는다.</summary>
    private const string Relief = "Assets/Resources/Relief/";

    private static readonly string[] Folders =
    {
        "Assets/Resources/Dots/", "Assets/Resources/Stage/Sets/", "Assets/Resources/Stage/Fx/", "Assets/Resources/Stage/Fields/", Tiles, Relief, "Assets/Resources/Map/", "Assets/Resources/Ui/",
    };

    private void OnPreprocessTexture()
    {
        if (!System.Array.Exists(Folders, assetPath.StartsWith)) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.sRGBTexture = !assetPath.StartsWith(Relief);
        importer.alphaIsTransparency = !assetPath.StartsWith(Relief);
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 4096;
        importer.isReadable = assetPath.StartsWith(Tiles);
        importer.wrapMode = assetPath.EndsWith("/floor.png") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        importer.mipmapEnabled = assetPath.EndsWith("/floor.png");   // 비스듬히 멀어지는 바닥만 자글거린다
    }
}
