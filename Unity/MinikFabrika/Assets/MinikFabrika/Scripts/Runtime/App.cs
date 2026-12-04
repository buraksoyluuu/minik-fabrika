using System;
using System.Collections.Generic;
using System.IO;
using MinikFabrika.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MinikFabrika.Game
{
    /// <summary>
    /// Uygulama kökü. Boş bir sahnede Play'e basınca kendini kurar (sahne/prefab gerekmez).
    /// Akış: Kapı (ilk açılış) → Yaş → Fabrika katı. Kurallar Core'da; burası görüntü, girdi ve kayıt.
    /// </summary>
    public sealed class App : MonoBehaviour
    {
        public static App I { get; private set; }

        public Profile Profile { get; private set; }
        public GameConfig Config { get; private set; }
        public Dictionary<string, Recipe> Recipes { get; private set; }
        public Navigator Nav { get; private set; }
        public SaveStore Store { get; private set; }
        public RectTransform CanvasRoot { get; private set; }
        public float Width { get; private set; } = 1080;
        public bool SaveWasRecovered { get; private set; }
        private readonly Dictionary<string, Level> _levels = new Dictionary<string, Level>();

        /// <summary>390 pt tasarım ölçüsünden kanvas birimine (görsel kit ve mockup'lar 390×844).</summary>
        public float K => Width / 390f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("MinikFabrika.App");
            DontDestroyOnLoad(go);
            go.AddComponent<App>();
        }

        private void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            Audio.Init(gameObject);

            Config = GameConfig.Default;
            var rc = Resources.Load<TextAsset>("remote_config_default");
            if (rc != null) Config.Apply(rc.text);
            Recipes = Core.Recipes.Parse(Resources.Load<TextAsset>("recipes").text);

            Store = new SaveStore(Application.persistentDataPath);
            var (p, src, recovered) = Store.Load();
            Profile = p;
            SaveWasRecovered = recovered;
            Analytics.Track("app_start", ("version", Application.version), ("save", src.ToString()));

            Loc.Load(Profile.Settings.Lang);
            ApplySettings();
            BuildCanvas();
        }

        private void Start()
        {
            if (GameConfig.CompareVersions(Application.version, Config.MinSupportedVersion) < 0) { Nav.Show(new UpdateRequiredScreen()); return; }
#if MF_QA
            var qa = QaHook.Read();
            if (!string.IsNullOrEmpty(qa))
            {
                var screen = QaHook.Apply(this, qa);
                if (screen != null) { QaHook.Show(this, screen); return; }
            }
#endif
            GoHome(first: true);
            if (SaveWasRecovered) States.Show(this, "save_recovered", null);
        }

#if MF_QA
        public void ResetProfileForQa() { Profile = new Profile(); Profile.InstallId = Guid.NewGuid().ToString("N"); }
#endif

        public void ApplySettings()
        {
            var s = Profile.Settings;
            Audio.Sfx = s.Sfx;
            Audio.SetMusic(s.Music);
        }

        /// <summary>Kapı / yaş / paydos / fabrika: o an hangisi gerekiyorsa.</summary>
        public void GoHome(bool first = false)
        {
            if (!Profile.IntroSeen) { Nav.Show(new DoorScreen()); return; }
            if (Profile.Age == AgeBand.Unset) { Nav.Show(new AgeScreen(false)); return; }
            if (BreakRules.RestSecondsLeft(Profile, Config, Now) > 0) { Nav.Show(new BreakScreen()); return; }
            Nav.Show(new FactoryScreen());
        }

        public static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        public Level Level(int n) => Level(Profile.LevelId(n));

        public Level Level(string id)
        {
            if (_levels.TryGetValue(id, out var lv)) return lv;
            var ta = Resources.Load<TextAsset>("levels/" + id);
            if (ta == null) return null;
            try { lv = Core.Level.Parse(ta.text); }
            catch (Exception e) { Analytics.Track("level_load_error", ("id", id), ("error", e.Message)); lv = null; }
            _levels[id] = lv;
            return lv;
        }

        public void Save()
        {
            Profile.Seq++;
            Store.Save(Profile);
        }

        private void Update()
        {
            if (Application.isFocused && Profile != null && Profile.Age != AgeBand.Unset)
                BreakRules.AddForeground(Profile, Time.unscaledDeltaTime);
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused || Profile == null) return;
            (Nav?.Current as PlanScreen)?.CancelRun();
            Save();
        }

        private void OnApplicationQuit() { if (Profile != null) Save(); }

        private void BuildCanvas()
        {
            var cgo = new GameObject("Canvas", typeof(RectTransform));
            cgo.transform.SetParent(transform, false);
            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 2340);
            scaler.matchWidthOrHeight = Screen.width > Screen.height * 0.62f ? 1f : 0f;   // tablet: yüksekliğe göre
            cgo.AddComponent<GraphicRaycaster>();
            CanvasRoot = (RectTransform)cgo.transform;
            Width = scaler.matchWidthOrHeight < 0.5f ? 1080f : 2340f * Screen.width / Mathf.Max(1, Screen.height);

            Ui.Panel(CanvasRoot, "Backdrop", Theme.Sky).GetComponent<Image>().raycastTarget = false;
            var safe = Ui.Rect(CanvasRoot, "Safe").Stretch();
            cgo.AddComponent<SafeArea>().Target = safe;
            Nav = new Navigator(this, safe, CanvasRoot);

            if (FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
                DontDestroyOnLoad(es);
            }
        }
    }

    /// <summary>Çentik/ada için güvenli alan (Screen.safeArea) – UAT DEV-08.</summary>
    public sealed class SafeArea : MonoBehaviour
    {
        public RectTransform Target;
        private Rect _last;
        private void Update()
        {
            var sa = Screen.safeArea;
            if (Target == null || sa == _last || Screen.width == 0) return;
            _last = sa;
            Target.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            Target.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            Target.offsetMin = Target.offsetMax = Vector2.zero;
        }
    }

    /// <summary>A/B dosyalı kayıt (Spec 1 §9). Bulut yedeği: iOS cihaz yedeği / Android Auto Backup dosyaları otomatik alır.</summary>
    public sealed class SaveStore
    {
        private readonly string _dir;
        public SaveStore(string dir) { _dir = dir; }
        private string Path(string slot) => System.IO.Path.Combine(_dir, $"save_{slot}.mf");
        private string Read(string slot) { try { return File.Exists(Path(slot)) ? File.ReadAllText(Path(slot)) : null; } catch { return null; } }

        public (Profile, SaveCodec.Source, bool) Load()
        {
            var r = SaveCodec.Choose(Read("A"), Read("B"), null);
            if (r.recovered) Analytics.Track("save_recovered", ("source", r.source.ToString()));
            return r;
        }

        public void Save(Profile p)
        {
            try
            {
                var path = Path(SaveCodec.NextSlot(p));
                var tmp = path + ".tmp";
                File.WriteAllText(tmp, SaveCodec.Encode(p));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch (Exception e) { Debug.LogWarning("[Save] " + e.Message); }
        }

        public void DeleteAll()
        {
            foreach (var s in new[] { "A", "B" }) { try { if (File.Exists(Path(s))) File.Delete(Path(s)); } catch { } }
        }
    }

    /// <summary>
    /// Analitik (Spec 2 §3). Şimdilik konsola yazar; Firebase Analytics (çocuk ayarları) KidsCore entegrasyonunda bağlanır.
    /// Kişisel veri, reklam kimliği ve installId hiçbir olaya eklenmez.
    /// </summary>
    public static class Analytics
    {
        public static void Track(string ev, params (string k, object v)[] ps)
        {
            var sb = new System.Text.StringBuilder("[ev] ").Append(ev);
            foreach (var (k, v) in ps) sb.Append(' ').Append(k).Append('=').Append(v);
            Debug.Log(sb.ToString());
        }
    }

    /// <summary>
    /// Sesli anlatım (cihaz metin okuma). Yerel eklenti bağlanana kadar Available=false: düğmeler gizlenir (UAT MOD-06).
    /// </summary>
    public static class Speech
    {
        public static bool Available => false;
        public static void Say(string text) { if (!Available || !App.I.Profile.Settings.Voice) return; }
    }
}
