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

    /// <summary>오프닝의 원화. 도트가 아니라 큰 그림이라 매끈하게 두고 눌러 담는다.</summary>
    private const string Opening = "Assets/Resources/Opening/";

    private static readonly string[] Folders =
    {
        "Assets/Resources/Dots/", "Assets/Resources/Stage/Sets/", "Assets/Resources/Stage/Fx/", "Assets/Resources/Stage/Light/", "Assets/Resources/Stage/Seats/", "Assets/Resources/Stage/Thrown", "Assets/Resources/Stage/Fields/", "Assets/Resources/Stage/Models/", Tiles, Relief, "Assets/Resources/Map/", "Assets/Resources/Ui/", "Assets/Resources/Fishing/", "Assets/Resources/Cutin/", "Assets/Resources/Gear/", "Assets/Resources/Goods/", "Assets/Resources/Traits/", "Assets/Resources/Rest/",
    };

    /// <summary>붓으로 그린 것(지도 · 화면 틀)과 큰 그림을 줄여 쓰는 장비 아이콘 · 특성 문양. 매끈하게 줄인다. 승패의 인장만 도트다.</summary>
    private static bool Brushed(string path) =>
        path.StartsWith("Assets/Resources/Stage/Light/") || path.StartsWith("Assets/Resources/Map/") || path.StartsWith("Assets/Resources/Gear/") || path.StartsWith("Assets/Resources/Goods/") || path.StartsWith("Assets/Resources/Traits/") || path.StartsWith("Assets/Resources/Rest/") || path.EndsWith("/ring.png") || path.EndsWith("/rays.png") || path.StartsWith("Assets/Resources/Ui/") && !path.EndsWith("/win.png") && !path.EndsWith("/lose.png");

    private void OnPreprocessTexture()
    {
        var importer = (TextureImporter)assetImporter;
        if (assetPath.StartsWith(Opening))
        {
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            return;
        }
        if (!System.Array.Exists(Folders, assetPath.StartsWith)) return;
        importer.textureType = TextureImporterType.Default;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.sRGBTexture = !assetPath.StartsWith(Relief);
        importer.alphaIsTransparency = !assetPath.StartsWith(Relief);
        importer.filterMode = Brushed(assetPath) ? FilterMode.Trilinear : FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 4096;
        importer.isReadable = assetPath.StartsWith(Tiles);
        importer.wrapMode = assetPath.EndsWith("/floor.png") || assetPath.EndsWith("/rays.png") || assetPath.EndsWith("/miasma.png") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        importer.mipmapEnabled = assetPath.EndsWith("/floor.png") || Brushed(assetPath);   // 비스듬히 멀어지는 바닥과 줄여 쓰는 붓그림만 자글거린다
    }
}
