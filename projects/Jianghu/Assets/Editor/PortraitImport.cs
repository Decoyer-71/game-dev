using UnityEditor;
using UnityEngine;

/// <summary>
/// 대화 일러스트의 임포트 설정을 손대지 않게 한다. Assets/Resources/Portraits 에 PNG 를 넣기만 하면 된다.
/// </summary>
internal sealed class PortraitImport : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/Portraits/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.npotScale = TextureImporterNPOTScale.None;      // 비율을 지킨다
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = true;                           // 큰 그림을 줄여 보여 주므로 자글거림을 막는다
        importer.filterMode = FilterMode.Trilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 2048;
    }
}
