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

            var title = Ui.Label(root, Loc.T("app.name"), (int)(46 * k), Theme.Ink, TextAnchor.MiddleCenter, true);
            ((RectTransform)title.transform).Place(x0, 70 * k, 390 * k, 70 * k);
            title.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -3 * k);

            // Vida ortada, iki yanda müşteriler
            int day = System.Math.Max(1, p.ShopDay);
            var left = Ui.Image(root, Art.Get($"musteri/{Dukkan.Customer(day, 0)}_mutlu"), 120 * k, 120 * k, "L");
            ((RectTransform)left.transform).Place(x0 + 14 * k, 250 * k, 120 * k, 120 * k);
            var right = Ui.Image(root, Art.Get($"musteri/{Dukkan.Customer(day, 1)}_idle"), 120 * k, 120 * k, "R");
            ((RectTransform)right.transform).Place(x0 + 256 * k, 250 * k, 120 * k, 120 * k);
            Fx.Breathe(left.transform, 0.04f, 1.3f); Fx.Breathe(right.transform, 0.04f, 1.6f);
            var vida = Ui.Image(root, Art.Vida("mutlu"), 190 * k, 190 * k, "Vida"); vida.raycastTarget = true;
            ((RectTransform)vida.transform).Place(x0 + 100 * k, 170 * k, 190 * k, 190 * k);
            Fx.Breathe(vida.transform, 0.05f, 1.2f);
            var vb = vida.gameObject.AddComponent<Button>(); vb.transition = Selectable.Transition.None;
            vb.onClick.AddListener(() => { Speech.Say(Loc.T("home.vida")); Fx.Pop(vida.transform, 1.1f, 0.25f); });
            if (!_greeted) { _greeted = true; Speech.Say(Loc.T("home.vida")); }

            // büyük oyna düğmesi
            var play = Ui.Button(root, Loc.T("home.play") + "\n" + Loc.F("shop.day", ("n", day)), () => App.Nav.Show(new ShopScreen()), Theme.Teal, Color.white, -1, 150, 56, Art.Icon("play"));
            ((RectTransform)play.transform).Place(x0 + 40 * k, 420 * k, 310 * k, 96 * k);
            play.GetComponentInChildren<Text>().color = Color.white;
            Fx.Breathe(play.transform, 0.04f, 1.1f);

            var room = Ui.Button(root, Loc.T("shop.playroom"), () => App.Nav.Show(new PlayroomScreen()), Theme.Yellow, Theme.Ink, -1, 150, 44, Art.Get("dukkan/oyun_odasi"));
            ((RectTransform)room.transform).Place(x0 + 40 * k, 534 * k, 310 * k, 76 * k);

            // jeton + koleksiyon
            var stats = Ui.HStack(root, 12 * k, 0, TextAnchor.MiddleCenter);
            stats.Place(x0 + 20 * k, 630 * k, 350 * k, 48 * k);
            Ui.Pill(stats, Art.Icon("coin"), Fmt.N(p.Coins), 130 * k, 44 * k);
            Ui.Pill(stats, Art.Get("dukkan/sandik"), $"{p.ShopToys.Count}/{Dukkan.TotalToys}", 130 * k, 44 * k);
            if (p.PlayBest > 0) Ui.Pill(stats, Art.Icon("trophy"), p.PlayBest.ToString(), 90 * k, 44 * k);

            // küçük: ayarlar, ebeveyn
            var bottom = Ui.HStack(root, 16 * k, 0, TextAnchor.MiddleCenter);
            bottom.Place(x0 + 20 * k, (Hd - 80) * k, 350 * k, 56 * k);
            Ui.IconButton(bottom, Art.Icon("gear"), Loc.T("factory.settings"), () => App.Nav.Show(new SettingsScreen()), 52 * k);
            Ui.IconButton(bottom, Art.Icon("key"), Loc.T("factory.parent"), () => ParentGateModal.Open(App, () => App.Nav.Show(new ParentScreen())), 52 * k);
        }

        public override bool OnBack() => false;   // ana ekranda geri: sistem (uygulamadan çıkış)
    }
}
