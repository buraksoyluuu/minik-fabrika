using System;
using System.Linq;
using MinikFabrika.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MinikFabrika.Game
{
    /// <summary>
    /// 1.6.5: jeton yetmeyince çocuğa yol göster. Eskiden yalnız "N jeton daha lazım" yazısı çıkıyordu (oyun kaydı).
    /// Artık: hedef + ilerleme çubuğu, Vida'nın sesi, en hızlı 3 kazanma yolu (dokununca oraya gider),
    /// isteğe bağlı reklam (+15) ve ebeveyn kilidi arkasında jeton paketi.
    /// </summary>
    public static class CoinHelp
    {
        public static void Open(App app, int need, Sprite target, Action after = null)
        {
            var p = app.Profile;
            if (need <= 0) { after?.Invoke(); return; }
            Analytics.Track("coin_help", ("need", need));
            Audio.Play("ui_locked", 0.6f);
            var card = app.Nav.Modal(true);
            if (target != null) { var ic = Ui.Icon(card, target, 170); Fx.Breathe(ic.transform, 0.05f, 1.1f); }
            Ui.Label(card, Loc.F("coins.need", ("n", need)), 50, Theme.Ink, TextAnchor.MiddleCenter, true);
            // hedefe ne kadar kaldı: dolan çubuk (sayı okuyamayan da görür)
            var bar = Ui.Rect(card, "Goal"); Ui.Size(bar.gameObject, 700, 46);
            var set = Ui.Bar(bar, 40, Theme.Yellow, Theme.Neutral);
            set(Mathf.Clamp01(p.Coins / (float)Math.Max(1, p.Coins + need)));
            Speech.Say(Loc.T("coins.need_say"));
            Ui.Label(card, Loc.T("coins.ways"), 36, Theme.InkSoft, TextAnchor.MiddleCenter, true);
            foreach (var (way, coins) in CoinWays.For(p).Take(3))
            {
                string w = way;
                var b = Ui.Button(card, Loc.F("coins.way." + way, ("n", coins)), () =>
                {
                    app.Nav.Close(card); Analytics.Track("coin_help_go", ("way", w));
                    GameNav.Go(app, w == "playroom" ? "playroom" : w);
                }, w == CoinWays.For(p)[0].way ? Theme.Yellow : Theme.Panel, Theme.Ink, -1, 110, 40, WayIcon(w));
                if (w == CoinWays.For(p)[0].way) Fx.Breathe(b.transform, 0.04f, 1.1f);
            }
            AdUi.TopUpButton(card, app, () => { app.Nav.Close(card); after?.Invoke(); });
            // büyüğüne sor: satın alma yalnız ebeveyn kilidinin arkasında; çocuğa fiyat gösterilmez
            Ui.Button(card, Loc.T("coins.ask_parent"), () =>
            {
                Analytics.Track("coin_help_parent");
                ParentGateModal.Open(app, () => CoinShop.Open(app, after));
            }, new Color(0, 0, 0, 0), Theme.InkSoft, -1, 70, 32, Art.Icon("key"));
            Ui.Button(card, Loc.T("common.ok"), () => app.Nav.Close(card), Theme.Neutral, Theme.Ink, -1, 90, 36);
        }

        static Sprite WayIcon(string w) => w == "shop" ? Art.Get("dukkan/sandik") : w == "factory" ? Art.Icon("play") : w == "playroom" ? Art.Get("dukkan/oyun_odasi") : Art.Icon("badge_workshop");
    }

    /// <summary>Ebeveyn için jeton paketleri (tüketilebilir satın alma). Yalnız ebeveyn kilidinden sonra açılır.</summary>
    public static class CoinShop
    {
        public static void Open(App app, Action after = null)
        {
            Analytics.Track("coinshop_view", ("ready", Shop.Ready ? 1 : 0));
            var card = app.Nav.Modal(true);
            Ui.Icon(card, Art.Icon("coin"), 120);
            Ui.Label(card, Loc.T("coinshop.title"), 56, Theme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Label(card, Loc.T("coinshop.sub"), 34, Theme.InkSoft, TextAnchor.MiddleCenter, true);
            bool any = false;
            for (int i = 0; i < CoinPacks.All.Length; i++)
            {
                var (id, coins) = CoinPacks.All[i];
                string price = Shop.PriceOf(id);
                if (!Shop.Ready || string.IsNullOrEmpty(price)) continue;
                any = true;
                string pid = id; int c = coins;
                var b = Ui.Button(card, Loc.F("coinshop.pack", ("n", coins), ("price", price)), () =>
                {
                    Shop.Buy(pid, res =>
                    {
                        if (res == Shop.Result.Ok)
                        {
                            app.Nav.Close(card); Audio.Play("coins"); Haptic.Success();
                            Fx.Confetti(app.Nav.Overlay, new Vector2(0, 300), 40);
                            app.Nav.Toast(Loc.F("coinshop.got", ("n", c)), 3f);
                            after?.Invoke();
                        }
                        else if (res != Shop.Result.Unavailable)
                            app.Nav.Confirm(Loc.T(res == Shop.Result.Pending ? "iap.pending_title" : "iap.fail_title"), Loc.T(res == Shop.Result.Pending ? "iap.pending_body" : "iap.fail_body"), Loc.T("iap.back"), null, null, null);
                        else app.Nav.Toast(Loc.T("iap.unavailable"));
                    });
                }, i == 1 ? Theme.Yellow : Theme.Panel, Theme.Ink, -1, 120, 42, Art.Icon("coin"));
                if (i == 1)
                {
                    var tag = Ui.Box(b.transform, "Best", Theme.Red, 0, 0, Art.Pill); var trt = (RectTransform)tag.transform;
                    trt.anchorMin = trt.anchorMax = new Vector2(1, 1); trt.pivot = new Vector2(1, 0.5f); trt.sizeDelta = new Vector2(240, 50); trt.anchoredPosition = new Vector2(-20, 0);
                    var tl = Ui.Label(tag.transform, Loc.T("coinshop.popular"), 26, Color.white, TextAnchor.MiddleCenter, true); ((RectTransform)tl.transform).Stretch();
                }
            }
            if (!any) Ui.Label(card, Loc.T("iap.unavailable"), 34, Theme.InkSoft, TextAnchor.MiddleCenter);
            Ui.Label(card, Loc.T("coinshop.note"), 28, Theme.InkSoft, TextAnchor.MiddleCenter, true);
            Ui.Button(card, Loc.T("common.ok"), () => app.Nav.Close(card), Theme.Neutral, Theme.Ink, -1, 90, 36);
        }
    }

    /// <summary>Hafif ortam parçacıkları (kar, yıldız, kabarcık, çiçek yaprağı, yağmur, konfeti): haftalık tema ve gün olayı.</summary>
    public static class Ambient
    {
        public static void Start(RectTransform layer, string kind, float k, Func<bool> alive)
        {
            if (layer == null || string.IsNullOrEmpty(kind)) return;
            float every = kind == "yagmur" ? 0.18f : kind == "parti" ? 0.35f : 0.9f;
            void Spawn()
            {
                if (layer == null || !alive()) return;
                One(layer, kind, k);
                Fx.To(layer, every, Ease.Linear, _ => { }, Spawn, 0, "amb_" + kind);
            }
            Spawn();
        }

        static void One(RectTransform layer, string kind, float k)
        {
            float W = layer.rect.width > 1 ? layer.rect.width : App.I.Width, H = layer.rect.height > 1 ? layer.rect.height : App.I.Height;
            Sprite sp; Color c; float size; bool up = false, spin = false;
            switch (kind)
            {
                case "kis": sp = Art.Icon("sparkle"); c = Color.white; size = 18; spin = true; break;
                case "uzay": case "yildiz": sp = Art.Icon("star"); c = Theme.A(Color.white, 0.8f); size = 14; break;
                case "deniz": sp = Art.Round; c = Theme.A(Color.white, 0.55f); size = 16; up = true; break;
                case "bahar": sp = Art.Icon("sparkle"); c = Theme.Hex("FF8FB1"); size = 18; spin = true; break;
                case "yagmur": sp = Art.Pill; c = Theme.A(Theme.Hex("6FB7FF"), 0.7f); size = 6; break;
                default: sp = Art.Round; c = new[] { Theme.Red, Theme.Yellow, Theme.Teal, Theme.Blue }[UnityEngine.Random.Range(0, 4)]; size = 12; break;
            }
            var img = Ui.Image(layer, sp, size * k, (kind == "yagmur" ? 26 : size) * k, "Amb"); img.color = c; img.raycastTarget = false;
            var rt = (RectTransform)img.transform; rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0.5f, 0.5f);
            float x = UnityEngine.Random.Range(0f, W), dur = kind == "yagmur" ? 1.1f : UnityEngine.Random.Range(4f, 7f), drift = UnityEngine.Random.Range(-40f, 40f) * k;
            var from = new Vector2(x, up ? -H - 20 * k : 20 * k); var to = new Vector2(x + drift, up ? 20 * k : -H - 20 * k);
            if (kind == "uzay" || kind == "yildiz") { from = new Vector2(x, -UnityEngine.Random.Range(0f, H * 0.55f)); to = from; dur = 2.2f; }
            Fx.To(rt, dur, Ease.Linear, t =>
            {
                if (rt == null) return;
                rt.anchoredPosition = Vector2.Lerp(from, to, t) + new Vector2(Mathf.Sin(t * 6f) * 10f * k, 0);
                if (spin) rt.localRotation = Quaternion.Euler(0, 0, t * 360f);
                if (kind == "uzay" || kind == "yildiz") { float a = Mathf.Sin(t * Mathf.PI); rt.localScale = Vector3.one * (0.5f + a); img.color = Theme.A(c, a); }
            }, () => { if (rt != null) UnityEngine.Object.Destroy(rt.gameObject); });
        }
    }

    /// <summary>Tasarımın canlanma hareketi (Design.Mot): zıpla, dön, salla, uç. Canlı (live) çizimlerde döngü.</summary>
    public sealed class MotionLife : MonoBehaviour
    {
        public string Mot; private RectTransform _rt; private Vector2 _base; private float _t0;
        public static void Attach(RectTransform rt, string mot)
        {
            if (rt == null || string.IsNullOrEmpty(mot)) return;
            var m = rt.gameObject.GetComponent<MotionLife>() ?? rt.gameObject.AddComponent<MotionLife>();
            m.Mot = mot; m._rt = rt; m._base = rt.anchoredPosition; m._t0 = Time.unscaledTime + UnityEngine.Random.Range(0f, 1f);
        }
        private void Update()
        {
            if (_rt == null) return;
            float t = Time.unscaledTime - _t0, s = _rt.rect.height;
            switch (Mot)
            {
                case "zipla": _rt.anchoredPosition = _base + new Vector2(0, Mathf.Abs(Mathf.Sin(t * 3.2f)) * s * 0.12f); break;
                case "don": _rt.localRotation = Quaternion.Euler(0, 0, -t * 90f); break;
                case "salla": _rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 5f) * 12f); break;
                case "ucus": _rt.anchoredPosition = _base + new Vector2(Mathf.Sin(t * 1.3f) * s * 0.06f, Mathf.Sin(t * 2.1f) * s * 0.1f); break;
            }
        }
    }

    /// <summary>Gövde deseni (Design.Pat): gövdenin şekliyle maskelenmiş noktalar, çizgiler, yıldızlar ya da kalpler. Yeni çizim gerektirmez.</summary>
    public static class Pattern
    {
        public static readonly string[] All = { "", "nokta", "cizgi", "yildiz", "kalp" };
        public static void Apply(Image body, string pat, float size)
        {
            if (body == null || string.IsNullOrEmpty(pat)) return;
            var mask = body.gameObject.GetComponent<Mask>() ?? body.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
            var layer = Ui.Rect(body.transform, "Pattern"); layer.anchorMin = layer.anchorMax = new Vector2(0.5f, 0.5f); layer.sizeDelta = new Vector2(size, size); layer.anchoredPosition = Vector2.zero;
            if (pat == "cizgi")
            {
                layer.localRotation = Quaternion.Euler(0, 0, 35);
                for (int i = -4; i <= 4; i++)
                {
                    var st = Ui.Box(layer, "S", Theme.A(Color.white, 0.42f)); st.raycastTarget = false;
                    var r = (RectTransform)st.transform; r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f); r.sizeDelta = new Vector2(size * 1.8f, size * 0.07f); r.anchoredPosition = new Vector2(0, i * size * 0.16f);
                }
                return;
            }
            Sprite sp = pat == "nokta" ? Art.Round : pat == "yildiz" ? Art.Icon("star") : Art.Get("atolye/kalp");
            float cell = size * 0.2f, dot = pat == "nokta" ? size * 0.09f : size * 0.13f;
            for (int y = -3; y <= 3; y++)
                for (int x = -3; x <= 3; x++)
                {
                    var im = Ui.Image(layer, sp, dot, dot, "D"); im.raycastTarget = false; im.preserveAspect = true;
                    im.color = Theme.A(Color.white, pat == "nokta" ? 0.55f : 0.6f);
                    var r = (RectTransform)im.transform; r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                    r.anchoredPosition = new Vector2(x * cell + (y % 2 == 0 ? 0 : cell * 0.5f), y * cell);
                }
        }
    }

    /// <summary>Müşteri albümü: her hayvanın mutlu müşteri sayısı ve ödülleri (5 / 15 / 30).</summary>
    public static class AlbumModal
    {
        public static void Open(App app, Action changed = null)
        {
            var p = app.Profile;
            Analytics.Track("album_view", ("claimable", Album.Claimable(p).Count));
            var card = app.Nav.Modal(true);
            Ui.Label(card, Loc.T("album.title"), 56, Theme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Label(card, Loc.T("album.sub"), 32, Theme.InkSoft, TextAnchor.MiddleCenter, true);
            Speech.Say(Loc.T("album.sub"));
            foreach (var a in Dukkan.Animals)
            {
                var row = Ui.HStack(card, 14, 0, TextAnchor.MiddleLeft);
                int n = Album.Count(p, a), step = Album.NextStep(p, a);
                var face = Ui.Icon(row, Art.Get($"musteri/{a}_" + (n > 0 ? "mutlu" : "idle")), 110);
                if (n == 0) face.color = Theme.A(Color.white, 0.45f);
                var col = Ui.VStack(row, 6, 0, TextAnchor.MiddleLeft); Ui.Size(col.gameObject, 420, 100);
                int goal = step < 0 ? Album.Steps[Album.Steps.Length - 1] : Album.Steps[step];
                Ui.Label(col, $"{Math.Min(n, goal)} / {goal}", 34, Theme.Ink, TextAnchor.MiddleLeft, true);
                var bar = Ui.Rect(col, "Bar"); Ui.Size(bar.gameObject, 400, 26);
                Ui.Bar(bar, 22, Theme.Teal, Theme.Neutral)(Mathf.Clamp01(n / (float)goal));
                var hearts = Ui.HStack(row, 4, 0, TextAnchor.MiddleCenter);
                for (int i = 0; i < Album.Steps.Length; i++) Ui.Icon(hearts, Art.Get("dukkan/kalp"), 44).color = p.AlbumGot.Contains(a + ":" + i) ? Color.white : Theme.A(Color.white, 0.25f);
                if (step >= 0 && n >= Album.Steps[step])
                {
                    string aa = a; int ss = step;
                    var b = Ui.Button(row, "+" + Album.Rewards[step], () =>
                    {
                        int got = Album.Claim(app.Profile, aa, ss);
                        if (got <= 0) return;
                        app.Save(); Audio.Play("coins"); Haptic.Success(); Fx.Confetti(app.Nav.Overlay, new Vector2(0, 200), 30);
                        Analytics.Track("album_claim", ("animal", aa), ("step", ss));
                        app.Nav.Close(card); changed?.Invoke(); Open(app, changed);
                    }, Theme.Yellow, Theme.Ink, 150, 70, 34, Art.Icon("coin"));
                    Fx.Breathe(b.transform, 0.08f, 0.8f);
                }
            }
            Ui.Button(card, Loc.T("common.ok"), () => app.Nav.Close(card), Theme.Neutral, Theme.Ink, -1, 90, 36);
        }
    }
}
