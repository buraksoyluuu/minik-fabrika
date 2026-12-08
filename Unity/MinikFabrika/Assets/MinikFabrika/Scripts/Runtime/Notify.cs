using System;
using System.Collections;
using System.Linq;
using MinikFabrika.Core;
using UnityEngine;
#if MF_NOTIF && UNITY_ANDROID
using Unity.Notifications.Android;
#endif
#if MF_NOTIF && UNITY_IOS
using Unity.Notifications.iOS;
#endif

namespace MinikFabrika.Game
{
    /// <summary>
    /// Yerel hatırlatmalar (sunucu, kimlik, takip yok). İzin YALNIZ ebeveyn kapısından sonra istenir.
    /// Plan Core'daki <see cref="Reminders"/>'dan gelir; her açılışta ve arka plana geçişte baştan kurulur.
    /// </summary>
    public static class Notify
    {
        private const string Channel = "vida";

        /// <summary>Hatırlatmaları kur (mod kapalıysa hepsini sil).</summary>
        public static void Reschedule(App app)
        {
            var p = app.Profile; if (p == null) return;
            int mode = Math.Max(0, p.Settings.Remind);
            var plan = Reminders.Plan(p, mode, DateTime.Now);
#if MF_NOTIF && UNITY_ANDROID
            try
            {
                AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(Channel, Loc.T("push.channel"), Loc.T("push.channel"), Importance.Default));
                AndroidNotificationCenter.CancelAllScheduledNotifications();
                foreach (var n in plan)
                    AndroidNotificationCenter.SendNotification(new AndroidNotification { Title = Loc.T("push.title"), Text = Text(n), FireTime = n.At }, Channel);
            }
            catch (Exception e) { Debug.LogWarning("notif: " + e.Message); }
#elif MF_NOTIF && UNITY_IOS
            try
            {
                iOSNotificationCenter.RemoveAllScheduledNotifications();
                iOSNotificationCenter.ApplicationBadge = 0;
                int i = 0;
                foreach (var n in plan)
                    iOSNotificationCenter.ScheduleNotification(new iOSNotification
                    {
                        Identifier = "vida_" + (i++), Title = Loc.T("push.title"), Body = Text(n), ShowInForeground = false,
                        Trigger = new iOSNotificationCalendarTrigger { Year = n.At.Year, Month = n.At.Month, Day = n.At.Day, Hour = n.At.Hour, Minute = n.At.Minute, Repeats = false },
                    });
            }
            catch (Exception e) { Debug.LogWarning("notif: " + e.Message); }
#endif
            Analytics.Track("push_plan", ("mode", mode), ("n", plan.Count));
        }

        private static string Text(Reminders.Note n) => n.Arg == null ? Loc.T(n.Key) : Loc.F(n.Key, ("kat", Loc.T(n.Arg)));

        /// <summary>İşletim sistemi iznini iste (ebeveyn onayından sonra), sonra kur.</summary>
        public static void Enable(App app, int mode)
        {
            app.Profile.Settings.Remind = mode; app.Save();
            Analytics.Track("push_optin", ("mode", mode));
            if (mode <= 0) { Reschedule(app); return; }
            app.StartCoroutine(Ask(app));
        }

        private static IEnumerator Ask(App app)
        {
#if MF_NOTIF && UNITY_ANDROID
            var req = new PermissionRequest();
            while (req.Status == PermissionStatus.RequestPending) yield return null;
            Analytics.Track("push_os", ("ok", req.Status == PermissionStatus.Allowed ? 1 : 0));
#elif MF_NOTIF && UNITY_IOS
            using (var req = new AuthorizationRequest(AuthorizationOption.Alert | AuthorizationOption.Sound, false))
            {
                while (!req.IsFinished) yield return null;
                Analytics.Track("push_os", ("ok", req.Granted ? 1 : 0));
            }
#else
            yield return null;
#endif
            Reschedule(app);
        }

        /// <summary>
        /// Çocuğa nazik soru: "Vida seni çağırsın mı?" → büyüğüne sor → ebeveyn kapısı → sıklık seçimi.
        /// 3 bölüm bittikten sonra; "hayır" denirse 7 gün sorulmaz, kapalı seçilirse bir daha sorulmaz.
        /// </summary>
        public static void MaybeAsk(App app)
        {
            var p = app.Profile; var s = p.Settings;
            if (s.Remind != -1 || p.StarsTotal < 6) return;
            var today = DateTime.Now.ToString("yyyy-MM-dd");
            if (DateTime.TryParse(s.RemindAsked, out var last) && (DateTime.Now - last).TotalDays < 7) return;
            s.RemindAsked = today; app.Save();
            Analytics.Track("push_ask");
            var card = app.Nav.Modal(true);
            var v = Ui.Icon(card, Art.Vida("mutlu"), 220); Fx.Breathe(v.transform, 0.05f, 1.2f);
            Ui.Label(card, Loc.T("push.ask_title"), 52, Theme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Label(card, Loc.T("push.ask_body"), 38, Theme.InkSoft, TextAnchor.MiddleCenter);
            Ui.Button(card, Loc.T("lock.parent"), () => { app.Nav.Close(card); ParentGateModal.Open(app, () => Choose(app)); }, Theme.Teal, Color.white, -1, 150, 52, Art.Icon("key"));
            Ui.Button(card, Loc.T("offer.later"), () => app.Nav.Close(card), Theme.Panel, Theme.Ink);
        }

        /// <summary>Ebeveyn sıklığı seçer (ebeveyn ekranından da açılır).</summary>
        public static void Choose(App app)
        {
            var card = app.Nav.Modal(true);
            Ui.Label(card, Loc.T("push.parent_title"), 52, Theme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Label(card, Loc.T("push.parent_body"), 34, Theme.InkSoft, TextAnchor.MiddleCenter);
            foreach (var m in new[] { 2, 1, 3, 0 })
            {
                int mm = m; bool cur = app.Profile.Settings.Remind == m;
                Ui.Button(card, Loc.T("push.mode" + m) + (cur ? "  ✓" : ""), () => { app.Nav.Close(card); Enable(app, mm); app.Nav.Toast(Loc.T(mm > 0 ? "push.on" : "push.off")); },
                    m == 2 ? Theme.Teal : Theme.Panel, m == 2 ? Color.white : Theme.Ink);
            }
        }

        public static string ModeLabel(int m) => Loc.T("push.mode" + Math.Max(0, m));
    }
}
