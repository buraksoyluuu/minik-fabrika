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

        private static string Text(Reminders.Note n) => n.Key == "push.week" ? Loc.F(n.Key, ("n", n.N1), ("m", n.N2))
            : n.Arg == null ? Loc.T(n.Key) : Loc.F(n.Key, ("kat", Loc.T(n.Arg)));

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
        /// Vida izni ÇOCUKTAN ister (çoğu zaman ebeveyn yanında değildir): ilk bölüm bittikten sonra, mutlu anda.
        /// Sistem kutusu çıkmadan önce Vida, kutunun nasıl görüneceğini resimle gösterir ve "İzin Ver"i işaret eder
        /// (iOS bu soruyu yalnız BİR kez sorar; rastgele basılıp yanmasın). "Sonra" denirse 3 gün sonra tekrar, en çok 3 kez.
        /// Ebeveyn yolu açık kalır: ebeveyn köşesindeki "Hatırlatmalar" satırından sıklık değiştirilir ya da kapatılır.
        /// </summary>
        public static void MaybeAsk(App app)
        {
            var p = app.Profile; var s = p.Settings;
            if (s.Remind != -1 || p.StarsTotal < 1) return;
            if (p.FirstSeen == "" || p.FirstSeen == DateTime.Now.ToString("yyyy-MM-dd")) return;   // ilk gün oyunu bölmez: ertesi gün sorulur
            var parts = (s.RemindAsked ?? "").Split('|');
            int asked = parts.Length > 1 && int.TryParse(parts[1], out var a) ? a : 0;
            if (asked >= 3) return;
            if (DateTime.TryParse(parts[0], out var last) && (DateTime.Now - last).TotalDays < 3) return;
            s.RemindAsked = DateTime.Now.ToString("yyyy-MM-dd") + "|" + (asked + 1); app.Save();
            Analytics.Track("push_ask", ("who", "child"), ("n", asked + 1));

            var card = app.Nav.Modal(false);
            var v = Ui.Icon(card, Art.Vida("mutlu"), 200); Fx.Breathe(v.transform, 0.05f, 1.2f);
            Ui.Label(card, Loc.T("push.child_title"), 52, Theme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Label(card, Loc.T("push.child_body"), 36, Theme.InkSoft, TextAnchor.MiddleCenter);
            // sistem kutusunun resmi: iki düğme, "İzin Ver" parlıyor + el işareti
            var mock = Ui.Box(card, "OsMock", Color.white, -1, 150);
            var row = Ui.HStack(mock.transform, 14, 14, TextAnchor.MiddleCenter); ((RectTransform)row.transform).Stretch();
            var no = Ui.Box(row, "No", Theme.Neutral, -1, 100); Ui.Size(no.gameObject, -1, -1, 1);
            var nt = Ui.Label(no.transform, Loc.T("push.os_deny"), 30, Theme.InkSoft, TextAnchor.MiddleCenter, true); ((RectTransform)nt.transform).Stretch();
            var yes = Ui.Box(row, "Yes", Theme.Teal, -1, 100); Ui.Size(yes.gameObject, -1, -1, 1);
            var yt = Ui.Label(yes.transform, Loc.T("push.os_allow"), 30, Color.white, TextAnchor.MiddleCenter, true); ((RectTransform)yt.transform).Stretch();
            Fx.Breathe(yes.transform, 0.08f, 0.9f); Fx.Shimmer(yes);
            var ring = Ui.Image(yes.transform, Art.Icon("ring"), 0, 0, "Ring"); ring.raycastTarget = false; ring.color = Theme.Yellow;   // parlayan halka: "buna bas"
            var rrt = (RectTransform)ring.transform; rrt.Stretch(); rrt.offsetMin = new Vector2(-12, -12); rrt.offsetMax = new Vector2(12, 12);
            Fx.Breathe(ring.transform, 0.1f, 0.6f);
            Ui.Button(card, Loc.T("push.yes"), () =>
            {
                app.Nav.Close(card);
                Analytics.Track("push_child_yes");
                Enable(app, 2);   // sabah + akşam; ebeveyn köşesinden değiştirilir
            }, Theme.Teal, Color.white, -1, 160, 58, Art.Icon("play"));
            Ui.Button(card, Loc.T("offer.later"), () => { app.Nav.Close(card); Analytics.Track("push_child_later"); }, Theme.Panel, Theme.Ink, -1, 100, 40);
            Speech.Say(Loc.T("push.child_title") + " " + Loc.T("push.child_body"));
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
