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
