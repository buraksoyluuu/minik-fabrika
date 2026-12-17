using System;
using System.Linq;
using MinikFabrika.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MinikFabrika.Game
{
    /// <summary>
    /// Günlük dönüş döngüsü: açılışta Vida takvimi (günde bir hediye, cezasız), ardından bugünün 3 görevi
    /// (1 sipariş, Vida'nın renk dileği, 5 sepet) ve hepsi bitince sandık.
    /// </summary>
    public static class DailyUi
    {
        private static readonly string[] ColorHex = { "E84A4A", "3F7FE0", "F2C230" };

        /// <summary>Ana ekran açıldı: önce takvim (bugün alınmadıysa), yoksa hatırlatma sorusu.</summary>
        public static void OnHome(App app)
        {
            var p = app.Profile;
            Daily.Roll(p, DateTime.Now);
            if (Daily.CalendarReady(p, DateTime.Now) && p.StarsTotal >= 1) Calendar(app);
            else Notify.MaybeAsk(app);
        }

        public static void Calendar(App app)
        {
            var p = app.Profile;
            Analytics.Track("cal_view", ("day", p.CalDay + 1));
            var card = app.Nav.Modal(false);
            var v = Ui.Icon(card, Art.Vida("mutlu"), 170); Fx.Breathe(v.transform, 0.05f, 1.2f);
            Ui.Label(card, Loc.T("daily.cal_title"), 50, Theme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Label(card, Loc.T("daily.cal_body"), 32, Theme.InkSoft, TextAnchor.MiddleCenter);
            var row = Ui.HStack(card, 8, 0, TextAnchor.MiddleCenter);
            int today = p.CalDay % Daily.Calendar.Length;
            for (int i = 0; i < Daily.Calendar.Length; i++)
            {
                bool past = i < today, now = i == today, last = i == Daily.Calendar.Length - 1;
                var box = Ui.Box(row, "D" + i, now ? Theme.Yellow : past ? Theme.Hex("E3F6F1") : Theme.Neutral, -1, 150);
                Ui.Size(box.gameObject, -1, -1, 1);
                var col = Ui.VStack(box.transform, 2, 6, TextAnchor.MiddleCenter); col.Stretch();
                Ui.Label(col, (i + 1).ToString(), 26, Theme.Ink, TextAnchor.MiddleCenter, true);
                Ui.Icon(col, Art.Icon(past ? "check" : last ? "gift" : "coin"), 44);
                Ui.Label(col, past ? "" : Daily.Calendar[i].ToString(), 22, Theme.InkSoft, TextAnchor.MiddleCenter, true);
                if (now) Fx.Breathe(box.transform, 0.07f, 0.9f);
            }
            Ui.Button(card, Loc.T("daily.cal_take"), () =>
            {
                var (day, coins) = Daily.ClaimCalendar(p, DateTime.Now);
                app.Save(); app.Nav.Close(card);
                Audio.Play(day == Daily.Calendar.Length ? "rare" : "coins"); Haptic.Success();
                Fx.Confetti(app.Nav.Overlay, new Vector2(0, 200), 30);
                app.Nav.Toast("+" + coins + " " + Loc.T("play.coin") + (day == Daily.Calendar.Length ? " · " + Loc.T("gift.free") : ""), 2.2f);
                Analytics.Track("cal_claim", ("day", day), ("coins", coins));
                Tasks(app);
            }, Theme.Teal, Color.white, -1, 160, 56, Art.Icon("gift"));
            Speech.Say(Loc.T("daily.cal_title"));
        }

        /// <summary>Bugünün görevleri + sandık.</summary>
        public static void Tasks(App app)
        {
            var p = app.Profile;
            Daily.Roll(p, DateTime.Now);
            var card = app.Nav.Modal(true);
            Ui.Label(card, Loc.T("daily.title"), 50, Theme.Ink, TextAnchor.MiddleCenter, true);
            foreach (var t in Daily.Tasks(p))
            {
                var r = Ui.HStack(card, 12, 8, TextAnchor.MiddleLeft);
                // satırın tamamı düğme: okuyamayan çocuk da dokununca Vida söyler ve onu o işe götürür
                var bg = r.gameObject.AddComponent<Image>(); bg.color = t.Done ? Theme.A(Theme.Teal, 0.12f) : Theme.Hex("FFF3CC"); bg.sprite = Art.Pill; bg.type = Image.Type.Sliced;
                var rb = r.gameObject.AddComponent<Button>(); rb.targetGraphic = bg;
                string tkey = t.Key; bool tdone = t.Done;
                rb.onClick.AddListener(() =>
                {
                    Analytics.Track("daily_task_tap", ("key", tkey), ("done", tdone ? 1 : 0));
                    Speech.Say(tkey == "daily.t_wish" ? Loc.T("daily.wish_" + p.Wish) : Loc.T(tkey));
                    if (tdone) { Audio.Play("ui_locked", 0.5f); return; }
                    app.Nav.Close(card); Audio.Play("ui_tap");
                    if (tkey == "daily.t_order") app.GoFactory();
                    else if (tkey == "daily.t_wish") app.Nav.Show(new ShopScreen());
                    else app.Nav.Show(new PlayroomScreen());
                });
                if (t.Key == "daily.t_wish")
                {
                    var dot = Ui.Icon(r, Art.Icon("round"), 50);
                    dot.color = Theme.Hex(ColorHex[Math.Max(0, Array.IndexOf(Dukkan.Primary, p.Wish))]);
                }
                else Ui.Icon(r, Art.Icon(t.Key == "daily.t_order" ? "order" : "star"), 50);
                var text = t.Key == "daily.t_wish" ? Loc.F("daily.t_wish", ("renk", Loc.T("color." + p.Wish))) : Loc.T(t.Key);
                var l = Ui.Label(r, text, 30, Theme.Ink, TextAnchor.MiddleLeft, true); Ui.Size(l.gameObject, -1, -1, 1);
                if (t.Done) Ui.Icon(r, Art.Icon("check"), 46);
                else
                {
                    Ui.Label(r, t.Need > 1 ? $"{t.Have}/{t.Need}" : "", 28, Theme.InkSoft, TextAnchor.MiddleRight, true);
                    var go = Ui.Icon(r, Art.Icon("play"), 44); Fx.Breathe(go.transform, 0.08f, 1f);   // "git" oku
                }
            }
            if (Daily.CanClaim(p))
            {
                var b = Ui.Button(card, Loc.T("daily.chest"), () =>
                {
                    int c = Daily.Claim(p); app.Save(); app.Nav.Close(card);
                    Audio.Play("rare"); Haptic.Success(); Fx.Confetti(app.Nav.Overlay, new Vector2(0, 200), 40);
                    app.Nav.Toast(Loc.F("daily.chest_got", ("n", c)), 2.5f);
                    Analytics.Track("daily_chest", ("coins", c));
                }, Theme.Yellow, Theme.Ink, -1, 160, 56, Art.Get("dukkan/sandik"));
                Fx.Breathe(b.transform, 0.08f, 0.8f);
            }
            else if (p.DClaimed) Ui.Label(card, Loc.T("daily.done"), 30, Theme.Teal, TextAnchor.MiddleCenter, true);
            Ui.Button(card, Loc.T("daily.go"), () => app.Nav.Close(card), Theme.Panel, Theme.Ink);
            Speech.Say(Loc.T("daily.wish_" + p.Wish));   // kayıtlı ses: dilek cümlesi renk renk ayrı
        }

        /// <summary>Ana ekran düğmesi: görev durumu (sandık hazırsa parlar).</summary>
        public static Button Button(App app, RectTransform parent, float size)
        {
            var p = app.Profile;
            Daily.Roll(p, DateTime.Now);
            bool ready = Daily.CanClaim(p);
            var b = Ui.IconButton(parent, Art.Icon("order"), Loc.T("daily.title"), () => Tasks(app), size, ready ? Theme.Yellow : Theme.Panel);
            if (ready) { Fx.Breathe(b.transform, 0.1f, 0.8f); Fx.Shimmer(b.GetComponent<Image>()); }
            return b;
        }
    }
}
