using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Callbacks;
using UnityEditor.SceneManagement;
using UnityEngine;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

namespace MinikFabrika.EditorTools
{
    /// <summary>
    /// Tek tık build: proje ayarlarını (paket kimliği, ikon, yön, IL2CPP, giriş sistemi) koddan uygular,
    /// sahne yoksa oluşturur, APK/AAB ya da Xcode projesi üretir. CI (GameCI buildMethod) ve menü aynı yolu kullanır.
    /// Menü: Minik Fabrika › Build …
    /// </summary>
    public static class BuildScript
    {
        // Paket kimlikleri Burak'ın kararı: MF_BUNDLE_ID / MF_ANDROID_PACKAGE ortam değişkeni (CI vars) ezer.
        public static string BundleId => Env("MF_BUNDLE_ID", "app.minikfabrika.game");
        public static string AndroidPackage => Env("MF_ANDROID_PACKAGE", "com.kilimgames.minikfabrika");
        public const string ProductName = "Minik Fabrika";
        /// <summary>Önce ortam değişkeni, sonra CI'nin yazdığı ProjectSettings/mf_ids.txt (KEY=değer satırları), sonra varsayılan.</summary>
        private static string Env(string k, string d)
        {
            var v = Environment.GetEnvironmentVariable(k);
            if (!string.IsNullOrEmpty(v)) return v;
            const string f = "ProjectSettings/mf_ids.txt";
            if (File.Exists(f))
                foreach (var line in File.ReadAllLines(f))
                {
                    int i = line.IndexOf('=');
                    if (i > 0 && line.Substring(0, i).Trim() == k && line.Substring(i + 1).Trim().Length > 0) return line.Substring(i + 1).Trim();
                }
            return d;
        }
        public const string Company = "Burak Soylu";
        private const string ScenePath = "Assets/MinikFabrika/Scenes/Main.unity";

        [MenuItem("Minik Fabrika/Proje ayarlarını uygula")]
        public static void Configure()
        {
            PlayerSettings.companyName = Company;
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, AndroidPackage);
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, BundleId);
            var version = Environment.GetEnvironmentVariable("MF_VERSION");
            PlayerSettings.bundleVersion = string.IsNullOrEmpty(version) ? "1.6.7" : version;
            int build = int.TryParse(Environment.GetEnvironmentVariable("MF_BUILD"), out var b) ? b : 1;
            PlayerSettings.Android.bundleVersionCode = build;
            PlayerSettings.iOS.buildNumber = build.ToString();
            PlayerSettings.SplashScreen.show = false;   // Unity 6: açılış logosu isteğe bağlı; çocuk 4 sn siyah ekran beklemesin

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.statusBarHidden = true;

            // Android: IL2CPP + ARM64 (Play zorunluluğu), min API 24
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36; // Play: hedef API ≥ 36
            ConfigureAndroidSymbols();
            // iOS
            PlayerSettings.iOS.targetOSVersionString = "14.0";
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneOnly;   // ilk incelemede iPad ekran görüntüsü/iPad testi gerekmesin
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            var team = Environment.GetEnvironmentVariable("APPLE_TEAM_ID");
            PlayerSettings.iOS.appleDeveloperTeamID = string.IsNullOrEmpty(team) ? "3UTU4G8NGA" : team;

            ConfigureAds();
            ConfigureNotifications();
            SetActiveInputHandlingBoth();
            SetIcon();
            EnsureScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[MF] Proje ayarları uygulandı");
        }

        /// <summary>
        /// Bildirim izni açılışta İSTENMEZ (çocuk uygulaması): yalnız ebeveyn kapısından sonra kod içinden istenir.
        /// Paket ayar sınıfı iç/editör tipinde olduğundan yansıma ile; paket yoksa atlanır.
        /// </summary>
        private static void ConfigureNotifications()
        {
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType("Unity.Notifications.NotificationSettings+iOSSettings");
                var prop = t?.GetProperty("RequestAuthorizationOnAppLaunch", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                if (prop == null) continue;
                prop.SetValue(null, false);
                t.GetProperty("AddRemoteNotificationCapability", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.SetValue(null, false);
                Debug.Log("[MF] Bildirim: açılışta izin isteme kapalı");
                return;
            }
            Debug.LogWarning("[MF] Bildirim ayarı bulunamadı");
        }

        /// <summary>
        /// AdMob uygulama kimlikleri → GoogleMobileAdsSettings (iç sınıf, yansıma ile). Kaynak: Resources/ads.json.
        /// Eklenti yoksa (paket çözülmediyse) sessizce atlanır.
        /// </summary>
        private static void ConfigureAds()
        {
            const string path = "Assets/MinikFabrika/Resources/ads.json";
            var json = File.Exists(path) ? File.ReadAllText(path) : "";
            string Get(string k, string test)
            {
                var m = System.Text.RegularExpressions.Regex.Match(json, "\"" + k + "\"\\s*:\\s*\"([^\"]+)\"");
                return m.Success ? m.Groups[1].Value : test;
            }
            var t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings")).FirstOrDefault(x => x != null);
            var inst = t?.GetMethod("LoadInstance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.Invoke(null, null);
            if (inst == null) { Debug.LogWarning("[MF] GoogleMobileAdsSettings bulunamadı (reklam paketi yok?)"); return; }
            t.GetProperty("GoogleMobileAdsAndroidAppId")?.SetValue(inst, Get("android_app", "ca-app-pub-3940256099942544~3347511713"));
            t.GetProperty("GoogleMobileAdsIOSAppId")?.SetValue(inst, Get("ios_app", "ca-app-pub-3940256099942544~1458002511"));
            EditorUtility.SetDirty((UnityEngine.Object)inst);
            Debug.Log("[MF] AdMob kimlikleri yazıldı");
        }

        /// <summary>Play "yerel hata ayıklama sembolü yok" uyarısı: sembol tablosunu AAB içine koy (Unity 6, yansıma ile; API yoksa atla).</summary>
        private static void ConfigureAndroidSymbols()
        {
            try
            {
                var ubs = Type.GetType("UnityEditor.Android.UserBuildSettings, UnityEditor.Android.Extensions");
                var ds = ubs?.GetNestedType("DebugSymbols");
                var lvl = ds?.GetProperty("level");
                var fmt = ds?.GetProperty("format");
                if (lvl != null) lvl.SetValue(null, Enum.Parse(lvl.PropertyType, "SymbolTable"));
                if (fmt != null) fmt.SetValue(null, Enum.Parse(fmt.PropertyType, "IncludeInBundle"));
                Debug.Log($"[Build] Android symbols: {(lvl != null ? "ok" : "api yok")}");
            }
            catch (Exception e) { Debug.LogWarning("[Build] Android symbols atlandı: " + e.Message); }
        }

        /// <summary>UI olay sistemi eski giriş modülünü kullanıyor: Active Input Handling = Both (2).</summary>
        private static void SetActiveInputHandlingBoth()
        {
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (ps == null) return;
            var so = new SerializedObject(ps);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null || prop.intValue == 2) return;
            prop.intValue = 2;
            so.ApplyModifiedProperties();
        }

        private static void SetIcon()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/MinikFabrika/Art/icon_1024.png");
            if (icon == null) return;
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        }

        /// <summary>Oyun App.Boot ile kendini kurar; build için boş bir sahne yeterli.</summary>
        private static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        [MenuItem("Minik Fabrika/Build Android APK (telefona doğrudan kurulum)")]
        public static void BuildAndroidApk() => BuildAndroid(false);

        [MenuItem("Minik Fabrika/Build Android AAB (Google Play)")]
        public static void BuildAndroidAab() => BuildAndroid(true);

        [MenuItem("Minik Fabrika/Build iOS (Xcode projesi)")]
        public static void BuildIos() => Build(BuildTarget.iOS, "build/iOS/MinikFabrika");

        private static void BuildAndroid(bool aab)
        {
            EditorUserBuildSettings.buildAppBundle = aab;
            var ks = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PATH");
            if (!string.IsNullOrEmpty(ks))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ks;
                PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS");
                PlayerSettings.Android.keyaliasName = Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_NAME");
                PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_PASS");
            }
            Build(BuildTarget.Android, aab ? "build/Android/MinikFabrika.aab" : "build/Android/MinikFabrika.apk");
        }

        /// <summary>CI giriş noktası: -customBuildTarget ya da GameCI'nin -buildTarget argümanına göre.</summary>
        public static void BuildFromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            string Arg(string name) { int i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
            var target = Arg("-buildTarget") ?? Arg("-customBuildTarget") ?? "Android";
            var output = Arg("-customBuildPath");
            if (target.Equals("iOS", StringComparison.OrdinalIgnoreCase)) Build(BuildTarget.iOS, output ?? "build/iOS/MinikFabrika");
            else
            {
                // GameCI: -androidExportType androidAppBundle → AAB; imza anahtarı -androidKeystore* argümanlarıyla gelir.
                bool aab = (Arg("-androidExportType") ?? "").Equals("androidAppBundle", StringComparison.OrdinalIgnoreCase)
                           || Environment.GetEnvironmentVariable("MF_AAB") == "1";
                EditorUserBuildSettings.buildAppBundle = aab;
                var ks = Arg("-androidKeystoreName");
                if (!string.IsNullOrEmpty(ks) && File.Exists(ks))
                {
                    PlayerSettings.Android.useCustomKeystore = true;
                    PlayerSettings.Android.keystoreName = Path.GetFullPath(ks);
                    PlayerSettings.Android.keystorePass = Arg("-androidKeystorePass");
                    PlayerSettings.Android.keyaliasName = Arg("-androidKeyaliasName");
                    PlayerSettings.Android.keyaliasPass = Arg("-androidKeyaliasPass");
                    Debug.Log("[MF] Kalıcı yükleme anahtarıyla imzalanıyor");
                }
                else if (aab) throw new Exception("AAB için imza anahtarı gerekli (ANDROID_SIGNING secret'ı)");
                Build(BuildTarget.Android, output ?? (aab ? "build/Android/MinikFabrika.aab" : "build/Android/MinikFabrika.apk"));
            }
        }

        private static void Build(BuildTarget target, string path)
        {
            Configure();
            // CI: GameCI -androidVersionCode verir (her build'de artan sayı, Play aynı kodu iki kez kabul etmez).
            var cl = Environment.GetCommandLineArgs();
            int vi = Array.IndexOf(cl, "-androidVersionCode");
            if (vi >= 0 && vi + 1 < cl.Length && int.TryParse(cl[vi + 1], out var vcode) && vcode > 0)
                PlayerSettings.Android.bundleVersionCode = vcode;
            // Test APK'sı (mağazaya gitmez): emülatörde çalışsın diye x86_64 de içerir ve QA kancası (MF_QA) derlenir.
            bool testApk = target == BuildTarget.Android && !EditorUserBuildSettings.buildAppBundle;
            if (testApk) PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = target,
                options = BuildOptions.None,
                extraScriptingDefines = testApk ? new[] { "MF_QA" } : null,
            });
            Debug.Log($"[MF] Build {target}: {report.summary.result}, {report.summary.totalSize / (1024 * 1024)} MB → {path}");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

#if UNITY_IOS
        /// <summary>Info.plist: şifreleme beyanı (TestFlight her yüklemede sormasın).</summary>
        [PostProcessBuild(100)]
        public static void OnPostprocess(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            var plistPath = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            // Çocuk uygulaması: ATT/IDFA yok, izleme yok. Firebase Analytics reklam kimliği/kişiselleştirme kapalı.
            plist.root.SetBoolean("GOOGLE_ANALYTICS_ADID_COLLECTION_ENABLED", false);
            plist.root.SetBoolean("GOOGLE_ANALYTICS_IDFV_COLLECTION_ENABLED", false);
            plist.root.SetBoolean("GOOGLE_ANALYTICS_DEFAULT_ALLOW_AD_PERSONALIZATION_SIGNALS", false);
            // Oyunun dilleri: App Store sayfasında 5 dil görünür, iOS "Tercih edilen dil" ayarı ve sistem pencereleri (izin, paylaş) bu dillerde açılır.
            plist.root.SetString("CFBundleDevelopmentRegion", "en");
            var langs = plist.root.CreateArray("CFBundleLocalizations");
            foreach (var l in new[] { "en", "tr", "es", "de", "ar" }) langs.AddString(l);
            plist.WriteToFile(plistPath);
        }
#endif
    }
}
