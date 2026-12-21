using System;
using System.Collections.Generic;
using System.Linq;
using MinikFabrika.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MinikFabrika.Game
{
    /// <summary>
    /// Vida'nın Oyuncak Dükkânı — ana oyun (5–10 yaş). Müşteri gelir, balonunda istediği oyuncak görünür; çocuk
    /// parçayı kalıba, kovaya, tekerleğe sürükler (ya da dokunur) ve müşteriye verir. Plan ve ceza yok:
    /// her dokunuş hemen bir şey yapar, yanlış oyuncak komik bir tepki getirir. Kurallar: Core/Dukkan.
    /// </summary>
    public sealed class ShopScreen : UiScreen
    {
        private float k, x0, Hd, _custY;
        private RectTransform _stage, _bubble, _orderRow, _pieceRt, _custRt, _dots, _shelf;
        private Image _piece, _customer, _hint, _glow, _guideVida, _sim, _hat, _hurryFill, _coachHand;
        private GameObject _guideBox, _hurryBar;
        private float _hurryLeft, _hurryTotal, _guideHide;
        private bool _hurry;
        private Text _coins, _guide;
        private Button _upBtn;
        private readonly Dictionary<string, RectTransform> _stations = new Dictionary<string, RectTransform>();
        private int _day, _index;
        private List<string> _order = new List<string>();
        private List<bool> _done = new List<bool>();
        private string _animal, _shape = "ham", _color = "none", _hintAt;
        private bool _busy, _wrong, _dragging, _shiny, _dayOver;
        private float _idle, _benchTop;
        private int _wrongStreak;
        /// <summary>Üst üste iki yanlıştan sonra: müşteri bitene kadar her adımda ışık ve ses (birlikte yapalım).</summary>
        private bool _guided;
        private RectTransform _recipe;
        private bool _recipeOpen;
        private readonly Dictionary<string, GameObject> _callouts = new Dictionary<string, GameObject>();
        private Vector2 _home;
        private static readonly HashSet<string> Said = new HashSet<string>();
        /// <summary>Yalnız test: her müşteri aceleci.</summary>
        public static bool QaHurry;

        private Profile P => App.Profile;
        private float X(float x) => x0 + x * k;
        private Vector2 V(float x, float y) => new Vector2(X(x), -y * k);

        private static void At(RectTransform rt, Vector2 pos, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h); rt.anchoredPosition = pos;
        }

        public override void Build(RectTransform root)
        {
            App.HomeIsFactory = false;
            Dukkan.Tier = Dukkan.TierFor(P.KidAge);
            k = App.K; x0 = App.PadX; Hd = App.Height / k;
            App.Nav.ToastY = 1f - 125f / Hd;
            _day = Math.Max(1, P.ShopDay); _index = Mathf.Clamp(P.ShopServed, 0, Dukkan.CustomersPerDay);
            Audio.Track("music_fabrika_loop");
            Ui.Panel(root, "Wall", Theme.Hex("FFF1D6"));
            var bg = Ui.Image(root, Art.Get("dukkan/bg"), 0, 0, "Bg"); bg.preserveAspect = false; ((RectTransform)bg.transform).Stretch();
            // 1.6.5: günün olayı (her 3 günde bir): yağmur, parti, yıldız yağmuru. Hafif parçacık + küçük ek jeton
            _event = DayEvent.Of(_day);
            if (_event != "") { var amb = Ui.Rect(root, "Ambient"); amb.Stretch(); Ambient.Start(amb, _event, k, () => !Closed && !_dayOver); }

            _stage = Ui.Rect(root, "Stage");
            _stage.anchorMin = _stage.anchorMax = new Vector2(0, 1); _stage.pivot = new Vector2(0, 1);
            _stage.sizeDelta = new Vector2(App.Width, App.Height); _stage.anchoredPosition = Vector2.zero;

            float benchTop = Mathf.Max(430, Hd - 414); _benchTop = benchTop;
            float yB = benchTop + 100;                 // parçanın durduğu yer
            float yPaint = Hd - 140;                   // kovalar
            _custY = Mathf.Min(292, benchTop - 138);
            var body = Ui.Box(_stage, "Bench", Theme.Hex("D9A86C"));
            var brt = (RectTransform)body.transform; brt.anchorMin = brt.anchorMax = new Vector2(0, 1); brt.pivot = new Vector2(0, 1);
            brt.sizeDelta = new Vector2(App.Width + 16 * k, (Hd - benchTop + 30) * k); brt.anchoredPosition = new Vector2(-8 * k, -benchTop * k);
            Ui.InkLine(body, 4);
            var lip = Ui.Box(_stage, "Lip", Theme.Hex("EBC08A"));
            var lrt = (RectTransform)lip.transform; lrt.anchorMin = lrt.anchorMax = new Vector2(0, 1); lrt.pivot = new Vector2(0, 1);
            lrt.sizeDelta = new Vector2(App.Width + 16 * k, 20 * k); lrt.anchoredPosition = new Vector2(-8 * k, -benchTop * k);
            Ui.InkLine(lip, 4);

            _shelf = Ui.Rect(_stage, "Shelf"); _shelf.anchorMin = _shelf.anchorMax = new Vector2(0, 1); _shelf.pivot = new Vector2(0, 1);
            _shelf.sizeDelta = Vector2.zero; _shelf.anchoredPosition = Vector2.zero;
            DrawShelf(false);

            // ---- jetonla alınan süsler ----
            if (P.ShopOwned.Contains("sus_saksi")) { var d1 = Ui.Image(_stage, Art.Decor("zemin_saksi"), 0, 0, "Saksi"); At((RectTransform)d1.transform, V(34, 0.2946f * Hd - 27), 62 * k, 62 * k); d1.raycastTarget = false; }   // duvardaki ikinci rafın üstünde, müşterinin solunda kalmaz
            if (P.ShopOwned.Contains("sus_flama")) { var d2 = Ui.Image(_stage, Art.Decor("tavan_flama"), 0, 0, "Flama"); At((RectTransform)d2.transform, V(300, 116), 104 * k, 104 * k); }

            // ---- müşteri + sipariş balonu ----
            _customer = Ui.Image(_stage, null, 0, 0, "Customer"); _customer.raycastTarget = true;
            _custRt = (RectTransform)_customer.transform; At(_custRt, V(-160, _custY), 250 * k, 250 * k);
            var cb = _customer.gameObject.AddComponent<Button>(); cb.transition = Selectable.Transition.None; cb.onClick.AddListener(() => Give());
            _stations["customer"] = _custRt;
            _hat = Ui.Image(_custRt, null, 96 * k, 96 * k, "Hat");
            var hrt = (RectTransform)_hat.transform; hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 1); hrt.pivot = new Vector2(0.5f, 0.5f); hrt.anchoredPosition = new Vector2(0, -22 * k);
            _hat.enabled = false;
            var bub = Ui.Box(_stage, "Bubble", Theme.Panel); Ui.InkLine(bub, 5);
            _bubble = (RectTransform)bub.transform; At(_bubble, V(292, _custY - 20), 178 * k, 128 * k);
            _orderRow = Ui.HStack(_bubble, 6 * k, (int)(8 * k), TextAnchor.MiddleCenter); _orderRow.Stretch();
            // aceleci müşteri: balonun altında azalan çubuk (bitince ceza yok, bonus kaçar)
            var hb = Ui.Box(_bubble, "Hurry", Theme.Neutral, 0, 0, Art.Pill);
            var hbr = (RectTransform)hb.transform; hbr.anchorMin = new Vector2(0, 0); hbr.anchorMax = new Vector2(1, 0); hbr.pivot = new Vector2(0.5f, 1);
            hbr.sizeDelta = new Vector2(-8 * k, 14 * k); hbr.anchoredPosition = new Vector2(0, -6 * k);
            Ui.InkLine(hb, 3);
            _hurryFill = Ui.Box(hb.transform, "Fill", Theme.Yellow, 0, 0, Art.Pill);
            var hfr = (RectTransform)_hurryFill.transform; hfr.anchorMin = Vector2.zero; hfr.anchorMax = Vector2.one; hfr.offsetMin = hfr.offsetMax = Vector2.zero; hfr.pivot = new Vector2(0, 0.5f);
            var bolt = Ui.Image(hb.transform, Art.Get("dukkan/acele"), 30 * k, 30 * k, "Bolt");
            var blr = (RectTransform)bolt.transform; blr.anchorMin = blr.anchorMax = new Vector2(0, 0.5f); blr.anchoredPosition = new Vector2(-2 * k, 0);
            _hurryBar = hb.gameObject; _hurryBar.SetActive(false);
            // karışım tarifi: [kova] + [kova] = [oyuncak]; yalnız sipariş karışık renkse görünür (okuma gerektirmez)
            var rb = Ui.Box(_stage, "Recipe", Theme.A(Color.white, 0.96f)); Ui.InkLine(rb, 4);
            _recipe = (RectTransform)rb.transform; At(_recipe, V(292, _custY + 76), 190 * k, 58 * k);
            _recipe.gameObject.SetActive(false);
            _bubble.gameObject.SetActive(false);

            // ---- kalıplar (kesici) ----
            var shapes = Dukkan.CutShapes(_day);
            for (int i = 0; i < shapes.Length; i++)
            {
                var sh = shapes[i];
                float y = yB + (i - (shapes.Length - 1) / 2f) * (shapes.Length > 2 ? 78 : 88);
                Station("cut:" + sh, 58, y, shapes.Length > 2 ? 72 : 80, Art.Part(sh, "none"), Theme.Hex("DDF5EE"), () => Cut(sh), Art.Get("dukkan/kesici"));
            }
            // ---- sağ sütun: tekerlek, sim, yeni parça ----
            var right = new List<string>();
            if (P.CrateCount > 0) right.Add("crate");   // fabrika kolisi: fabrikada yapılan oyuncaklar
            if (Dukkan.Cars(_day)) right.Add("wheel");
            if (Dukkan.Glitter(_day)) right.Add("glitter");
            // sağ sütun, sipariş balonu + tarif kutusunun ALTINDA ve kovaların ÜSTÜNDE kalır (test: sandık tarifi örtüyordu).
            // 1.6.2: "yeni parça" düğmesi sütundan çıktı (parçanın sağ altında): kalan istasyonlar soldaki kalıplar kadar büyük.
            int nb = Dukkan.Buckets(_day).Length;
            float colTop = _custY + 113, colBot = yPaint - (nb > 3 ? 49 : 56) - 4, gap = 8;
            float rs = right.Count == 0 ? 76 : Mathf.Min(76, (colBot - colTop - gap * (right.Count - 1)) / right.Count);
            float cy = colTop + Mathf.Max(0, (colBot - colTop - right.Count * rs - gap * (right.Count - 1)) / 2f) + rs / 2f;
            for (int i = 0; i < right.Count; i++)
            {
                float y = cy + i * (rs + gap);
                if (right[i] == "crate") { Station("crate", 332, y, rs, Art.Get("dukkan/sandik"), Theme.Hex("FFE9C7"), TakeCrate, null); CrateBadge(); }
                else if (right[i] == "wheel") Station("wheel", 332, y, rs, Art.Part("teker", null), Theme.Hex("E8EDF6"), Wheel, null);
                else Station("glitter", 332, y, rs, Art.Get("dukkan/sim"), Theme.Hex("F1E6FF"), Glitter, null);
            }
            Station("reset", 262, yB + 92, 50, Art.Icon("undo"), Theme.A(Color.white, 0.8f), () => { if (!_busy) NewPiece(true); }, null);
            // ---- kovalar ----
            var buckets = Dukkan.Buckets(_day);
            for (int i = 0; i < buckets.Length; i++)
            {
                var c = buckets[i];
                float x = 195 + (i - (buckets.Length - 1) / 2f) * (buckets.Length > 3 ? 92 : 116);
                Station("paint:" + c, x, yPaint, buckets.Length > 3 ? 98 : 112, Art.Get("dukkan/kova_" + c), new Color(0, 0, 0, 0), () => Paint(c), null);
            }

            // ---- parça ----
            _home = V(195, yB);
            _piece = Ui.Image(_stage, Art.Part("ham", null), 0, 0, "Piece"); _piece.raycastTarget = true;
            _pieceRt = (RectTransform)_piece.transform; At(_pieceRt, _home, 150 * k, 150 * k);
            _sim = Ui.Image(_pieceRt, Art.Get("dukkan/sim"), 46 * k, 46 * k, "Sim");
            var simRt = (RectTransform)_sim.transform; simRt.anchorMin = simRt.anchorMax = new Vector2(1, 1); simRt.anchoredPosition = new Vector2(-14 * k, -14 * k);
            _sim.gameObject.SetActive(false); Fx.Breathe(_sim.transform, 0.12f, 0.7f);
            var drag = _piece.gameObject.AddComponent<TrayDrag>();
            drag.Begin = s => { if (_busy) return false; _dragging = true; _idle = 0; Fx.Kill(_pieceRt, "move"); Fx.Kill(_pieceRt, "shake"); Audio.Play("piece_pick", 0.6f); _pieceRt.SetAsLastSibling(); Fx.Scale(_pieceRt, 1f, 1.15f, 0.12f, Ease.OutQuad); return true; };
            drag.Move = s => { if (Local(s, out var l)) _pieceRt.anchoredPosition = l; };
            drag.End = s => { _dragging = false; Fx.Scale(_pieceRt, 1.15f, 1f, 0.12f, Ease.OutQuad); Drop(); };

            _hint = Ui.Image(_stage, Art.Glow, 0, 0, "Hint"); At((RectTransform)_hint.transform, _home, 150 * k, 150 * k);
            _hint.gameObject.SetActive(false); HintTint(false);
            Fx.Breathe(_hint.transform, 0.12f, 0.7f);
            _coachHand = Coach.HandAt(_stage, 84 * k); _coachHand.gameObject.SetActive(false);   // ilk günler: parlayan yerin altında dokunan el

            // ---- üst bar ----
            var hud = Ui.HStack(root, 6 * k, 0, TextAnchor.MiddleLeft);
            hud.Place(x0 + 12 * k, 12 * k, 390 * k - 24 * k, 46 * k);
            _coins = Ui.Pill(hud, Art.Icon("coin"), Fmt.N(P.Coins), 100 * k, 40 * k);
            Ui.Spacer(hud);
            _upBtn = Ui.IconButton(hud, Art.Get("dukkan/sapka_tac"), Loc.T("shop.upgrades"), () => { if (!_busy) Upgrades(); }, 46 * k, Theme.Yellow);
            Ui.IconButton(hud, Art.Get("dukkan/oyun_odasi"), Loc.T("shop.playroom"), () => { if (!_busy) App.Nav.Show(new PlayroomScreen()); }, 46 * k);
            Ui.IconButton(hud, Art.Icon("home"), Loc.T("shop.home"), () => { if (!_busy || _dayOver) App.Nav.Show(new HomeScreen()); }, 46 * k);
            var keyB = Ui.IconButton(hud, Art.Icon("key"), Loc.T("factory.parent"), () => ParentGateModal.Open(App, () => App.Nav.Show(new ParentScreen())), 46 * k);
            // küçük yazılar: çocuk ikonların ne işe yaradığını görsün (okuyamayan için dokununca seslendirilir)
            void Cap(Component b, string key) => Ui.Caption(b.transform, Loc.T(key), 51 * k, 15 * k, (int)(11 * k), -4 * k);
            Cap(_upBtn, "shop.cap.up"); Cap(hud.GetChild(hud.childCount - 3), "shop.cap.play"); Cap(hud.GetChild(hud.childCount - 2), "shop.cap.home"); Cap(keyB, "shop.cap.parent");
            var row2 = Ui.HStack(root, 8 * k, 0, TextAnchor.MiddleLeft);
            row2.Place(x0 + 12 * k, 74 * k, 330 * k, 28 * k);   // 1.6.2: seviye tabelası eklenince 260 dar kaldı, "Gün 5" iki satıra bölünüyordu
            var dl = Ui.Label(row2, Loc.F("shop.day", ("n", _day)), (int)(16 * k), Theme.Ink, TextAnchor.MiddleLeft, true);
            dl.horizontalOverflow = HorizontalWrapMode.Overflow;
            _dots = Ui.HStack(row2, 4 * k, 0, TextAnchor.MiddleLeft);
            DrawDots();
            if (_event != "")
            {
                var ev = Ui.Icon(row2, Art.Icon(_event == "parti" ? "gift" : _event == "yildiz" ? "star" : "sparkle"), 24 * k);
                Fx.Breathe(ev.transform, 0.1f, 0.8f);
                ev.gameObject.AddComponent<Button>().onClick.AddListener(() => { Audio.Click(); Speech.Replay(Loc.T("event." + _event)); });
            }
            // dükkânın kasabadaki seviyesi: bina resmi + yıldızlar (büyütünce burada görünür; gün sonunda ek jeton getirir)
            {
                int slv = Kasaba.LevelOf(P, "dukkan");
                var gapx = Ui.Rect(row2, "Gap"); Ui.Size(gapx.gameObject, 6 * k, 1);
                _lvlSign = Ui.HStack(row2, 1 * k, 0, TextAnchor.MiddleLeft);
                var bi = Ui.Icon(_lvlSign, Art.Get("kasaba/dukkan_" + slv), 28 * k); bi.raycastTarget = false;
                for (int i = 0; i < Kasaba.MaxLevel; i++) Ui.Icon(_lvlSign, Art.Icon(i < slv ? "star" : "star_empty"), 10 * k).raycastTarget = false;
            }
            UpgradeNudge();

            // ---- Vida rehber çubuğu ----
            var gb = Ui.Box(root, "Guide", Theme.A(Color.white, 0.94f)); Ui.InkLine(gb, 4);
            ((RectTransform)gb.transform).Place(x0 + 10 * k, (Hd - 76) * k, 390 * k - 20 * k, 64 * k);
            var gr = Ui.HStack(gb.transform, 8 * k, (int)(8 * k), TextAnchor.MiddleLeft); gr.Stretch();
            _guideVida = Ui.Image(gr, Art.Vida("idle"), 50 * k, 50 * k, "Vida");
            _guide = Ui.Label(gr, "", (int)(17 * k), Theme.Ink, TextAnchor.MiddleLeft, true); Ui.Size(_guide.gameObject, -1, -1, 1);
            Ui.Listen(gr, 30 * k, () => Speech.Replay(_guide.text));
            _guideBox = gb.gameObject; _guideBox.SetActive(_day <= 1);
            var gbtn = gb.gameObject.AddComponent<Button>(); gbtn.transition = Selectable.Transition.None; gbtn.onClick.AddListener(() => Speech.Repeat());

            // kasabada "Git, bak!" ile gelindi: büyüyen dükkânın tabelası parlar, Vida ne kazandırdığını gösterir
            if (ShowGrow)
            {
                ShowGrow = false;
                Fx.To(_stage, 0.01f, Ease.Linear, _ => { }, () =>
                {
                    if (Closed || _lvlSign == null) return;
                    Fx.Pops(_lvlSign, 2, 1.7f, 0.6f, 0, 0.9f); Audio.Play("rare", 0.6f);
                    Fx.Sparkles(App.Nav.Overlay, App.Nav.Overlay.InverseTransformPoint(_lvlSign.position), 14, Theme.Yellow, 120 * k);
                    _guideVida.sprite = Art.Vida("mutlu"); Guide("town.got.dukkan", false);
                }, 0.7f, "grow");
            }
            if (_index >= Dukkan.CustomersPerDay) { DayEnd(); return; }
            // sezon kapısı / günlük sınır: yeni güne başlamadan (gün ortasında kesilmez)
            if (_index == 0 && Gate()) return;
            if (_index == 0 && Season.Finale(_day)) { Fx.To(_stage, 0.6f, Ease.Linear, _ => { }, () => { if (!Closed) { App.Nav.Toast(Loc.T("season.finale_day"), 3f); Speech.Say(Loc.T("season.finale_day")); } }, 0, "finale"); }
            // atölye → dükkân: çocuğun yaptığı oyuncağı bir müşteri satın alır, sonra günlük siparişler sürer
            if (SellIndex >= 0) { int si = SellIndex; SellIndex = -1; SellModal(si, NextCustomer); return; }
            NextCustomer();
        }

        /// <summary>Atölyeden "Dükkânda sat" ile gelinince satılacak tasarım (-1 = yok).</summary>
        public static int SellIndex = -1;
        /// <summary>Kasabada dükkân büyütüldükten sonra "Git, bak!" ile gelindi: seviye tabelası parlar.</summary>
        public static bool ShowGrow;
        private RectTransform _lvlSign;
        private string _event = "";

        private void SellModal(int index, Action then)
        {
            var p = App.Profile;
            if (index < 0 || index >= p.Designs.Count || p.Designs[index].Sold) { then(); return; }
            var d = p.Designs[index];
            var cust = Dukkan.Customer(_day + 7, 2);
            var card = App.Nav.Modal(false);
            var row = Ui.HStack(card, 24, 0, TextAnchor.MiddleCenter);
            var cf = Ui.Icon(row, Art.Get($"musteri/{cust}_mutlu"), 200); Fx.Breathe(cf.transform, 0.05f, 1f);
            var stage = Ui.Rect(row, "Toy"); Ui.Size(stage.gameObject, 240, 240);
            var v = DesignView.Build(stage, d, 220, "V", true); Fx.Breathe(v, 0.05f, 1.2f);
            Ui.Label(card, Loc.T("sell.ask"), 46, Theme.Ink, TextAnchor.MiddleCenter, true);
            Speech.Say(Loc.T("sell.ask"));
            var sb = Ui.Button(card, Loc.F("sell.btn", ("n", Sirada.SellCoins)), () =>
            {
                App.Nav.Close(card);
                if (!Sirada.Sell(p, index)) { then(); return; }
                App.Save(); if (_coins != null) _coins.text = Fmt.N(p.Coins);
                Audio.Play("coins"); Haptic.Success(); Fx.Confetti(App.Nav.Overlay, new Vector2(0, 200), 30);
                App.Nav.Toast(Loc.T("sell.done"), 2.6f); Speech.Say(Loc.T("sell.done"));
                int soldN = p.Designs.Count(x => x.Sold);
                Analytics.Track("design_sold", ("n", soldN));
                if (soldN == 1) Analytics.Track("first_sale");   // GA hedef olayı
                ParentMoment.Due(p, soldN); App.Save();   // 1.6.6: ana ekrana dönüşte ebeveyne kısa kart
                Bag.Bought(p, cust); Bag.Count(p, "sales", 1, DateTime.Now);
                Fx.To(_stage, 0.01f, Ease.Linear, _ => { }, () => { if (!Closed) then(); }, 2.6f, "aftersell");   // 1.6.2: satış sonrası reklam yok (yalnız gün/bölüm/tur sonu)
            }, Theme.Teal, Color.white, -1, 140, 50, Art.Icon("coin"));
            sb.GetComponentInChildren<Text>().color = Color.white; Fx.Breathe(sb.transform, 0.04f, 1.1f);
        }

        private void Station(string key, float x, float y, float size, Sprite icon, Color bg, Action onTap, Sprite badge)
        {
            var box = Ui.Box(_stage, key, bg, 0, 0, bg.a > 0 ? Art.Round : null);
            var rt = (RectTransform)box.transform; At(rt, V(x, y), size * k, size * k);
            if (bg.a > 0) Ui.InkLine(box, 4);
            var ic = Ui.Image(rt, icon, size * (bg.a > 0 ? 0.74f : 1f) * k, size * (bg.a > 0 ? 0.74f : 1f) * k, "Icon");
            var irt = (RectTransform)ic.transform; irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f); irt.anchoredPosition = Vector2.zero;
            if (badge != null)
            {
                var b = Ui.Image(rt, badge, 34 * k, 34 * k, "Badge");
                var brt = (RectTransform)b.transform; brt.anchorMin = brt.anchorMax = new Vector2(0, 1); brt.anchoredPosition = new Vector2(4 * k, -4 * k);
            }
            var btn = box.gameObject.AddComponent<Button>(); btn.targetGraphic = box; btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => { _idle = 0; onTap(); });
            _stations[key] = rt;
        }

        private bool Local(Vector2 screen, out Vector2 local) => RectTransformUtility.ScreenPointToLocalPointInRectangle(_stage, screen, null, out local);

        // ---------------- müşteri akışı ----------------
        private void NextCustomer()
        {
            _order = Dukkan.Order(_day, _index); _done = _order.Select(_ => false).ToList(); _wrong = false; _wrongStreak = 0; _guided = false; _recipeOpen = false; _refuses = 0;
            // 1.6.5: çocuğun sattığı tasarım dükkânda yaşar: bazı müşteriler onun oyuncağından ister (sıradaki müşteriden önce)
            int want = ShopDesign.Wanted(P, _day, _index);
            if (want >= 0 && P.SeenIntros.Add("dc:" + _day + ":" + _index)) { App.Save(); DesignCustomer(want); return; }
            _animal = Dukkan.Customer(_day, _index);
            _customer.sprite = Art.Get($"musteri/{_animal}_idle"); _customer.enabled = true;
            string hat = Dukkan.Hat(P.ShopOwned, _day, _index);
            _hat.enabled = hat != null; if (hat != null) _hat.sprite = Art.Get("dukkan/" + hat);
            _hurry = Dukkan.Hurry(_day, _index) || QaHurry; _hurryTotal = _hurryLeft = _hurry ? Mathf.Max(13f, Dukkan.HurrySeconds(_day, _index)) : 0;
            _hurryBar.SetActive(false);
            _bubble.gameObject.SetActive(false); _recipe.gameObject.SetActive(false);
            _busy = true;
            NewPiece(false);
            Audio.Play("ui_open", 0.6f);
            Fx.Move(_custRt, V(-160, _custY), V(118, _custY), 0.55f, Ease.OutBack, 0.15f, () =>
            {
                if (Closed) return;
                DrawOrder(); _bubble.gameObject.SetActive(true); Fx.PopIn(_bubble, 0.3f); Audio.Play("new_item", 0.6f);
                Fx.Breathe(_custRt, 0.03f, 1.4f);
                _busy = false;
                if (_hurry) { _hurryBar.SetActive(true); _hurryFill.transform.localScale = Vector3.one; if (Said.Add("shop.hurry")) Guide("shop.hurry", true); Audio.Play("ui_open", 0.5f); }
                if (Dukkan.IsBig(_day, _index))
                {
                    Badge(Loc.T("shop.big"), _bubble.anchoredPosition + new Vector2(0, 90 * k), Theme.Red);
                    Guide("shop.big_say", true); _guideVida.sprite = Art.Vida("mutlu");
                    Fx.Pop(_custRt, 1.15f, 0.5f); Audio.Play("rare", 0.7f);
                }
                if (_day == 1 && _index == 0) Once("shop.intro");
                if (_index == 0) Introduce();
                if (_index == 0 && _event != "" && _day > 1) { var em = Loc.T("event." + _event); App.Nav.Toast(em, 3.2f); if (!Said.Contains("shop.co")) Fx.To(_stage, 1.2f, Ease.Linear, _ => { }, () => { if (!Closed) Speech.Say(em); }, 0, "eventsay"); }
                Advise(_day <= 1);
                // bağ kurma: oyuncak almış müşteri geri gelince teşekkür eder
                if (Bag.TakeThanks(App.Profile, _animal))
                {
                    App.Save(); var tm = Loc.T("shop.thanks");
                    Fx.Pop(_custRt, 1.12f, 0.4f); Audio.Play("rare", 0.6f);
                    App.Nav.Toast(tm, 3f); Speech.Say(tm); Analytics.Track("cust_thanks");
                }
            });
        }

        private void DrawOrder()
        {
            DrawRecipe();
            Ui.Clear(_orderRow);
            for (int i = 0; i < _order.Count; i++)
            {
                var (shape, color) = Atolye.Split(Dukkan.Base(_order[i]));
                var ic = Ui.Icon(_orderRow, Art.Part(shape, color), (_order.Count > 2 ? 52 : _order.Count > 1 ? 78 : 104) * k);
                if (Dukkan.Shiny(_order[i]))
                {
                    Fx.Shimmer(ic);
                    var sp = Ui.Image(ic.transform, Art.Get("dukkan/sim"), 36 * k, 36 * k, "Sim");
                    var srt = (RectTransform)sp.transform; srt.anchorMin = srt.anchorMax = new Vector2(1, 1); srt.anchoredPosition = new Vector2(-6 * k, -6 * k);
                }
                if (_done[i])
                {
                    ic.color = new Color(1, 1, 1, 0.35f);
                    var ok = Ui.Image(ic.transform, Art.Icon("check"), 34 * k, 34 * k, "Ok");
                    var ort = (RectTransform)ok.transform; ort.anchorMin = ort.anchorMax = new Vector2(0.5f, 0.5f); ort.anchoredPosition = Vector2.zero;
                }
            }
        }

        /// <summary>
        /// Karışım tarifi: sıradaki karışık renkli oyuncak için "kırmızı kova + mavi kova = mor oyuncak".
        /// Parça ilk renge boyandıysa o kova tiklenir, ikincisi zıplar. 5 yaş okumadan anlar.
        /// </summary>
        private void DrawRecipe()
        {
            int i = _done.FindIndex(d => !d);
            string color = i < 0 ? null : Atolye.Split(Dukkan.Base(_order[i])).color;
            bool show = color != null && Dukkan.Mixing(_day) && !Dukkan.Primary.Contains(color) && color != "none";
            _recipe.gameObject.SetActive(show);
            if (!show) return;
            Ui.Clear(_recipe);
            var row = Ui.HStack(_recipe, 4 * k, (int)(4 * k), TextAnchor.MiddleCenter); row.Stretch();
            var (a, b) = Parts(color);
            if (_color == b) (a, b) = (b, a);
            bool hide = Dukkan.Tier == 2 && P.ShopMixed >= 3 && !_guided && !_recipeOpen;            // çocuk diğerinden başladıysa sırayı ona göre göster
            bool aDone = _color == a || _color == color, bDone = _color == color;
            Image Step(string bucket, bool done)
            {
                if (hide && !done) { var q = Ui.Label(row, "?", (int)(32 * k), Theme.Ink, TextAnchor.MiddleCenter, true); Ui.Size(q.gameObject, 44 * k, 44 * k); return Ui.Icon(row, null, 1); }
                var ic = Ui.Icon(row, Art.Get("dukkan/kova_" + bucket), 44 * k);
                if (done) { var ck = Ui.Image(ic.transform, Art.Icon("check"), 26 * k, 26 * k, "Ok"); var cr = (RectTransform)ck.transform; cr.anchorMin = cr.anchorMax = new Vector2(1, 0); cr.anchoredPosition = new Vector2(-4 * k, 6 * k); }
                return ic;
            }
            var ia = Step(a, aDone);
            Ui.Label(row, "+", (int)(26 * k), Theme.Ink, TextAnchor.MiddleCenter, true);
            var ib = Step(b, bDone);
            Ui.Label(row, "=", (int)(26 * k), Theme.Ink, TextAnchor.MiddleCenter, true);
            var shape = Atolye.Split(Dukkan.Base(_order[i])).shape;
            var res = Ui.Icon(row, Art.Part(shape == "araba" ? "top" : shape, color), 44 * k);
            if (bDone) Fx.Pop(res.transform, 1.25f, 0.35f);
            else Fx.Breathe((aDone ? ib : ia).transform, 0.14f, 0.6f);   // sıradaki kova zıplar
        }

        /// <summary>Yeni açılan şey: üstünde zıplayan ok + "YENİ" etiketi, Vida söyler. Çocuk oraya dokununca kaybolur.</summary>
        private void Introduce()
        {
            // katmana göre aynı gün birden çok şey açılabilir (10–12 yaş): hepsinin oku çıkar, Vida en yenisini söyler
            string say = null;
            if (_day == Dukkan.YellowDay && _day > 1) { Callout("paint:yellow"); say = "shop.co.yellow"; }
            if (_day == Dukkan.MixDay) { Callout("recipe"); say = "shop.co.mix"; }
            if (_day == Dukkan.CarsDay) { Callout("cut:govde"); Callout("wheel"); say = "shop.co.car"; }
            if (_day == Dukkan.TwoDay && _order.Count > 1) { Callout("bubble"); say = "shop.co.two"; }
            if (_day == Dukkan.GlitterDay) { Callout("glitter"); say ??= "shop.co.glitter"; }
            if (_day == Dukkan.ThreeDay && _order.Count > 2) { Callout("bubble"); say = "shop.co.three"; }
            if (say != null) Say(say);
            void Say(string key) { Guide(key, true); _guideVida.sprite = Art.Vida("mutlu"); _guideHide = 7f; }
        }

        private void Callout(string target)
        {
            RectTransform trt = target == "recipe" ? _recipe : target == "bubble" ? _bubble : _stations.TryGetValue(target, out var st) ? st : null;
            if (trt == null || _callouts.ContainsKey(target)) return;
            var holder = Ui.Rect(_stage, "New:" + target);
            holder.anchorMin = holder.anchorMax = new Vector2(0, 1); holder.pivot = new Vector2(0.5f, 0f);
            holder.sizeDelta = new Vector2(110 * k, 120 * k);
            // tarif şeridinde ok alttan yukarı bakar (balondaki siparişi örtmesin)
            bool below = target == "recipe";
            var basePos = trt.anchoredPosition + new Vector2(0, (below ? -1 : 1) * (trt.sizeDelta.y * 0.5f + 2 * k));
            holder.anchoredPosition = basePos;
            if (below) holder.localRotation = Quaternion.Euler(0, 0, 180);
            var ar = Ui.Image(holder, Art.Icon("arrow"), 66 * k, 66 * k, "Arrow");
            var art = (RectTransform)ar.transform; art.anchorMin = art.anchorMax = new Vector2(0.5f, 0f); art.pivot = new Vector2(0.5f, 0f); art.anchoredPosition = Vector2.zero;
            var tag = Ui.Box(holder, "Tag", Theme.Red, 0, 0, Art.Pill); Ui.InkLine(tag, 3);
            var tr = (RectTransform)tag.transform; tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0f); tr.pivot = new Vector2(0.5f, 0f);
            tr.sizeDelta = new Vector2(96 * k, 34 * k); tr.anchoredPosition = new Vector2(0, 68 * k);
            var tl = Ui.Label(tr, Loc.T("shop.new_badge"), (int)(17 * k), Color.white, TextAnchor.MiddleCenter, true); ((RectTransform)tl.transform).Stretch();
            if (below) tr.localRotation = Quaternion.Euler(0, 0, 180);
            Fx.PopIn(holder, 0.35f, 0.2f);
            void Bob(bool up)
            {
                if (holder == null) return;
                float dir = below ? -1 : 1;
                var a = basePos + new Vector2(0, (up ? 0 : 16) * k * dir); var b = basePos + new Vector2(0, (up ? 16 : 0) * k * dir);
                Fx.Move(holder, a, b, 0.42f, Ease.InOutQuad, 0, () => Bob(!up));
            }
            Bob(true);
            _callouts[target] = holder.gameObject;
            Fx.To(holder.gameObject.GetComponent<RectTransform>(), 9f, Ease.Linear, _ => { }, () => Uncall(target), 0, "auto");   // ekranı uzun süre kalabalıklaştırmasın
        }

        private void Uncall(string target)
        {
            if (!_callouts.TryGetValue(target, out var go)) return;
            _callouts.Remove(target);
            if (go != null) UnityEngine.Object.Destroy(go);
        }

        /// <summary>Üst raf: en son yapılan oyuncaklar birikir (koleksiyon görünür).</summary>
        private void DrawShelf(bool popNewest)
        {
            Ui.Clear(_shelf);
            float shelfY = 150f / 844f * Hd;
            var made = _recent.Count > 0 ? _recent : P.ShopToys.OrderBy(x => x).ToList();
            for (int i = 0; i < made.Count && i < 8; i++)
            {
                var (sh, co) = Atolye.Split(Dukkan.Base(made[made.Count - 1 - i]));
                var ti = Ui.Image(_shelf, Art.Part(sh, co), 0, 0, "Toy"); At((RectTransform)ti.transform, V(28 + i * 47, shelfY - 20), 42 * k, 42 * k);
                if (i == 0 && popNewest) Fx.PopIn(ti.transform, 0.35f);
            }
        }
        private readonly List<string> _recent = new List<string>();

        private void DrawDots()
        {
            Ui.Clear(_dots);
            for (int i = 0; i < Dukkan.CustomersPerDay; i++)
            {
                var h = Ui.Icon(_dots, Art.Get("dukkan/kalp"), 20 * k);
                if (i >= _index) h.color = new Color(0.2f, 0.15f, 0.1f, 0.25f);
            }
        }

        private void NewPiece(bool sound)
        {
            _shape = "ham"; _color = "none"; SetShiny(false);
            _piece.sprite = Art.Part("ham", null); _piece.enabled = true; _pieceRt.localScale = Vector3.one;
            _pieceRt.anchoredPosition = _home; _pieceRt.localRotation = Quaternion.identity;
            Fx.PopIn(_pieceRt, 0.25f);
            // yeni (boyasız) parça: karışım tarifindeki tikler sıfırlanır (test: önceki oyuncağın kırmızısı yeni tarifte tikli kalıyordu)
            // balon henüz görünmüyorsa (müşteri yürüyor) tarif de çizilmez (1.6.1: tarif kutusu müşteriden önce beliriyordu)
            if (_order != null && _done != null && _recipe != null && _done.Count == _order.Count && _bubble != null && _bubble.gameObject.activeSelf) DrawRecipe();
            if (sound) { Audio.Play("piece_return", 0.6f); Advise(false); }
        }

        private string Key => Catalog.ToyKey(_shape, _color) + (_shiny ? "!" : "");
        private int MatchIndex() { for (int i = 0; i < _order.Count; i++) if (!_done[i] && Dukkan.Matches(_order[i], Key)) return i; return -1; }
        private void SetShiny(bool on) { _shiny = on; if (_sim != null) _sim.gameObject.SetActive(on); }

        // ---------------- fabrika kolisi ----------------
        private Text _crateCount;
        private void CrateBadge()
        {
            if (!_stations.TryGetValue("crate", out var rt)) return;
            if (_crateCount == null)
            {
                var b = Ui.Box(rt, "Count", Theme.Red, 0, 0, Art.Round); Ui.InkLine(b, 3);
                var brt = (RectTransform)b.transform; brt.anchorMin = brt.anchorMax = new Vector2(1, 1); brt.sizeDelta = new Vector2(28 * k, 28 * k); brt.anchoredPosition = new Vector2(-15 * k, -15 * k);
                _crateCount = Ui.Label(b.transform, "", (int)(15 * k), Color.white, TextAnchor.MiddleCenter, true);
                ((RectTransform)_crateCount.transform).Stretch();
            }
            _crateCount.text = P.CrateCount.ToString();
            rt.gameObject.SetActive(P.CrateCount > 0);
        }

        /// <summary>Koliden siparişe uyan oyuncağı alır (fabrikada yapılmış): parça doğrudan o oyuncak olur.</summary>
        private void TakeCrate()
        {
            if (_busy) return;
            string pick = null;
            for (int i = 0; i < _order.Count && pick == null; i++)
            {
                if (_done[i]) continue;
                var b = Dukkan.Base(_order[i]);
                if (P.Crate.TryGetValue(b, out var n) && n > 0) pick = b;
            }
            if (pick == null) { Refuse("shop.crate_none"); return; }
            Visit("crate", () =>
            {
                P.TakeFromCrate(pick); App.Save();
                var (sh, co) = Atolye.Split(pick);
                _shape = sh; _color = co; SetShiny(false); _piece.sprite = Art.Part(sh, co);
                Audio.Play("box_in", 0.7f); Haptic.Light();
                Fx.Sparkles(_stage, _pieceRt.anchoredPosition, 14, Theme.Yellow, 120 * k);
                Badge(Loc.T("shop.crate_from"), _pieceRt.anchoredPosition + new Vector2(0, 120 * k), Theme.YellowDark);
                if (Said.Add("shop.crate_use")) Guide("shop.crate_use", true);
                CrateBadge();
                Analytics.Track("shop_crate", ("toy", pick), ("left", P.CrateCount));
            });
        }

        private void Glitter()
        {
            if (_busy) return;
            if (_shape == "ham") { Refuse("shop.cut_first"); return; }
            Visit("glitter", () =>
            {
                SetShiny(true); Audio.Play("rare", 0.7f); Haptic.Light();
                Fx.Sparkles(_stage, _pieceRt.anchoredPosition, 16, Theme.Yellow, 130 * k);
                Fx.Flash(_stage, _pieceRt.anchoredPosition, 240 * k, Theme.Hex("FFF3CC"), 0.45f);
            });
        }

        // ---------------- istasyonlar ----------------
        private void Drop()
        {
            string best = null; float bs = 1f;
            foreach (var kv in _stations)
            {
                if (kv.Key == "reset") continue;
                float reach = (kv.Key == "customer" ? 130 : 78) * k;
                float sc = Vector2.Distance(kv.Value.anchoredPosition, _pieceRt.anchoredPosition) / reach;
                if (sc < bs) { bs = sc; best = kv.Key; }
            }
            // tezgâhın üstüne (müşteri, balon, raf) bırakılan parça müşteriye verilir; çocuk tam hayvanı tutturmak zorunda değil
            if (_pieceRt.anchoredPosition.y > -(_benchTop - 6) * k && (best == null || best == "customer" || bs > 0.6f)) best = "customer";
            if (best == null) { Fx.Move(_pieceRt, _pieceRt.anchoredPosition, _home, 0.2f, Ease.OutBack); return; }
            if (best == "customer") Give();
            else if (best == "wheel") Wheel();
            else if (best == "glitter") Glitter();
            else if (best == "crate") TakeCrate();
            else if (best.StartsWith("cut:")) Cut(best.Substring(4));
            else Paint(best.Substring(6));
        }

        /// <summary>Parça istasyona gider, orada bir şey olur, yerine döner.</summary>
        private void Visit(string station, Action atStation, float dy = 0)
        {
            _busy = true; _hint.gameObject.SetActive(false); _coachHand.gameObject.SetActive(false); Uncall(station);
            var to = _stations[station].anchoredPosition + new Vector2(0, dy * k);
            _pieceRt.SetAsLastSibling();
            Fx.Move(_pieceRt, _pieceRt.anchoredPosition, to, 0.16f, Ease.OutQuad, 0, () =>
            {
                if (Closed) return;
                atStation();
                Fx.Pop(_pieceRt, 1.25f, 0.28f);
                Fx.Move(_pieceRt, to, _home, 0.22f, Ease.OutBack, 0.22f, () => { _busy = false; Advise(_day <= 1); });
            });
        }

        private void Refuse(string sayKey)
        {
            Audio.Play("ui_locked", 0.7f);
            // önce yerinde sallanır, sonra tezgâha döner. (İkisi aynı anda başlarsa sallanma bitince parçayı bırakıldığı yere geri
            // koyuyordu: ham parça müşterinin yüzünde kalıyordu.)
            var at = _pieceRt.anchoredPosition;
            Fx.Shake(_pieceRt, 14 * k, 0.24f);
            if (!_dragging) Fx.Move(_pieceRt, at, _home, 0.2f, Ease.OutBack, 0.26f);
            Guide(sayKey, true); _guideVida.sprite = Art.Vida("saskin");
            // sıra hatası yardım sayılır: biraz sonra doğru istasyonu el + ışıkla göster; aynı müşteride 2. kez olursa birlikte yapalım
            if (++_refuses >= 2) _guided = true;
            Fx.To(_stage, 1.3f, Ease.Linear, _ => { }, () => { if (!Closed && !_busy) Advise(true, true); }, 0, "refuseHelp");
        }
        private int _refuses;

        private void Cut(string shape)
        {
            if (_busy) return;
            Visit("cut:" + shape, () =>
            {
                _shape = shape; _color = "none"; SetShiny(false); _piece.sprite = Art.Part(shape, "none");
                Audio.Play("cutter", 0.8f); Haptic.Light();
                Fx.Sparkles(_stage, _pieceRt.anchoredPosition, 8, Theme.Teal, 90 * k);
            });
        }

        private void Paint(string bucket)
        {
            if (_busy) return;
            if (_shape == "ham") { Refuse("shop.cut_first"); return; }
            Visit("paint:" + bucket, () =>
            {
                string before = _color;
                _color = bucket == "su" ? "none" : Dukkan.Paint(_color, bucket, Dukkan.Mixing(_day));
                // yanlış renge batırdı (ör. kırmızı istenirken mavi): teslimi beklemeden doğru kova parlar, Vida rengi söyler
                var want = WantColor();
                if (want != null && bucket != "su" && _color != want && Dukkan.Primary.Contains(want) && !Dukkan.Mixing(_day))
                    Fx.To(_stage, 0.5f, Ease.Linear, _ => { }, () => { if (!Closed && !_busy) Advise(true, true); }, 0, "wrongpaint");
                if (bucket == "su") SetShiny(false);
                _piece.sprite = Art.Part(_shape, _color);
                Audio.Play(bucket == "su" ? "piece_return" : "painter", 0.8f); Haptic.Light();
                var col = Tint(_color == "none" ? "su" : _color);
                Fx.Sparkles(_stage, _pieceRt.anchoredPosition, 12, col, 110 * k);
                if (_color != before && _color != bucket && bucket != "su") { Audio.Play("rare", 0.5f); Fx.Flash(_stage, _pieceRt.anchoredPosition, 220 * k, col, 0.45f); }   // karışım anı
                Uncall("recipe"); DrawRecipe();
            }, -18);
        }

        private void Wheel()
        {
            if (_busy) return;
            if (_shape != "govde") { Refuse(_shape == "ham" ? "shop.cut_first" : "shop.need_body"); return; }
            Visit("wheel", () => { _shape = "araba"; _piece.sprite = Art.Part("araba", _color); Audio.Play("joiner", 0.8f); Haptic.Light(); Fx.Sparkles(_stage, _pieceRt.anchoredPosition, 8, Theme.Slate, 90 * k); });
        }

        private static Color Tint(string c)
        {
            switch (c)
            {
                case "red": return Theme.Red; case "blue": return Theme.Blue; case "yellow": return Theme.Yellow; case "green": return Theme.Green;
                case "orange": return Theme.Hex("FF9838"); case "purple": return Theme.Hex("9B5DE5"); default: return Theme.Hex("8CCBF2");
            }
        }

        // ---------------- teslim ----------------
        private void Give()
        {
            if (_busy) return;
            _idle = 0;
            if (_shape == "ham") { Refuse("shop.cut_first"); return; }
            _busy = true; _hint.gameObject.SetActive(false); _coachHand.gameObject.SetActive(false); Uncall("bubble");
            int m = MatchIndex();
            string key = Key, shape = _shape;
            var hand = _custRt.anchoredPosition + new Vector2(70 * k, -40 * k);
            _pieceRt.SetAsLastSibling();
            Fx.Move(_pieceRt, _pieceRt.anchoredPosition, hand, 0.25f, Ease.OutCubic, 0, () =>
            {
                if (Closed) return;
                Fx.Kill(_custRt); _custRt.localScale = Vector3.one;
                _sim.gameObject.SetActive(false);
                bool isNew = P.ShopToys.Add(key);
                if (_recent.Count == 0) _recent.AddRange(P.ShopToys.Where(t => t != key).OrderBy(x => x));
                _recent.Remove(key); _recent.Add(key); DrawShelf(true);
                if (isNew)
                {
                    // keşif ödülü: sipariş dışı denemeler de koleksiyona girer ve jeton kazandırır
                    Analytics.Track("shop_new_toy", ("toy", key), ("count", P.ShopToys.Count));
                    P.Coins += Dukkan.CoinsNewToy;
                    Badge(Loc.T("shop.new_toy"), hand + new Vector2(0, 150 * k), Theme.Teal);
                    Audio.Play("new_item", 0.7f);
                }
                if (m >= 0) Right(m, shape, hand); else Wrong(hand);
            });
        }

        private void Right(int m, string shape, Vector2 hand)
        {
            _done[m] = true;
            Daily.OnShopToy(P, Atolye.Split(Dukkan.Base(_order[m])).color, DateTime.Now);   // Vida'nın dileği dükkânda da tutar
            if (!Dukkan.Primary.Contains(Atolye.Split(Dukkan.Base(_order[m])).color) && Atolye.Split(Dukkan.Base(_order[m])).color != "none") P.ShopMixed++;
            _wrongStreak = 0;
            int coins = Dukkan.CoinsRight + (_wrong ? 0 : Dukkan.CoinsFirstTry);
            bool allDone = _done.All(d => d);
            if (_hurry && allDone && _hurryLeft > 0)
            {
                coins += Dukkan.CoinsHurry; _hurry = false; _hurryBar.SetActive(false);
                Badge(Loc.T("shop.fast"), hand + new Vector2(0, 200 * k), Theme.YellowDark); Audio.Play("rare", 0.6f);
            }
            if (allDone && Dukkan.IsBig(_day, _index))
            {
                coins += Dukkan.CoinsBig;
                Badge(Loc.T("shop.big_done"), hand + new Vector2(0, 240 * k), Theme.Red); Audio.Play("star_3", 0.8f);
                Fx.Confetti(_stage, hand, 40, 1.1f);
                Analytics.Track("shop_big_done", ("day", _day));
            }
            if (allDone && _event != "") { int ec = DayEvent.PerCustomer(_event, !_wrong); if (ec > 0) { coins += ec; Badge(Loc.T("event.badge." + _event), hand + new Vector2(0, 280 * k), Theme.Teal); } }
            AddCoins(coins, hand);
            _customer.sprite = Art.Get($"musteri/{_animal}_mutlu");
            Audio.Play("success", 0.8f); Haptic.Success();
            Fx.Move(_custRt, _custRt.anchoredPosition, _custRt.anchoredPosition + new Vector2(0, 26 * k), 0.16f, Ease.OutQuad, 0, () =>
                Fx.Move(_custRt, _custRt.anchoredPosition, V(118, _custY), 0.2f, Ease.InQuad));
            for (int i = 0; i < 3; i++) Heart(_custRt.anchoredPosition + new Vector2((i - 1) * 46 * k, 70 * k), i * 0.08f);
            Fx.Confetti(_stage, hand, 18, 0.7f);
            _guideVida.sprite = Art.Vida("mutlu"); Guide(Praise[(_day * 5 + _index) % Praise.Length], true);   // her müşteride kısa, değişen övgü
            DrawOrder();
            Alive(shape, hand, () =>
            {
                if (Closed) return;
                if (_done.All(d => d)) CustomerDone(); else { NewPiece(false); _customer.sprite = Art.Get($"musteri/{_animal}_idle"); _busy = false; Advise(_day <= 1); }
            });
        }

        /// <summary>
        /// Yanlış teslimde neyin farklı olduğu: shape | wheel | color | shine | noshine (bulunamazsa null).
        /// En çok benzeyen açık siparişle karşılaştırılır; oi = o siparişin balondaki sırası.
        /// </summary>
        private string Missing(out int oi)
        {
            oi = -1; int bestScore = -1;
            for (int i = 0; i < _order.Count; i++)
            {
                if (_done[i]) continue;
                var (s, c) = Atolye.Split(Dukkan.Base(_order[i])); bool sh = Dukkan.Shiny(_order[i]);
                int score = (s == _shape ? 4 : s == "araba" && _shape == "govde" ? 3 : 0) + (c == _color ? 2 : 0) + (sh == _shiny ? 1 : 0);
                if (score > bestScore) { bestScore = score; oi = i; }
            }
            if (oi < 0) return null;
            var (ws, wc) = Atolye.Split(Dukkan.Base(_order[oi])); bool wsh = Dukkan.Shiny(_order[oi]);
            if (ws != _shape) return ws == "araba" && _shape == "govde" ? "wheel" : "shape";
            if (wc != _color) return "color";
            if (wsh && !_shiny) return "shine";
            if (!wsh && _shiny) return "noshine";
            return null;
        }

        private void Wrong(Vector2 hand)
        {
            _wrong = true; _wrongStreak++;
            if (_wrongStreak >= 2) _guided = true;   // iki kez olmadı: artık her adımı birlikte yapalım
            AddCoins(Dukkan.CoinsWrong, hand);
            _customer.sprite = Art.Get($"musteri/{_animal}_saskin");
            Audio.Play("fail_soft", 0.6f); Fx.Shake(_bubble, 12 * k, 0.4f); Fx.Pop(_bubble, 1.15f, 0.4f);
            // 1.6.2: "başka bir şey istiyor" yerine neyin farklı olduğu söylenir (şekil / renk / tekerlek / sim) ve balondaki o oyuncak zıplar
            string miss = Missing(out int oi);
            _guideVida.sprite = Art.Vida("saskin"); Guide(miss != null ? "shop.miss_" + miss : "shop.wrong", true);
            if (oi >= 0 && oi < _orderRow.childCount) Fx.Pops(_orderRow.GetChild(oi), 2, 1.4f, 0.45f, 0.2f, 0.9f);
            float holdMsg = miss != null ? 1.5f : 0f;   // cümle bitmeden rehber yazısı "kes"e dönmesin
            // oyuncak oyun odasına uçar: boşa gitmez
            var box = V(248, 35);
            Fx.Move(_pieceRt, hand, box, 0.5f, Ease.InOutQuad, 0.45f, () =>
            {
                if (Closed) return;
                Audio.Play("toy_to_shelf", 0.6f);
                NewPiece(false); _customer.sprite = Art.Get($"musteri/{_animal}_idle"); _busy = false;
                if (_guided && holdMsg <= 0) { Guide("shop.help", true); Fx.Pop(_bubble, 1.18f, 0.4f); Fx.To(_stage, 2.2f, Ease.Linear, _ => { }, () => { if (!Closed && !_busy) Advise(true, true); }, 0, "help"); }
                if (holdMsg > 0) Fx.To(_stage, holdMsg, Ease.Linear, _ => { }, () => { if (!Closed && !_busy && !_dragging) Advise(true, _guided); }, 0, "missAdvise");
                else Advise(true);
            });
            Fx.Scale(_pieceRt, 1f, 0.3f, 0.5f, Ease.InQuad, 0.45f, () => { if (!Closed) _pieceRt.localScale = Vector3.one; });
            Analytics.Track("shop_wrong", ("day", _day), ("want", string.Join("+", _order)), ("got", Key), ("miss", miss ?? ""));
        }

        /// <summary>Oyuncak canlanır: top zıplar, araba sürüp gider, blok takla atar.</summary>
        private void Alive(string shape, Vector2 from, Action done)
        {
            var rt = _pieceRt;
            if (shape == "araba")
            {
                Audio.Play("run_start", 0.5f);
                Fx.Move(rt, from, from + new Vector2(-30 * k, -30 * k), 0.18f, Ease.OutQuad, 0.15f, () =>
                    Fx.Move(rt, rt.anchoredPosition, new Vector2(App.Width + 120 * k, from.y - 30 * k), 0.55f, Ease.InQuad, 0, () => { _piece.enabled = false; done(); }));
            }
            else if (shape == "top")
            {
                Fx.To(rt, 0.95f, Ease.Linear, t =>
                {
                    float hop = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3)) * (1 - t * 0.6f) * 90 * k;
                    rt.anchoredPosition = from + new Vector2(t * 120 * k, hop - 20 * k);
                    if (t > 0.05f && hop < 6 * k && _lastHop >= 6 * k) Audio.Note(_hopNote++, 0.5f);
                    _lastHop = hop;
                }, () => { _piece.enabled = false; done(); }, 0.15f);
            }
            else
            {
                Fx.To(rt, 0.7f, Ease.OutCubic, t =>
                {
                    rt.localRotation = Quaternion.Euler(0, 0, -360 * t);
                    rt.anchoredPosition = from + new Vector2(0, Mathf.Sin(t * Mathf.PI) * 70 * k);
                }, () => { rt.localRotation = Quaternion.identity; _piece.enabled = false; done(); }, 0.15f);
                Audio.Play("star_2", 0.5f);
            }
        }
        private float _lastHop; private int _hopNote;

        /// <summary>
        /// Tasarım müşterisi: çocuğun daha önce sattığı kendi oyuncağını ister. Balonda o tasarım görünür; çocuk "Ver"e dokunur,
        /// oyuncak uçar, müşteri sevinir (+8). Sonra günün normal müşterisi gelir (gün sayacı ilerlemez).
        /// </summary>
        private void DesignCustomer(int di)
        {
            var d = P.Designs[di];
            string animal = Dukkan.Customer(_day + 11, _index + 1);
            _customer.sprite = Art.Get($"musteri/{animal}_idle"); _customer.enabled = true; _hat.enabled = false;
            _hurry = false; _hurryBar.SetActive(false); _bubble.gameObject.SetActive(false); _recipe.gameObject.SetActive(false);
            _hint.gameObject.SetActive(false); _coachHand.gameObject.SetActive(false);
            _busy = true; _piece.enabled = false;
            Analytics.Track("shop_design_customer", ("day", _day));
            Fx.Move(_custRt, V(-160, _custY), V(118, _custY), 0.55f, Ease.OutBack, 0.15f, () =>
            {
                if (Closed) return;
                Ui.Clear(_orderRow);
                var holder = Ui.Rect(_orderRow, "Want"); Ui.Size(holder.gameObject, 104 * k, 104 * k);
                var dv = DesignView.Build(holder, d, 100 * k, "Design", true);
                var heart = Ui.Image(holder, Art.Get("dukkan/kalp"), 30 * k, 30 * k, "Heart"); var hr = (RectTransform)heart.transform; hr.anchorMin = hr.anchorMax = new Vector2(1, 1); hr.anchoredPosition = new Vector2(-4 * k, -4 * k);
                Fx.Breathe(heart.transform, 0.12f, 0.6f);
                _bubble.gameObject.SetActive(true); Fx.PopIn(_bubble, 0.3f); Audio.Play("rare", 0.7f);
                _guideVida.sprite = Art.Vida("mutlu"); Guide("shop.design_want", true);
                var give = Ui.Button(_stage, Loc.F("shop.design_give", ("n", ShopDesign.Coins)), null, Theme.Yellow, Theme.Ink, -1, 52 * k, (int)(18 * k), Art.Icon("gift"));
                var grt = (RectTransform)give.transform; At(grt, V(270, _custY + 100), 200 * k, 52 * k);
                Fx.Breathe(give.transform, 0.06f, 0.9f); Coach.Hand(give.transform, 56 * k);
                give.onClick.AddListener(() =>
                {
                    if (Closed || give == null) return;
                    UnityEngine.Object.Destroy(give.gameObject);
                    var hand = _custRt.anchoredPosition + new Vector2(70 * k, -40 * k);
                    var fly = DesignView.Build(_stage, d, 110 * k, "Fly", true); At(fly, _bubble.anchoredPosition, 110 * k, 110 * k);
                    _bubble.gameObject.SetActive(false);
                    Fx.Move(fly, fly.anchoredPosition, hand, 0.4f, Ease.OutCubic, 0, () =>
                    {
                        if (Closed) return;
                        _customer.sprite = Art.Get($"musteri/{animal}_mutlu");
                        for (int i = 0; i < 3; i++) Heart(_custRt.anchoredPosition + new Vector2((i - 1) * 46 * k, 70 * k), i * 0.08f);
                        AddCoins(ShopDesign.Coins, hand); Audio.Play("success", 0.8f); Haptic.Success();
                        Fx.Confetti(_stage, hand, 24, 0.8f);
                        Album.Add(P, animal); Bag.Bought(P, animal); App.Save();
                        Guide("shop.design_thanks", true);
                        Fx.Move(_custRt, _custRt.anchoredPosition, V(-170, _custY), 0.45f, Ease.InBack, 1.6f, () =>
                        {
                            if (fly != null) UnityEngine.Object.Destroy(fly.gameObject);
                            if (!Closed) NextCustomer();
                        });
                        Fx.Move(fly, fly.anchoredPosition, V(-170, _custY), 0.45f, Ease.InBack, 1.6f);
                    });
                });
            });
        }

        private void CustomerDone()
        {
            foreach (var key in _callouts.Keys.ToList()) Uncall(key);
            P.ShopServed = ++_index; if (!_wrong) P.ShopPerfect++;
            Album.Add(P, _animal);   // müşteri albümü: her hayvanın mutlu müşteri sayısı
            App.Save(); DrawDots();
            Analytics.Track("shop_customer", ("day", _day), ("index", _index), ("perfect", !_wrong));
            _bubble.gameObject.SetActive(false);
            Fx.Move(_custRt, _custRt.anchoredPosition, V(-170, _custY), 0.45f, Ease.InBack, 0.5f, () =>
            {
                if (Closed) return;
                if (_index >= Dukkan.CustomersPerDay) DayEnd(); else NextCustomer();
            });
        }

        private void AddCoins(int n, Vector2 at)
        {
            int from = P.Coins; P.Coins += n; App.Save();
            Audio.Play("coins", 0.6f);
            Fx.Count(_coins, from, P.Coins, 0.4f, Fmt.N); UpgradeNudge();
            Fx.Pop(_coins.transform.parent, 1.15f, 0.3f);
            var t = Ui.Label(_stage, "+" + n, (int)(30 * k), Theme.YellowDark, TextAnchor.MiddleCenter, true);
            var rt = (RectTransform)t.transform; At(rt, at + new Vector2(0, 60 * k), 200 * k, 50 * k);
            var g = t.gameObject.AddComponent<CanvasGroup>();
            Fx.Move(rt, rt.anchoredPosition, rt.anchoredPosition + new Vector2(0, 70 * k), 0.8f, Ease.OutCubic);
            Fx.Fade(g, 1, 0, 0.3f, 0.6f, () => { if (t != null) UnityEngine.Object.Destroy(t.gameObject); });
        }

        /// <summary>Kısa süreli rozet yazısı ("Yeni oyuncak!", "Hızlı!").</summary>
        private void Badge(string text, Vector2 at, Color color)
        {
            var box = Ui.Box(_stage, "Badge", color, 0, 0, Art.Pill);
            var rt = (RectTransform)box.transform; At(rt, new Vector2(Mathf.Clamp(at.x, 110 * k, App.Width - 110 * k), at.y), 200 * k, 40 * k);
            Ui.InkLine(box, 3);
            var t = Ui.Label(rt, text, (int)(18 * k), Color.white, TextAnchor.MiddleCenter, true); ((RectTransform)t.transform).Stretch();
            var g = box.gameObject.AddComponent<CanvasGroup>();
            Fx.PopIn(rt, 0.3f);
            Fx.Move(rt, rt.anchoredPosition, rt.anchoredPosition + new Vector2(0, 40 * k), 1.4f, Ease.OutCubic);
            Fx.Fade(g, 1, 0, 0.3f, 1.2f, () => { if (box != null) UnityEngine.Object.Destroy(box.gameObject); });
        }

        /// <summary>Alınabilecek bir şey varsa süs düğmesi nefes alır.</summary>
        private void UpgradeNudge()
        {
            if (_upBtn == null) return;
            bool can = Dukkan.Upgrades.Any(u => !P.ShopOwned.Contains(u.id) && P.Coins >= u.cost);
            Fx.Kill(_upBtn.transform); _upBtn.transform.localScale = Vector3.one;
            if (can) Fx.Breathe(_upBtn.transform, 0.08f, 0.9f);
        }

        /// <summary>Jetonla dükkânı süsle: müşteri şapkaları ve süsler. Yalnız oyun içi jeton; gerçek para yok.</summary>
        private void Upgrades()
        {
            var card = App.Nav.Modal(true);
            Ui.Label(card, Loc.T("shop.upgrades"), 56, Theme.Ink, TextAnchor.MiddleCenter, true);
            var cr = Ui.HStack(card, 10, 0, TextAnchor.MiddleCenter);
            Ui.Icon(cr, Art.Icon("coin"), 60); Ui.Label(cr, Fmt.N(P.Coins), 48, Theme.Ink, TextAnchor.MiddleLeft, true);
            RectTransform row = null;
            for (int i = 0; i < Dukkan.Upgrades.Length; i++)
            {
                var (id, cost) = Dukkan.Upgrades[i];
                if (i % 4 == 0) row = Ui.HStack(card, 16, 0, TextAnchor.MiddleCenter);
                bool owned = P.ShopOwned.Contains(id), can = P.Coins >= cost;
                var box = Ui.Box(row, id, owned ? Theme.Hex("DDF5EE") : can ? Theme.Hex("FFF3CC") : Theme.Neutral, 210, 250);
                var v = Ui.VStack(box.transform, 6, 12, TextAnchor.MiddleCenter); v.Stretch();
                var sp = id == "sus_saksi" ? Art.Decor("zemin_saksi") : id == "sus_flama" ? Art.Decor("tavan_flama") : Art.Get("dukkan/" + id);
                var ic = Ui.Icon(v, sp, 130); if (!owned && !can) ic.color = new Color(1, 1, 1, 0.55f);
                var pr = Ui.HStack(v, 6, 0, TextAnchor.MiddleCenter);
                if (owned) Ui.Icon(pr, Art.Icon("check"), 48);
                else { Ui.Icon(pr, Art.Icon("coin"), 40); Ui.Label(pr, cost.ToString(), 40, can ? Theme.Ink : Theme.InkSoft, TextAnchor.MiddleLeft, true); }
                var b = box.gameObject.AddComponent<Button>(); b.targetGraphic = box;
                b.onClick.AddListener(() =>
                {
                    if (owned) { Fx.Pop(box.transform, 1.08f, 0.2f); return; }
                    if (P.Coins < cost) { Fx.Shake((RectTransform)box.transform, 14, 0.3f); App.Nav.Close(card); CoinHelp.Open(App, cost - P.Coins, sp, () => { if (!Closed) App.Nav.Show(new ShopScreen()); }); return; }
                    P.Coins -= cost; P.ShopOwned.Add(id); App.Save();
                    Analytics.Track("shop_buy", ("item", id), ("cost", cost), ("day", _day));
                    Audio.Play("purchase_ok", 0.8f); Haptic.Success();
                    App.Nav.Close(card); App.Nav.Show(new ShopScreen());
                });
            }
        }

        private void Heart(Vector2 at, float delay)
        {
            var h = Ui.Image(_stage, Art.Get("dukkan/kalp"), 0, 0, "Heart");
            var rt = (RectTransform)h.transform; At(rt, at, 40 * k, 40 * k);
            var g = h.gameObject.AddComponent<CanvasGroup>(); g.alpha = 0;
            Fx.Fade(g, 0, 1, 0.1f, delay);
            Fx.Move(rt, at, at + new Vector2(0, 80 * k), 0.9f, Ease.OutCubic, delay);
            Fx.Scale(rt, 0.4f, 1f, 0.3f, Ease.OutBack, delay);
            Fx.Fade(g, 1, 0, 0.3f, delay + 0.7f, () => { if (h != null) UnityEngine.Object.Destroy(h.gameObject); });
        }

        // ---------------- rehber ----------------
        /// <summary>Vida'nın cümlesi. 1. günden sonra çubuk yalnız gerektiğinde çıkar ve birkaç saniye sonra kaybolur.</summary>
        private void Guide(string key, bool speak, bool show = true)
        {
            var text = Loc.T(key);
            _guide.text = text;
            if (speak)
            {
                // övgü bitmeden sıradaki adım cümlesi onu kesmesin: kısa bir sıra
                float wait = _praiseUntil - Time.unscaledTime;
                if (wait > 0 && Array.IndexOf(Praise, key) < 0) Fx.To(_stage, wait, Ease.Linear, _ => { }, () => { if (!Closed) Speech.Say(text); }, 0, "sayLater");
                else Speech.Say(text);
                if (Array.IndexOf(Praise, key) >= 0) _praiseUntil = Time.unscaledTime + 1.5f;
            }
            if (_day > 1 && show && _guideBox != null)
            {
                if (!_guideBox.activeSelf) { _guideBox.SetActive(true); Fx.PopIn(_guideBox.transform, 0.2f); }
                _guideHide = 4.5f;
            }
        }
        private void Once(string key) { if (Said.Add(key)) Guide(key, true); else Guide(key, false); }

        /// <summary>Sıradaki adım: hangi istasyon ve hangi cümle.</summary>
        private (string station, string key) NextStep()
        {
            int i = _done.FindIndex(d => !d);
            if (i < 0) return (null, null);
            if (MatchIndex() >= 0) return ("customer", "shop.step_give");
            var (shape, color) = Atolye.Split(Dukkan.Base(_order[i]));
            string cut = shape == "araba" ? "govde" : shape;
            bool shapeOk = _shape == cut || shape == "araba" && _shape == "araba";
            if (!shapeOk) return ("cut:" + cut, "shop.step_cut_" + cut);   // hangi kalıp: "Yuvarlak kalıba dokun"
            if (_color != color)
            {
                if (_color == "none") { string first = Dukkan.Primary.Contains(color) ? color : Parts(color).a; return ("paint:" + first, Dukkan.Primary.Contains(color) ? "shop.step_paint_" + color : "shop.step_mix"); }
                if (!Dukkan.Primary.Contains(color))
                {
                    var (a, b) = Parts(color);
                    if (_color == a) return ("paint:" + b, "shop.step_mix");
                    if (_color == b) return ("paint:" + a, "shop.step_mix");
                }
                // renk tuttu ama karışmıyor (ör. turuncu varken mor isteniyor): yeni parçayla baştan
                return Dukkan.Primary.Contains(color) ? ("paint:" + color, "shop.step_paint_" + color) : ("reset", "shop.step_reset");
            }
            if (shape == "araba" && _shape != "araba") return ("wheel", "shop.step_wheel");
            if (Dukkan.Shiny(_order[i]) && !_shiny) return ("glitter", "shop.step_glitter");
            return ("customer", "shop.step_give");
        }

        /// <summary>Sıradaki oyuncağın istenen rengi (yoksa null).</summary>
        private string WantColor()
        {
            int i = _done.FindIndex(d => !d);
            return i < 0 ? null : Atolye.Split(Dukkan.Base(_order[i])).Item2;
        }

        private static (string a, string b) Parts(string mixed) =>
            mixed == "orange" ? ("red", "yellow") : mixed == "green" ? ("blue", "yellow") : ("red", "blue");

        /// <summary>Adım cümlesini yazar; pointer istenirse hedef istasyonda halka yanar.</summary>
        private string _handMark; private float _praiseUntil;
        private static readonly string[] Praise = { "shop.right", "shop.right2", "shop.right3", "shop.right4" };
        private int HandSeen(string kind) { int n = 0; while (n < 3 && P.SeenIntros.Contains("hand:" + kind + ":" + n)) n++; return n; }
        private void Advise(bool pointer, bool speak = false)
        {
            var (st, key) = NextStep();
            if (key == null) return;
            // ışık şu durumlarda hep yanar: birlikte-yap modu, ilk karışımlar, bir adımın ilk kez gerekmesi (gövde, tekerlek, sim, yeni parça)
            bool firstTime = st != null && (st == "cut:govde" || st == "wheel" || st == "glitter" || st == "reset") && Said.Add("first:" + st);
            bool mixHelp = key == "shop.step_mix" && P.ShopMixed < 3 && Dukkan.Tier != 2;
            // her adım türü (kes/boya/karıştır/teker/ver) ilk 3 kez el + ses ile gösterilir; sonra yalnız hata, bekleme ya da yeni şeyde
            string kind = st == null ? null : st.Split(':')[0] + (key == "shop.step_mix" ? "_mix" : "");
            bool learning = kind != null && HandSeen(kind) < 3;
            if (learning) pointer = true;
            if (pointer && key == "shop.step_mix" && !_recipeOpen) { _recipeOpen = true; DrawRecipe(); }   // takılınca tarif açılır
            if (_guided || firstTime || mixHelp) { pointer = true; if (_day > 1) Guide(key, speak || firstTime || _guided && Said.Add("g:" + _index + key)); }
            bool first = _day == 1 && _index == 0;
            if (_day <= 1)
            {
                if (!(first && Said.Contains("shop.intro") && _shape == "ham" && _guide.text == Loc.T("shop.intro"))) Guide(key, learning && Said.Add("step:" + _index + ":" + key) || speak);
                if (st == "customer") { pointer = true; Fx.Pop(_bubble, 1.12f, 0.35f); }
            }
            else if (pointer && !_guided && !firstTime && !mixHelp) Guide(key, speak || learning && Said.Add("step:" + _day + ":" + _index + ":" + key));   // öğrenirken söyler; sonra yalnız takılınca
            if (_guideVida.sprite != Art.Vida("idle") && key != "shop.step_give") _guideVida.sprite = Art.Vida("idle");
            _hintAt = st;
            _hint.gameObject.SetActive(pointer && st != null && _stations.ContainsKey(st));
            bool hand = _hint.gameObject.activeSelf;   // ışık yalnız gerektiğinde yanıyor; el de onunla
            _coachHand.gameObject.SetActive(hand);
            if (hand && _stations.TryGetValue(st, out var hrt0)) Coach.Place(_coachHand, hrt0);
            if (hand && learning) { string mark = _day + ":" + _index + ":" + kind; if (_handMark != mark) { _handMark = mark; P.SeenIntros.Add("hand:" + kind + ":" + HandSeen(kind)); App.Save(); } }
            if (pointer && st != null && _stations.TryGetValue(st, out var rt))
            {
                var hr = (RectTransform)_hint.transform; hr.anchoredPosition = rt.anchoredPosition;
                float s = Mathf.Max(rt.sizeDelta.x, 90 * k) * 1.7f; hr.sizeDelta = new Vector2(s, s);
                // ışık istasyonun ARKASINDA parlar. Işık sırada istasyondan önceyse hedef sıra bir eksiktir; yoksa ışık öne geçip
                // kovanın rengini soldururdu (1.6.1 "ipucu ışığı kovanın rengini bozuyor" hatasının asıl nedeni).
                int hi = hr.GetSiblingIndex(), ri = rt.GetSiblingIndex();
                hr.SetSiblingIndex(hi < ri ? ri - 1 : ri);
                // renkli kovada ışık BEYAZ: sarı ışık mavi kovayı yeşil, kırmızıyı turuncu gösteriyordu (çocuk yanlış renge gidiyordu)
                HintTint(st.StartsWith("paint:"));
                if (_hintHop != rt) { if (_hintHop != null) { Fx.Kill(_hintHop, "hop"); _hintHop.localScale = Vector3.one; } _hintHop = rt; }
                if (st.StartsWith("paint:")) HopLoop(rt);
            }
            else if (_hintHop != null) { Fx.Kill(_hintHop, "hop"); _hintHop.localScale = Vector3.one; _hintHop = null; }
            _idle = 0;
        }

        private RectTransform _hintHop; private bool _hintWhite, _hintSet;
        private void HintTint(bool white)
        {
            if (_hintSet && _hintWhite == white) return;
            _hintSet = true; _hintWhite = white; Fx.Kill(_hint, "pulse");
            var c = white ? Color.white : Theme.Yellow;
            Fx.Pulse(_hint, Theme.A(c, 1f), Theme.A(c, white ? 0.55f : 0.5f), 0.7f);
        }
        /// <summary>İşaret edilen kova yerinde hafifçe zıplar: renk bozulmadan "buraya" der.</summary>
        private void HopLoop(RectTransform rt)
        {
            if (rt == null || _hintHop != rt || Closed) return;
            Fx.Kill(rt, "hop");
            Fx.To(rt, 0.9f, Ease.Linear, t => { if (rt != null) { float s = 1 + 0.07f * Mathf.Max(0, Mathf.Sin(t * Mathf.PI * 2)); rt.localScale = new Vector3(s, s, 1); } }, () => HopLoop(rt), 0, "hop");
        }

        public override void Tick()
        {
            if (Closed) return;
            float dt = Time.unscaledDeltaTime;
            if (_guideHide > 0 && (_guideHide -= dt) <= 0 && _day > 1 && _guideBox != null) _guideBox.SetActive(false);
            if (_hurry && _hurryLeft > 0 && !_dayOver)
            {
                _hurryLeft -= dt;
                float f = Mathf.Clamp01(_hurryLeft / _hurryTotal);
                _hurryFill.transform.localScale = new Vector3(f, 1, 1);
                _hurryFill.color = f > 0.35f ? Theme.Yellow : Theme.Red;
                if (_hurryLeft <= 0) { _hurryBar.SetActive(false); Audio.Play("fail_soft", 0.4f); }
            }
            if (_busy || _dragging) return;
            _idle += dt;
            if (_idle > (Dukkan.Tier == 2 ? 12f : 7f) && !_hint.gameObject.activeSelf) Advise(true, true);   // takılan çocuğa ipucu (büyüklere daha geç)
        }

        // ---------------- sezon ----------------
        /// <summary>10 günlük sezon şeridi: geçilen günler dolu, bugün parlak, 10. gün kupa.</summary>
        private void SeasonRow(RectTransform card, int day, bool done)
        {
            Ui.Label(card, Loc.F("season.title", ("n", Season.Of(day))), 36, Theme.InkSoft, TextAnchor.MiddleCenter, true);
            var row = Ui.HStack(card, 8, 0, TextAnchor.MiddleCenter);
            int d = Season.DayIn(day);
            for (int i = 1; i <= Season.Len; i++)
            {
                var ic = Ui.Icon(row, Art.Icon(i == Season.Len ? "trophy" : "star"), i == Season.Len ? 78 : 54);
                ic.color = i <= d ? Color.white : Theme.A(Color.white, 0.25f);
                if (i == d) Fx.PopIn(ic.transform, 0.4f, 0.5f);
            }
            if (done)
            {
                var b = Ui.HStack(card, 12, 0, TextAnchor.MiddleCenter);
                Ui.Icon(b, Art.Icon("trophy"), 120);
                Ui.Label(b, Loc.F("season.done", ("n", Season.Of(day))) + "  +" + Season.FinaleCoins, 44, Theme.Teal, TextAnchor.MiddleLeft, true);
                Fx.Confetti(App.Nav.Overlay, new Vector2(0, 200), 60, 1.4f);
            }
        }

        /// <summary>Yeni güne başlarken: bugünkü dükkân hakkı bitti mi, yeni sezon fabrikada bir kat ister mi. Kapalıysa kart gösterir.</summary>
        private bool Gate()
        {
            bool closed = Season.ClosedToday(P, DateTime.Now);
            bool locked = !closed && !Season.Open(P, _day);
            if (!closed && !locked) return false;
            _busy = true; _customer.enabled = false; _bubble.gameObject.SetActive(false); _piece.enabled = false;
            _hint.gameObject.SetActive(false); _coachHand.gameObject.SetActive(false);
            int floor = Season.NeedFloor(Season.Of(_day));
            string msg = closed ? Loc.T("season.closed") : Loc.F("season.locked", ("n", floor));
            Analytics.Track(closed ? "shop_closed_today" : "shop_season_locked", ("day", _day));
            App.RunNextFrame(() =>
            {
                if (Closed) return;
                var card = App.Nav.Modal(false);
                Ui.Icon(card, Art.Vida(closed ? "uykulu" : "mutlu"), 220);
                Ui.Label(card, msg, 46, Theme.Ink, TextAnchor.MiddleCenter, true);
                Speech.Say(msg);
                var f = Ui.Button(card, Loc.T(closed ? "season.go_factory" : "season.go_floor"), () => { App.Nav.Close(card); App.GoFactory(); }, Theme.Teal, Color.white, -1, 150, 54, Art.Icon("play"));
                f.GetComponentInChildren<Text>().color = Color.white; Fx.Breathe(f.transform, 0.04f, 1.1f);
                GameNav.Row(card, App, "dukkan", 140, () => App.Nav.Close(card));
            });
            return true;
        }

#if MF_QA
        /// <summary>Test: gün sonu kartını hemen aç.</summary>
        public void QaDayEnd() => DayEnd();
#endif
        // ---------------- gün sonu ----------------
        private void DayEnd()
        {
            _busy = true; _dayOver = true; _customer.enabled = false; _hat.enabled = false; _bubble.gameObject.SetActive(false); _piece.enabled = false; _hint.gameObject.SetActive(false); _coachHand.gameObject.SetActive(false);
            if (_guideBox != null) _guideBox.SetActive(true);
            int perfect = P.ShopPerfect, day = _day, stars = day == 1 ? Math.Max(2, Dukkan.Stars(perfect)) : Dukkan.Stars(perfect), bonus = Dukkan.CoinsDay + stars * 5 + Kasaba.ShopBonus(P) + Dukkan.DecorBonus(P) + DayEvent.DayBonus(_event);   // ilk gün cesaret: en az 2 yıldız · büyük dükkân, süsler ve parti günü: ek jeton
            string tomorrow = Dukkan.Tomorrow(day);
            // gün kapanır: ödül bir kez verilir, yarın hazır
            int fromCoins = P.Coins;
            bool seasonDone = Season.OnDayDone(P, day, DateTime.Now);
            P.Coins += bonus; P.ShopDay = day + 1; P.ShopServed = 0; P.ShopPerfect = 0; App.Save();
            if (seasonDone) Analytics.Track("shop_season", ("season", Season.Of(day)));
            Analytics.Track("shop_day", ("day", day), ("perfect", perfect), ("stars", stars));
            Audio.Duck(true); Audio.Play("melody_done"); Haptic.Success();
            Fx.Confetti(App.Nav.Overlay, new Vector2(0, 300), 40);
            Guide("shop.day_done", true); _guideVida.sprite = Art.Vida("mutlu");

            var card = App.Nav.Modal(false);
            Ui.Label(card, Loc.T("shop.day_done"), 66, Theme.Ink, TextAnchor.MiddleCenter, true);
            var srow = Ui.HStack(card, 14, 0, TextAnchor.MiddleCenter);
            for (int i = 0; i < 3; i++)
            {
                var st = Ui.Icon(srow, Art.Icon(i < stars ? "star" : "star_empty"), 190);
                if (i < stars) { Fx.PopIn(st.transform, 0.4f, 0.25f + i * 0.25f); int n = i + 1; Fx.To(st, 0.01f, Ease.Linear, _ => { }, () => Audio.Play("star_" + n, 0.8f), 0.25f + i * 0.25f, "snd"); }
            }
            // yıldız neye bağlı (1.6.2): ilk denemede mutlu edilen müşteri sayısı; 3 yıldız değilse nasıl alınacağı
            Ui.Label(card, Loc.F("shop.star_rule", ("a", Mathf.Min(perfect, Dukkan.CustomersPerDay)), ("b", Dukkan.CustomersPerDay)), 34, Theme.InkSoft, TextAnchor.MiddleCenter, true);
            // 1.6.5: yıldızın nedeni Vida'nın sesiyle de söylenir (kayıtta yalnız yazıydı; okumayan çocuk anlamıyordu)
            bool tipSay = true;
            string whyKey = stars >= 3 ? "shop.day_why3" : "shop.star_tip";
            Ui.Label(card, Loc.T(whyKey), 30, Theme.Teal, TextAnchor.MiddleCenter, true);
            var crow = Ui.HStack(card, 12, 0, TextAnchor.MiddleCenter);
            Ui.Icon(crow, Art.Icon("coin"), 70);
            var ct = Ui.Label(crow, Loc.T("shop.day_bonus") + "  +" + bonus, 46, Theme.Ink, TextAnchor.MiddleLeft, true);
            if (Kasaba.ShopBonus(P) > 0)
            {
                // kasabada büyütülen dükkânın katkısı görünür olsun
                var trow0 = Ui.HStack(card, 10, 0, TextAnchor.MiddleCenter);
                Ui.Icon(trow0, Art.Get("kasaba/dukkan_" + Kasaba.LevelOf(P, "dukkan")), 64);
                Ui.Label(trow0, Loc.F("shop.day_town", ("n", Kasaba.ShopBonus(P))), 34, Theme.Teal, TextAnchor.MiddleLeft, true);
            }
            if (Dukkan.DecorBonus(P) > 0 || DayEvent.DayBonus(_event) > 0)
            {
                var drow = Ui.HStack(card, 10, 0, TextAnchor.MiddleCenter);
                if (Dukkan.DecorBonus(P) > 0) { Ui.Icon(drow, Art.Get("dukkan/sapka_tac"), 56); Ui.Label(drow, Loc.F("shop.day_decor", ("n", Dukkan.DecorBonus(P))), 32, Theme.Teal, TextAnchor.MiddleLeft, true); }
                if (DayEvent.DayBonus(_event) > 0) { Ui.Icon(drow, Art.Icon("gift"), 56); Ui.Label(drow, "+" + DayEvent.DayBonus(_event), 32, Theme.Teal, TextAnchor.MiddleLeft, true); }
            }
            // sezon yolu: 10 günlük şerit; final gününde kupa
            SeasonRow(card, day, seasonDone);
            // atölye tasarımının hayranı: kendi oyuncağı dükkânda da ilgi görür (+5)
            // tasarım siparişi: bazı günlerin sonunda bir müşteri atölyeden özel oyuncak ister (bekleyen tek sipariş)
            bool newOrder = Tasarim.MaybeNewOrder(P, day, Dukkan.Customer(day + 1, 1), new System.Random(day * 31 + 7));
            var dOrder = Tasarim.Order(P);
            if (newOrder) { App.Save(); Analytics.Track("design_order_new", ("day", day)); }
            if (dOrder != null && newOrder)
            {
                Ui.Label(card, Loc.T("atl2.order_new"), 36, Theme.Teal, TextAnchor.MiddleCenter, true);
                var orw = Ui.HStack(card, 24, 0, TextAnchor.MiddleCenter);
                Ui.Icon(orw, Art.Get($"musteri/{dOrder.Value.cust}_mutlu"), 170);
                var cdot = Ui.Box(orw, "Color", DesignView.Tint(dOrder.Value.color), 0, 0, Art.Round); Ui.InkLine(cdot, 5); Ui.Size(cdot.gameObject, 96, 96);
                var pic = Ui.Icon(orw, Art.Get(Tasarim.ArtOf(dOrder.Value.part)), 140, Tasarim.Paintable(dOrder.Value.part) ? DesignView.Tint(dOrder.Value.color) : (Color?)null);
                Fx.Breathe(pic.transform, 0.06f, 1f);
                Ui.Button(card, Loc.T("town.go_atelier"), () => { Audio.Duck(false); App.Nav.Close(card); FactoryScreen.StartWorkshop(App); }, Theme.Yellow, Theme.Ink, -1, 130, 46, Art.Icon("badge_workshop"));
                Fx.To(card, 0.01f, Ease.Linear, _ => { }, () => { if (!Closed) Speech.Say(Loc.T("atl2.order_new")); }, 3.2f, "ordersay");
            }
            else if (P.Designs.Count > 0 && day % 2 == 0)
            {
                var fd = P.Designs[(day / 2) % P.Designs.Count];
                P.Coins += 5; App.Save();
                var fr = Ui.HStack(card, 10, 0, TextAnchor.MiddleCenter);
                var fv = DesignView.Build(fr, fd, 90, "Fan"); Ui.Size(fv.gameObject, 90, 90);
                Ui.Label(fr, Loc.F("atl2.fan", ("name", DesignView.NameOf(fd))), 36, Theme.Teal, TextAnchor.MiddleLeft, true);
            }
            if (seasonDone) { Audio.Play("rare"); Speech.Say(Loc.F("season.done", ("n", Season.Of(day)))); }
            else if (tipSay && !newOrder) Fx.To(card, 0.01f, Ease.Linear, _ => { }, () => { if (!Closed) Speech.Say(Loc.T(whyKey)); }, 2.4f, "startip");
            if (tomorrow != null && !seasonDone && !newOrder)   // sipariş günü kart kısa kalsın
            {
                Ui.Label(card, Loc.T("shop.tomorrow"), 40, Theme.InkSoft, TextAnchor.MiddleCenter);
                var trow = Ui.HStack(card, 16, 0, TextAnchor.MiddleCenter);
                var icons = tomorrow == "yellow" ? new[] { Art.Get("dukkan/kova_yellow") }
                    : tomorrow == "mix" ? new[] { Art.Part("top", "orange"), Art.Part("blok", "purple"), Art.Part("top", "green") }
                    : tomorrow == "car" ? new[] { Art.Part("araba", "red"), Art.Part("araba", "blue") }
                    : tomorrow == "glitter" ? new[] { Art.Get("dukkan/sim"), Art.Part("top", "purple") }
                    : tomorrow == "three" ? new[] { Art.Part("top", "red"), Art.Part("blok", "blue"), Art.Part("araba", "yellow") }
                    : new[] { Art.Part("top", "red"), Art.Part("araba", "yellow") };
                foreach (var sp in icons) { var ic = Ui.Icon(trow, sp, 230); Fx.Shimmer(ic); Fx.Breathe(ic.transform, 0.05f, 1.2f); }
                Ui.Label(card, Loc.T("shop.new." + tomorrow), 50, Theme.Ink, TextAnchor.MiddleCenter, true);
            }
            else if (!seasonDone && !newOrder)
            {
                var trow = Ui.HStack(card, 16, 0, TextAnchor.MiddleCenter);
                var next = Art.Get($"musteri/{Dukkan.Customer(day + 1, 0)}_mutlu");
                var ic = Ui.Icon(trow, next, 300); Fx.Breathe(ic.transform, 0.04f, 1.2f);
            }
            // Yeni gün: ilk ve en büyük düğme (çocuk reklama yanlışlıkla basmasın)
            var go = Ui.Button(card, Loc.T("shop.next_day"), () =>
            {
                Audio.Duck(false); App.Nav.Close(card);
                Ads.Interstitial("day_end", day, () =>
                {
                    if (BreakRules.Due(P)) { BreakRules.StartRest(P, App.Config, App.Now); App.Save(); App.Nav.Show(new BreakScreen()); return; }
                    App.Nav.Show(new ShopScreen());   // kapı (sınır / sezon) yeni ekranda kontrol edilir
                });
            }, Theme.Teal, Color.white, -1, 160, 58, Art.Icon("play"));
            go.GetComponentInChildren<Text>().color = Color.white;
            Fx.Breathe(go.transform, 0.04f, 1.1f);
            // 1.6.5: müşteri albümü (her hayvanın 5/15/30 mutlu müşterisi ödül); ödül hazırsa parlar
            if (day >= 2)
            {
                int ready = Album.Claimable(P).Count;
                var ab = Ui.Button(card, Loc.T("album.open") + (ready > 0 ? "  (" + ready + ")" : ""), () => AlbumModal.Open(App, () => { if (_coins != null) _coins.text = Fmt.N(P.Coins); }),
                    ready > 0 ? Theme.Yellow : Theme.Panel, Theme.Ink, -1, 100, 36, Art.Get("dukkan/kalp"));
                if (ready > 0) { Fx.Breathe(ab.transform, 0.05f, 0.9f); if (Said.Add("album.ready:" + day)) Fx.To(card, 0.01f, Ease.Linear, _ => { }, () => { if (!Closed) Speech.Say(Loc.T("album.ready")); }, 5f, "albumsay"); }
            }
            // diğer oyunlara geçiş: her yerde aynı resimli satır (alt çubukla aynı)
            GameNav.Row(card, App, "dukkan", 140, () => { Audio.Duck(false); App.Nav.Close(card); });
            // ×2 jeton: en altta ve küçük (video: çocuk Yeni gün'ün altındaki reklam düğmesine yanlışlıkla basıyordu); ilk 3 gün hiç yok
            if (bonus > 0 && day >= 3 && (Ads.RewardReady || (Ads.Enabled && Ads.Off)))
            {
                Button dbl = null;
                dbl = Ui.Button(card, Loc.F(Ads.Off ? "shop.double_free" : "shop.double", ("n", bonus)), () =>
                {
                    dbl.interactable = false;
                    void Give()
                    {
                        int f = P.Coins; P.Coins += bonus; AdRewards.CountOther(P, DateTime.Now); App.Save();
                        Fx.Count(_coins, f, P.Coins, 0.6f, Fmt.N); Fx.Count(ct, bonus, bonus * 2, 0.6f, n => Loc.T("shop.day_bonus") + "  +" + n);
                        Audio.Play("coins", 0.9f); Fx.Confetti(App.Nav.Overlay, new Vector2(0, 200), 24); UpgradeNudge();
                        Analytics.Track("shop_double", ("day", day), ("free", Ads.Off));
                        UnityEngine.Object.Destroy(dbl.gameObject);
                    }
                    if (Ads.Off) Give();
                    else Ads.Rewarded("day_double", ok => { if (ok) Give(); else if (dbl != null) dbl.interactable = true; });
                }, Theme.Panel, Theme.Ink, -1, 96, 36, Art.Icon(Ads.Off ? "coin" : "ad_reward"));
                Ui.InkLine(dbl.targetGraphic, 3);
            }
            if (Ads.Enabled && !Ads.Off && day + 1 >= Ads.FirstDayWithAds)
            {
                // ebeveyne küçük bağlantı: reklamsız oyna → ebeveyn kapısı → doğrudan Tam Fabrika teklifi (1.6.1'de ebeveyn köşesinin tepesine düşüyordu)
                var na = Ui.Button(card, Loc.T("shop.noads_link"), () => { Analytics.Track("noads_link", ("from", "day_end")); ParentGateModal.Open(App, () => Offer.Open(App)); },
                    new Color(0, 0, 0, 0), Theme.InkSoft, -1, 60, 30, Art.Icon("key"));
            }
            Fx.Count(_coins, fromCoins, P.Coins, 0.8f, Fmt.N, 0.9f);
        }

        public override void OnClose() { Audio.Duck(false); }
        public override bool OnBack() { if (!_busy || _dayOver) App.Nav.Show(new HomeScreen()); return true; }
    }

    /// <summary>
    /// Oyun odası: dükkânda yapılan oyuncaklar burada yaşar ve küçük bir oyun var. Oyuncağı fırlat:
    /// sepete girerse +3, hızla duvara çarparsa +1. Her 10 puan 1 jeton (günde en çok 10). 10 puandan sonra sepet kayar.
    /// En iyi puan saklanır; ana ekranda kupa olarak görünür.
    /// </summary>
    public sealed class PlayroomScreen : UiScreen
    {
        private RectTransform _screenRoot;
        private float k, x0, Hd;
        private RectTransform _room, _basket, _fxLayer, _pile, _vida;
        private Image _vidaImg; private float _floorYc, _vidaBusy; private int _cups;
        private Text _score, _best, _goalText;
        private Image _goalFill;
        private int _points, _coinsGiven, _inBasket, _goal = 5, _round = 1;
        private float _t, _basketX = 0.5f;
        private readonly Dictionary<ToyBody, float> _prevY = new Dictionary<ToyBody, float>();
        private const float BasketY = 330f, BasketW = 150f, TopLimit = 140f, FloorH = 96f;
        private RectTransform _halo; private float _bScale = 1f, _lastHit = -9f; private int _combo, _toyTotal;   // üst bar sadeleşti: oyuncaklara daha çok yer
        public const int CoinsPerDay = 10;

        public override void Build(RectTransform root)
        {
            k = App.K; x0 = App.PadX; Hd = App.Height / k;
            App.Nav.ToastY = 1f - 166f / Hd;   // tavan çizgisinin hemen altı: yerdeki oyuncakları, Vida'yı ve sepeti örtmez
            var p = App.Profile;
            Audio.Track("music_oyun_loop");   // oyun odasının kendi müziği (fabrika/planlamadan ayrı)
            if (Carry.HasValue) { (_round, _goal, _inBasket, _points) = Carry.Value; Carry = null; }
            Ui.Panel(root, "Sky", Theme.SkyLight);
            // oda teması (orman / deniz / uzay): arka resim + temaya uygun zemin
            var th = p.PlayTheme ?? "oda";
            if (th != "oda")
            {
                var tbg = Ui.Image(root, Art.Get("oda/tema_" + th), 0, 0, "Theme"); tbg.preserveAspect = false; ((RectTransform)tbg.transform).Stretch();
            }
            var (floorCol, lineCol) = th == "orman" ? ("82BE50", "5A963C") : th == "deniz" ? ("F0D7A0", "D2B478") : th == "uzay" ? ("AAA5BE", "8278A0") : ("E9C99A", null);
            // zemin inceldi (alt bant boş kalıyordu); üstünde halı şeridi: oyuncaklar halının üstünde durur
            var floor = Ui.Box(root, "Floor", Theme.Hex(floorCol)); ((RectTransform)floor.transform).Place(0, (Hd - FloorH) * k, App.Width, FloorH * k);
            var line = Ui.Box(root, "Line", lineCol == null ? Theme.Wood : Theme.Hex(lineCol)); ((RectTransform)line.transform).Place(0, (Hd - FloorH - 4) * k, App.Width, 8 * k);
            var rug = Ui.Box(root, "Rug", Theme.A(Color.white, 0.22f), 0, 0, Art.Pill); ((RectTransform)rug.transform).Place(18 * k, (Hd - FloorH + 18) * k, App.Width - 36 * k, 26 * k);

            // oyun alanının tavanı: tabela altında ince çizgi
            var ceil = Ui.Box(root, "Ceiling", Theme.A(Theme.Wood, 0.35f)); ((RectTransform)ceil.transform).Place(0, (TopLimit - 4) * k, App.Width, 4 * k);

            _room = Ui.Rect(root, "Room");
            _room.anchorMin = _room.anchorMax = new Vector2(0, 1); _room.pivot = new Vector2(0, 1);
            _room.sizeDelta = new Vector2(App.Width, App.Height); _room.anchoredPosition = Vector2.zero;

            ToyBody.All.Clear();
            var toys = p.ShopToys.OrderBy(x => x).ToList();
            if (toys.Count == 0 && p.Designs.Count == 0)
            {
                // her temada okunur: yarı saydam beyaz kart üstünde koyu yazı (orman/uzay arka planında kayboluyordu)
                var tb0 = Ui.Box(root, "EmptyCard", Theme.A(Color.white, 0.88f), 0, 0, Art.Pill); Ui.InkLine(tb0, 3);
                ((RectTransform)tb0.transform).Place(x0 + 24 * k, 410 * k, 342 * k, 170 * k);
                var t = Ui.Label(tb0.transform, Loc.T("shop.playroom_empty"), (int)(20 * k), Theme.Ink, TextAnchor.MiddleCenter, true);
                var trt = (RectTransform)t.transform; trt.Stretch(); trt.offsetMin = new Vector2(16 * k, 10 * k); trt.offsetMax = new Vector2(-16 * k, -10 * k);
            }
            _screenRoot = root;
            float floorY = (Hd - FloorH) * k; _floorYc = floorY; _cups = p.PlayCups;
            // Vida odanın sağ köşesinde: oyuncağı ona atınca yakalar ve sepete fırlatır
            _vidaImg = Ui.Image(_room, Art.Vida("idle"), 150 * k, 150 * k, "Vida"); _vidaImg.raycastTarget = false;
            _vida = (RectTransform)_vidaImg.transform; _vida.anchorMin = _vida.anchorMax = new Vector2(0, 1); _vida.pivot = new Vector2(0.5f, 0.5f);
            _vida.anchoredPosition = new Vector2(App.Width - 82 * k, -(floorY - 70 * k));
            // oda sade kalsın: en fazla 7 oyuncak (yere 3 sığar, gerisi küçük bir yığın). Süper ≤2, kendi tasarımı ≤2 (vitrindekiler önce), kalanı dükkân oyuncakları; her girişte karışık
            const int RoomMax = 7;
            int superN = Mathf.Min(2, Catalog.SuperToys.Count(t => p.PlaySuper.Contains(t.Item1)));
            var roomDesigns = Kasaba.Walkers(p, 2);
            int shopN = Mathf.Min(toys.Count, RoomMax - superN - roomDesigns.Count);
            var rndRoom = new System.Random(Environment.TickCount);
            toys = toys.OrderBy(_ => rndRoom.Next()).Take(Mathf.Max(0, shopN)).ToList();
            float tsize = 96 * k;
            _toyTotal = toys.Count + superN + roomDesigns.Count;
            for (int i = 0; i < toys.Count; i++)
            {
                var (shape, color) = Atolye.Split(Dukkan.Base(toys[i]));
                AddToy(Art.Part(shape, color), toys[i], shape, tsize, i, false, Dukkan.Shiny(toys[i]));
            }
            int si = 0;
            foreach (var (sid, _) in Catalog.SuperToys) if (p.PlaySuper.Contains(sid) && si < superN) AddToy(Art.Get("dukkan/super_" + sid), "super_" + sid, sid == "gokkusagi" ? "top" : "blok", 124 * k, 40 + si++, true, true);
            // atölyede tasarlanan oyuncaklar: çocuğun kendi yaptığı oyuncaklarla oynar (vitrindekiler önce, en fazla 3)
            int di = 0;
            foreach (var d in roomDesigns)
            {
                // tasarım (gövde + teker/kanat gibi taşan parçalar) çarpışma dairesine sığacak boyda çizilir: tekerler yere gömülmez, havada asılı görünmez
                float ext = 0.4f;
                foreach (var x in d.Parts) ext = Mathf.Max(ext, Mathf.Sqrt(x.X * x.X + x.Y * x.Y) * 0.5f + 0.21f * x.S);
                float ds = Mathf.Min(tsize * 1.05f, 0.48f * tsize / ext);   // biraz taşabilir: daire ile görsel arasında boşluk kalmasın
                float rm = 0.4f * tsize / ds;
                var dtb = AddToy(DesignView.BodyArt(d.Body), "design_" + di, d.Body == "top" ? "top" : "blok", ds, 60 + di, false, false, rm);
                var timg = dtb.GetComponent<Image>(); if (timg != null) timg.color = DesignView.Tint(d.Color);
                DesignView.Decorate(dtb.transform, d, ds);
                di++;
            }

            // sepet oyuncakların ÖNÜNDE: içine düşen oyuncak sepetin içinde kaybolur
            // sepetteki oyuncak yığını: sepetin ARKASINDA, ağızdan başları görünür (sepet doldukça yükselir)
            _pile = Ui.Rect(_room, "Pile"); _pile.anchorMin = _pile.anchorMax = new Vector2(0, 1); _pile.sizeDelta = Vector2.zero;
            // sepetin arkasında yumuşak beyaz ışık: tema resmindeki gezegen/ağaçla karışmasın, hedef hep belli
            var halo = Ui.Image(_room, Art.Icon("glow"), 10, 10, "Halo"); halo.color = Theme.A(Color.white, 0.4f); halo.raycastTarget = false; halo.preserveAspect = false;
            _halo = (RectTransform)halo.transform; _halo.anchorMin = _halo.anchorMax = new Vector2(0, 1); _halo.pivot = new Vector2(0.5f, 0.5f);
            _halo.SetSiblingIndex(_pile.GetSiblingIndex());
            var bimg = Ui.Image(_room, Art.Get("dukkan/sepet"), BasketW * k, BasketW * 0.75f * k, "Basket");
            _basket = (RectTransform)bimg.transform; _basket.anchorMin = _basket.anchorMax = new Vector2(0, 1); _basket.pivot = new Vector2(0.5f, 0.5f);
            _bScale = BasketScale(p); PlaceBasket();
            _fxLayer = Ui.Rect(_basket, "Fx"); _fxLayer.anchorMin = _fxLayer.anchorMax = new Vector2(0.5f, 0.5f); _fxLayer.sizeDelta = Vector2.zero;
            if (_inBasket > 0) PileBadge();   // tema değişimi: sepetteki sayı korunur
            if (_round >= 4) _mode = 1 + (_round - 4) % 3;

            var head = Ui.HStack(root, 8 * k, 0, TextAnchor.MiddleLeft);
            head.Place(x0 + 12 * k, 12 * k, 390 * k - 24 * k, 50 * k);
            // sade üst bar (çocuk testi: kalabalıktı): ev · puan · süper oyuncaklar · tema. Başlık ve koleksiyon sayısı kalktı.
            Ui.IconButton(head, Art.Icon("home"), Loc.T("shop.home"), Leave, 48 * k);
            var gap = Ui.Rect(head, "Gap"); Ui.Size(gap.gameObject, -1, -1, 1);
            _score = Ui.Pill(head, Art.Icon("star"), p.PlayTotal.ToString(), 104 * k, 44 * k);   // tek sayaç: hiç azalmayan toplam yıldız (her girişte sıfırlanmaz)
            {
                // sıradaki yıldız ödülü (parlak boya): sayacın altında ince çubuk, ucunda boyanın rengi (yıldız "ne işe yarıyor" hep görünür)
                var pill = (RectTransform)_score.transform.parent.parent;
                var nb = Ui.Box(pill, "Next", Theme.A(Theme.Ink, 0.2f), 0, 0, Art.Pill); nb.raycastTarget = false; _nextBar = (RectTransform)nb.transform;
                _nextBar.anchorMin = new Vector2(0, 0); _nextBar.anchorMax = new Vector2(1, 0); _nextBar.pivot = new Vector2(0.5f, 1);
                _nextBar.sizeDelta = new Vector2(-24 * k, 7 * k); _nextBar.anchoredPosition = new Vector2(-8 * k, -3 * k);
                _nextFill = Ui.Box(_nextBar, "Fill", Theme.Yellow, 0, 0, Art.Pill); _nextFill.raycastTarget = false;
                var nfr = (RectTransform)_nextFill.transform; nfr.anchorMin = Vector2.zero; nfr.anchorMax = new Vector2(0, 1); nfr.offsetMin = nfr.offsetMax = Vector2.zero;
                _nextDot = Ui.Box(pill, "NextPaint", Color.white, 0, 0, Art.Round); Ui.InkLine(_nextDot, 2); _nextDot.raycastTarget = false;
                var ndr = (RectTransform)_nextDot.transform; ndr.anchorMin = ndr.anchorMax = new Vector2(1, 0); ndr.pivot = new Vector2(0.5f, 0.5f);
                ndr.sizeDelta = new Vector2(15 * k, 15 * k); ndr.anchoredPosition = new Vector2(-10 * k, -6.5f * k);
                DrawNext();
            }
            _best = Ui.Pill(head, Art.Icon("trophy"), p.PlayBest.ToString(), 92 * k, 44 * k);
            _best.transform.parent.parent.gameObject.SetActive(false);   // 1.6.1: rekor sayacı kalktı (yıldızla hep aynı sayıyı gösteriyordu, kafa karıştırıyordu)
            if (p.Little) _best.transform.parent.parent.gameObject.SetActive(false);   // 5–6 yaş: tek sayı (puan)
            var sbtn = Ui.IconButton(head, Art.Get("dukkan/super_roket"), Loc.T("super.title"), SuperShop, 48 * k);
            if (p.PlaySuper.Count == 0 && p.Coins >= Catalog.SuperToys[0].cost) Fx.Breathe(sbtn.transform, 0.08f, 0.8f);
            var tb = Ui.IconButton(head, Art.Icon("palette"), Loc.T("play.themes"), ThemePicker, 48 * k);
            if (!p.SeenIntros.Contains("play_themes") && p.Coins >= 40) Fx.Breathe(tb.transform, 0.08f, 0.8f);

            // sepet hedefi (puan üst barda)
            var gbox = Ui.Box(root, "Goal", Theme.Panel, 0, 0, Art.Pill); Ui.InkLine(gbox, 3);
            ((RectTransform)gbox.transform).Place(x0 + 40 * k, 72 * k, 310 * k, 52 * k);
            var gfill = Ui.Box(gbox.transform, "Fill", Theme.A(Theme.Yellow, 0.9f), 0, 0, Art.Pill);
            var gfr = (RectTransform)gfill.transform; gfr.anchorMin = Vector2.zero; gfr.anchorMax = new Vector2(0, 1); gfr.pivot = new Vector2(0, 0.5f); gfr.offsetMin = Vector2.zero; gfr.offsetMax = Vector2.zero;
            _goalFill = gfill;
            var grow = Ui.HStack(gbox.transform, 8 * k, 0, TextAnchor.MiddleCenter); ((RectTransform)grow).Stretch();
            Ui.Icon(grow, Art.Get("dukkan/sepet"), 40 * k);
            _goalText = Ui.Label(grow, "", (int)(19 * k), Theme.Ink, TextAnchor.MiddleLeft, true);
            DrawGoal();
            if (ToyBody.All.Count > 0 && !p.SeenIntros.Contains("play_demo"))
                Fx.To(_room, 1.6f, Ease.Linear, _ => { }, () => { if (!Closed) { p.SeenIntros.Add("play_demo"); App.Save(); Demo(3); } }, 0, "demo0");   // ekran oturunca başla   // ilk kez: el, oyuncağı sepete fırlatmayı gösterir
            else if (toys.Count > 0 && ShopSaid.Add("playroom")) Speech.Say(Loc.T("play.goal"));
            var today = System.DateTime.Now.ToString("yyyy-MM-dd");
            if (p.PlayCoinsDate != today) { p.PlayCoinsDate = today; p.PlayCoins = 0; }
            // alt bantta oyunlar arası geçiş (üstteki ev düğmesine uzanmak zor)
            GameNav.Build(root, App, "oyun", (Hd - FloorH + 30) * k, 58 * k);
        }

        /// <summary>İlk giriş gösterisi: el en yakın oyuncağı tutar, kavisle sepete doğru götürür (oyuncak yerinde kalır; sadece el).</summary>
        private void Demo(int times)
        {
            var b = ToyBody.All.FirstOrDefault(x => x != null);
            if (b == null || times <= 0 || Closed) return;
            if (times == 3) { Speech.Say(Loc.T("play.demo")); App.Nav.Toast(Loc.T("play.demo"), 4f); }
            // el en üst katmanda (Nav.Overlay) dünya koordinatıyla hareket eder: oda katmanında görünmüyordu
            var hand = Coach.HandAt(_screenRoot, 96 * k); var hrt = (RectTransform)hand.transform;   // ekran kökü (ana ekrandaki el gibi)
            hrt.pivot = new Vector2(0.4f, 0.95f);   // parmak ucu noktada
            Vector3 a = b.transform.position, c = _basket.position + new Vector3(0, ((RectTransform)_basket).rect.height * 0.3f * _basket.lossyScale.y, 0);
            Vector3 top = new Vector3((a.x + c.x) / 2, Mathf.Max(a.y, c.y) + 180 * k * _basket.lossyScale.y, a.z);
            hrt.position = a; hrt.SetAsLastSibling();
            Fx.To(hrt, 1.8f, Ease.InOutQuad, t =>
            {
                if (hrt == null) return;
                float u = 1 - t;   // ikinci dereceden Bezier: oyuncaktan tepeye, tepeden sepete
                hrt.position = a * (u * u) + top * (2 * u * t) + c * (t * t);
            }, () =>
            {
                if (hrt != null) UnityEngine.Object.Destroy(hrt.gameObject);
                if (!Closed) Fx.To(_room, 0.4f, Ease.Linear, _ => { }, () => Demo(times - 1), 0, "demo");
            }, 0.3f, "demo");
        }

        private ToyBody AddToy(Sprite sp, string name, string shape, float size, int i, bool super, bool shiny, float radiusMul = -1f)
        {
            var img = Ui.Image(_room, sp, 0, 0, name); img.raycastTarget = true; img.preserveAspect = true;
            if (shiny) Fx.Shimmer(img, 1.8f, 0.7f);
            var rt = (RectTransform)img.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            int slot = ToyBody.All.Count, n = Mathf.Max(1, _toyTotal);   // eşit aralıkla diz: üst üste binmesin
            rt.anchoredPosition = new Vector2(App.Width * (0.08f + 0.62f * (n == 1 ? 0.5f : (float)slot / (n - 1))), -(_floorYc - size));   // Vida sağ köşede: oyuncaklar onun üstüne doğmaz
            var b = img.gameObject.AddComponent<ToyBody>();
            // çarpışma dairesi resmin gerçek boyuna yakın: blok/araba resmi karenin ~%56'sını kaplar (eskiden 0,4 → üst üste duranlar arasında boşluk, "havada asılı" görünüyordu)
            if (radiusMul <= 0) radiusMul = super || shape == "top" ? 0.4f : 0.29f;
            b.Init(_room, shape, size * radiusMul, App.Width, _floorYc, i);
            b.Super = super;
            b.Ceiling = -TopLimit * k;
            b.WallHit = side => Wall(b, side);
            b.Released = OnReleased;
            if (_vida != null) { b.BlockX = _vida.anchoredPosition.x - 62 * k; b.BlockTop = _vida.anchoredPosition.y + 70 * k; }
            ToyBody.All.Add(b);
            if (_pile != null) rt.SetSiblingIndex(_pile.GetSiblingIndex());
            return b;
        }

        /// <summary>Oyuncak Vida'nın üstüne bırakıldı: Vida yakalar, sevinir ve sepete fırlatır (çocukla birlikte oynar).</summary>
        private void OnReleased(ToyBody b)
        {
            if (_vida == null || Time.unscaledTime < _vidaBusy) return;
            if ((b.Pos - _vida.anchoredPosition).magnitude > 120 * k) return;
            _vidaBusy = Time.unscaledTime + 1.6f;
            b.Frozen = true;
            var rt = (RectTransform)b.transform;
            var hold = _vida.anchoredPosition + new Vector2(-10 * k, 95 * k);
            Fx.Move(rt, rt.anchoredPosition, hold, 0.18f, Ease.OutQuad);
            _vidaImg.sprite = Art.Vida("mutlu"); Fx.Pop(_vida, 1.18f, 0.3f);
            Audio.Play(b.Super ? "rare" : "piece_pick", 0.7f); Haptic.Tick();
            Float(_vida, b.Super ? "♥♥" : "♥", new Vector2(0, 110 * k), 40, Theme.Red);
            if (b.Super && ShopSaid.Add("vida_super")) Speech.Say(Loc.T("play.vida_super"));
            Analytics.Track("play_vida", ("super", b.Super ? 1 : 0));
            Fx.To(rt, 0.65f, Ease.Linear, _ => { }, () =>
            {
                if (rt == null || Closed) return;
                const float g = 2600f;   // ToyBody yerçekimi
                // Vida sepete atmaz (puan yalnız çocuğun atışıyla): oyuncağı çocuğa geri yuvarlar, oda ortasına
                var mouth = new Vector2(App.Width * 0.4f, -(_floorYc - 40 * k));
                var from = rt.anchoredPosition;
                float apex = Mathf.Max(mouth.y + 70 * k, from.y + 40 * k);
                apex = Mathf.Min(apex, -TopLimit * k - 40 * k);
                float vy = Mathf.Sqrt(2 * g * Mathf.Max(1f, apex - from.y));
                float t = vy / g + Mathf.Sqrt(2 * Mathf.Max(1f, apex - mouth.y) / g);
                b.Launch(new Vector2((mouth.x - from.x) / t, vy), false);
                _prevY[b] = b.Pos.y;
                Audio.Play("piece_place", 0.6f);
            }, 0, "vida");
            Fx.To(_vida, 1.4f, Ease.Linear, _ => { }, () => { if (_vidaImg != null) _vidaImg.sprite = Art.Vida("idle"); }, 0, "vidaface");
        }

        private float _goldAt;
        /// <summary>Altın top tavandan düşer, parlar; yakalayıp sepete atana sürpriz.</summary>
        private void SpawnGold()
        {
            _goldAt = _t + UnityEngine.Random.Range(60f, 110f);
            var gb = AddToy(Art.Part("top", "yellow"), "gold", "top", 118 * k, 77, false, true);
            gb.Golden = true;
            var img = gb.GetComponent<Image>(); img.color = Theme.Hex("FFD54A");
            var rt = (RectTransform)gb.transform;
            rt.anchoredPosition = new Vector2(App.Width * UnityEngine.Random.Range(0.2f, 0.6f), -(TopLimit + 60) * k);
            _prevY[gb] = gb.Pos.y;
            Fx.PopIn(gb.transform, 0.3f);
            Fx.Sparkles(_room, rt.anchoredPosition, 16, Theme.Yellow, 140 * k);
            Audio.Play("new_item", 0.8f);
            App.Nav.Toast(Loc.T("play.gold_hint"), 2f);
            Analytics.Track("play_gold_spawn");
        }

        /// <summary>Süper oyuncaklar: yalnız kazanılan jetonla; sepette 2 kat puan, Vida onlarla çok sevinir.</summary>
        private void SuperShop()
        {
            var p = App.Profile;
            Analytics.Track("super_view", ("coins", p.Coins));
            var card = App.Nav.Modal(true);
            Ui.Label(card, Loc.T("super.title"), 52, Theme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Label(card, Loc.T("super.desc"), 34, Theme.InkSoft, TextAnchor.MiddleCenter);
            Ui.Pill(card, Art.Icon("coin"), Fmt.N(p.Coins), 260, 100);
            var row = Ui.HStack(card, 16, 0);
            foreach (var (id, cost) in Catalog.SuperToys)
            {
                var sid = id; int scost = cost; bool own = p.PlaySuper.Contains(id);
                var box = Ui.Box(row, id, own ? Theme.Hex("E3F6F1") : Theme.Neutral, -1, 380); Ui.Size(box.gameObject, -1, -1, 1);
                var v = Ui.VStack(box.transform, 8, 12, TextAnchor.MiddleCenter); v.Stretch();
                var pic = Ui.Image(v, Art.Get("dukkan/super_" + id), 170, 170, "Pic"); pic.preserveAspect = true;
                if (!own && p.Coins < cost) pic.color = Theme.A(Color.white, 0.55f); else Fx.Breathe(pic.transform, 0.05f, 1.2f);
                Ui.Label(v, Loc.T("super." + id), 30, Theme.Ink, TextAnchor.MiddleCenter, true);
                if (own) Ui.Label(v, "✓", 30, Theme.Teal, TextAnchor.MiddleCenter, true);
                else { var pr = Ui.HStack(v, 4, 0, TextAnchor.MiddleCenter); Ui.Icon(pr, Art.Icon("coin"), 30); Ui.Label(pr, cost.ToString(), 30, Theme.InkSoft, TextAnchor.MiddleCenter, true); }   // fiyat: jeton ikonu + sayı ("+" kazanmak gibi okunuyordu)
                var b = box.gameObject.AddComponent<Button>(); b.targetGraphic = box;
                b.onClick.AddListener(() =>
                {
                    if (p.PlaySuper.Contains(sid)) { Audio.Click(); return; }
                    if (!p.BuySuper(sid)) { App.Nav.Close(card); CoinHelp.Open(App, scost - p.Coins, Art.Get("dukkan/super_" + sid)); return; }
                    App.Save(); Audio.Play("rare"); Haptic.Success(); App.Nav.Close(card);
                    Analytics.Track("super_buy", ("id", sid), ("cost", scost));
                    var nb = AddToy(Art.Get("dukkan/super_" + sid), "super_" + sid, sid == "gokkusagi" ? "top" : "blok", 124 * k, 40 + p.PlaySuper.Count, true, true);
                    Fx.PopIn(nb.transform, 0.4f);
                    Fx.Confetti(App.Nav.Overlay, new Vector2(0, 200), 30);
                    App.Nav.Toast(Loc.T("play.vida_hint"), 2.5f);
                });
            }
            Ui.Button(card, Loc.T("common.done"), () => App.Nav.Close(card), Theme.Panel, Theme.Ink);
        }

        /// <summary>Çocuğun bir sonraki jeton hedefi: alınmamış en ucuz süper oyuncak (yoksa tema).</summary>
        private static (string key, int cost) NextBuy(Profile p)
        {
            foreach (var (id, cost) in Catalog.SuperToys.OrderBy(x => x.cost)) if (!p.PlaySuper.Contains(id)) return ("super." + id, cost);
            foreach (var (id, cost) in Catalog.PlayThemes.OrderBy(x => x.cost)) if (!p.HasFull && !p.PlayThemes.Contains(id)) return ("play.theme." + id, cost);
            return (null, 0);
        }

        /// <summary>Oda teması seçici: jetonla alınır, alınan temalar arasında geçiş ücretsiz.</summary>
        private void ThemePicker()
        {
            var p = App.Profile;
            p.SeenIntros.Add("play_themes");
            var card = App.Nav.Modal(true);
            Ui.Label(card, Loc.T("play.themes"), 52, Theme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Pill(card, Art.Icon("coin"), Fmt.N(p.Coins), 260, 100);
            var row = Ui.HStack(card, 16, 0);
            foreach (var (id, cost) in Catalog.PlayThemes)
            {
                var tid = id; int tcost = cost;
                bool own = p.HasFull || p.PlayThemes.Contains(id), cur = p.PlayTheme == id;
                var box = Ui.Box(row, id, cur ? Theme.Hex("FFF3CC") : Theme.Neutral, -1, 420); Ui.Size(box.gameObject, -1, -1, 1);
                var v = Ui.VStack(box.transform, 8, 12, TextAnchor.MiddleCenter); v.Stretch();
                var pic = Ui.Image(v, id == "oda" ? Art.Get("dukkan/oyun_odasi") : Art.Get("oda/tema_" + id), 150, 230, "Pic"); pic.preserveAspect = true;
                Ui.Label(v, Loc.T("play.theme." + id), 32, Theme.Ink, TextAnchor.MiddleCenter, true);
                if (cur || own) Ui.Label(v, cur ? "✓" : Loc.T("play.theme_own"), 30, cur ? Theme.Teal : Theme.InkSoft, TextAnchor.MiddleCenter, true);
                else { var pr = Ui.HStack(v, 4, 0, TextAnchor.MiddleCenter); Ui.Icon(pr, Art.Icon("coin"), 30); Ui.Label(pr, cost.ToString(), 30, Theme.InkSoft, TextAnchor.MiddleCenter, true); }
                var b = box.gameObject.AddComponent<Button>(); b.targetGraphic = box;
                b.onClick.AddListener(() =>
                {
                    if (p.BuyTheme(tid))
                    {
                        App.Save(); Audio.Play(own ? "ui_open" : "rare"); App.Nav.Close(card);
                        if (!own) Analytics.Track("play_theme_buy", ("theme", tid), ("cost", tcost));
                        Carry = (_round, _goal, _inBasket, _points);   // tema yalnız görünüm: tur kaldığı yerden sürer
                        App.Nav.Show(new PlayroomScreen());
                    }
                    else { App.Nav.Close(card); CoinHelp.Open(App, tcost - p.Coins, null); }
                });
            }
            Ui.Button(card, Loc.T("common.done"), () => App.Nav.Close(card), Theme.Panel, Theme.Ink);
        }

        private RectTransform _nextBar; private Image _nextFill, _nextDot;
        /// <summary>Sıradaki parlak boyaya ilerleme (hepsi açıldıysa çubuk gizlenir).</summary>
        private void DrawNext()
        {
            if (_nextBar == null) return;
            var (color, need, from) = Bag.NextPaint(App.Profile);
            bool on = color != null;
            _nextBar.gameObject.SetActive(on); _nextDot.gameObject.SetActive(on);
            if (!on) return;
            float f = Mathf.Clamp01((App.Profile.PlayTotal - from) / (float)Mathf.Max(1, need - from));
            ((RectTransform)_nextFill.transform).anchorMax = new Vector2(Mathf.Max(0.04f, f), 1);
            _nextDot.color = DesignView.Tint(color);
        }

        private void DrawGoal()
        {
            _goalText.text = Loc.F("play.goal_n", ("a", _inBasket), ("b", _goal));
            float f = Mathf.Clamp01((float)_inBasket / _goal);
            ((RectTransform)_goalFill.transform).anchorMax = new Vector2(f, 1);
        }

        private float BasketScale(Profile p) => Mathf.Max(p.Little ? 0.85f : 0.72f, 1f - 0.06f * (_round - 1) - 0.03f * Mathf.Min(_cups, 5));
        private void PlaceBasket()
        {
            // tur ilerledikçe sepet küçülür; 3. turdan sonra yukarı-aşağı da süzülür
            float w = BasketW * _bScale * k;
            _basket.sizeDelta = new Vector2(w, w * 0.75f);
            int d = _round - 1 + _cups;
            float dy = d >= 2 ? 46f * Mathf.Sin(_t * (0.7f + 0.1f * Mathf.Min(d - 2, 4))) : 0f;
            _basket.anchoredPosition = new Vector2(x0 + (50 + _basketX * 290) * k, -(BasketY + dy) * k);
            if (_pile != null) _pile.anchoredPosition = _basket.anchoredPosition;
            if (_halo != null) { _halo.sizeDelta = new Vector2(w * 1.9f, w * 1.6f); _halo.anchoredPosition = _basket.anchoredPosition; }
        }

        public override void OnClose() { base.OnClose(); if (_points > App.Profile.PlayBest) { App.Profile.PlayBest = _points; App.Save(); } }   // alt çubukla çıkışta da rekor kaydolur

        private void Leave()
        {
            if (_points > App.Profile.PlayBest) App.Profile.PlayBest = _points;
            App.Save(); App.Nav.Show(new HomeScreen());
        }

        /// <summary>Puan ekle; her 10 puanda 1 jeton (günlük sınır).</summary>
        private void Add(int n)
        {
            var p = App.Profile;
            _points += n;
            var np = Bag.AddPlay(p, n); if (np != null) { _newPaint = np; Analytics.Track("paint_unlock", ("color", np)); }   // toplam yıldız birikince özel boya açılır
            _score.text = p.PlayTotal.ToString(); Fx.Pop(_score.transform.parent, 1.15f, 0.2f); DrawNext();
            if (_points > p.PlayBest) p.PlayBest = _points;
            int due = _points / 10;
            while (_coinsGiven < due && p.PlayCoins < CoinsPerDay)
            {
                _coinsGiven++; p.PlayCoins++; p.Coins++; Audio.Play("coins", 0.6f);
                // alt bildirim yerine: puanın yanında küçük "+1" jeton yukarı uçar (oyuncakların üstünü kapatmaz)
                var cp = (RectTransform)_score.transform.parent;
                var ic = Ui.Icon(cp, Art.Icon("coin"), 34 * k); var irt = (RectTransform)ic.transform;
                irt.anchorMin = irt.anchorMax = new Vector2(1, 0.5f); irt.anchoredPosition = new Vector2(10 * k, 0);
                Fx.Move(irt, irt.anchoredPosition, irt.anchoredPosition + new Vector2(0, 60 * k), 0.8f, Ease.OutCubic);
                Fx.Scale(irt, 1f, 0f, 0.3f, Ease.InQuad, 0.6f, () => { if (irt != null) UnityEngine.Object.Destroy(irt.gameObject); });
            }
            if (_coinsGiven < due) _coinsGiven = due;
        }

        /// <summary>Kısa süreli büyük yazı (oda üstünde).</summary>
        private void Float(RectTransform parent, string text, Vector2 at, int size, Color color)
        {
            var t = Ui.Label(parent, text, (int)(size * k), color, TextAnchor.MiddleCenter, true);
            var rt = (RectTransform)t.transform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.sizeDelta = new Vector2(240 * k, 64 * k);
            if (parent == _fxLayer && _basket != null)
            {
                // sepet kenara gidince yazı ekrandan taşmasın; yukarıdaki hedef çubuğunun üstüne de çıkmasın (1.6.1: "Kombo ×2!" kesiliyordu)
                float bx = _basket.anchoredPosition.x, half = 124 * k;
                at.x += Mathf.Clamp(bx, x0 + half, x0 + 390 * k - half) - bx;
                float maxY = -_basket.anchoredPosition.y - (TopLimit + 36) * k - 80 * k;
                at.y = Mathf.Min(at.y, maxY);
            }
            t.gameObject.AddComponent<Outline>().effectDistance = new Vector2(3 * k, -3 * k);
            Fx.PopIn(rt, 0.25f);
            Fx.Move(rt, at, at + new Vector2(0, 80 * k), 0.9f, Ease.OutCubic, 0, () => { if (t != null) UnityEngine.Object.Destroy(t.gameObject); });
        }

        private void Wall(ToyBody b, int side)
        {
            // yalnız çocuğun fırlattığı oyuncak ve fırlatış başına bir kez (zıplayıp duran oyuncaklar puan yağdırmaz)
            if (b.WallUsed || Time.unscaledTime - b.ThrownAt > 2.5f) return;
            b.WallUsed = true;
            Add(1);
            Audio.Play("tick_belt", 0.5f);
            var y = b.Pos.y;
            var holder = Ui.Rect(_room, "WallFx"); holder.anchorMin = holder.anchorMax = new Vector2(0, 1); holder.sizeDelta = Vector2.zero;
            holder.anchoredPosition = new Vector2(side < 0 ? 60 * k : App.Width - 60 * k, y);
            Float(holder, "+1", Vector2.zero, 48, Theme.YellowDark);
            Fx.To(holder, 1.2f, Ease.Linear, _ => { }, () => { if (holder != null) UnityEngine.Object.Destroy(holder.gameObject); });
        }

        /// <summary>Sepete girdi: oyuncak ağızdan içine kayar ve sepette KALIR (yığında başı görünür), sepet zıplar, "+3";
        /// birazdan oyuncağın kopyası rafta yeniden belirir — sepetten geri düşmez, karışıklık olmaz.</summary>
        private void Scored(ToyBody b)
        {
            b.Frozen = true;
            var rt = (RectTransform)b.transform;
            var sprite = b.GetComponent<Image>()?.sprite;
            var mouth = _basket.anchoredPosition + new Vector2(0, _basket.sizeDelta.y * 0.3f);
            var inside = _basket.anchoredPosition - new Vector2(0, _basket.sizeDelta.y * 0.1f);
            rt.SetSiblingIndex(_pile.GetSiblingIndex());   // sepetin arkasına geç: içine düşer
            Fx.Move(rt, rt.anchoredPosition, mouth, 0.08f, Ease.OutQuad, 0, () =>
                Fx.Move(rt, mouth, inside, 0.2f, Ease.InQuad, 0, () =>
                {
                    if (rt == null || Closed) return;
                    rt.localScale = Vector3.zero;   // gizli: sepette
                    AddToPile(sprite);
                }));
            Fx.Scale(rt, 1f, 0.55f, 0.28f, Ease.InQuad);
            Fx.Pop(_basket, 1.22f, 0.35f, 0.2f);
            Audio.Play("box_in", 0.9f); Audio.Play("success", 0.6f); Haptic.Success();
            Fx.Sparkles(_fxLayer, new Vector2(0, _basket.sizeDelta.y * 0.3f), 12, Theme.Yellow, 130 * k);
            Fx.Confetti(_fxLayer, new Vector2(0, _basket.sizeDelta.y * 0.3f), 18, 0.7f);
            Daily.OnBasket(App.Profile, DateTime.Now);
            if (b.Golden)
            {
                // altın top: rastgele düşer, sepete girerse +5 jeton (günde en çok 3); sonra kaybolur
                var pr = App.Profile; pr.Coins += 5; pr.GoldToday++; App.Save();
                Audio.Play("rare"); Fx.Confetti(App.Nav.Overlay, new Vector2(0, 300), 50, 1.2f);
                App.Nav.Toast(Loc.T("play.gold"), 2.2f);
                Analytics.Track("play_gold");
            }
            // kombo: 4 sn içinde art arda sepet → puan ×2 (zincir sürdükçe)
            _combo = _t - _lastHit < 2.5f ? _combo + 1 : 1; _lastHit = _t;   // 4 sn çok cömertti: puan şişiyordu
            int pts = (b.Golden ? 10 : b.Super ? 6 : 3) * (_combo >= 2 ? 2 : 1) * (_mode == 2 ? 2 : 1);
            if (_mode == 3) { _phase += UnityEngine.Random.Range(1.6f, 3.2f); Fx.Pop(_basket, 1.2f, 0.3f); }   // zıplayan sepet: her isabetten sonra yer değiştirir
            Float(_fxLayer, "+" + pts, new Vector2(0, -_basket.sizeDelta.y * 0.75f), 48, Theme.YellowDark);   // tek stil: tüm puanlar aynı boy/renk
            if (_combo >= 2)
            {
                Float(_fxLayer, Loc.F("play.combo", ("n", 2)), new Vector2(0, b.Golden ? -_basket.sizeDelta.y * 1.35f : _basket.sizeDelta.y * 0.9f), 40, Theme.Teal);   // altın topta üstte bildirim var: kombo yazısı sepetin altına
                if (_combo == 2) Audio.Play("rare", 0.5f);
                if (_combo == 2 && ShopSaid.Add("combo")) Speech.Say(Loc.T("play.combo_say"));   // oturumda bir kez (her zincirde tekrar boğuyordu)
            }
            Add(pts);
            _inBasket++;
            bool done = _inBasket >= _goal;
            if (!done) DrawGoal();
            // 1.2 sn sonra oyuncak, sepetten uzakta yerde yeniden belirir
            Fx.To(rt, 1.2f, Ease.Linear, _ => { }, () =>
            {
                if (rt == null || Closed) return;
                if (b.Golden) { ToyBody.All.Remove(b); UnityEngine.Object.Destroy(rt.gameObject); return; }
                // yerde en boş noktada belirir (diğer oyuncakların üstüne düşüp "sepetten döküldü" gibi görünmesin)
                float x = App.Width * 0.5f, bestGap = -1f;
                for (int c = 0; c < 9; c++)
                {
                    float cx = App.Width * (0.1f + 0.1f * c), gapMin = float.MaxValue;
                    foreach (var o in ToyBody.All) if (o != null && o != b && !o.Frozen) gapMin = Mathf.Min(gapMin, Mathf.Abs(o.Pos.x - cx));
                    if (gapMin > bestGap) { bestGap = gapMin; x = cx; }
                }
                rt.SetAsFirstSibling();
                b.Respawn(x);
                var puff = Ui.Rect(rt.parent, "Puff"); puff.anchorMin = rt.anchorMin; puff.anchorMax = rt.anchorMax; puff.pivot = rt.pivot; puff.sizeDelta = Vector2.zero; puff.anchoredPosition = rt.anchoredPosition;
                Fx.Sparkles(puff, Vector2.zero, 8, Color.white, 90 * k); Audio.Play("pop", 0.4f);
                Fx.To(puff, 1f, Ease.Linear, _ => { }, () => { if (puff != null) UnityEngine.Object.Destroy(puff.gameObject); });
                _prevY[b] = b.Pos.y;
            }, 0.6f, "out");
            if (done) Fx.To(_basket, 0.45f, Ease.Linear, _ => { }, RoundDone, 0, "round");
        }

        private readonly List<RectTransform> _pileItems = new List<RectTransform>();
        private void AddToPile(Sprite sp)
        {
            if (sp == null || _pile == null) return;
            int n = _pileItems.Count;
            if (n >= 6) { PileBadge(); return; }   // sepetten taşmasın: en çok 6 oyuncak görünür, fazlası sayaçta
            float sz = 52 * k, w = BasketW * k;
            var img = Ui.Image(_pile, sp, sz, sz, "P" + n); img.raycastTarget = false;
            var rt = (RectTransform)img.transform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            int row = n / 4, col = n % 4;
            var at = new Vector2((col - 1.5f) * w * 0.17f + (row % 2) * w * 0.08f, _basket.sizeDelta.y * (0.2f + 0.07f * Mathf.Min(row, 2)));
            rt.anchoredPosition = at; rt.localRotation = Quaternion.Euler(0, 0, UnityEngine.Random.Range(-25f, 25f));
            Fx.PopIn(rt, 0.25f);
            _pileItems.Add(rt);
        }

        /// <summary>Sepette görünenden fazla oyuncak varsa "×N" rozeti: sepetteki toplam (1.6.1'deki "+N" puan gibi okunuyordu).</summary>
        private void PileBadge()
        {
            if (_pile == null) return;
            int extra = _inBasket - _pileItems.Count;
            if (extra <= 0) { if (_pileBadge != null) _pileBadge.transform.parent.gameObject.SetActive(false); return; }
            if (_pileBadge == null)
            {
                var bg = Ui.Box(_pile, "More", Theme.Yellow, 0, 0, Art.Round); Ui.InkLine(bg, 3); bg.raycastTarget = false;
                var brt = (RectTransform)bg.transform; brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f); brt.sizeDelta = new Vector2(50 * k, 40 * k);
                brt.anchoredPosition = new Vector2(BasketW * 0.4f * k, _basket.sizeDelta.y * 0.45f);
                _pileBadge = Ui.Label(bg.transform, "", (int)(18 * k), Theme.Ink, TextAnchor.MiddleCenter, true); ((RectTransform)_pileBadge.transform).Stretch(); _pileBadge.raycastTarget = false;
            }
            _pileBadge.transform.parent.gameObject.SetActive(true); _pileBadge.transform.parent.SetAsLastSibling();
            _pileBadge.text = "×" + _inBasket; Fx.Pop(_pileBadge.transform.parent, 1.25f, 0.25f);
        }


        /// <summary>Tur bitti: sepet boşalır (oyuncaklar yıldız olup uçar).</summary>
        private void EmptyPile()
        {
            foreach (var it in _pileItems)
            {
                if (it == null) continue;
                var r = it;
                Fx.Move(r, r.anchoredPosition, r.anchoredPosition + new Vector2(UnityEngine.Random.Range(-60f, 60f) * k, 220 * k), 0.4f, Ease.OutQuad);
                Fx.Scale(r, 1f, 0f, 0.4f, Ease.InQuad, 0, () => { if (r != null) UnityEngine.Object.Destroy(r.gameObject); });
            }
            _pileItems.Clear();
            if (_pileBadge != null) _pileBadge.transform.parent.gameObject.SetActive(false);
            Fx.Sparkles(_fxLayer, new Vector2(0, _basket.sizeDelta.y * 0.4f), 20, Theme.Yellow, 200 * k);
        }

        /// <summary>Hedef tamam: kutlama + jeton, kupa ilerlemesi, sıradaki jeton hedefi; sepet hızlanır, hedef büyür.</summary>
        private string _newPaint;
        /// <summary>Tema değişince tur durumu yeni ekrana taşınır.</summary>
        private static (int round, int goal, int inBasket, int points)? Carry;
        private bool _cardOpen;
        private Text _pileBadge; private int _mode; private float _phase;   // _mode: 0 normal · 1 altın top · 2 çift yıldız · 3 zıplayan sepet
        public void QaRound() { _points = 37; RoundDone(); }
        /// <summary>QA: oyuncakları üst üste kule yap; 6 sn sonra kaçı uyudu (titreme testi) logcat'e.</summary>
        public void QaTower()
        {
            int i = 0; var list = new List<ToyBody>();
            foreach (var tb in ToyBody.All) if (tb != null && !tb.Frozen) { list.Add(tb); if (i < 5) tb.Drop(new Vector2(App.Width * 0.32f, tb.Pos.y + i * 2.05f * tb.R)); i++; }
            Fx.To(_room, 0.01f, Ease.Linear, _ => { }, () =>
            {
                int sl = 0; foreach (var tb in list) if (tb != null && tb.Sleeping) sl++;
                Debug.Log($"[tower] sleeping={sl}/{list.Count}");
            }, 6f, "qatower");
        }

        private void RoundDone()
        {
            var p = App.Profile;
            Audio.Play("melody_done"); Haptic.Success();
            Fx.Confetti(App.Nav.Overlay, new Vector2(0, 300), 40);
            _cardOpen = true;   // tur kartı kapanana kadar sepete giren sayılmaz (1.6.1: kart açıkken yeni tur ilerliyordu)
            int bonus = Mathf.Min(2, CoinsPerDay - p.PlayCoins);
            if (bonus > 0) { p.PlayCoins += bonus; p.Coins += bonus; }
            EmptyPile();
            p.PlayRounds++;
            bool cup = p.PlayRounds % Catalog.RoundsPerCup == 0;
            if (cup) p.Coins += Bag.CupCoins;   // kupa hediyesi: görünür ödül (günlük oyun odası jeton sınırından ayrı)
            _cups = p.PlayCups;
            Analytics.Track("play_round", ("round", _round), ("cups", p.PlayCups), ("cup", cup ? 1 : 0));
            int n = _round;
            _round++; _inBasket = 0; _goal = Mathf.Min(p.Little ? 7 : 10, _goal + 2);
            _bScale = BasketScale(p);   // 5–6 yaş: uzun tur sıkar
            DrawGoal(); App.Save();
            Fx.To(_room, 0.8f, Ease.Linear, _ => { }, () => { if (!Closed) RoundCard(n, bonus, cup); }, 0, "card");
        }

        private void RoundCard(int n, int bonus, bool cup)
        {
            var p = App.Profile;
            var card = App.Nav.Modal(false);
            Ui.Label(card, Loc.F("play.round_title", ("n", n)), 58, Theme.Ink, TextAnchor.MiddleCenter, true);
            if (bonus > 0) { var cp = Ui.Pill(card, Art.Icon("coin"), "+" + bonus, 220, 90); Fx.PopIn(cp.transform, 0.3f); }
            int inCup = cup ? Catalog.RoundsPerCup : p.PlayRounds % Catalog.RoundsPerCup;   // kupa yolu: 5 tur = 1 kupa
            // kupa yolu sepetlerle gösterilir (1.6.1'de yıldızdı; yıldız puanıyla karışıyordu): dolan her sepet bir tur
            var row = Ui.HStack(card, 14, 0, TextAnchor.MiddleCenter);
            for (int i = 0; i < Catalog.RoundsPerCup; i++)
            {
                bool last = i == Catalog.RoundsPerCup - 1;
                var st = Ui.Icon(row, last ? Art.Icon("trophy") : Art.Get("dukkan/sepet"), last ? 84 : 66);
                st.color = i < inCup ? Color.white : Theme.A(Color.white, 0.28f);
                if (i == inCup - 1) Fx.PopIn(st.transform, 0.4f, 0.2f);
            }
            // tek hedef satırı (test: üç ayrı hedef penceresi kalabalıktı): yeni boya > kupa > en yakın hedef
            if (cup) Audio.Play("rare");
            int stLeft = Bag.NextPaintNeed(p) > 0 ? Bag.NextPaintNeed(p) - p.PlayTotal : 0;
            if (_newPaint != null)
            {
                var pr = Ui.HStack(card, 14, 0, TextAnchor.MiddleCenter);
                var dot = Ui.Box(pr, "Paint", DesignView.Tint(_newPaint), 0, 0, Art.Round); Ui.InkLine(dot, 4); Ui.Size(dot.gameObject, 80, 80); Fx.Shimmer(dot);
                Ui.Label(pr, Loc.T("paint.new." + _newPaint), 40, Theme.Teal, TextAnchor.MiddleLeft, true);
                Audio.Play("set_complete");
            }
            else if (cup)
            {
                // kupa bir kutlama: kupa + hediye jeton (1.6.1'de "sepet daha hızlı" diye ceza gibi duyuruluyordu)
                Ui.Label(card, Loc.F("play.cup_won", ("n", p.PlayCups)), 38, Theme.Teal, TextAnchor.MiddleCenter, true);
                var gp = Ui.Pill(card, Art.Icon("coin"), "+" + Bag.CupCoins, 240, 96); Fx.PopIn(gp.transform.parent.parent, 0.35f, 0.5f);
                Fx.Confetti(App.Nav.Overlay, new Vector2(0, 360), 50, 1.2f);
            }
            else Ui.Label(card, Loc.F("play.cup_left", ("n", Catalog.RoundsPerCup - inCup)), 36, Theme.InkSoft, TextAnchor.MiddleCenter, true);
            // yıldız yolu: toplam yıldız → sıradaki parlak boya (çubuk + boyanın rengi + kalan)
            var (ncol, nneed, nfrom) = Bag.NextPaint(p);
            if (ncol != null)
            {
                var sr = Ui.HStack(card, 12, 0, TextAnchor.MiddleCenter);
                Ui.Icon(sr, Art.Icon("star"), 50);
                var bar = Ui.Box(sr, "Bar", Theme.A(Theme.Ink, 0.14f), 0, 0, Art.Pill); Ui.Size(bar.gameObject, 430, 26);
                var fill = Ui.Box(bar.transform, "Fill", Theme.Yellow, 0, 0, Art.Pill);
                var fr = (RectTransform)fill.transform; fr.anchorMin = Vector2.zero; fr.anchorMax = new Vector2(Mathf.Max(0.04f, Mathf.Clamp01((p.PlayTotal - nfrom) / (float)Mathf.Max(1, nneed - nfrom))), 1); fr.offsetMin = fr.offsetMax = Vector2.zero;
                var nd = Ui.Box(sr, "Paint", DesignView.Tint(ncol), 0, 0, Art.Round); Ui.InkLine(nd, 4); Ui.Size(nd.gameObject, 60, 60); Fx.Shimmer(nd);
                if (stLeft > 0) Ui.Label(card, Loc.F("paint.left", ("n", stLeft)), 30, Theme.InkSoft, TextAnchor.MiddleCenter, true);
            }
            var (key, cost) = NextBuy(p);
            // ana düğme en üstte ve en büyük: Devam (reklam düğmesi en altta, küçük)
            var cont = Ui.Button(card, Loc.T("play.continue"), () => { App.Nav.Close(card); if (n % 3 == 0) Ads.Interstitial("play_round", n, () => NextRoundNotice()); else NextRoundNotice(); }, Theme.Teal, Color.white, -1, 150, 54, Art.Icon("play"));
            cont.GetComponentInChildren<Text>().color = Color.white; Fx.Breathe(cont.transform, 0.04f, 1.1f);
            if (key != null && key.StartsWith("super."))
                if (p.Coins >= cost) Ui.Button(card, Loc.T("super.title"), () => { App.Nav.Close(card); _cardOpen = false; SuperShop(); }, Theme.Neutral, Theme.Ink, -1, 100, 38, Art.Icon("coin"));   // küçük, yalnız jeton yetiyorsa
            // döngüye dönüş: sıradaki iş (vitrin / atölye / dükkân) + tüm oyunlar
            GameNav.Row(card, App, "oyun", 130, () => App.Nav.Close(card));
            // isteğe bağlı ödüllü reklam: görünür ikincil düğme, +5 jeton (7 yaş altında yok; günlük sınır AdRewards'ta)
            if (Ads.RewardReady && p.PlayRounds >= 3 && AdRewards.CanOther(p, DateTime.Now))
            {
                var rb = Ui.Button(card, Loc.F("shop.double", ("n", AdRewards.PlayAdCoins)), () => Ads.Rewarded("play_round", ok =>
                {
                    if (ok) { p.Coins += AdRewards.PlayAdCoins; AdRewards.CountOther(p, DateTime.Now); App.Save(); Audio.Play("coins"); App.Nav.Toast("+" + AdRewards.PlayAdCoins + " " + Loc.T("play.coin")); }
                    App.Nav.Close(card); NextRoundNotice();
                }), Theme.Panel, Theme.Ink, -1, 96, 36, Art.Icon("ad_reward"));
                Ui.InkLine(rb.targetGraphic, 3);
            }
            // her turda aynı cümle boğuyordu: yeni boya/kupa varsa onu, yoksa sırayla kısa övgüler
            string sayKey = _newPaint != null ? "paint.new." + _newPaint : cup ? "play.cup_say" : "play.praise" + (1 + (n - 1) % 4);
            _newPaint = null;
            Speech.Say(Loc.T(sayKey));
        }

        /// <summary>Yeni tur başladı: ne değiştiğini söyle (sepet küçüldü / hareket ediyor) ve sepeti zıplat.</summary>
        private void NextRoundNotice()
        {
            _cardOpen = false;
            if (Closed || _basket == null) return;
            // değişiklik yalnız ilk kez olduğunda söylenir (2. tur: sepet kayıyor · 3. tur: yukarı aşağı da gidiyor)
            if (_round == 2 || _round == 3)
            {
                string msg = Loc.T(_round == 3 ? "play.change_updown" : "play.change_slide");
                App.Nav.Toast(msg, 2.4f); if (ShopSaid.Add("chg" + _round)) Speech.Say(msg);
            }
            // 4. turdan sonra her tur bir yenilik (sırayla): altın top · çift yıldız · zıplayan sepet
            _mode = 0;
            if (_round >= 4)
            {
                _mode = 1 + (_round - 4) % 3;
                if (_mode == 1 && (App.Profile.GoldToday >= 3 || ToyBody.All.Any(x => x != null && x.Golden))) _mode = 2;
                if (_mode == 1) { SpawnGold(); Speech.Say(Loc.T("play.gold_hint")); }
                else { string mm = Loc.T(_mode == 2 ? "play.mode_double" : "play.mode_hop"); App.Nav.Toast(mm, 2.6f); Speech.Say(mm); }
                Analytics.Track("play_mode", ("mode", _mode), ("round", _round));
            }
            Fx.Pop(_basket, 1.3f, 0.45f); if (_halo != null) Fx.Pop(_halo, 1.3f, 0.45f);
        }

        public override void Tick()
        {
            if (Closed || _basket == null) return;
            float dt = Time.unscaledDeltaTime; _t += dt;
            if (_goldAt <= 0) _goldAt = _t + UnityEngine.Random.Range(35f, 70f);
            if (_t > _goldAt && App.Profile.GoldToday < 3 && !ToyBody.All.Any(x => x != null && x.Golden)) SpawnGold();
            int d = _round - 1 + _cups;   // zorluk: turlar + kazanılan kupalar
            if (d >= 1) _basketX = 0.5f + 0.45f * Mathf.Sin(_t * (0.5f + 0.25f * Mathf.Min(d - 1, 3) + 0.05f * Mathf.Min(_cups, 6)) + _phase);
            PlaceBasket();
            float mouthY = _basket.anchoredPosition.y + _basket.sizeDelta.y * 0.25f;   // sepet ağzı
            float bx = _basket.anchoredPosition.x, half = BasketW * 0.34f * k * _bScale;
            foreach (var b in ToyBody.All)
            {
                if (b == null || b.Frozen) continue;
                var p = b.Pos;
                float prev = _prevY.TryGetValue(b, out var py) ? py : p.y;
                _prevY[b] = p.y;
                if (b.Held || b.Vel.y >= 0) continue;
                if (!_cardOpen && _t > 1.5f && b.Active && prev > mouthY && p.y <= mouthY && Mathf.Abs(p.x - bx) < half) Scored(b);   // yalnız çocuğun attığı oyuncak puan alır
            }
        }

        private static readonly HashSet<string> ShopSaid = new HashSet<string>();
        public override bool OnBack() { Leave(); return true; }
    }

    /// <summary>Oyun odasındaki oyuncağın basit fiziği (yerçekimi, zemin, duvar; dokun/sürükle/fırlat).</summary>
    public sealed class ToyBody : MonoBehaviour, IPointerDownHandler, IDragHandler, IEndDragHandler, IBeginDragHandler
    {
        private RectTransform _rt, _room;
        private Vector2 _v, _lastPos;
        private float _r, _w, _floorY, _bounce, _roll, _spin;
        private bool _held; private int _note;
        /// <summary>Odadaki tüm oyuncaklar (birbirini iter).</summary>
        public static readonly List<ToyBody> All = new List<ToyBody>();
        private void OnDestroy() { All.Remove(this); }
        public Vector2 Pos => _rt.anchoredPosition;
        /// <summary>Tavan (oda koordinatında, negatif): puan tabelasının altında kalır, oyuncak yazıların üstüne çıkmaz.</summary>
        public float Ceiling = 0;
        /// <summary>Son fırlatma zamanı; duvar puanı yalnız fırlatıştan sonra ve fırlatış başına bir kez.</summary>
        public float ThrownAt = -10f; public bool WallUsed;
        /// <summary>Sepete girme animasyonu sırasında fizik durur.</summary>
        public bool Frozen;
        public Vector2 Vel => _v;
        public float R => _r;
        public bool Held => _held;
        /// <summary>Hızla yan duvara çarpınca (-1 sol, +1 sağ).</summary>
        public Action<int> WallHit;
        private float _wallCool;
        /// <summary>Sepetten düşer gibi: yeni yerde, hafif aşağı hızla.</summary>
        public void Drop(Vector2 at) { Wake(); _rt.anchoredPosition = at; _v = new Vector2(UnityEngine.Random.Range(-200f, 200f), -200f); Fx.PopIn(transform, 0.25f); }
        /// <summary>Sepetten zıplayarak çıkar (yana ve yukarı).</summary>
        /// <summary>Süper oyuncak: sepette 2 kat puan.</summary>
        public bool Super;
        /// <summary>Altın top (rastgele sürpriz).</summary>
        public bool Golden;
        /// <summary>Vida'nın durduğu köşe: yerdeki oyuncak bu x'in sağına geçemez (Vida'nın önü boş kalır).</summary>
        public float BlockX = -1, BlockTop;
        /// <summary>Sürükleme bitti (Vida'ya verme denetimi).</summary>
        public Action<ToyBody> Released;
        /// <summary>Vida'nın atışı: duvar puanı yok, sepet puanı var.</summary>
        public void Launch(Vector2 v, bool counts = true) { Wake(); Frozen = false; _v = v; ThrownAt = counts ? Time.unscaledTime : -10f; WallUsed = true; }
        /// <summary>Sepete giren oyuncak yerde yeniden belirir (sepetten geri düşmez).</summary>
        public void Respawn(float x) { Wake(); Frozen = false; _rt.anchoredPosition = new Vector2(x, -(_floorY - _r)); _rt.localScale = Vector3.one; _rt.localRotation = Quaternion.identity; _v = Vector2.zero; ThrownAt = -10f; Fx.PopIn(transform, 0.35f); }
        public void PopOut(Vector2 at, float side) { Wake(); Frozen = false; _rt.anchoredPosition = at; _rt.localScale = Vector3.one; _v = new Vector2(side * 520f, 1300f); ThrownAt = -10f; }

        public void Init(RectTransform room, string shape, float radius, float width, float floorY, int note)
        {
            _rt = (RectTransform)transform; _room = room; _r = radius; _w = width; _floorY = floorY; _note = note;
            _bounce = shape == "top" ? 0.78f : shape == "araba" ? 0.25f : 0.35f;
            _roll = shape == "araba" ? 0.995f : shape == "top" ? 0.985f : 0.9f;
            _spin = shape == "top" ? 1f : 0f;
            _v = Vector2.zero;   // açılışta kendiliğinden yuvarlanmasın: oyuncak yalnız çocuğun eliyle hareket eder
        }
        /// <summary>Çocuk tuttu ya da son 2,5 sn içinde bıraktı/fırlattı: yalnız böyle oyuncak başkasına hız aktarır ve puan alır.</summary>
        public bool Active => _held || Time.unscaledTime - ThrownAt < 2.5f;

        /// <summary>
        /// Uyku: çocuk dokunmayan, yerinde duran oyuncak hiç hesaplanmaz (titreme biter). Uyanır: dokunulunca, fırlatılan
        /// oyuncak çarpınca, altındaki oyuncak kayınca / çekilince.
        /// </summary>
        public bool Sleeping { get; private set; }
        private float _still;
        public void Wake() { Sleeping = false; _still = 0; }
        private void WakeAbove(Vector2 at)
        {
            foreach (var o in All)
            {
                if (o == this || o == null || o._rt == null || !o.Sleeping) continue;
                var d = o._rt.anchoredPosition - at;
                if (d.y > 0 && d.magnitude < (_r + o._r) * 1.12f) o.Wake();
            }
        }

        private float _supT;
        /// <summary>Uyuyan oyuncak hâlâ yerde ya da başka bir oyuncağın üstünde mi? (değilse havada kalmasın, düşsün)</summary>
        private bool Supported()
        {
            var pos = _rt.anchoredPosition;
            if (pos.y <= -(_floorY - _r) + 2f) return true;
            foreach (var o in All)
            {
                if (o == this || o == null || o._rt == null || o._held) continue;
                var q = o._rt.anchoredPosition;
                if ((pos - q).magnitude < (_r + o._r) * 1.12f && q.y < pos.y - 0.15f * _r) return true;   // pay geniş: uyu-uyan döngüsü olmasın
            }
            return false;
        }

        private void Update()
        {
            if (Sleeping && !_held && !Frozen && _rt != null)
            {
                _supT -= Time.unscaledDeltaTime;
                if (_supT <= 0) { _supT = 0.25f; if (!Supported()) Wake(); }
                return;
            }
            if (_held || Frozen || _rt == null || Sleeping) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            bool active = Active;
            _v.y -= 2600f * dt;
            var old = _rt.anchoredPosition; bool restOn = false, onGround = false, deep = false, centered = false, supL = false, supR = false;
            var p = _rt.anchoredPosition + _v * dt;
            float ground = -(_floorY - _r);
            if (p.y < ground)
            {
                p.y = ground; onGround = true;
                if (_v.y < -260f) { Audio.Note(_note, Mathf.Clamp01(-_v.y / 2400f) * 0.5f); }
                _v.y = -_v.y * _bounce; if (Mathf.Abs(_v.y) < 90f) _v.y = 0;
                _v.x *= active ? _roll : 0.8f;   // bırakılmış oyuncak yerde çabuk durur
                if (!active && Mathf.Abs(_v.x) < 20f) _v.x = 0;
            }
            _wallCool -= dt;
            if (p.x < _r) { if (_v.x < -700f && _wallCool <= 0) { _wallCool = 0.3f; WallHit?.Invoke(-1); } p.x = _r; _v.x = Mathf.Abs(_v.x) * 0.7f; }
            if (p.x > _w - _r) { if (_v.x > 700f && _wallCool <= 0) { _wallCool = 0.3f; WallHit?.Invoke(1); } p.x = _w - _r; _v.x = -Mathf.Abs(_v.x) * 0.7f; }
            if (p.y > Ceiling - _r) { p.y = Ceiling - _r; _v.y = -Mathf.Abs(_v.y) * 0.5f; }
            if (BlockX > 0 && p.y < BlockTop && p.x > BlockX - _r) { p.x = BlockX - _r; _v.x = -Mathf.Abs(_v.x) * 0.5f; }
            // oyuncaklar üst üste binmez: yakın olanı yana iter
            foreach (var o in All)
            {
                if (o == this || o == null || o._rt == null || o._held) continue;
                var d = p - o._rt.anchoredPosition; float min = _r + o._r, dist = d.magnitude;
                if (dist >= min || dist < 0.01f) continue;
                var nrm = d / dist;
                float push;
                if (o.Sleeping)
                {
                    if (active) { o.Wake(); push = (min - dist) * 0.5f; }   // fırlatılan oyuncak çarptı: uyanır
                    else push = min - dist;                                // uyuyan sabit durur, yalnız ben çekilirim
                }
                else push = (min - dist) * 0.5f;
                if (min - dist > 0.08f * min) deep = true;
                p += nrm * push;
                // diğer oyuncağa doğru giden hızı sil (üstte duran oyuncakta yerçekimi birikip sonra fırlatmasın)
                float into = -(_v.x * nrm.x + _v.y * nrm.y);
                if (into > 0) _v += nrm * into * (active ? 1.2f : 1f);
                if (!active && nrm.y > 0.25f)
                {
                    restOn = true;   // bir şeyin üstünde duruyor
                    if (Mathf.Abs(nrm.x) < 0.3f) centered = true; else if (nrm.x > 0) supL = true; else supR = true;
                    if (Mathf.Abs(nrm.x) < 0.3f) { _v.x *= 0.85f; if (Mathf.Abs(_v.x) < 20f) _v.x = 0; }   // tam üstteyse durur; kenardaysa kayıp yanına iner (havada asılı kalmaz)
                }
                // hız aktarımı yalnız çocuğun attığı oyuncaktan: duran oyuncaklar birbirini itip uçurmasın / sepete sokmasın
                if (active || o.Active)
                {
                    var kick = Vector2.ClampMagnitude(nrm * push * 18f, 420f);
                    if (active) _v += kick;
                    var ok2 = -kick; if (!o.Active) ok2.y = Mathf.Min(ok2.y, 0f); o._v += ok2;
                }
            }
            if (p.y < ground) { p.y = ground; onGround = true; if (_v.y < 0) _v.y = 0; }   // alttaki oyuncak yere gömülmesin
            float moved = (p - old).magnitude;
            if (moved > 2f * App.I.K) WakeAbove(old);   // ben kaydım: üstümde uyuyan düşsün
            // yerinde duruyorsa (0,3 sn) uyu: titreme yok, çocuk dokunana kadar kıpırdamaz
            // kule titremesi (test videosu): üst üste duran oyuncaklar birbirini iterek hiç uyumuyordu.
            // Destekli ve neredeyse duran oyuncak yerinde sabitlenir; sıkışmış olsa bile 0,8 sn sonra uyur.
            bool stable = !active && (onGround || centered || (supL && supR));   // kenarda asılı duran sabitlenmez: kayıp iner
            bool resting = !active && (onGround || restOn);
            if (stable && !deep && moved < 0.5f * App.I.K) { _still += dt; p = old; _v = Vector2.zero; }   // minik kıpırtı bastırılır
            else if (!active && moved < 1.2f * App.I.K) _still += dt;                                       // birbirini iten yığın: küçük titreme "duruyor" sayılır
            else _still = 0;
            if (resting && ((_still > 0.3f && !deep) || _still > 0.8f)) { Sleeping = true; _v = Vector2.zero; p = old; }
            _rt.anchoredPosition = p;
            if (_spin > 0) _rt.localRotation = Quaternion.Euler(0, 0, -p.x / _r * 57.3f * 0.5f);
        }

        public void OnPointerDown(PointerEventData e)
        {
            // dokunuş: yalnız ses + küçük tepki (eskiden zıplıyordu; çocuk sürüklemek isterken oyuncak kendi kendine uçuyordu)
            Audio.Note(_note, 0.6f); Haptic.Tick(); Fx.Pop(transform, 1.15f, 0.2f);
        }
        public void OnBeginDrag(PointerEventData e) { Wake(); WakeAbove(_rt.anchoredPosition); _held = true; _rt.SetAsLastSibling(); _lastPos = _rt.anchoredPosition; }
        public void OnDrag(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_room, e.position, null, out var l)) return;
            float dt = Mathf.Max(Time.unscaledDeltaTime, 0.008f);
            _v = Vector2.Lerp(_v, (l - _lastPos) / dt, 0.5f);
            _lastPos = l; _rt.anchoredPosition = l;
        }
        public void OnEndDrag(PointerEventData e) { Wake(); _held = false; _v = Vector2.ClampMagnitude(_v, 3200f); ThrownAt = Time.unscaledTime; WallUsed = _v.magnitude <= 500f; Released?.Invoke(this); }
    }

    /// <summary>
    /// Reklam katmanı. Çocuklara yönelik kurallarla (kişiselleştirme yok, çocuk içerik etiketi, yalnız gün aralarında,
    /// ilk gün hiç) çalışacak biçimde tasarlandı. Sağlayıcı (AdMob vb.) bağlanana kadar hiçbir şey göstermez;
    /// "reklamsız" satın alındıysa da göstermez.
    /// </summary>
    /// <summary>
    /// Reklam kapısı. Kurallar (çocuk dostu): 1. gün reklam yok; geçiş reklamı yalnız gün sonunda ve en az 150 sn arayla;
    /// ödüllü reklam yalnız çocuğun seçtiği "×2 jeton" düğmesinde. Reklamsız satın alan hiçbir reklam görmez.
    /// </summary>
    public static class Ads
    {
        public interface IProvider
        {
            bool Ready { get; }
            bool RewardReady { get; }
            void Show(Action done);
            void ShowRewarded(Action<bool> done);
        }
        public static IProvider Provider;
        public static bool Enabled => Provider != null;
        /// <summary>Reklamsız (satın alındı) ya da sağlayıcı yok.</summary>
        public static bool Off => !Enabled || App.I == null || App.I.Profile.NoAds || App.I.Profile.HasFull;
        public static event Action Changed;
        public static void RaiseChanged() => Changed?.Invoke();
        /// <summary>Uzaktan ayar geldi (canlı/test reklam anahtarı değişmiş olabilir).</summary>
        public static event Action ConfigChanged;
        public static void RaiseConfig() => ConfigChanged?.Invoke();
        private static long _lastShown = App.Now;   // oturum başından itibaren sayılır (ilk reklam en erken 2 dk sonra)
        public const int MinGapSec = 150, FirstDayWithAds = 3, EveryDays = 3;

        public static void Interstitial(string placement, int day, Action done)
        {
            // Sıklık (1.6.2, Remote Config ile ayarlanır): yalnız doğal molalarda (gün / bölüm / tur sonu; satış ve üretim sonrası kalktı);
            // yeni oyuncuda ilk 5 dk yok, arada en az 2 dk, günde en çok 5 (7 yaş altı 3); Tam Fabrika / reklamsızda hiç.
            var kid = App.I.Profile;
            if (!App.I.Config.InterOn) { done(); return; }   // 1.6.6: ara reklam kapalı
            bool show = !Off && AdRewards.InterPlace(placement) && Provider.Ready && AdRewards.InterAllowed(kid, DateTime.Now, App.Now - _lastShown, _shownCount == 0);
            if (!show) { done(); return; }
            _lastShown = App.Now; AdRewards.CountInter(kid, DateTime.Now); App.I.Save();
            Analytics.Track("ad_show", ("placement", placement), ("day", day));
            Pause();
            var curtain = Curtain();
            Provider.Show(() =>
            {
                Resume(); done();
                // perde, yeni ekran çizildikten sonra kalkar (1.6.1: reklam kapanınca eski ekran bir an görünüyordu)
                if (curtain != null) { var cg = curtain.GetComponent<CanvasGroup>(); Fx.To(curtain, 0.25f, Ease.Linear, t => { if (cg != null) cg.alpha = 1 - t; }, () => { if (curtain != null) UnityEngine.Object.Destroy(curtain); }, 0.2f, "curtain"); }
                // her 3 reklamda bir sakin hatırlatma: satın alma çocuğa gösterilmez, büyüğüne sorması söylenir
                if (++_shownCount % 3 == 0) App.I.Nav.Toast(Loc.T("ad.noads_hint"), 3.5f);
            });
        }
        private static int _shownCount;

#if MF_QA
        /// <summary>QA: reklam perdesi 20 sn görünür (ekran görüntüsü alınabilsin), sonra reklam bitmiş gibi kalkar.</summary>
        public static void QaCurtain()
        {
            var curtain = Curtain(); if (curtain == null) return;
            var cg = curtain.GetComponent<CanvasGroup>();
            Fx.To(curtain, 0.25f, Ease.Linear, t => { if (cg != null) cg.alpha = 1 - t; }, () => { if (curtain != null) UnityEngine.Object.Destroy(curtain); }, 20f, "curtain");
        }
#endif
        /// <summary>Reklam süresince ekranı örten düz perde (Vida ile): reklam kapanınca çocuk eski ekranı değil perdeyi görür.</summary>
        private static GameObject Curtain()
        {
            var app = App.I; if (app == null || app.CanvasRoot == null) return null;
            var panel = Ui.Panel(app.CanvasRoot, "AdCurtain", Theme.Hex("FFF1D6"));
            panel.transform.SetAsLastSibling();
            var go = panel.gameObject; go.AddComponent<CanvasGroup>();
            var v = Ui.Image(panel.transform, Art.Vida("mutlu"), 150 * app.K, 150 * app.K, "Vida"); v.raycastTarget = false;
            var vr = (RectTransform)v.transform; vr.anchorMin = vr.anchorMax = new Vector2(0.5f, 0.5f); vr.pivot = new Vector2(0.5f, 0.5f); vr.anchoredPosition = Vector2.zero;
            // güvenlik: reklam hiç dönmezse perde ekranda kalmasın
            Fx.To(go, 0.3f, Ease.Linear, _ => { }, () => { if (go != null) UnityEngine.Object.Destroy(go); }, 60f, "curtainTimeout");
            return go;
        }

        /// <summary>Ödüllü reklam hazır mı (reklamsız alanlarda ödül zaten bedava verilir, düğme gerekmez).</summary>
        public static bool RewardReady => !Off && Provider.RewardReady && AdRewards.RewardedAllowed(App.I.Profile);   // 7 yaş altına ödüllü reklam yok

        public static void Rewarded(string placement, Action<bool> done)
        {
            if (!RewardReady) { done(false); return; }
            Analytics.Track("ad_reward_start", ("placement", placement));
            Pause();
            Provider.ShowRewarded(ok =>
            {
                Resume();
                Analytics.Track(ok ? "ad_reward_done" : "ad_reward_skip", ("placement", placement));
                done(ok);
            });
        }

        public static void Paid(string format, double value, string currency) =>
            Analytics.Track("ad_paid", ("format", format), ("value", value), ("currency", currency));

        private static void Pause() { Audio.SetMusic(false); AudioListener.pause = true; }
        private static void Resume() { AudioListener.pause = false; Audio.SetMusic(App.I.Profile.Settings.Music); Speech.RefreshAudio(); }
    }
}
