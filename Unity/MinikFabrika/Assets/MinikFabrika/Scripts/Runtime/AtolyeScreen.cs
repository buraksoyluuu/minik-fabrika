using System;
using System.Collections.Generic;
using System.Linq;
using MinikFabrika.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MinikFabrika.Game
{
    /// <summary>Tasarımı çizen yardımcı: gövde (renk tonuyla) + parçalar. Tezgâh, raf, sonuç ve oyun odası aynı çizimi kullanır.</summary>
    public static class DesignView
    {
        /// <summary>Oyuncağın adı: çocuk kendi yazdıysa o (çevrilmez), yoksa seçtiği hazır isim.</summary>
        public static string NameOf(Design d) => d == null ? "" : !string.IsNullOrEmpty(d.Custom) ? d.Custom : Loc.T("atl2.n." + d.Name);
        public static Color Tint(string c) => c switch
        {
            "red" => Theme.Hex("FF5A4E"), "orange" => Theme.Hex("FF9838"), "yellow" => Theme.Hex("FFC531"), "green" => Theme.Hex("3DBE6A"),
            "blue" => Theme.Hex("2F7BF6"), "purple" => Theme.Hex("9B5DE5"), "gold" => Theme.Hex("D9A21B"), "silver" => Theme.Hex("AEB9C6"),
            "pink" => Theme.Hex("FF8FB1"), "turquoise" => Theme.Hex("2CC6C6"), "night" => Theme.Hex("2B3566"), _ => Color.white,
        };
        public static Sprite BodyArt(string body) => Art.Get("atolye/body_" + body);
        public static float PartSize(float size, DesignPart p) => size * 0.42f * p.S;

        /// <summary>Kare bir kök içinde tam tasarım.</summary>
        public static RectTransform Build(Transform parent, Design d, float size, string name = "Design", bool live = false)
        {
            var outer = Ui.Rect(parent, name);
            outer.anchorMin = outer.anchorMax = new Vector2(0.5f, 0.5f); outer.pivot = new Vector2(0.5f, 0.5f); outer.sizeDelta = new Vector2(size, size);
            // 1.6.5: hareket (zıpla/dön/salla/uç) iç katmanda oynar; dış kök yerleşimini çağıran belirler
            var root = Ui.Rect(outer, "Move"); root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f); root.pivot = new Vector2(0.5f, 0.5f); root.sizeDelta = new Vector2(size, size); root.anchoredPosition = Vector2.zero;
            foreach (var p in d.Parts.Where(Behind)) AddPart(root, p, size, live);
            var body = Ui.Image(root, BodyArt(d.Body), size, size, "Body"); body.preserveAspect = true; body.color = Tint(d.Color); body.raycastTarget = false;
            var brt = (RectTransform)body.transform; brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f); brt.anchoredPosition = Vector2.zero;
            Pattern.Apply(body, d.Pat, size);
            foreach (var p in d.Parts.Where(x => !Behind(x))) AddPart(root, p, size, live);
            if (live) MotionLife.Attach(root, d.Mot);
            return outer;
        }
        /// <summary>Mevcut bir görselin (oyun odasındaki oyuncak) üstüne parçaları ekler.</summary>
        public static void Decorate(Transform toy, Design d, float size)
        {
            foreach (var p in d.Parts) AddPart(toy, p, size, true);
        }
        public static bool Behind(DesignPart p) => p.K == "kanat" || p.K == "teker" || p.K == "kulak" || p.K == "kuyruk" || p.K == "pelerin" || p.K == "peri_kanat" || p.K == "dokunac" || p.K == "alev";
        public static Image AddPart(Transform root, DesignPart p, float size, bool live = false)
        {
            float s = PartSize(size, p);
            var img = Ui.Image(root, Art.Get(Tasarim.ArtOf(p.K)), s, s, "Part_" + p.K); img.preserveAspect = true; img.raycastTarget = false;
            if (p.C != null && Tasarim.Paintable(p.K)) img.color = Tint(p.C);
            var rt = (RectTransform)img.transform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(p.X * size * 0.5f, p.Y * size * 0.5f);
            if ((p.K == "kanat" || p.K == "kulak") && p.X > 0) rt.localScale = new Vector3(-1, 1, 1);   // sağdaki kanat/kulak aynalanır
            if (p.K == "peri_kanat" && p.X < 0) rt.localScale = new Vector3(-1, 1, 1);   // peri kanadı dışa açılır
            if (p.K == "kuyruk" && p.X < 0) rt.localScale = new Vector3(-1, 1, 1);   // kuyruk hangi taraftaysa dışarı bakar
            if (live) PartLife.Attach(img, p.K);
            return img;
        }
    }

    /// <summary>Tezgâhtaki parça: sürükle = taşı, dışarı at = sil, dokun = boyalıysa boya / değilse büyüt-küçült.</summary>
    public sealed class BenchPart : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public AtolyeScreen Owner; public int Index; private bool _dragged;
        public void OnPointerClick(PointerEventData e) { if (!_dragged) Owner.TapPart(Index); _dragged = false; }
        public void OnBeginDrag(PointerEventData e) { _dragged = true; Owner.BeginPartDrag(Index); }
        public void OnDrag(PointerEventData e) => Owner.DragPart(Index, e.position, e.pressEventCamera);
        public void OnEndDrag(PointerEventData e) => Owner.EndPartDrag(Index);
    }

    /// <summary>
    /// Serbest Atölye: "Kendi oyuncağını tasarla". Hata yok, süre yok. Gövde seç → parça tak (sürükle/taşı) → boya → Üret!
    /// Makine animasyonu, isim seçimi (yazı yok), raf; tasarım oyun odasında fırlatılabilir oyuncak olur.
    /// </summary>
    public sealed class AtolyeScreen : UiScreen
    {
        private float k, x0, Hd, _benchSize;
        private RectTransform _root, _bench, _design, _partsRow, _colorsRow, _bodyRow, _tabsRow, _fx;
        private Text _coins, _ideaText;
        private Image _benchRing;
        private Design _d = new Design { Body = "top", Color = "yellow" };
        private readonly Stack<Design> _undo = new Stack<Design>();
        private Image _ordColor, _ordPart;
        private string _paint, _tab = "face", _pack;   // _pack: paket parçaları gösteriliyor
        private readonly List<RectTransform> _partViews = new List<RectTransform>();
        private bool _busy;
        private static readonly Dictionary<string, string[]> Tabs = new Dictionary<string, string[]>
        {
            ["face"] = new[] { "goz", "agiz", "burun", "gozluk", "yildiz", "kalp", "kulak" },
            ["hat"] = new[] { "sapka_parti", "anten", "pervane", "sapka_tac", "sapka_fiyonk", "sapka_sihir", "sapka_cicek", "sapka_kep" },
            ["move"] = new[] { "teker", "kanat", "bayrak", "kuyruk" },
        };
        private Profile P => App.Profile;

        public override void Build(RectTransform root)
        {
            k = App.K; x0 = App.PadX; Hd = App.Height / k; _root = root;
            App.Nav.ToastY = 334f / Hd;
            Audio.Track("music_planlama_loop");
            Ui.Panel(root, "Bg", Theme.Hex("FFF1DC"));
            // 1.6.5: haftanın teması: arka planda hafif parçacıklar (kar, yıldız, kabarcık, yaprak) ve haftanın rengi
            string wk = WeekTheme.Of(DateTime.Now);
            var amb = Ui.Rect(root, "Ambient"); amb.Stretch();
            Ambient.Start(amb, wk, k, () => !Closed);
            // ahşap tezgâh zemini
            var wood = Ui.Box(root, "Wood", Theme.Hex("E9C99A")); ((RectTransform)wood.transform).Place(0, (Hd - 300) * k, App.Width, 300 * k);
            var woodLine = Ui.Box(root, "WoodLine", Theme.Wood); ((RectTransform)woodLine.transform).Place(0, (Hd - 302) * k, App.Width, 6 * k);

            // üst bar
            var top = Ui.HStack(root, 10 * k, 0, TextAnchor.MiddleLeft); top.Place(x0 + 12 * k, 10 * k, 366 * k, 48 * k);
            Ui.IconButton(top, Art.Icon("home"), Loc.T("common.back"), () => App.Nav.Show(new HomeScreen()), 46 * k);
            var title = Ui.Label(top, Loc.T("atl2.title"), (int)(26 * k), Theme.Ink, TextAnchor.MiddleLeft, true); Ui.Size(title.gameObject, -1, -1, 1);
            _coins = Ui.Pill(top, Art.Icon("coin"), Fmt.N(P.Coins), 92 * k, 42 * k);
            Ui.IconButton(top, Art.Get("dukkan/sandik"), Loc.T("atl2.shelf"), OpenShelf, 46 * k);

            // Vida'nın fikri
            var idea = Ui.Box(root, "Idea", Theme.A(Color.white, 0.9f), 0, 0, Art.Pill); Ui.InkLine(idea, 3);
            ((RectTransform)idea.transform).Place(x0 + 12 * k, 64 * k, 366 * k, 50 * k);
            var irow = Ui.HStack(idea.transform, 8 * k, 0, TextAnchor.MiddleLeft); irow.Stretch(14 * k, 4 * k, 14 * k, 4 * k);
            _ideaIcon = Ui.Icon(irow, Art.Vida("mutlu"), 40 * k);
            // resimli sipariş (okumayan çocuk): istenen renk + istenen parça
            _ordColor = Ui.Box(irow, "OrdColor", Color.white, 0, 0, Art.Round); Ui.InkLine(_ordColor, 3); Ui.Size(_ordColor.gameObject, 30 * k, 30 * k);
            _ordBody = Ui.Icon(irow, Art.Icon("star"), 34 * k); _ordBody.name = "OrdBody";
            _ordPart = Ui.Icon(irow, Art.Icon("star"), 36 * k); _ordPart.name = "OrdPart";
            _ideaText = Ui.Label(irow, "", (int)(15 * k), Theme.Ink, TextAnchor.MiddleLeft, true); Ui.Size(_ideaText.gameObject, -1, -1, 1);
            _ideaText.resizeTextForBestFit = true; _ideaText.resizeTextMinSize = (int)(10 * k); _ideaText.resizeTextMaxSize = (int)(15 * k); _ideaText.verticalOverflow = VerticalWrapMode.Truncate;
Action sayIdea = () =>
            {
                if (PackOrderLocked() != null) { PreviewPack(PackOrderLocked()); return; }   // paket parçası isteniyor: paketi göster (bir kez ücretsiz dene)
                Speech.Replay(Tasarim.Order(P) != null ? Loc.T("atl2.order_say") : _ideaText.text);
                if (Tasarim.Order(P) != null) { Fx.Pop(_ordColor.transform, 1.5f, 0.4f); Fx.Pop(_ordPart.transform, 1.5f, 0.4f, 0.25f); }
            };
            Ui.Listen(irow, 28 * k, sayIdea);
            idea.gameObject.AddComponent<Button>().onClick.AddListener(() => sayIdea());

            // tezgâh: tasarım burada; boş alana dokununca boya seçiliyse gövde boyanır
            float benchTop = 122, benchBottom = Hd - 312;
            _benchSize = Mathf.Min(330, benchBottom - benchTop) * k;
            _bench = Ui.Rect(root, "Bench"); _bench.anchorMin = _bench.anchorMax = new Vector2(0, 1); _bench.pivot = new Vector2(0.5f, 0.5f);
            _bench.sizeDelta = new Vector2(_benchSize, _benchSize);
            _bench.anchoredPosition = new Vector2(App.Width * 0.5f, -((benchTop + benchBottom) * 0.5f) * k);
            var plate = Ui.Image(_bench, Art.Icon("glow"), _benchSize * 1.25f, _benchSize * 1.25f, "Plate"); plate.color = Theme.A(Color.white, 0.8f); plate.raycastTarget = false;
            _benchRing = Ui.Image(_bench, Art.Ring, _benchSize * 1.08f, _benchSize * 1.08f, "Ring"); _benchRing.color = Theme.A(Theme.Wood, 0.35f); _benchRing.raycastTarget = false;
            _fx = Ui.Rect(root, "Fx"); _fx.Stretch();
            {
                bool got = P.SeenIntros.Contains(WeekTheme.Key(DateTime.Now));
                var wb = Ui.Box(root, "Week", Theme.A(Color.white, 0.92f), 0, 0, Art.Pill); Ui.InkLine(wb, 2);
                ((RectTransform)wb.transform).Place(x0 + 226 * k, 120 * k, 152 * k, 30 * k);
                var wr = Ui.HStack(wb.transform, 5 * k, 0, TextAnchor.MiddleCenter); wr.Stretch(8 * k, 0, 8 * k, 0);
                var wd = Ui.Box(wr, "C", DesignView.Tint(WeekTheme.ColorOf(DateTime.Now)), 0, 0, Art.Round); Ui.InkLine(wd, 2); Ui.Size(wd.gameObject, 18 * k, 18 * k);
                var wl = Ui.Label(wr, Loc.T("week.name." + wk), (int)(12 * k), Theme.Ink, TextAnchor.MiddleLeft, true); Ui.Size(wl.gameObject, -1, -1, 1);
                wl.resizeTextForBestFit = true; wl.resizeTextMinSize = (int)(8 * k); wl.resizeTextMaxSize = (int)(12 * k);
                if (got) Ui.Icon(wr, Art.Icon("check"), 18 * k); else Ui.Icon(wr, Art.Icon("coin"), 16 * k);
                if (!got) Fx.Breathe(wb.transform, 0.04f, 1.3f);
                wb.gameObject.AddComponent<Button>().onClick.AddListener(() => { Audio.Click(); Speech.Replay(Loc.T("week.say." + wk)); Fx.Pop(wb.transform, 1.15f, 0.3f); });
            }

            // alt paneller
            _bodyRow = Ui.HStack(root, 10 * k, 0, TextAnchor.MiddleCenter); _bodyRow.Place(x0 + 12 * k, (Hd - 292) * k, 366 * k, 58 * k);
            _tabsRow = Ui.HStack(root, 8 * k, 0, TextAnchor.MiddleCenter); _tabsRow.Place(x0 + 12 * k, (Hd - 228) * k, 366 * k, 34 * k);
            _partsRow = Ui.HStack(root, 4 * k, 0, TextAnchor.MiddleCenter); _partsRow.Place(x0 + 6 * k, (Hd - 190) * k, 378 * k, 60 * k);
            _colorsRow = Ui.HStack(root, 8 * k, 0, TextAnchor.MiddleCenter); _colorsRow.Place(x0 + 12 * k, (Hd - 124) * k, 366 * k, 48 * k);
            var bottom = Ui.HStack(root, 10 * k, 0, TextAnchor.MiddleCenter); bottom.Place(x0 + 12 * k, (Hd - 68) * k, 366 * k, 58 * k);
            Ui.IconButton(bottom, Art.Icon("undo"), Loc.T("common.undo"), Undo, 54 * k);
            Ui.IconButton(bottom, Art.Icon("trash"), Loc.T("atl2.clear"), () => { if (_d.Parts.Count == 0) return; Snap(); _d.Parts.Clear(); Audio.Play("clear_board"); Speech.Say(Loc.T("atl2.cleared")); Redraw(); }, 54 * k);
            Ui.IconButton(bottom, Art.Icon("gift"), Loc.T("atl2.surprise"), Surprise, 54 * k);
            var make = Ui.Button(bottom, Loc.T("atl2.make"), Make, Theme.Teal, Color.white, -1, 58 * k, (int)(24 * k), Art.Icon("play"));
            make.GetComponentInChildren<Text>().color = Color.white; Ui.Size(make.gameObject, -1, 58 * k, 1);
            Fx.Breathe(make.transform, 0.03f, 1.2f);

            // son tasarım taslağı (yarıda kalmışsa) ya da başlangıç
            if (P.SeenIntros.Contains("atl2.draft") && _draft != null) _d = _draft.Clone();
#if MF_QA
            if (QaTab != null) { _tab = QaTab; QaTab = null; _d.Pat = "yildiz"; _d.Mot = "zipla"; }
#endif
            if (Tasarim.DropImpossibleOrder(P)) App.Save();   // deneme hakkı başka oyuncağa harcandıysa paket siparişi düşer
            RefreshAll();
            Analytics.Track("atelier_open", ("designs", P.Designs.Count));
            bool firstVisit = !P.SeenIntros.Contains("atl2.welcome");
            if (firstVisit) { P.SeenIntros.Add("atl2.welcome"); App.Save(); }
            Fx.To(_bench, 0.5f, Ease.Linear, _ => { }, () =>
            {
                if (Closed) return;
                bool hasOrd = Tasarim.Order(P) != null;
Action ordSay = () =>
                {
                    if (Closed) return;
                    Speech.Say(Loc.T(PackOrderLocked() != null ? "atl2.order_pack_say" : "atl2.order_say"));
                    Fx.Pop(_ordColor.transform, 1.6f, 0.5f); Fx.Pop(_ordPart.transform, 1.6f, 0.5f, 0.3f);
                    if (PackOrderLocked() != null) { var pb2 = _bodyRow.Find("Packs"); if (pb2 != null) Fx.Pop(pb2, 1.35f, 0.6f, 0.6f); }
                };
                if (firstVisit) { Speech.Say(Loc.T("atl2.welcome")); if (hasOrd) Fx.To(_bench, 6.5f, Ease.Linear, _ => { }, ordSay, 0, "ordsay"); }   // ilk giriş: önce karşılama, sonra sipariş
                else if (hasOrd) ordSay();
                else Speech.Say(Loc.T("atl2.tip_start"));
            }, 0, "hello");
        }
        private static Design _draft;
#if MF_QA
        public static string QaTab;
#endif   // oturum içinde atölyeden çıkıp dönünce tasarım kaybolmasın
        public override void OnClose() { _draft = _d.Clone(); P.SeenIntros.Add("atl2.draft"); }

        private void Snap() { _undo.Push(_d.Clone()); if (_undo.Count > 30) { var arr = _undo.ToArray().Take(30).Reverse().ToArray(); _undo.Clear(); foreach (var a in arr) _undo.Push(a); } }
        private void Undo()
        {
            if (_undo.Count == 0) { Audio.Play("ui_locked", 0.5f); return; }
            _d = _undo.Pop(); Audio.Play("undo"); RefreshAll();
        }

        private void RefreshAll() { RefreshIdea(); RefreshBodies(); RefreshTabs(); RefreshParts(); RefreshColors(); Redraw(); _coins.text = Fmt.N(P.Coins); }

        private Image _ideaIcon, _ordBody;
        private void RefreshIdea()
        {
            var ord = Tasarim.Order(P);
            if (ord != null)
            {
                // dükkândan özel sipariş: müşterinin yüzü + istenen renk ve parça
                if (_ideaIcon != null) _ideaIcon.sprite = Art.Get($"musteri/{ord.Value.cust}_mutlu");
                _ideaText.text = Loc.F("atl2.order", ("color", Loc.T("color." + ord.Value.color)), ("part", Loc.T("atl2.p." + ord.Value.part)));
                if (_ordColor != null) { _ordColor.gameObject.SetActive(true); _ordColor.color = DesignView.Tint(ord.Value.color); _ordPart.gameObject.SetActive(true); _ordPart.sprite = Art.Get(Tasarim.ArtOf(ord.Value.part)); _ordBody.gameObject.SetActive(false); }
                IdeaChecks();
                return;
            }
            if (_ideaIcon != null) _ideaIcon.sprite = Art.Vida("mutlu");
            var idea = Tasarim.Idea(P, DateTime.Now);
            bool done = P.SeenIntros.Contains("atl2.idea:" + DateTime.Now.ToString("yyyy-MM-dd"));
            // 1.6.5: fikir de resimli: renk + gövde + parça; tutanlar tiklenir (kayıtta çocuk fikirden habersiz başka şey yaptı)
            if (_ordColor != null)
            {
                _ordColor.gameObject.SetActive(!done); _ordPart.gameObject.SetActive(!done); _ordBody.gameObject.SetActive(!done);
                if (!done)
                {
                    _ordColor.color = DesignView.Tint(idea.color);
                    _ordBody.sprite = DesignView.BodyArt(idea.body); _ordBody.preserveAspect = true; _ordBody.color = Theme.A(Theme.Ink, 0.55f);
                    _ordPart.sprite = Art.Get(Tasarim.ArtOf(idea.part)); _ordPart.color = Color.white;
                }
            }
            _ideaText.text = done ? Loc.T("atl2.idea_done")
                : Loc.F("atl2.idea", ("color", Loc.T("color." + idea.color)), ("body", Loc.T("atl2.body." + idea.body)), ("part", Loc.T("atl2.p." + idea.part)));
            if (!done) IdeaChecks();
        }

        private void Clear(RectTransform r) { foreach (Transform c in r) UnityEngine.Object.Destroy(c.gameObject); }

        private void RefreshBodies()
        {
            Clear(_bodyRow);
            foreach (var b in Tasarim.Bodies)
            {
                bool open = Tasarim.BodyOpen(P, b), sel = _d.Body == b;
                var bg = Ui.Box(_bodyRow, "Body_" + b, sel ? Theme.Yellow : Theme.A(Color.white, 0.85f), 0, 0, Art.Round); Ui.InkLine(bg, sel ? 4 : 2);
                Ui.Size(bg.gameObject, 64 * k, 56 * k);
                var ic = Ui.Image(bg.transform, DesignView.BodyArt(b), 44 * k, 44 * k); ic.preserveAspect = true; ic.raycastTarget = false;
                ic.color = open ? DesignView.Tint(sel ? _d.Color : "none") : Theme.A(Color.white, 0.35f);
                if (!open) { var l = Ui.Image(bg.transform, Art.Icon("lock"), 22 * k, 22 * k); ((RectTransform)l.transform).anchoredPosition = new Vector2(24 * k, 16 * k); l.raycastTarget = false; }
                string bb = b;
                bg.gameObject.AddComponent<Button>().onClick.AddListener(() =>
                {
                    if (!Tasarim.BodyOpen(P, bb)) { Audio.Play("ui_locked"); var msg = Loc.T(bb == "govde" ? "atl2.lock_govde" : "atl2.lock_vagon"); App.Nav.Toast(msg); Speech.Say(msg); return; }
                    if (_d.Body == bb) return;
                    Snap(); _d.Body = bb; Speech.Say(Loc.T("atl2.sb." + bb)); Audio.Play("piece_place"); Haptic.Light(); RefreshBodies(); Redraw(); Fx.Pop(_design, 1.15f, 0.3f);
                });
            }
            // tema paketleri: tek düğme (seçili paket gövdesi varsa onu gösterir)
            var packBody = Tasarim.PackOfBody(_d.Body) != null ? _d.Body : null;
            var pb = Ui.Box(_bodyRow, "Packs", packBody != null ? Theme.Yellow : Theme.Hex("E9E1FF"), 0, 0, Art.Round); Ui.InkLine(pb, packBody != null ? 4 : 3);
            Ui.Size(pb.gameObject, 64 * k, 56 * k);
            var pic = Ui.Image(pb.transform, packBody != null ? DesignView.BodyArt(packBody) : Art.Get("atolye/body_dino"), 40 * k, 40 * k); pic.preserveAspect = true; pic.raycastTarget = false;
            pic.color = DesignView.Tint(packBody != null ? _d.Color : "green");
            var sp = Ui.Image(pb.transform, Art.Icon("sparkle"), 22 * k, 22 * k); sp.raycastTarget = false; ((RectTransform)sp.transform).anchoredPosition = new Vector2(22 * k, 18 * k);
            string lockedPack = PackOrderLocked();
            if (lockedPack != null) { pb.color = Theme.Yellow; Fx.Breathe(pb.transform, 0.1f, 0.7f); }   // sipariş bu paketten parça istiyor
            else if (packBody == null && P.Packs.Count == 0) Fx.Breathe(pb.transform, 0.05f, 1.4f);
            pb.gameObject.AddComponent<Button>().onClick.AddListener(() => { var lp = PackOrderLocked(); if (lp != null) { Audio.Play("ui_open"); PreviewPack(lp); } else OpenPacks(); });
        }

#if MF_QA
        public void QaPacks() => OpenPacks();
        /// <summary>QA / mağaza görseli: tohumla üretilmiş hazır bir tasarım tezgâhta durur.</summary>
        public void QaDesign(int seed) { _d = Tasarim.Surprise(P, new System.Random(seed)); RefreshAll(); }
        public void QaMake() { if (_d.Parts.Count == 0) _d.Parts.Add(new DesignPart { K = "goz", Y = 0.1f }); _orderWarned = true; Redraw(); Make(); }
        public void QaShowOff() => ShowOff(new Design { Body = "top", Color = "blue", Custom = NameInput.QaName ?? "" });
        public void QaPreview(string id) => PreviewPack(id);
        public void QaBuy(string id) => PackBuyCard(id);
        public void QaUse(string id) => UsePack(id);
#endif
        // ---------------- tema paketleri ----------------
        private void OpenPacks()
        {
            Audio.Play("ui_open"); Analytics.Track("pack_list");
            var card = App.Nav.Modal(true);
            Ui.Label(card, Loc.T("atl2.packs"), 54, Theme.Ink, TextAnchor.MiddleCenter, true);
            var grid = Ui.VStack(card, 16, 0, TextAnchor.UpperCenter);
            for (int r = 0; r < 2; r++)
            {
                var row = Ui.HStack(grid, 16, 0, TextAnchor.MiddleCenter);
                for (int c = 0; c < 2; c++)
                {
                    var pk = Tasarim.Packs[r * 2 + c]; string id = pk.id; bool own = Tasarim.PackOwned(P, id);
                    var cell = Ui.Box(row, "Pack_" + id, own ? Theme.Hex("DDF5EE") : Theme.Hex("F3ECFF"), 0, 0, Art.Round); Ui.InkLine(cell, 3);
                    Ui.Size(cell.gameObject, 330, 330);
                    var v = DesignView.Build(cell.transform, Tasarim.PackPreview(id), 200, "V", true); v.anchoredPosition = new Vector2(0, 40);
                    foreach (var g in v.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
                    var nl = Ui.Label(cell.transform, Loc.T("atl2.pack." + id), 34, Theme.Ink, TextAnchor.MiddleCenter, true);
                    var nrt = (RectTransform)nl.transform; nrt.anchorMin = new Vector2(0, 0); nrt.anchorMax = new Vector2(1, 0); nrt.pivot = new Vector2(0.5f, 0); nrt.sizeDelta = new Vector2(-16, 60); nrt.anchoredPosition = new Vector2(0, 10);
                    nl.resizeTextForBestFit = true; nl.resizeTextMinSize = 20; nl.resizeTextMaxSize = 34;
                    var badge = Ui.Image(cell.transform, Art.Icon(own ? "check" : "lock"), 56, 56, "Badge"); badge.raycastTarget = false;
                    var brt = (RectTransform)badge.transform; brt.anchorMin = brt.anchorMax = new Vector2(1, 1); brt.anchoredPosition = new Vector2(-36, -36);
                    cell.gameObject.AddComponent<Button>().onClick.AddListener(() =>
                    {
                        Audio.Click();
                        if (Tasarim.PackOwned(P, id)) { App.Nav.Close(card); UsePack(id); }
                        else { App.Nav.Close(card); PreviewPack(id); }
                    });
                }
            }
            Ui.Button(card, Loc.T("common.ok"), () => App.Nav.Close(card), Theme.Neutral, Theme.Ink, -1, 110, 40);
            Speech.Say(Loc.T("atl2.packs_say"));
        }

        /// <summary>Sahip olunan paket: gövdesi tezgâha gelir, parça sırası paketin parçalarını gösterir.</summary>
        private void UsePack(string id)
        {
            var pk = Tasarim.Packs.First(x => x.id == id);
            _pack = id;
            if (_d.Body != pk.body) { Snap(); _d.Body = pk.body; }
            Audio.Play("piece_place"); Haptic.Light();
            Speech.Say(Loc.T("atl2.sb." + pk.body));
            RefreshBodies(); RefreshTabs(); RefreshParts(); Redraw(); Fx.Pop(_design, 1.15f, 0.3f);
            Analytics.Track("pack_use", ("pack", id));
        }

        /// <summary>"Bir büyüğüne göster": oyuncak tam ekranda, ışıltılar; dokununca kapanır.</summary>
        private void ShowOff(Design d)
        {
            var ov = Ui.Rect(App.Nav.Overlay, "ShowOff"); ov.Stretch();
            var bg = ov.gameObject.AddComponent<Image>(); bg.color = Theme.Hex("2B2350");
            var big = DesignView.Build(ov, d, 300 * k, "Big", true); big.anchoredPosition = new Vector2(0, 60 * k);
            Fx.Breathe(big, 0.05f, 1.2f);
            var nm = Ui.Label(ov, DesignView.NameOf(d), (int)(34 * k), Color.white, TextAnchor.MiddleCenter, true);
            var nrt = (RectTransform)nm.transform; nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 0.5f); nrt.sizeDelta = new Vector2(360 * k, 60 * k); nrt.anchoredPosition = new Vector2(0, -130 * k);
            var by = Ui.Label(ov, Loc.T("atl2.show_by"), (int)(18 * k), Theme.Hex("FFD86B"), TextAnchor.MiddleCenter, true);
            var brt = (RectTransform)by.transform; brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f); brt.sizeDelta = new Vector2(360 * k, 40 * k); brt.anchoredPosition = new Vector2(0, -175 * k);
            for (int i = 0; i < 7; i++)
            {
                // ışıltılar oyuncağın üst yarısında (isim yazısının üstüne binmesin)
                var sp = Ui.Image(ov, Art.Icon("sparkle"), 26 * k, 26 * k); sp.raycastTarget = false;
                float a = Mathf.PI * (-0.15f + 1.3f * i / 6f); ((RectTransform)sp.transform).anchoredPosition = new Vector2(Mathf.Cos(a) * 175 * k, 70 * k + Mathf.Sin(a) * 175 * k);
                Fx.Breathe(sp.transform, 0.3f, 0.6f + i * 0.07f);
            }
            var brand = Ui.Label(ov, Loc.T("atl2.show_brand"), (int)(13 * k), Theme.A(Color.white, 0.7f), TextAnchor.MiddleCenter, true);
            var bdr = (RectTransform)brand.transform; bdr.anchorMin = bdr.anchorMax = new Vector2(0.5f, 0.5f); bdr.sizeDelta = new Vector2(360 * k, 30 * k); bdr.anchoredPosition = new Vector2(0, -210 * k);
            Fx.Confetti(App.Nav.Overlay, new Vector2(0, 300), 40); Audio.Play("set_complete");
            Speech.Say(Loc.T("atl2.show_say")); Analytics.Track("show_grownup");
            // düğmeler: Kapat (belirgin) + Paylaş (ebeveyn kapısının arkasında; telefonun kendi paylaşma menüsü)
            var btns = Ui.HStack(ov, 10 * k, 0, TextAnchor.MiddleCenter); btns.name = "Buttons";
            btns.anchorMin = btns.anchorMax = new Vector2(0.5f, 0); btns.pivot = new Vector2(0.5f, 0); btns.sizeDelta = new Vector2(350 * k, 56 * k); btns.anchoredPosition = new Vector2(0, 40 * k);
            Ui.Button(btns, Loc.T("common.ok"), () => { Audio.Click(); UnityEngine.Object.Destroy(ov.gameObject); }, Theme.Yellow, Theme.Ink, 165 * k, 56 * k, (int)(20 * k));
            if (Share.Supported)
            {
                var sb = Ui.Button(btns, Loc.T("atl2.share"), () => ParentGateModal.Open(App, () =>
                {
                    Analytics.Track("share_toy");
                    // paylaşılan resimde: düğmeler yok, alt yazı "Minik Fabrika'da ben yaptım"
                    btns.gameObject.SetActive(false); brand.gameObject.SetActive(false);
                    var was = by.text; by.text = Loc.T("atl2.show_brand");
                    Share.Screen(App, Loc.T("atl2.share_text"), () => { if (btns == null) return; btns.gameObject.SetActive(true); brand.gameObject.SetActive(true); by.text = was; });
                }), Theme.Teal, Color.white, 165 * k, 56 * k, (int)(20 * k), Art.Icon("key"));
                sb.GetComponentInChildren<Text>().color = Color.white;
            }
        }

        /// <summary>Kilitli paket: çocuk canlı ön izlemeyi görür; satın alma yalnız ebeveyn kapısının arkasında.</summary>
        private void PreviewPack(string id)
        {
            Analytics.Track("pack_preview", ("pack", id));
            var card = App.Nav.Modal(true);
            var stage = Ui.Rect(card, "Stage"); Ui.Size(stage.gameObject, 520, 520);
            var glow = Ui.Image(stage, Art.Icon("glow"), 560, 560, "Glow"); glow.raycastTarget = false; glow.color = Theme.A(Theme.Yellow, 0.6f);
            var grt = (RectTransform)glow.transform; grt.anchorMin = grt.anchorMax = new Vector2(0.5f, 0.5f); grt.anchoredPosition = Vector2.zero;
            var v = DesignView.Build(stage, Tasarim.PackPreview(id), 420, "V", true);
            PartLife.BoostAll(v, 99f);
            Fx.PopIn(v, 0.45f);
            Fx.To(v, 30f, Ease.Linear, t => { if (v != null) { v.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 60f) * 5f); v.anchoredPosition = new Vector2(0, Mathf.Abs(Mathf.Sin(t * 45f)) * 14f); } }, null, 0, "pdance");
            var row = Ui.HStack(card, 12, 0, TextAnchor.MiddleCenter);
            foreach (var key in Tasarim.Packs.First(x => x.id == id).parts)
            {
                var ic = Ui.Icon(row, Art.Get(Tasarim.ArtOf(key)), 96, Tasarim.Paintable(key) ? DesignView.Tint("yellow") : (Color?)null);
                Fx.Breathe(ic.transform, 0.06f, 1.1f);
            }
            Ui.Label(card, Loc.T("atl2.pack." + id), 52, Theme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Label(card, Loc.T("atl2.pack_say"), 36, Theme.InkSoft, TextAnchor.MiddleCenter, true);
            Speech.Say(Loc.T("atl2.pack_say"));
            Audio.Play("rare");
            // tadımlık: her paket bir kez ücretsiz denenir, o tasarım çocukta kalır (merak; satın alma baskısı yok)
            if (Bag.CanTry(P, id))
            {
                var tb = Ui.Button(card, Loc.T("atl2.trial"), () =>
                {
                    App.Nav.Close(card);
                    if (!Bag.StartTrial(P, id)) return;
                    App.Save(); Analytics.Track("pack_trial", ("pack", id));
                    UsePack(id); Fx.Confetti(App.Nav.Overlay, new Vector2(0, 200), 24);
                    var tm = Loc.T("atl2.trial_say"); App.Nav.Toast(tm, 3f); Speech.Say(tm);
                }, Theme.Teal, Color.white, -1, 120, 44, Art.Icon("sparkle"));
                tb.GetComponentInChildren<Text>().color = Color.white; Fx.Breathe(tb.transform, 0.04f, 1f);
            }
            bool wished = P.Wishes.Contains("pack:" + id);
            Button wb = null;
            wb = Ui.Button(card, Loc.T(wished ? "wish.added" : "wish.add"), () =>
            {
                if (!P.Wishes.Add("pack:" + id)) return;
                App.Save(); Audio.Play("rare"); Haptic.Success();
                wb.GetComponentInChildren<Text>().text = Loc.T("wish.added"); Speech.Say(Loc.T("wish.added_say"));
                Analytics.Track("wish_add", ("item", "pack:" + id));
            }, Theme.Hex("E9E1FF"), Theme.Ink, -1, 120, 44, Art.Icon("star"));
            var show = Ui.Button(card, Loc.T("atl2.pack_parent"), () => { App.Nav.Close(card); ParentGateModal.Open(App, () => PackBuyCard(id)); }, Theme.Yellow, Theme.Ink, -1, 130, 46, Art.Icon("key"));
            Fx.Breathe(show.transform, 0.04f, 1.1f);
            Ui.Button(card, Loc.T("atl2.no"), () => App.Nav.Close(card), Theme.Neutral, Theme.Ink, -1, 110, 40);
        }

        /// <summary>Deneme paketiyle oyuncak yapıldı: "Bu paketi sevdin mi?" (paket başına bir kez; "Vazgeç" hiçbir şeyi değiştirmez).</summary>
        private void WishAsk(string id)
        {
            var card = App.Nav.Modal(true);
            var stage = Ui.Rect(card, "Stage"); Ui.Size(stage.gameObject, 360, 360);
            var v = DesignView.Build(stage, Tasarim.PackPreview(id), 300, "V", true); Fx.Breathe(v, 0.05f, 1.1f);
            Ui.Label(card, Loc.T("atl2.pack." + id), 50, Theme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Label(card, Loc.T("wish.ask"), 38, Theme.InkSoft, TextAnchor.MiddleCenter, true);
            Speech.Say(Loc.T("wish.ask"));
            Analytics.Track("wish_ask", ("item", "pack:" + id));
            var wb = Ui.Button(card, Loc.T("wish.add"), () =>
            {
                App.Nav.Close(card);
                if (!P.Wishes.Add("pack:" + id)) return;
                App.Save(); Audio.Play("rare"); Haptic.Success(); Speech.Say(Loc.T("wish.added_say"));
                Analytics.Track("wish_add", ("item", "pack:" + id), ("from", "trial"));
            }, Theme.Yellow, Theme.Ink, -1, 130, 46, Art.Icon("star"));
            Ui.Button(card, Loc.T("atl2.no"), () => App.Nav.Close(card), Theme.Neutral, Theme.Ink, -1, 110, 40);
        }
#if MF_QA
        public void QaWishAsk(string id) => WishAsk(id);
#endif

        /// <summary>Ebeveyn kartı: net fiyat, tek paket ya da "Hepsi + reklamsız", geri yükle.</summary>
        private void PackBuyCard(string id) => PackOffer.Open(App, id, () => { Speech.Say(Loc.T("atl2.pack_new_say")); RefreshBodies(); UsePack(id); _coins.text = Fmt.N(P.Coins); });

        private void RefreshTabs()
        {
            Clear(_tabsRow);
            foreach (var t in new[] { "face", "hat", "move", "style" })   // 1.6.5: "Süs" sekmesi: desen + canlanma hareketi
            {
                bool sel = _pack == null && _tab == t; string tt = t;
                var b = Ui.Button(_tabsRow, Loc.T("atl2.tab." + t), () => { _tab = tt; _pack = null; Audio.Click(); Speech.Say(Loc.T("atl2.st." + tt)); RefreshTabs(); RefreshParts(); },
                    sel ? Theme.Ink : Theme.A(Color.white, 0.85f), sel ? Color.white : Theme.Ink, 84 * k, 32 * k, (int)(14 * k));
                if (tt == "style" && !P.SeenIntros.Contains("atl2.style_seen") && !sel) Fx.Breathe(b.transform, 0.08f, 0.8f);
                if (sel) b.GetComponentInChildren<Text>().color = Color.white;
                if (!sel && OrderTab() == tt) Fx.Breathe(b.transform, 0.08f, 0.7f);   // sipariş parçası bu sekmede
            }
        }

        /// <summary>Sipariş bir tema paketinden parça istiyor ve paket henüz kullanılamıyorsa (alınmadı, deneme başlamadı) o paket.</summary>
        private string PackOrderLocked() { var pk = Tasarim.OrderPack(P); return pk != null && !Tasarim.PackOwned(P, pk) ? pk : null; }
        /// <summary>Açık siparişin hâlâ eksik parçası (yoksa null).</summary>
        private string OrderPartMissing() { var o = Tasarim.Order(P); return o != null && !_d.Parts.Any(x => x.K == o.Value.part) ? o.Value.part : null; }
        private string OrderTab() { var part = OrderPartMissing(); return part == null ? null : Tabs.FirstOrDefault(t => t.Value.Contains(part)).Key; }
        private string OrderColorMissing() { var o = Tasarim.Order(P); return o != null && _d.Color != o.Value.color ? o.Value.color : null; }

        private void RefreshParts()
        {
            Clear(_partsRow);
            if (_pack == null && _tab == "style") { RefreshStyle(); return; }
            foreach (var key in _pack != null ? Tasarim.Packs.First(x => x.id == _pack).parts : Tabs[_tab])
            {
                bool open = Tasarim.PartOpen(P, key); string kk = key;
                var bg = Ui.Box(_partsRow, "Pick_" + key, Theme.A(Color.white, 0.92f), 0, 0, Art.Round); Ui.InkLine(bg, 2);
                Ui.Size(bg.gameObject, 40 * k, 56 * k);
                var ic = Ui.Image(bg.transform, Art.Get(Tasarim.ArtOf(key)), 36 * k, 36 * k); ic.preserveAspect = true; ic.raycastTarget = false;
                ((RectTransform)ic.transform).anchoredPosition = new Vector2(0, open ? 0 : 6 * k);
                if (Tasarim.Paintable(key)) ic.color = DesignView.Tint("yellow");
                if (!open && !Kasaba.PartGateOpen(P, key))
                {
                    // kasaba büyüyünce gelir: kilit + kasaba seviyesi
                    ic.color = Theme.A(ic.color, 0.3f);
                    var l = Ui.Image(bg.transform, Art.Icon("lock"), 18 * k, 18 * k); l.raycastTarget = false; ((RectTransform)l.transform).anchoredPosition = new Vector2(0, -17 * k);
                }
                else if (!open)
                {
                    ic.color = Theme.A(ic.color, 0.45f);
                    var c = Ui.Label(bg.transform, Tasarim.CostOf(key).ToString(), (int)(12 * k), Theme.YellowDark, TextAnchor.LowerCenter, true);
                    var crt = (RectTransform)c.transform; crt.Stretch(0, 0, 0, 2 * k);
                }
                else if (Kasaba.PartGate(key) > 0 && !P.SeenIntros.Contains("atl2.newpart:" + key))
                {
                    Fx.Breathe(bg.transform, 0.08f, 0.7f);   // kasabadan yeni geldi: ilk takılana kadar nabız
                }
                if (open && kk == OrderPartMissing()) { Fx.Breathe(bg.transform, 0.12f, 0.6f); bg.color = Theme.Yellow; }   // siparişin istediği parça parlar
                bg.gameObject.AddComponent<Button>().onClick.AddListener(() => PickPart(kk));
            }
        }

        /// <summary>Süs sekmesi: 4 desen (yok + nokta/çizgi/yıldız/kalp) ve 4 hareket. Hepsi ücretsiz, gövde rengiyle uyumlu (beyaz desen).</summary>
        private void RefreshStyle()
        {
            if (P.SeenIntros.Add("atl2.style_seen")) App.Save();
            foreach (var pat in Pattern.All)
            {
                string pp = pat; bool sel = _d.Pat == pat;
                var bg = Ui.Box(_partsRow, "Pat_" + (pat == "" ? "none" : pat), sel ? Theme.Yellow : Theme.A(Color.white, 0.92f), 0, 0, Art.Round); Ui.InkLine(bg, sel ? 3 : 2);
                Ui.Size(bg.gameObject, 36 * k, 56 * k);
                var mini = Ui.Image(bg.transform, DesignView.BodyArt(_d.Body), 30 * k, 30 * k, "Body"); mini.preserveAspect = true; mini.color = DesignView.Tint(_d.Color); mini.raycastTarget = false;
                Pattern.Apply(mini, pat, 30 * k);
                bg.gameObject.AddComponent<Button>().onClick.AddListener(() => { Snap(); _d.Pat = pp; Audio.Play("paint", 0.7f); Haptic.Light(); RefreshParts(); Redraw(); Fx.Pop(_design, 1.1f, 0.25f); });
            }
            var gap = Ui.Rect(_partsRow, "Gap"); Ui.Size(gap.gameObject, 2 * k, 10);
            foreach (var (mot, icon) in new[] { ("zipla", "arrow"), ("don", "undo"), ("salla", "sparkle"), ("ucus", "star") })
            {
                string mm = mot; bool sel = _d.Mot == mot;
                var bg = Ui.Box(_partsRow, "Mot_" + mot, sel ? Theme.Teal : Theme.A(Color.white, 0.92f), 0, 0, Art.Round); Ui.InkLine(bg, sel ? 3 : 2);
                Ui.Size(bg.gameObject, 36 * k, 56 * k);
                var ic = Ui.Image(bg.transform, Art.Icon(icon), 28 * k, 28 * k); ic.preserveAspect = true; ic.raycastTarget = false; ic.color = sel ? Color.white : Theme.Ink;
                MotionLife.Attach((RectTransform)ic.transform, mot);
                bg.gameObject.AddComponent<Button>().onClick.AddListener(() =>
                {
                    Snap(); _d.Mot = _d.Mot == mm ? "" : mm; Audio.Play("star_2", 0.6f); Haptic.Light();
                    if (_d.Mot != "") Speech.Say(Loc.T("atl2.mot." + mm));
                    RefreshParts(); Redraw();
                });
            }
        }

        /// <summary>Sipariş/fikir resimlerinde tik: tutan şey yeşil tik alır (çocuk neyin eksik olduğunu görür).</summary>
        private void IdeaChecks()
        {
            if (_ordColor == null || !_ordColor.gameObject.activeSelf) return;
            var ord = Tasarim.Order(P);
            bool cOk, pOk;
            if (ord != null) { cOk = _d.Color == ord.Value.color; pOk = _d.Parts.Any(x => x.K == ord.Value.part); }
            else { var idea = Tasarim.Idea(P, DateTime.Now); cOk = _d.Color == idea.color; pOk = _d.Parts.Any(x => x.K == idea.part); }
            Tick(_ordColor.transform, cOk); Tick(_ordPart.transform, pOk);
            if (_ordBody != null && _ordBody.gameObject.activeSelf) Tick(_ordBody.transform, _d.Body == Tasarim.Idea(P, DateTime.Now).body);
        }
        private void Tick(Transform t, bool on)
        {
            var ok = t.Find("Ok");
            if (on && ok == null)
            {
                var im = Ui.Image(t, Art.Icon("check"), 20 * k, 20 * k, "Ok"); im.raycastTarget = false;
                var r = (RectTransform)im.transform; r.anchorMin = r.anchorMax = new Vector2(1, 0); r.anchoredPosition = new Vector2(-2 * k, 4 * k);
                Fx.PopIn(r, 0.3f); Audio.Play("star_1", 0.4f);
            }
            else if (!on && ok != null) UnityEngine.Object.Destroy(ok.gameObject);
        }

        private void RefreshColors()
        {
            Clear(_colorsRow);
            // oyun odası puanıyla açılan özel boyalar (altın, gümüş) satırın sonuna eklenir
            var specials = Bag.SpecialPaints.Select(x => x.color).Where(c => Bag.PaintOpen(P, c)).ToList();
            bool cycle = specials.Count > 2;   // 3+ özel boya: tek düğme, dokundukça sıradaki renge geçer
            if (cycle && (_special == null || !specials.Contains(_special))) _special = specials[specials.Count - 1];
            if (cycle && _paint != null && specials.Contains(_paint)) _special = _paint;
            var paints = Tasarim.Colors.Concat(cycle ? new[] { _special } : specials.ToArray()).ToList();
            float ds = paints.Count > 8 ? 34 : paints.Count > 7 ? 36 : 40;
            foreach (var c in paints)
            {
                bool sel = _paint == c; string cc = c; bool spc = specials.Contains(c);
                var dot = Ui.Box(_colorsRow, "Paint_" + c, DesignView.Tint(c), 0, 0, Art.Round); Ui.InkLine(dot, sel ? 5 : 3);
                Ui.Size(dot.gameObject, (sel ? ds + 8 : ds) * k, (sel ? ds + 8 : ds) * k);
                if (spc) { var sp = Ui.Image(dot.transform, Art.Icon("sparkle"), ds * 0.6f * k, ds * 0.6f * k); sp.raycastTarget = false; Fx.Shimmer(dot); }
                if (spc && cycle)
                {
                    // kaç parlak boya olduğunu gösteren küçük noktalar (dokundukça sıradaki)
                    var dots = Ui.HStack(dot.transform, 2 * k, 0, TextAnchor.MiddleCenter); dots.anchorMin = new Vector2(0, 0); dots.anchorMax = new Vector2(1, 0); dots.pivot = new Vector2(0.5f, 1); dots.sizeDelta = new Vector2(0, 6 * k); dots.anchoredPosition = new Vector2(0, -2 * k);
                    foreach (var sc in specials) { var pd = Ui.Box(dots, "D", sc == c ? Theme.Ink : DesignView.Tint(sc), 0, 0, Art.Round); Ui.Size(pd.gameObject, 5 * k, 5 * k); pd.raycastTarget = false; }
                }
                if (sel) { var br = Ui.Image(dot.transform, Art.Icon("palette"), 24 * k, 24 * k); br.raycastTarget = false; Fx.Breathe(dot.transform, 0.06f, 0.8f); }
                else if (c == OrderColorMissing()) { Fx.Breathe(dot.transform, 0.14f, 0.6f); Ui.InkLine(dot, 6); }   // siparişin istediği renk
                dot.gameObject.AddComponent<Button>().onClick.AddListener(() =>
                {
                    if (spc && cycle && _paint == cc) { _special = specials[(specials.IndexOf(cc) + 1) % specials.Count]; _paint = _special; }   // seçiliyken dokun: sıradaki parlak boya
                    else _paint = _paint == cc ? null : cc;
                    Audio.Play(_paint == null ? "ui_back" : "painter", 0.6f); Haptic.Tick();
                    if (_paint != null && !_paintSaid) { _paintSaid = true; Speech.Say(Loc.T("atl2.tip_paint")); App.Nav.Toast(Loc.T("atl2.tip_paint"), 2.4f); }
                    else if (_paint != null) Speech.Say(Loc.T("atl2.sc." + _paint));   // renk adı
                    RefreshColors();
                });
            }
        }
        private bool _paintSaid, _orderWarned; private string _special;

        private void PickPart(string key)
        {
            if (!Kasaba.PartGateOpen(P, key))
            {
                Audio.Play("ui_locked"); var tm = Loc.T("town.part_gate." + key); App.Nav.Toast(tm, 3f); Speech.Say(tm); return;
            }
            if (!Tasarim.PartOpen(P, key))
            {
                int cost = Tasarim.CostOf(key);
                if (P.Coins < cost)
                {
                    CoinHelp.Open(App, cost - P.Coins, Art.Get(Tasarim.ArtOf(key)), () => { if (Closed) return; _coins.text = Fmt.N(P.Coins); RefreshParts(); });
                    return;
                }
                var card = App.Nav.Modal(true);
                Ui.Icon(card, Art.Get(Tasarim.ArtOf(key)), 160);
                Ui.Label(card, Loc.F("atl2.buy_q", ("n", cost)), 44, Theme.Ink, TextAnchor.MiddleCenter, true);
                var ok = Ui.Button(card, Loc.F("atl2.buy", ("n", cost)), () =>
                {
                    App.Nav.Close(card);
                    if (Tasarim.Buy(P, key)) { App.Save(); Audio.Play("purchase_ok"); Analytics.Track("atelier_buy", ("part", key)); RefreshParts(); _coins.text = Fmt.N(P.Coins); AddPart(key); }
                }, Theme.Yellow, Theme.Ink, -1, 130, 48, Art.Icon("coin"));
                Ui.Button(card, Loc.T("atl2.no"), () => App.Nav.Close(card), Theme.Neutral, Theme.Ink, -1, 110, 40);
                return;
            }
            AddPart(key);
        }

        private void AddPart(string key)
        {
            if (_d.Parts.Count >= Tasarim.MaxPartsFor(P)) { Audio.Play("ui_locked"); App.Nav.Toast(Loc.T("atl2.full")); return; }
            Snap();
            // akıllı ilk yer: gözler ortada üstte, ağız altta, şapka/anten tepede, teker/kanat yanlarda (ikinci kez basınca karşı taraf)
            int same = _d.Parts.Count(x => x.K == key);
            var p = new DesignPart { K = key };
            switch (key)
            {
                case "goz": p.X = 0; p.Y = 0.18f; p.S = 0.9f; break;
                case "agiz": p.X = 0; p.Y = -0.3f; p.S = 0.6f; break;
                case "burun": p.X = 0; p.Y = -0.05f; p.S = 0.4f; break;
                case "teker": p.X = same % 2 == 0 ? -0.5f : 0.5f; p.Y = Tasarim.WheelY(_d.Body); p.S = 0.75f; break;
                case "kanat": p.X = same % 2 == 0 ? -0.85f : 0.85f; p.Y = 0.1f; break;
                case "bayrak": p.X = 0.6f; p.Y = 0.75f; p.S = 0.8f; break;
                case "gozluk": p.X = 0; p.Y = 0.18f; p.S = 1f; break;
                case "kulak": p.X = same % 2 == 0 ? -0.62f : 0.62f; p.Y = 0.78f; p.S = 0.62f; break;
                case "kuyruk": p.X = 0.92f; p.Y = -0.35f; p.S = 0.8f; break;
                // tema paketleri
                case "dikenler": p.X = 0; p.Y = 0.85f; p.S = 1f; break;
                case "yumurta": p.X = -0.75f; p.Y = -0.6f; p.S = 0.55f; break;
                case "kemik": p.X = 0.7f; p.Y = -0.6f; p.S = 0.55f; break;
                case "yaprak": p.X = 0.7f; p.Y = 0.6f; p.S = 0.6f; break;
                case "kask": p.X = 0; p.Y = 0.75f; p.S = 1f; break;
                case "alev": p.X = 0; p.Y = -1.05f; p.S = 0.8f; break;
                case "uydu": p.X = 0.6f; p.Y = 0.85f; p.S = 0.7f; break;
                case "gezegen": p.X = -0.7f; p.Y = 0.7f; p.S = 0.55f; break;
                case "boynuz": p.X = 0; p.Y = 0.95f; p.S = 0.7f; break;
                case "pelerin": p.X = 0; p.Y = -0.1f; p.S = 1.6f; break;
                case "asa": p.X = 0.8f; p.Y = -0.25f; p.S = 0.65f; break;
                case "peri_kanat": p.X = same % 2 == 0 ? -0.85f : 0.85f; p.Y = 0.1f; break;
                case "yuzgec": p.X = 0; p.Y = 0.85f; p.S = 0.8f; break;
                case "dokunac": p.X = 0; p.Y = -0.85f; p.S = 1.2f; break;
                case "baloncuk": p.X = 0.7f; p.Y = 0.7f; p.S = 0.6f; break;
                case "periskop": p.X = -0.3f; p.Y = 0.95f; p.S = 0.8f; break;
                default:
                    if (key.StartsWith("sapka") || key == "anten" || key == "pervane") { p.X = 0; p.Y = 0.85f; }
                    else { p.X = (same % 3 - 1) * 0.5f; p.Y = 0.55f; p.S = 0.5f; }
                    break;
            }
            if (Tasarim.Paintable(key))
            {
                // boya seçili değilse gövdeden ayrışan bir renk: sarı gövdede sarı burun "delik" gibi görünüyordu
                string pref = key == "kalp" || key == "burun" ? "red" : key == "yildiz" ? "yellow" : "blue";
                if (pref == _d.Color) pref = pref == "blue" ? "red" : "blue";
                p.C = _paint ?? pref;
            }
            _d.Parts.Add(p);
            bool ordPart = Tasarim.Order(P)?.part == key;
            if ((Kasaba.PartGate(key) > 0 && P.SeenIntros.Add("atl2.newpart:" + key)) || ordPart) { RefreshParts(); RefreshTabs(); }
            // okumayan çocuk için parçanın adı (ikinci parçada uzun "taşı" ipucu konuşur)
            if (_moveSaid || _d.Parts.Count != 2) Speech.Say(Loc.T("atl2.sp." + key));
            Audio.Play("piece_place"); Audio.Note(_d.Parts.Count, 0.5f); Haptic.Light();
            Redraw();
            if (_partViews.Count > 0) Fx.PopIn(_partViews[_partViews.Count - 1], 0.3f);
            if (!_moveSaid && _d.Parts.Count == 2) { _moveSaid = true; App.Nav.Toast(Loc.T("atl2.tip_move"), 2.6f); Speech.Say(Loc.T("atl2.tip_move")); }
        }
        private bool _moveSaid;

        /// <summary>Tezgâhı tasarıma göre baştan çizer (parçalar sürüklenebilir).</summary>
        private void Redraw()
        {
            if (_design != null) UnityEngine.Object.Destroy(_design.gameObject);
            _partViews.Clear();
            float size = _benchSize * 0.72f;
            _design = Ui.Rect(_bench, "Design"); _design.anchorMin = _design.anchorMax = new Vector2(0.5f, 0.5f); _design.sizeDelta = new Vector2(size, size);
            var parts = _d.Parts.Select((p, i) => (p, i)).ToList();
            foreach (var (p, i) in parts.Where(x => DesignView.Behind(x.p))) _partViews.Add(MakeBenchPart(p, i, size));
            var body = Ui.Image(_design, DesignView.BodyArt(_d.Body), size, size, "Body"); body.preserveAspect = true; body.color = DesignView.Tint(_d.Color); body.raycastTarget = true;   // boyama için dokunulabilir
            body.gameObject.AddComponent<Button>().onClick.AddListener(TapBody);
            foreach (var (p, i) in parts.Where(x => !DesignView.Behind(x.p))) _partViews.Add(MakeBenchPart(p, i, size));
            Pattern.Apply(body, _d.Pat, size);
            IdeaChecks();
        }
        private RectTransform MakeBenchPart(DesignPart p, int i, float size)
        {
            var img = DesignView.AddPart(_design, p, size); img.raycastTarget = true;
            var bp = img.gameObject.AddComponent<BenchPart>(); bp.Owner = this; bp.Index = i;
            return (RectTransform)img.transform;
        }
        private RectTransform ViewOf(int i) => _partViews.FirstOrDefault(v => v != null && v.GetComponent<BenchPart>().Index == i);

        private void TapBody()
        {
            if (_paint == null) { Fx.Pop(_design, 1.06f, 0.2f); Audio.Note(UnityEngine.Random.Range(0, 8), 0.4f); if (!_paintHint) { _paintHint = true; App.Nav.Toast(Loc.T("atl2.tip_bucket")); } return; }
            if (_d.Color == _paint) { DropPaint(); return; }
            Snap(); _d.Color = _paint; Audio.Play("painter"); Haptic.Light();
            Fx.Sparkles(_fx, LocalToFx(_bench.position), 10, DesignView.Tint(_paint), 120 * k);
            RefreshBodies(); Redraw(); DropPaint();
        }
        /// <summary>Boya tek kullanımlık: bir kez boyayınca fırça bırakılır (test: boya seçili kalınca "dokununca büyür" çalışmıyordu).</summary>
        private void DropPaint() { if (_paint == null) return; _paint = null; RefreshColors(); }
        private bool _paintHint;

        public void TapPart(int i)
        {
            if (i < 0 || i >= _d.Parts.Count) return;
            var p = _d.Parts[i];
            if (_paint != null && Tasarim.Paintable(p.K))
            {
                if (p.C == _paint) { DropPaint(); return; }
                Snap(); p.C = _paint; Audio.Play("painter"); Haptic.Light(); Redraw(); DropPaint(); return;
            }
            // boya elindeyken boyanmayan parçaya (göz, teker) dokundu: niyet boyamak → altındaki gövde boyanır, parça büyümez
            if (_paint != null) { TapBody(); return; }
            // büyüt → daha büyük → küçük → normal
            Snap();
            p.S = p.S < 0.95f ? 1f : p.S < 1.25f ? 1.35f : p.S < 1.6f ? 1.7f : 0.6f;
            Audio.Note(p.S > 1.5f ? 7 : p.S > 1.2f ? 5 : 2, 0.55f); Haptic.Tick();
            Redraw(); var v = ViewOf(i); if (v != null) Fx.Pop(v, 1.15f, 0.2f);
        }

        private Vector2 _dragStartPos;
        public void BeginPartDrag(int i) { Snap(); Audio.Play("piece_pick", 0.6f); var v = ViewOf(i); if (v != null) { v.SetAsLastSibling(); v.localScale = new Vector3(v.localScale.x * 1.12f, 1.12f, 1); } }
        public void DragPart(int i, Vector2 screen, Camera cam)
        {
            var v = ViewOf(i); if (v == null || i >= _d.Parts.Count) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_design, screen, cam, out var lp)) return;
            v.anchoredPosition = lp;
            float half = _design.sizeDelta.x * 0.5f;
            bool outside = lp.magnitude > half * 1.75f;
            _benchRing.color = outside ? Theme.A(Theme.Red, 0.6f) : Theme.A(Theme.Wood, 0.35f);
        }
        public void EndPartDrag(int i)
        {
            var v = ViewOf(i); if (v == null || i >= _d.Parts.Count) return;
            float half = _design.sizeDelta.x * 0.5f;
            var lp = v.anchoredPosition;
            _benchRing.color = Theme.A(Theme.Wood, 0.35f);
            if (lp.magnitude > half * 1.75f)
            {
                // tezgâhtan dışarı atıldı: silinir (puf)
                Fx.Sparkles(_fx, LocalToFx(v.position), 6, Theme.Slate, 60 * k);
                _d.Parts.RemoveAt(i); Audio.Play("piece_return"); Haptic.Tick(); Redraw(); return;
            }
            var p = _d.Parts[i];
            p.X = Mathf.Clamp(lp.x / half, -1.3f, 1.3f); p.Y = Mathf.Clamp(lp.y / half, -1.3f, 1.3f);
            Audio.Play("piece_place", 0.6f); Redraw();
        }
        private Vector2 LocalToFx(Vector3 world)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_fx, RectTransformUtility.WorldToScreenPoint(null, world), null, out var lp);
            return lp;
        }

        private void Surprise()
        {
            Snap();
            _d = Tasarim.Surprise(P, new System.Random(Environment.TickCount));
            Audio.Play("rare", 0.7f); Haptic.Medium(); RefreshAll(); Fx.Pop(_design, 1.2f, 0.35f);
            Speech.Say(Loc.T("atl2.surprise_say"));
            Analytics.Track("atelier_surprise");
        }

        // ---------------- Üret: makine animasyonu → isim → raf ----------------
        private void Make()
        {
            if (_busy) return;
            // tadımlık bitti ya da paket yok: sahip olunmayan paket gövdesi/parçasıyla üretim yapılmaz
            if (Tasarim.Sanitize(P, _d)) { _pack = null; Audio.Play("ui_locked"); RefreshAll(); var lm = Loc.T("atl2.trial_over"); App.Nav.Toast(lm, 3f); Speech.Say(lm); return; }
            if (_d.Parts.Count == 0) { Audio.Play("ui_locked"); Speech.Say(Loc.T("atl2.need_part")); App.Nav.Toast(Loc.T("atl2.need_part")); Fx.Pop(_partsRow, 1.08f, 0.3f); return; }
            // sipariş uymuyorsa bir kez nazikçe hatırlat (çocuk yine de serbest)
            var ordm = Tasarim.Order(P);
            if (ordm != null && !Tasarim.OrderMatches(_d, ordm.Value) && !_orderWarned)
            {
                _orderWarned = true;
                var o = ordm.Value;
                var card = App.Nav.Modal(true);
                var row = Ui.HStack(card, 20, 0, TextAnchor.MiddleCenter);
                Ui.Icon(row, Art.Get($"musteri/{o.cust}_mutlu"), 180);
                var dot = Ui.Box(row, "Want", DesignView.Tint(o.color), 0, 0, Art.Round); Ui.InkLine(dot, 4); Ui.Size(dot.gameObject, 110, 110);
                var pi = Ui.Icon(row, Art.Get(Tasarim.ArtOf(o.part)), 130, Tasarim.Paintable(o.part) ? DesignView.Tint(o.color) : (Color?)null);
                Ui.Label(card, Loc.F("atl2.order_miss", ("color", Loc.T("color." + o.color)), ("part", Loc.T("atl2.p." + o.part))), 44, Theme.Ink, TextAnchor.MiddleCenter, true);
                Speech.Say(Loc.T("atl2.order_miss_say"));
                var fix = Ui.Button(card, Loc.T("atl2.order_fix"), () =>
                {
                    App.Nav.Close(card);
                    var t = OrderTab(); if (t != null) { _tab = t; _pack = null; }
                    var opk = Tasarim.OrderPack(P);
                    if (opk != null && OrderPartMissing() != null) { if (Tasarim.PackOwned(P, opk)) { UsePack(opk); return; } PreviewPack(opk); return; }
                    RefreshAll();
                }, Theme.Yellow, Theme.Ink, -1, 130, 48, Art.Icon("palette"));
                Fx.Breathe(fix.transform, 0.04f, 1f);
                Ui.Button(card, Loc.T("atl2.order_anyway"), () => { App.Nav.Close(card); Make(); }, Theme.Neutral, Theme.Ink, -1, 110, 40);
                return;
            }
            _busy = true; _paint = null; RefreshColors();
            Analytics.Track("atelier_make", ("parts", _d.Parts.Count), ("body", _d.Body));
            var ov = Ui.Panel(App.Nav.Overlay, "Make", Theme.A(Theme.Ink, 0.82f));
            var machine = Ui.Image(ov, Art.Get("machines/joiner"), 220 * k, 220 * k, "Machine"); machine.preserveAspect = true;
            var mrt = (RectTransform)machine.transform; mrt.anchorMin = mrt.anchorMax = new Vector2(0.5f, 0.5f); mrt.anchoredPosition = new Vector2(0, 40 * k);
            var flyer = DesignView.Build(ov, _d, 180 * k, "Flyer"); flyer.anchoredPosition = new Vector2(0, -260 * k);
            Audio.Play("run_start"); Speech.Say(Loc.T("atl2.making"));
            var lay = (RectTransform)ov;
            // 1) makineye gir
            Fx.To(flyer, 0.7f, Ease.OutCubic, t => { if (flyer != null) { flyer.anchoredPosition = Vector2.Lerp(new Vector2(0, -260 * k), new Vector2(0, 40 * k), t); flyer.localScale = Vector3.one * Mathf.Lerp(1f, 0.25f, t); } }, () =>
            {
                if (flyer != null) flyer.gameObject.SetActive(false);
                Audio.Play("joiner"); Haptic.Medium();
                // 2) makine çalışır: sallanır, kıvılcım
                Fx.To(mrt, 1.3f, Ease.Linear, t =>
                {
                    if (mrt == null) return;
                    mrt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 60f) * 6f * (1 - t));
                    mrt.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(t * 40f));
                }, () =>
                {
                    if (mrt == null) return;
                    Fx.Sparkles(lay, new Vector2(0, 40 * k), 18, Theme.Yellow, 160 * k);
                    Fx.Confetti(lay, new Vector2(0, 40 * k), 50, 1.2f);
                    Audio.Play("success"); Haptic.Success();
                    machine.gameObject.SetActive(false);
                    ShowResult(ov);
                }, 0, "shake");
            }, 0, "enter");
        }

        private void ShowResult(RectTransform ov)
        {
            var obg = ov.GetComponent<Image>(); if (obg != null) obg.color = Theme.Hex("2B2350");   // arkadaki tezgâh görünmesin (test: iki oyuncak üst üste biniyordu)
            var big = DesignView.Build(ov, _d, 180 * k, "Result", true); big.anchoredPosition = new Vector2(0, 190 * k);   // isim yazısının üstünde kalır
            Fx.PopIn(big, 0.45f);
            Fx.To(big, 3f, Ease.Linear, t => { if (big != null) big.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 6.28f * 1.5f) * 5f); }, null, 0, "dance");
            var q = Ui.Label(ov, Loc.T("atl2.name_q"), (int)(26 * k), Color.white, TextAnchor.MiddleCenter, true);
            ((RectTransform)q.transform).Place(x0 + 20 * k, (Hd * 0.5f + 20) * k, 350 * k, 40 * k);
            Speech.Say(Loc.T("atl2.name_q"));
            var row = Ui.HStack(ov, 10 * k, 0, TextAnchor.MiddleCenter);
            row.anchorMin = row.anchorMax = new Vector2(0.5f, 1); row.pivot = new Vector2(0.5f, 1); row.sizeDelta = new Vector2(360 * k, 64 * k);
            row.anchoredPosition = new Vector2(0, -(Hd * 0.5f + 70) * k);
            var rnd = new System.Random(Environment.TickCount);
            var names = Enumerable.Range(0, Tasarim.NameCount).OrderBy(_ => rnd.Next()).Take(3).ToList();
            foreach (var n in names)
            {
                int nn = n;
                var b = Ui.Button(row, Loc.T("atl2.n." + n), () => { Audio.Click(); Finish(ov, nn); }, Theme.Yellow, Theme.Ink, 110 * k, 60 * k, (int)(22 * k));
                Fx.PopIn(b.transform, 0.3f, 0.15f * names.IndexOf(n));
            }
            // kendi ismini yaz (sahiplenme): klavye açılır; isim yalnız cihazda kalır
            if (NameInput.Supported)
            {
                var own = Ui.Button(ov, Loc.T("atl2.name_own"), () =>
                {
                    Audio.Click();
                    NameInput.Ask(App, Loc.T("atl2.name_ph"), raw =>
                    {
                        var clean = Tasarim.CleanName(raw);
                        if (clean == "") { if (!string.IsNullOrEmpty(raw)) App.Nav.Toast(Loc.T("atl2.name_bad"), 2.4f); return; }
                        Finish(ov, names[0], clean);
                    });
                }, Theme.A(Color.white, 0.92f), Theme.Ink, 240 * k, 50 * k, (int)(17 * k), Art.Icon("palette"));
                var ort = (RectTransform)own.transform; ort.anchorMin = ort.anchorMax = new Vector2(0.5f, 1); ort.pivot = new Vector2(0.5f, 1);
                ort.sizeDelta = new Vector2(240 * k, 50 * k); ort.anchoredPosition = new Vector2(0, -(Hd * 0.5f + 146) * k);
                Fx.PopIn(own.transform, 0.3f, 0.5f);
            }
        }

        private void Finish(RectTransform ov, int name, string custom = "")
        {
            foreach (Transform c in ov) if (c.name != "Result") UnityEngine.Object.Destroy(c.gameObject);
            _d.Name = name; _d.Custom = custom ?? "";
            var (coins, first, idea) = Tasarim.Save(P, _d, DateTime.Now);
            var ordCust = Tasarim.Order(P)?.cust;
            bool delivered = Tasarim.Deliver(P, _d);
            if (delivered) { coins += Tasarim.OrderCoins; Analytics.Track("design_order_done", ("n", P.OrdersDone)); RefreshIdea(); Bag.Bought(P, ordCust); Bag.Count(P, "orders", 1, DateTime.Now); }
            // 1.6.5: fikre çok yaklaştıysa yarım ödül + Vida nazikçe neyin farklı olduğunu söyler; haftanın renginde yaptıysa tema ödülü
            int half = !idea && !delivered && ordCust == null ? Tasarim.IdeaHalf(P, _d, DateTime.Now) : 0;
            coins += half;
            int week = WeekTheme.OnDesign(P, _d, DateTime.Now); coins += week;
            if (half > 0) Analytics.Track("idea_half");
            if (week > 0) Analytics.Track("week_theme_bonus", ("theme", WeekTheme.Of(DateTime.Now)));
            Bag.Count(P, "designs", 1, DateTime.Now);
            string trialPack = P.TrialActive;
            if (P.TrialActive != null) { Analytics.Track("pack_trial_made", ("pack", P.TrialActive)); Bag.EndTrial(P); }
            App.Save(); _coins.text = Fmt.N(P.Coins);
            // deneme paketi sevildiyse: bir kez, baskısız "dileğine ekle" (satın alma yalnız ebeveyn kapısının arkasında)
            if (trialPack != null && !P.Packs.Contains(trialPack) && !P.Wishes.Contains("pack:" + trialPack) && P.SeenIntros.Add("wishask:" + trialPack))
                Fx.To(ov, 0.01f, Ease.Linear, _ => { }, () => { if (!Closed && ov != null) WishAsk(trialPack); }, 2.4f, "wishask");
            Audio.Play("toy_to_shelf"); Haptic.Success();
            string nm = DesignView.NameOf(_d);
            var say = Loc.F("atl2.made", ("name", nm));
            Speech.Say(Loc.T(delivered ? "atl2.order_done" : half > 0 ? "atl2.idea_close" : week > 0 ? "week.bonus_say" : "atl2.made_say"));   // isimli cümle seslendirilemez: okumayan çocuk için genel cümle
            Analytics.Track("atelier_saved", ("idea", idea ? 1 : 0), ("count", P.Designs.Count));
            var col = Ui.VStack(ov, 12 * k, 0, TextAnchor.UpperCenter);
            col.anchorMin = col.anchorMax = new Vector2(0.5f, 1); col.pivot = new Vector2(0.5f, 1); col.sizeDelta = new Vector2(350 * k, 410 * k);   // tüm düğmeler + oyun çubuğu sıkışmadan sığar
            col.anchoredPosition = new Vector2(0, -(Hd * 0.5f - 30) * k);
            Ui.Label(col, nm, (int)(34 * k), Theme.Yellow, TextAnchor.MiddleCenter, true);
            if (delivered && ordCust != null)
            {
                // sipariş teslim: mutlu müşteri
                var orow = Ui.HStack(col, 8 * k, 0, TextAnchor.MiddleCenter);
                var cf = Ui.Icon(orow, Art.Get($"musteri/{ordCust}_mutlu"), 44 * k); Fx.Pop(cf.transform, 1.3f, 0.4f);
                var ol = Ui.Label(orow, Loc.T("atl2.order_done"), (int)(15 * k), Theme.Yellow, TextAnchor.MiddleLeft, true); Ui.Size(ol.gameObject, 280 * k, 44 * k);
                ol.resizeTextForBestFit = true; ol.resizeTextMinSize = (int)(10 * k); ol.resizeTextMaxSize = (int)(15 * k);
                Audio.Play("set_complete");
            }
            else Ui.Label(col, say, (int)(17 * k), Color.white, TextAnchor.MiddleCenter, true);
            if (coins > 0)
            {
                var cr = Ui.HStack(col, 8 * k, 0, TextAnchor.MiddleCenter);
                Ui.Icon(cr, Art.Icon("coin"), 30 * k);
                Ui.Label(cr, "+" + coins + (idea ? "  " + Loc.T("atl2.idea_reward") : half > 0 ? "  " + Loc.T("atl2.idea_half") : week > 0 ? "  " + Loc.T("week.bonus") : ""), (int)(18 * k), Theme.Yellow, TextAnchor.MiddleLeft, true);
                Audio.Play("coins");
            }
            // gurur ve paylaşma: yaptığını bir büyüğe göster (tam ekran, internet yok)
            // atölye → dükkân: ürettiğini dükkânda sat (müşteri gelir, satın alır), sonra günün siparişleri
            var sell = Ui.Button(col, Loc.F("atl2.sell", ("n", Sirada.SellCoins)), () =>
            {
                _busy = false; UnityEngine.Object.Destroy(ov.gameObject);
                ShopScreen.SellIndex = 0;   // az önce üretilen (rafın başı)
                Analytics.Track("atelier_to_shop");
                App.Nav.Show(new ShopScreen());
            }, Theme.Teal, Color.white, 330 * k, 52 * k, (int)(19 * k), Art.Get("dukkan/sandik"));
            sell.GetComponentInChildren<Text>().color = Color.white; Fx.Breathe(sell.transform, 0.04f, 1.1f);
            // kalıcılık: yeni tasarımı vitrine koy (favori) → Vitrin
            Ui.Button(col, Loc.T("town.to_vitrin"), () =>
            {
                var saved = P.Designs.Count > 0 ? P.Designs[0] : null;
                bool full = saved != null && !saved.Fav && !Kasaba.ToggleFav(P, saved);
                App.Save(); _busy = false; UnityEngine.Object.Destroy(ov.gameObject);
                Analytics.Track("vitrin_put", ("full", full ? 1 : 0));
                App.Nav.Show(new VitrinScreen(full));
            }, Theme.Yellow, Theme.Ink, 330 * k, 48 * k, (int)(18 * k), Art.Icon("star"));
            var pair = Ui.HStack(col, 8 * k, 0, TextAnchor.MiddleCenter);
            Ui.Button(pair, Loc.T("atl2.show"), () => ShowOff(_d), Theme.Hex("FFE7F0"), Theme.Ink, 161 * k, 44 * k, (int)(15 * k), Art.Icon("star"));
            Ui.Button(pair, Loc.T("atl2.new_short"), () =>
            {
                UnityEngine.Object.Destroy(ov.gameObject); _busy = false;
                // 1.6.2: üretim sonrası reklam yok (yaratıcı akış kesilmez)
                Snap(); _orderWarned = false; _d = new Design { Body = Tasarim.BodyOpen(P, _d.Body) ? _d.Body : "top", Color = Tasarim.Colors[UnityEngine.Random.Range(0, 6)] }; if (Tasarim.PackOfBody(_d.Body) == null) _pack = null; RefreshAll();
            }, Theme.Panel, Theme.Ink, 161 * k, 44 * k, (int)(15 * k), Art.Icon("palette"));
            GameNav.Row(col, App, "atolye", 50 * k, () => { _busy = false; UnityEngine.Object.Destroy(ov.gameObject); if (Tasarim.Sanitize(P, _d)) { _pack = null; RefreshAll(); } });
        }

        // ---------------- Rafım ----------------
        private void OpenShelf()
        {
            Audio.Play("ui_open");
            var card = App.Nav.Modal(true);
            Ui.Label(card, Loc.F("atl2.shelf_title", ("n", P.Designs.Count)), 50, Theme.Ink, TextAnchor.MiddleCenter, true);
            if (P.Designs.Count == 0) { Ui.Label(card, Loc.T("atl2.shelf_empty"), 40, Theme.InkSoft, TextAnchor.MiddleCenter, true); Speech.Say(Loc.T("atl2.shelf_empty")); }
            var grid = Ui.VStack(card, 12, 0, TextAnchor.UpperCenter);
            for (int r = 0; r < Mathf.Min(4, (P.Designs.Count + 2) / 3); r++)
            {
                var row = Ui.HStack(grid, 16, 0, TextAnchor.MiddleCenter);
                for (int c = 0; c < 3; c++)
                {
                    int i = r * 3 + c; if (i >= P.Designs.Count) break;
                    var d = P.Designs[i];
                    var cell = Ui.Box(row, "D" + i, Color.white, 0, 0, Art.Round); Ui.InkLine(cell, 2); Ui.Size(cell.gameObject, 250, 290);
                    var v = DesignView.Build(cell.transform, d, 190, "V"); v.anchoredPosition = new Vector2(0, 30);
                    var lab = Ui.Label(cell.transform, DesignView.NameOf(d), 34, Theme.Ink, TextAnchor.LowerCenter, true);
                    ((RectTransform)lab.transform).Stretch(0, 0, 0, 14);
                    int ii = i;
                    cell.gameObject.AddComponent<Button>().onClick.AddListener(() =>
                    {
                        // raftaki tasarım tezgâha gelir: üstünde değişiklik yapıp yeni bir oyuncak üretilebilir
                        App.Nav.Close(card); Snap(); _d = P.Designs[ii].Clone(); Audio.Play("piece_pick"); RefreshAll(); Fx.Pop(_design, 1.2f, 0.3f);
                        Speech.Say(Loc.T("atl2.edit_say2"));
                    });
                }
            }
            if (P.Designs.Count > 12) Ui.Label(card, Loc.F("atl2.shelf_more", ("n", P.Designs.Count - 12)), 34, Theme.InkSoft, TextAnchor.MiddleCenter, true);
            Ui.Button(card, Loc.T("common.ok"), () => App.Nav.Close(card), Theme.Neutral, Theme.Ink, -1, 110, 40);
        }

        public override bool OnBack() { App.Nav.Show(new HomeScreen()); return true; }
    }

    /// <summary>Canlanan parça: pervane döner, kanat çırpar, teker yuvarlanır, kuyruk sallanır, anten/yıldız parlar, kalp atar.</summary>
    public sealed class PartLife : MonoBehaviour
    {
        private string _k; private Vector3 _s; private float _ph, _boost;
        private static readonly string[] Kinds = { "pervane", "kanat", "kuyruk", "bayrak", "anten", "yildiz", "kalp", "kulak", "peri_kanat", "alev", "baloncuk", "dokunac", "gezegen", "asa" };   // teker yandan görünüş: dönünce yamuk durur
        public static void Attach(Image img, string k)
        {
            if (System.Array.IndexOf(Kinds, k) < 0) return;
            var l = img.gameObject.AddComponent<PartLife>();
            l._k = k; l._s = img.transform.localScale; l._ph = UnityEngine.Random.Range(0f, 6.28f);
        }
        /// <summary>Kısa süre hızlanır (vitrinde dans ederken).</summary>
        public static void BoostAll(Transform root, float sec) { foreach (var l in root.GetComponentsInChildren<PartLife>()) l._boost = Time.unscaledTime + sec; }
        private float _t;
        private void Update()
        {
            _t += Mathf.Min(Time.unscaledDeltaTime, 0.05f) * (Time.unscaledTime < _boost ? 2.6f : 1f);
            float t = _t + _ph, sg = _s.x < 0 ? -1f : 1f; var tr = transform;
            switch (_k)
            {
                case "pervane": tr.localScale = new Vector3(_s.x * (0.25f + 0.75f * Mathf.Abs(Mathf.Cos(t * 9f))), _s.y, 1); break;
                case "kanat": tr.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 6f) * 14f * sg); break;
                case "kuyruk": tr.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 4.5f) * 16f * sg); break;
                case "bayrak": tr.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 3f) * 7f); break;
                case "kulak": tr.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.8f) * 6f * sg); break;
                case "peri_kanat": tr.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 8f) * 12f * sg); break;
                case "alev": { float a = 1f + Mathf.Sin(t * 13f) * 0.08f; tr.localScale = new Vector3(_s.x * (2f - a), _s.y * a, 1); break; }
                case "baloncuk": { float a = 1f + Mathf.Sin(t * 2.2f) * 0.07f; tr.localScale = new Vector3(_s.x * a, _s.y * a, 1); tr.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.3f) * 6f); break; }
                case "dokunac": tr.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 2.6f) * 5f); break;
                case "gezegen": tr.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.2f) * 10f); break;
                case "asa": tr.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 3f) * 8f); break;
                case "anten": { float a = 1f + Mathf.Sin(t * 4f) * 0.08f; tr.localScale = new Vector3(_s.x * a, _s.y * a, 1); break; }
                case "yildiz": { float a = 1f + Mathf.Max(0f, Mathf.Sin(t * 2.5f)) * 0.14f; tr.localScale = new Vector3(_s.x * a, _s.y * a, 1); break; }
                case "kalp": { float b = Mathf.Max(0f, Mathf.Sin(t * 4f)); float a = 1f + b * b * b * b * 0.12f; tr.localScale = new Vector3(_s.x * a, _s.y * a, 1); break; }
            }
        }
    }

    /// <summary>Tema paketi satın alma kartı (yalnız ebeveyn kapısından sonra; atölye ve ebeveyn panelinin dilek listesi kullanır).</summary>
    public static class PackOffer
    {
        public static void Open(App App, string id, System.Action onOk)
        {
            var P = App.Profile;
            Analytics.Track("pack_parent", ("pack", id));
            if (!P.Full && Shop.Ready && !string.IsNullOrEmpty(Shop.PriceOf(Shop.AllId))) { Offer.Open(App); return; }   // 1.6.6: tek teklif
            var card = App.Nav.Modal(true);
            Ui.Label(card, Loc.T("atl2.pack." + id), 54, Theme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Label(card, Loc.T("pack.desc"), 34, Theme.InkSoft, TextAnchor.MiddleCenter, true);
            string one = Shop.PriceOf(Shop.PackId(id)), all = Shop.PriceOf(Shop.AllId);
            if (!Shop.Ready || string.IsNullOrEmpty(one))
            {
                Ui.Label(card, Loc.T("iap.unavailable"), 34, Theme.InkSoft, TextAnchor.MiddleCenter, true);
                Ui.Button(card, Loc.T("common.ok"), () => App.Nav.Close(card), Theme.Neutral, Theme.Ink, -1, 110, 40);
                return;
            }
            System.Action<string> buy = pid => Shop.Buy(pid, r =>
            {
                string key = r == Shop.Result.Ok ? "ok" : r == Shop.Result.Pending ? "pending" : r == Shop.Result.Unavailable ? null : "fail";
                App.Nav.Close(card);
                if (key == null) { App.Nav.Toast(Loc.T("iap.unavailable")); return; }
                if (r == Shop.Result.Ok) { Fx.Confetti(App.Nav.Overlay, new Vector2(0, 300), 40); Audio.Play("set_complete"); P.Wishes.Remove("pack:" + id); if (pid == Shop.AllId) P.Wishes.Remove("full"); App.Save(); onOk?.Invoke(); return; }
                App.Nav.Confirm(Loc.T($"iap.{key}_title"), Loc.T($"iap.{key}_body"), Loc.T("iap.back"), null, null, null);
            });
            var b1 = Ui.Button(card, Loc.F("pack.buy", ("price", one)), () => buy(Shop.PackId(id)), Theme.Teal, Color.white, -1, 130, 42);
            b1.GetComponentInChildren<Text>().color = Color.white;
            if (!string.IsNullOrEmpty(all) && !(P.Full && P.Packs.Count >= Tasarim.Packs.Length))
            {
                Ui.Label(card, Loc.T("pack.all_desc"), 32, Theme.InkSoft, TextAnchor.MiddleCenter, true);
                Ui.Button(card, Loc.F("pack.all_buy", ("price", all)), () => buy(Shop.AllId), Theme.Yellow, Theme.Ink, -1, 130, 42, Art.Icon("star"));
            }
            Ui.Button(card, Loc.T("pack.restore"), () => Shop.Restore(ok => { App.Nav.Close(card); App.Nav.Toast(Loc.T(ok ? "pack.restored" : "pack.restore_none")); if (ok) onOk?.Invoke(); }), Theme.Neutral, Theme.Ink, -1, 100, 34);
            Ui.Button(card, Loc.T("atl2.no"), () => App.Nav.Close(card), Theme.Neutral, Theme.Ink, -1, 100, 36);
        }
    }
}
