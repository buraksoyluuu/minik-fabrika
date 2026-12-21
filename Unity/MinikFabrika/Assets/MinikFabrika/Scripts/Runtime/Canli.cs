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
    /// isteğe bağlı reklam (+15). (1.6.6: jeton satışı kaldırıldı.)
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
            var set = Ui.Bar(card, 40, Theme.Yellow, Theme.Neutral);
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
            Ui.Button(card, Loc.T("common.ok"), () => app.Nav.Close(card), Theme.Neutral, Theme.Ink, -1, 90, 36);
        }

        static Sprite WayIcon(string w) => w == "shop" ? Art.Get("dukkan/sandik") : w == "factory" ? Art.Icon("play") : w == "playroom" ? Art.Get("dukkan/oyun_odasi") : Art.Icon("badge_workshop");
    }

    /// <summary>
    /// 1.6.6: ebeveyn anı. Çocuk ilk oyuncağını (ve 10.'yu) dükkânda satınca, ana ekrana dönüşte ebeveyne tek kart:
    /// çocuğun ne çalıştığı + tek teklif. Satın alma yalnız ebeveyn kapısından sonra; çocuğa fiyat gösterilmez, sesli okunmaz.
    /// </summary>
    public static class ParentMoment
    {
        public static void Due(Profile p, int soldN)
        {
            if (p.HasFull) return;
            if (soldN == 1 || soldN == 10) p.SeenIntros.Add("pm:due" + soldN);
        }
        public static void Show(App app, bool force = false)
        {
            var p = app.Profile;
            if (p.HasFull && !force) return;
            string key = p.SeenIntros.FirstOrDefault(x => x.StartsWith("pm:due") && !p.SeenIntros.Contains("pm:shown" + x.Substring(6)));
            if (key == null && !force) return;
            if (key != null) { p.SeenIntros.Add("pm:shown" + key.Substring(6)); app.Save(); }
            Analytics.Track("pm_view", ("sold", p.Designs.Count(d => d.Sold)));
            var card = app.Nav.Modal(false);
            Ui.Label(card, Loc.T("rate.title"), 44, Theme.InkSoft, TextAnchor.MiddleCenter, true);
            var row = Ui.HStack(card, 16, 0, TextAnchor.MiddleCenter);
            Ui.Icon(row, Art.Vida("mutlu"), 150);
            var d0 = p.Designs.FirstOrDefault(d => d.Sold) ?? p.Designs.FirstOrDefault();
            if (d0 != null) { var h = Ui.Rect(row, "Toy"); Ui.Size(h.gameObject, 170, 170); DesignView.Build(h, d0, 160, "V", true); }
            Ui.Label(card, Loc.T("pm.title"), 46, Theme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Label(card, Loc.T("pm.body"), 34, Theme.InkSoft, TextAnchor.MiddleCenter);
            var yes = Ui.Button(card, Loc.T("pm.parent"), () =>
            {
                Analytics.Track("pm_parent"); app.Nav.Close(card);
                ParentGateModal.Open(app, () => Offer.Open(app));
            }, Theme.Yellow, Theme.Ink, -1, 120, 44, Art.Icon("key"));
            Ui.Button(card, Loc.T("rate.later"), () => { Analytics.Track("pm_later"); app.Nav.Close(card); }, Theme.Neutral, Theme.Ink, -1, 100, 38);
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
            size *= 0.84f;   // gövdenin kalın çizgisinin içinde kalır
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
                Ui.Bar(col, 22, Theme.Teal, Theme.Neutral)(Mathf.Clamp01(n / (float)goal));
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
