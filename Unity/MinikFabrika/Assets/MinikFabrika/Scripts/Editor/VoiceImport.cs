using UnityEditor;
using UnityEngine;

namespace MinikFabrika.EditorTools
{
    /// <summary>
    /// Vida'nın kayıtları (Resources/voice) için içe aktarma ayarı. Unity varsayılanı Vorbis %100 kalite ve
    /// "Decompress On Load" (açılışta tamamı RAM'e açılır) — uygulamayı ve belleği gereksiz şişirir.
    /// Konuşma için mono, Vorbis %50, belleğe sıkıştırılmış yükleme yeterli; önceden yüklenir, gecikmesiz çalar.
    /// </summary>
    public sealed class VoiceImport : AssetPostprocessor
    {
        public override uint GetVersion() => 1;

        private void OnPreprocessAudio()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/voice/")) return;
            var ai = (AudioImporter)assetImporter;
            ai.forceToMono = true;
            ai.loadInBackground = false;
            var s = ai.defaultSampleSettings;
            s.loadType = AudioClipLoadType.CompressedInMemory;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.5f;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            s.preloadAudioData = true;
            ai.defaultSampleSettings = s;
            ai.ClearSampleSettingOverride("Android");
            ai.ClearSampleSettingOverride("iOS");
        }
    }
}
