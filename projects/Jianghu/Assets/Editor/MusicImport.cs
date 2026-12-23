using UnityEditor;
using UnityEngine;

/// <summary>배경음악은 길어서 통째로 풀어 두지 않고 흘려 읽는다.</summary>
public sealed class MusicImport : AssetPostprocessor
{
    private void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Resources/Music/")) return;
        var importer = (AudioImporter)assetImporter;
        AudioImporterSampleSettings how = importer.defaultSampleSettings;
        how.loadType = AudioClipLoadType.Streaming;
        how.compressionFormat = AudioCompressionFormat.Vorbis;
        how.quality = 0.7f;
        importer.defaultSampleSettings = how;
        importer.loadInBackground = true;
    }
}
