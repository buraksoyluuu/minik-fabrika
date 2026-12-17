using System;
using MinikFabrika.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MinikFabrika.Game
{
    /// <summary>İsteğe bağlı ödüllü reklam düğmeleri (sınırlar AdRewards'ta). Reklamsız aile ödülü reklamsız alır.</summary>
    public static class AdUi
    {
        public static bool Free(Profile p) => Ads.Enabled && (p.NoAds || p.HasFull);
        /// <summary>7 yaş altı: ödüllü reklam gösterilmez (1.6.2). Haftanın oyuncağı bedava gelir; jeton karşılığı reklam düğmeleri görünmez.</summary>
        public static bool Young(Profile p) => !AdRewards.RewardedAllowed(p);
        public static bool Available(Profile p) => Ads.RewardReady || Free(p);

        /// <summary>"Reklam izle, +15 jeton" (koşullar uygunsa). onDone: jeton verildikten sonra.</summary>
        public static Button TopUpButton(Transform card, App app, Action onDone)
        {
            var p = app.Profile;
            if (!Available(p) || !AdRewards.CanTopUp(p, DateTime.Now)) return null;
            bool free = Free(p);
            Button b = null;
            b = Ui.Button(card, Loc.T(free ? "ad.topup_free" : "ad.topup"), () =>
            {
                b.interactable = false;
                void Give()
                {
                    if (!AdRewards.TopUp(p, DateTime.Now)) return;
                    app.Save(); Audio.Play("coins"); Haptic.Success();
                    app.Nav.Toast(Loc.T("ad.got15"));
                    Analytics.Track("ad_topup", ("free", free ? 1 : 0));
                    onDone?.Invoke();
                }
                if (free) Give();
                else Ads.Rewarded("topup", ok => { if (ok) Give(); else if (b != null) b.interactable = true; });
            }, Theme.Hex("E9E1FF"), Theme.Ink, -1, 110, 38, Art.Icon(free ? "coin" : "ad_reward"));
            return b;
        }

        /// <summary>Haftanın oyuncağı penceresi (önceden gösterilir; 2 reklam ya da reklamsızda tek dokunuş).</summary>
        public static void Weekly(App app, Action onClaim)
        {
            var p = app.Profile; var now = DateTime.Now;
            bool free = Free(p) || (Ads.Enabled && Young(p));
            var card = app.Nav.Modal(true);
            Ui.Label(card, Loc.T("ad.week_title"), 54, Theme.Ink, TextAnchor.MiddleCenter, true);
            var stage = Ui.Rect(card, "Stage"); Ui.Size(stage.gameObject, 400, 400);
            var v = DesignView.Build(stage, AdRewards.Weekly(now), 340, "V", true);
            Fx.Breathe(v, 0.05f, 1.1f);
            if (p.WeekClaimed && p.AdWeek == AdRewards.Week(now))
            {
                Ui.Label(card, Loc.T("ad.week_done"), 38, Theme.InkSoft, TextAnchor.MiddleCenter, true);
                Ui.Button(card, Loc.T("common.ok"), () => app.Nav.Close(card), Theme.Neutral, Theme.Ink, -1, 110, 40);
                return;
            }
            Ui.Label(card, Loc.T(free ? "ad.week_desc_free" : "ad.week_desc"), 38, Theme.InkSoft, TextAnchor.MiddleCenter, true);
            Speech.Say(Loc.T(free ? "ad.week_desc_free" : "ad.week_desc"));
            if (!free)
            {
                var dots = Ui.HStack(card, 14, 0, TextAnchor.MiddleCenter);
                for (int i = 0; i < AdRewards.WeekAds; i++) Ui.Icon(dots, Art.Icon(i < p.WeekAdsDone ? "star" : "star_empty"), 60);
            }
            bool can = free ? AdRewards.WeekOpen(p, now) : AdRewards.CanWeekAd(p, now) && Ads.RewardReady;
            if (!can)
            {
                // günlük sınır mı, reklam mı hazır değil?
                bool limit = !free && !AdRewards.CanWeekAd(p, now);
                Ui.Label(card, Loc.T(limit ? "ad.limit" : "ad.not_ready"), 34, Theme.InkSoft, TextAnchor.MiddleCenter, true);
                Ui.Button(card, Loc.T("common.ok"), () => app.Nav.Close(card), Theme.Neutral, Theme.Ink, -1, 110, 40);
                return;
            }
            Button b = null;
            b = Ui.Button(card, free ? Loc.T("ad.week_free") : Loc.F("ad.week_watch", ("n", p.WeekAdsDone + 1), ("m", AdRewards.WeekAds)), () =>
            {
                b.interactable = false;
                void Done(bool got)
                {
                    app.Save();
                    app.Nav.Close(card);
                    if (got)
                    {
                        Audio.Play("set_complete"); Haptic.Success();
                        Fx.Confetti(app.Nav.Overlay, new Vector2(0, 300), 40);
                        app.Nav.Toast(Loc.T("ad.week_got"), 3f); Speech.Say(Loc.T("ad.week_got"));
                        Analytics.Track("ad_week_claim", ("free", free ? 1 : 0));
                        onClaim?.Invoke();
                    }
                    else Weekly(app, onClaim);   // 1/2: ilerleme gösterilir
                }
                if (free) Done(AdRewards.WeekFree(p, DateTime.Now));
                else Ads.Rewarded("week_toy", ok => { if (ok) Done(AdRewards.WeekAd(p, DateTime.Now)); else if (b != null) b.interactable = true; });
            }, Theme.Yellow, Theme.Ink, -1, 130, 44, Art.Icon(free ? "gift" : "ad_reward"));
            Fx.Breathe(b.transform, 0.04f, 1.1f);
            Ui.Button(card, Loc.T("atl2.no"), () => app.Nav.Close(card), Theme.Neutral, Theme.Ink, -1, 100, 36);
        }
    }
}
