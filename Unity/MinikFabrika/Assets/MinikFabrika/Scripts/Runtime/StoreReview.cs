using System;
using MinikFabrika.Core;
using UnityEngine;

namespace MinikFabrika.Game
{
    /// <summary>
    /// Mağaza puanı. Çocuğa sorulmaz: ana ekranda (kural: RateAsk) "Ebeveynler için" kartı çıkar; puanlama
    /// penceresi yalnız ebeveyn kilidinden sonra açılır. iOS: sistem puan penceresi. Android: Play In-App Review;
    /// kütüphane yoksa ya da açılamazsa mağaza sayfası.
    /// </summary>
    public static class StoreReview
    {
        /// <summary>Ana ekran açıldıktan kısa süre sonra: kural uygunsa ve başka pencere yoksa kartı gösterir.</summary>
        public static void MaybeAsk(App app, UiScreen screen)
        {
            if (!RateAsk.Should(app.Profile, DateTime.Now)) return;
            Fx.To(screen.Root, 1.6f, Ease.Linear, _ => { }, () => { if (!screen.Closed) app.Nav.Queue(() =>
            {
                if (screen.Closed || app.Nav.HasModal || !RateAsk.Should(app.Profile, DateTime.Now)) return;
                RateAsk.Asked(app.Profile, DateTime.Now); app.Save();
                Analytics.Track("rate_card", ("n", app.Profile.RateAsks));
                var card = app.Nav.Modal(false);
                Ui.Label(card, Loc.T("rate.title"), 52, Theme.Ink, TextAnchor.MiddleCenter, true);
                Ui.Label(card, Loc.T("rate.body"), 38, Theme.InkSoft, TextAnchor.MiddleCenter);
                Ui.Button(card, Loc.T("rate.yes"), () => { app.Nav.Close(card); Open(app, "card"); }, Theme.Yellow, Theme.Ink, -1, 130, 44);
                Ui.Button(card, Loc.T("rate.later"), () => { app.Nav.Close(card); Analytics.Track("rate_later"); }, Theme.Neutral, Theme.Ink, -1, 110, 40);
            }); }, 0, "rateask");
        }

        /// <summary>Ebeveyn kilidi → puan penceresi. from: "card" | "parent".</summary>
        public static void Open(App app, string from)
        {
            ParentGateModal.Open(app, () =>
            {
                RateAsk.Done(app.Profile); app.Save();
                Analytics.Track("rate_open", ("from", from));
                Launch();
            });
        }

        /// <summary>QA: kilitsiz doğrudan pencere (emülatörde kütüphanenin pakette olduğunu doğrulamak için).</summary>
        public static void QaLaunch() => Launch();

        private static void Launch()
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (!UnityEngine.iOS.Device.RequestStoreReview()) Application.OpenURL("itms-apps://itunes.apple.com/app/id6841653879?action=write-review");
#elif UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                var act = up.GetStatic<AndroidJavaObject>("currentActivity");
                var mgr = new AndroidJavaClass("com.google.android.play.core.review.ReviewManagerFactory").CallStatic<AndroidJavaObject>("create", act);
                Debug.Log("[Review] manager ok");
                var task = mgr.Call<AndroidJavaObject>("requestReviewFlow");
                task.Call<AndroidJavaObject>("addOnCompleteListener", new Done(t =>
                {
                    try
                    {
                        Debug.Log("[Review] flow " + t.Call<bool>("isSuccessful"));
                        if (t.Call<bool>("isSuccessful")) mgr.Call<AndroidJavaObject>("launchReviewFlow", act, t.Call<AndroidJavaObject>("getResult"));
                        else Market();
                    }
                    catch (Exception e) { Debug.LogWarning("[Review] " + e.Message); Market(); }
                }));
            }
            catch (Exception e) { Debug.LogWarning("[Review] " + e.Message); Market(); }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void Market() => Application.OpenURL("market://details?id=" + Application.identifier);

        private sealed class Done : AndroidJavaProxy
        {
            private readonly Action<AndroidJavaObject> _cb;
            public Done(Action<AndroidJavaObject> cb) : base("com.google.android.gms.tasks.OnCompleteListener") { _cb = cb; }
            public void onComplete(AndroidJavaObject task) => _cb(task);
        }
#endif
    }
}
