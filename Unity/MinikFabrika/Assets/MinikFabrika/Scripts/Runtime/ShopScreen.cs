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
        private Image _piece, _customer, _hint, _glow, _guideVida, _sim, _hat, _hurryFill;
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
        private float _idle;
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
            k = App.K; x0 = App.PadX; Hd = App.Height / k;
            _day = Math.Max(1, P.ShopDay); _index = Mathf.Clamp(P.ShopServed, 0, Dukkan.CustomersPerDay);
            Audio.Track("music_fabrika_loop");
            Ui.Panel(root, "Wall", Theme.Hex("FFF1D6"));
            var bg = Ui.Image(root, Art.Get("dukkan/bg"), 0, 0, "Bg"); bg.preserveAspect = false; ((RectTransform)bg.transform).Stretch();

            _stage = Ui.Rect(root, "Stage");
            _stage.anchorMin = _stage.anchorMax = new Vector2(0, 1); _stage.pivot = new Vector2(0, 1);
            _stage.sizeDelta = new Vector2(App.Width, App.Height); _stage.anchoredPosition = Vector2.zero;

            float benchTop = Mathf.Max(430, Hd - 414);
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
            if (P.ShopOwned.Contains("sus_saksi")) { var d1 = Ui.Image(_stage, Art.Decor("zemin_saksi"), 0, 0, "Saksi"); At((RectTransform)d1.transform, V(352, benchTop - 34), 84 * k, 84 * k); }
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
            if (Dukkan.Cars(_day)) right.Add("wheel");
            if (Dukkan.Glitter(_day)) right.Add("glitter");
            right.Add("reset");
            for (int i = 0; i < right.Count; i++)
            {
                float y = yB + (i - (right.Count - 1) / 2f) * 86;
                if (right[i] == "wheel") Station("wheel", 332, y, 78, Art.Part("teker", null), Theme.Hex("E8EDF6"), Wheel, null);
                else if (right[i] == "glitter") Station("glitter", 332, y, 78, Art.Get("dukkan/sim"), Theme.Hex("F1E6FF"), Glitter, null);
                else Station("reset", 332, y, 62, Art.Icon("undo"), Theme.A(Color.white, 0.75f), () => { if (!_busy) NewPiece(true); }, null);
            }
            // ---- kovalar ----
            var buckets = Dukkan.Buckets(_day).Concat(Dukkan.Mixing(_day) ? new[] { "su" } : new string[0]).ToArray();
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
            drag.Begin = s => { if (_busy) return false; _dragging = true; _idle = 0; Audio.Play("piece_pick", 0.6f); _pieceRt.SetAsLastSibling(); Fx.Scale(_pieceRt, 1f, 1.15f, 0.12f, Ease.OutQuad); return true; };
            drag.Move = s => { if (Local(s, out var l)) _pieceRt.anchoredPosition = l; };
            drag.End = s => { _dragging = false; Fx.Scale(_pieceRt, 1.15f, 1f, 0.12f, Ease.OutQuad); Drop(); };

            _hint = Ui.Image(_stage, Art.Glow, 0, 0, "Hint"); At((RectTransform)_hint.transform, _home, 150 * k, 150 * k);
            _hint.gameObject.SetActive(false); Fx.Pulse(_hint, Theme.A(Theme.Yellow, 1f), Theme.A(Theme.Yellow, 0.5f), 0.7f);
            Fx.Breathe(_hint.transform, 0.12f, 0.7f);

            // ---- üst bar ----
            var hud = Ui.HStack(root, 6 * k, 0, TextAnchor.MiddleLeft);
            hud.Place(x0 + 12 * k, 12 * k, 390 * k - 24 * k, 46 * k);
            _coins = Ui.Pill(hud, Art.Icon("coin"), Fmt.N(P.Coins), 100 * k, 40 * k);
            Ui.Spacer(hud);
            _upBtn = Ui.IconButton(hud, Art.Get("dukkan/sapka_tac"), Loc.T("shop.upgrades"), () => { if (!_busy) Upgrades(); }, 46 * k, Theme.Yellow);
            Ui.IconButton(hud, Art.Get("dukkan/oyun_odasi"), Loc.T("shop.playroom"), () => { if (!_busy) App.Nav.Show(new PlayroomScreen()); }, 46 * k);
            Ui.IconButton(hud, Art.Icon("gear"), Loc.T("factory.settings"), () => App.Nav.Show(new SettingsScreen()), 46 * k);
            Ui.IconButton(hud, Art.Icon("key"), Loc.T("factory.parent"), () => ParentGateModal.Open(App, () => App.Nav.Show(new ParentScreen())), 46 * k);
            var row2 = Ui.HStack(root, 8 * k, 0, TextAnchor.MiddleLeft);
            row2.Place(x0 + 12 * k, 74 * k, 260 * k, 28 * k);
            var dl = Ui.Label(row2, Loc.F("shop.day", ("n", _day)), (int)(16 * k), Theme.Ink, TextAnchor.MiddleLeft, true);
            _dots = Ui.HStack(row2, 4 * k, 0, TextAnchor.MiddleLeft);
            DrawDots();
            UpgradeNudge();

            // ---- Vida rehber çubuğu ----
            var gb = Ui.Box(root, "Guide", Theme.A(Color.white, 0.94f)); Ui.InkLine(gb, 4);
            ((RectTransform)gb.transform).Place(x0 + 10 * k, (Hd - 76) * k, 390 * k - 20 * k, 64 * k);
            var gr = Ui.HStack(gb.transform, 8 * k, (int)(8 * k), TextAnchor.MiddleLeft); gr.Stretch();
            _guideVida = Ui.Image(gr, Art.Vida("idle"), 50 * k, 50 * k, "Vida");
            _guide = Ui.Label(gr, "", (int)(17 * k), Theme.Ink, TextAnchor.MiddleLeft, true); Ui.Size(_guide.gameObject, -1, -1, 1);
            _guideBox = gb.gameObject; _guideBox.SetActive(_day <= 1);
            var gbtn = gb.gameObject.AddComponent<Button>(); gbtn.transition = Selectable.Transition.None; gbtn.onClick.AddListener(() => Speech.Repeat());

            if (_index >= Dukkan.CustomersPerDay) { DayEnd(); return; }
            if (_day == 3 && _index == 0) Once("shop.vida_mix"); else if (_day == 4 && _index == 0) Once("shop.vida_car");
            NextCustomer();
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
            _order = Dukkan.Order(_day, _index); _done = _order.Select(_ => false).ToList(); _wrong = false;
            _animal = Dukkan.Customer(_day, _index);
            _customer.sprite = Art.Get($"musteri/{_animal}_idle"); _customer.enabled = true;
            string hat = Dukkan.Hat(P.ShopOwned, _day, _index);
            _hat.enabled = hat != null; if (hat != null) _hat.sprite = Art.Get("dukkan/" + hat);
            _hurry = Dukkan.Hurry(_day, _index) || QaHurry; _hurryTotal = _hurryLeft = _hurry ? Mathf.Max(13f, Dukkan.HurrySeconds(_day, _index)) : 0;
            _hurryBar.SetActive(false);
            _bubble.gameObject.SetActive(false);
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
                if (_day == 1 && _index == 0) Once("shop.intro");
                else if (_order.Count == 2 && _day == 5 && _index == 0) Once("shop.vida_two");
                else if (_index == 0 && _day == 2) Guide("shop.new.yellow", false);
                Advise(_day <= 1);
            });
        }

        private void DrawOrder()
        {
            Ui.Clear(_orderRow);
            for (int i = 0; i < _order.Count; i++)
            {
                var (shape, color) = Atolye.Split(Dukkan.Base(_order[i]));
                var ic = Ui.Icon(_orderRow, Art.Part(shape, color), (_order.Count > 1 ? 78 : 104) * k);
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
            if (sound) { Audio.Play("piece_return", 0.6f); Advise(false); }
        }

        private string Key => Catalog.ToyKey(_shape, _color) + (_shiny ? "!" : "");
        private int MatchIndex() { for (int i = 0; i < _order.Count; i++) if (!_done[i] && Dukkan.Matches(_order[i], Key)) return i; return -1; }
        private void SetShiny(bool on) { _shiny = on; if (_sim != null) _sim.gameObject.SetActive(on); }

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
            if (best == null) { Fx.Move(_pieceRt, _pieceRt.anchoredPosition, _home, 0.2f, Ease.OutBack); return; }
            if (best == "customer") Give();
            else if (best == "wheel") Wheel();
            else if (best == "glitter") Glitter();
            else if (best.StartsWith("cut:")) Cut(best.Substring(4));
            else Paint(best.Substring(6));
        }

        /// <summary>Parça istasyona gider, orada bir şey olur, yerine döner.</summary>
        private void Visit(string station, Action atStation, float dy = 0)
        {
            _busy = true; _hint.gameObject.SetActive(false);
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
            Audio.Play("ui_locked", 0.7f); Fx.Shake(_pieceRt, 14 * k, 0.3f);
            if (!_dragging) Fx.Move(_pieceRt, _pieceRt.anchoredPosition, _home, 0.2f, Ease.OutBack);
            Guide(sayKey, true); _guideVida.sprite = Art.Vida("saskin");
        }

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
                if (bucket == "su") SetShiny(false);
                _piece.sprite = Art.Part(_shape, _color);
                Audio.Play(bucket == "su" ? "piece_return" : "painter", 0.8f); Haptic.Light();
                var col = Tint(_color == "none" ? "su" : _color);
                Fx.Sparkles(_stage, _pieceRt.anchoredPosition, 12, col, 110 * k);
                if (_color != before && _color != bucket && bucket != "su") { Audio.Play("rare", 0.5f); Fx.Flash(_stage, _pieceRt.anchoredPosition, 220 * k, col, 0.45f); }   // karışım anı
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
            _busy = true; _hint.gameObject.SetActive(false);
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
            int coins = Dukkan.CoinsRight + (_wrong ? 0 : Dukkan.CoinsFirstTry);
            bool allDone = _done.All(d => d);
            if (_hurry && allDone && _hurryLeft > 0)
            {
                coins += Dukkan.CoinsHurry; _hurry = false; _hurryBar.SetActive(false);
                Badge(Loc.T("shop.fast"), hand + new Vector2(0, 200 * k), Theme.YellowDark); Audio.Play("rare", 0.6f);
            }
            AddCoins(coins, hand);
            _customer.sprite = Art.Get($"musteri/{_animal}_mutlu");
            Audio.Play("success", 0.8f); Haptic.Success();
            Fx.Move(_custRt, _custRt.anchoredPosition, _custRt.anchoredPosition + new Vector2(0, 26 * k), 0.16f, Ease.OutQuad, 0, () =>
                Fx.Move(_custRt, _custRt.anchoredPosition, V(118, _custY), 0.2f, Ease.InQuad));
            for (int i = 0; i < 3; i++) Heart(_custRt.anchoredPosition + new Vector2((i - 1) * 46 * k, 70 * k), i * 0.08f);
            Fx.Confetti(_stage, hand, 18, 0.7f);
            _guideVida.sprite = Art.Vida("mutlu"); Guide("shop.right", _day == 1 && _index < 2);
            DrawOrder();
            Alive(shape, hand, () =>
            {
                if (Closed) return;
                if (_done.All(d => d)) CustomerDone(); else { NewPiece(false); _customer.sprite = Art.Get($"musteri/{_animal}_idle"); _busy = false; Advise(_day <= 1); }
            });
        }

        private void Wrong(Vector2 hand)
        {
            _wrong = true;
            AddCoins(Dukkan.CoinsWrong, hand);
            _customer.sprite = Art.Get($"musteri/{_animal}_saskin");
            Audio.Play("fail_soft", 0.6f); Fx.Shake(_bubble, 12 * k, 0.4f); Fx.Pop(_bubble, 1.15f, 0.4f);
            _guideVida.sprite = Art.Vida("saskin"); Guide("shop.wrong", true);
            // oyuncak oyun odasına uçar: boşa gitmez
            var box = V(248, 35);
            Fx.Move(_pieceRt, hand, box, 0.5f, Ease.InOutQuad, 0.45f, () =>
            {
                if (Closed) return;
                Audio.Play("toy_to_shelf", 0.6f);
                NewPiece(false); _customer.sprite = Art.Get($"musteri/{_animal}_idle"); _busy = false; Advise(true);
            });
            Fx.Scale(_pieceRt, 1f, 0.3f, 0.5f, Ease.InQuad, 0.45f, () => { if (!Closed) _pieceRt.localScale = Vector3.one; });
            Analytics.Track("shop_wrong", ("day", _day), ("want", string.Join("+", _order)), ("got", Key));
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

        private void CustomerDone()
        {
            P.ShopServed = ++_index; if (!_wrong) P.ShopPerfect++;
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
                    if (P.Coins < cost) { Audio.Play("ui_locked", 0.7f); Fx.Shake((RectTransform)box.transform, 14, 0.3f); App.Nav.Toast(Loc.F("shop.need_coins", ("n", cost - P.Coins))); return; }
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
            if (speak) Speech.Say(text);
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
            if (!shapeOk) return ("cut:" + cut, "shop.step_cut");
            if (_color != color)
            {
                if (_color == "none") { string first = Dukkan.Primary.Contains(color) ? color : Parts(color).a; return ("paint:" + first, Dukkan.Primary.Contains(color) ? "shop.step_paint" : "shop.step_mix"); }
                if (!Dukkan.Primary.Contains(color))
                {
                    var (a, b) = Parts(color);
                    if (_color == a) return ("paint:" + b, "shop.step_mix");
                    if (_color == b) return ("paint:" + a, "shop.step_mix");
                }
                return _stations.ContainsKey("paint:su") ? ("paint:su", "shop.step_wash") : ("paint:" + color, "shop.step_paint");
            }
            if (shape == "araba" && _shape != "araba") return ("wheel", "shop.step_wheel");
            if (Dukkan.Shiny(_order[i]) && !_shiny) return ("glitter", "shop.step_glitter");
            return ("customer", "shop.step_give");
        }

        private static (string a, string b) Parts(string mixed) =>
            mixed == "orange" ? ("red", "yellow") : mixed == "green" ? ("blue", "yellow") : ("red", "blue");

        /// <summary>Adım cümlesini yazar; pointer istenirse hedef istasyonda halka yanar.</summary>
        private void Advise(bool pointer)
        {
            var (st, key) = NextStep();
            if (key == null) return;
            bool first = _day == 1 && _index == 0;
            if (_day <= 1)
            {
                if (!(first && Said.Contains("shop.intro") && _shape == "ham" && _guide.text == Loc.T("shop.intro"))) Guide(key, first && Said.Add("step:" + key));
                if (st == "customer") { pointer = true; Fx.Pop(_bubble, 1.12f, 0.35f); }
            }
            else if (pointer) Guide(key, false);   // sonraki günlerde yalnız takılınca (ya da yeni bir şey açıldığında) konuşur
            if (_guideVida.sprite != Art.Vida("idle") && key != "shop.step_give") _guideVida.sprite = Art.Vida("idle");
            _hintAt = st;
            _hint.gameObject.SetActive(pointer && st != null && _stations.ContainsKey(st));
            if (pointer && st != null && _stations.TryGetValue(st, out var rt))
            {
                var hr = (RectTransform)_hint.transform; hr.anchoredPosition = rt.anchoredPosition;
                float s = Mathf.Max(rt.sizeDelta.x, 90 * k) * 1.7f; hr.sizeDelta = new Vector2(s, s);
                hr.SetSiblingIndex(rt.GetSiblingIndex());   // ışık istasyonun arkasında parlar
            }
            _idle = 0;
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
            if (_idle > 7f && !_hint.gameObject.activeSelf) Advise(true);   // takılan çocuğa ipucu
        }

        // ---------------- gün sonu ----------------
        private void DayEnd()
        {
            _busy = true; _dayOver = true; _customer.enabled = false; _hat.enabled = false; _bubble.gameObject.SetActive(false); _piece.enabled = false; _hint.gameObject.SetActive(false);
            if (_guideBox != null) _guideBox.SetActive(true);
            int perfect = P.ShopPerfect, stars = Dukkan.Stars(perfect), bonus = Dukkan.DayBonus(perfect), day = _day;
            string tomorrow = Dukkan.Tomorrow(day);
            // gün kapanır: ödül bir kez verilir, yarın hazır
            int fromCoins = P.Coins;
            P.Coins += bonus; P.ShopDay = day + 1; P.ShopServed = 0; P.ShopPerfect = 0; App.Save();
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
            var crow = Ui.HStack(card, 12, 0, TextAnchor.MiddleCenter);
            Ui.Icon(crow, Art.Icon("coin"), 70);
            var ct = Ui.Label(crow, Loc.T("shop.day_bonus") + "  +" + bonus, 46, Theme.Ink, TextAnchor.MiddleLeft, true);
            if (tomorrow != null)
            {
                Ui.Label(card, Loc.T("shop.tomorrow"), 40, Theme.InkSoft, TextAnchor.MiddleCenter);
                var trow = Ui.HStack(card, 16, 0, TextAnchor.MiddleCenter);
                var icons = tomorrow == "yellow" ? new[] { Art.Get("dukkan/kova_yellow") }
                    : tomorrow == "mix" ? new[] { Art.Part("top", "orange"), Art.Part("blok", "purple"), Art.Part("top", "green") }
                    : tomorrow == "car" ? new[] { Art.Part("araba", "red"), Art.Part("araba", "blue") }
                    : tomorrow == "glitter" ? new[] { Art.Get("dukkan/sim"), Art.Part("top", "purple") }
                    : new[] { Art.Part("top", "red"), Art.Part("araba", "yellow") };
                foreach (var sp in icons) { var ic = Ui.Icon(trow, sp, 230); Fx.Shimmer(ic); Fx.Breathe(ic.transform, 0.05f, 1.2f); }
                Ui.Label(card, Loc.T("shop.new." + tomorrow), 50, Theme.Ink, TextAnchor.MiddleCenter, true);
            }
            else
            {
                var trow = Ui.HStack(card, 16, 0, TextAnchor.MiddleCenter);
                var next = Art.Get($"musteri/{Dukkan.Customer(day + 1, 0)}_mutlu");
                var ic = Ui.Icon(trow, next, 300); Fx.Breathe(ic.transform, 0.04f, 1.2f);
            }
            // ×2 jeton: reklamsız alanlara bedava, diğerlerine isteğe bağlı ödüllü reklamla
            if (bonus > 0 && (Ads.RewardReady || (Ads.Enabled && Ads.Off)))
            {
                Button dbl = null;
                dbl = Ui.Button(card, Loc.F("shop.double", ("n", bonus)), () =>
                {
                    dbl.interactable = false;
                    void Give()
                    {
                        int f = P.Coins; P.Coins += bonus; App.Save();
                        Fx.Count(_coins, f, P.Coins, 0.6f, Fmt.N); Fx.Count(ct, bonus, bonus * 2, 0.6f, n => Loc.T("shop.day_bonus") + "  +" + n);
                        Audio.Play("coins", 0.9f); Fx.Confetti(App.Nav.Overlay, new Vector2(0, 200), 24); UpgradeNudge();
                        Analytics.Track("shop_double", ("day", day), ("free", Ads.Off));
                        UnityEngine.Object.Destroy(dbl.gameObject);
                    }
                    if (Ads.Off) Give();
                    else Ads.Rewarded("day_double", ok => { if (ok) Give(); else if (dbl != null) dbl.interactable = true; });
                }, Theme.Yellow, Theme.Ink, -1, 130, 50, Art.Icon(Ads.Off ? "coin" : "ad_reward"));
                Fx.Breathe(dbl.transform, 0.05f, 0.9f);
            }
            var go = Ui.Button(card, Loc.T("shop.next_day"), () =>
            {
                Audio.Duck(false); App.Nav.Close(card);
                Ads.Interstitial("day_end", day, () =>
                {
                    if (BreakRules.Due(P)) { BreakRules.StartRest(P, App.Config, App.Now); App.Save(); App.Nav.Show(new BreakScreen()); return; }
                    App.Nav.Show(new ShopScreen());
                });
            }, Theme.Teal, Color.white, -1, 150, 54, Art.Icon("play"));
            go.GetComponentInChildren<Text>().color = Color.white;
            Fx.Breathe(go.transform, 0.04f, 1.1f);
            Ui.Button(card, Loc.T("shop.playroom"), () => { Audio.Duck(false); App.Nav.Close(card); App.Nav.Show(new PlayroomScreen()); }, Theme.Neutral, Theme.Ink, -1, 120, 44, Art.Get("dukkan/oyun_odasi"));
            if (Ads.Enabled && !Ads.Off && day + 1 >= Ads.FirstDayWithAds)
            {
                // ebeveyne küçük bağlantı: reklamsız oyna → ebeveyn kapısı → ebeveyn köşesi (satın alma yalnız orada)
                var na = Ui.Button(card, Loc.T("shop.noads_link"), () => ParentGateModal.Open(App, () => { App.Nav.Close(card); Audio.Duck(false); App.Nav.Show(new ParentScreen()); }),
                    new Color(0, 0, 0, 0), Theme.InkSoft, -1, 60, 30, Art.Icon("key"));
            }
            Fx.Count(_coins, fromCoins, P.Coins, 0.8f, Fmt.N, 0.9f);
        }

        public override void OnClose() { Audio.Duck(false); }
    }

    /// <summary>
    /// Oyun odası: dükkânda yapılan oyuncaklar burada yaşar. Dokun → zıplar, sürükle-bırak → fırlar; toplar seker,
    /// arabalar yuvarlanır. Amaç yok, sadece oyun. Büyük çocuklar için fabrika bulmacalarına geçiş de burada.
    /// </summary>
    public sealed class PlayroomScreen : UiScreen
    {
        public override void Build(RectTransform root)
        {
            float k = App.K, x0 = App.PadX, Hd = App.Height / k;
            var p = App.Profile;
            Audio.Track("music_planlama_loop");
            Ui.Panel(root, "Sky", Theme.SkyLight);
            var floor = Ui.Box(root, "Floor", Theme.Hex("E9C99A")); ((RectTransform)floor.transform).Place(0, (Hd - 150) * k, App.Width, 150 * k);
            var line = Ui.Box(root, "Line", Theme.Wood); ((RectTransform)line.transform).Place(0, (Hd - 154) * k, App.Width, 8 * k);

            var room = Ui.Rect(root, "Room");
            room.anchorMin = room.anchorMax = new Vector2(0, 1); room.pivot = new Vector2(0, 1);
            room.sizeDelta = new Vector2(App.Width, App.Height); room.anchoredPosition = Vector2.zero;

            ToyBody.All.Clear();
            var toys = p.ShopToys.OrderBy(x => x).ToList();
            if (toys.Count == 0)
            {
                var t = Ui.Label(root, Loc.T("shop.playroom_empty"), (int)(20 * k), Theme.InkSoft, TextAnchor.MiddleCenter, true);
                ((RectTransform)t.transform).Place(x0 + 30 * k, 300 * k, 330 * k, 160 * k);
            }
            float floorY = (Hd - 150) * k;
            for (int i = 0; i < toys.Count && i < 30; i++)
            {
                var (shape, color) = Atolye.Split(Dukkan.Base(toys[i]));
                var img = Ui.Image(room, Art.Part(shape, color), 0, 0, toys[i]); img.raycastTarget = true;
                if (Dukkan.Shiny(toys[i])) Fx.Shimmer(img, 1.8f, 0.7f);
                var rt = (RectTransform)img.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0.5f, 0.5f);
                float size = (toys.Count > 14 ? 96 : 124) * k; rt.sizeDelta = new Vector2(size, size);
                rt.anchoredPosition = new Vector2(App.Width * (0.12f + 0.76f * ((i * 37) % 100) / 100f), -(120 * k + (i % 5) * 70 * k));
                var b = img.gameObject.AddComponent<ToyBody>();
                b.Init(room, shape, size * 0.4f, App.Width, floorY, i);
                ToyBody.All.Add(b);
            }

            var head = Ui.HStack(root, 8 * k, 0, TextAnchor.MiddleLeft);
            head.Place(x0 + 12 * k, 12 * k, 390 * k - 24 * k, 50 * k);
            Ui.IconButton(head, Art.Icon("back"), Loc.T("shop.back"), () => App.Nav.Show(new ShopScreen()), 48 * k);
            var title = Ui.Label(head, Loc.T("shop.playroom"), (int)(24 * k), Theme.Ink, TextAnchor.MiddleLeft, true); Ui.Size(title.gameObject, -1, -1, 1);
            Ui.Pill(head, Art.Get("dukkan/sandik"), $"{toys.Count}/{Dukkan.TotalToys}", 112 * k, 40 * k);
            if (toys.Count > 0)
            {
                var hint = Ui.Label(root, Loc.T("shop.playroom_hint"), (int)(16 * k), Theme.InkSoft, TextAnchor.MiddleCenter, true);
                ((RectTransform)hint.transform).Place(x0 + 20 * k, 70 * k, 350 * k, 30 * k);
                if (ShopSaid.Add("playroom")) Speech.Say(Loc.T("shop.playroom_hint"));
            }
        }
        private static readonly HashSet<string> ShopSaid = new HashSet<string>();
        public override bool OnBack() { App.Nav.Show(new ShopScreen()); return true; }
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

        public void Init(RectTransform room, string shape, float radius, float width, float floorY, int note)
        {
            _rt = (RectTransform)transform; _room = room; _r = radius; _w = width; _floorY = floorY; _note = note;
            _bounce = shape == "top" ? 0.78f : shape == "araba" ? 0.25f : 0.35f;
            _roll = shape == "araba" ? 0.995f : shape == "top" ? 0.985f : 0.9f;
            _spin = shape == "top" ? 1f : 0f;
            _v = new Vector2(((note * 53) % 7 - 3) * 60f, 0);
        }

        private void Update()
        {
            if (_held || _rt == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            _v.y -= 2600f * dt;
            var p = _rt.anchoredPosition + _v * dt;
            float ground = -(_floorY - _r);
            if (p.y < ground)
            {
                p.y = ground;
                if (_v.y < -260f) { Audio.Note(_note, Mathf.Clamp01(-_v.y / 2400f) * 0.5f); }
                _v.y = -_v.y * _bounce; if (Mathf.Abs(_v.y) < 90f) _v.y = 0;
                _v.x *= _roll;
            }
            if (p.x < _r) { p.x = _r; _v.x = Mathf.Abs(_v.x) * 0.7f; }
            if (p.x > _w - _r) { p.x = _w - _r; _v.x = -Mathf.Abs(_v.x) * 0.7f; }
            if (p.y > -_r) { p.y = -_r; _v.y = -Mathf.Abs(_v.y) * 0.5f; }
            // oyuncaklar üst üste binmez: yakın olanı yana iter
            foreach (var o in All)
            {
                if (o == this || o == null || o._rt == null) continue;
                var d = p - o._rt.anchoredPosition; float min = _r + o._r, dist = d.magnitude;
                if (dist >= min || dist < 0.01f) continue;
                var nrm = d / dist; float push = (min - dist) * 0.5f;
                p += nrm * push; _v += nrm * push * 18f;
                if (!o._held) o._v -= nrm * push * 18f;
            }
            _rt.anchoredPosition = p;
            if (_spin > 0) _rt.localRotation = Quaternion.Euler(0, 0, -p.x / _r * 57.3f * 0.5f);
        }

        public void OnPointerDown(PointerEventData e)
        {
            // dokunuş: zıpla
            _v = new Vector2(_v.x + ((_note % 2 == 0) ? 120f : -120f), 1500f);
            Audio.Note(_note, 0.6f); Haptic.Tick(); Fx.Pop(transform, 1.2f, 0.25f);
        }
        public void OnBeginDrag(PointerEventData e) { _held = true; _rt.SetAsLastSibling(); _lastPos = _rt.anchoredPosition; }
        public void OnDrag(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_room, e.position, null, out var l)) return;
            float dt = Mathf.Max(Time.unscaledDeltaTime, 0.008f);
            _v = Vector2.Lerp(_v, (l - _lastPos) / dt, 0.5f);
            _lastPos = l; _rt.anchoredPosition = l;
        }
        public void OnEndDrag(PointerEventData e) { _held = false; _v = Vector2.ClampMagnitude(_v, 3200f); }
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
        private static long _lastShown;
        public const int MinGapSec = 150, FirstDayWithAds = 2;

        public static void Interstitial(string placement, int day, Action done)
        {
            bool show = !Off && day >= FirstDayWithAds && Provider.Ready && App.Now - _lastShown >= MinGapSec;
            if (!show) { done(); return; }
            _lastShown = App.Now;
            Analytics.Track("ad_show", ("placement", placement), ("day", day));
            Pause();
            Provider.Show(() => { Resume(); done(); });
        }

        /// <summary>Ödüllü reklam hazır mı (reklamsız alanlarda ödül zaten bedava verilir, düğme gerekmez).</summary>
        public static bool RewardReady => !Off && Provider.RewardReady;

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
