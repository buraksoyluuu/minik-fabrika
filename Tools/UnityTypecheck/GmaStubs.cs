// Google Mobile Ads Unity API'sinin derleme denetimi için asgari taslağı (gerçek paket Unity'de).
using System;
using System.Collections.Generic;
namespace GoogleMobileAds.Api
{
    public enum TagForChildDirectedTreatment { Unspecified = -1, False = 0, True = 1 }
    public enum TagForUnderAgeOfConsent { Unspecified = -1, False = 0, True = 1 }
    public class MaxAdContentRating { public static MaxAdContentRating G, PG, T, MA; }
    public class RequestConfiguration
    {
        public TagForChildDirectedTreatment? TagForChildDirectedTreatment;
        public TagForUnderAgeOfConsent? TagForUnderAgeOfConsent;
        public MaxAdContentRating MaxAdContentRating;
    }
    public class InitializationStatus { }
    public static class MobileAds
    {
        [Obsolete] public static bool RaiseAdEventsOnUnityMainThread;
        public static void SetRequestConfiguration(RequestConfiguration c) { }
        public static void Initialize(Action<InitializationStatus> cb) { }
    }
    public class AdRequest { public Dictionary<string, string> Extras = new Dictionary<string, string>(); }
    public class AdError { public string GetMessage() => ""; }
    public class LoadAdError : AdError { }
    public class AdValue { public long Value; public string CurrencyCode; }
    public class Reward { public double Amount; public string Type; }
    public class InterstitialAd
    {
        public static void Load(string id, AdRequest r, Action<InterstitialAd, LoadAdError> cb) { }
        public bool CanShowAd() => true;
        public void Show() { }
        public void Destroy() { }
        public event Action OnAdFullScreenContentClosed;
        public event Action<AdError> OnAdFullScreenContentFailed;
        public event Action<AdValue> OnAdPaid;
        void _u() { OnAdFullScreenContentClosed?.Invoke(); OnAdFullScreenContentFailed?.Invoke(null); OnAdPaid?.Invoke(null); }
    }
    public class RewardedAd
    {
        public static void Load(string id, AdRequest r, Action<RewardedAd, LoadAdError> cb) { }
        public bool CanShowAd() => true;
        public void Show(Action<Reward> cb) { }
        public void Destroy() { }
        public event Action OnAdFullScreenContentClosed;
        public event Action<AdError> OnAdFullScreenContentFailed;
        public event Action<AdValue> OnAdPaid;
        void _u() { OnAdFullScreenContentClosed?.Invoke(); OnAdFullScreenContentFailed?.Invoke(null); OnAdPaid?.Invoke(null); }
    }
}
