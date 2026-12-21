using System;
using System.Linq;
using MinikFabrika.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MinikFabrika.Game
{
    /// <summary>
    /// Ana ekran: dükkânın önü. Büyük "Dükkânı aç" (günün numarası), oyun odası, koleksiyon, jeton; ayarlar ve ebeveyn köşesi küçük.
    /// Okumayan çocuk için her düğmenin resmi var; Vida'ya dokununca ne yapacağını söyler.
    /// </summary>
    public sealed class HomeScreen : UiScreen
    {
        private Text _bubble; private static bool _greeted, _firstBuildSaid; private static string _nextSaid;
        private static readonly System.Collections.Generic.Dictionary<string, int> _sugShown = new System.Collections.Generic.Dictionary<string, int>();
        private RectTransform _square;
        private bool _busy; private Text _coins;
        public override void Build(RectTransform root)
        {
            float k = App.K, x0 = App.PadX, Hd = App.Height / k;
            var p = App.Profile;
            App.Nav.ToastY = 1f - 92f / Hd;   // başlığın üstünde: binaları, meydanı ve alt düğmeleri örtmez
            App.HomeIsFactory = false;
            Audio.Track("music_fabrika_loop");
            Ui.Panel(root, "Wall", Theme.Hex("FFF1D6"));
            var bg = Ui.Image(root, Art.Get("dukkan/bg"), 0, 0, "Bg"); bg.preserveAspect = false; ((RectTransform)bg.transform).Stretch();
            Ui.Panel(root, "Soft", Theme.A(Theme.Hex("FFF6E4"), 0.35f));

            var title = Ui.Label(root, Loc.T("app.name"), (int)(40 * k), Theme.Ink, TextAnchor.MiddleCenter, true);
            ((RectTransform)title.transform).Place(x0, 64 * k, 390 * k, 56 * k);
            title.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -3 * k);

            // Vida + konuşma
            int day = System.Math.Max(1, p.ShopDay);
            var vida = Ui.Image(root, Art.Vida("mutlu"), 96 * k, 96 * k, "Vida"); vida.raycastTarget = true;
            ((RectTransform)vida.transform).Place(x0 + 18 * k, 124 * k, 96 * k, 96 * k);
            Fx.Breathe(vida.transform, 0.05f, 1.2f);
            var vb = vida.gameObject.AddComponent<Button>(); vb.transition = Selectable.Transition.None;
            vb.onClick.AddListener(() => { Speech.Say(Loc.T("home.vida")); Fx.Pop(vida.transform, 1.1f, 0.25f); });
            var bubble = Ui.Bubble(root, Loc.T("home.vida"), 240 * k); bubble.fontSize = (int)(16 * k); _bubble = bubble;
            ((RectTransform)bubble.transform.parent).Place(x0 + 124 * k, 136 * k, 248 * k, 72 * k);
            if (!_greeted) { _greeted = true; Speech.Say(Loc.T("home.vida")); }
            else if (p.ShopDay > 1 || p.ShopServed > 0)
            {
                // oyun bütünlüğü: Vida sıradaki adımı söyler; balona dokununca oraya gider
                // 1.6.2: öneri havuzu. Aynı öneri iki ana ekran ziyaretinde izlenmediyse Vida sıradakini önerir (hep aynı cümle değil)
                var opts = Sirada.Options(p, System.DateTime.Now);
                var next = opts.FirstOrDefault(o => (_sugShown.TryGetValue(o, out var n0) ? n0 : 0) < 2);
                if (next == null) { _sugShown.Clear(); next = opts[0]; }
                _sugShown[next] = (_sugShown.TryGetValue(next, out var n1) ? n1 : 0) + 1;
                bubble.text = Loc.T("next." + next) + "  ▶";
                var bb = bubble.transform.parent.gameObject.AddComponent<Button>(); bb.transition = Selectable.Transition.None;
                bb.onClick.AddListener(() =>
                {
                    if (_busy) return; Audio.Click();
                    _sugShown[next] = 0;   // öneri izlendi: yok sayılmış sayılmaz
                    if (next == "build") { var rb = Kasaba.Buildings.FirstOrDefault(x => Kasaba.StateOf(App.Profile, x) == Kasaba.State.Ready); if (rb != null) { BuildModal(rb); return; } }
                    GameNav.Go(App, next);
                });
                Fx.Breathe(bubble.transform.parent, 0.03f, 1.3f);
                if (_nextSaid != next) { _nextSaid = next; Fx.To(root, 0.8f, Ease.Linear, _ => { }, () => { if (!Closed) Speech.Say(Loc.T("next." + next)); }, 0, "nextsay"); }
            }

            // Minik Kasaba: oyun merkezleri bina; her bina çocuğun işiyle büyür (Kasaba.cs). Resimli büyük kartlar.
            Analytics.RefreshProps(p);
            StoreReview.MaybeAsk(App, this);   // ebeveyne puan sorusu (kural: RateAsk; kilit arkasında)
            _cards.Clear();
            // 1) Oyuncak Dükkânı (ana oyun, en büyük) — önünde çocuğun tasarımları yürür
            var shop = Card(root, x0 + 16 * k, 236 * k, 358 * k, 150 * k, Theme.Teal, () => App.Nav.Show(new ShopScreen()));
            if (p.StarsTotal == 0 && p.ShopDay <= 1 && p.ShopServed == 0) { Coach.Hand(shop.transform, 86 * k); Fx.Breathe(shop.transform, 0.03f, 1.2f); }   // Vida "dükkânı açalım" der: el dükkânı gösterir
            var sl = Ui.Label(shop.transform, Loc.T("shop.title"), (int)(24 * k), Color.white, TextAnchor.UpperLeft, true);
            ((RectTransform)sl.transform).Place(16 * k, 12 * k, 200 * k, 30 * k);
            sl.resizeTextForBestFit = true; sl.resizeTextMinSize = (int)(14 * k); sl.resizeTextMaxSize = (int)(24 * k); sl.horizontalOverflow = HorizontalWrapMode.Wrap; sl.verticalOverflow = VerticalWrapMode.Truncate;
            var sd = Ui.Label(shop.transform, Loc.F("shop.day", ("n", day)) + "  ▶", (int)(20 * k), Theme.Hex("FFF3CC"), TextAnchor.UpperLeft, true);
            ((RectTransform)sd.transform).Place(16 * k, 46 * k, 200 * k, 28 * k);
            var shopArt = Ui.Image(shop.transform, Art.Get("kasaba/dukkan_" + Kasaba.LevelOf(p, "dukkan")), 132 * k, 132 * k, "Building"); shopArt.preserveAspect = true; shopArt.raycastTarget = false;
            ((RectTransform)shopArt.transform).Place(218 * k, 4 * k, 132 * k, 132 * k);
            var shopStars = Stars(shop.transform, 16 * k, 76 * k, 16 * k, Kasaba.LevelOf(p, "dukkan"));
            _cards["dukkan"] = (shop, shopArt, shopStars, 132 * k);
            var walkers = Kasaba.Walkers(p, 4);
            var street = Ui.Rect(shop.transform, "Street"); street.Place(8 * k, 100 * k, 206 * k, 46 * k);
            if (walkers.Count == 0)
            {
                for (int i = 0; i < 3; i++)
                {
                    var toy = Ui.Image(street, Art.Part(new[] { "top", "blok", "araba" }[i], new[] { "red", "purple", "blue" }[i]), 38 * k, 38 * k, "Toy");
                    ((RectTransform)toy.transform).Place((8 + i * 46) * k, 4 * k, 38 * k, 38 * k); toy.raycastTarget = false;
                }
            }
            else
            {
                for (int i = 0; i < walkers.Count; i++)
                {
                    var d = DesignView.Build(street, walkers[i], 40 * k, "Walker", true);
                    foreach (var g in d.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
                    d.anchorMin = d.anchorMax = new Vector2(0, 0.5f);
                    var w = d.gameObject.AddComponent<Walker>();
                    w.Init(20 * k, 186 * k, (12 + i * 7) * k, i * 0.37f + 0.1f, i % 2 == 0);
                }
            }
            Fx.Breathe(shop.transform, 0.025f, 1.3f);

            // 2) Fabrika, 3) Atölye, 4) Oyun odası, 5) Vitrin — dört bina yan yana
            float gap = 8 * k, cw = (358 * k - 3 * gap) / 4f, cy = 398 * k, ch = 150 * k;
            Building(root, "fabrika", x0 + 16 * k, cy, cw, ch, Theme.Yellow, Loc.T("shop.factory"), () => App.GoFactory());
            Building(root, "atolye", x0 + 16 * k + (cw + gap), cy, cw, ch, Theme.Hex("BDE7F7"), Loc.T("atl.button"), () => FactoryScreen.StartWorkshop(App));
            Building(root, "oyun", x0 + 16 * k + 2 * (cw + gap), cy, cw, ch, Theme.Hex("FFD6E0"), Loc.T("shop.playroom"), () => App.Nav.Show(new PlayroomScreen()));
            Building(root, "vitrin", x0 + 16 * k + 3 * (cw + gap), cy, cw, ch, Theme.Hex("E9E1FF"), Loc.T("town.vitrin"), () => App.Nav.Show(new VitrinScreen()));
            foreach (var b in Kasaba.Buildings) BuildBadge(b);
            // ilk büyütme rehberli: kasaba hiç büyümediyse ve bir bina hazırsa el çekici gösterir
            if (Kasaba.TownLevel(p) == 0)
            {
                var rb = Kasaba.Buildings.FirstOrDefault(x => Kasaba.StateOf(p, x) == Kasaba.State.Ready);
                if (rb != null && _badges.TryGetValue(rb, out var bgo) && bgo != null)
                {
                    Coach.Hand(bgo.transform, 64 * k);
                    if (!_firstBuildSaid && p.SeenIntros.Contains("town.first_ready")) { _firstBuildSaid = true; Fx.To(root, 1.6f, Ease.Linear, _ => { }, () => { if (!Closed) Speech.Say(Loc.T("town.first_build")); }, 0, "fbsay"); }
                }
            }
            // dükkândan tasarım siparişi bekliyor: atölye kartında müşterinin yüzü
            var ord = Tasarim.Order(p);
            if (ord != null)
            {
                var oc = _cards["atolye"].card;
                var face = Ui.Image(oc.transform, Art.Get($"musteri/{ord.Value.cust}_mutlu"), 36 * k, 36 * k, "Order"); face.raycastTarget = false;
                ((RectTransform)face.transform).Place(-4 * k, -10 * k, 36 * k, 36 * k);
                Fx.Breathe(face.transform, 0.1f, 0.9f);
            }
            // ilk kez bir bina büyümeye hazır: Vida bir kez söyler (çekice dokun)
            var ready = Kasaba.Buildings.FirstOrDefault(b => Kasaba.StateOf(p, b) == Kasaba.State.Ready);
            if (ready != null && p.SeenIntros.Add("town.first_ready"))
            {
                App.Save();
                var msg = Loc.T("town.first_ready." + ready);
                bubble.text = msg; Fx.To(root, 0.6f, Ease.Linear, _ => { }, () => { if (!Closed) Speech.Say(msg); }, 0, "townsay");
                Analytics.Track("town_first_ready", ("building", ready));
            }
            // balon hangi metni gösterirse göstersin: bina hazırsa dokununca büyütme penceresi açılır
            if (ready != null && bubble.transform.parent.GetComponent<Button>() == null)
            {
                var rbb = bubble.transform.parent.gameObject.AddComponent<Button>(); rbb.transition = Selectable.Transition.None;
                rbb.onClick.AddListener(() =>
                {
                    if (_busy) return; Audio.Click();
                    var r2 = Kasaba.Buildings.FirstOrDefault(x => Kasaba.StateOf(App.Profile, x) == Kasaba.State.Ready);
                    if (r2 != null) BuildModal(r2); else GameNav.Go(App, Sirada.Next(App.Profile, System.DateTime.Now));
                });
            }

            // ---- üst çubuk (diğer ekranlarla aynı yer): jeton solda; ayarlar ve büyükler sağda (1.6.2: ana ekranın alt yarısı boştu, düğmeler etiketsizdi)
            var topBar = Ui.HStack(root, 8 * k, 0, TextAnchor.MiddleLeft);
            topBar.Place(x0 + 12 * k, 12 * k, 390 * k - 24 * k, 46 * k);
            _coins = Ui.Pill(topBar, Art.Icon("coin"), Fmt.N(p.Coins), 104 * k, 40 * k);
            Ui.HSpacer(topBar);   // ayarlar ve büyükler düğmesi sağ köşede (çocuğun oyun düğmelerinden uzak)
            Ui.IconButton(topBar, Art.Icon("gear"), Loc.T("factory.settings"), () => App.Nav.Show(new SettingsScreen()), 44 * k);
            Ui.IconButton(topBar, Art.Icon("key"), Loc.T("factory.parent"), () => ParentGateModal.Open(App, () => App.Nav.Show(new ParentScreen())), 44 * k);

            // ---- kasaba meydanı: süsler burada durur; alınmayanlar soluk ve fiyatlı (jetonun hep görünür bir hedefi var)
            float sqTop = 560, sqH = Hd - sqTop - 142;
            var sq = Ui.Box(root, "Square", Theme.Hex("CDEBB0")); Ui.InkLine(sq, 4);
            ((RectTransform)sq.transform).Place(x0 + 16 * k, sqTop * k, 358 * k, sqH * k);
            var path = Ui.Box(sq.transform, "Path", Theme.Hex("F3E3BC"), 0, 0, Art.Pill); path.raycastTarget = false;
            ((RectTransform)path.transform).Place(14 * k, (sqH / 2 - 5) * k, 330 * k, 10 * k);
            _square = Ui.Rect(sq.transform, "Decor"); _square.Stretch();
            DrawDecor(root, true);

            // ---- alt sıra: resimli + etiketli düğmeler (çocuk ne işe yaradığını görür)
            var bottom = Ui.HStack(root, 18 * k, 0, TextAnchor.MiddleCenter);
            bottom.Place(x0 + 12 * k, (Hd - 128) * k, 366 * k, 56 * k);
            void Cap(Component b, string key) => Ui.Caption(b.transform, Loc.T(key), 68 * k, 16 * k, (int)(12 * k), -4 * k);
            Cap(DailyUi.Button(App, bottom, 56 * k), "home.cap.tasks");   // bugünün görevleri (sandık hazırsa parlar)
            // hediye kutusu: haftada bir bedava, sonra kazanılan jetonla (gerçek parayla satılmaz)
            if (Gift.Pool(p).Count > 0)
            {
                bool free = Gift.FreeReady(p, DateTime.Now);
                var gb = Ui.IconButton(bottom, Art.Icon("gift"), Loc.T("gift.title"), () => GiftBox.Open(App), 56 * k, free ? Theme.Yellow : Theme.Panel);
                if (free) { Fx.Breathe(gb.transform, 0.1f, 0.8f); Fx.Shimmer(gb.GetComponent<Image>()); }
                Cap(gb, "home.cap.gift");
            }
            // kasabayı süsle: uzun vadeli hedef + jeton harcama yeri (çocuğun kendi kasabası)
            var deco = Ui.IconButton(bottom, Art.Get("kasaba/deco_agac"), Loc.T("decor.title"), () => { if (!_busy) DecorModal(); }, 56 * k, Theme.Panel);
            if (Bag.Decor.Any(d => !Bag.DecorOwned(p, d.id) && Bag.DecorUnlocked(p, d.id) && p.Coins >= d.cost)) Fx.Breathe(deco.transform, 0.08f, 0.9f);
            Cap(deco, "home.cap.decor");
            // rozet albümü (vitrindeki ile aynı): ana ekrandan da görülür
            string lastBadge = Rozet.Ids.LastOrDefault(id => p.Badges.Contains(id)) ?? "kupa";
            var bdg = Ui.IconButton(bottom, Art.Get("kasaba/rozet_" + lastBadge), Loc.T("badge.title"), () => { if (!_busy) VitrinScreen.BadgeModal(App); }, 56 * k, Theme.Panel);
            Cap(bdg, "home.cap.badges");
            // şenlik: tekrarlanabilir kutlama (jetonla; hiçbir şeyi kolaylaştırmaz, yalnız eğlence)
            var fest = Ui.IconButton(bottom, Art.Get("kasaba/deco_balon"), Loc.T("fest.title"), () => { if (!_busy) FestivalModal(); }, 56 * k, p.Coins >= Bag.FestivalCost ? Theme.Hex("FFE7F0") : Theme.Panel);
            Cap(fest, "fest.title");

            // kasaba tamamlandı: bir kez şenlik (yeterlilik + gurur)
            if (Bag.FestivalDue(p))
            {
                p.Badges.Add("senlik"); p.Coins += 50; App.Save(); _coins.text = Fmt.N(p.Coins);
                Fx.To(root, 0.8f, Ease.Linear, _ => { }, () =>
                {
                    if (Closed) return;
                    Fx.Confetti(App.Nav.Overlay, new Vector2(0, 300), 60); Audio.Play("set_complete");
                    App.Nav.Toast(Loc.T("town.festival"), 4f); Speech.Say(Loc.T("town.festival"));
                    Analytics.Track("town_festival");
                }, 0, "festival");
            }
            else Fx.To(root, 1.0f, Ease.Linear, _ => { }, () => { if (!Closed && App.Nav.Current == this) App.Nav.Queue(() => VitrinScreen.BadgeCheck(App)); }, 0, "badges");   // sayaçla kazanılan yeni rozet varsa burada da kutlanır
            Fx.To(root, 1.2f, Ease.Linear, _ => { }, () => { if (!Closed && App.Nav.Current == this) { App.Nav.Queue(() => DailyUi.OnHome(App)); App.Nav.Queue(() => ParentMoment.Show(App)); } }, 0, "remind");   // takvim → görevler; ya da hatırlatma sorusu
        }

        public override bool OnBack() => false;

        private Image Card(RectTransform root, float x, float y, float w, float h, Color bg, System.Action onTap)
        {
            var box = Ui.Box(root, "Card", bg); Ui.Depth(box, bg, 6); Ui.InkLine(box, 4);
            ((RectTransform)box.transform).Place(x, y, w, h);
            var b = box.gameObject.AddComponent<Button>(); b.targetGraphic = box;
            b.onClick.AddListener(() => { if (_busy) return; Audio.Click(); Haptic.Tick(); onTap(); });   // inşaat sürerken kart açılmaz
            return box;
        }

        private readonly System.Collections.Generic.Dictionary<string, (Image card, Image art, RectTransform stars, float artSize)> _cards = new System.Collections.Generic.Dictionary<string, (Image, Image, RectTransform, float)>();
        private readonly System.Collections.Generic.Dictionary<string, GameObject> _badges = new System.Collections.Generic.Dictionary<string, GameObject>();

        /// <summary>Bina kartı: bina resmi (seviyesine göre) + seviye yıldızları + ad (okumayan çocuk resimden tanır).</summary>
        private void Building(RectTransform root, string b, float x, float y, float w, float h, Color bg, string label, System.Action onTap)
        {
            float k = App.K; int lv = Kasaba.LevelOf(App.Profile, b);
            var c = Card(root, x, y, w, h, bg, onTap);
            float a = Mathf.Min(w - 6 * k, 78 * k);
            var art = Ui.Image(c.transform, Art.Get($"kasaba/{b}_{lv}"), a, a, "Building"); art.preserveAspect = true; art.raycastTarget = false;
            ((RectTransform)art.transform).Place((w - a) / 2, 6 * k, a, a);
            float ss = 12 * k, sw = Kasaba.MaxLevel * ss + (Kasaba.MaxLevel - 1) * (ss / 7f);
            var st = Stars(c.transform, (w - sw) / 2, 89 * k, ss, lv);
            var t = Ui.Label(c.transform, label, (int)(14 * k), Theme.Ink, TextAnchor.MiddleCenter, true);
            ((RectTransform)t.transform).Place(3 * k, 104 * k, w - 6 * k, h - 108 * k);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = (int)(9 * k); t.resizeTextMaxSize = (int)(14 * k);
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            _cards[b] = (c, art, st, a);
        }

        /// <summary>Seviye göstergesi: 3 küçük yıldız (dolu = kazanılan seviye).</summary>
        private static RectTransform Stars(Transform parent, float x, float y, float size, int lv)
        {
            float gap = size / 7f;
            var row = Ui.Rect(parent, "Level"); row.Place(x, y, Kasaba.MaxLevel * size + (Kasaba.MaxLevel - 1) * gap, size);
            for (int i = 0; i < Kasaba.MaxLevel; i++)
            {
                var s = Ui.Image(row, Art.Icon(i < lv ? "star" : "star_empty"), size, size, "Lv" + i); s.raycastTarget = false;
                ((RectTransform)s.transform).Place(i * (size + gap), 0, size, size);
            }
            return row;
        }
        private static void SetStars(RectTransform row, int lv)
        {
            for (int i = 0; i < row.childCount && i < Kasaba.MaxLevel; i++) row.GetChild(i).GetComponent<Image>().sprite = Art.Icon(i < lv ? "star" : "star_empty");
        }

        /// <summary>Büyütme rozeti (çekiç): hazırsa sarı ve nabız gibi; jeton eksikse soluk. Hazır değilse rozet yok (çocuğu dürtmez).</summary>
        private void BuildBadge(string b)
        {
            if (_badges.TryGetValue(b, out var old) && old != null) Destroy(old);
            _badges.Remove(b);
            var st = Kasaba.StateOf(App.Profile, b);
            if (st != Kasaba.State.Ready && st != Kasaba.State.NeedCoins) return;
            float k = App.K; var card = _cards[b].card;
            var w = ((RectTransform)card.transform).rect.width;
            bool ok = st == Kasaba.State.Ready;
            var badge = Ui.Box(card.transform, "Build_" + b, ok ? Theme.Yellow : Theme.A(Color.white, 0.9f), 0, 0, Art.Round); Ui.InkLine(badge, 3);
            ((RectTransform)badge.transform).Place(w - 40 * k, -10 * k, 40 * k, 40 * k);   // kartın içinde kalır: yandaki kartın üstüne taşmaz
            var ic = Ui.Image(badge.transform, Art.Icon("hammer"), 28 * k, 28 * k, "Hammer"); ic.raycastTarget = false; ic.preserveAspect = true;
            if (!ok) ic.color = Theme.A(Color.white, 0.55f);
            var btn = badge.gameObject.AddComponent<Button>(); btn.targetGraphic = badge;
            btn.onClick.AddListener(() => { Audio.Click(); Haptic.Tick(); BuildModal(b); });
            if (ok) { Fx.Breathe(badge.transform, 0.12f, 0.8f); Fx.Shimmer(badge); }
            _badges[b] = badge.gameObject;
        }

        private static void Destroy(GameObject go) { if (go != null) UnityEngine.Object.Destroy(go); }

        /// <summary>
        /// Kasaba meydanı: 12 süs yeri (2 sıra × 6). Alınan süs renkli durur ve dokununca zıplar; alınmayan soluk ve
        /// fiyat etiketli (jeton yetiyorsa sarı), kilitli olan kilitli. Hepsi süsleme penceresini açar.
        /// </summary>
        private void DrawDecor(RectTransform root, bool tall)
        {
            var p = App.Profile; float k = App.K;
            if (_square == null) return;
            foreach (Transform c in _square) UnityEngine.Object.Destroy(c.gameObject);
            float w = _square.rect.width > 1 ? _square.rect.width : 358 * k, h = _square.rect.height > 1 ? _square.rect.height : (App.Height / k - 560 - 142) * k;
            int cols = 6, rows = (Bag.Decor.Length + cols - 1) / cols;
            float cw = (w - 16 * k) / cols, ch = (h - 10 * k) / rows, size = Mathf.Min(cw - 4 * k, ch - 6 * k);
            for (int i = 0; i < Bag.Decor.Length; i++)
            {
                var d = Bag.Decor[i]; int r = i / cols, c = i % cols;
                bool own = Bag.DecorOwned(p, d.id), open = Bag.DecorUnlocked(p, d.id), afford = p.Coins >= d.cost;
                var cell = Ui.Rect(_square, "Decor_" + d.id); cell.Place(8 * k + c * cw, 5 * k + r * ch, cw, ch);
                var im = Ui.Image(cell, Art.Get("kasaba/deco_" + d.id), size, size); im.preserveAspect = true;
                var irt = (RectTransform)im.transform; irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f); irt.pivot = new Vector2(0.5f, 0.5f); irt.anchoredPosition = Vector2.zero;
                var btn = im.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None;
                if (own)
                {
                    btn.onClick.AddListener(() => { Audio.Play("pop"); Haptic.Tick(); Fx.Pop(im.transform, 1.25f); });
                    continue;
                }
                im.color = new Color(1, 1, 1, open ? 0.32f : 0.16f);
                btn.onClick.AddListener(() => { if (_busy) return; Audio.Click(); DecorModal(); });
                if (!open)
                {
                    var lk = Ui.Image(cell, Art.Icon("lock"), 18 * k, 18 * k, "Lock"); lk.raycastTarget = false; lk.color = Theme.A(Color.white, 0.7f);
                    var lr = (RectTransform)lk.transform; lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 0.5f); lr.anchoredPosition = Vector2.zero;
                    continue;
                }
                var tag = Ui.Box(cell, "Price", afford ? Theme.Yellow : Theme.A(Color.white, 0.92f), 0, 0, Art.Pill); Ui.InkLine(tag, 2); tag.raycastTarget = false;
                var trt = (RectTransform)tag.transform; trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0f); trt.pivot = new Vector2(0.5f, 0f);
                trt.sizeDelta = new Vector2(Mathf.Min(cw - 6 * k, 46 * k), 17 * k); trt.anchoredPosition = new Vector2(0, 1 * k);
                var tl = Ui.Label(tag.transform, d.cost.ToString(), (int)(12 * k), Theme.Ink, TextAnchor.MiddleCenter, true); ((RectTransform)tl.transform).Stretch(); tl.raycastTarget = false;
                if (afford) Fx.Breathe(tag.transform, 0.07f, 0.9f + (i % 3) * 0.1f);
            }
        }

        /// <summary>Süsleme penceresi: 12 süs, fiyat, kilit (kasaba büyüyünce açılır). Ceza yok, süre yok.</summary>
#if MF_QA
        public void QaDecor() => DecorModal();
#endif
        private void DecorModal()
        {
            var p = App.Profile;
            var card = App.Nav.Modal(true);
            Ui.Label(card, Loc.T("decor.title"), 52, Theme.Ink, TextAnchor.MiddleCenter, true);
            Speech.Say(Loc.T("decor.say"));
            const int cols = 4;
            for (int r = 0; r < (Bag.Decor.Length + cols - 1) / cols; r++)
            {
                var row = Ui.HStack(card, 12, 0, TextAnchor.MiddleCenter);
                for (int c = 0; c < cols && r * cols + c < Bag.Decor.Length; c++)
                {
                    var d = Bag.Decor[r * cols + c];
                    bool own = Bag.DecorOwned(p, d.id), open = Bag.DecorUnlocked(p, d.id), afford = p.Coins >= d.cost;
                    var cell = Ui.VStack(row, 4, 8, TextAnchor.UpperCenter); Ui.Size(cell.gameObject, 200, 262);
                    var bg = cell.gameObject.AddComponent<Image>(); bg.sprite = Art.Round; bg.type = Image.Type.Sliced;
                    bg.color = own ? Theme.A(Theme.Teal, 0.18f) : Theme.A(Color.white, 0.9f);
                    var art = Ui.Icon(cell, Art.Get("kasaba/deco_" + d.id), 150, open ? (Color?)null : new Color(1, 1, 1, 0.35f));
                    if (own) Ui.Label(cell, "✓", 44, Theme.Teal, TextAnchor.MiddleCenter, true);
                    else if (!open) Ui.Icon(cell, Art.Icon("lock"), 50);
                    else
                    {
                        string id = d.id; int cost = d.cost;
                        var b = Ui.Button(cell, Fmt.N(cost), () =>
                        {
                            if (!Bag.BuyDecor(p, id))
                            {
                                // yeterli jeton yok: suçlamadan yol göster
                                App.Nav.Toast(Loc.T("decor.more"), 2.6f); Speech.Say(Loc.T("decor.more")); return;
                            }
                            App.Save(); Audio.Play("coins"); Haptic.Success(); Fx.Confetti(App.Nav.Overlay, new Vector2(0, 200), 30);
                            Analytics.Track("decor_buy", ("item", id)); Bag.Count(p, "decor", 1, DateTime.Now);
                            App.Nav.Close(card); _coins.text = Fmt.N(p.Coins); DrawDecor(Root, true); foreach (var x in Kasaba.Buildings) BuildBadge(x);
                            var bought = _square != null ? _square.Find("Decor_" + id) : null; if (bought != null) { Fx.PopIn(bought, 0.4f); Fx.Sparkles(App.Nav.Overlay, App.Nav.Overlay.InverseTransformPoint(bought.position), 14, Theme.Yellow, 110 * App.K); }
                            Speech.Say(Loc.T("decor.done"));
                        }, afford ? Theme.Yellow : Theme.Neutral, Theme.Ink, 178, 68, 30, Art.Icon("coin"));
                        if (afford) Fx.Breathe(b.transform, 0.05f, 1f);
                    }
                }
            }
            Ui.Label(card, Loc.T("decor.hint"), 32, Theme.InkSoft, TextAnchor.MiddleCenter);
            Ui.Button(card, Loc.T("common.ok"), () => App.Nav.Close(card), Theme.Panel, Theme.Ink, -1, 100, 40);
        }

        public void QaGrow(string b) => BuildModal(b);
        public void QaBuild(string b) => DoBuild(b);
        public void QaFestGo() => Festival();
        public void QaReward(string b) { if (b == "oyun") { Kasaba.LastTheme = "orman"; Kasaba.LastToy = null; Kasaba.LastCoins = 0; } Reward(b, Kasaba.LevelOf(App.Profile, b)); }
        public void QaFestival() => FestivalModal();

        /// <summary>Bina o seviyeye büyüyünce ne kazandırır: (metin, resim, renk). Büyütme penceresi önceden gösterir.</summary>
        private (string text, Sprite icon, Color? tint) RewardPreview(string b, int toLevel)
        {
            var p = App.Profile;
            switch (b)
            {
                case "dukkan": return (Loc.T("town.reward.dukkan"), Art.Icon("coin"), null);
                case "fabrika": return (Loc.T("town.reward.fabrika"), Art.Icon("coin"), null);
                case "atolye":
                {
                    var part = Kasaba.AtolyePart(toLevel);
                    if (part != null && !Kasaba.PartGateOpen(p, part)) return (Loc.T("town.reward.atolye"), Art.Get(Tasarim.ArtOf(part)), DesignView.Tint("yellow"));
                    if (toLevel >= 5) return (Loc.T("town.reward.atolye5"), Art.Icon("badge_workshop"), null);
                    return (Loc.T("town.reward.look"), Art.Icon("sparkle"), Theme.YellowDark);
                }
                case "oyun":
                {
                    var (kind, id) = Kasaba.OyunGift(p, toLevel);
                    if (kind == "theme") return (Loc.T("town.reward.oyun"), Art.Get("oda/tema_" + id), null);
                    if (kind == "toy") return (Loc.T("town.reward.oyun_toy"), Art.Get("dukkan/super_" + id), null);
                    return (Loc.F("town.reward.coins", ("n", Kasaba.GiftCoins)), Art.Icon("coin"), null);
                }
                default: return toLevel <= 3 ? (Loc.T("town.reward.vitrin"), Art.Icon("star"), null) : (Loc.T("town.reward.vitrin2"), Art.Icon("coin"), null);
            }
        }
        private void BuildModal(string b)
        {
            var p = App.Profile; int lv = Kasaba.LevelOf(p, b); if (lv >= Kasaba.MaxLevel) return;
            var st = Kasaba.StateOf(p, b); int cost = Kasaba.Cost(lv + 1);
            Analytics.Track("town_view", ("building", b), ("level", lv), ("state", st.ToString()));
            var card = App.Nav.Modal(true);
            var row = Ui.HStack(card, 20, 0, TextAnchor.MiddleCenter);
            Ui.Icon(row, Art.Get($"kasaba/{b}_{lv}"), 200);
            var arr = Ui.Icon(row, Art.Icon("arrow"), 70); arr.transform.localRotation = Quaternion.Euler(0, 0, 90);   // sağa: şimdiki → sonraki
            var nx = Ui.Icon(row, Art.Get($"kasaba/{b}_{lv + 1}"), 260); Fx.Breathe(nx.transform, 0.05f, 1f);
            var title = Loc.T("town.grow_q." + b);
            Ui.Label(card, title, 50, Theme.Ink, TextAnchor.MiddleCenter, true);
            var need = Ui.HStack(card, 12, 0, TextAnchor.MiddleCenter);
            Ui.Icon(need, Art.Icon("check"), 52);
            Ui.Label(need, Loc.F("town.need." + b, ("n", Kasaba.Need(b, lv + 1))), 38, Theme.InkSoft, TextAnchor.MiddleLeft, true);
            // büyütünce ne olacak: resimle önceden gösterilir (test: "büyütünce ne değişti, anlamadım")
            {
                var (rk, rs, tint) = RewardPreview(b, lv + 1);
                var rw = Ui.HStack(card, 14, 0, TextAnchor.MiddleCenter);
                var ri = Ui.Icon(rw, rs, 84, tint); Fx.Breathe(ri.transform, 0.06f, 1f);
                var rl = Ui.Label(rw, rk, 36, Theme.Teal, TextAnchor.MiddleLeft, true); Ui.Size(rl.gameObject, 640, -1);
            }
            if (st == Kasaba.State.NeedCoins)
            {
                // 1.6.5: yalnız "N jeton lazım" değil: çubuk + nereden kazanılır + (ebeveyn kilidiyle) jeton paketi
                App.Nav.Close(card);
                CoinHelp.Open(App, cost - p.Coins, Art.Get($"kasaba/{b}_{lv + 1}"), () => { if (Closed) return; if (_coins != null) _coins.text = Fmt.N(App.Profile.Coins); foreach (var x in Kasaba.Buildings) BuildBadge(x); BuildModal(b); });
                return;
            }
            Speech.Say(title);
            var go = Ui.Button(card, Loc.F("town.build", ("n", cost)), () => { App.Nav.Close(card); DoBuild(b); }, Theme.Yellow, Theme.Ink, -1, 140, 50, Art.Icon("coin"));
            Fx.Breathe(go.transform, 0.04f, 1f);
            Ui.Button(card, Loc.T("atl2.no"), () => App.Nav.Close(card), Theme.Neutral, Theme.Ink, -1, 110, 40);
        }

        /// <summary>İnşaat: iskele + çekiç sesleri + sarsıntı → yeni bina, konfeti. Kasaba yeni parça açtıysa atölyeye davet.</summary>
        private void DoBuild(string b)
        {
            var p = App.Profile;
            if (!Kasaba.Build(p, b, out var newParts)) return;
            App.Save();
            int lv = Kasaba.LevelOf(p, b);
            Analytics.Track("town_build", ("building", b), ("level", lv), ("town", Kasaba.TownLevel(p)));
            Analytics.RefreshProps(p);
            Destroy(_badges.TryGetValue(b, out var bg) ? bg : null); _badges.Remove(b);
            if (_coins != null) _coins.text = Fmt.N(p.Coins);
            var (card, art, stars, size) = _cards[b];
            var crt = (RectTransform)card.transform;
            _busy = true;
            var scaf = Ui.Image(card.transform, Art.Get("kasaba/iskele"), size, size, "Scaffold"); scaf.raycastTarget = true; scaf.preserveAspect = true;   // inşaatta karta dokunulmaz
            var srt = (RectTransform)scaf.transform; var art0 = (RectTransform)art.transform;
            srt.anchorMin = art0.anchorMin; srt.anchorMax = art0.anchorMax; srt.pivot = art0.pivot; srt.anchoredPosition = art0.anchoredPosition; srt.sizeDelta = art0.sizeDelta;
            Fx.PopIn(srt, 0.25f);
            for (int i = 0; i < 3; i++)
            {
                int ii = i;
                Fx.To(card, 0.01f, Ease.Linear, _ => { }, () => { if (Closed) return; Audio.Play("piece_place"); Haptic.Light(); Fx.Shake(art0, 6 * App.K, 0.2f); }, 0.2f + ii * 0.45f, "hammer" + ii);
            }
            Fx.To(card, 0.01f, Ease.Linear, _ => { }, () =>
            {
                if (Closed) return;
                Destroy(scaf.gameObject);
                art.sprite = Art.Get($"kasaba/{b}_{lv}");
                SetStars(stars, lv);
                Fx.Pop(art.transform, 1.25f, 0.4f);
                Audio.Play("set_complete"); Haptic.Success();
                Fx.Confetti(App.Nav.Overlay, new Vector2(0, 200), 40);
                // 1.6.2: büyüme tek kanaldan duyurulur. Ardından ödül / yeni parça penceresi geliyorsa (kendi cümlesini söyler)
                // burada bildirim ve ses yok; yalnız Vida'nın balonu güncellenir (1.6.1: bildirim + ses + pencere üst üste biniyordu)
                var msg = Loc.T("town.built." + b);
                bool follow = newParts.Count > 0 || HasReward(b, lv);
                if (!follow) { App.Nav.Toast(msg, 3f); Speech.Say(msg); }
                if (_bubble != null) _bubble.text = msg;   // "büyümeye hazır" eski kalmasın
                foreach (var h in crt.parent.GetComponentsInChildren<Image>()) if (h != null && h.name == "CoachHand") Destroy(h.gameObject);
                foreach (var x in Kasaba.Buildings) BuildBadge(x);   // jeton azaldı: diğer rozetler güncellenir
                _busy = false;
                if (newParts.Count > 0) Fx.To(card, 0.01f, Ease.Linear, _ => { }, () => { if (!Closed) NewParts(newParts); }, 1.4f, "newparts");
                else if (follow) Fx.To(card, 0.01f, Ease.Linear, _ => { }, () => { if (!Closed) Reward(b, lv); }, 1.4f, "reward");
                DrawDecor(Root, true);   // kasaba büyüdü: kilitli süsler açılmış olabilir
            }, 1.6f, "built");
        }

        /// <summary>Bu büyümenin ayrı bir ödül penceresi var mı (atölyede parça yoksa yalnız 5. seviyede).</summary>
        private static bool HasReward(string b, int lv) => b != "atolye" || lv >= 5;

        /// <summary>Bina büyüdü: ne kazandığını göster ve "Git, bak!" ile o binaya götür (orada değişiklik görünür).</summary>
        private void Reward(string b, int lv)
        {
            var p = App.Profile;
            string theme = Kasaba.LastTheme, toy = Kasaba.LastToy; int coins = Kasaba.LastCoins;
            string key; Sprite art; bool canLook = true;
            if (b == "oyun")
            {
                if (theme != null) { key = "town.got.oyun"; art = Art.Get("oda/tema_" + theme); }
                else if (toy != null) { key = "town.got.oyun_toy"; art = Art.Get("dukkan/super_" + toy); }
                else { key = "town.got.coins"; art = Art.Icon("coin"); canLook = false; if (_coins != null) _coins.text = Fmt.N(p.Coins); }
            }
            else if (b == "vitrin") { key = lv <= 3 ? "town.got.vitrin" : "town.got.vitrin2"; art = lv <= 3 ? Art.Icon("star") : Art.Icon("coin"); }
            else if (b == "atolye") { key = "town.got.atolye5"; art = Art.Icon("badge_workshop"); }
            else { key = "town.got." + b; art = Art.Icon("coin"); }
            var card = App.Nav.Modal(true);
            var top = Ui.HStack(card, 20, 0, TextAnchor.MiddleCenter);
            var bi = Ui.Icon(top, Art.Get($"kasaba/{b}_{lv}"), 200);
            var ic = Ui.Icon(top, art, 170); Fx.Pop(ic.transform, 1.2f, 0.4f);
            // 1.6.5: büyüme görünür: binanın seviye yıldızları (yenisi parlayarak dolar)
            var srow = Ui.HStack(card, 6, 0, TextAnchor.MiddleCenter);
            for (int i = 0; i < Kasaba.MaxLevel; i++) { var st = Ui.Icon(srow, Art.Icon(i < lv ? "star" : "star_empty"), 64); if (i == lv - 1) { Fx.PopIn(st.transform, 0.4f, 0.5f); Fx.Shimmer(st); } }
            Fx.Confetti(App.Nav.Overlay, new Vector2(0, 300), 40);
            var m = Loc.T(key);
            Ui.Label(card, m, 46, Theme.Ink, TextAnchor.MiddleCenter, true);
            Speech.Say(m); Audio.Play("new_item");
            if (canLook)
            {
                var go = Ui.Button(card, Loc.T("town.go_look"), () =>
                {
                    App.Nav.Close(card);
                    if (b == "oyun") { if (theme != null) { p.PlayTheme = theme; App.Save(); } App.Nav.Show(new PlayroomScreen()); }
                    else if (b == "vitrin") App.Nav.Show(new VitrinScreen());
                    else if (b == "fabrika") App.GoFactory();
                    else if (b == "atolye") FactoryScreen.StartWorkshop(App);
                    else { ShopScreen.ShowGrow = true; App.Nav.Show(new ShopScreen()); }
                }, Theme.Teal, Color.white, -1, 140, 50, Art.Icon("play"));
                go.GetComponentInChildren<Text>().color = Color.white;
            }
            Ui.Button(card, Loc.T("common.ok"), () => App.Nav.Close(card), Theme.Neutral, Theme.Ink, -1, 110, 40);
        }

        /// <summary>Şenlik: jetonla, istendiği kadar (tükenmeyen harcama yeri). Havai fişek, balonlar, binalar zıplar.</summary>
        private void FestivalModal()
        {
            var p = App.Profile;
            var card = App.Nav.Modal(true);
            var row = Ui.HStack(card, 10, 0, TextAnchor.MiddleCenter);
            foreach (var d in new[] { "balon", "fener", "balon" }) { var ic = Ui.Icon(row, Art.Get("kasaba/deco_" + d), 170); Fx.Breathe(ic.transform, 0.06f, 0.9f + row.childCount * 0.1f); }
            Ui.Label(card, Loc.T("fest.ask"), 42, Theme.Ink, TextAnchor.MiddleCenter, true);
            Speech.Say(Loc.T("fest.ask"));
            bool afford = p.Coins >= Bag.FestivalCost;
            var go = Ui.Button(card, Loc.T("fest.btn") + " · " + Bag.FestivalCost, () =>
            {
                if (!Bag.ThrowFestival(p)) { Audio.Play("ui_locked"); App.Nav.Toast(Loc.T("decor.more"), 2.6f); Speech.Say(Loc.T("decor.more")); return; }
                App.Save(); App.Nav.Close(card); if (_coins != null) _coins.text = Fmt.N(p.Coins);
                Analytics.Track("festival", ("n", p.Festivals));
                Festival();
            }, afford ? Theme.Yellow : Theme.Neutral, Theme.Ink, -1, 140, 48, Art.Icon("coin"));
            if (afford) Fx.Breathe(go.transform, 0.04f, 1f);
            Ui.Button(card, Loc.T("atl2.no"), () => App.Nav.Close(card), Theme.Neutral, Theme.Ink, -1, 110, 40);
        }

        private void Festival()
        {
            float k = App.K;
            _busy = true;
            Audio.Play("set_complete"); Haptic.Success(); Speech.Say(Loc.T("fest.say"));
            var cols = new[] { Theme.Red, Theme.Yellow, Theme.Teal, Theme.Blue, Theme.Hex("FF8FB1"), Theme.Hex("9B5DE5") };
            // havai fişekler: 5 saniye boyunca ekranın üst yarısında patlar
            for (int i = 0; i < 12; i++)
            {
                int ii = i;
                Fx.To(Root, 0.01f, Ease.Linear, _ => { }, () =>
                {
                    if (Closed) return;
                    var at = new Vector2(UnityEngine.Random.Range(-150f, 150f) * k, UnityEngine.Random.Range(40f, 330f) * k);
                    Fx.Sparkles(App.Nav.Overlay, at, 22, cols[ii % cols.Length], 200 * k);
                    Fx.Confetti(App.Nav.Overlay, at, 22, 1f);
                    Audio.Play(ii % 3 == 0 ? "star_3" : ii % 3 == 1 ? "star_2" : "pop", 0.7f);
                }, 0.25f + ii * 0.42f, "fw" + ii);
            }
            // balonlar alttan yükselir (Vida "havai fişekler ve balonlar olacak" diyor; 1.6.2 ilk hâlinde balon yoktu)
            float halfH = App.Nav.Overlay.rect.height / 2f;
            for (int i = 0; i < 10; i++)
            {
                var bl = Ui.Image(App.Nav.Overlay, Art.Get("kasaba/deco_balon"), 78 * k, 78 * k, "Balloon");
                var brt = (RectTransform)bl.transform; brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f);
                float bx = UnityEngine.Random.Range(-165f, 165f) * k, sway = UnityEngine.Random.Range(12f, 26f) * k, ph = UnityEngine.Random.Range(0f, 6.28f);
                float y0 = -(halfH + 70 * k), y1 = halfH + 90 * k;
                brt.anchoredPosition = new Vector2(bx, y0);
                Fx.To(bl, UnityEngine.Random.Range(3.0f, 4.2f), Ease.Linear, t => { if (brt != null) brt.anchoredPosition = new Vector2(bx + Mathf.Sin(ph + t * 6f) * sway, Mathf.Lerp(y0, y1, t)); },
                    () => { if (bl != null) UnityEngine.Object.Destroy(bl.gameObject); }, 0.15f + i * 0.33f, "rise");
            }
            // binalar sırayla zıplar, meydandaki süsler dans eder
            int bi = 0;
            foreach (var b in Kasaba.Buildings)
            {
                if (!_cards.TryGetValue(b, out var c)) continue;
                var art = c.art.transform; float d0 = 0.3f + bi++ * 0.25f;
                Fx.Pops(art, 3, 1.18f, 0.35f, d0, 1.6f);
            }
            if (_square != null) { int di = 0; foreach (Transform t in _square) { var im = t.childCount > 0 ? t.GetChild(0) : null; if (im != null) Fx.Pops(im, 3, 1.25f, 0.3f, 0.4f + (di % 6) * 0.12f, 1.5f); di++; } }
            Fx.To(Root, 0.01f, Ease.Linear, _ => { }, () => { if (!Closed) { _busy = false; Audio.Play("melody_done"); VitrinScreen.BadgeCheck(App); } }, 5.6f, "festEnd");
        }

        private void NewParts(System.Collections.Generic.List<string> parts)
        {
            var card = App.Nav.Modal(true);
            var row = Ui.HStack(card, 16, 0, TextAnchor.MiddleCenter);
            foreach (var key in parts) { var ic = Ui.Icon(row, Art.Get(Tasarim.ArtOf(key)), 200, DesignView.Tint("yellow")); Fx.Pop(ic.transform, 1.2f, 0.4f); }
            var m = Loc.T("town.new_part." + parts[0]);
            Ui.Label(card, m, 48, Theme.Ink, TextAnchor.MiddleCenter, true);
            Speech.Say(m); Audio.Play("new_item");
            var go = Ui.Button(card, Loc.T("town.go_atelier"), () => { App.Nav.Close(card); FactoryScreen.StartWorkshop(App); }, Theme.Teal, Color.white, -1, 140, 50, Art.Icon("badge_workshop"));
            go.GetComponentInChildren<Text>().color = Color.white;
            Ui.Button(card, Loc.T("common.ok"), () => App.Nav.Close(card), Theme.Neutral, Theme.Ink, -1, 110, 40);
        }

    }

    /// <summary>Hediye kutusu: içerik listesi önce gösterilir; açınca eksik bir şapka / süs / tema çıkar (tekrar yok).</summary>
    public static class GiftBox
    {
        public static void Open(App app)
        {
            var p = app.Profile;
            var pool = Gift.Pool(p);
            bool free = Gift.FreeReady(p, DateTime.Now);
            var card = app.Nav.Modal(dimTapCloses: true);
            var gi = Ui.Icon(card, Art.Icon("gift"), 200); Fx.Breathe(gi.transform, 0.06f, 0.9f);
            Ui.Label(card, Loc.T("gift.title"), 60, Theme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Label(card, free ? Loc.T("gift.free") : Loc.T("gift.inside"), 40, Theme.InkSoft, TextAnchor.MiddleCenter);
            var row = Ui.HStack(card, 12, 0, TextAnchor.MiddleCenter);
            foreach (var key in pool.Take(6)) Ui.Icon(row, Sprite(key), 100);   // taşmasın: ilk 6 + kalan sayısı
            if (pool.Count > 6) Ui.Label(row, "+" + (pool.Count - 6), 44, Theme.InkSoft, TextAnchor.MiddleCenter, true);
            Analytics.Track("gift_view", ("free", free ? 1 : 0), ("left", pool.Count));
            var label = free ? Loc.T("gift.open_free") : Loc.F("gift.open", ("n", Gift.Cost));
            var b = Ui.Button(card, label, () =>
            {
                if (!free && p.Coins < Gift.Cost) { app.Nav.Close(card); CoinHelp.Open(app, Gift.Cost - p.Coins, Art.Icon("gift"), () => Open(app)); return; }
                var prize = Gift.Open(p, DateTime.Now, new System.Random());
                if (prize == null) return;
                app.Save();
                Analytics.Track("gift_open", ("free", free ? 1 : 0), ("item", prize));
                Audio.Play("purchase_ok", 0.9f); Haptic.Success();
                app.Nav.Close(card);
                var won = app.Nav.Modal(dimTapCloses: true);
                var ic = Ui.Icon(won, Sprite(prize), 260); Fx.Pop(ic.transform, 1.25f, 0.4f);
                Ui.Label(won, Loc.T("gift.got"), 60, Theme.Ink, TextAnchor.MiddleCenter, true);
                Ui.Label(won, Loc.T(prize.StartsWith("theme:") ? "gift.got_theme" : "gift.got_shop"), 40, Theme.InkSoft, TextAnchor.MiddleCenter);
                Ui.Button(won, Loc.T("common.done"), () => { app.Nav.Close(won); app.Nav.Show(new HomeScreen()); });
                Fx.Confetti(app.Nav.Overlay, new Vector2(0, 300), 30);
            }, free ? Theme.Yellow : Theme.Teal, free ? Theme.Ink : Color.white, -1, 150, 54, free ? null : Art.Icon("coin"));
            if (!free) b.GetComponentInChildren<Text>().color = Color.white;
            if (!free && p.Coins < Gift.Cost) Ui.Label(card, Loc.F("shop.need_coins", ("n", Gift.Cost - p.Coins)), 34, Theme.InkSoft, TextAnchor.MiddleCenter);
        }

        private static Sprite Sprite(string key)
        {
            var id = key.Substring(key.IndexOf(':') + 1);
            if (key.StartsWith("theme:")) return Art.Get("oda/tema_" + id);
            return id == "sus_saksi" ? Art.Decor("zemin_saksi") : id == "sus_flama" ? Art.Decor("tavan_flama") : Art.Get("dukkan/" + id);
        }
    }

    /// <summary>Dükkânın önünde yürüyen tasarım: sağa-sola gider, döner, hafifçe zıplar. Dokunulmaz (kart tıklaması bozulmasın).</summary>
    public sealed class Walker : MonoBehaviour
    {
        private RectTransform _rt; private float _min, _max, _speed, _x, _t; private int _dir;
        public void Init(float min, float max, float speed, float phase, bool right)
        {
            _rt = (RectTransform)transform; _min = min; _max = max; _speed = speed;
            _x = Mathf.Lerp(min, max, phase - Mathf.Floor(phase)); _dir = right ? 1 : -1; _t = phase * 10f;
            Apply();
        }
        private void Update()
        {
            if (_rt == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _t += dt; _x += _dir * _speed * dt;
            if (_x > _max) { _x = _max; _dir = -1; }
            if (_x < _min) { _x = _min; _dir = 1; }
            Apply();
        }
        private void Apply()
        {
            float hop = Mathf.Abs(Mathf.Sin(_t * 6f)) * 3f * App.I.K;
            _rt.anchoredPosition = new Vector2(_x, hop);
            _rt.localScale = new Vector3(_dir, 1, 1);
            _rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_t * 6f) * 4f);
        }
    }
}
