using System;
using System.Linq;
using MinikFabrika.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MinikFabrika.Game
{
    /// <summary>
    /// Vitrin: çocuğun en sevdiği tasarımları sergilediği yer (atölyenin kalıcılığı). Kaide başına bir oyuncak;
    /// dokununca dans eder ve şarkı çalar. Vitrin binası büyüdükçe (Kasaba) 3'er yer daha açılır. Yazı okumadan kullanılır.
    /// </summary>
    public sealed class VitrinScreen : UiScreen
    {
        private readonly bool _fullNote;
        public VitrinScreen(bool fullNote = false) { _fullNote = fullNote; }

        private float k, x0, Hd;
        private RectTransform _root, _content;
        private Text _favPill;
        private Profile P => App.Profile;

        public override void Build(RectTransform root)
        {
            _root = root; k = App.K; x0 = App.PadX; Hd = App.Height / k;
            Audio.Track("music_oyun_loop");
            Ui.Panel(root, "Wall", Theme.Hex("F3ECFF"));
            var floor = Ui.Box(root, "Floor", Theme.Hex("E8D3B4")); ((RectTransform)floor.transform).Place(0, (Hd - 282) * k, App.Width, 282 * k); floor.raycastTarget = false;
            GameNav.Build(root, App, "vitrin", (Hd - 68) * k, 56 * k);

            var top = Ui.HStack(root, 10 * k, 0, TextAnchor.MiddleLeft); top.Place(x0 + 12 * k, 10 * k, 366 * k, 48 * k);
            Ui.IconButton(top, Art.Icon("home"), Loc.T("common.back"), () => App.Nav.Show(new HomeScreen()), 46 * k);
            var title = Ui.Label(top, Loc.T("town.vitrin"), (int)(22 * k), Theme.Ink, TextAnchor.MiddleLeft, true); Ui.Size(title.gameObject, -1, -1, 1);
            _favPill = Ui.Pill(top, Art.Icon("star"), "", 80 * k, 42 * k);
            Ui.IconButton(top, Art.Icon("badge_workshop"), Loc.T("atl.button"), () => FactoryScreen.StartWorkshop(App), 42 * k);
            // haftanın oyuncağı (isteğe bağlı ödüllü reklam; önceden görünür, rastgele değil)
            if (AdRewards.Open(P) && Ads.Enabled)   // reklam henüz yüklenmemiş olabilir: pencere bunu söyler
            {
                var wb = Ui.IconButton(top, Art.Icon("gift"), Loc.T("ad.week_title"), () => AdUi.Weekly(App, () => App.Nav.Show(new VitrinScreen())), 42 * k,
                    AdRewards.WeekOpen(P, DateTime.Now) ? Theme.Yellow : Theme.Panel);
                if (AdRewards.WeekOpen(P, DateTime.Now)) Fx.Breathe(wb.transform, 0.1f, 0.9f);
            }

            var tip = Ui.Box(root, "Tip", Theme.A(Color.white, 0.9f), 0, 0, Art.Pill); Ui.InkLine(tip, 3);
            ((RectTransform)tip.transform).Place(x0 + 12 * k, 58 * k, 366 * k, 56 * k);
            var trow = Ui.HStack(tip.transform, 8 * k, 0, TextAnchor.MiddleLeft); trow.Stretch(12 * k, 3 * k, 12 * k, 3 * k);
            Ui.Icon(trow, Art.Vida("mutlu"), 36 * k);
            var tt = Ui.Label(trow, Loc.T("town.vitrin_tip"), (int)(14 * k), Theme.Ink, TextAnchor.MiddleLeft, true); Ui.Size(tt.gameObject, -1, -1, 1);
            tt.resizeTextForBestFit = true; tt.resizeTextMinSize = (int)(9 * k); tt.resizeTextMaxSize = (int)(13 * k); tt.verticalOverflow = VerticalWrapMode.Truncate;
            Ui.Listen(trow, 26 * k, () => Speech.Replay(Loc.T("town.vitrin_tip")));
            tip.gameObject.AddComponent<Button>().onClick.AddListener(() => Speech.Replay(Loc.T("town.vitrin_tip")));

            Refresh();
            if (_fullNote) { var m = Loc.T("town.vitrin_full"); App.Nav.Toast(m, 3f); Speech.Say(m); }
            else if (P.SeenIntros.Add("town.vitrin_seen")) { App.Save(); Speech.Say(Loc.T("town.vitrin_tip")); }
            Analytics.Track("vitrin_open", ("favs", Kasaba.FavCount(P)), ("slots", Kasaba.FavSlots(P)), ("designs", P.Designs.Count));
            // günde bir ziyaretçi: sergilenen her oyuncağa jeton bırakır (vitrine anlam + gurur)
            if (Bag.VisitorCoins(P, DateTime.Now) > 0) Fx.To(root, 1.4f, Ease.Linear, _ => { }, () => { if (!Closed) Visitor(); }, 0, "visitor");
            else Fx.To(root, 1.0f, Ease.Linear, _ => { }, () => { if (!Closed) { int before = P.Badges.Count; BadgeCheck(App); if (P.Badges.Count != before) Refresh(); } }, 0, "badges");
        }

        /// <summary>Rozetlerim: bütün rozetler, kazanılmayanların altında nasıl kazanılacağı.</summary>
        public static void BadgeModal(App app)
        {
            var p = app.Profile; var card = app.Nav.Modal(true);
            Ui.Label(card, Loc.T("badge.title"), 54, Theme.Ink, TextAnchor.MiddleCenter, true);
            var grid = Ui.Rect(card, "Grid");
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(250, 250); gl.spacing = new Vector2(14, 14); gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 3; gl.childAlignment = TextAnchor.UpperCenter;
            Ui.Size(grid.gameObject, 790, 3 * 250 + 28);
            foreach (var bd in Rozet.All)
            {
                bool has = p.Badges.Contains(bd.id);
                var cell = Ui.VStack(grid, 4, 0, TextAnchor.UpperCenter);
                var ic = Ui.Icon(cell, Art.Get(bd.art), 150, has ? (Color?)null : new Color(0.25f, 0.25f, 0.35f, 0.3f));
                if (has) Fx.Breathe(ic.transform, 0.04f, 1.4f);
                var t = Ui.Label(cell, Loc.T((has ? "badge.n." : "badge.h.") + bd.id), 26, has ? Theme.Ink : Theme.InkSoft, TextAnchor.UpperCenter, has); Ui.Size(t.gameObject, 240, 84);
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 18; t.resizeTextMaxSize = 26; t.verticalOverflow = VerticalWrapMode.Truncate;
            }
            Ui.Button(card, Loc.T("common.ok"), () => app.Nav.Close(card), Theme.Yellow, Theme.Ink, -1, 110, 44);
            Analytics.Track("badges_view", ("n", p.Badges.Count));
        }

        /// <summary>Sayaçla kazanılan yeni rozet varsa kutla (vitrin ve kasaba açılışında).</summary>
        public static void BadgeCheck(App app)
        {
            var got = Rozet.Sync(app.Profile); if (got.Count == 0) return;
            app.Save(); foreach (var g in got) Analytics.Track("badge", ("id", g));
            Audio.Play("set_complete"); Fx.Confetti(app.Nav.Overlay, new Vector2(0, 300), 40);
            var m = Loc.T("badge.new_say"); app.Nav.Toast(m, 3.5f); Speech.Say(m);
        }

        private void Visitor()
        {
            var cust = Dukkan.Customer(DateTime.Now.DayOfYear + 3, 2);
            var v = Ui.Image(_root, Art.Get($"musteri/{cust}_mutlu"), 150 * k, 150 * k); v.preserveAspect = true; v.raycastTarget = false;
            ((RectTransform)v.transform).Place(x0 + 20 * k, (Hd - 250) * k, 150 * k, 150 * k);
            Fx.Breathe(v.transform, 0.05f, 0.9f);   // (PopIn + Breathe birlikte ölçeği 0'da bırakıyordu)
            int c = Bag.Visit(P, DateTime.Now); App.Save();
            var m = Loc.F("vitrin.visitor", ("n", c));
            Audio.Play("coins"); Haptic.Success(); Fx.Confetti(App.Nav.Overlay, new Vector2(-200, -300), 18);
            App.Nav.Toast(m, 4.5f); Speech.Say(Loc.T("vitrin.visitor_say"));
            Analytics.Track("vitrin_visitor", ("coins", c));
            Fx.To(v.transform, 0.5f, Ease.Linear, t => { if (v != null) v.color = new Color(1, 1, 1, 1 - t); }, () => { if (v != null) UnityEngine.Object.Destroy(v.gameObject); }, 6f, "visitor_out");
        }

        public override bool OnBack() { App.Nav.Show(new HomeScreen()); return true; }

        private void Refresh()
        {
            if (_content != null) UnityEngine.Object.Destroy(_content.gameObject);
            _content = Ui.Rect(_root, "Content"); _content.Stretch();
            _favPill.text = Kasaba.FavCount(P) + "/" + Kasaba.FavSlots(P);

            // sergi: 3 sıra x 3 kaide; vitrin seviyesi kadar sıra açık
            var favs = P.Designs.Where(d => d.Fav).ToList();
            int open = Kasaba.FavSlots(P);
            float rowH = Mathf.Min(120f, (Hd - 116 - 300) / 3f), slotW = 116;
            for (int i = 0; i < 9; i++)
            {
                int r = i / 3, c = i % 3;
                float sx = x0 + (20 + c * (slotW + 9)) * k, sy = (116 + r * rowH) * k;
                var slot = Ui.Rect(_content, "Slot" + i); slot.Place(sx, sy, slotW * k, rowH * k);
                var ped = Ui.Box(slot, "Pedestal", Theme.Hex("C98B57"), 0, 0, Art.Round); Ui.InkLine(ped, 3); ped.raycastTarget = false;
                ((RectTransform)ped.transform).Place(10 * k, (rowH - 20) * k, (slotW - 20) * k, 16 * k);
                if (i >= open)
                {
                    ped.color = Theme.A(ped.color, 0.35f);
                    var lk = Ui.Image(slot, Art.Icon("lock"), 30 * k, 30 * k, "Lock"); lk.color = Theme.A(Color.white, 0.6f);
                    ((RectTransform)lk.transform).Place((slotW - 30) / 2 * k, (rowH - 62) * k, 30 * k, 30 * k);
                    lk.gameObject.AddComponent<Button>().onClick.AddListener(() => { Audio.Play("ui_locked"); var m = Loc.T("town.vitrin_more"); App.Nav.Toast(m, 3f); Speech.Say(m); });
                    continue;
                }
                if (i < favs.Count) Exhibit(slot, favs[i], slotW, rowH);
                else
                {
                    var ring = Ui.Image(slot, Art.Ring, 64 * k, 64 * k, "Empty"); ring.color = Theme.A(Theme.Ink, 0.18f); ring.raycastTarget = true;
                    ((RectTransform)ring.transform).Place((slotW - 64) / 2 * k, (rowH - 86) * k, 64 * k, 64 * k);
                    var plus = Ui.Label(ring.transform, "+", (int)(34 * k), Theme.A(Theme.Ink, 0.35f), TextAnchor.MiddleCenter, true); ((RectTransform)plus.transform).Stretch();
                    ring.gameObject.AddComponent<Button>().onClick.AddListener(() => { Audio.Click(); var m = Loc.T(P.Designs.Count == 0 ? "atl2.shelf_empty" : "town.vitrin_pick"); App.Nav.Toast(m, 2.6f); Speech.Say(m); });
                }
            }

            // raf: vitrinde olmayan tasarımlar (dokun → vitrine koy)
            float shelfY = Hd - 274;
            var lbl = Ui.Label(_content, Loc.T("town.my_toys"), (int)(17 * k), Theme.Ink, TextAnchor.MiddleLeft, true);
            ((RectTransform)lbl.transform).Place(x0 + 20 * k, shelfY * k, 350 * k, 28 * k);
            // rozet rafı: kazanılanlar renkli, diğerleri gölge; dokununca hepsi ve nasıl kazanıldıkları
            {
                var strip = Ui.HStack(_content, 3 * k, 0, TextAnchor.MiddleRight); strip.name = "Badges";
                strip.Place(x0 + 158 * k, (shelfY - 10) * k, 218 * k, 46 * k);   // geniş dokunma alanı
                foreach (var bd in Rozet.All)
                {
                    var bi = Ui.Icon(strip, Art.Get(bd.art), 28 * k, P.Badges.Contains(bd.id) ? (Color?)null : new Color(0.25f, 0.25f, 0.35f, 0.28f)); bi.raycastTarget = false;
                }
                var hit = strip.gameObject.AddComponent<Image>(); hit.color = new Color(1, 1, 1, 0);
                strip.gameObject.AddComponent<Button>().onClick.AddListener(() => { Audio.Click(); BadgeModal(App); });
            }
            var rest = P.Designs.Where(d => !d.Fav).Take(12).ToList();
            if (P.Designs.Count == 0)
            {
                var e = Ui.Label(_content, Loc.T("atl2.shelf_empty"), (int)(16 * k), Theme.InkSoft, TextAnchor.MiddleCenter, true);
                ((RectTransform)e.transform).Place(x0 + 20 * k, (shelfY + 34) * k, 350 * k, 50 * k);
                var go = Ui.Button(_content, Loc.T("town.go_atelier"), () => FactoryScreen.StartWorkshop(App), Theme.Teal, Color.white, 300 * k, 54 * k, (int)(19 * k), Art.Icon("badge_workshop"));
                go.GetComponentInChildren<Text>().color = Color.white; ((RectTransform)go.transform).Place(x0 + 45 * k, (shelfY + 92) * k, 300 * k, 54 * k);
                Fx.Breathe(go.transform, 0.04f, 1.1f);
                return;
            }
            if (rest.Count == 0)
            {
                var e = Ui.Label(_content, Loc.T("town.all_on_show"), (int)(15 * k), Theme.InkSoft, TextAnchor.MiddleCenter, true);
                ((RectTransform)e.transform).Place(x0 + 20 * k, (shelfY + 40) * k, 350 * k, 60 * k);
                return;
            }
            for (int i = 0; i < rest.Count; i++)
            {
                int r = i / 6, c = i % 6; var d = rest[i];
                var cell = Ui.Box(_content, "Toy" + i, Theme.A(Color.white, 0.85f), 0, 0, Art.Round); Ui.InkLine(cell, 2);
                ((RectTransform)cell.transform).Place(x0 + (20 + c * 59) * k, (shelfY + 34 + r * 64) * k, 54 * k, 58 * k);
                var v = DesignView.Build(cell.transform, d, 46 * k, "Design");
                foreach (var g in v.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
                cell.gameObject.AddComponent<Button>().onClick.AddListener(() => PutOnShow(d));
            }
        }

        private void Exhibit(RectTransform slot, Design d, float slotW, float rowH)
        {
            float size = Mathf.Min(88f, rowH - 30) * k;
            var hit = Ui.Rect(slot, "Hit"); hit.Place((slotW * k - size) / 2, (rowH - 22) * k - size, size, size);
            var bg = hit.gameObject.AddComponent<Image>(); bg.color = new Color(1, 1, 1, 0);   // dokunma alanı
            var v = DesignView.Build(hit, d, size, "Design", true);
            foreach (var g in v.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            Fx.Breathe(v, 0.03f, 1.4f + (d.Name % 5) * 0.1f);
            hit.gameObject.AddComponent<Button>().onClick.AddListener(() => Dance(v, d));
            // vitrinden kaldır: köşede dolu yıldız
            var rm = Ui.Box(slot, "Remove", Theme.A(Color.white, 0.95f), 0, 0, Art.Round); Ui.InkLine(rm, 2);
            ((RectTransform)rm.transform).Place((slotW - 38) * k, 0, 36 * k, 36 * k);
            var st = Ui.Image(rm.transform, Art.Icon("star"), 24 * k, 24 * k, "Star"); st.raycastTarget = false;
            rm.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                Kasaba.ToggleFav(P, d); App.Save(); Audio.Play("ui_back"); Haptic.Tick();
                Analytics.Track("vitrin_remove");
                Refresh();
            });
        }

        private void PutOnShow(Design d)
        {
            if (!Kasaba.ToggleFav(P, d))
            {
                Audio.Play("ui_locked"); var m = Loc.T(Kasaba.LevelOf(P, "vitrin") < Kasaba.MaxLevel ? "town.vitrin_full" : "town.vitrin_full_max");
                App.Nav.Toast(m, 3f); Speech.Say(m); return;
            }
            App.Save(); Audio.Play("toy_to_shelf"); Haptic.Success();
            Analytics.Track("vitrin_put", ("full", 0));
            Refresh();
            var slot = _content.Find("Slot" + (Kasaba.FavCount(P) - 1));
            if (slot != null) Fx.PopIn(slot, 0.35f);
            // vitrin doldu: koleksiyoncu rozeti (bir kez, her vitrin seviyesi için)
            var badge = Bag.CollectorBadge(P);
            if (badge != null)
            {
                App.Save(); Fx.Confetti(App.Nav.Overlay, new Vector2(0, 300), 50); Audio.Play("set_complete");
                var bm = Loc.T("vitrin.badge"); App.Nav.Toast(bm, 3.5f); Speech.Say(bm);
                Refresh();   // rozet rafında hemen görünür
                Analytics.Track("badge", ("id", badge));
            }
        }

        private void Dance(RectTransform v, Design d)
        {
            if (v == null) return;
            Haptic.Light();
            int baseNote = d.Name % 4;
            for (int i = 0; i < 4; i++) { int n = baseNote + i; Fx.To(v, 0.01f, Ease.Linear, _ => { }, () => Audio.Note(n, 0.6f), i * 0.16f, "note" + i); }
            PartLife.BoostAll(v, 1.4f);
            // her parçanın kendi sesi
            var kinds = d.Parts.Select(x => x.K).Distinct().ToList(); int si = 0;
            foreach (var kk in kinds)
            {
                string snd = kk == "pervane" ? "tick_belt" : kk == "kanat" ? "piece_rotate" : kk == "anten" ? "hint_blink" : kk == "teker" ? "run_start" : kk == "kuyruk" ? "piece_pick" : kk == "yildiz" ? "star_1" : null;
                if (snd == null) continue;
                float at = 0.1f + si++ * 0.22f;
                Fx.To(v, 0.01f, Ease.Linear, _ => { }, () => Audio.Play(snd, 0.6f), at, "psnd" + si);
            }
            Fx.To(v, 1.1f, Ease.Linear, t =>
            {
                if (v == null) return;
                v.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * Mathf.PI * 6f) * 14f * (1 - t));
                v.anchoredPosition = new Vector2(0, Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3f)) * 18f * k * (1 - t));
            }, () => { if (v != null) { v.localRotation = Quaternion.identity; v.anchoredPosition = Vector2.zero; } }, 0, "dance");
            Analytics.Track("vitrin_dance");
        }
    }
}
