using UnityEditor;
using UnityEngine;

namespace MinikFabrika.EditorTools
{
    /// <summary>
    /// Oyun görselleri (Resources/art) için içe aktarma ayarı. Varsayılan ayar dokuyu en yakın 2'nin kuvvetine
    /// ölçekler (ör. 1170×2532 → 1024×2048): oran bozulur, kenarlar bulanır. Burada ölçekleme ve mipmap kapatılır;
    /// arayüz görselleri tasarlandığı oranda ve keskin çizilir.
    /// </summary>
    public sealed class ArtImport : AssetPostprocessor
    {
        public override uint GetVersion() => 2;

        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/art/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.alphaIsTransparency = true;
            ti.maxTextureSize = 4096;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
