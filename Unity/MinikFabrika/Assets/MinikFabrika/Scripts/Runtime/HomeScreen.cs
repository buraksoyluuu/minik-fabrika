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
        private bool _busy; private Text _coins;
        public override void Build(RectTransform root)
        {
            float k = App.K, x0 = App.PadX, Hd = App.Height / k;
            var p = App.Profile;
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
                var next = Sirada.Next(p, System.DateTime.Now);
                bubble.text = Loc.T("next." + next) + "  ▶";
                var bb = bubble.transform.parent.gameObject.AddComponent<Button>(); bb.transition = Selectable.Transition.None;
                bb.onClick.AddListener(() =>
                {
                    if (_busy) return; Audio.Click();
                    if (next == "build") { var rb = Kasaba.Buildings.FirstOrDefault(x => Kasaba.StateOf(App.Profile, x) == Kasaba.State.Ready); if (rb != null) { BuildModal(rb); return; } }
                    GameNav.Go(App, next);
                });
                Fx.Breathe(bubble.transform.parent, 0.03f, 1.3f);
                if (_nextSaid != next) { _nextSaid = next; Fx.To(root, 0.8f, Ease.Linear, _ => { }, () => { if (!Closed) Speech.Say(Loc.T("next." + next)); }, 0, "nextsay"); }
            }

            // Minik Kasaba: oyun merkezleri bina; her bina çocuğun işiyle büyür (Kasaba.cs). Resimli büyük kartlar.
            Analytics.RefreshProps(p);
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

            // jeton + koleksiyon + rekor
            var stats = Ui.HStack(root, 12 * k, 0, TextAnchor.MiddleCenter);
            stats.Place(x0 + 20 * k, 566 * k, 350 * k, 48 * k);
            _coins = Ui.Pill(stats, Art.Icon("coin"), Fmt.N(p.Coins), 112 * k, 44 * k);
            // kasabayı süsle: uzun vadeli hedef + jeton harcama yeri (çocuğun kendi kasabası)
            var deco = Ui.IconButton(stats, Art.Get("kasaba/deco_agac"), Loc.T("decor.title"), () => { if (!_busy) DecorModal(); }, 48 * k, Theme.Panel);
            if (Bag.Decor.Any(d => !Bag.DecorOwned(p, d.id) && Bag.DecorUnlocked(p, d.id) && p.Coins >= d.cost)) Fx.Breathe(deco.transform, 0.08f, 0.9f);
            // ana ekranda tek sayaç: jeton (koleksiyon ve rekor ebeveyn köşesinde / kendi ekranlarında)
            // görev + hediye ikinci satırda (tek satıra sığmıyor, sağdakiler ekran dışına taşıyordu)
            // kısa ekranda alttaki ayarlar satırına girer (üst üste binmesin)
            bool tall = Hd >= 770;
            var extras = Ui.HStack(root, tall ? 20 * k : 16 * k, 0, TextAnchor.MiddleCenter);
            extras.Place(x0 + 20 * k, tall ? 626 * k : (Hd - 80) * k, tall ? 350 * k : 175 * k, 56 * k);
            DailyUi.Button(App, extras, 56 * k);   // bugünün görevleri (sandık hazırsa parlar)
            // hediye kutusu: haftada bir bedava, sonra kazanılan jetonla (gerçek parayla satılmaz)
            if (Gift.Pool(p).Count > 0)
            {
                bool free = Gift.FreeReady(p, DateTime.Now);
                var gb = Ui.IconButton(extras, Art.Icon("gift"), Loc.T("gift.title"), () => GiftBox.Open(App), 56 * k, free ? Theme.Yellow : Theme.Panel);
                if (free) { Fx.Breathe(gb.transform, 0.1f, 0.8f); Fx.Shimmer(gb.GetComponent<Image>()); }
            }

            DrawDecor(root, tall);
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

            // küçük: ayarlar, ebeveyn
            var bottom = Ui.HStack(root, 16 * k, 0, TextAnchor.MiddleCenter);
            bottom.Place(x0 + (tall ? 20 : 195) * k, (Hd - 80) * k, (tall ? 350 : 175) * k, 56 * k);
            Ui.IconButton(bottom, Art.Icon("gear"), Loc.T("factory.settings"), () => App.Nav.Show(new SettingsScreen()), 52 * k);
            Ui.IconButton(bottom, Art.Icon("key"), Loc.T("factory.parent"), () => ParentGateModal.Open(App, () => App.Nav.Show(new ParentScreen())), 52 * k);
            Fx.To(root, 1.2f, Ease.Linear, _ => { }, () => { if (!Closed && App.Nav.Current == this) DailyUi.OnHome(App); }, 0, "remind");   // takvim → görevler; ya da hatırlatma sorusu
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
            var st = Stars(c.transform, (w - 3 * 14 * k - 4 * k) / 2, 88 * k, 14 * k, lv);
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
            var row = Ui.Rect(parent, "Level"); row.Place(x, y, 3 * size + 2 * gap, size);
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

        /// <summary>Büyüt penceresi: şimdiki → sonraki bina, ne yapıldı (✓), jetonla inşa et.</summary>
        private RectTransform _decorLayer;
        /// <summary>Alınan kasaba süsleri: uzun ekranda alt şeritte, kısa ekranda jetonun iki yanında.</summary>
        private void DrawDecor(RectTransform root, bool tall)
        {
            var p = App.Profile; float k = App.K;
            if (_decorLayer != null) UnityEngine.Object.Destroy(_decorLayer.gameObject);
            _decorLayer = Ui.Rect(root, "TownDecor"); _decorLayer.Stretch();
            var owned = Bag.Decor.Where(d => Bag.DecorOwned(p, d.id)).Select(d => d.id).ToList();
            float x0 = App.PadX, size = (tall ? 50 : 38) * k;
            for (int i = 0; i < owned.Count; i++)
            {
                float x, y;
                if (tall) { x = x0 + 20 * k + i * (350 * k / 6f) + (350 * k / 6f - size) / 2; y = 690 * k; }
                else { if (i >= 4) break; x = x0 + (i < 2 ? 24 + i * 42 : 290 + (i - 2) * 42) * k; y = 570 * k; }
                var im = Ui.Image(_decorLayer, Art.Get("kasaba/deco_" + owned[i]), size, size); im.preserveAspect = true;
                ((RectTransform)im.transform).Place(x, y, size, size);
                string id = owned[i];
                im.gameObject.AddComponent<Button>().onClick.AddListener(() => { Audio.Play("pop"); Haptic.Tick(); Fx.Pop(im.transform, 1.25f); });
            }
        }

        /// <summary>Süsleme penceresi: 6 süs, fiyat, kilit (kasaba büyüyünce açılır). Ceza yok, süre yok.</summary>
#if MF_QA
        public void QaDecor() => DecorModal();
#endif
        private void DecorModal()
        {
            var p = App.Profile;
            var card = App.Nav.Modal(true);
            Ui.Label(card, Loc.T("decor.title"), 52, Theme.Ink, TextAnchor.MiddleCenter, true);
            Speech.Say(Loc.T("decor.say"));
            for (int r = 0; r < 2; r++)
            {
                var row = Ui.HStack(card, 20, 0, TextAnchor.MiddleCenter);
                for (int c = 0; c < 3; c++)
                {
                    var d = Bag.Decor[r * 3 + c];
                    bool own = Bag.DecorOwned(p, d.id), open = Bag.DecorUnlocked(p, d.id), afford = p.Coins >= d.cost;
                    var cell = Ui.VStack(row, 6, 10, TextAnchor.UpperCenter); Ui.Size(cell.gameObject, 270, 330);
                    var bg = cell.gameObject.AddComponent<Image>(); bg.sprite = Art.Round; bg.type = Image.Type.Sliced;
                    bg.color = own ? Theme.A(Theme.Teal, 0.18f) : Theme.A(Color.white, 0.9f);
                    var art = Ui.Icon(cell, Art.Get("kasaba/deco_" + d.id), 200, open ? (Color?)null : new Color(1, 1, 1, 0.35f));
                    if (own) Ui.Label(cell, "✓", 48, Theme.Teal, TextAnchor.MiddleCenter, true);
                    else if (!open) Ui.Icon(cell, Art.Icon("lock"), 56);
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
                            App.Nav.Close(card); _coins.text = Fmt.N(p.Coins); DrawDecor(Root, App.Height / App.K >= 770);
                            Speech.Say(Loc.T("decor.done"));
                        }, afford ? Theme.Yellow : Theme.Neutral, Theme.Ink, 220, 76, 34, Art.Icon("coin"));
                        if (afford) Fx.Breathe(b.transform, 0.05f, 1f);
                    }
                }
            }
            Ui.Label(card, Loc.T("decor.hint"), 32, Theme.InkSoft, TextAnchor.MiddleCenter);
            Ui.Button(card, Loc.T("common.ok"), () => App.Nav.Close(card), Theme.Panel, Theme.Ink, -1, 100, 40);
        }

        public void QaGrow(string b) => BuildModal(b);
        public void QaReward(string b) => Reward(b, b == "oyun" ? "orman" : null);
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
                string gatePart = b == "atolye" ? (lv + 1 == 2 ? "gozluk" : "kulak") : null;
                bool partNew = gatePart != null && !Kasaba.PartGateOpen(p, gatePart);
                bool themeNew = b == "oyun" && Catalog.PlayThemes.Any(t => !p.PlayThemes.Contains(t.id));
                string rk = b == "atolye" ? (partNew ? "town.reward.atolye" : "town.reward.look") : b == "oyun" ? (themeNew ? "town.reward.oyun" : "town.reward.look") : "town.reward." + b;
                var rw = Ui.HStack(card, 14, 0, TextAnchor.MiddleCenter);
                Sprite rs = partNew ? Art.Get(Tasarim.ArtOf(gatePart)) : themeNew ? Art.Get("oda/tema_" + Catalog.PlayThemes.First(t => !p.PlayThemes.Contains(t.id)).id) : b == "vitrin" ? Art.Icon("star") : rk == "town.reward.look" ? Art.Icon("sparkle") : Art.Icon("coin");
                var ri = Ui.Icon(rw, rs, 84, partNew ? (Color?)DesignView.Tint("yellow") : null); Fx.Breathe(ri.transform, 0.06f, 1f);
                Ui.Label(rw, Loc.T(rk), 36, Theme.Teal, TextAnchor.MiddleLeft, true);
            }
            if (st == Kasaba.State.NeedCoins)
            {
                var m = Loc.F("town.need_coins", ("n", cost - p.Coins));
                Ui.Label(card, m, 40, Theme.InkSoft, TextAnchor.MiddleCenter, true);
                Speech.Say(Loc.T("town.need_coins_say"));   // sayılı cümle seslendirilemez: genel cümle
                AdUi.TopUpButton(card, App, () => { App.Nav.Close(card); if (_coins != null) _coins.text = Fmt.N(App.Profile.Coins); foreach (var x in Kasaba.Buildings) BuildBadge(x); BuildModal(b); });
                Ui.Button(card, Loc.T("common.ok"), () => App.Nav.Close(card), Theme.Neutral, Theme.Ink, -1, 120, 44);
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
                var msg = Loc.T("town.built." + b);
                App.Nav.Toast(msg, 3f); Speech.Say(msg);
                if (_bubble != null) _bubble.text = msg;   // "büyümeye hazır" eski kalmasın
                foreach (var h in crt.parent.GetComponentsInChildren<Image>()) if (h != null && h.name == "CoachHand") Destroy(h.gameObject);
                foreach (var x in Kasaba.Buildings) BuildBadge(x);   // jeton azaldı: diğer rozetler güncellenir
                _busy = false;
                string gift = Kasaba.LastTheme;
                if (newParts.Count > 0) Fx.To(card, 0.01f, Ease.Linear, _ => { }, () => { if (!Closed) NewParts(newParts); }, 2.2f, "newparts");
                else if (b != "atolye") Fx.To(card, 0.01f, Ease.Linear, _ => { }, () => { if (!Closed) Reward(b, gift); }, 2.2f, "reward");
            }, 1.6f, "built");
        }

        /// <summary>Bina büyüdü: ne kazandığını göster ve "Git, bak!" ile o binaya götür.</summary>
        private void Reward(string b, string theme)
        {
            if (b == "oyun" && theme == null) return;   // tüm temalar zaten vardı: yalnız görünüm büyüdü
            var p = App.Profile;
            var card = App.Nav.Modal(true);
            var ic = Ui.Icon(card, b == "oyun" ? Art.Get("oda/tema_" + theme) : b == "vitrin" ? Art.Icon("star") : Art.Icon("coin"), 220); Fx.Pop(ic.transform, 1.2f, 0.4f);
            var m = Loc.T("town.got." + b);
            Ui.Label(card, m, 46, Theme.Ink, TextAnchor.MiddleCenter, true);
            Speech.Say(m); Audio.Play("new_item");
            var go = Ui.Button(card, Loc.T("town.go_look"), () =>
            {
                App.Nav.Close(card);
                if (b == "oyun") { p.PlayTheme = theme; App.Save(); App.Nav.Show(new PlayroomScreen()); }
                else if (b == "vitrin") App.Nav.Show(new VitrinScreen());
                else if (b == "fabrika") App.GoFactory();
                else App.Nav.Show(new ShopScreen());
            }, Theme.Teal, Color.white, -1, 140, 50, Art.Icon("play"));
            go.GetComponentInChildren<Text>().color = Color.white;
            Ui.Button(card, Loc.T("common.ok"), () => App.Nav.Close(card), Theme.Neutral, Theme.Ink, -1, 110, 40);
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
                if (!free && p.Coins < Gift.Cost) { Audio.Play("ui_locked", 0.7f); app.Nav.Toast(Loc.F("shop.need_coins", ("n", Gift.Cost - p.Coins))); return; }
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
