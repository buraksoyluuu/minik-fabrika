using System;
using MinikFabrika.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MinikFabrika.Game
{
    /// <summary>
    /// Oyunlar arası geçiş: altta büyük, resimli düğmeler (ev, dükkân, fabrika, atölye, oyun odası, vitrin).
    /// Üstteki küçük ev düğmesine uzanamayan çocuk buradan geçer. Bulunulan oyun vurgulanır.
    /// Ayrıca "sıradaki adım" gezinmesi (Sirada anahtarı → ekran) burada.
    /// </summary>
    public static class GameNav
    {
        private static (string key, Sprite art, Action go)[] Items(App app)
        {
            int L(string b) => Math.Max(1, Kasaba.LevelOf(app.Profile, b));
            var items = new (string key, Sprite art, Action go)[]
            {
                ("home", Art.Icon("home"), () => app.Nav.Show(new HomeScreen())),
                ("dukkan", Art.Get("kasaba/dukkan_" + L("dukkan")), () => app.Nav.Show(new ShopScreen())),
                ("fabrika", Art.Get("kasaba/fabrika_" + L("fabrika")), () => app.GoFactory()),
                ("atolye", Art.Get("kasaba/atolye_" + L("atolye")), () => FactoryScreen.StartWorkshop(app)),
                ("oyun", Art.Get("kasaba/oyun_" + L("oyun")), () => app.Nav.Show(new PlayroomScreen())),
                ("vitrin", Art.Get("kasaba/vitrin_" + L("vitrin")), () => app.Nav.Show(new VitrinScreen())),
            };
            if (Loc.Rtl) Array.Reverse(items);   // sağdan sola dilde ev sağda
            return items;
        }

        private static void Tile(Transform b, (string key, Sprite art, Action go) it, string current, float icon, Action before)
        {
            var ic = Ui.Image(b, it.art, icon, icon); ic.preserveAspect = true; ic.raycastTarget = false;
            if (it.key == current) return;
            var go = it.go; string key = it.key;
            b.gameObject.AddComponent<Button>().onClick.AddListener(() => { Audio.Click(); Haptic.Tick(); Analytics.Track("nav_bar", ("from", current), ("to", key)); before?.Invoke(); go(); });
        }

        public static void Build(RectTransform parent, App app, string current, float yTop, float height)
        {
            float k = app.K, x0 = app.PadX;
            var items = Items(app);
            float gap = 6 * k, w = (366 * k - gap * (items.Length - 1)) / items.Length;
            var bar = Ui.Rect(parent, "GameNav"); bar.Place(x0 + 12 * k, yTop, 366 * k, height);
            for (int i = 0; i < items.Length; i++)
            {
                bool cur = items[i].key == current;
                var b = Ui.Box(bar, "Nav_" + items[i].key, cur ? Theme.Yellow : Theme.A(Color.white, 0.92f), 0, 0, Art.Round); Ui.InkLine(b, cur ? 4 : 2);
                ((RectTransform)b.transform).Place(i * (w + gap), 0, w, height);
                Tile(b.transform, items[i], current, Mathf.Min(w, height) - 10 * k, null);
            }
        }

        /// <summary>Pencere (modal) içinde aynı geçiş satırı: gün sonu, bölüm sonu, atölye sonu. before: pencereyi kapat.</summary>
        public static void Row(Transform parent, App app, string current, float tile, Action before)
        {
            var row = Ui.HStack(parent, tile * 0.08f, 0, TextAnchor.MiddleCenter);
            row.GetComponent<HorizontalLayoutGroup>().reverseArrangement = false;   // sıra Items'ta ayarlı
            foreach (var it in Items(app))
            {
                bool cur = it.key == current;
                var b = Ui.Box(row, "Nav_" + it.key, cur ? Theme.Yellow : Theme.A(Color.white, 0.92f), 0, 0, Art.Round); Ui.InkLine(b, cur ? 4 : 2);
                Ui.Size(b.gameObject, tile, tile);
                Tile(b.transform, it, current, tile * 0.82f, before);
            }
        }

        /// <summary>Sıradaki adım anahtarına göre ekrana git.</summary>
        public static void Go(App app, string next)
        {
            Analytics.Track("next_step", ("key", next));
            switch (next)
            {
                case "build": app.Nav.Show(new HomeScreen()); break;
                case "order": case "atelier": FactoryScreen.StartWorkshop(app); break;
                case "sell": ShopScreen.SellIndex = Sirada.FirstUnsold(app.Profile); app.Nav.Show(new ShopScreen()); break;
                case "shop": app.Nav.Show(new ShopScreen()); break;
                case "vitrin": app.Nav.Show(new VitrinScreen()); break;
                case "factory": app.GoFactory(); break;
                default: app.Nav.Show(new PlayroomScreen()); break;
            }
        }

        /// <summary>Sonuç ekranları için "sıradaki" düğmesi (bulunulan yere değil, döngüdeki sonraki yere).</summary>
        public static Button NextButton(Transform parent, App app, string here, float w, float h, int font)
        {
            var next = Sirada.Next(app.Profile, DateTime.Now);
            if (next == here || (next == "order" && here == "atelier") || next == "build") next = here == "shop" ? "atelier" : here == "atelier" ? "sell" : "shop";
            var icon = next == "sell" || next == "shop" ? Art.Get("dukkan/sandik") : next == "vitrin" ? Art.Icon("star") : next == "factory" ? Art.Icon("play") : Art.Icon("badge_workshop");
            var b = Ui.Button(parent, Loc.T("next.btn." + next), () => { Audio.Duck(false); Go(app, next); }, Theme.Yellow, Theme.Ink, w, h, font, icon);
            Fx.Breathe(b.transform, 0.03f, 1.2f);
            return b;
        }
    }
}
