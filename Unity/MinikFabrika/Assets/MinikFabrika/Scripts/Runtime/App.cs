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
        /// <summary>Güvenli alanın kanvas birimindeki yüksekliği (çentik ve gezinme çubuğu hariç).</summary>
        public float Height { get; private set; } = 2340;
        private Image _backdrop;
        public bool SaveWasRecovered { get; private set; }
        private readonly Dictionary<string, Level> _levels = new Dictionary<string, Level>();

        /// <summary>
        /// 390×844 pt tasarımdan kanvas birimine. Genişliğe ve güvenli yüksekliğe sığacak en büyük ölçek:
        /// kısa (16:9) telefonlarda ve tabletlerde alttaki öğeler ekran dışına taşmaz.
        /// </summary>
        public float K => Mathf.Min(Width / 390f, Height / 844f);
        /// <summary>Tasarımın yatayda ortalanması için sol boşluk (geniş ekranda).</summary>
        public float PadX => Mathf.Max(0, (Width - 390f * K) / 2f);

        /// <summary>Durum çubuğu/çentik bölgesi o anki ekranın zemin rengini alır.</summary>
        public void SetBackdrop(Color c) { if (_backdrop != null) _backdrop.color = c; }
        /// <summary>
        /// Çentik bölgesine (ekranın üst yarısına) ayrı renk: sahnesi gökyüzüyle başlayıp zeminle biten ekranlarda (fabrika)
        /// üstte gök, altta zemin rengi görünür. null = tek renk (her ekran değişiminde sıfırlanır).
        /// </summary>
        public void SetBackdropTop(Color? c)
        {
            if (_backdrop == null) return;
            if (_backdropTop == null)
            {
                if (c == null) return;
                _backdropTop = Ui.Panel(_backdrop.transform, "BackdropTop", c.Value).GetComponent<Image>();
                var rt = (RectTransform)_backdropTop.transform; rt.anchorMin = new Vector2(0, 0.5f); rt.anchorMax = new Vector2(1, 1); rt.offsetMin = rt.offsetMax = Vector2.zero;
                _backdropTop.raycastTarget = false;
            }
            _backdropTop.gameObject.SetActive(c != null);
            if (c != null) _backdropTop.color = c.Value;
        }
        private Image _backdropTop;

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
            Profile = p; if (Profile != null) AdRewards.Seen(Profile, System.DateTime.Now);
            if (Profile != null && Profile.Migrate162(System.DateTime.Now)) Store.Save(Profile);
            // 2. gün dönüşü (GA hedef olayı): ilk açılıştan sonraki bir takvim gününde ilk açılış, bir kez
            if (Profile != null && Profile.FirstSeen != "" && string.CompareOrdinal(System.DateTime.Now.ToString("yyyy-MM-dd"), Profile.FirstSeen) > 0 && Profile.SeenIntros.Add("ret_d2"))
            {
                int days = (int)(System.DateTime.Now.Date - System.DateTime.ParseExact(Profile.FirstSeen, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)).TotalDays;
                Analytics.Track("return_d2", ("days", days)); Save();
            }
            SaveWasRecovered = recovered;
            Analytics.Track("app_start", ("version", Application.version), ("save", src.ToString()));

            Loc.Load(Profile.Settings.Lang);
            Analytics.RefreshProps(Profile);
            Speech.Init();
            ApplySettings();
            BuildCanvas();
        }

        private readonly List<Action> _next = new List<Action>();
        /// <summary>Eylemi bir sonraki karede ana iş parçacığında çalıştırır (mağaza geri çağrıları).</summary>
        public void RunNextFrame(Action a) { lock (_next) _next.Add(a); }
        private void RunQueued()
        {
            if (_next.Count == 0) return;
            Action[] list; lock (_next) { list = _next.ToArray(); _next.Clear(); }
            foreach (var a in list) { try { a(); } catch (Exception e) { Debug.LogException(e); } }
        }

        private void Start()
        {
            Shop.Init();
            if (GameConfig.CompareVersions(Application.version, Config.MinSupportedVersion) < 0) { Nav.Show(new UpdateRequiredScreen()); return; }
#if MF_QA
            if (GetComponent<QaProbe>() == null) gameObject.AddComponent<QaProbe>();
            var qa = QaHook.Read();
            if (!string.IsNullOrEmpty(qa))
            {
                var screen = QaHook.Apply(this, qa);
                if (screen != null) { QaHook.Show(this, screen); return; }
            }
#endif
            GoHome(first: true);
            Notify.Reschedule(this);
            if (SaveWasRecovered) States.Show(this, "save_recovered", null);
        }

        /// <summary>İlerlemeyi sıfırla (ebeveyn köşesi, QA). Dil ayarı korunur; uygulama kapanmaz (iOS kuralı).</summary>
        public void ResetProfile()
        {
            var lang = Profile?.Settings.Lang;
            bool full = Profile?.Full ?? false;   // satın alma ilerlemeyle silinmez
            Profile = new Profile();
            Profile.Settings.Lang = lang;
            Profile.Full = full;
            Save();
        }

        public void ApplySettings()
        {
            var s = Profile.Settings;
            Audio.Sfx = s.Sfx;
            Audio.SetMusic(s.Music);
        }

        /// <summary>Son "ev" fabrika mıydı (bulmaca modu) yoksa dükkân mı. Geri düğmeleri buna göre döner.</summary>
        public static bool HomeIsFactory;

        /// <summary>Ev: paydos gerekiyorsa o; yoksa dükkân (ana oyun) ya da en son fabrikadaysa fabrika.</summary>
        /// <summary>Uzak ayar geldi (Firebase Remote Config): kuralları uygula, sürüm kontrolü yap.</summary>
        public void ApplyRemote(string json)
        {
            Config.Apply(json);
            Ads.RaiseConfig();   // canlı reklam anahtarı değiştiyse sağlayıcı doğru birimle yeniden yükler
            Analytics.Track("remote_config", ("min", Config.MinSupportedVersion), ("rec", Config.RecommendedVersion), ("ads", Config.AdsLiveFor(Application.version) ? 1 : 0));
            if (GameConfig.CompareVersions(Application.version, Config.MinSupportedVersion) < 0) { _hardUpdate = true; Nav.CloseAllModals(); Nav.Show(new UpdateRequiredScreen()); return; }
            if (GameConfig.CompareVersions(Application.version, Config.RecommendedVersion) < 0 && !_softShown) _softPending = true;
        }
        private bool _hardUpdate, _softPending, _softShown, _breakWarned;

        public void GoHome(bool first = false)
        {
            if (_hardUpdate) { Nav.Show(new UpdateRequiredScreen()); return; }
            if (_softPending && !first) { _softPending = false; _softShown = true; RunNextFrame(() => UpdateRequiredScreen.Soft(this)); }
            if (BreakRules.RestSecondsLeft(Profile, Config, Now) > 0) { Nav.Show(new BreakScreen()); return; }
            if (HomeIsFactory && !first) { GoFactory(); return; }
            // yaş bir kez sorulur (dükkânın zorluğu da buna göre); eski kayıtlarda yaş grubundan tahmin edilir
            if (Profile.KidAge == 0 && Profile.Age != AgeBand.Unset) { Profile.KidAge = Profile.Age == AgeBand.Age5to8 ? 7 : Profile.Age == AgeBand.Age9to12 ? 10 : 13; Save(); }
            if (Profile.KidAge == 0) { Nav.Show(new AgeScreen(false, toHome: true)); return; }
            Nav.Show(new HomeScreen());
        }

        /// <summary>Fabrika bulmacaları (büyük çocuklar): yaş/mod seçilmemişse önce o sorulur.</summary>
        public void GoFactory()
        {
            HomeIsFactory = true;
            if (Profile.Age == AgeBand.Unset) { Nav.Show(new AgeScreen(false)); return; }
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
            RunQueued();
            if (Application.isFocused && Profile != null)
            {
                BreakRules.Tick(Profile, Config, Now, Time.unscaledDeltaTime, (int)TimeZoneInfo.Local.GetUtcOffset(DateTime.Now).TotalMinutes);   // 1.6.7: uzun aradan / yeni günden sonra sayaç sıfırlanır
                // paydosa 2 dk kala Vida haber verir: çocuk sürprizle kesilmez, son bölümünü bitirir
                bool warn = BreakRules.WarnNow(Profile);
                if (warn && !_breakWarned) { _breakWarned = true; Nav.Toast(Loc.T("break.soon"), 4f); Speech.Say(Loc.T("break.soon")); Analytics.Track("break_warn"); }
                else if (!warn && Profile.PlayedSec < 60) _breakWarned = false;
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused) { Speech.RefreshAudio(); Analytics.Resume(); return; }
            if (Profile == null) return;
            Analytics.Pause();
            (Nav?.Current as PlanScreen)?.CancelRun();
            Save();
            Notify.Reschedule(this);   // son ilerlemeye göre Vida'nın çağrıları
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

            float canvasH = Width * Screen.height / Mathf.Max(1f, Screen.width);
            var sa0 = Screen.safeArea;
            Height = sa0.height > 0 && Screen.height > 0 ? canvasH * sa0.height / Screen.height : canvasH;
            _backdrop = Ui.Panel(CanvasRoot, "Backdrop", Theme.Sky).GetComponent<Image>();
            _backdrop.raycastTarget = false;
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
        /// <summary>Platform sağlayıcısı (Firebase) açılışta takar; oyun derlemesi SDK'ya bağımlı olmaz.</summary>
        public static Action<string, (string k, object v)[]> Sink;

        public static void Track(string ev, params (string k, object v)[] ps)
        {
            var sb = new System.Text.StringBuilder("[ev] ").Append(ev);
            foreach (var (k, v) in ps) sb.Append(' ').Append(k).Append('=').Append(v);
            Debug.Log(sb.ToString());
            try { Sink?.Invoke(ev, ps); } catch (Exception e) { Debug.LogWarning("[ev] sink " + e.Message); }
        }

        /// <summary>Kullanıcı özelliği sağlayıcısı (Firebase SetUserProperty). Kişisel veri değil: yaş grubu, dil, kasaba seviyesi.</summary>
        public static Action<string, string> PropSink;
        private static readonly System.Collections.Generic.Dictionary<string, string> _props = new System.Collections.Generic.Dictionary<string, string>();
        public static void Prop(string name, string value)
        {
            if (_props.TryGetValue(name, out var old) && old == value) return;
            _props[name] = value;
            Debug.Log("[prop] " + name + "=" + value);
            try { PropSink?.Invoke(name, value); } catch (Exception e) { Debug.LogWarning("[prop] sink " + e.Message); }
        }

        /// <summary>Ölçüm için kaba gruplar (ham yaş ya da sayaç gönderilmez).</summary>
        public static void RefreshProps(Profile p)
        {
            if (p == null) return;
            int a = p.KidAge;
            Prop("age_group", a <= 0 ? (p.Age == AgeBand.Unset ? "unset" : p.Age.ToString()) : a <= 6 ? "5_6" : a <= 8 ? "7_8" : a <= 10 ? "9_10" : "11_plus");
            Prop("app_lang", Loc.Lang);
            Prop("town_level", Kasaba.TownLevel(p).ToString());
            int d = p.DesignsMade;
            Prop("designs", d == 0 ? "0" : d <= 2 ? "1_2" : d <= 9 ? "3_9" : "10_plus");
            Prop("packs", p.Packs.Count.ToString());
        }

        // ---- mod süresi: hangi bölümde ne kadar kalınıyor (mode_time: mode, sec) ----
        private static string _mode; private static float _modeAt, _sessionAt = -1; private static int _modes;
        public static string ModeOf(object screen)
        {
            switch (screen?.GetType().Name)
            {
                case "HomeScreen": return "home";
                case "ShopScreen": return "shop";
                case "PlanScreen": case "FactoryScreen": return "factory";
                case "AtolyeScreen": return "atelier";
                case "PlayroomScreen": return "playroom";
                case "VitrinScreen": return "vitrin";
                default: return "other";
            }
        }
        public static void EnterMode(string mode)
        {
            float now = Time.realtimeSinceStartup;
            if (_sessionAt < 0) _sessionAt = now;
            if (mode == _mode) return;
            FlushMode(now);
            _mode = mode; _modeAt = now; _modes++;
        }
        private static void FlushMode(float now)
        {
            if (_mode == null) return;
            int sec = Mathf.RoundToInt(now - _modeAt);
            if (sec >= 1)
            {
                Track("mode_time", ("mode", _mode), ("sec", Mathf.Min(sec, 3600)));
                if (App.I != null && App.I.Profile != null) Bag.Count(App.I.Profile, "sec", Mathf.Min(sec, 3600), System.DateTime.Now);   // ebeveyn özeti: bu hafta oyun süresi
            }
            _modeAt = now;
        }
        /// <summary>Uygulama arka plana: açık modun süresi + oturum özeti yazılır.</summary>
        public static void Pause()
        {
            float now = Time.realtimeSinceStartup;
            FlushMode(now);
            if (_sessionAt >= 0) Track("session_end", ("sec", Mathf.Min(Mathf.RoundToInt(now - _sessionAt), 4 * 3600)), ("modes", _modes), ("last", _mode ?? "none"));
            _sessionAt = -1; _modes = 0;
        }
        /// <summary>Geri gelince yeni oturum sayacı başlar (mod aynı kalır).</summary>
        public static void Resume() { float now = Time.realtimeSinceStartup; _sessionAt = now; _modeAt = now; _modes = _mode == null ? 0 : 1; }
    }

}
