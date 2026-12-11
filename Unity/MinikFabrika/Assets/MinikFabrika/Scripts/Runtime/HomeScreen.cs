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
        private static bool _greeted;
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
            var bubble = Ui.Bubble(root, Loc.T("home.vida"), 240 * k); bubble.fontSize = (int)(16 * k);
            ((RectTransform)bubble.transform.parent).Place(x0 + 124 * k, 136 * k, 248 * k, 72 * k);
            if (!_greeted) { _greeted = true; Speech.Say(Loc.T("home.vida")); }

            // Oyun merkezleri: hepsi ana ekranda, resimli büyük kartlar
            // 1) Oyuncak Dükkânı (ana oyun, en büyük)
            var shop = Card(root, x0 + 16 * k, 236 * k, 358 * k, 150 * k, Theme.Teal, () => App.Nav.Show(new ShopScreen()));
            if (p.StarsTotal == 0 && p.ShopDay <= 1 && p.ShopServed == 0) { Coach.Hand(shop.transform, 86 * k); Fx.Breathe(shop.transform, 0.03f, 1.2f); }   // Vida "dükkânı açalım" der: el dükkânı gösterir
            var sl = Ui.Label(shop.transform, Loc.T("shop.title"), (int)(24 * k), Color.white, TextAnchor.UpperLeft, true);
            ((RectTransform)sl.transform).Place(16 * k, 12 * k, 214 * k, 30 * k);
            sl.resizeTextForBestFit = true; sl.resizeTextMinSize = (int)(14 * k); sl.resizeTextMaxSize = (int)(24 * k); sl.horizontalOverflow = HorizontalWrapMode.Wrap; sl.verticalOverflow = VerticalWrapMode.Truncate;
            var sd = Ui.Label(shop.transform, Loc.F("shop.day", ("n", day)) + "  ▶", (int)(20 * k), Theme.Hex("FFF3CC"), TextAnchor.UpperLeft, true);
            ((RectTransform)sd.transform).Place(16 * k, 50 * k, 200 * k, 28 * k);
            var cust = Ui.Image(shop.transform, Art.Get($"musteri/{Dukkan.Customer(day, 0)}_mutlu"), 120 * k, 120 * k, "Cust");
            ((RectTransform)cust.transform).Place(228 * k, 14 * k, 120 * k, 120 * k);
            for (int i = 0; i < 3; i++)
            {
                var toy = Ui.Image(shop.transform, Art.Part(new[] { "top", "blok", "araba" }[i], new[] { "red", "purple", "blue" }[i]), 40 * k, 40 * k, "Toy");
                ((RectTransform)toy.transform).Place((16 + i * 46) * k, 96 * k, 40 * k, 40 * k);
            }
            Fx.Breathe(shop.transform, 0.025f, 1.3f);

            // 2) Fabrika bulmacaları, 3) Atölye, 4) Oyun odası
            float cw = 112 * k, cy = 398 * k, ch = 150 * k;
            Small(root, x0 + 16 * k, cy, cw, ch, Theme.Yellow, Art.Get("dukkan/fabrika"), Loc.T("shop.factory"), () => App.GoFactory());
            Small(root, x0 + 139 * k, cy, cw, ch, Theme.Hex("BDE7F7"), Art.Icon("badge_workshop"), Loc.T("atl.button"), () =>
            {
                if (!Atolye.IsOpen(p)) { App.Nav.Toast(Loc.F("atl.locked", ("n", Atolye.UnlockAfterLevel))); App.GoFactory(); return; }
                FactoryScreen.StartWorkshop(App);
            }, !Atolye.IsOpen(p));
            Small(root, x0 + 262 * k, cy, cw, ch, Theme.Hex("FFD6E0"), Art.Get("dukkan/oyun_odasi"), Loc.T("shop.playroom"), () => App.Nav.Show(new PlayroomScreen()));

            // jeton + koleksiyon + rekor
            var stats = Ui.HStack(root, 12 * k, 0, TextAnchor.MiddleCenter);
            stats.Place(x0 + 20 * k, 566 * k, 350 * k, 48 * k);
            Ui.Pill(stats, Art.Icon("coin"), Fmt.N(p.Coins), 112 * k, 44 * k);
            Ui.Pill(stats, Art.Get("dukkan/sandik"), $"{p.ShopToys.Count}/{Dukkan.TotalToys}", 112 * k, 44 * k);
            if (p.PlayBest > 0 && !p.Little) Ui.Pill(stats, Art.Icon("trophy"), p.PlayBest.ToString(), 90 * k, 44 * k);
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

            // küçük: ayarlar, ebeveyn
            var bottom = Ui.HStack(root, 16 * k, 0, TextAnchor.MiddleCenter);
            bottom.Place(x0 + (tall ? 20 : 195) * k, (Hd - 80) * k, (tall ? 350 : 175) * k, 56 * k);
            Ui.IconButton(bottom, Art.Icon("gear"), Loc.T("factory.settings"), () => App.Nav.Show(new SettingsScreen()), 52 * k);
            Ui.IconButton(bottom, Art.Icon("key"), Loc.T("factory.parent"), () => ParentGateModal.Open(App, () => App.Nav.Show(new ParentScreen())), 52 * k);
            Fx.To(root, 1.2f, Ease.Linear, _ => { }, () => { if (!Closed && App.Nav.Current == this) DailyUi.OnHome(App); }, 0, "remind");   // takvim → görevler; ya da hatırlatma sorusu
        }

        public override bool OnBack() => false;

        private static Image Card(RectTransform root, float x, float y, float w, float h, Color bg, System.Action onTap)
        {
            var box = Ui.Box(root, "Card", bg); Ui.Depth(box, bg, 6); Ui.InkLine(box, 4);
            ((RectTransform)box.transform).Place(x, y, w, h);
            var b = box.gameObject.AddComponent<Button>(); b.targetGraphic = box;
            b.onClick.AddListener(() => { Audio.Click(); Haptic.Tick(); onTap(); });
            return box;
        }

        /// <summary>Küçük oyun merkezi kartı: büyük resim + ad (okumayan çocuk resimden tanır).</summary>
        private void Small(RectTransform root, float x, float y, float w, float h, Color bg, Sprite icon, string label, System.Action onTap, bool locked = false)
        {
            float k = App.K;
            var c = Card(root, x, y, w, h, bg, onTap);
            var ic = Ui.Image(c.transform, icon, 78 * k, 78 * k, "Icon");
            ((RectTransform)ic.transform).Place((w / k - 78) / 2 * k, 14 * k, 78 * k, 78 * k);
            if (locked) { ic.color = new Color(1, 1, 1, 0.5f); var lk = Ui.Image(c.transform, Art.Icon("lock"), 30 * k, 30 * k, "Lock"); ((RectTransform)lk.transform).Place(w - 38 * k, 8 * k, 30 * k, 30 * k); }
            var t = Ui.Label(c.transform, label, (int)(15 * k), Theme.Ink, TextAnchor.MiddleCenter, true);
            ((RectTransform)t.transform).Place(4 * k, 96 * k, w - 8 * k, h - 100 * k);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = (int)(11 * k); t.resizeTextMaxSize = (int)(15 * k);
        }   // ana ekranda geri: sistem (uygulamadan çıkış)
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
}
