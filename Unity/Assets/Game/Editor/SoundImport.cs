using UnityEditor;
using UnityEngine;

/// <summary>How sounds are packed: long ones stay compressed in memory, short ones are ready to play at once.</summary>
public sealed class SoundImport : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.Contains("Resources/Sound/")) return; var a = (AudioImporter)assetImporter; var s = a.defaultSampleSettings; string name = System.IO.Path.GetFileName(assetPath);
        bool endless = name.StartsWith("music_") || name.StartsWith("amb_"); s.loadType = endless ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = endless ? 0.62f : 0.80f; s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate; a.defaultSampleSettings = s;
    }
}
