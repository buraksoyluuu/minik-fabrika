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

        /// <summary>Dil değişince (ebeveyn köşesi) çağrılır.</summary>
        public static void SetLang(string lang)
        {
            _lang = lang;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_tts == null || !_ready) return;
            try
            {
                using var loc = lang == "tr" ? new AndroidJavaObject("java.util.Locale", "tr", "TR") : new AndroidJavaObject("java.util.Locale", "en", "US");
                int r = _tts.Call<int>("setLanguage", loc);
                _langOk = r >= 0;   // LANG_MISSING_DATA = -1, LANG_NOT_SUPPORTED = -2
                _tts.Call<int>("setSpeechRate", 0.92f);
                _tts.Call<int>("setPitch", 1.12f);
                Debug.Log($"[Speech] {lang} {(_langOk ? "hazır" : "ses yok")}");
            }
            catch (Exception e) { _langOk = false; Debug.LogWarning("[Speech] " + e.Message); }
#elif UNITY_IOS && !UNITY_EDITOR
            _langOk = MFHasVoice(lang == "tr" ? "tr-TR" : "en-US") == 1;
#endif
        }

        public static void Say(string text)
        {
            Last = text;
            if (!Available || App.I == null || !App.I.Profile.Settings.Voice || string.IsNullOrEmpty(text)) return;
            text = text.Replace("·", ",");
#if UNITY_ANDROID && !UNITY_EDITOR
            try { using var b = new AndroidJavaObject("android.os.Bundle"); _tts.Call<int>("speak", text, 0, b, "mf"); }
            catch (Exception e) { Debug.LogWarning("[Speech] " + e.Message); }
#elif UNITY_IOS && !UNITY_EDITOR
            MFSpeak(text, _lang == "tr" ? "tr-TR" : "en-US", 0.9f, 1.12f);
#endif
        }

        /// <summary>Son cümleyi tekrar okur (Vida'ya dokununca).</summary>
        public static void Repeat() { if (Last != null) Say(Last); }

        public static void Stop()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try { _tts?.Call<int>("stop"); } catch { }
#elif UNITY_IOS && !UNITY_EDITOR
            MFStopSpeaking();
#endif
        }
    }
}
