// AdMob sağlayıcısı (Google Mobile Ads Unity eklentisi). Oyun derlemesi (asmdef) eklentiye bağımlı olmasın diye
// burada, Assembly-CSharp'ta durur ve açılışta Ads.Provider'a kendini takar. Çocuklara yönelik ayarlar sabittir:
// çocuk etiketi + rıza yaşı altı + en fazla "G" içerik + kişiselleştirilmemiş reklam (KVKK/COPPA, Play Aileler).
#if MF_ADMOB
using System;
using GoogleMobileAds.Api;
using MinikFabrika.Game;
using UnityEngine;

namespace MinikFabrika.AdsImpl
{
    public sealed class AdMobProvider : Ads.IProvider
    {
        // Google'ın herkese açık test birimleri (test APK'sı ve "ads.json: live=false" iken)
#if UNITY_ANDROID
        private const string TestInter = "ca-app-pub-3940256099942544/1033173712", TestReward = "ca-app-pub-3940256099942544/5224354917";
        private const string Plat = "android_";
#else
        private const string TestInter = "ca-app-pub-3940256099942544/4411468910", TestReward = "ca-app-pub-3940256099942544/1712485313";
        private const string Plat = "ios_";
#endif
        private InterstitialAd _inter;
        private RewardedAd _reward;
        private bool _inited, _loadingI, _loadingR;
        private int _failI, _failR;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Application.isEditor) return;
            var p = new AdMobProvider();
            Ads.Provider = p;
            p.Init();
        }

        private static string Cfg(string key)
        {
            var t = Resources.Load<TextAsset>("ads");
            if (t == null) return null;
            var m = System.Text.RegularExpressions.Regex.Match(t.text, "\"" + key + "\"\\s*:\\s*\"?([^\",}]+)\"?");
            return m.Success ? m.Groups[1].Value.Trim() : null;
        }

        /// <summary>Yayına kadar test birimleri: kendi gerçek reklamına dokunmak AdMob politikasına aykırı.</summary>
        private static bool Live
        {
            get
            {
#if MF_QA
                return false;
#else
                // 1.6.2: iOS'ta gerçek reklam açık (ads.json "live_ios"); Android üretime çıkana kadar test biriminde kalır
                // ("live_android" ya da uzaktan anahtar ads_live_upto_android). Uzaktan "off" her platformda test reklamına döndürür.
                var cfg = App.I != null ? App.I.Config : null;
                if (cfg != null && cfg.AdsForcedOff) return false;
#if UNITY_IOS
                bool built = Cfg("live_ios") == "true";
#else
                bool built = Cfg("live_android") == "true";
#endif
                return built || Cfg("live") == "true" || (cfg != null && cfg.AdsLiveFor(Application.version));
#endif
            }
        }
        private static string InterId => Live ? Cfg(Plat + "interstitial") ?? TestInter : TestInter;
        private static string RewardId => Live ? Cfg(Plat + "rewarded") ?? TestReward : TestReward;

        private bool _liveAtLoad;
        /// <summary>Uzaktan anahtar değişti: test birimiyle yüklenmiş reklam atılır, doğru birimle yeniden yüklenir.</summary>
        private void OnConfig()
        {
            if (!_inited || Live == _liveAtLoad) return;
            _liveAtLoad = Live;
            if (_inter != null) { _inter.Destroy(); _inter = null; }
            if (_reward != null) { _reward.Destroy(); _reward = null; }
            LoadInter(); LoadReward(); Ads.RaiseChanged();
        }

        private void Init()
        {
            Ads.ConfigChanged += OnConfig;
#pragma warning disable 618
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
#pragma warning restore 618
            MobileAds.SetRequestConfiguration(new RequestConfiguration
            {
                TagForChildDirectedTreatment = TagForChildDirectedTreatment.True,
                TagForUnderAgeOfConsent = TagForUnderAgeOfConsent.True,
                MaxAdContentRating = MaxAdContentRating.G,
            });
            MobileAds.Initialize(_ => { _inited = true; _liveAtLoad = Live; LoadInter(); LoadReward(); });
        }

        private static AdRequest Request()
        {
            var r = new AdRequest();
            r.Extras.Add("npa", "1");                 // kişiselleştirilmemiş
            r.Extras.Add("max_ad_content_rating", "G");
            return r;
        }

        private static float Backoff(int n) => Mathf.Min(120f, 5f * (1 << Mathf.Min(n, 5)));
        private static void Later(float sec, Action a)
        {
            var app = App.I; if (app == null) return;
            app.StartCoroutine(Wait(sec, a));
        }
        private static System.Collections.IEnumerator Wait(float s, Action a) { yield return new WaitForSecondsRealtime(s); a(); }

        private void LoadInter()
        {
            if (!_inited || _loadingI || Ads.Off) return;
            _loadingI = true;
            InterstitialAd.Load(InterId, Request(), (ad, err) =>
            {
                _loadingI = false;
                if (err == null && ad != null) { _inter = ad; _failI = 0; return; }
                Debug.LogWarning("[Ads] geçiş yüklenemedi: " + err?.GetMessage());
                Later(Backoff(_failI++), LoadInter);
            });
        }

        private void LoadReward()
        {
            if (!_inited || _loadingR) return;
            _loadingR = true;
            RewardedAd.Load(RewardId, Request(), (ad, err) =>
            {
                _loadingR = false;
                if (err == null && ad != null) { _reward = ad; _failR = 0; Ads.RaiseChanged(); return; }
                Debug.LogWarning("[Ads] ödüllü yüklenemedi: " + err?.GetMessage());
                Later(Backoff(_failR++), LoadReward);
            });
        }

        public bool Ready => _inter != null && _inter.CanShowAd();
        public bool RewardReady => _reward != null && _reward.CanShowAd();

        public void Show(Action done)
        {
            var ad = _inter; _inter = null;
            if (ad == null || !ad.CanShowAd()) { done(); LoadInter(); return; }
            bool fired = false;
            void Finish() { if (fired) return; fired = true; ad.Destroy(); LoadInter(); done(); }
            ad.OnAdFullScreenContentClosed += Finish;
            ad.OnAdFullScreenContentFailed += _ => Finish();
            ad.OnAdPaid += v => Ads.Paid("interstitial", v.Value / 1_000_000.0, v.CurrencyCode);
            ad.Show();
        }

        public void ShowRewarded(Action<bool> done)
        {
            var ad = _reward; _reward = null;
            if (ad == null || !ad.CanShowAd()) { done(false); LoadReward(); return; }
            bool earned = false, fired = false;
            void Finish() { if (fired) return; fired = true; ad.Destroy(); LoadReward(); done(earned); }
            ad.OnAdFullScreenContentClosed += Finish;
            ad.OnAdFullScreenContentFailed += _ => Finish();
            ad.OnAdPaid += v => Ads.Paid("rewarded", v.Value / 1_000_000.0, v.CurrencyCode);
            ad.Show(_ => earned = true);
        }
    }
}
#endif
