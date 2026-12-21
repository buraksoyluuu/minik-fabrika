using System;
using System.Collections.Generic;
using System.Linq;
using MinikFabrika.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MinikFabrika.Game
{
    /// <summary>Sistem durum kartları (Durumlar panosu): çocuğa korkutucu dil ve hata kodu gösterilmez.</summary>
    public static class States
    {
        public static void Show(App app, string key, Action onCta)
        {
            var card = app.Nav.Modal();
            Ui.Icon(card, Art.Vida(key == "update_required" ? "mutlu" : "saskin"), 260);
            Ui.Label(card, Loc.T($"state.{key}.title"), 62, Theme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Label(card, Loc.T($"state.{key}.body"), 44, Theme.InkSoft, TextAnchor.MiddleCenter);
            Ui.Button(card, Loc.T($"state.{key}.cta"), () => { app.Nav.Close(card); onCta?.Invoke(); });
        }
    }

    /// <summary>
    /// Ekran 01: menü yok. Fabrikanın kepengi kapalı; önünde yanlış yöne bakan bant. Çocuk banda dokununca
    /// kepenk açılır ve fabrika görünür. Dokunma halkası ve Vida'nın sesi neyin yapılacağını yazısız da anlatır.
    /// </summary>
    public sealed class DoorScreen : UiScreen
    {
        public override void Build(RectTransform root)
        {
            float k = App.K, x0 = App.PadX, w = 390 * k;
            Audio.Track("music_fabrika_loop");
            Ui.Panel(root, "Bg", Theme.Hex("E9C99A"));
            // Fabrika sahnesi (arkada) ve kapalı kepenk
            var scene = Ui.Image(root, Art.Get("scenes/kat1_bg"), App.Width, Mathf.Max(844 * k, App.Height), "Scene"); scene.preserveAspect = false;
            ((RectTransform)scene.transform).Place(0, 0, App.Width, Mathf.Max(844 * k, App.Height));   // 1.6.2: sahne ekranı doldurur (yanlarda şerit kalmaz)
            var shutter = Ui.Rect(root, "Shutter");
            float sw = App.Width;   // kepenk de ekranın tamamını kapatır
            shutter.Place(0, 0, sw, 560 * k);
            var sh = shutter.gameObject.AddComponent<Image>(); sh.color = Theme.Hex("5A6690");
            for (int i = 0; i < 13; i++)
            {
                var slat = Ui.Box(shutter, "Slat", Theme.Hex("4A557D"));
                ((RectTransform)slat.transform).Place(0, (14 + i * 42) * k, sw, 8 * k);
                slat.raycastTarget = false;
            }
            var handle = Ui.Box(shutter, "Handle", Theme.Yellow);
            ((RectTransform)handle.transform).Place(sw / 2 - 40 * k, 530 * k, 80 * k, 16 * k);
            var title = Ui.Label(shutter, Loc.T("app.name"), (int)(46 * k), Color.white, TextAnchor.MiddleCenter, true);
            ((RectTransform)title.transform).Place(0, 200 * k, sw, 70 * k);
            title.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -4 * k);

            // Bant: büyük, ortada, dokunma halkasıyla
            var belt = Cell.Belt(0, 0, 'N');
            var holder = Ui.Rect(root, "Belt");
            holder.Place(x0 + w / 2 - 100 * k, 578 * k, 200 * k, 140 * k);
            var pad = Ui.Box(holder, "Pad", Theme.A(Color.white, 0.55f), -1, -1, Art.Round);
            ((RectTransform)pad.transform).Stretch(); pad.raycastTarget = false;
            var catcher = holder.gameObject.AddComponent<Image>(); catcher.color = new Color(0, 0, 0, 0);
            var rings = Ui.Rect(holder, "Rings"); rings.anchorMin = rings.anchorMax = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < 2; i++)
            {
                var r = Ui.Image(rings, Art.Ring, 190 * k, 95 * k, "Ring");
                RingLoop(r, i * 0.6f);
            }
            var art = Ui.Rect(holder, "Art"); art.anchorMin = art.anchorMax = new Vector2(0.5f, 0.5f);
            void Draw()
            {
                Ui.Clear(art);
                var (t, d) = BoardView.SpriteFor(belt);
                var ti = Ui.Image(art, Art.Get(t), 190 * k, 237 * k); ((RectTransform)ti.transform).anchoredPosition = new Vector2(0, -10 * k);
                var di = Ui.Image(art, Art.Get(d), 190 * k, 237 * k); ((RectTransform)di.transform).anchoredPosition = new Vector2(0, -10 * k);
            }
            Draw();
            Fx.Breathe(art, 0.05f, 1.1f);

            var vida = Ui.Image(root, Art.Vida("idle"), 104 * k, 104 * k, "Vida");
            ((RectTransform)vida.transform).Place(x0 + 14 * k, 724 * k, 104 * k, 104 * k);
            Fx.Breathe(vida.transform);
            var bubble = Ui.Bubble(root, Loc.T("onb.vida_door"), 250 * k);
            bubble.fontSize = (int)(17 * k);
            ((RectTransform)bubble.transform.parent).Place(x0 + 124 * k, 730 * k, 250 * k, 92 * k);
            Speech.Say(Loc.T("onb.vida_door"));
            var vb = vida.gameObject.AddComponent<Button>(); vb.targetGraphic = vida; vb.onClick.AddListener(Speech.Repeat);

            var btn = holder.gameObject.AddComponent<Button>(); btn.targetGraphic = catcher;
            btn.onClick.AddListener(() =>
            {
                belt.RotateCw();
                Audio.Play("piece_rotate"); Audio.Note(belt.Dir == 'E' ? 7 : 2); Haptic.Tick();
                Draw(); Fx.Pop(art, 1.12f, 0.25f);
                if (belt.Dir != 'E') return;
                btn.interactable = false;
                UnityEngine.Object.Destroy(rings.gameObject);
                Audio.Play("melody_done"); Haptic.Success();
                vida.sprite = Art.Vida("mutlu");
                Fx.Move(shutter, shutter.anchoredPosition, shutter.anchoredPosition + new Vector2(0, 600 * k), 0.9f, Ease.InOutQuad, 0.15f);
                Fx.Confetti(App.Nav.Overlay, new Vector2(0, 300), 50);
                Analytics.Track("onboarding_step", ("step", "door"));
                Fx.To(root, 1.6f, Ease.Linear, _ => { }, () => { if (!Closed) App.Nav.Show(new AgeScreen(false)); });
            });
        }

        internal static void RingLoop(Image r, float delay)
        {
            Fx.To(r, 1.2f, Ease.OutCubic, t =>
            {
                if (r == null) return;
                float s = 0.55f + 0.7f * t; r.transform.localScale = new Vector3(s, s, 1); r.color = new Color(1, 1, 1, 1 - t);
            }, () => { if (r != null) RingLoop(r, 0); }, delay, "ring");
        }
    }

    /// <summary>Ekran 02: yaş seçimi. Yaş cihazda kalır (ageBand); ebeveyn köşesinden de açılır.</summary>
    public sealed class AgeScreen : UiScreen
    {
        private readonly bool _fromParent, _toHome;
        public AgeScreen(bool fromParent, bool toHome = false) { _fromParent = fromParent; _toHome = toHome; }

        public override void Build(RectTransform root)
        {
            float k = App.K;
            Ui.Panel(root, "Bg", Theme.SkyLight);
            var col = Ui.VStack(root, 20 * k, (int)(24 * k), TextAnchor.UpperCenter);
            col.Stretch(0, 40 * k, 0, 0);
            var head = Ui.HStack(col, 14 * k, 0, TextAnchor.MiddleLeft);
            Ui.Icon(head, Art.Vida("idle"), 72 * k);
            Ui.Label(head, Loc.T("age.title"), (int)(30 * k), Theme.Ink, TextAnchor.MiddleLeft, true);
            Ui.Label(col, Loc.T("age.sub"), (int)(16 * k), Theme.InkSoft);
            Speech.Say(Loc.T("age.title"));
            var grid = Ui.Rect(col, "Grid");
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            float cw = (App.Width - 48 * k - 20 * k) / 3f;
            gl.cellSize = new Vector2(cw, 76 * k); gl.spacing = new Vector2(10 * k, 10 * k); gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 3;
            Ui.Size(grid.gameObject, -1, 3 * 76 * k + 20 * k);
            for (int age = 5; age <= 13; age++)
            {
                int a = age;
                var b = Ui.Button(grid, a == 13 ? Loc.T("age.13plus") : a.ToString(), () => Pick(a), Theme.Panel, Theme.Ink, -1, 72 * k, (int)(30 * k));
            }
            // Modlar: dokunulabilir kart gibi değil, yaşa göre otomatik seçilen bir açıklama listesi
            Ui.Label(col, Loc.T("age.mode_title"), (int)(14 * k), Theme.InkSoft, TextAnchor.MiddleLeft, true);
            foreach (var (range, m, d, c) in new[] { ("5–8", "mode.apprentice", "mode.apprentice_desc", Theme.Green), ("9–12", "mode.engineer", "mode.engineer_desc", Theme.Blue), ("13+", "mode.master", "mode.master_desc", Theme.Red) })
            {
                var row = Ui.HStack(col, 10 * k, 0, TextAnchor.MiddleLeft);
                var chip = Ui.Box(row, "Age", c, 64 * k, 30 * k, Art.Pill);
                var ct = Ui.Label(chip.transform, range, (int)(14 * k), Color.white, TextAnchor.MiddleCenter, true); ((RectTransform)ct.transform).Stretch();
                var t = Ui.Label(row, Loc.T(m) + " · " + Loc.T(d), (int)(15 * k), Theme.Ink, TextAnchor.MiddleLeft);
                Ui.Size(t.gameObject, -1, -1, 1);
            }
            Ui.Spacer(col);
            Ui.Label(col, Loc.T("age.privacy_note"), (int)(13 * k), Theme.InkSoft);
        }

        private void Pick(int age)
        {
            App.Profile.Age = Ages.FromAge(age);
            App.Profile.KidAge = age;   // dükkânın zorluk katmanı (5–6 / 7–9 / 10–12)
            App.Profile.IntroSeen = true;
            App.Save();
            Analytics.Track("onboarding_step", ("step", "age"), ("age", age));
            if (_fromParent) App.Nav.Show(new ParentScreen()); else if (_toHome) App.Nav.Show(new HomeScreen()); else App.Nav.Show(new FactoryScreen());
        }
    }

    /// <summary>Ekran 03: fabrika katı. Sahne + dekor yuvaları + HUD + sipariş panosu.</summary>
    public sealed class FactoryScreen : UiScreen
    {
        private struct Slot { public int N; public string Type; public float X, Y; }

        private static bool _decorMode;
        // Sahne eşlemesi: tasarım noktası (telefon 390×844 ya da tablet 820×1180) → ekran
        private float _sk, _sx, _sy, _decorW;

        private Vector2 Pt(float x, float y) => new Vector2(_sx + x * (_skx > 0 ? _skx : _sk), _sy + y * (_sky > 0 ? _sky : _sk));
        /// <summary>Telefonda sahnenin yatay/dikey ölçeği: kenar boşluğu kalmasın diye sahne ekranı doldurur (0 = _sk ile aynı).</summary>
        private float _skx, _sky;
        /// <summary>Kat sahnesinin üst (gök) ve alt (zemin) rengi: çentik ve ana çubuk bölgesi sahneyle aynı renkte olsun.</summary>
        private static (Color sky, Color floor) SceneEdge(string scene)
        {
            switch (scene)
            {
                case "kat2": return (Theme.Hex("BBFFD4"), Theme.Hex("ED99BD"));
                case "kat3": return (Theme.Hex("BFE6FF"), Theme.Hex("A6D4E9"));
                default: return (Theme.Hex("BFE6FF"), Theme.Hex("E9C99A"));
            }
        }

        public override void Build(RectTransform root)
        {
            App.HomeIsFactory = true;
            float k = App.K;
            var p = App.Profile;
            if (!p.FloorOpen(p.Floor)) p.Floor = 1;
            int floor = p.Floor;
            string scene = Catalog.Floor(floor).scene;
            bool tab = App.Width - 390 * k > 120 * k;   // tablet: sahne tüm ekranı kaplar, düğmeler kenarlara yayılır
            float x0 = tab ? 0 : App.PadX, w = tab ? App.Width : 390 * k;
            Audio.Track("music_fabrika_loop");
            var (skyCol, floorCol) = SceneEdge(scene);
            Ui.Panel(root, "Floor", floorCol);
            List<Slot> slots;
            if (tab)
            {
                _sk = Mathf.Max(App.Width / 820f, App.Height / 1180f);
                _sx = (App.Width - 820 * _sk) / 2f; _sy = App.Height - 1180 * _sk;   // alta hizalı: zemin ve hat görünür, gökyüzü kırpılır
                var bg = Ui.Image(root, Art.Get($"scenes/{scene}_bg_tablet_port"), 820 * _sk, 1180 * _sk, "Scene"); ((RectTransform)bg.transform).Place(_sx, _sy, 820 * _sk, 1180 * _sk);
                var line = Ui.Image(root, Art.Get("scenes/kat1_line"), 390 * _sk, 844 * _sk, "Line"); ((RectTransform)line.transform).Place(Pt(170, 150).x, Pt(170, 150).y, 390 * _sk, 844 * _sk);   // hat zeminde, Vida ve balonun üstünde kalır
                slots = LoadSlots("kat1_slots_tablet_port", out var sc); _decorW = 192 * sc * _sk;
            }
            else
            {
                _sk = k; _sx = x0; _sy = 0;
                // 1.6.2: sahne ekranın tamamını doldurur. Çentikli telefonda (güvenli alan dar) sahnenin iki yanında ve altında
                // zemin rengi şeritler kalıyordu; sahne yatayda ekrana yayılır (≤ %13), yuvalar aynı dönüşümle yerleşir.
                float sh = Mathf.Max(844 * k, App.Height);
                _sx = 0; _sy = 0; _skx = App.Width / 390f; _sky = sh / 844f;
                var bg = Ui.Image(root, Art.Get($"scenes/{scene}_bg"), App.Width, sh, "Scene"); bg.preserveAspect = false; ((RectTransform)bg.transform).Place(0, 0, App.Width, sh);
                var line = Ui.Image(root, Art.Get("scenes/kat1_line"), App.Width, sh, "Line"); line.preserveAspect = false; ((RectTransform)line.transform).Place(0, 0, App.Width, sh);
                // sahnenin alt kenarındaki koyu çizgi zemin rengiyle kapanır; çentik bölgesi gök, ana çubuk bölgesi zemin rengi olur
                var edge = Ui.Rect(root, "FloorEdge"); edge.Place(0, sh - 4 * k, App.Width, 4 * k);
                var edgeImg = edge.gameObject.AddComponent<Image>(); edgeImg.color = floorCol; edgeImg.raycastTarget = false;
                App.SetBackdropTop(skyCol);
                slots = LoadSlots("kat1_slots", out _); _decorW = 192 * 0.4f * k;
            }
            foreach (var sl in slots)
                if (p.Decor.TryGetValue(Profile.SlotKey(floor, sl.N), out var key)) DecorAt(root, sl, key);

            // Vitrin: yapılan oyuncaklar duvardaki rafta birikir (ilerleme sahnede görünür)
            var made = Catalog.ToyShop.Items.Where(i => p.Toys.Contains(i.toy)).Select(i => i.toy).ToList();
            var plank = Ui.Box(root, "Vitrin", Theme.Wood, -1, -1);
            ((RectTransform)plank.transform).Place(x0 + w - 194 * k, 436 * k, 178 * k, 50 * k);
            Ui.Depth(plank, Theme.Wood, 6);
            var prow = Ui.HStack(plank.transform, 2 * k, 0, TextAnchor.MiddleCenter); ((RectTransform)prow).Stretch(6 * k, 0, 6 * k, 0);
            foreach (var (toyKey, _) in Catalog.ToyShop.Items)
            {
                var parts = toyKey.Split('_');
                var ic = Ui.Icon(prow, Art.Part(parts[0], parts[1]), 30 * k);
                if (!p.Toys.Contains(toyKey)) ic.color = new Color(0.35f, 0.22f, 0.1f, 0.35f);
                else if (p.Rare.Contains(toyKey)) Fx.Shimmer(ic);
            }
            string pose = string.IsNullOrEmpty(p.Costume) ? "idle" : p.Costume == "tulum" ? "tulum" : "kask";
            var vida = Ui.Image(root, Art.Vida(pose), 112 * k, 112 * k, "Vida");
            ((RectTransform)vida.transform).Place(x0 + 14 * k, 640 * k, 112 * k, 112 * k);
            Fx.Breathe(vida.transform);
            var vb = vida.gameObject.AddComponent<Button>(); vb.targetGraphic = vida; vb.onClick.AddListener(() => { Fx.Pop(vida.transform); Speech.Repeat(); });

            // HUD
            var hud = Ui.HStack(root, 8 * k, 0, TextAnchor.MiddleLeft);
            hud.Place(x0 + 16 * k, 16 * k, w - 32 * k, 48 * k);
            Ui.Pill(hud, Art.Icon("coin"), Fmt.N(p.Coins), 110 * k, 40 * k);
            if (!p.Little) Ui.Pill(hud, Art.Icon("star"), p.StarsTotal.ToString(), 90 * k, 40 * k);   // 5–6 yaş: tek sayaç (jeton)
            Ui.Spacer(hud);
            Ui.IconButton(hud, Art.Icon("home"), Loc.T("shop.back"), () => { _decorMode = false; App.Nav.Show(new HomeScreen()); }, 48 * k, Theme.Yellow);
            Ui.IconButton(hud, Art.Icon("gear"), Loc.T("factory.settings"), () => App.Nav.Show(new SettingsScreen()), 48 * k);
            Ui.IconButton(hud, Art.Icon("key"), Loc.T("factory.parent"), () => ParentGateModal.Open(App, () => App.Nav.Show(new ParentScreen())), 48 * k);

            var titleBox = Ui.Box(root, "FloorName", Theme.Panel);
            ((RectTransform)titleBox.transform).Place(x0 + 16 * k, 76 * k, 150 * k, 58 * k);
            var tv = Ui.VStack(titleBox.transform, 0, (int)(8 * k), TextAnchor.MiddleLeft); tv.Stretch();
            Ui.Label(tv, Loc.F("factory.floor_n", ("n", floor)), (int)(13 * k), Theme.InkSoft, TextAnchor.MiddleLeft, true);
            var fn = Ui.Label(tv, Loc.T(Catalog.Floor(floor).name), (int)(24 * k), Theme.Ink, TextAnchor.MiddleLeft, true);
            // Uzun adlar (Spielzeugladen) kutuya sığacak kadar küçülür
            fn.resizeTextForBestFit = true; fn.resizeTextMinSize = (int)(13 * k); fn.resizeTextMaxSize = (int)(24 * k);
            fn.horizontalOverflow = HorizontalWrapMode.Wrap; fn.verticalOverflow = VerticalWrapMode.Truncate;
            Ui.Size(fn.gameObject, -1, 30 * k);
            // 1.6.5: hedef görünür: "2. kata 3 sipariş kaldı" + dolan çubuk (kayıtta "ikinci kat ne zaman açılacak?")
            RectTransform goalBox = null;
            {
                int maxF = Catalog.Floors.Max(f => f.floor);
                if (floor < maxF && !p.FloorOpen(floor + 1))
                {
                    var cf = Catalog.Floor(floor);
                    int doneN = Enumerable.Range(cf.first, cf.count).Count(n => p.P(Profile.LevelId(n)).Stars > 0);
                    var gbx = Ui.Box(root, "FloorGoal", Theme.A(Color.white, 0.92f)); Ui.InkLine(gbx, 2);
                    goalBox = (RectTransform)gbx.transform; goalBox.Place(x0 + 16 * k, 140 * k, 150 * k, 50 * k);
                    var gv = Ui.VStack(gbx.transform, 3 * k, (int)(6 * k), TextAnchor.MiddleLeft); gv.Stretch();
                    var gl = Ui.Label(gv, Loc.F("factory.goal", ("n", floor + 1), ("k", cf.count - doneN)), (int)(12 * k), Theme.Ink, TextAnchor.MiddleLeft, true);
                    gl.resizeTextForBestFit = true; gl.resizeTextMinSize = (int)(8 * k); gl.resizeTextMaxSize = (int)(12 * k); Ui.Size(gl.gameObject, -1, 18 * k);
                    Ui.Bar(gv, 10 * k, Theme.Hex("FF8FB1"), Theme.Neutral)((float)doneN / Math.Max(1, cf.count));
                    gbx.gameObject.AddComponent<Button>().onClick.AddListener(() => { Audio.Click(); Speech.Replay(Loc.T("factory.goal_say")); Fx.Pop(gbx.transform, 1.1f, 0.25f); });
                }
                else if (p.DecorBonus(floor) > 0)
                {
                    // süslerin karşılığı: bu katta her bölüme +N jeton
                    var gbx = Ui.Box(root, "DecorBonus", Theme.A(Theme.Yellow, 0.9f)); Ui.InkLine(gbx, 2);
                    goalBox = (RectTransform)gbx.transform; goalBox.Place(x0 + 16 * k, 140 * k, 150 * k, 34 * k);
                    var gl = Ui.Label(gbx.transform, Loc.F("factory.decor_bonus", ("n", p.DecorBonus(floor))), (int)(12 * k), Theme.Ink, TextAnchor.MiddleCenter, true); ((RectTransform)gl.transform).Stretch(4 * k, 0, 4 * k, 0);
                }
            }

            // Sipariş panosu: sırada sürpriz sipariş varsa önce o; tam sürüm gerekiyorsa kilit
            int next = p.NextIn(floor);
            bool allDone = p.FloorDone(floor);
            int sur = floor == 1 ? Surprise.Pending(p) : 0;
            bool locked = sur == 0 && !allDone && Rules.NeedsFull(App.Config, p, next);
            var board = Ui.Box(root, "OrderBoard", sur > 0 ? Theme.Hex("FF9F43") : Theme.Yellow);
            Ui.InkLine(board, 6);
            ((RectTransform)board.transform).Place(x0 + w - 186 * k, 80 * k, 170 * k, 176 * k);
            board.transform.localRotation = Quaternion.Euler(0, 0, -2);
            var bv = Ui.VStack(board.transform, 4 * k, (int)(12 * k), TextAnchor.UpperLeft); bv.Stretch();
            Ui.Label(bv, sur > 0 ? Loc.T("sur.title") : Loc.T("factory.order_board"), (int)(12 * k), Theme.Ink, TextAnchor.UpperLeft, true);
            var orow = Ui.HStack(bv, 8 * k, 0, TextAnchor.MiddleLeft);
            if (sur > 0)
            {
                var slv = Surprise.Build(App.Level(sur));
                var si = Ui.Icon(orow, Art.Part(slv.Order[0].Shape, slv.Order[0].Color), 44 * k); Fx.Shimmer(si); Fx.Breathe(si.transform, 0.08f, 0.9f);
                Ui.Label(orow, Loc.S.OrderItem(slv.Order[0].Shape, slv.Order[0].Color, 1).Replace(" ×1", ""), (int)(16 * k), Theme.Ink, TextAnchor.MiddleLeft, true);
                Ui.Label(bv, Loc.T("sur.board"), (int)(13 * k), Theme.Ink, TextAnchor.UpperLeft, true);
            }
            else
            {
                var lv = App.Level(next);
                if (lv != null) Ui.Icon(orow, Art.Part(lv.Order[0].Shape, lv.Order[0].Color), 40 * k);
                Ui.Label(orow, Loc.F("factory.level_n", ("n", Catalog.Display(next))), (int)(22 * k), Theme.Ink, TextAnchor.MiddleLeft, true);
                if (locked) Ui.Icon(orow, Art.Icon("lock"), 26 * k);
                if (lv != null) Ui.Label(bv, Loc.S.OrderItem(lv.Order[0].Shape, lv.Order[0].Color, lv.Order[0].Count), (int)(14 * k), Theme.Ink, TextAnchor.UpperLeft, true);
            }
            var play = Ui.Button(bv, Loc.T("common.play"), () =>
            {
                _decorMode = false;
                if (sur > 0) StartSurprise(App, sur); else StartLevel(App, next);
            }, Theme.Ink, Color.white, -1, 46 * k, (int)(20 * k), Art.Icon(locked ? "lock" : "play"));
            play.GetComponentInChildren<Text>().color = Color.white;
            Fx.Breathe(play.transform, 0.05f, 1.1f);
            if (p.StarsTotal == 0) Coach.Hand(play.transform, 64 * k);   // ilk kez: "Oyna" nerede

            // Atölye (serbest kurma) ve raf
            bool wsOpen = Atolye.IsOpen(p);
            var ws = Ui.Button(root, Loc.T("atl.button"), () =>
            {
                _decorMode = false;
                if (wsOpen) StartWorkshop(App); else { Audio.Play("ui_locked"); App.Nav.Toast(Loc.F("atl.locked", ("n", Atolye.UnlockAfterLevel))); }
            }, wsOpen ? Theme.Teal : Theme.Neutral, wsOpen ? Color.white : Theme.InkSoft, -1, 48 * k, (int)(17 * k), Art.Icon(wsOpen ? "badge_workshop" : "lock"));
            if (wsOpen) ws.GetComponentInChildren<Text>().color = Color.white;
            ((RectTransform)ws.transform).Place(x0 + 16 * k, 316 * k, 150 * k, 48 * k);
            if (wsOpen && (allDone || locked) && !_decorMode) Fx.Breathe(ws.transform, 0.05f, 1.0f);
            var shelf = Ui.Button(root, Loc.F("factory.shelf", ("a", made.Count), ("b", Catalog.ToyShop.Items.Count)),
                () => { _decorMode = false; App.Nav.Show(new ShelfScreen()); }, Theme.Wood, Color.white, -1, 48 * k, (int)(16 * k), Art.Icon("trophy"));
            ((RectTransform)shelf.transform).Place(x0 + 16 * k, 372 * k, 150 * k, 48 * k);

            // Asansör: katlar arasında gezinme. Üst kat açıldıysa düğme zıplar; açılmadıysa kilit ve "Kat N'i bitir".
            int maxFloor = Catalog.Floors.Max(f => f.floor);
            bool upOpen = floor < maxFloor && p.FloorOpen(floor + 1);
            var lift = Ui.Button(root, Loc.T("factory.lift"), () => { _decorMode = false; Elevator(); }, upOpen ? Theme.Hex("FF8FB1") : Theme.Panel, Theme.Ink, -1, 48 * k, (int)(17 * k), Art.Icon(floor < maxFloor && !upOpen ? "lock" : "play"));
            ((RectTransform)lift.transform).Place(x0 + 16 * k, 428 * k, 150 * k, 48 * k);
            if (upOpen && !p.SeenIntros.Contains("floor" + (floor + 1))) Fx.Breathe(lift.transform, 0.07f, 0.8f);
            if (upOpen && !p.SeenIntros.Contains("floor" + (floor + 1)) && !_decorMode) App.RunNextFrame(() => NewFloorModal(floor + 1));

            // Yıldız kapısı: katta yeterli yıldız (★ hedefi) toplanınca bir kez hediye; 3 yıldız için tekrar oynamaya teşvik
            int fs = p.FloorStars(floor), goal = Catalog.StarGoal(floor);
            bool claimed = p.StarGates.Contains(floor), ready = p.StarGateReady(floor);
            var gate = Ui.Button(root, claimed ? Loc.T("factory.gate_done") : $"{fs}/{goal}", () =>
            {
                _decorMode = false;
                if (p.ClaimStarGate(floor))
                {
                    App.Save(); Audio.Play("star_3"); Haptic.Success();
                    Fx.Confetti(App.Nav.Overlay, new Vector2(0, 200), 60);
                    Speech.Say(Loc.T("factory.gate_open"));
                    App.Nav.Toast(Loc.F("factory.gate_reward", ("n", Catalog.StarGateCoins)), 2.6f);
                    App.Nav.Show(new FactoryScreen());
                }
                else if (claimed) App.Nav.Toast(Loc.T("factory.gate_done"));
                else { Audio.Play("ui_locked"); App.Nav.Toast(Loc.F("factory.gate_need", ("n", goal - fs)), 2.6f); }
            }, ready ? Theme.Yellow : Theme.Panel, Theme.Ink, -1, 44 * k, (int)(16 * k), Art.Icon("star"));
            ((RectTransform)gate.transform).Place(x0 + 16 * k, 484 * k, 150 * k, 44 * k);
            if (p.Little && !ready) gate.gameObject.SetActive(false);   // küçüklere "N yıldız daha" yok; hediye hazır olunca belirir
            if (ready && !_decorMode) { Fx.Breathe(gate.transform, 0.08f, 0.7f); Fx.Shimmer(gate.targetGraphic as Image); }

            // Süsleme modu: yuvalar parlar (öğenin göründüğü yerin ortasında); dolu yuvaya dokununca değiştirilir
            if (_decorMode)
            {
                // 1.6.2: soldaki düğmeler, kat adı ve sipariş panosu süsleme yuvalarının üstünde duruyordu; süslerken gizlenir
                ws.gameObject.SetActive(false); shelf.gameObject.SetActive(false); lift.gameObject.SetActive(false); gate.gameObject.SetActive(false);
                titleBox.gameObject.SetActive(false); board.gameObject.SetActive(false); plank.gameObject.SetActive(false);
                if (goalBox != null) goalBox.gameObject.SetActive(false);
                bool handShown = false;
                foreach (var sl in slots)
                {
                    var ss = sl;
                    var c = SlotCenter(sl);
                    var spot = Ui.Rect(root, "Spot " + sl.N); spot.Place(c.x - 26 * k, c.y - 26 * k, 52 * k, 52 * k);
                    var hit = spot.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
                    var b = spot.gameObject.AddComponent<Button>(); b.targetGraphic = hit;
                    b.onClick.AddListener(() => DecorSheet.Open(App, Profile.SlotKey(floor, ss.N), ss.Type, () => App.Nav.Show(new FactoryScreen())));
                    if (p.Decor.ContainsKey(Profile.SlotKey(floor, sl.N))) continue;
                    // boş yuva: oraya ne konabileceğinin soluk önizlemesi + fiyatı (çocuk "ne olacak" görsün)
                    var first = Catalog.ItemsFor(sl.Type).OrderBy(i => i.Cost).First();
                    var ghost = Ui.Image(spot, Art.Decor(first.Key), 62 * k, 62 * k, "Ghost"); ghost.color = new Color(1, 1, 1, 0.45f);
                    var grt = (RectTransform)ghost.transform; grt.anchorMin = grt.anchorMax = new Vector2(0.5f, 0.5f); grt.anchoredPosition = Vector2.zero;
                    Fx.Breathe(ghost.transform, 0.08f, 0.9f + (sl.N % 4) * 0.1f);
                    var ring = Ui.Image(spot, Art.Ring, 56 * k, 56 * k, "Ring"); ((RectTransform)ring.transform).anchoredPosition = Vector2.zero;
                    DoorScreen.RingLoop(ring, (sl.N % 5) * 0.2f);
                    bool can = p.Coins >= first.Cost;
                    var tag = Ui.Box(spot, "Price", can ? Theme.Yellow : Theme.Neutral, 0, 0, Art.Pill); Ui.InkLine(tag, 2);
                    var trt = (RectTransform)tag.transform; trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0f); trt.pivot = new Vector2(0.5f, 1f);
                    trt.sizeDelta = new Vector2(56 * k, 22 * k); trt.anchoredPosition = new Vector2(0, 2 * k);
                    // etikette her zaman fiyat yazar (1.6.1'de jeton yetince "✓" çıkıyor, "alınmış" gibi okunuyordu); yetiyorsa etiket sarı
                    var trow = Ui.HStack(tag.transform, 2 * k, 0, TextAnchor.MiddleCenter); trow.Stretch(4 * k, 0, 4 * k, 0);
                    Ui.Icon(trow, Art.Icon("coin"), 14 * k).raycastTarget = false;
                    var tl = Ui.Label(trow, first.Cost.ToString(), (int)(13 * k), Theme.Ink, TextAnchor.MiddleCenter, true);
                    // ilk süsleme: alabileceği ilk yeri el gösterir ("soluk resimli yerlere dokun" — nerede?)
                    if (can && !handShown && p.DecorFilledOn(floor) == 0) { handShown = true; Coach.Hand(spot, 56 * k); }
                    tag.raycastTarget = false; tl.raycastTarget = false;
                }
            }

            // Vida balonu: duruma göre tek cümle (sesli)
            string bubbleText = _decorMode ? Loc.T("factory.vida_decor")
                : sur > 0 ? Loc.T("sur.vida")
                : allDone && upOpen ? Loc.T("factory.vida_lift")
                : allDone || locked && wsOpen ? Loc.T("atl.vida")
                : p.Coins >= 30 && p.DecorFilledOn(floor) < Catalog.Slots.Length && p.StarsTotal >= 3 ? Loc.T("factory.vida_can_decor")
                : Loc.T("factory.vida_new_order");
            var bub = Ui.Bubble(root, bubbleText, 236 * k);
            bub.fontSize = (int)(16 * k);
            ((RectTransform)bub.transform.parent).Place(x0 + 132 * k, 748 * k, 236 * k, 64 * k, 0, 0);   // alt kenarı sabit: uzun cümle yukarı doğru büyür
            Speech.SayOnce(bubbleText);   // fabrikaya her dönüşte aynı cümle baştan okunmasın

            // Alt: Süsle düğmesi + kat dekoru ilerlemesi
            var deco = Ui.Box(root, "Decor", Theme.Panel);
            ((RectTransform)deco.transform).Place(x0 + 16 * k, 760 * k, w - 32 * k, 68 * k);
            var dr = Ui.HStack(deco.transform, 12 * k, (int)(10 * k), TextAnchor.MiddleLeft); ((RectTransform)dr).Stretch();
            var dv = Ui.VStack(dr, 6 * k, 0, TextAnchor.MiddleLeft); Ui.Size(dv.gameObject, -1, -1, 1);
            if (p.Little)   // 5–6 yaş: sayı/çubuk yok; jeton yetmiyorsa ve dekor yoksa Süsle hiç görünmez (boş düğme kafa karıştırır)
            {
                if (!_decorMode && p.Coins < 30 && p.DecorFilledOn(floor) == 0) deco.gameObject.SetActive(false);
            }
            else
            {
                Ui.Label(dv, Loc.T("factory.decor_progress") + $"  {p.DecorFilledOn(floor)}/{Catalog.Slots.Length}", (int)(15 * k), Theme.Ink, TextAnchor.MiddleLeft, true);
                Ui.Bar(dv, 12 * k, Theme.Teal, Theme.Neutral)((float)p.DecorFilledOn(floor) / Catalog.Slots.Length);
            }
            var dec = Ui.Button(dr, _decorMode ? Loc.T("common.done") : Loc.T("factory.decorate"), () => { _decorMode = !_decorMode; App.Nav.Show(new FactoryScreen()); },
                _decorMode ? Theme.Teal : Theme.Yellow, _decorMode ? Color.white : Theme.Ink, 150 * k, 50 * k, (int)(19 * k), Art.Icon(_decorMode ? "check" : "palette"));
            if (_decorMode) dec.GetComponentInChildren<Text>().color = Color.white;
            if (!_decorMode && p.Coins >= 30 && p.DecorFilledOn(floor) < Catalog.Slots.Length) Fx.Breathe(dec.transform, 0.05f, 1.0f);
        }

        /// <summary>Asansör: katlar listesi; açık kata dokununca oraya çıkılır/inilir.</summary>
        private void Elevator()
        {
            var p = App.Profile;
            var card = App.Nav.Modal(true);
            Ui.Label(card, Loc.T("factory.lift"), 60, Theme.Ink, TextAnchor.MiddleCenter, true);
            foreach (var f in Catalog.Floors.OrderByDescending(x => x.floor))
            {
                var fl = f; bool open = p.FloorOpen(fl.floor), here = fl.floor == p.Floor;
                int done = Enumerable.Range(fl.first, fl.count).Count(n => p.P(Profile.LevelId(n)).Stars > 0);
                string label = Loc.F("factory.floor_n", ("n", fl.floor)) + " · " + Loc.T(fl.name) + (open ? $"  {done}/{fl.count}" : "");
                var b = Ui.Button(card, label, () =>
                {
                    if (!open)
                    {
                        // neyin eksik olduğunu söyle: önceki katta kaç sipariş kaldı
                        var prev = Catalog.Floor(fl.floor - 1);
                        int left = 0; for (int q = prev.first; q <= Catalog.LastOf(fl.floor - 1); q++) if (p.P(Profile.LevelId(q)).Stars == 0) left++;
                        Audio.Play("ui_locked"); App.Nav.Toast(Loc.F("factory.lift_left", ("n", fl.floor - 1), ("k", left)), 3f); Speech.Say(Loc.F("factory.lift_left", ("n", fl.floor - 1), ("k", left))); return;
                    }
                    App.Nav.Close(card);
                    if (here) return;
                    GoFloor(fl.floor);
                }, here ? Theme.Yellow : open ? Theme.Panel : Theme.Neutral, open ? Theme.Ink : Theme.InkSoft, -1, 130, 46, Art.Icon(open ? (here ? "check" : "play") : "lock"));
            }
        }

        /// <summary>Kata geç: kısa asansör animasyonu (ekran kayar) ve ding.</summary>
        private void GoFloor(int f)
        {
            var p = App.Profile;
            bool up = f > p.Floor;
            p.Floor = f; p.SeenIntros.Add("floor" + f); App.Save();
            Analytics.Track("floor_go", ("floor", f));
            Audio.Play("run_start", 0.7f);
            var cover = Ui.Panel(App.Nav.Overlay, "Lift", Theme.Hex("5A6690"));
            var t = Ui.Label(cover, (up ? "▲ " : "▼ ") + Loc.F("factory.floor_n", ("n", f)), 90, Color.white, TextAnchor.MiddleCenter, true); ((RectTransform)t.transform).Stretch();
            var g = cover.gameObject.AddComponent<CanvasGroup>();
            Fx.Fade(g, 0, 1, 0.25f, 0, () =>
            {
                App.Nav.Show(new FactoryScreen());
                Audio.Play("melody_done", 0.6f);
                Fx.Fade(g, 1, 0, 0.35f, 0.5f, () => { if (cover != null) UnityEngine.Object.Destroy(cover.gameObject); });
            });
        }

        /// <summary>Üst kat ilk kez açıldı: Vida duyurur, asansöre biner.</summary>
        private void NewFloorModal(int f)
        {
            if (Closed || App.Nav.HasModal) return;
            var card = App.Nav.Modal(false);
            Ui.Label(card, Loc.T("factory.new_floor"), 64, Theme.Ink, TextAnchor.MiddleCenter, true);
            var v = Ui.Icon(card, Art.Vida("mutlu"), 300); Fx.Breathe(v.transform, 0.05f, 1f);
            Ui.Label(card, Loc.F("factory.floor_n", ("n", f)) + " · " + Loc.T(Catalog.Floor(f).name), 50, Theme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Label(card, Loc.T("factory.new_floor_" + f), 40, Theme.InkSoft, TextAnchor.MiddleCenter);
            Speech.Say(Loc.T("factory.new_floor") + " " + Loc.T("factory.new_floor_" + f));
            Fx.Confetti(App.Nav.Overlay, new Vector2(0, 300), 40); Audio.Play("melody_done");
            var go = Ui.Button(card, Loc.T("factory.go_up"), () => { App.Nav.Close(card); GoFloor(f); }, Theme.Teal, Color.white, -1, 150, 54, Art.Icon("play"));
            go.GetComponentInChildren<Text>().color = Color.white; Fx.Breathe(go.transform, 0.05f, 1f);
            Ui.Button(card, Loc.T("factory.stay"), () => { App.Profile.SeenIntros.Add("floor" + f); App.Save(); App.Nav.Close(card); }, Theme.Neutral, Theme.Ink, -1, 110, 40);
        }

        public static void StartLevel(App app, int n)
        {
            var p = app.Profile;
            if (Rules.NeedsFull(app.Config, p, n)) { Analytics.Track("lock_shown", ("level", n)); app.Nav.Show(new LockScreen()); return; }
            if (BreakRules.Due(p)) { BreakRules.StartRest(p, app.Config, App.Now); app.Save(); app.Nav.Show(new BreakScreen()); return; }
            if (Catalog.NewElementIntro.TryGetValue(n, out var el) && !p.SeenIntros.Contains(el)) { app.Nav.Show(new NewElementScreen(n, el)); return; }
            app.Nav.Show(new PlanScreen(n));
        }

        public static void StartWorkshop(App app)
        {
            var p = app.Profile;
            if (BreakRules.Due(p)) { BreakRules.StartRest(p, app.Config, App.Now); app.Save(); app.Nav.Show(new BreakScreen()); return; }
            app.Nav.Show(new AtolyeScreen());   // serbest atölye: kendi oyuncağını tasarla
        }

        public static void StartSurprise(App app, int afterLevel)
        {
            var p = app.Profile;
            if (BreakRules.Due(p)) { BreakRules.StartRest(p, app.Config, App.Now); app.Save(); app.Nav.Show(new BreakScreen()); return; }
            app.Nav.Show(PlanScreen.Surprise(afterLevel, Surprise.Build(app.Level(afterLevel))));
        }

        private static List<Slot> LoadSlots(string name, out float scale)
        {
            var list = new List<Slot>();
            scale = 0.4f;
            var ta = Resources.Load<TextAsset>(name);
            if (ta == null) return list;
            var root = MiniJson.Parse(ta.text);
            var arr = root as List<object>;
            if (root is Dictionary<string, object> d)
            {
                arr = (List<object>)d["slots"];
                if (d.TryGetValue("decor_scale", out var sc)) scale = Convert.ToSingle(sc, System.Globalization.CultureInfo.InvariantCulture);
            }
            foreach (Dictionary<string, object> e in arr)
                list.Add(new Slot { N = Convert.ToInt32(e["slot"]), Type = (string)e["type"], X = Convert.ToSingle(e["x"], System.Globalization.CultureInfo.InvariantCulture), Y = Convert.ToSingle(e["y"], System.Globalization.CultureInfo.InvariantCulture) });
            return list;
        }

        private static readonly Dictionary<string, float> PivotY = new Dictionary<string, float> { ["zemin"] = .92f, ["oyuncak"] = .92f, ["duvar"] = .5f, ["pencere"] = .5f, ["tavan"] = 0f };

        /// <summary>Öğenin ekrandaki sol-üst köşesi (yuva noktası + tipe göre pivot).</summary>
        private Vector2 SlotTopLeft(Slot s) { var c = Pt(s.X, s.Y); return new Vector2(c.x - _decorW / 2, c.y - _decorW * PivotY[s.Type]); }
        private Vector2 SlotCenter(Slot s) => SlotTopLeft(s) + new Vector2(_decorW / 2, _decorW / 2);

        private void DecorAt(RectTransform root, Slot s, string key)
        {
            var img = Ui.Image(root, Art.Decor(key), _decorW, _decorW, "Decor " + s.N);
            var tl = SlotTopLeft(s);
            ((RectTransform)img.transform).Place(tl.x, tl.y, _decorW, _decorW);
            if (_decorMode) return;
            // dokununca tepki: süs canlanır (oda "benim" hissi); türüne göre farklı ses ve hareket
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
            var rt = (RectTransform)img.transform;
            b.onClick.AddListener(() => DecorReact(rt, key));
        }

        private void DecorReact(RectTransform rt, string key)
        {
            if (rt == null || Fx.Busy(rt, "react")) return;
            Haptic.Light();
            var p0 = rt.anchoredPosition;
            int[] notes = key.Contains("radyo") ? new[] { 0, 2, 4, 7 } : key.Contains("ordek") ? new[] { 9, 9 } : key.Contains("saat") ? new[] { 7, 7, 7 } : key.Contains("tren") ? new[] { 4, 2, 0 } : new[] { 4, 7 };
            for (int i = 0; i < notes.Length; i++) { int nn = notes[i]; Fx.To(rt, 0.01f, Ease.Linear, _ => { }, () => Audio.Note(nn, 0.55f), i * 0.13f, "rnote" + i); }
            if (key.StartsWith("tavan"))
                Fx.To(rt, 1.1f, Ease.Linear, t => { if (rt != null) rt.localRotation = Quaternion.Euler(0, 0, 14f * Mathf.Sin(t * Mathf.PI * 4) * (1 - t)); }, null, 0, "react");   // sallanır
            else if (key.Contains("tren") || key.Contains("ordek"))
                Fx.To(rt, 1.0f, Ease.Linear, t => { if (rt != null) rt.anchoredPosition = p0 + new Vector2(18f * App.K * Mathf.Sin(t * Mathf.PI * 2), 0); }, () => { if (rt != null) rt.anchoredPosition = p0; }, 0, "react");   // ileri geri gider
            else
                Fx.To(rt, 0.5f, Ease.Linear, t => { if (rt != null) rt.anchoredPosition = p0 + new Vector2(0, 26f * App.K * Mathf.Sin(t * Mathf.PI)); }, () => { if (rt != null) rt.anchoredPosition = p0; }, 0, "react");   // zıplar
            Fx.Sparkles(rt, Vector2.zero, 8, Theme.Yellow, 70 * App.K);
            Analytics.Track("decor_tap", ("key", key));
        }
    }

    /// <summary>Tam sürüm gerektiren bölüm: çocuğa fiyat gösterilmez; büyüğüne yönlendirilir, Atölye açık kalır.</summary>
    /// <summary>Bedava bölümler bitince: çocuğa merak uyandıran tanıtım; fiyat yalnız ebeveyn kapısından sonra.</summary>
    public sealed class LockScreen : UiScreen
    {
        public override void Build(RectTransform root)
        {
            float k = App.K;
            Ui.Panel(root, "Bg", Theme.SkyLight);
            var col = Ui.VStack(root, 14 * k, (int)(24 * k), TextAnchor.MiddleCenter); col.Stretch(App.PadX, 50 * k, App.PadX, 36 * k);
            var teaser = Ui.Image(col, Art.Get("scenes/kat3_bg"), 290 * k, 150 * k); Ui.InkLine(teaser, 5);
            var lk = Ui.Icon(teaser.transform, Art.Icon("lock"), 72 * k); Fx.Breathe(lk.transform, 0.06f, 1.2f);
            var v = Ui.Image(col, Art.Vida("mutlu"), 96 * k, 96 * k); Fx.Breathe(v.transform, 0.04f, 1.6f);   // ceza değil merak: Vida neşeli
            Ui.Size(Ui.Label(col, Loc.T("lock.title"), (int)(23 * k), Theme.Ink, TextAnchor.MiddleCenter, true).gameObject, -1, 64 * k);   // iki satıra sığar, gövdeyle çakışmaz
            Ui.Size(Ui.Label(col, Loc.T("lock.body2"), (int)(16 * k), Theme.InkSoft, TextAnchor.MiddleCenter).gameObject, -1, 72 * k);
            Speech.Say(Loc.T("lock.body2"));
            { var lrow = Ui.HStack(col, 0, 0, TextAnchor.MiddleCenter); Ui.Size(lrow.gameObject, -1, 34 * k); Ui.Listen(lrow, 32 * k, () => Speech.Replay(Loc.T("lock.body2"))); }
            Analytics.Track("paywall_teaser", ("level", App.Profile.Levels.Count));
            Ui.Spacer(col);
            // dilek listesi: çocuk ister, ebeveyn panelinde görür (satış çocuktan değil ebeveynden geçer)
            bool wished = App.Profile.Wishes.Contains("full");
            Button wb = null;
            wb = Ui.Button(col, Loc.T(wished ? "wish.added" : "wish.add"), () =>
            {
                if (!App.Profile.Wishes.Add("full")) return;
                App.Save(); Audio.Play("rare"); Haptic.Success(); Fx.Confetti(App.Nav.Overlay, new Vector2(0, 100), 24);
                wb.GetComponentInChildren<Text>().text = Loc.T("wish.added"); Speech.Say(Loc.T("wish.added_say"));
                Analytics.Track("wish_add", ("item", "full"));
            }, Theme.Yellow, Theme.Ink, -1, 60 * k, (int)(21 * k), Art.Icon("star"));
            if (!wished) Fx.Breathe(wb.transform, 0.05f, 1.0f);
            var pb = Ui.Button(col, Loc.T("lock.parent"), () => { Analytics.Track("paywall_gate_open"); ParentGateModal.Open(App, () => Offer.Open(App)); },
                Theme.Teal, Color.white, -1, 54 * k, (int)(19 * k), Art.Icon("key"));
            pb.GetComponentInChildren<Text>().color = Color.white;
            var row = Ui.HStack(col, 12 * k, 0, TextAnchor.MiddleCenter);
            Ui.Size(Ui.Button(row, Loc.T("lock.shop"), () => App.Nav.Show(new ShopScreen()), Theme.Yellow, Theme.Ink, -1, 54 * k, (int)(15 * k), Art.Get("dukkan/sandik")).gameObject, -1, 54 * k, 1);
            if (Atolye.IsOpen(App.Profile))
                Ui.Size(Ui.Button(row, Loc.T("lock.workshop"), () => FactoryScreen.StartWorkshop(App), Theme.Panel, Theme.Ink, -1, 54 * k, (int)(15 * k), Art.Icon("badge_workshop")).gameObject, -1, 54 * k, 1);
            Ui.Button(col, Loc.T("common.back_factory"), () => App.GoHome(), Theme.A(Color.white, 0.6f), Theme.Ink, -1, 48 * k, (int)(15 * k));
        }
    }

    /// <summary>"Tam Fabrika" teklifi (ebeveyn kapısından sonra): neler açılır, fiyat, satın al / geri yükle / şimdi değil.</summary>
    public static class Offer
    {
        public static void Open(App app)
        {
            var p = app.Profile;
            Analytics.Track("paywall_view", ("ready", Shop.Ready ? 1 : 0));
            var card = app.Nav.Modal(dimTapCloses: true);
            Ui.Icon(card, Art.Icon("star"), 120);
            Ui.Label(card, Loc.T("parent.noads_title"), 64, Theme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Label(card, Loc.T("offer.sub"), 38, Theme.InkSoft, TextAnchor.MiddleCenter);
            foreach (var (icon, key) in new[] { ("lock", "offer.b1"), ("sparkle", "offer.b2"), ("palette", "offer.b3"), ("check", "offer.b4") })
            {
                var r = Ui.HStack(card, 16, 0, TextAnchor.MiddleLeft);
                var oi = Ui.Icon(r, Art.Icon(icon), 64);
                if (icon == "sparkle") oi.color = Theme.YellowDark;   // beyaz ışıltı beyaz kartta görünmüyordu
                var l = Ui.Label(r, Loc.T(key), 40, Theme.Ink, TextAnchor.MiddleLeft); Ui.Size(l.gameObject, 720, -1);
            }
            // 1.6.6: tek teklif. Tam Fabrika henüz yoksa yalnız "Tam Fabrika + tüm tema paketleri" (AllId) sunulur;
            // ayrı Tam Fabrika düğmesi yalnız paket fiyatı gelmezse yedek olarak görünür.
            string allP = Shop.PriceOf(Shop.AllId);
            bool single = !p.Full && Shop.Ready && !string.IsNullOrEmpty(allP);
            if (single)
            {
                var pr = Ui.HStack(card, 16, 0, TextAnchor.MiddleLeft);
                var pi = Ui.Icon(pr, Art.Icon("badge_workshop"), 64);
                var pl = Ui.Label(pr, Loc.T("offer.b_packs"), 40, Theme.Ink, TextAnchor.MiddleLeft); Ui.Size(pl.gameObject, 720, -1);
                var one = Ui.Button(card, Loc.F("parent.full_buy", ("price", allP)), () => Shop.Buy(Shop.AllId, res =>
                {
                    string key = res == Shop.Result.Ok ? "ok" : res == Shop.Result.Pending ? "pending" : res == Shop.Result.Unavailable ? null : "fail";
                    app.Nav.Close(card);
                    if (key == null) { app.Nav.Toast(Loc.T("iap.unavailable")); return; }
                    if (res == Shop.Result.Ok) Fx.Confetti(app.Nav.Overlay, new Vector2(0, 300), 40);
                    app.Nav.Confirm(Loc.T($"iap.{key}_title"), Loc.T($"iap.{key}_body"), Loc.T("iap.back"), () => app.GoHome(), null, null);
                }), Theme.Teal, Color.white);
                one.GetComponentInChildren<Text>().color = Color.white; Fx.Breathe(one.transform, 0.03f, 1.2f);
            }
            bool ready = Shop.Ready && !string.IsNullOrEmpty(Shop.Price);
            if (single) { }
            else if (!ready) Ui.Label(card, Loc.T("iap.unavailable"), 36, Theme.InkSoft, TextAnchor.MiddleCenter);
            else
            {
                var buy = Ui.Button(card, Loc.F("parent.full_buy", ("price", Shop.Price)), () =>
                {
                    Shop.BuyFull(res =>
                    {
                        string key = res == Shop.Result.Ok ? "ok" : res == Shop.Result.Pending ? "pending" : res == Shop.Result.Unavailable ? null : "fail";
                        app.Nav.Close(card);
                        if (key == null) { app.Nav.Toast(Loc.T("iap.unavailable")); return; }
                        app.Nav.Confirm(Loc.T($"iap.{key}_title"), Loc.T($"iap.{key}_body"), Loc.T("iap.back"), () => app.GoHome(), null, null);
                        if (res == Shop.Result.Ok) Fx.Confetti(app.Nav.Overlay, new Vector2(0, 300), 40);
                    });
                }, Theme.Teal, Color.white);
                buy.GetComponentInChildren<Text>().color = Color.white;
                Fx.Breathe(buy.transform, 0.03f, 1.2f);
            }
            // en avantajlı: Tam Fabrika + tüm tema paketleri tek seferde
            string all = Shop.PriceOf(Shop.AllId);
            if (!single && ready && !string.IsNullOrEmpty(all) && p.Packs.Count < Tasarim.Packs.Length)
            {
                Ui.Label(card, Loc.T("offer.all_desc"), 34, Theme.InkSoft, TextAnchor.MiddleCenter, true);
                var ab = Ui.Button(card, Loc.F("offer.all_buy", ("price", all)), () => Shop.Buy(Shop.AllId, res =>
                {
                    app.Nav.Close(card);
                    if (res == Shop.Result.Ok) { Fx.Confetti(app.Nav.Overlay, new Vector2(0, 300), 40); app.Nav.Confirm(Loc.T("iap.ok_title"), Loc.T("iap.ok_body"), Loc.T("iap.back"), () => app.GoHome(), null, null); }
                    else if (res != Shop.Result.Unavailable) app.Nav.Confirm(Loc.T(res == Shop.Result.Pending ? "iap.pending_title" : "iap.fail_title"), Loc.T(res == Shop.Result.Pending ? "iap.pending_body" : "iap.fail_body"), Loc.T("iap.back"), null, null, null);
                }), Theme.Yellow, Theme.Ink, -1, 120, 40, Art.Icon("star"));
                var tag = Ui.Box(ab.transform, "Best", Theme.Red, 0, 0, Art.Pill); var trt = (RectTransform)tag.transform;
                trt.anchorMin = trt.anchorMax = new Vector2(1, 1); trt.pivot = new Vector2(1, 0.5f); trt.sizeDelta = new Vector2(260, 54); trt.anchoredPosition = new Vector2(-20, 0);
                var tl = Ui.Label(tag.transform, Loc.T("offer.best"), 28, Color.white, TextAnchor.MiddleCenter, true); ((RectTransform)tl.transform).Stretch();
            }
            Ui.Button(card, Loc.T("parent.restore"), () => Shop.Restore(ok => { app.Nav.Toast(Loc.T(ok ? "iap.restored" : "iap.nothing_to_restore")); if (ok) { app.Nav.Close(card); app.GoHome(); } }), Theme.Panel);
            Ui.Button(card, Loc.T("offer.later"), () => { Analytics.Track("paywall_later"); app.Nav.Close(card); }, Theme.Panel);
        }
    }

    /// <summary>Dekor seçimi (Ekran 15): yuva tipinin 3 seçeneği, jetonla; değişimde iade.</summary>
    public static class DecorSheet
    {
        public static void Open(App app, int slot, string type, Action done)
        {
            var p = app.Profile;
            var card = app.Nav.Modal(true);
            Ui.Label(card, Loc.F("decor.slot_options", ("slot", Loc.T("decor.slot." + type)), ("n", Catalog.ItemsFor(type).Count())), 52, Theme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Pill(card, Art.Icon("coin"), Fmt.N(p.Coins), 260, 100);
            string sel = p.Decor.TryGetValue(slot, out var cur) ? cur : Catalog.ItemsFor(type).First().Key;
            var row = Ui.HStack(card, 20, 0);
            var info = Ui.Label(card, "", 40, Theme.InkSoft, TextAnchor.MiddleCenter);
            Button action = null;
            var tiles = new List<(string key, Image box)>();
            void Refresh()
            {
                foreach (var (key, box) in tiles) box.color = key == sel ? Theme.Hex("FFF3CC") : Theme.Neutral;
                var item = Catalog.Item(sel);
                int refund = cur != null ? Catalog.Item(cur).Cost : 0;
                int need = item.Cost - p.Coins - refund;
                bool same = cur == sel;
                // jeton yetmiyorsa düğme kapanmaz: "kazanmaya git" olur ve çocuğu sıradaki bölüme götürür (hedefe yürür)
                action.interactable = !same;
                action.GetComponentInChildren<Text>().text = same ? Loc.T("common.done") : need > 0 ? Loc.F("decor.need_go", ("n", need)) : Loc.T("decor.place");
                action.GetComponent<Image>().color = need > 0 && !same ? Theme.Teal : Theme.Yellow;
            }
            foreach (var it in Catalog.ItemsFor(type))
            {
                var box = Ui.Box(row, it.Key, Theme.Neutral, -1, 330); Ui.Size(box.gameObject, -1, -1, 1);
                var v = Ui.VStack(box.transform, 8, 16, TextAnchor.MiddleCenter); v.Stretch();
                bool four = Catalog.ItemsFor(type).Count() > 3;   // 4 seçenekte sığsın
                Ui.Icon(v, Art.Decor(it.Key), four ? 140 : 170);
                Ui.Label(v, Loc.T("decor.item." + it.Key), four ? 28 : 34, Theme.Ink, TextAnchor.MiddleCenter, true);
                Ui.Label(v, Loc.F("decor.cost", ("n", it.Cost)), four ? 28 : 32, Theme.Ink, TextAnchor.MiddleCenter, true);
                var b = box.gameObject.AddComponent<Button>(); b.targetGraphic = box;
                var key = it.Key; b.onClick.AddListener(() => { Audio.Click(); sel = key; Refresh(); });
                tiles.Add((it.Key, box));
            }
            action = Ui.Button(card, Loc.T("decor.place"), () =>
            {
                var res = p.PlaceDecor(slot, sel, out int lack);
                if (res == Profile.DecorBuy.NotEnough)
                {
                    // 1.6.5: doğrudan bölüme atmak yerine yollar seçilir (sipariş, dükkân, atölye, reklam, ebeveyn)
                    Analytics.Track("decor_earn_go", ("need", lack));
                    app.Nav.Close(card);
                    CoinHelp.Open(app, lack, Art.Decor(sel), () => Open(app, slot, type, done));
                    return;
                }
                if (res == Profile.DecorBuy.Ok)
                {
                    app.Save(); Audio.Play("decor_place"); Haptic.Medium();
                    Analytics.Track("decor_place", ("slot", slot), ("item", sel));
                    app.Nav.Close(card); done?.Invoke();
                }
            });
            Ui.Label(card, Loc.T("decor.note"), 32, Theme.InkSoft, TextAnchor.MiddleCenter);
            Ui.Label(card, Loc.T("decor.bonus_note"), 30, Theme.Teal, TextAnchor.MiddleCenter, true);
            Refresh();
        }
    }

    /// <summary>Ekran 16: yeni makine tanıtımı (bir kez).</summary>
    public sealed class NewElementScreen : UiScreen
    {
        private readonly int _n; private readonly string _el;
        private RectTransform _stage;
        private float K;
        public NewElementScreen(int n, string el) { _n = n; _el = el; }

        public override void Build(RectTransform root)
        {
            float k = K = App.K;
            Audio.Play("new_item");
            Ui.Panel(root, "Bg", Theme.Sky);
            var col = Ui.VStack(root, 14 * k, (int)(24 * k), TextAnchor.UpperCenter); col.Stretch(App.PadX, 40 * k, App.PadX, 24 * k);
            Ui.Label(col, Loc.T("newel.badge"), (int)(16 * k), Theme.Red, TextAnchor.MiddleCenter, true);
            Ui.Label(col, _el == "vagon" ? Loc.T("newel.vagon.title") : Loc.T("machine." + _el), (int)(40 * k), Theme.Ink, TextAnchor.MiddleCenter, true);
            // Canlı gösterim: parça makineye girer, değişip çıkar (yazı okumadan anlaşılır)
            _stage = Ui.Rect(col, "Stage"); Ui.Size(_stage.gameObject, -1, 300 * k);
            var spr = _el == "corner" ? Art.Get("tiles/corner_SW") : _el == "wall" ? Art.Get("tiles/wall") : _el == "painter" ? Art.Get("machines/painter_red") : _el == "splitter" ? Art.Get("machines/splitter_red") : _el == "bridge" ? Art.Get("tiles/bridge") : _el == "vagon" ? Art.Get("machines/joiner") : Art.Get("machines/" + _el);
            var img = Ui.Image(_stage, spr, 230 * k, 288 * k, "Machine");
            var irt = (RectTransform)img.transform; irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f); irt.anchoredPosition = new Vector2(0, -10 * k);
            Fx.PopIn(img.transform);
            Demo(0.6f);
            var speakRow = Ui.HStack(col, 10 * k, 0, TextAnchor.MiddleLeft);
            var vida = Ui.Icon(speakRow, Art.Vida("idle"), 64 * k);
            var texts = Ui.VStack(speakRow, 6 * k, 0, TextAnchor.MiddleLeft); Ui.Size(texts.gameObject, -1, -1, 1);
            string first = null;
            for (int i = 1; i <= 4; i++)
            {
                var key = $"newel.{_el}.{i}";
                if (!Loc.S.Has(key)) continue;
                Ui.Label(texts, Loc.T(key), (int)(18 * k), Theme.Ink, TextAnchor.MiddleLeft);
                first ??= Loc.T(key);
            }
            if (first != null) Speech.Say(first);
            var vb = vida.gameObject.AddComponent<Button>(); vb.targetGraphic = vida; vb.onClick.AddListener(Speech.Repeat);
            Ui.Spacer(col);
            Ui.Button(col, Loc.T("newel.cta"), () =>
            {
                App.Profile.SeenIntros.Add(_el); App.Save();
                App.Nav.Show(new PlanScreen(_n));
            }, Theme.Yellow, Theme.Ink, -1, 70 * k, (int)(26 * k));
        }

        private (string inS, string inC, string outS, string outC) Parts() => _el switch
        {
            "cutter" => ("ham", "none", "blok", "none"),
            "painter" => ("blok", "none", "blok", "red"),
            "joiner" => ("govde", "red", "araba", "red"),
            "vagon" => ("blok", "green", "vagon", "green"),
            _ => ("blok", "red", "blok", "red"),
        };

        private Image PartImg(string shape, string color)
        {
            var im = Ui.Image(_stage, Art.Part(shape, color), 76 * K, 76 * K, "Part");
            var rt = (RectTransform)im.transform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            return im;
        }

        /// <summary>Döngü: giriş → makine → çıkış (köşe yukarı döner, duvar geri sektirir, birleştiriciye ikinci parça yukarıdan gelir).</summary>
        private void Demo(float delay)
        {
            if (Closed || _stage == null) return;
            float k = K;
            var (iS, iC, oS, oC) = Parts();
            var a = PartImg(iS, iC); var art = (RectTransform)a.transform;
            var centre = new Vector2(0, 40 * k);
            Fx.Move(art, new Vector2(-140 * k, 40 * k), _el == "wall" ? new Vector2(-70 * k, 40 * k) : centre, 0.8f, Ease.InOutQuad, delay, () =>
            {
                if (art == null) return;
                if (_el == "wall")
                {
                    Audio.Play("ui_locked", 0.5f);
                    Fx.Move(art, art.anchoredPosition, new Vector2(-140 * k, 40 * k), 0.6f, Ease.OutCubic, 0, () => { if (art != null) UnityEngine.Object.Destroy(art.gameObject); Demo(0.5f); });
                    return;
                }
                UnityEngine.Object.Destroy(art.gameObject);
                Audio.Note(_el == "cutter" ? 4 : _el == "painter" ? 5 : _el == "joiner" || _el == "vagon" ? 6 : 3, 0.7f);
                var b = PartImg(oS, oC); var brt = (RectTransform)b.transform;
                Fx.Pop(b.transform, 1.25f, 0.3f);
                var to = _el == "corner" ? new Vector2(0, 190 * k) : new Vector2(140 * k, 40 * k);
                Fx.Move(brt, centre, to, 0.8f, Ease.InOutQuad, 0.15f, () => { if (brt != null) UnityEngine.Object.Destroy(brt.gameObject); Demo(0.4f); });
            });
            if (_el == "joiner" || _el == "vagon")
            {
                var t = PartImg("teker", "none"); var trt = (RectTransform)t.transform;
                Fx.Move(trt, new Vector2(0, 150 * k), centre, 0.8f, Ease.InOutQuad, delay, () => { if (trt != null) UnityEngine.Object.Destroy(trt.gameObject); });
            }
        }
    }

    /// <summary>Ekran 06: sonuç. Yıldız damgaları, jeton, raf, set, nadir, kostüm.</summary>
    public sealed class ResultScreen : UiScreen
    {
        private readonly int _n; private readonly LevelResult _r; private readonly Level _lv;
        /// <summary>lv: sürpriz siparişte o bölümün renk değişmiş hâli (null: normal bölüm).</summary>
        public ResultScreen(int n, LevelResult r, Level lv = null) { _n = n; _r = r; _lv = lv; }

        public override void Build(RectTransform root)
        {
            float k = App.K;
            Audio.Duck(true);
            Ui.Panel(root, "Bg", Theme.SoftYellow);
            var col = Ui.VStack(root, 16 * k, (int)(20 * k), TextAnchor.UpperCenter); col.Stretch(App.PadX, 40 * k, App.PadX, 28 * k);
            Ui.Label(col, Loc.T("result.title"), (int)(40 * k), Theme.Ink, TextAnchor.MiddleCenter, true);
            // "Sipariş hazır!" tahtadaki başarı anında söylendi; burada tekrar edilmez (1.6.1: arka arkaya iki kez duyuluyordu)
            var o = (_lv ?? App.Level(_n)).Order[0];
            var hero = Ui.HStack(col, 16 * k, 0, TextAnchor.MiddleCenter);
            var p = App.Profile;
            var vida = Ui.Icon(hero, Art.Vida(_r.Costume == "tulum" || p.Costume == "tulum" ? "tulum" : "mutlu"), 120 * k);
            Fx.Breathe(vida.transform, 0.05f, 1.0f);
            var toy = Ui.Icon(hero, Art.Part(o.Shape, o.Color), 150 * k);
            Fx.PopIn(toy.transform, 0.4f);
            if (_r.Shiny != null) Fx.Shimmer(toy);
            // yıldızlar ve kriter yazıları AYRI satırlarda, sabit sütun genişliğinde: damga büyürken yazının üstüne binmez
            string[] labels = { "result.star1", "result.star2", "result.star3" };
            var stars = Ui.HStack(col, 8 * k, 0, TextAnchor.MiddleCenter); Ui.Size(stars.gameObject, -1, 104 * k);
            var names = Ui.HStack(col, 8 * k, 0, TextAnchor.UpperCenter); Ui.Size(names.gameObject, -1, 40 * k);
            for (int i = 0; i < 3; i++)
            {
                bool got = i < _r.Stars;
                var cell = Ui.Rect(stars, "S" + i); Ui.Size(cell.gameObject, 112 * k, 104 * k);
                var s = Ui.Icon(cell, Art.Icon(got ? "star" : "star_empty"), (i == 1 ? 84 : 72) * k);
                var srt = (RectTransform)s.transform; srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f); srt.anchoredPosition = Vector2.zero;
                var lb = Ui.Label(names, Loc.T(labels[i]), (int)(14 * k), got ? Theme.Ink : Theme.A(Theme.Ink, 0.45f), TextAnchor.UpperCenter, true);
                Ui.Size(lb.gameObject, 112 * k, 40 * k);
                if (got)
                {
                    int idx = i;
                    s.transform.localScale = Vector3.zero;
                    Fx.Scale(s.transform, 1.5f, 1f, 0.4f, Ease.OutBack, 0.35f * i + 0.3f, () => { Audio.Play("star_" + (idx + 1)); Haptic.Light(); });
                }
            }
            var card = Ui.Card(col, 10 * k, (int)(16 * k));
            var cr = Ui.HStack(card, 10, 0, TextAnchor.MiddleLeft);
            if (_r.Coins <= 0) cr.gameObject.SetActive(false);   // "Jeton +0" çocuğa boşuna oynadım dedirtir; gizli
            Ui.Icon(cr, Art.Icon("coin"), 30 * k);
            var cl = Ui.Label(cr, Loc.T("result.coins"), (int)(17 * k), Theme.Ink, TextAnchor.MiddleLeft, true); Ui.Size(cl.gameObject, -1, -1, 1);
            var coinTxt = Ui.Label(cr, "+0", (int)(17 * k), Theme.Ink, TextAnchor.MiddleRight, true);
            // jeton hemen sayılır (1.6.1: 1,2 sn "+0" görünüyordu; çocuk "boşuna oynadım" sanıyordu)
            Fx.Count(coinTxt, 0, _r.Coins, 0.45f, n => "+" + n, 0f, _ => Audio.Play("coins", 0.5f));
            if (_r.TownBonus > 0)
            {
                // kasabada büyütülen fabrikanın katkısı görünür olsun
                var trow = Ui.HStack(card, 6 * k, 0, TextAnchor.MiddleLeft);
                Ui.Icon(trow, Art.Get("kasaba/fabrika_" + Kasaba.LevelOf(p, "fabrika")), 30 * k);
                Ui.Label(trow, Loc.F("result.town_bonus", ("n", _r.TownBonus)), (int)(14 * k), Theme.Teal, TextAnchor.MiddleLeft, true);
            }
            if (_r.MasterCoins > 0)
            {
                Badge(card, Loc.F("result.master", ("n", _r.MasterCoins)), "rare", k, Theme.YellowDark);
                Fx.To(card, 0.01f, Ease.Linear, _ => { }, () => { if (!Closed) Speech.Say(Loc.T("result.master_say")); }, 1.9f, "master");
            }
            if (_r.SetTotal > 0) Ui.Label(card, Loc.F("result.shelf", ("toy", Loc.S.OrderItem(o.Shape, o.Color, 1).Replace(" ×1", "")), ("a", _r.SetHave), ("b", _r.SetTotal)), (int)(14 * k), Theme.InkSoft);
            if (_r.Shiny != null) Badge(card, Loc.T("result.rare"), "rare", k, Theme.Teal);
            if (_r.Costume != null) Badge(card, Loc.T("result.costume"), "set_complete", k, Theme.Blue);
            if (_r.CrateToys.Count > 0)
            {
                // fabrika ↔ dükkân: yapılan oyuncaklar dükkânın kolisine gider
                var crow = Ui.HStack(card, 6 * k, 0, TextAnchor.MiddleLeft);
                Ui.Icon(crow, Art.Get("dukkan/sandik"), 34 * k);
                var ct = Ui.Label(crow, Loc.F("result.crate", ("n", _r.CrateToys.Count)), (int)(15 * k), Theme.Ink, TextAnchor.MiddleLeft, true); Ui.Size(ct.gameObject, -1, -1, 1);
                foreach (var key in _r.CrateToys.Distinct().Take(3)) { var (sh, co) = Atolye.Split(key); Ui.Icon(crow, Art.Part(sh, co), 34 * k); }
                Fx.PopIn(crow, 0.35f, 1.9f);
            }
            Ui.Spacer(col);
            bool last = _n >= Catalog.TotalLevels;
            Ui.Button(col, Loc.T("result.next"), () =>
            {
                Audio.Duck(false);
                // katın son bölümü: fabrikaya dön (asansör töreni orada); yoksa sıradaki bölüm
                // bölüm sonu doğal mola: (sınırlı) geçiş reklamı, sonra sıradaki bölüm
                Ads.Interstitial("level_next", App.Profile.ShopDay, () => { if (last || _n == Catalog.LastOf(Catalog.FloorOf(_n))) App.GoFactory(); else FactoryScreen.StartLevel(App, _n + 1); });
            }, Theme.Ink, Color.white, -1, 66 * k, (int)(26 * k)).GetComponentInChildren<Text>().color = Color.white;
            // fabrika → dükkân: yapılan oyuncaklar koliye gitti, dükkânda sat
            if (_r.CrateToys != null && _r.CrateToys.Count > 0)
                Ui.Button(col, Loc.T("result.to_shop"), () => { Audio.Duck(false); Ads.Interstitial("level_done", App.Profile.ShopDay, () => App.Nav.Show(new ShopScreen())); }, Theme.Yellow, Theme.Ink, -1, 54 * k, (int)(18 * k), Art.Get("dukkan/sandik"));
            if (_r.Stars < 3 && _lv == null) Ui.Button(col, Loc.T("result.retry_star"), () => { Audio.Duck(false); App.Nav.Show(new PlanScreen(_n)); }, Theme.Panel, Theme.Ink, -1, 52 * k, (int)(16 * k));
            GameNav.Row(col, App, "", 52 * k, () => Audio.Duck(false));   // fabrika kat ekranı dahil tüm oyunlar
            if (_r.Stars == 3 || _r.Costume != null) Fx.Confetti(App.Nav.Overlay, new Vector2(0, 200), 40);
        }

        private void Badge(RectTransform parent, string text, string sfx, float k, Color c)
        {
            var b = Ui.Box(parent, "Badge", c, -1, 44 * k);
            var t = Ui.Label(b.transform, text, (int)(16 * k), Color.white, TextAnchor.MiddleCenter, true); ((RectTransform)t.transform).Stretch();
            Fx.Shimmer(b);
            Fx.To(b, 0.01f, Ease.Linear, _ => { }, () => Audio.Play(sfx), 1.6f);
            Fx.PopIn(b.transform, 0.35f, 1.6f);
        }

        public override void OnClose() => Audio.Duck(false);
    }

    /// <summary>Ekran 07: raf. Setler, eksik yuvanın hangi bölümden geldiği, nadirler.</summary>
    public sealed class ShelfScreen : UiScreen
    {
        private int _tab;
        public override void Build(RectTransform root) => Draw(root);

        private void Draw(RectTransform root)
        {
            Ui.Clear(root);
            float k = App.K;
            var p = App.Profile;
            Ui.Panel(root, "Bg", Theme.Cream);
            var col = Ui.VStack(root, 16 * k, (int)(16 * k), TextAnchor.UpperCenter); col.Stretch(App.PadX, 16 * k, App.PadX, 0);
            var head = Ui.HStack(col, 10 * k, 0, TextAnchor.MiddleLeft);
            Ui.IconButton(head, Art.Icon("back"), Loc.T("common.back_factory"), () => App.GoHome(), 48 * k);
            Ui.Label(head, Loc.T("shelf.title"), (int)(28 * k), Theme.Ink, TextAnchor.MiddleLeft, true);
            var tabs = Ui.HStack(col, 8 * k, 0, TextAnchor.MiddleLeft);
            for (int i = 0; i < Catalog.Sets.Length; i++)
            {
                var set = Catalog.Sets[i]; int ii = i;
                string label = i == 0 ? Loc.F("shelf.set_toyshop", ("a", set.Items.Count(x => p.Toys.Contains(x.toy))), ("b", set.Items.Count)) : Loc.T(set.Id == "trenler" ? "shelf.set_trains" : "shelf.set_cars");
                var b = Ui.Button(tabs, label, () => { _tab = ii; Draw(Root); }, _tab == i ? Theme.Ink : Theme.Panel, _tab == i ? Color.white : Theme.InkSoft, -1, 44 * k, (int)(15 * k));
                Ui.Size(b.gameObject, -1, 44 * k, 1);
                if (_tab == i) b.GetComponentInChildren<Text>().color = Color.white;
            }
            var shelf = Ui.Box(col, "Shelf", Theme.Wood);
            var grid = Ui.Rect(shelf.transform, "Grid"); grid.Stretch(12 * k, 12 * k, 12 * k, 12 * k);
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            float cw = (390 * k - 32 * k - 24 * k - 20 * k) / 3f;
            gl.cellSize = new Vector2(cw, 104 * k); gl.spacing = new Vector2(10 * k, 10 * k); gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 3;
            var cur = Catalog.Sets[_tab];
            Ui.Size(shelf.gameObject, -1, Mathf.Ceil(cur.Items.Count / 3f) * 114 * k + 24 * k);
            foreach (var (toy, lvl) in cur.Items)
            {
                bool have = p.Toys.Contains(toy);
                var cell = Ui.Box(grid, toy, have ? Theme.Hex("A8723C") : Theme.A(Theme.Hex("A8723C"), 0.4f));
                var v = Ui.VStack(cell.transform, 4, 6, TextAnchor.MiddleCenter); v.Stretch();
                var parts = toy.Split('_');
                var img = Ui.Icon(v, Art.Part(parts[0], parts[1]), 60 * k);
                if (!have) img.color = new Color(0.35f, 0.22f, 0.1f, 1);
                Ui.Label(v, have ? Loc.S.OrderItem(parts[0], parts[1], 1).Replace(" ×1", "") : Loc.F("shelf.missing_from", ("n", lvl)), (int)(13 * k), Color.white, TextAnchor.MiddleCenter, true);
                if (have)
                {
                    // sahiplik: "Sen yaptın" etiketi; dokununca Vida hangi bölümde yaptığını hatırlatır
                    Ui.Label(v, Loc.T("shelf.made_by_you"), (int)(11 * k), Theme.Hex("FFE7A8"), TextAnchor.MiddleCenter, true);
                    var cb = cell.gameObject.AddComponent<Button>(); cb.targetGraphic = cell; int lv0 = lvl; var irt0 = img.transform;
                    cb.onClick.AddListener(() =>
                    {
                        Fx.Pop(irt0, 1.3f, 0.35f); Audio.Play("decor_place", 0.7f); Haptic.Light();
                        var say = Loc.F("shelf.you_made_at", ("n", lv0)); App.Nav.Toast(say, 2.2f); Speech.Say(say);
                    });
                }
                if (p.NewToys.Contains(toy))
                {
                    var nb = Ui.Box(cell.transform, "New", Theme.Red);
                    ((RectTransform)nb.transform).Place(cw - 64 * k, -8 * k, 60 * k, 22 * k);
                    var nt = Ui.Label(nb.transform, Loc.T("common.new_badge"), (int)(11 * k), Theme.Ink, TextAnchor.MiddleCenter, true); ((RectTransform)nt.transform).Stretch();
                }
            }
            if (_tab == 0)
            {
                var rw = Ui.Card(col, 6 * k, (int)(12 * k));
                var rr = Ui.HStack(rw, 12 * k, 0, TextAnchor.MiddleLeft);
                Ui.Icon(rr, Art.Vida("tulum"), 56 * k);
                var rv = Ui.VStack(rr, 6, 0, TextAnchor.MiddleLeft); Ui.Size(rv.gameObject, -1, -1, 1);
                Ui.Label(rv, Loc.T("shelf.set_reward"), (int)(15 * k), Theme.Ink, TextAnchor.MiddleLeft, true);
                Ui.Bar(rv, 12 * k, Theme.Red, Theme.Neutral)((float)cur.Items.Count(x => p.Toys.Contains(x.toy)) / cur.Items.Count);
            }
            Ui.Label(col, Loc.T("shelf.rare_title"), (int)(13 * k), Theme.InkSoft, TextAnchor.MiddleLeft, true);
            var rare = Ui.HStack(col, 10 * k, 0);
            foreach (var r in new[] { "top_red", "blok_blue" })
            {
                var b = Ui.Box(rare, r, Theme.Panel, -1, 84 * k); Ui.Size(b.gameObject, -1, -1, 1);
                var parts = r.Split('_');
                var ic = Ui.Icon(b.transform, Art.Part(parts[0], parts[1]), 56 * k);
                ((RectTransform)ic.transform).anchoredPosition = Vector2.zero;
                if (!p.Rare.Contains(r)) ic.color = Theme.A(Color.white, 0.3f); else Fx.Shimmer(ic);
            }
            Ui.Label(col, Loc.T("shelf.rare_note"), (int)(13 * k), Theme.InkSoft);
            if (p.NewToys.Count > 0) { p.NewToys.Clear(); App.Save(); }
        }
    }

    /// <summary>Ekran 20: çocuk ayarları (dil, yaş, süre ve satın alma ebeveynde).</summary>
    public sealed class SettingsScreen : UiScreen
    {
        public override void Build(RectTransform root)
        {
            float k = App.K;
            var s = App.Profile.Settings;
            Ui.Panel(root, "Bg", Theme.SkyLight);
            var col = Ui.VStack(root, 14 * k, (int)(20 * k), TextAnchor.UpperCenter); col.Stretch(App.PadX, 16 * k, App.PadX, 0);
            var head = Ui.HStack(col, 10 * k, 0, TextAnchor.MiddleLeft);
            Ui.IconButton(head, Art.Icon("back"), Loc.T("common.back_factory"), () => App.GoHome(), 48 * k);
            Ui.Label(head, Loc.T("settings.title"), (int)(28 * k), Theme.Ink, TextAnchor.MiddleLeft, true);
            Toggle(col, "settings.music", "music", s.Music, v => { s.Music = v; Audio.SetMusic(v); });
            Toggle(col, "settings.sfx", "sound_on", s.Sfx, v => { s.Sfx = v; Audio.Sfx = v; });
            if (Speech.Available || Speech.HasRecorded) Toggle(col, "settings.voice", "voice", s.Voice, v => s.Voice = v);
            Toggle(col, "settings.speed", "speed2x", s.Speed2x, v => s.Speed2x = v, on => Loc.F("plan.speed", ("n", on ? 2 : 1)));
            var rrow = Ui.Button(col, Loc.T("push.setting") + ": " + Notify.ModeLabel(s.Remind), () => Notify.Choose(App), Theme.Panel, Theme.Ink, -1, 60 * k, (int)(18 * k), Art.Icon("bell"));
            Ui.Button(col, Loc.T("settings.book"), MachineBook, Theme.Panel, Theme.Ink, -1, 60 * k, (int)(18 * k), Art.Icon("book"));
            Ui.Spacer(col);
            Ui.Label(col, Loc.T("settings.note"), (int)(14 * k), Theme.InkSoft, TextAnchor.MiddleCenter);
            Ui.Label(col, Loc.F("settings.version", ("v", Application.version)), (int)(13 * k), Theme.InkSoft, TextAnchor.MiddleCenter);
        }

        private void Toggle(Transform parent, string key, string icon, bool on, Action<bool> set, Func<bool, string> label = null)
        {
            label ??= v => Loc.T(v ? "parent.on" : "parent.off");
            float k = App.K;
            var row = Ui.Box(parent, key, Theme.Panel, -1, 60 * k);
            var h = Ui.HStack(row.transform, 12 * k, (int)(12 * k), TextAnchor.MiddleLeft); h.Stretch();
            Ui.Icon(h, Art.Icon(icon), 36 * k);
            var l = Ui.Label(h, Loc.T(key), (int)(18 * k), Theme.Ink, TextAnchor.MiddleLeft, true); Ui.Size(l.gameObject, -1, -1, 1);
            var state = Ui.Label(h, label(on), (int)(16 * k), on ? Theme.Teal : Theme.InkSoft, TextAnchor.MiddleRight, true);
            var b = row.gameObject.AddComponent<Button>(); b.targetGraphic = row;
            b.onClick.AddListener(() =>
            {
                on = !on; set(on); App.Save(); Audio.Click();
                state.text = label(on); state.color = on ? Theme.Teal : Theme.InkSoft;
            });
        }

        private void MachineBook()
        {
            var card = App.Nav.Modal(true);
            Ui.Label(card, Loc.T("settings.book"), 56, Theme.Ink, TextAnchor.MiddleCenter, true);
            int reached = App.Profile.HighestUnlocked(Catalog.TotalLevels);
            foreach (var (el, lvl) in new[] { ("belt", 1), ("corner", 3), ("cutter", 4), ("painter", 6), ("wall", 9), ("joiner", 11) })
            {
                if (lvl > reached) continue;
                var row = Ui.HStack(card, 20, 0, TextAnchor.MiddleLeft);
                var spr = el == "belt" ? Art.Get("tiles/belt_EW") : el == "corner" ? Art.Get("tiles/corner_SW") : el == "wall" ? Art.Get("tiles/wall") : el == "painter" ? Art.Get("machines/painter_blue") : Art.Get("machines/" + el);
                Ui.Image(row, spr, 110, 138);
                var v = Ui.VStack(row, 4, 0, TextAnchor.MiddleLeft); Ui.Size(v.gameObject, -1, -1, 1);
                Ui.Label(v, Loc.T("machine." + el), 44, Theme.Ink, TextAnchor.MiddleLeft, true);
                Ui.Label(v, Loc.T("machine." + el + ".desc"), 36, Theme.InkSoft);
            }
        }
    }

    /// <summary>Ebeveyn kapısı (Ekran 08): yazıyla sayı, rakamla cevap; 3 yanlışta 30 sn.</summary>
    public static class ParentGateModal
    {
        public static void Open(App app, Action onOk)
        {
            if (!string.IsNullOrEmpty(app.Profile.ParentPin)) { PinModal.Verify(app, onOk); return; }   // şifre varsa yalnız şifre
            var gate = new ParentGate();
            var card = app.Nav.Modal(true);
            Ui.Label(card, Loc.T("parent.title"), 56, Theme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Label(card, Loc.T("parent.gate"), 40, Theme.InkSoft, TextAnchor.MiddleCenter);
            var words = Ui.Label(card, ParentGate.Words(gate.Number, Loc.Lang), 84, Theme.Ink, TextAnchor.MiddleCenter, true);
            var entry = Ui.Box(card, "Entry", Theme.SkyLight, -1, 160);
            var et = Ui.Label(entry.transform, "__", 84, Theme.Ink, TextAnchor.MiddleCenter, true); ((RectTransform)et.transform).Stretch();
            var msg = Ui.Label(card, "", 36, Theme.Red, TextAnchor.MiddleCenter);
            string typed = "";
            var grid = Ui.Rect(card, "Keys");
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(250, 140); gl.spacing = new Vector2(20, 20); gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 3; gl.childAlignment = TextAnchor.MiddleCenter;
            Ui.Size(grid.gameObject, -1, 4 * 140 + 60);
            foreach (var key in new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "⌫", "0", "OK" })
            {
                string kk = key;
                Ui.Button(grid, kk == "OK" ? Loc.T("common.ok") : kk, () =>
                {
                    if (kk == "⌫") typed = "";
                    else if (kk == "OK")
                    {
                        var r = gate.Check(typed, Time.unscaledTime);
                        typed = "";
                        if (r == ParentGate.Answer.Ok) { Audio.Play("gate_ok"); app.Nav.Close(card); Analytics.Track("gate_open", ("reason", "parent")); onOk?.Invoke(); return; }
                        Audio.Play("gate_wrong");
                        msg.text = r == ParentGate.Answer.Locked ? Loc.F("parent.gate_wait", ("n", Mathf.CeilToInt((float)gate.LockSecondsLeft(Time.unscaledTime)))) : Loc.T("parent.gate_wrong");
                        words.text = ParentGate.Words(gate.Number, Loc.Lang);
                    }
                    else if (typed.Length < 2) typed += kk;
                    et.text = typed.Length == 0 ? "__" : typed;
                }, kk == "OK" ? Theme.Yellow : Theme.Neutral, Theme.Ink, -1, 140, 60);
            }
            Ui.Label(card, Loc.T("parent.gate_note"), 32, Theme.InkSoft, TextAnchor.MiddleCenter);
        }
    }

    /// <summary>Ebeveyn köşesi (Ekran 08 açık hâli). Satın almalar Sprint 3'te (Unity IAP) bağlanır.</summary>
    public sealed class ParentScreen : UiScreen
    {
        public override void Build(RectTransform root)
        {
            float k = App.K;
            var p = App.Profile;
            Ui.Panel(root, "Bg", Theme.Panel);
            // kaydırılabilir içerik (test: ekran aşağı kaymıyordu; dil ve yaş satırları ekranın altında kalıp bulunamıyordu)
            var view = Ui.Rect(root, "View"); view.Stretch(0, 16 * k, 0, 0);
            var vimg = view.gameObject.AddComponent<Image>(); vimg.color = new Color(1, 1, 1, 0);   // boş alandan da sürüklenir
            view.gameObject.AddComponent<RectMask2D>();
            var col = Ui.VStack(view, 12 * k, (int)(20 * k), TextAnchor.UpperCenter);
            col.anchorMin = new Vector2(0, 1); col.anchorMax = new Vector2(1, 1); col.pivot = new Vector2(0.5f, 1);
            col.offsetMin = new Vector2(App.PadX, 0); col.offsetMax = new Vector2(-App.PadX, 0); col.anchoredPosition = new Vector2(0, 0);
            col.GetComponent<VerticalLayoutGroup>().padding.bottom = (int)(60 * k);
            var fit = col.gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = view.gameObject.AddComponent<ScrollRect>(); sr.content = col; sr.viewport = view; sr.horizontal = false; sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic; sr.inertia = true; sr.decelerationRate = 0.135f; sr.scrollSensitivity = 30;
            var head = Ui.HStack(col, 10 * k, 0, TextAnchor.MiddleLeft);
            Ui.IconButton(head, Art.Icon("back"), Loc.T("common.back_factory"), () => App.GoHome(), 48 * k, Theme.Neutral);
            Ui.Label(head, Loc.T("parent.title"), (int)(26 * k), Theme.Ink, TextAnchor.MiddleLeft, true);

            // haftalık özet: çocuk bu hafta ne yaptı (veri cihazda kalır).
            // 1.6.2: tek sayaç kaynağı (Bag.Week). 1.6.1'de üstteki cümle ve alttaki kutular ayrı sayaçlardan okuyup çelişiyordu.
            Daily.Roll(p, DateTime.Now);
            {
                var now = DateTime.Now;
                int W(string key) => Bag.Week(p, key, now);
                var wc = Ui.Card(col, 6 * k, (int)(14 * k));
                Ui.Label(wc, Loc.T("report.title"), (int)(18 * k), Theme.Ink, TextAnchor.MiddleLeft, true);
                RectTransform grid = null;
                void Stat(Sprite ic, int n, string key)
                {
                    var cell = Ui.VStack(grid, 2 * k, 0, TextAnchor.MiddleCenter); Ui.Size(cell.gameObject, 74 * k, 78 * k);
                    Ui.Icon(cell, ic, 28 * k);
                    Ui.Label(cell, n.ToString(), (int)(19 * k), Theme.Ink, TextAnchor.MiddleCenter, true);
                    var l = Ui.Label(cell, Loc.T(key), (int)(11 * k), Theme.InkSoft, TextAnchor.MiddleCenter); l.resizeTextForBestFit = true; l.resizeTextMinSize = (int)(8 * k); l.resizeTextMaxSize = (int)(11 * k);
                }
                grid = Ui.HStack(wc, 6 * k, 0, TextAnchor.MiddleCenter); Ui.Size(grid.gameObject, -1, 78 * k);
                Stat(Art.Icon("check"), W("days"), "report.days");
                Stat(Art.Icon("play"), W("sec") / 60, "report.minutes");
                Stat(Art.Icon("star"), W("puzzles"), "report.puzzles");
                Stat(Art.Get("kasaba/dukkan_1"), W("shop"), "report.shop");
                grid = Ui.HStack(wc, 6 * k, 0, TextAnchor.MiddleCenter); Ui.Size(grid.gameObject, -1, 78 * k);
                Stat(Art.Icon("palette"), W("designs"), "report.designs");
                Stat(Art.Icon("order"), W("orders"), "report.orders");
                Stat(Art.Icon("coin"), W("sales"), "report.sales");
                Stat(Art.Get("dukkan/sepet"), W("baskets"), "report.baskets");
                // bu hafta pratik yaptıkları: yalnız gerçekten oynadığı alanlar (genel bir cümle değil)
                var learned = new List<string>();
                if (W("puzzles") > 0) learned.Add("parent.learn.puzzle");
                if (W("shop") > 0) learned.Add("parent.learn.shop");
                if (W("designs") > 0) learned.Add("parent.learn.design");
                if (W("orders") > 0) learned.Add("parent.learn.order");
                if (W("baskets") > 0) learned.Add("parent.learn.play");
                var lt = Ui.Label(wc, Loc.T(learned.Count > 0 ? "parent.learned" : "parent.week_none"), (int)(14 * k), learned.Count > 0 ? Theme.Ink : Theme.InkSoft, TextAnchor.MiddleLeft, learned.Count > 0);
                foreach (var key in learned)
                {
                    var lr = Ui.HStack(wc, 6 * k, 0, TextAnchor.MiddleLeft); Ui.Size(lr.gameObject, -1, 20 * k);
                    Ui.Icon(lr, Art.Icon("check"), 16 * k);
                    var ll = Ui.Label(lr, Loc.T(key), (int)(13 * k), Theme.InkSoft, TextAnchor.MiddleLeft); Ui.Size(ll.gameObject, -1, 20 * k, 1);
                    ll.resizeTextForBestFit = true; ll.resizeTextMinSize = (int)(9 * k); ll.resizeTextMaxSize = (int)(13 * k);
                }
                var colors = Bag.WeekColors(p, now);
                var crow = Ui.HStack(wc, 6 * k, 0, TextAnchor.MiddleLeft); Ui.Size(crow.gameObject, -1, 30 * k);
                Ui.Label(crow, Loc.T("report.colors"), (int)(13 * k), Theme.InkSoft, TextAnchor.MiddleLeft);
                foreach (var c in colors) { var d = Ui.Box(crow, "C", DesignView.Tint(c), 0, 0, Art.Round); Ui.InkLine(d, 2); Ui.Size(d.gameObject, 22 * k, 22 * k); }
                if (colors.Length == 0) Ui.Label(crow, "–", (int)(13 * k), Theme.InkSoft, TextAnchor.MiddleLeft);
                // son tasarımlar: çocuğun emeği görünür
                var drow = Ui.HStack(wc, 8 * k, 0, TextAnchor.MiddleLeft); Ui.Size(drow.gameObject, -1, 64 * k);
                foreach (var d in p.Designs.AsEnumerable().Reverse().Take(4)) { var h = Ui.Rect(drow, "D"); Ui.Size(h.gameObject, 60 * k, 60 * k); DesignView.Build(h, d, 58 * k, "V"); }
                if (p.Designs.Count == 0) Ui.Label(drow, Loc.T("report.none"), (int)(13 * k), Theme.InkSoft, TextAnchor.MiddleLeft);
                var mine = Rozet.All.Where(b => p.Badges.Contains(b.id)).ToList();
                if (mine.Count > 0)
                {
                    var brow = Ui.HStack(wc, 5 * k, 0, TextAnchor.MiddleLeft); Ui.Size(brow.gameObject, -1, 30 * k);
                    Ui.Label(brow, Loc.T("badge.parent") + " " + mine.Count + "/" + Rozet.All.Length, (int)(13 * k), Theme.InkSoft, TextAnchor.MiddleLeft);
                    foreach (var bd in mine.Skip(Math.Max(0, mine.Count - 7))) Ui.Icon(brow, Art.Get(bd.art), 26 * k);   // en son kazanılan 7 rozet
                }
                Analytics.Track("report_view", ("designs", W("designs")), ("min", W("sec") / 60));
            }
            // yaş ve dil: en çok aranan iki ayar, özetin hemen altında (iki kardeş / büyüyen çocuk için yaş buradan değişir)
            Row(col, Loc.T("parent.age"), (p.KidAge >= 13 ? Loc.T("age.13plus") : p.KidAge > 0 ? p.KidAge.ToString() : "–") + " · " + Loc.T(p.Mode == PlayMode.Apprentice ? "mode.apprentice" : p.Mode == PlayMode.Engineer ? "mode.engineer" : "mode.master"), () => App.Nav.Show(new AgeScreen(true)));
            Row(col, Loc.T("parent.language"), Loc.NativeName[Loc.Lang], () =>
            {
                // Dil seçimi: her dil kendi adıyla (çeviri bilmeyen ebeveyn de bulur)
                var card = App.Nav.Modal(true);
                foreach (var lang in Loc.Langs)
                {
                    var l = lang;
                    var b = Ui.Button(card, Loc.NativeName[l], () =>
                    {
                        App.Nav.Close(card);
                        p.Settings.Lang = l; App.Save(); Loc.Load(l); Speech.SetLang(l); Analytics.RefreshProps(p);
                        Analytics.Track("lang_set", ("lang", l));
                        App.Nav.Show(new ParentScreen());
                    }, l == Loc.Lang ? Theme.Yellow : Theme.Neutral, Theme.Ink, -1, 120, 48);
                    // Her dil adı kendi yazısıyla: Arapça adı yalnız Arapça fontta görünür
                    var t = b.GetComponentInChildren<Text>();
                    if (l == "ar" && !Loc.Rtl) { t.font = Resources.Load<Font>("fonts/MF-ArabicBlack"); t.text = Arabic.Visual(Arabic.Shape(Loc.NativeName[l])); }
                }
            });
            Row(col, Loc.T("parent.rate"), "▶", () => StoreReview.Open(App, "parent"));
            // çocuğun dilek listesi: ebeveyn hediye eder (satın alma ebeveyn alanında)
            var wishes = p.Wishes.Where(w => w == "full" ? !p.HasFull : w.StartsWith("pack:") && !p.Packs.Contains(w.Substring(5))).ToList();
            if (wishes.Count > 0)
            {
                var wc = Ui.Card(col, 6 * k, (int)(14 * k)); Ui.Size(wc.gameObject, -1, (46 + 58 * wishes.Count) * k);
                Ui.Label(wc, Loc.T("wish.parent_title"), (int)(18 * k), Theme.Ink, TextAnchor.MiddleLeft, true);
                foreach (var w in wishes)
                {
                    var r = Ui.HStack(wc, 10 * k, 0, TextAnchor.MiddleLeft); Ui.Size(r.gameObject, -1, 50 * k);
                    bool full = w == "full"; string pk = full ? null : w.Substring(5);
                    if (full) Ui.Icon(r, Art.Icon("star"), 40 * k);
                    else { var dv = DesignView.Build(Ui.Rect(r, "Ic"), Tasarim.PackPreview(pk), 40 * k, "V"); Ui.Size(dv.parent.gameObject, 40 * k, 40 * k); }
                    var l = Ui.Label(r, Loc.T(full ? "parent.noads_title" : "atl2.pack." + pk), (int)(16 * k), Theme.Ink, TextAnchor.MiddleLeft, true); Ui.Size(l.gameObject, -1, -1, 1);
                    Ui.Button(r, Loc.T("wish.gift"), () => { Analytics.Track("wish_open", ("item", w)); if (full) Offer.Open(App); else PackOffer.Open(App, pk, () => App.Nav.Show(new ParentScreen())); },
                        Theme.Teal, Color.white, 130 * k, 44 * k, (int)(15 * k), Art.Icon("gift")).GetComponentInChildren<Text>().color = Color.white;
                }
            }
            if (Ads.Enabled) FullCard(col, k);   // reklam sağlayıcısı bağlanınca "reklamsız" satın alma görünür
            Row(col, Loc.T("shop.factory_big"), "", () => App.GoFactory());
            Row(col, Loc.T("pin.row"), Loc.T(string.IsNullOrEmpty(p.ParentPin) ? "pin.none" : "pin.change"), () => PinModal.Create(App, () => App.Nav.Show(new ParentScreen())));
            Row(col, Loc.T("parent.break"), p.Settings.BreakEnabled ? Loc.F("parent.break_val", ("n", p.Settings.BreakMinutes)) : Loc.T("parent.off"), () =>
            {
                int[] opts = { 10, 20, 30, 45 };
                if (!p.Settings.BreakEnabled && string.IsNullOrEmpty(p.ParentPin))
                {
                    // çocuk sayı okuyabiliyorsa kelime kapısını geçer: süre sınırı ancak şifreyle anlamlı
                    PinModal.Create(App, () => { p.Settings.BreakEnabled = true; p.Settings.BreakMinutes = 10; App.Save(); App.Nav.Show(new ParentScreen()); });
                    return;
                }
                if (!p.Settings.BreakEnabled) { p.Settings.BreakEnabled = true; p.Settings.BreakMinutes = 10; }
                else if (p.Settings.BreakMinutes >= 45) p.Settings.BreakEnabled = false;
                else p.Settings.BreakMinutes = opts.First(o => o > p.Settings.BreakMinutes);
                App.Save(); App.Nav.Show(new ParentScreen());
            });
            if (Ads.Enabled && (Application.platform == RuntimePlatform.IPhonePlayer || Application.isEditor))
                Row(col, Loc.T("parent.restore"), "", () => Shop.Restore(ok => App.Nav.Toast(Loc.T(ok ? "iap.restored" : "iap.nothing_to_restore"))));
            Row(col, Loc.T("parent.privacy"), "", () => PrivacyModal(App));
            Row(col, Loc.T("parent.terms"), "", () => Application.OpenURL(Links.Terms));
            Row(col, Loc.T("parent.support"), Loc.F("parent.support_id", ("id", p.InstallId.Substring(0, 8))), () =>
            {
                GUIUtility.systemCopyBuffer = p.InstallId;
                Application.OpenURL($"mailto:{Links.SupportMail}?subject=Minik%20Fabrika%20{p.InstallId.Substring(0, 8)}");
            });
            var reset = Ui.Button(col, Loc.T("parent.reset"), () => App.Nav.Toast(Loc.T("plan.clear_hold")), Theme.Neutral, Theme.Red, -1, 52 * k, (int)(15 * k));
            var hold = reset.gameObject.AddComponent<HoldButton>(); hold.Seconds = 1.5f;
            hold.OnHold = () => App.Nav.Confirm(Loc.T("parent.reset"), Loc.T("parent.reset_confirm"), Loc.T("common.delete"), () =>
            {
                App.Store.DeleteAll();
                App.ResetProfile();
                App.Nav.Toast(Loc.T("parent.reset_done"));
                App.GoHome();
            }, Loc.T("common.back"), null);
            Ui.Spacer(col);
            Ui.Label(col, Loc.T("parent.note"), (int)(12 * k), Theme.InkSoft, TextAnchor.MiddleCenter);
            // Mağaza fiyatı/makbuzu sonradan gelirse kart yenilenir
            _onShop = () => { if (!Closed && App.Nav.Current == this) App.Nav.Show(new ParentScreen()); };
            Shop.Changed += _onShop;
        }

        /// <summary>Tam sürüm kartı: açıklama + fiyatlı satın al (yalnız burada) ya da "açık" durumu.</summary>
        private void FullCard(Transform parent, float k)
        {
            var p = App.Profile;
            var card = Ui.Box(parent, "Full", p.HasFull ? Theme.Hex("DDF5EE") : Theme.Hex("FFF3CC"), -1, -1);
            if (p.HasFull) Ui.Size(card.gameObject, -1, 64 * k);   // satın alınmamışsa kart içeriği kadar uzar (1.6.1: sabit 250 yükseklik altta boşluk bırakıyordu)
            var v = card.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset((int)(14 * k), (int)(14 * k), (int)(12 * k), (int)(12 * k)); v.spacing = 8 * k;
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandHeight = false;
            var head = Ui.HStack(card.transform, 8 * k, 0, TextAnchor.MiddleLeft);
            Ui.Icon(head, Art.Icon(p.HasFull ? "check" : "star"), 26 * k);
            var ht = Ui.Label(head, Loc.T(p.HasFull ? "parent.noads_owned" : "parent.noads_title"), (int)(18 * k), Theme.Ink, TextAnchor.MiddleLeft, true); Ui.Size(ht.gameObject, -1, -1, 1);
            if (p.HasFull) return;
            Ui.Label(card.transform, Loc.T("parent.noads_desc"), (int)(14 * k), Theme.InkSoft);
            // çocuk dileğine eklediyse ebeveyn burada da görür (tek kart: ayrı "İncele" satırı kalktı)
            if (p.Wishes.Contains("full")) { var wr = Ui.HStack(card.transform, 6 * k, 0, TextAnchor.MiddleLeft); Ui.Size(wr.gameObject, -1, 22 * k); Ui.Icon(wr, Art.Icon("star"), 18 * k); Ui.Label(wr, Loc.T("wish.parent_title"), (int)(13 * k), Theme.Teal, TextAnchor.MiddleLeft, true); }
            bool ready = Shop.Ready && !string.IsNullOrEmpty(Shop.Price);
            if (!ready) { Ui.Label(card.transform, Loc.T("iap.unavailable"), (int)(13 * k), Theme.InkSoft); return; }
            var buy = Ui.Button(card.transform, Loc.F("parent.full_buy", ("price", Shop.Price)), () =>
            {
                Shop.BuyFull(r =>
                {
                    string key = r == Shop.Result.Ok ? "ok" : r == Shop.Result.Pending ? "pending" : r == Shop.Result.Unavailable ? null : "fail";
                    if (key == null) { App.Nav.Toast(Loc.T("iap.unavailable")); return; }
                    App.Nav.Confirm(Loc.T($"iap.{key}_title"), Loc.T($"iap.{key}_body"), Loc.T("iap.back"), () => App.Nav.Show(new ParentScreen()), null, null);
                    if (r == Shop.Result.Ok) Fx.Confetti(App.Nav.Overlay, new Vector2(0, 300), 30);
                });
            }, ready ? Theme.Teal : Theme.Neutral, ready ? Color.white : Theme.InkSoft, -1, 54 * k, (int)((ready ? 19 : 14) * k));
            if (ready) buy.GetComponentInChildren<Text>().color = Color.white;
            buy.interactable = ready;
        }

        /// <summary>
        /// Gizlilik özeti uygulama içinde (1.6.2): ebeveyn tarayıcıya gitmeden ne toplandığını görür; tam metin düğmeyle açılır.
        /// (Ebeveyn kapısının arkasında: dış bağlantı yalnız burada.)
        /// </summary>
        public static void PrivacyModal(App app)
        {
            var card = app.Nav.Modal(true);
            Ui.Label(card, Loc.T("privacy.title"), 50, Theme.Ink, TextAnchor.MiddleCenter, true);
            for (int i = 1; i <= 5; i++)
            {
                var r = Ui.HStack(card, 14, 0, TextAnchor.UpperLeft);
                Ui.Icon(r, Art.Icon("check"), 44);
                var l = Ui.Label(r, Loc.T("privacy.b" + i), 34, Theme.Ink, TextAnchor.UpperLeft); Ui.Size(l.gameObject, 740, -1);
            }
            Ui.Button(card, Loc.T("privacy.full"), () => { Analytics.Track("privacy_full"); Application.OpenURL(Links.Privacy); }, Theme.Neutral, Theme.Ink, -1, 100, 36, Art.Icon("key"));
            Ui.Button(card, Loc.T("common.ok"), () => app.Nav.Close(card), Theme.Yellow, Theme.Ink, -1, 110, 44);
            Analytics.Track("privacy_view");
        }

        private Action _onShop;
        public override void OnClose() { if (_onShop != null) Shop.Changed -= _onShop; }

        private void Row(Transform parent, string label, string value, Action onClick)
        {
            float k = App.K;
            var row = Ui.Box(parent, label, Theme.Neutral, -1, 50 * k);
            var h = Ui.HStack(row.transform, 10 * k, (int)(14 * k), TextAnchor.MiddleLeft); h.Stretch();
            var l = Ui.Label(h, label, (int)(16 * k), Theme.Ink, TextAnchor.MiddleLeft, true); Ui.Size(l.gameObject, -1, -1, 1);
            Ui.Label(h, value, (int)(15 * k), Theme.Ink, TextAnchor.MiddleRight, true);
            var b = row.gameObject.AddComponent<Button>(); b.targetGraphic = row;
            b.onClick.AddListener(() => { Audio.Click(); onClick(); });
        }
    }

    /// <summary>Gizlilik/koşullar/destek adresleri (Resources/backend.json; yoksa varsayılan).</summary>
    public static class Links
    {
        private static Dictionary<string, object> _d;
        private static string Get(string k, string def)
        {
            if (_d == null) { var ta = Resources.Load<TextAsset>("backend"); _d = ta != null ? (Dictionary<string, object>)MiniJson.Parse(ta.text) : new Dictionary<string, object>(); }
            return _d.TryGetValue(k, out var v) && v is string s && s.Length > 0 ? s : def;
        }
        public static string Base => Get("base", "https://minikfabrika.kilimgame.workers.dev");
        public static string Privacy => Base + (Loc.Lang == "tr" ? "/gizlilik" : "/privacy");
        public static string Terms => Base + (Loc.Lang == "tr" ? "/kosullar" : "/terms");
        public static string SupportMail => Get("support", "minikfabrika.destek@gmail.com");
    }

    /// <summary>Ekran 09: paydos. Vida uyur, geri sayım; bitince fabrikaya döner.</summary>
    public sealed class BreakScreen : UiScreen
    {
        private Text _left;
        private Action<float> _bar;
        public override void Build(RectTransform root)
        {
            float k = App.K;
            Audio.Track("music_paydos", false);
            Ui.Panel(root, "Night", Theme.Hex("1B2440"));
            var col = Ui.VStack(root, 18 * k, (int)(24 * k), TextAnchor.MiddleCenter); col.Stretch(App.PadX, 100 * k, App.PadX, 30 * k);
            Ui.Label(col, Loc.T("break.title"), (int)(52 * k), Color.white, TextAnchor.MiddleCenter, true);
            Ui.Label(col, Loc.F("break.body", ("n", App.Profile.Settings.BreakMinutes)), (int)(18 * k), Theme.Hex("D5DEF0"), TextAnchor.MiddleCenter);
            var v = Ui.Image(col, Art.Vida("uykulu"), 180 * k, 180 * k); Fx.Breathe(v.transform, 0.04f, 3f);
            Audio.Play("vida_yawn");
            Ui.Spacer(col);
            _left = Ui.Label(col, "", (int)(16 * k), Theme.Hex("D5DEF0"), TextAnchor.MiddleCenter, true);
            _bar = Ui.Bar(col, 14 * k, Theme.Yellow, Theme.Hex("2A3352"));
            Speech.Say(Loc.T("break.title") + " " + Loc.F("break.body", ("n", App.Profile.Settings.BreakMinutes)));
            // Ebeveyn paydosu erken bitirebilir (ebeveyn kapısı arkasında)
            var pc = Ui.Button(col, Loc.T("break.parent_continue"), () => ParentGateModal.Open(App, () =>
            {
                App.Profile.RestUntilUnix = 0; App.Profile.PlayedSec = 0; App.Save(); App.GoHome();
            }), Theme.A(Color.white, 0.12f), Theme.Hex("D5DEF0"), -1, 48 * k, (int)(15 * k), Art.Icon("key"));
            pc.GetComponentInChildren<Text>().color = Theme.Hex("D5DEF0");
            Analytics.Track("break_shown", ("minutes", App.Profile.Settings.BreakMinutes));
            Tick();
        }

        public override void Tick()
        {
            int left = BreakRules.RestSecondsLeft(App.Profile, App.Config, App.Now);
            if (left <= 0) { App.Save(); App.GoHome(); return; }
            _left.text = Loc.F("break.reopen", ("n", Mathf.CeilToInt(left / 60f)));
            _bar(1f - left / (App.Config.RestMin * 60f));
        }

        public override bool OnBack() => true;
    }

    /// <summary>Sert güncelleme (sürüm &lt; min_supported_version). Mağaza bağlantısı ebeveyn kapısında.</summary>
    public sealed class UpdateRequiredScreen : UiScreen
    {
        public override void Build(RectTransform root)
        {
            Ui.Panel(root, "Bg", Theme.Sky);
            // Kart kapanmaz: ebeveyn kapısından vazgeçilse de güncelleme ekranı kalır.
            var card = App.Nav.Modal();
            Ui.Icon(card, Art.Vida("mutlu"), 260);
            Ui.Label(card, Loc.T("state.update_required.title"), 62, Theme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Label(card, Loc.T("state.update_required.body"), 44, Theme.InkSoft, TextAnchor.MiddleCenter);
            Ui.Button(card, Loc.T("state.update_required.cta"), () => ParentGateModal.Open(App, OpenStore));
            Analytics.Track("update_hard_shown", ("version", Application.version));
        }
        public override bool OnBack() => true;
        /// <summary>İsteğe bağlı güncelleme: ana menüye dönüşte oturum başına bir kez, kapatılabilir.</summary>
        public static void Soft(App app)
        {
            var card = app.Nav.Modal(dimTapCloses: true);
            Ui.Icon(card, Art.Vida("mutlu"), 220);
            Ui.Label(card, Loc.T("state.update_optional.title"), 58, Theme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Label(card, Loc.T("state.update_optional.body"), 42, Theme.InkSoft, TextAnchor.MiddleCenter);
            Ui.Button(card, Loc.T("state.update_required.cta"), () => { app.Nav.Close(card); ParentGateModal.Open(app, OpenStore); });
            Ui.Button(card, Loc.T("state.update_optional.later"), () => app.Nav.Close(card), Theme.Panel);
            Analytics.Track("update_soft_shown", ("version", Application.version));
        }
        public static void OpenStore()
        {
            Analytics.Track("update_store_open", ("version", Application.version));
            Application.OpenURL(Application.platform == RuntimePlatform.Android ? "market://details?id=" + Application.identifier : "itms-apps://apps.apple.com/app/id6841653879");
        }
    }
}
