using System.Collections.Generic;
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace MinikFabrika.Game
{
    /// <summary>
    /// Sesli anlatım: cihazın kendi metin okuma motoru (Android TextToSpeech, iOS AVSpeechSynthesizer).
    /// Çevrimdışı çalışır, hiçbir veri gönderilmez. Okuma bilmeyen çocuklar için Vida'nın her cümlesi okunur.
    /// Seçili dilde ses yoksa Available=false: ayarlardaki anahtar gizlenir.
    /// </summary>
    public static class Speech
    {
        private static bool _ready, _langOk;
        private static string _lang;
        public static bool Available => _ready && _langOk;
        public static string Last { get; private set; }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int MFHasVoice(string lang);
        [DllImport("__Internal")] private static extern void MFSpeak(string text, string lang, float rate, float pitch);
        [DllImport("__Internal")] private static extern void MFStopSpeaking();
        [DllImport("__Internal")] private static extern void MFAudioSetup();
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject _tts;
        private sealed class InitListener : AndroidJavaProxy
        {
            public InitListener() : base("android.speech.tts.TextToSpeech$OnInitListener") { }
            public void onInit(int status) { _ready = status == 0; if (_ready) SetLang(_lang ?? Loc.Lang); }
        }
#endif

        public static void Init()
        {
            _lang = Loc.Lang;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                var act = up.GetStatic<AndroidJavaObject>("currentActivity");
                _tts = new AndroidJavaObject("android.speech.tts.TextToSpeech", act, new InitListener());
            }
            catch (Exception e) { Debug.LogWarning("[Speech] " + e.Message); }
#elif UNITY_IOS && !UNITY_EDITOR
            _ready = true; SetLang(_lang);
#endif
        }

        // Vida küçük bir robot: ses ince ve çocuksu, biraz yavaş (okuma bilmeyenler takip edebilsin)
        private const float Pitch = 1.42f, Rate = 0.94f;

#if UNITY_ANDROID && !UNITY_EDITOR
        /// <summary>Cihazda o dil için kurulu en kaliteli çevrimdışı sesi seçer (varsayılan ses çoğu zaman en düşük kalitedir).</summary>
        private static void PickBestVoice(string lang)
        {
            try
            {
                using var set = _tts.Call<AndroidJavaObject>("getVoices");
                if (set == null) return;
                var voices = set.Call<AndroidJavaObject[]>("toArray");
                AndroidJavaObject best = null; int bestQ = -1;
                foreach (var v in voices)
                {
                    using var vl = v.Call<AndroidJavaObject>("getLocale");
                    if (vl.Call<string>("getLanguage") != lang) continue;
                    if (v.Call<bool>("isNetworkConnectionRequired")) continue;   // çevrimdışı ve veri göndermeyen ses
                    using var feats = v.Call<AndroidJavaObject>("getFeatures");
                    if (feats != null && feats.Call<bool>("contains", "notInstalled")) continue;
                    int q = v.Call<int>("getQuality");
                    if (q > bestQ) { bestQ = q; best = v; }
                }
                if (best != null) { _tts.Call<int>("setVoice", best); Debug.Log($"[Speech] ses: {best.Call<string>("getName")} kalite {bestQ}"); }
            }
            catch (Exception e) { Debug.LogWarning("[Speech] ses seçimi: " + e.Message); }
        }
#endif

        /// <summary>Dil değişince (ebeveyn köşesi) çağrılır.</summary>
        public static void SetLang(string lang)
        {
            _lang = lang;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_tts == null || !_ready) return;
            try
            {
                var (l, c) = Region(lang);
                using var loc = new AndroidJavaObject("java.util.Locale", l, c);
                int r = _tts.Call<int>("setLanguage", loc);
                _langOk = r >= 0;   // LANG_MISSING_DATA = -1, LANG_NOT_SUPPORTED = -2
                if (_langOk) PickBestVoice(l);
                _tts.Call<int>("setSpeechRate", Rate);
                _tts.Call<int>("setPitch", Pitch);
                Debug.Log($"[Speech] {lang} {(_langOk ? "hazır" : "ses yok")}");
            }
            catch (Exception e) { _langOk = false; Debug.LogWarning("[Speech] " + e.Message); }
#elif UNITY_IOS && !UNITY_EDITOR
            MFAudioSetup();   // ses oturumu: sessiz moddan bağımsız çal, kesintiden sonra geri gel
            _langOk = MFHasVoice(Bcp(lang)) == 1;
#endif
        }

        private static (string, string) Region(string lang) =>
            lang == "tr" ? ("tr", "TR") : lang == "es" ? ("es", "ES") : lang == "de" ? ("de", "DE") : lang == "ar" ? ("ar", "SA") : ("en", "US");
        private static string Bcp(string lang) { var (l, c) = Region(lang); return l + "-" + c; }

        private static AudioSource _voice;
        private static float _lastAt = -10f;
        /// <summary>Bu dilde kayıtlı Vida sesi var mı (cihaz sesi olmasa da anlatım çalışır).</summary>
        public static bool HasRecorded => _hasRec.TryGetValue(Loc.Lang, out var h) ? h : (_hasRec[Loc.Lang] = Resources.Load<AudioClip>($"voice/{Loc.Lang}/onb_vida_door") != null);
        private static readonly System.Collections.Generic.Dictionary<string, bool> _hasRec = new System.Collections.Generic.Dictionary<string, bool>();

        /// <summary>
        /// Stüdyo kaydı: Resources/voice/{dil}/{anahtar, nokta yerine _} varsa o çalar (Tools/voice/README.md), yoksa cihaz sesi okur.
        /// Kayıt sanatçısının replik listesi: Tools/voice/lines_{dil}.csv.
        /// </summary>
        private static bool PlayRecorded(string text)
        {
            if (!Loc.KeyOf.TryGetValue(text, out var key)) return false;
            var clip = Resources.Load<AudioClip>($"voice/{Loc.Lang}/{key.Replace('.', '_')}");
            if (clip == null) return false;
            if (_voice == null && App.I != null) { _voice = App.I.gameObject.AddComponent<AudioSource>(); _voice.playOnAwake = false; }
            if (_voice == null) return false;
            Stop();
            // 5–6 yaş: cümleler biraz daha yavaş (test: hızlı geliyordu)
            int ka = App.I != null ? App.I.Profile.KidAge : 0;
            _voice.pitch = ka > 0 && ka < 7 ? 0.93f : 1f;
            _voice.clip = clip; _voice.Play();
            return true;
        }

        /// <summary>Uygulama öne geldiğinde ses oturumunu tazeler (iOS).</summary>
        public static void RefreshAudio()
        {
#if UNITY_IOS && !UNITY_EDITOR
            MFAudioSetup();
#endif
        }

        private static readonly HashSet<string> _once = new HashSet<string>();
        /// <summary>Bu oturumda bir kez: ekran her açıldığında aynı uzun cümle tekrar okunmasın (yazı ekranda kalır).</summary>
        public static void SayOnce(string text) { if (string.IsNullOrEmpty(text) || !_once.Add(text)) return; Say(text); }

        /// <summary>Çocuk hoparlöre dokundu: aynı cümle hemen yeniden okunur.</summary>
        public static void Replay(string text) { Last = null; Say(text); }

        public static void Say(string text)
        {
            // Aynı cümle art arda (ör. ekran yenilenince) tekrar okunmaz; yeni cümle eskisini her zaman keser.
            if (text == Last && Time.unscaledTime - _lastAt < 1.5f) return;
            Last = text; _lastAt = Time.unscaledTime;
            if (App.I == null || !App.I.Profile.Settings.Voice || string.IsNullOrEmpty(text)) return;
            if (PlayRecorded(text)) { Audio.DuckForVoice(_voice.clip.length + 0.2f); return; }
            Stop();   // kayıtlı Vida sesi çalıyorsa cihaz sesiyle üst üste binmesin
            // Bu dilde Vida kaydı varsa kaydı olmayan cümleyi cihaz sesi OKUMAZ: iki farklı ses ("iki kişi") duyulmasın.
            if (HasRecorded) return;
            if (!Available) return;
            Audio.DuckForVoice(0.6f + text.Length * 0.075f);
            text = text.Replace("·", ",");
#if UNITY_ANDROID && !UNITY_EDITOR
            try { using var b = new AndroidJavaObject("android.os.Bundle"); _tts.Call<int>("speak", text, 0, b, "mf"); }
            catch (Exception e) { Debug.LogWarning("[Speech] " + e.Message); }
#elif UNITY_IOS && !UNITY_EDITOR
            MFSpeak(text, Bcp(_lang), Rate, Pitch);
#endif
        }

        /// <summary>Son cümleyi tekrar okur (Vida'ya dokununca).</summary>
        public static void Repeat() { if (Last != null) { _lastAt = -10f; Say(Last); } }

        public static void Stop()
        {
            if (_voice != null && _voice.isPlaying) _voice.Stop();
#if UNITY_ANDROID && !UNITY_EDITOR
            try { _tts?.Call<int>("stop"); } catch { }
#elif UNITY_IOS && !UNITY_EDITOR
            MFStopSpeaking();
#endif
        }
    }
}
