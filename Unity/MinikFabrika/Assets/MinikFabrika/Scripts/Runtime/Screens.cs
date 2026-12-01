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

    /// <summary>Ekran 01: menü yok; kapalı fabrika kapısı, Vida, yanlış yöne bakan bant. Bant çevrilince kapı açılır.</summary>
    public sealed class DoorScreen : UiScreen
    {
        public override void Build(RectTransform root)
        {
            float k = App.K;
            Audio.Track("music_fabrika_loop");
            Ui.Panel(root, "Sky", Theme.Sky);
            var title = Ui.Label(root, Loc.T("app.name"), (int)(44 * k), Theme.Ink, TextAnchor.MiddleCenter, true);
            ((RectTransform)title.transform).Place(0, 50 * k, App.Width, 60 * k);
            var door = Ui.Box(root, "Factory", Theme.Yellow);
            ((RectTransform)door.transform).Place(35 * k, 230 * k, 320 * k, 360 * k);
            Ui.InkLine(door, 8);
            var gate = Ui.Box(door.transform, "Door", Theme.Slate);
            ((RectTransform)gate.transform).Place(85 * k, 150 * k, 150 * k, 210 * k);
            var vida = Ui.Image(root, Art.Vida("idle"), 110 * k, 110 * k, "Vida");
            ((RectTransform)vida.transform).Place(16 * k, 600 * k, 110 * k, 110 * k);
            Fx.Breathe(vida.transform);
            var bubble = Ui.Bubble(root, Loc.T("onb.vida_door"), 238 * k);
            bubble.fontSize = (int)(17 * k);
            ((RectTransform)bubble.transform.parent).Place(126 * k, 612 * k, 238 * k, 90 * k);
            Speech.Say(Loc.T("onb.vida_door"));

            var belt = Cell.Belt(0, 0, 'N');
            var holder = Ui.Rect(root, "Belt");
            holder.Place(App.Width / 2 - 70 * k, 730 * k, 140 * k, 110 * k);
            Image tile = null, decal = null;
            void Draw()
            {
                Ui.Clear(holder);
                var (t, d) = BoardView.SpriteFor(belt);
                tile = Ui.Image(holder, Art.Get(t), 140 * k, 175 * k); decal = Ui.Image(holder, Art.Get(d), 140 * k, 175 * k);
            }
            Draw();
            var ring = Ui.Image(holder, Art.Glow, 170 * k, 170 * k, "Glow");
            ring.color = Theme.A(Color.white, 0.7f);
            Fx.Pulse(ring, Theme.A(Color.white, 0.2f), Theme.A(Color.white, 0.8f));
            var btn = holder.gameObject.AddComponent<Button>();
            var catcher = holder.gameObject.AddComponent<Image>(); catcher.color = new Color(0, 0, 0, 0); btn.targetGraphic = catcher;
            btn.onClick.AddListener(() =>
            {
                belt.RotateCw();
                Audio.Play("piece_rotate"); Haptic.Tick();
                Draw();
                if (belt.Dir == 'E')
                {
                    btn.interactable = false;
                    Audio.Play("success");
                    Fx.Scale(gate.transform, 1, 0, 0.5f, Ease.InBack);
                    Analytics.Track("onboarding_step", ("step", "door"));
                    Fx.To(root, 0.8f, Ease.Linear, _ => { }, () => { if (!Closed) App.Nav.Show(new AgeScreen(false)); });
                }
            });
        }
    }

    /// <summary>Ekran 02: yaş seçimi. Yaş cihazda kalır (ageBand); ebeveyn köşesinden de açılır.</summary>
    public sealed class AgeScreen : UiScreen
    {
        private readonly bool _fromParent;
        public AgeScreen(bool fromParent) { _fromParent = fromParent; }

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
            var grid = Ui.Rect(col, "Grid");
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            float cw = (App.Width - 48 * k - 20 * k) / 3f;
            gl.cellSize = new Vector2(cw, 72 * k); gl.spacing = new Vector2(10 * k, 10 * k); gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 3;
            Ui.Size(grid.gameObject, -1, 3 * 72 * k + 20 * k);
            for (int age = 5; age <= 13; age++)
            {
                int a = age;
                var b = Ui.Button(grid, a == 13 ? Loc.T("age.13plus") : a.ToString(), () => Pick(a), Theme.Panel, Theme.Ink, -1, 72 * k, (int)(30 * k));
            }
            Ui.Label(col, Loc.T("age.mode_title"), (int)(13 * k), Theme.InkSoft, TextAnchor.MiddleLeft, true);
            var modes = Ui.HStack(col, 8 * k, 0);
            foreach (var (m, d) in new[] { ("mode.apprentice", "mode.apprentice_desc"), ("mode.engineer", "mode.engineer_desc"), ("mode.master", "mode.master_desc") })
            {
                var card = Ui.Box(modes, m, Theme.Panel, -1, 90 * k); Ui.Size(card.gameObject, -1, -1, 1);
                var v = Ui.VStack(card.transform, 4, (int)(10 * k), TextAnchor.UpperLeft); v.Stretch();
                Ui.Label(v, Loc.T(m), (int)(15 * k), Theme.Ink, TextAnchor.UpperLeft, true);
                Ui.Label(v, Loc.T(d), (int)(13 * k), Theme.InkSoft, TextAnchor.UpperLeft);
            }
            Ui.Spacer(col);
            Ui.Label(col, Loc.T("age.privacy_note"), (int)(13 * k), Theme.InkSoft);
        }

        private void Pick(int age)
        {
            App.Profile.Age = Ages.FromAge(age);
            App.Profile.IntroSeen = true;
            App.Save();
            Analytics.Track("onboarding_step", ("step", "age"));
            if (_fromParent) App.Nav.Show(new ParentScreen()); else App.Nav.Show(new FactoryScreen());
        }
    }

    /// <summary>Ekran 03: fabrika katı. Sahne + dekor yuvaları + HUD + sipariş panosu.</summary>
    public sealed class FactoryScreen : UiScreen
    {
        private struct Slot { public int N; public string Type; public float X, Y; }

        public override void Build(RectTransform root)
        {
            float k = App.K;
            var p = App.Profile;
            Audio.Track("music_fabrika_loop");
            // Sahne (390×844 tasarımı, genişliğe sığar; alt boşluk zemin rengi)
            Ui.Panel(root, "Floor", Theme.Hex("E9C99A"));
            var bg = Ui.Image(root, Art.Get("scenes/kat1_bg"), App.Width, 844 * k, "Scene"); ((RectTransform)bg.transform).Place(0, 0, App.Width, 844 * k);
            var line = Ui.Image(root, Art.Get("scenes/kat1_line"), App.Width, 844 * k, "Line"); ((RectTransform)line.transform).Place(0, 0, App.Width, 844 * k);
            var slots = LoadSlots();
            foreach (var s in slots)
            {
                if (p.Decor.TryGetValue(s.N, out var key)) DecorAt(root, s, key, k);
            }
            var vida = Ui.Image(root, Art.Vida(string.IsNullOrEmpty(p.Costume) ? "idle" : p.Costume == "tulum" ? "tulum" : "kask"), 112 * k, 112 * k, "Vida");
            ((RectTransform)vida.transform).Place(70 * k - 56 * k, 745 * k - 105 * k, 112 * k, 112 * k);
            Fx.Breathe(vida.transform);

            // Boş yuvalar: "+" (dokununca dekor seç)
            foreach (var s in slots.Where(s => !p.Decor.ContainsKey(s.N)))
            {
                var plus = Ui.IconButton(root, Art.Icon("check"), Loc.T("factory.decor_slot_empty"), () => DecorSheet.Open(App, s.N, s.Type, () => App.Nav.Show(new FactoryScreen())), 40 * k, Theme.A(Color.white, 0.85f));
                plus.transform.Find("Icon").GetComponent<Image>().sprite = Art.Icon("hint");
                ((RectTransform)plus.transform).Place(s.X * k - 20 * k, s.Y * k - 20 * k, 40 * k, 40 * k);
            }
            // Dolu yuvaya dokununca değiştirme
            foreach (var s in slots.Where(s => p.Decor.ContainsKey(s.N)))
            {
                var hit = Ui.Rect(root, "Slot " + s.N); hit.Place(s.X * k - 30 * k, s.Y * k - 40 * k, 60 * k, 60 * k);
                var img = hit.gameObject.AddComponent<Image>(); img.color = new Color(0, 0, 0, 0);
                var b = hit.gameObject.AddComponent<Button>(); b.targetGraphic = img;
                var ss = s; b.onClick.AddListener(() => DecorSheet.Open(App, ss.N, ss.Type, () => App.Nav.Show(new FactoryScreen())));
            }

            // HUD
            var hud = Ui.HStack(root, 8 * k, 0, TextAnchor.MiddleLeft);
            hud.Place(16 * k, 16 * k, App.Width - 32 * k, 48 * k);
            Ui.Pill(hud, Art.Icon("coin"), Fmt.N(p.Coins), 110 * k, 40 * k);
            Ui.Pill(hud, Art.Icon("star"), p.StarsTotal.ToString(), 90 * k, 40 * k);
            Ui.Spacer(hud);
            Ui.IconButton(hud, Art.Icon("gear"), Loc.T("factory.settings"), () => App.Nav.Show(new SettingsScreen()), 48 * k);
            Ui.IconButton(hud, Art.Icon("key"), Loc.T("factory.parent"), () => ParentGateModal.Open(App, () => App.Nav.Show(new ParentScreen())), 48 * k);

            var titleBox = Ui.Box(root, "Floor", Theme.Panel);
            ((RectTransform)titleBox.transform).Place(16 * k, 76 * k, 150 * k, 58 * k);
            var tv = Ui.VStack(titleBox.transform, 0, (int)(8 * k), TextAnchor.MiddleLeft); tv.Stretch();
            Ui.Label(tv, Loc.F("factory.floor_n", ("n", 1)), (int)(13 * k), Theme.InkSoft, TextAnchor.MiddleLeft, true);
            Ui.Label(tv, Loc.T("factory.floor1_name"), (int)(24 * k), Theme.Ink, TextAnchor.MiddleLeft, true);

            // Sipariş panosu
            int next = p.HighestUnlocked(Catalog.Floor1Levels);
            bool allDone = p.P(Profile.LevelId(Catalog.Floor1Levels)).Stars > 0;
            var board = Ui.Box(root, "OrderBoard", Theme.Yellow);
            Ui.InkLine(board, 6);
            ((RectTransform)board.transform).Place(App.Width - 186 * k, 80 * k, 170 * k, 150 * k);
            board.transform.localRotation = Quaternion.Euler(0, 0, -2);
            var bv = Ui.VStack(board.transform, 4 * k, (int)(12 * k), TextAnchor.UpperLeft); bv.Stretch();
            Ui.Label(bv, Loc.T("factory.order_board"), (int)(12 * k), Theme.Ink, TextAnchor.UpperLeft, true);
            var lv = App.Level(next);
            Ui.Label(bv, Loc.F("factory.level_n", ("n", next)), (int)(24 * k), Theme.Ink, TextAnchor.UpperLeft, true);
            if (lv != null) Ui.Label(bv, Loc.S.OrderItem(lv.Order[0].Shape, lv.Order[0].Color, lv.Order[0].Count), (int)(14 * k), Theme.Ink, TextAnchor.UpperLeft, true);
            var play = Ui.Button(bv, Loc.T("common.play"), () => StartLevel(App, next), Theme.Ink, Color.white, -1, 38 * k, (int)(16 * k));
            play.GetComponentInChildren<Text>().color = Color.white;
            Fx.Breathe(board.transform, 0.03f, 1.4f);

            // Raf ve Atölye
            var shelf = Ui.Button(root, Loc.F("factory.shelf", ("a", Catalog.ToyShop.Items.Count(i => p.Toys.Contains(i.toy))), ("b", Catalog.ToyShop.Items.Count)),
                () => App.Nav.Show(new ShelfScreen()), Theme.Wood, Color.white, -1, 48 * k, (int)(16 * k), Art.Icon("trophy"));
            ((RectTransform)shelf.transform).Place(16 * k, 372 * k, 150 * k, 48 * k);
            bool wsOpen = p.P(Profile.LevelId(Catalog.WorkshopUnlockLevel)).Stars > 0;
            var ws = Ui.Button(root, wsOpen ? Loc.T("factory.workshop") : Loc.F("factory.workshop_locked", ("n", Catalog.WorkshopUnlockLevel)),
                () => { if (!wsOpen) { Audio.Play("ui_locked"); App.Nav.Toast(Loc.F("factory.workshop_locked", ("n", Catalog.WorkshopUnlockLevel))); } else App.Nav.Toast(Loc.T("factory.vida_all_done")); },
                Theme.Slate, Color.white, -1, 48 * k, (int)(15 * k), Art.Icon("lock"));
            ((RectTransform)ws.transform).Place(App.Width - 196 * k, 430 * k, 180 * k, 48 * k);

            // Vida balonu
            var bubbleText = allDone ? Loc.T("factory.vida_all_done") : Loc.T("factory.vida_new_order");
            var bub = Ui.Bubble(root, bubbleText, 220 * k);
            bub.fontSize = (int)(15 * k);
            ((RectTransform)bub.transform.parent).Place(128 * k, 680 * k, 220 * k, 60 * k);

            // Kat dekoru
            var deco = Ui.Box(root, "Decor", Theme.Panel);
            ((RectTransform)deco.transform).Place(16 * k, 760 * k, App.Width - 32 * k, 64 * k);
            var dv = Ui.VStack(deco.transform, 6 * k, (int)(12 * k)); dv.Stretch();
            var dr = Ui.HStack(dv, 0, 0);
            var l1 = Ui.Label(dr, Loc.T("factory.decor_progress"), (int)(15 * k), Theme.Ink, TextAnchor.MiddleLeft, true); Ui.Size(l1.gameObject, -1, -1, 1);
            Ui.Label(dr, $"{p.DecorFilled} / {Catalog.Slots.Length}", (int)(15 * k), Theme.Ink, TextAnchor.MiddleRight, true);
            Ui.Bar(dv, 14 * k, Theme.Teal, Theme.Neutral)((float)p.DecorFilled / Catalog.Slots.Length);
        }

        public static void StartLevel(App app, int n)
        {
            var p = app.Profile;
            if (BreakRules.Due(p)) { BreakRules.StartRest(p, app.Config, App.Now); app.Save(); app.Nav.Show(new BreakScreen()); return; }
            if (Catalog.NewElementIntro.TryGetValue(n, out var el) && !p.SeenIntros.Contains(el)) { app.Nav.Show(new NewElementScreen(n, el)); return; }
            app.Nav.Show(new PlanScreen(n));
        }

        private List<Slot> LoadSlots()
        {
            var list = new List<Slot>();
            var ta = Resources.Load<TextAsset>("kat1_slots");
            if (ta == null) return list;
            foreach (Dictionary<string, object> d in (List<object>)MiniJson.Parse(ta.text))
                list.Add(new Slot { N = Convert.ToInt32(d["slot"]), Type = (string)d["type"], X = Convert.ToSingle(d["x"]), Y = Convert.ToSingle(d["y"]) });
            return list;
        }

        private static readonly Dictionary<string, float> PivotY = new Dictionary<string, float> { ["zemin"] = .92f, ["oyuncak"] = .92f, ["duvar"] = .5f, ["pencere"] = .5f, ["tavan"] = 0f };

        private void DecorAt(RectTransform root, Slot s, string key, float k)
        {
            float w = 192 * 0.4f;
            var img = Ui.Image(root, Art.Decor(key), w * k, w * k, "Decor " + s.N);
            ((RectTransform)img.transform).Place((s.X - w / 2) * k, (s.Y - w * PivotY[s.Type]) * k, w * k, w * k);
        }
    }

    /// <summary>Dekor seçimi (Ekran 15): yuva tipinin 3 seçeneği, jetonla; değişimde iade.</summary>
    public static class DecorSheet
    {
        public static void Open(App app, int slot, string type, Action done)
        {
            var p = app.Profile;
            var card = app.Nav.Modal(true);
            Ui.Label(card, Loc.F("decor.slot_options", ("slot", Loc.T("decor.slot." + type))), 52, Theme.Ink, TextAnchor.MiddleCenter, true);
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
                action.interactable = !same && need <= 0;
                action.GetComponentInChildren<Text>().text = same ? Loc.T("common.done") : need > 0 ? Loc.F("decor.need", ("n", need), ("m", Profile.LevelsForCoins(need, app.Config))) : Loc.T("decor.place");
            }
            foreach (var it in Catalog.ItemsFor(type))
            {
                var box = Ui.Box(row, it.Key, Theme.Neutral, -1, 330); Ui.Size(box.gameObject, -1, -1, 1);
                var v = Ui.VStack(box.transform, 8, 16, TextAnchor.MiddleCenter); v.Stretch();
                Ui.Icon(v, Art.Decor(it.Key), 170);
                Ui.Label(v, Loc.T("decor.item." + it.Key), 34, Theme.Ink, TextAnchor.MiddleCenter, true);
                Ui.Label(v, Loc.F("decor.cost", ("n", it.Cost)), 32, Theme.Ink, TextAnchor.MiddleCenter, true);
                var b = box.gameObject.AddComponent<Button>(); b.targetGraphic = box;
                var key = it.Key; b.onClick.AddListener(() => { Audio.Click(); sel = key; Refresh(); });
                tiles.Add((it.Key, box));
            }
            action = Ui.Button(card, Loc.T("decor.place"), () =>
            {
                if (p.PlaceDecor(slot, sel, out _) == Profile.DecorBuy.Ok)
                {
                    app.Save(); Audio.Play("decor_place"); Haptic.Medium();
                    Analytics.Track("decor_place", ("slot", slot), ("item", sel));
                    app.Nav.Close(card); done?.Invoke();
                }
            });
            Ui.Label(card, Loc.T("decor.note"), 32, Theme.InkSoft, TextAnchor.MiddleCenter);
            Refresh();
        }
    }

    /// <summary>Ekran 16: yeni makine tanıtımı (bir kez).</summary>
    public sealed class NewElementScreen : UiScreen
    {
        private readonly int _n; private readonly string _el;
        public NewElementScreen(int n, string el) { _n = n; _el = el; }
        public override void Build(RectTransform root)
        {
            float k = App.K;
            Audio.Play("new_item");
            Ui.Panel(root, "Bg", Theme.Sky);
            var col = Ui.VStack(root, 18 * k, (int)(28 * k), TextAnchor.MiddleCenter); col.Stretch(0, 60 * k, 0, 40 * k);
            Ui.Label(col, Loc.T("newel.badge"), (int)(16 * k), Theme.Red, TextAnchor.MiddleCenter, true);
            Ui.Label(col, Loc.T("machine." + _el), (int)(40 * k), Theme.Ink, TextAnchor.MiddleCenter, true);
            var spr = _el == "corner" ? Art.Get("tiles/corner_SW") : _el == "wall" ? Art.Get("tiles/wall") : _el == "painter" ? Art.Get("machines/painter_red") : Art.Get("machines/" + _el);
            var img = Ui.Image(col, spr, 220 * k, 275 * k); Fx.PopIn(img.transform);
            for (int i = 1; i <= 4; i++)
            {
                var key = $"newel.{_el}.{i}";
                if (!Loc.S.Has(key)) continue;
                Ui.Label(col, Loc.T(key), (int)(18 * k), Theme.Ink, TextAnchor.MiddleCenter);
                if (i == 1) Speech.Say(Loc.T(key));
            }
            Ui.Spacer(col);
            Ui.Button(col, Loc.T("newel.cta"), () =>
            {
                App.Profile.SeenIntros.Add(_el); App.Save();
                App.Nav.Show(new PlanScreen(_n));
            }, Theme.Yellow, Theme.Ink, -1, 70 * k, (int)(26 * k));
        }
    }

    /// <summary>Ekran 06: sonuç. Yıldız damgaları, jeton, raf, set, nadir, kostüm.</summary>
    public sealed class ResultScreen : UiScreen
    {
        private readonly int _n; private readonly LevelResult _r;
        public ResultScreen(int n, LevelResult r) { _n = n; _r = r; }

        public override void Build(RectTransform root)
        {
            float k = App.K;
            Audio.Duck(true);
            Ui.Panel(root, "Bg", Theme.Yellow);
            var col = Ui.VStack(root, 16 * k, (int)(20 * k), TextAnchor.UpperCenter); col.Stretch(0, 50 * k, 0, 28 * k);
            Ui.Label(col, Loc.T("result.title"), (int)(40 * k), Theme.Ink, TextAnchor.MiddleCenter, true);
            var o = App.Level(_n).Order[0];
            var toy = Ui.Image(col, Art.Part(o.Shape, o.Color), 150 * k, 150 * k);
            Fx.PopIn(toy.transform, 0.4f);
            var stars = Ui.HStack(col, 12 * k, 0);
            string[] labels = { "result.star1", "result.star2", "result.star3" };
            for (int i = 0; i < 3; i++)
            {
                var v = Ui.VStack(stars, 6, 0, TextAnchor.MiddleCenter);
                bool got = i < _r.Stars;
                var s = Ui.Icon(v, Art.Icon(got ? "star" : "star_empty"), (i == 1 ? 84 : 72) * k);
                Ui.Label(v, Loc.T(labels[i]), (int)(13 * k), Theme.Ink, TextAnchor.MiddleCenter, true);
                if (got)
                {
                    int idx = i;
                    s.transform.localScale = Vector3.zero;
                    Fx.Scale(s.transform, 2.2f, 1f, 0.4f, Ease.OutBack, 0.35f * i + 0.3f, () => { Audio.Play("star_" + (idx + 1)); Haptic.Light(); });
                }
            }
            var card = Ui.Card(col, 10 * k, (int)(16 * k));
            var cr = Ui.HStack(card, 10, 0, TextAnchor.MiddleLeft);
            Ui.Icon(cr, Art.Icon("coin"), 30 * k);
            var cl = Ui.Label(cr, Loc.T("result.coins"), (int)(17 * k), Theme.Ink, TextAnchor.MiddleLeft, true); Ui.Size(cl.gameObject, -1, -1, 1);
            var coinTxt = Ui.Label(cr, "+0", (int)(17 * k), Theme.Ink, TextAnchor.MiddleRight, true);
            Fx.Count(coinTxt, 0, _r.Coins, 0.8f, n => "+" + n, 1.2f, _ => Audio.Play("coins", 0.5f));
            if (_r.SetTotal > 0) Ui.Label(card, Loc.F("result.shelf", ("toy", Loc.S.OrderItem(o.Shape, o.Color, 1).Replace(" ×1", "")), ("a", _r.SetHave), ("b", _r.SetTotal)), (int)(14 * k), Theme.InkSoft);
            if (_r.Shiny != null) Badge(card, Loc.T("result.rare"), "rare", k);
            if (_r.Costume != null) Badge(card, Loc.T("result.costume"), "set_complete", k);
            Ui.Spacer(col);
            bool last = _n >= Catalog.Floor1Levels;
            Ui.Button(col, Loc.T("result.next"), () =>
            {
                Audio.Duck(false);
                if (last) App.GoHome(); else FactoryScreen.StartLevel(App, _n + 1);
            }, Theme.Ink, Color.white, -1, 66 * k, (int)(26 * k)).GetComponentInChildren<Text>().color = Color.white;
            if (_r.Stars < 3) Ui.Button(col, Loc.T("result.retry_star"), () => { Audio.Duck(false); App.Nav.Show(new PlanScreen(_n)); }, Theme.Panel, Theme.Ink, -1, 52 * k, (int)(16 * k));
            Ui.Button(col, Loc.T("common.back_factory"), () => { Audio.Duck(false); App.GoHome(); }, Theme.A(Color.white, 0.6f), Theme.Ink, -1, 52 * k, (int)(16 * k));
            if (_r.Stars == 3 || _r.Costume != null) Fx.Confetti(App.Nav.Overlay, new Vector2(0, 200), 40);
        }

        private void Badge(RectTransform parent, string text, string sfx, float k)
        {
            var b = Ui.Box(parent, "Badge", Theme.Red, -1, 44 * k);
            var t = Ui.Label(b.transform, text, (int)(16 * k), Theme.Ink, TextAnchor.MiddleCenter, true); ((RectTransform)t.transform).Stretch();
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
            var col = Ui.VStack(root, 16 * k, (int)(16 * k), TextAnchor.UpperCenter); col.Stretch(0, 16 * k, 0, 0);
            var head = Ui.HStack(col, 10 * k, 0, TextAnchor.MiddleLeft);
            Ui.IconButton(head, Art.Icon("back"), Loc.T("common.back_factory"), () => App.GoHome(), 48 * k);
            Ui.Label(head, Loc.T("shelf.title"), (int)(28 * k), Theme.Ink, TextAnchor.MiddleLeft, true);
            var tabs = Ui.HStack(col, 8 * k, 0, TextAnchor.MiddleLeft);
            for (int i = 0; i < Catalog.Sets.Length; i++)
            {
                var set = Catalog.Sets[i]; int ii = i;
                string label = i == 0 ? Loc.F("shelf.set_toyshop", ("a", set.Items.Count(x => p.Toys.Contains(x.toy))), ("b", set.Items.Count)) : Loc.T("shelf.set_cars");
                var b = Ui.Button(tabs, label, () => { _tab = ii; Draw(Root); }, _tab == i ? Theme.Ink : Theme.Panel, _tab == i ? Color.white : Theme.InkSoft, -1, 44 * k, (int)(15 * k));
                if (_tab == i) b.GetComponentInChildren<Text>().color = Color.white;
            }
            var shelf = Ui.Box(col, "Shelf", Theme.Wood);
            var grid = Ui.Rect(shelf.transform, "Grid"); grid.Stretch(12 * k, 12 * k, 12 * k, 12 * k);
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            float cw = (App.Width - 32 * k - 24 * k - 20 * k) / 3f;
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
            var col = Ui.VStack(root, 14 * k, (int)(20 * k), TextAnchor.UpperCenter); col.Stretch(0, 16 * k, 0, 0);
            var head = Ui.HStack(col, 10 * k, 0, TextAnchor.MiddleLeft);
            Ui.IconButton(head, Art.Icon("back"), Loc.T("common.back_factory"), () => App.GoHome(), 48 * k);
            Ui.Label(head, Loc.T("settings.title"), (int)(28 * k), Theme.Ink, TextAnchor.MiddleLeft, true);
            Toggle(col, "settings.music", "music", s.Music, v => { s.Music = v; Audio.SetMusic(v); });
            Toggle(col, "settings.sfx", "sound_on", s.Sfx, v => { s.Sfx = v; Audio.Sfx = v; });
            if (Speech.Available) Toggle(col, "settings.voice", "voice", s.Voice, v => s.Voice = v);
            Toggle(col, "settings.patterns", "palette", s.Patterns, v => s.Patterns = v);
            Toggle(col, "settings.speed", "speed2x", s.Speed2x, v => s.Speed2x = v);
            Ui.Button(col, Loc.T("settings.book"), MachineBook, Theme.Panel, Theme.Ink, -1, 60 * k, (int)(18 * k), Art.Icon("book"));
            Ui.Spacer(col);
            Ui.Label(col, Loc.T("settings.note"), (int)(14 * k), Theme.InkSoft, TextAnchor.MiddleCenter);
            Ui.Label(col, Loc.F("settings.version", ("v", Application.version)), (int)(13 * k), Theme.InkSoft, TextAnchor.MiddleCenter);
        }

        private void Toggle(Transform parent, string key, string icon, bool on, Action<bool> set)
        {
            float k = App.K;
            var row = Ui.Box(parent, key, Theme.Panel, -1, 60 * k);
            var h = Ui.HStack(row.transform, 12 * k, (int)(12 * k), TextAnchor.MiddleLeft); h.Stretch();
            Ui.Icon(h, Art.Icon(icon), 36 * k);
            var l = Ui.Label(h, Loc.T(key), (int)(18 * k), Theme.Ink, TextAnchor.MiddleLeft, true); Ui.Size(l.gameObject, -1, -1, 1);
            var state = Ui.Label(h, Loc.T(on ? "parent.on" : "parent.off"), (int)(16 * k), on ? Theme.Teal : Theme.InkSoft, TextAnchor.MiddleRight, true);
            var b = row.gameObject.AddComponent<Button>(); b.targetGraphic = row;
            b.onClick.AddListener(() =>
            {
                on = !on; set(on); App.Save(); Audio.Click();
                state.text = Loc.T(on ? "parent.on" : "parent.off"); state.color = on ? Theme.Teal : Theme.InkSoft;
            });
        }

        private void MachineBook()
        {
            var card = App.Nav.Modal(true);
            Ui.Label(card, Loc.T("settings.book"), 56, Theme.Ink, TextAnchor.MiddleCenter, true);
            int reached = App.Profile.HighestUnlocked(Catalog.Floor1Levels);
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
            var col = Ui.VStack(root, 12 * k, (int)(20 * k), TextAnchor.UpperCenter); col.Stretch(0, 16 * k, 0, 0);
            var head = Ui.HStack(col, 10 * k, 0, TextAnchor.MiddleLeft);
            Ui.IconButton(head, Art.Icon("back"), Loc.T("common.back_factory"), () => App.GoHome(), 48 * k, Theme.Neutral);
            Ui.Label(head, Loc.T("parent.title"), (int)(26 * k), Theme.Ink, TextAnchor.MiddleLeft, true);

            var club = Ui.Card(col, 10 * k, (int)(16 * k), Theme.Ink);
            Ui.Label(club, Loc.T("parent.club"), (int)(24 * k), Color.white, TextAnchor.MiddleLeft, true);
            Ui.Label(club, Loc.T(p.Age == AgeBand.Age13Plus ? "parent.club_desc_13" : "parent.club_desc"), (int)(14 * k), Theme.Hex("D5DEF0"));
            Ui.Label(club, Loc.T("iap.auto_renew"), (int)(12 * k), Theme.Hex("D5DEF0"));
            var prices = Ui.HStack(club, 8 * k, 0);
            foreach (var pr in new[] { Loc.F("parent.per_month", ("price", "—")), Loc.F("parent.per_year", ("price", "—")) })
            {
                var b = Ui.Button(prices, pr, () => App.Nav.Toast(Loc.T("common.internet_needed")), Theme.Yellow, Theme.Ink, -1, 52 * k, (int)(15 * k));
                Ui.Size(b.gameObject, -1, -1, 1);
            }
            Row(col, Loc.T("parent.mode"), Loc.T(p.Mode == PlayMode.Apprentice ? "mode.apprentice" : p.Mode == PlayMode.Engineer ? "mode.engineer" : "mode.master"), () => App.Nav.Show(new AgeScreen(true)));
            Row(col, Loc.T("parent.language"), Loc.Lang == "tr" ? "Türkçe" : "English", () =>
            {
                p.Settings.Lang = Loc.Lang == "tr" ? "en" : "tr"; App.Save(); Loc.Load(p.Settings.Lang); App.Nav.Show(new ParentScreen());
            });
            Row(col, Loc.T("parent.break"), p.Settings.BreakEnabled ? Loc.F("parent.break_val", ("n", p.Settings.BreakMinutes)) : Loc.T("parent.off"), () =>
            {
                int[] opts = { 10, 20, 30, 45 };
                if (!p.Settings.BreakEnabled) { p.Settings.BreakEnabled = true; p.Settings.BreakMinutes = 10; }
                else if (p.Settings.BreakMinutes >= 45) p.Settings.BreakEnabled = false;
                else p.Settings.BreakMinutes = opts.First(o => o > p.Settings.BreakMinutes);
                App.Save(); App.Nav.Show(new ParentScreen());
            });
            Row(col, Loc.T("parent.ws_sharing"), Loc.T(p.ShareAllowed ? "parent.on" : "parent.off"), () => { p.Settings.ShareEnabled = !p.ShareAllowed; App.Save(); App.Nav.Show(new ParentScreen()); });
            Row(col, Loc.T("parent.restore"), "", () => App.Nav.Toast(Loc.T("iap.nothing_to_restore")));
            Row(col, Loc.T("parent.privacy"), "", () => Application.OpenURL(Links.Privacy));
            Row(col, Loc.T("parent.terms"), "", () => Application.OpenURL(Links.Terms));
            Row(col, Loc.T("parent.support"), Loc.F("parent.support_id", ("id", p.InstallId.Substring(0, 8))), () =>
            {
                GUIUtility.systemCopyBuffer = p.InstallId;
                Application.OpenURL($"mailto:{Links.SupportMail}?subject=Minik%20Fabrika%20{p.InstallId.Substring(0, 8)}");
            });
            var reset = Ui.Button(col, Loc.T("parent.reset"), () => App.Nav.Toast(Loc.T("ws.delete_confirm")), Theme.Neutral, Theme.Red, -1, 52 * k, (int)(15 * k));
            var hold = reset.gameObject.AddComponent<HoldButton>(); hold.Seconds = 1.5f;
            hold.OnHold = () => App.Nav.Confirm(Loc.T("parent.reset"), Loc.T("parent.reset_confirm"), Loc.T("common.delete"), () =>
            {
                App.Store.DeleteAll();
                Application.Quit();
            }, Loc.T("common.back"), null);
            Ui.Spacer(col);
            Ui.Label(col, Loc.T("parent.note"), (int)(12 * k), Theme.InkSoft, TextAnchor.MiddleCenter);
        }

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
        public static string Base => Get("base", "https://minikfabrika.workers.dev");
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
            var col = Ui.VStack(root, 18 * k, (int)(24 * k), TextAnchor.MiddleCenter); col.Stretch(0, 120 * k, 0, 40 * k);
            Ui.Label(col, Loc.T("break.title"), (int)(52 * k), Color.white, TextAnchor.MiddleCenter, true);
            Ui.Label(col, Loc.F("break.body", ("n", App.Profile.Settings.BreakMinutes)), (int)(18 * k), Theme.Hex("D5DEF0"), TextAnchor.MiddleCenter);
            var v = Ui.Image(col, Art.Vida("uykulu"), 180 * k, 180 * k); Fx.Breathe(v.transform, 0.04f, 3f);
            Audio.Play("vida_yawn");
            Ui.Spacer(col);
            _left = Ui.Label(col, "", (int)(16 * k), Theme.Hex("D5DEF0"), TextAnchor.MiddleCenter, true);
            _bar = Ui.Bar(col, 14 * k, Theme.Yellow, Theme.Hex("2A3352"));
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
            States.Show(App, "update_required", () => ParentGateModal.Open(App, () => Application.OpenURL(
                Application.platform == RuntimePlatform.Android ? "market://details?id=" + Application.identifier : "itms-apps://apps.apple.com/app/id0")));
        }
        public override bool OnBack() => true;
    }
}
