#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;
using UnityEngine;

namespace MinikFabrika.EditorTools
{
    /// <summary>
    /// Android 11+ paket görünürlüğü: metin okuma motoruna (TTS) bağlanabilmek için &lt;queries&gt; bildirimi.
    /// Unity'nin ürettiği unityLibrary manifestine build sırasında eklenir (elle manifest tutulmaz).
    /// </summary>
    public sealed class AndroidManifestPatch : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 10;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var file = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(file)) { Debug.LogWarning("[MF] manifest yok: " + file); return; }
            var xml = File.ReadAllText(file);
            // Çocuklara yönelik uygulama: reklam kimliği (AD_ID) izni kaldırılır (Play Aileler politikası). Reklam SDK'sı ekler, birleştirmede silinir.
            if (!xml.Contains("permission.AD_ID"))
            {
                if (!xml.Contains("xmlns:tools")) xml = xml.Replace("<manifest ", "<manifest xmlns:tools=\"http://schemas.android.com/tools\" ");
                int m = xml.IndexOf("<application", System.StringComparison.Ordinal);
                if (m > 0) xml = xml.Insert(m, "  <uses-permission android:name=\"com.google.android.gms.permission.AD_ID\" tools:node=\"remove\" />\n");
                File.WriteAllText(file, xml);
                Debug.Log("[MF] AD_ID izni kaldırma kuralı eklendi");
            }
            // Firebase Analytics çocuk ayarları: reklam kimliği toplanmaz, reklam kişiselleştirme sinyali kapalı.
            if (!xml.Contains("google_analytics_adid_collection_enabled") && xml.Contains("</application>"))
            {
                const string meta = "    <meta-data android:name=\"google_analytics_adid_collection_enabled\" android:value=\"false\" />\n" +
                                    "    <meta-data android:name=\"google_analytics_default_allow_ad_personalization_signals\" android:value=\"false\" />\n" +
                                    "    <meta-data android:name=\"google_analytics_ssaid_collection_enabled\" android:value=\"false\" />\n";
                xml = xml.Replace("</application>", meta + "  </application>");
                File.WriteAllText(file, xml);
                Debug.Log("[MF] Firebase çocuk ayarları eklendi");
            }
            if (xml.Contains("android.intent.action.TTS_SERVICE")) return;
            const string q = "  <queries>\n    <intent>\n      <action android:name=\"android.intent.action.TTS_SERVICE\" />\n    </intent>\n  </queries>\n";
            int i = xml.IndexOf("<application", System.StringComparison.Ordinal);
            if (i < 0) { Debug.LogWarning("[MF] <application> bulunamadı"); return; }
            File.WriteAllText(file, xml.Insert(i, q));
            Debug.Log("[MF] TTS queries eklendi");
        }
    }
}
#endif
