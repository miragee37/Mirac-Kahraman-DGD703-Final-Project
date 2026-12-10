// Assets/Game/Audio altındaki .wav dosyaları için içe aktarma kuralları:
// SFX: Decompress On Load (kısa = PCM), 3D için mono; Stings: stereo; Ambiyans: Compressed In Memory (Vorbis); Müzik: Streaming (Vorbis).
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Fener.EditorTools.AudioGen
{
    public class AudioImportRules : AssetPostprocessor
    {
        public override uint GetVersion() => 3;

        void OnPreprocessAudio()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.StartsWith("Assets/Game/Audio/")) return;
            var ai = (AudioImporter)assetImporter;
            var s = ai.defaultSampleSettings;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            float sec = EstimateSeconds(p);
            if (p.Contains("/Music/"))
            {
                ai.forceToMono = false; ai.loadInBackground = true;
                s.loadType = AudioClipLoadType.Streaming; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.6f;
            }
            else if (p.Contains("/Ambience/"))
            {
                ai.forceToMono = false; ai.loadInBackground = true;
                s.loadType = AudioClipLoadType.CompressedInMemory; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.5f;
            }
            else if (p.Contains("/Stings/"))
            {
                ai.forceToMono = false;
                s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.75f;
            }
            else
            {
                ai.forceToMono = true;
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                if (sec <= 1.6f) s.compressionFormat = AudioCompressionFormat.PCM;
                else { s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.75f; }
            }
            ai.defaultSampleSettings = s;
        }

        static float EstimateSeconds(string assetPath)
        {
            try
            {
                string full = Path.Combine(Path.GetDirectoryName(Application.dataPath), assetPath);
                var fi = new FileInfo(full);
                if (!fi.Exists) return 0f;
                return (fi.Length - 44) / (2f * 44100f);   // mono 16-bit tahmini
            }
            catch { return 0f; }
        }
    }
}
