using System;
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using MinikFabrika.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MinikFabrika.Game
{
    /// <summary>
    /// "Büyüğüne göster → Paylaş": ekranın resmini telefonun kendi paylaşma menüsüne verir.
    /// Çocuk uygulaması kuralı: yalnız ebeveyn kapısından sonra çağrılır; uygulama hiçbir yere veri göndermez,
    /// nereye paylaşılacağını büyük seçer. Bağlantı içermez.
    /// </summary>
    public static class Share
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void MFShareImage(string path, string text);
#endif
        public static bool Supported => Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer;

        public static void Screen(App app, string text, Action done) => app.StartCoroutine(Run(app, text, done));

        private static IEnumerator Run(App app, string text, Action done)
        {
            yield return null; yield return null;            // kapı penceresi kapansın, düğmeler gizlensin
            yield return new WaitForEndOfFrame();
            string path = null;
            try
            {
                var tex = new Texture2D(UnityEngine.Screen.width, UnityEngine.Screen.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height), 0, 0); tex.Apply();
                var png = tex.EncodeToPNG(); UnityEngine.Object.Destroy(tex);
                path = Path.Combine(Dir(), "minik-fabrika.png");
                File.WriteAllBytes(path, png);
            }
            catch (Exception e) { Debug.LogWarning("[Share] " + e.Message); path = null; }
            done?.Invoke();
            if (path == null) { app.Nav.Toast(Loc.T("atl2.share_fail"), 2.4f); yield break; }
            try { Native(path, text); }
            catch (Exception e) { Debug.LogWarning("[Share] " + e.Message); app.Nav.Toast(Loc.T("atl2.share_fail"), 2.4f); }
        }

        private static string Dir()
        {
            string dir = Application.temporaryCachePath;
#if UNITY_ANDROID && !UNITY_EDITOR
            using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var act = up.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var cache = act.Call<AndroidJavaObject>("getCacheDir"))
                dir = cache.Call<string>("getAbsolutePath");
#endif
            dir = Path.Combine(dir, "share");
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static void Native(string path, string text)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var act = up.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var file = new AndroidJavaObject("java.io.File", path))
            using (var fp = new AndroidJavaClass("androidx.core.content.FileProvider"))
            using (var uri = fp.CallStatic<AndroidJavaObject>("getUriForFile", act, act.Call<string>("getPackageName") + ".mfshare", file))
            using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"))
            using (var clipCls = new AndroidJavaClass("android.content.ClipData"))
            using (var intentCls = new AndroidJavaClass("android.content.Intent"))
            {
                intent.Call<AndroidJavaObject>("setType", "image/png").Dispose();
                intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", uri).Dispose();
                intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text).Dispose();
                using (var clip = clipCls.CallStatic<AndroidJavaObject>("newRawUri", "", uri)) intent.Call("setClipData", clip);
                intent.Call<AndroidJavaObject>("addFlags", 1).Dispose();   // FLAG_GRANT_READ_URI_PERMISSION
                using (var chooser = intentCls.CallStatic<AndroidJavaObject>("createChooser", intent, ""))
                    act.Call("startActivity", chooser);
            }
#elif UNITY_IOS && !UNITY_EDITOR
            MFShareImage(path, text);
#else
            Debug.Log("[Share] " + path);
#endif
        }
    }

    /// <summary>Çocuğun oyuncağa kendi ismini yazması: küçük pencere + telefon klavyesi. İsim yalnız cihazda kalır.</summary>
    public static class NameInput
    {
        public static bool Supported => true;
        /// <summary>QA: klavye olmadan isim vermek için (emülatör testi).</summary>
        public static string QaName;

        public static void Ask(App app, string placeholder, Action<string> done)
        {
            if (!string.IsNullOrEmpty(QaName)) { var q = QaName; QaName = null; done(q); return; }
            var card = app.Nav.Modal(true);
            Ui.Label(card, Loc.T("atl2.name_own_q"), 46, Theme.Ink, TextAnchor.MiddleCenter, true);
            var box = Ui.Box(card, "Input", Color.white, 0, 0, Art.Round); Ui.InkLine(box, 4); Ui.Size(box.gameObject, 560, 110);
            var ph = Ui.Label(box.transform, placeholder, 38, Theme.A(Theme.Ink, 0.4f), TextAnchor.MiddleCenter); Ui.Stretch((RectTransform)ph.transform);
            var txt = Ui.Label(box.transform, "", 54, Theme.Ink, TextAnchor.MiddleCenter, true); Ui.Stretch((RectTransform)txt.transform);
            txt.horizontalOverflow = HorizontalWrapMode.Overflow; txt.supportRichText = false; txt.alignment = TextAnchor.MiddleCenter;
            var f = box.gameObject.AddComponent<InputField>();
            f.textComponent = txt; f.placeholder = ph; f.characterLimit = 12; f.lineType = InputField.LineType.SingleLine;
            f.targetGraphic = box;
            f.shouldHideMobileInput = true;   // klavyenin üstündeki sistem yazı çubuğu gizlenir: isim doğrudan bu kutuda görünür (iOS'ta çift kutu oluyordu)
            // 1.6.2: düğmeler büyüdü ve "Vazgeç" artık çevrili (1.6.1'de ekranda "common.cancel" yazıyordu)
            var row = Ui.HStack(card, 20, 0, TextAnchor.MiddleCenter);
            Ui.Button(row, Loc.T("common.cancel"), () => { Audio.Click(); app.Nav.Close(card); }, Theme.Neutral, Theme.Ink, 300, 124, 42);
            Ui.Button(row, Loc.T("common.ok"), () => { Audio.Click(); var v = f.text; app.Nav.Close(card); done(v); }, Theme.Yellow, Theme.Ink, 340, 124, 48, Art.Icon("check"));
            // klavye açılınca pencere ekranın üst yarısında dursun (düğmeler klavyenin altında kalmasın)
            card.anchoredPosition += new Vector2(0, app.Height * 0.17f);
            f.ActivateInputField();
        }
    }
}
