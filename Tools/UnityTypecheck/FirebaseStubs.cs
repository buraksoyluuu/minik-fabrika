// Firebase Unity API'sinin derleme denetimi için asgari taslağı (gerçek paket CI'da indirilir).
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace Firebase
{
    public enum DependencyStatus { Available, UnavailableOther }
    public sealed class FirebaseApp { public static Task<DependencyStatus> CheckAndFixDependenciesAsync() => Task.FromResult(DependencyStatus.Available); }
}
namespace Firebase.Extensions
{
    public static class TaskExtension
    {
        public static Task ContinueWithOnMainThread<T>(this Task<T> t, Action<Task<T>> a) => t;
        public static Task ContinueWithOnMainThread(this Task t, Action<Task> a) => t;
    }
}
namespace Firebase.Analytics
{
    public enum ConsentType { AdStorage, AnalyticsStorage, AdUserData, AdPersonalization }
    public enum ConsentStatus { Granted, Denied }
    public class Parameter { public Parameter(string n, string v) { } public Parameter(string n, long v) { } public Parameter(string n, double v) { } }
    public static class FirebaseAnalytics
    {
        public static void SetConsent(IDictionary<ConsentType, ConsentStatus> c) { }
        public static void SetUserProperty(string n, string v) { }
        public static void SetAnalyticsCollectionEnabled(bool e) { }
        public static void LogEvent(string n, params Parameter[] p) { }
    }
}
namespace Firebase.Crashlytics
{
    public static class Crashlytics
    {
        public static bool ReportUncaughtExceptionsAsFatal { get; set; }
        public static void SetCustomKey(string k, string v) { }
        public static void Log(string m) { }
    }
}
namespace Firebase.RemoteConfig
{
    public class ConfigSettings { public ulong MinimumFetchIntervalInMilliseconds { get; set; } public ulong FetchTimeoutInMilliseconds { get; set; } }
    public struct ConfigValue { public string StringValue => ""; }
    public sealed class FirebaseRemoteConfig
    {
        public static FirebaseRemoteConfig DefaultInstance => new FirebaseRemoteConfig();
        public IEnumerable<string> Keys => new string[0];
        public ConfigValue GetValue(string k) => default;
        public Task SetConfigSettingsAsync(ConfigSettings s) => Task.CompletedTask;
        public Task<bool> FetchAndActivateAsync() => Task.FromResult(true);
    }
}
