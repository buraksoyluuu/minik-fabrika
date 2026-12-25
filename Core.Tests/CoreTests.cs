using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MinikFabrika.Core.Tests
{
    internal static class D
    {
        public static string Path(string rel) => System.IO.Path.Combine(AppContext.BaseDirectory, "data", rel);
        private static Dictionary<string, Recipe> _r;
        public static Dictionary<string, Recipe> Recipes => _r ??= MinikFabrika.Core.Recipes.Parse(File.ReadAllText(Path("recipes.json")));
        public static Level L(int n) => Level.Parse(File.ReadAllText(Path($"levels/k1_{n:000}.json")));
        public static Level L(string id) => Level.Parse(File.ReadAllText(Path($"levels/{id}.json")));
    }

    public static class SimTests
    {
        [Test("SIM-09")]
        public static void Vektorler_PythonReferansiylaBirebir()
        {
            var vecs = (List<object>)MiniJson.Parse(File.ReadAllText(D.Path("vectors.json")));
            Assert.Equal(88, vecs.Count, "vektör sayısı (kat 1: 40, kat 2: 24, kat 3: 24)");
            foreach (Dictionary<string, object> v in vecs)
            {
                var lv = D.L((string)v["level"]);
                var pl = ((List<object>)v["placements"]).Cast<Dictionary<string, object>>().Select(Cell.FromJson).ToList();
                var sim = new Simulation(lv, pl, D.Recipes);
                sim.Run();
                var e = (Dictionary<string, object>)v["expect"];
                Assert.Equal((string)e["result"], sim.Result, lv.Id);
                Assert.Equal(Convert.ToInt32(e["tick"]), sim.ResultTick, lv.Id + " tik");
                if (e.TryGetValue("cell", out var c) && c is List<object> cl)
                {
                    Assert.True(sim.ResultCell.HasValue, lv.Id + " hücre");
                    Assert.Equal(new Pos(Convert.ToInt32(cl[0]), Convert.ToInt32(cl[1])), sim.ResultCell.Value, lv.Id + " hücre");
                }
            }
        }

        [Test("LVL-01…20, LVL-21")]
        public static void TumBolumler_CozumleBasariVeParEslesir()
        {
            for (int n = 1; n <= 20; n++)
            {
                var lv = D.L(n);
                var sim = new Simulation(lv, lv.StartSolution.Concat(lv.Solution), D.Recipes);
                Assert.Equal(Fail.Success, sim.Run(), lv.Id);
                Assert.Equal(lv.TicksToSolve, sim.ResultTick, lv.Id + " tik");
                Assert.Equal(lv.Par, lv.Solution.Count, lv.Id + " par");
                Assert.Equal(3, Rules.Stars(lv.Solution.Count, lv.Par, 1), lv.Id + " 3★ mümkün");
            }
        }

        [Test("SIM-02")]
        public static void Determinizm_AyniYerlesimAyniSonuc()
        {
            var lv = D.L(19);
            var pl = lv.Solution;
            int tick = -1;
            for (int i = 0; i < 1000; i++)
            {
                var s = new Simulation(lv, pl.Select(c => c.Clone()), D.Recipes);
                s.Run();
                if (tick < 0) tick = s.ResultTick;
                Assert.Equal(tick, s.ResultTick);
            }
        }

        [Test("SIM-01")]
        public static void HataTipleri_Uretilir()
        {
            var lv = D.L(7);
            string R(params Cell[] pl) { var s = new Simulation(lv, pl, D.Recipes); return s.Run(); }
            Assert.Equal(Fail.Dustu, R());
            Assert.Equal(Fail.TersGirdi, R(Cell.Belt(1, 1, 'W')));
            // kesmeden boyacıya: (1,1)→kesici atlanamaz; kesici sonrası yanlış yol düştü
            Assert.Equal(Fail.Dustu, R(Cell.Belt(1, 1, 'E'), Cell.Belt(3, 1, 'E')));
            var lv6 = D.L(6);
            var s6 = new Simulation(lv6, new[] { Cell.Belt(1, 0, 'E'), Cell.Belt(2, 1, 'S'), Cell.Belt(3, 2, 'E') }, D.Recipes);
            Assert.Equal(Fail.Dustu, s6.Run());
            var lv15 = D.L(15);
            var s15 = new Simulation(lv15, new[] { Cell.Belt(2, 2, 'E'), Cell.Belt(4, 2, 'E') }, D.Recipes);
            Assert.Equal(Fail.YanlisSiparis, s15.Run(), "kısa yol kırmızı boyar");
        }

        [Test("SIM-04")]
        public static void Dongu_VeCarpisma()
        {
            var lv = D.L(2);   // kaynak (0,2) E, paket (3,2)
            var loop = new Simulation(lv, new[] { Cell.Belt(1, 2, 'N'), Cell.Belt(1, 1, 'E'), Cell.Belt(2, 1, 'S'), Cell.Belt(2, 2, 'W') }, D.Recipes);
            Assert.Equal(Fail.Dongu, loop.Run(), "kapalı bant döngüsü");
            var lv5 = D.L(5);  // iki kaynak tek kesici
            var col = new Simulation(lv5, new[] { Cell.Belt(1, 1, 'E'), Cell.Belt(2, 3, 'N'), Cell.Belt(2, 2, 'N'), Cell.Belt(3, 1, 'E') }, D.Recipes);
            Assert.Equal(Fail.Success, col.Run());
        }

        [Test("PLN-03, PLN-04")]
        public static void Dondurme_BantVeKose()
        {
            var b = Cell.Belt(0, 0, 'N');
            b.RotateCw(); Assert.Equal('E', b.Dir); b.RotateCw(); b.RotateCw(); b.RotateCw(); Assert.Equal('N', b.Dir);
            var k = Cell.Corner(0, 0, 'N', 'E');
            var seen = new HashSet<(char, char)>();
            for (int i = 0; i < 8; i++) { seen.Add((k.In, k.Out)); Assert.True(k.Out != Dirs.Opp(k.In) && k.Out != k.In, "geçerli köşe"); k.RotateCw(); }
            Assert.Equal(8, seen.Count, "8 yönelim");
            Assert.Equal('N', k.In); Assert.Equal('E', k.Out);
        }
    }

    public static class RuleTests
    {
        private static readonly GameConfig Cfg = GameConfig.Default;

        [Test("STR-01, STR-02, STR-03")]
        public static void Yildiz_VeIlkJeton()
        {
            Assert.Equal(1, Rules.Stars(5, 4, 1)); Assert.Equal(15, Rules.Coins(Cfg, 0, 1));
            Assert.Equal(2, Rules.Stars(4, 4, 3)); Assert.Equal(3, Rules.Stars(4, 4, 2)); Assert.Equal(3, Rules.Stars(4, 4, 5, true)); Assert.Equal(20, Rules.Coins(Cfg, 0, 2));
            Assert.Equal(3, Rules.Stars(3, 4, 1)); Assert.Equal(25, Rules.Coins(Cfg, 0, 3));
        }

        [Test("STR-04, STR-05, STR-06")]
        public static void Tekrar_YalnizYeniYildiz()
        {
            Assert.Equal(0, Rules.Coins(Cfg, 3, 2));
            Assert.Equal(10, Rules.Coins(Cfg, 1, 3));
            Assert.Equal(0, Rules.Coins(Cfg, 3, 3));
            var p = new Profile();
            var lv = D.L(2);
            p.Complete(lv, 3, 2, Cfg);      // 1★? parça 3 > par 2 → 1★
            Assert.Equal(1, p.P(lv.Id).Stars);
            var r = p.Complete(lv, 2, 1, Cfg);
            Assert.Equal(3, r.Stars); Assert.Equal(10, r.Coins); Assert.Equal(25, p.Coins);
            r = p.Complete(lv, 5, 4, Cfg);
            Assert.Equal(3, p.P(lv.Id).Stars, "en iyi korunur"); Assert.Equal(0, r.Coins);
        }

        [Test("STR-07, STR-08, MOD-03, STR-12")]
        public static void Ipucu_Kurali()
        {
            Assert.False(Rules.HintAvailable(Cfg, PlayMode.Engineer, 1));
            Assert.True(Rules.HintAvailable(Cfg, PlayMode.Engineer, 2));
            Assert.True(Rules.HintAvailable(Cfg, PlayMode.Apprentice, 1));
            var c = GameConfig.Default; c.Apply("{\"hint_after_fails\":1}");
            Assert.True(Rules.HintAvailable(c, PlayMode.Engineer, 1));
            var lv = D.L(7);
            var hint = Rules.HintCell(lv, new List<Cell> { Cell.Belt(1, 1, 'E') });
            Assert.Equal(lv.Solution[1].P, hint.Value, "ilk eksik hücre");
            var wrong = Rules.HintCell(lv, new List<Cell> { Cell.Belt(1, 1, 'N') });
            Assert.Equal(new Pos(1, 1), wrong.Value, "yanlış yön");
        }

        [Test("MOD-01, MOD-05")]
        public static void Cirak_HazirParcalar()
        {
            var lv = D.L(10);
            var pre = Rules.Prefill(lv, PlayMode.Apprentice);
            Assert.Equal((lv.Par + 1) / 2, pre.Count);
            Assert.Equal(0, Rules.Prefill(lv, PlayMode.Engineer).Count);
            foreach (var p in pre) Assert.True(lv.Solution.Any(s => s.SameShapeAs(p)));
        }

        [Test("COL-01, COL-02")]
        public static void Set_Bolum10daTamamlanir_Tulum()
        {
            var p = new Profile();
            LevelResult last = null;
            foreach (var n in new[] { 1, 3, 4, 7, 8, 10 })
            {
                var lv = D.L(n);
                last = p.Complete(lv, lv.Par, 1, Cfg);
            }
            Assert.Equal("oyuncakci", last.SetCompleted);
            Assert.Equal("tulum", last.Costume);
            Assert.True(p.Costumes.Contains("tulum"));
            Assert.Equal(6, last.SetHave);
        }

        [Test("COL-03, COL-04")]
        public static void Nadir_Yalniz3Yildiz()
        {
            var p = new Profile();
            var lv6 = D.L(6);
            var r = p.Complete(lv6, lv6.Par, 3, Cfg);   // 2★ (3 deneme)
            Assert.Equal(null, r.Shiny);
            r = p.Complete(lv6, lv6.Par, 1, Cfg);       // 3★
            Assert.Equal("top_red", r.Shiny);
            Assert.True(p.Rare.Contains("top_red"));
            var p2 = new Profile(); var lv20 = D.L(20);
            Assert.Equal("kask", p2.Complete(lv20, 99, 9, Cfg).Costume, "kask 1★ ile de");
        }

        [Test("COL-08, COL-09, COL-10")]
        public static void Dekor_AlVeIade()
        {
            var p = new Profile { Coins = 40 };
            Assert.Equal(Profile.DecorBuy.NotEnough, p.PlaceDecor(1, "zemin_ayicik", out var need));
            Assert.Equal(30, need);
            Assert.Equal(Profile.DecorBuy.Ok, p.PlaceDecor(1, "zemin_saksi", out _));
            Assert.Equal(10, p.Coins); Assert.Equal(1, p.DecorFilled);
            p.Coins += 35;   // 45
            Assert.Equal(Profile.DecorBuy.Ok, p.PlaceDecor(1, "zemin_ayicik", out _), "30 iade + 45 = 75 ≥ 70");
            Assert.Equal(5, p.Coins); Assert.Equal("zemin_ayicik", p.Decor[1]);
            Assert.Throws<ArgumentException>(() => p.PlaceDecor(4, "zemin_saksi", out _));
            Assert.Equal(2, Profile.LevelsForCoins(40, Cfg));
        }

        [Test("AGE-01…05, WSH-20")]
        public static void Yas_Mod_Paylasim()
        {
            Assert.Equal(PlayMode.Apprentice, Ages.Mode(Ages.FromAge(5)));
            Assert.Equal(PlayMode.Apprentice, Ages.Mode(Ages.FromAge(8)));
            Assert.Equal(PlayMode.Engineer, Ages.Mode(Ages.FromAge(9)));
            Assert.Equal(PlayMode.Master, Ages.Mode(Ages.FromAge(13)));
            var p = new Profile { Age = AgeBand.Age5to8 };
            Assert.False(p.ShareAllowed);
            p.Settings.ShareEnabled = true; Assert.True(p.ShareAllowed);
            Assert.True(new Profile { Age = AgeBand.Age9to12 }.ShareAllowed);
        }

        [Test("AGE-06")]
        public static void ModDegisimi_IlerlemeKorunur()
        {
            var p = new Profile { Age = AgeBand.Age5to8 };
            var lv = D.L(1); p.Complete(lv, 0, 1, Cfg);
            int coins = p.Coins;
            p.Age = AgeBand.Age9to12;
            Assert.Equal(coins, p.Coins); Assert.Equal(3, p.P(lv.Id).Stars); Assert.Equal(PlayMode.Engineer, p.Mode);
        }
    }

    public static class SafetyTests
    {
        [Test("SAV-01, SAV-02, SAV-03")]
        public static void Kayit_AB_Kurtarma()
        {
            var p = new Profile { Coins = 123, Age = AgeBand.Age9to12 };
            p.P("k1_003").Stars = 2; p.P("k1_003").Draft.Add(Cell.Corner(2, 1, 'W', 'S'));
            p.Decor[4] = "duvar_saat"; p.Toys.Add("top_red"); p.Settings.Speed2x = true;
            p.Seq = 4; var a = SaveCodec.Encode(p);
            p.Seq = 5; p.Coins = 150; var b = SaveCodec.Encode(p);
            var (x, src, rec) = SaveCodec.Choose(a, b, null);
            Assert.Equal(SaveCodec.Source.B, src); Assert.Equal(150, x.Coins); Assert.False(rec);
            Assert.Equal("duvar_saat", x.Decor[4]); Assert.Equal(2, x.P("k1_003").Stars); Assert.Equal('S', x.P("k1_003").Draft[0].Out);
            Assert.True(x.Settings.Speed2x); Assert.Equal(AgeBand.Age9to12, x.Age);
            var broken = b.Replace("150", "999");
            (x, src, rec) = SaveCodec.Choose(a, broken, null);
            Assert.Equal(SaveCodec.Source.A, src); Assert.Equal(123, x.Coins); Assert.True(rec, "bozuk B kurtarma kartı açar");
            (x, src, rec) = SaveCodec.Choose("bozuk", "bozuk", a);
            Assert.Equal(SaveCodec.Source.Cloud, src); Assert.True(rec);
            (x, src, rec) = SaveCodec.Choose("bozuk", null, null);
            Assert.Equal(SaveCodec.Source.Fresh, src); Assert.True(rec);
            (x, src, rec) = SaveCodec.Choose(null, null, null);
            Assert.False(rec, "ilk açılış kurtarma değildir");
        }

        [Test("PAR-01, PAR-02, PAR-03")]
        public static void EbeveynKapisi()
        {
            var g = new ParentGate(7);
            int n = g.Number;
            Assert.True(n >= 21 && n <= 99 && n % 10 != 0);
            Assert.Equal(ParentGate.Answer.Wrong, g.Check("1", 0));
            Assert.True(g.Number >= 21);
            Assert.Equal(ParentGate.Answer.Wrong, g.Check("2", 1));
            Assert.Equal(ParentGate.Answer.Locked, g.Check("3", 2));
            Assert.Equal(ParentGate.Answer.Locked, g.Check(g.Number.ToString(), 20));
            Assert.Equal(ParentGate.Answer.Ok, g.Check(g.Number.ToString(), 33));
            Assert.Equal("yetmiş üç", ParentGate.Words(73, "tr"));
            Assert.Equal("seventy-three", ParentGate.Words(73, "en"));
            Assert.Equal("kırk bir", ParentGate.Words(41, "tr"));
        }

        [Test("BRK-01, BRK-03, BRK-04")]
        public static void Paydos()
        {
            var cfg = GameConfig.Default; var p = new Profile();
            BreakRules.AddForeground(p, 19 * 60);
            Assert.False(BreakRules.Due(p));
            BreakRules.AddForeground(p, 60);
            Assert.True(BreakRules.Due(p));
            BreakRules.StartRest(p, cfg, 1000);
            Assert.Equal(300, BreakRules.RestSecondsLeft(p, cfg, 1000));
            Assert.Equal(100, BreakRules.RestSecondsLeft(p, cfg, 1200), "kapatıp açmak sıfırlamaz");
            p.RestUntilUnix = 1000 + 5000;   // saat geri alındı gibi
            Assert.Equal(300, BreakRules.RestSecondsLeft(p, cfg, 1000), "en fazla rest_min");
            Assert.Equal(0, BreakRules.RestSecondsLeft(p, cfg, 99999));
            p.Settings.BreakEnabled = false; BreakRules.AddForeground(p, 3000);
            Assert.False(BreakRules.Due(p));
        }

        [Test("WSH-12, WSH-15")]
        public static void AtolyeKodu()
        {
            var rng = new Random(3);
            for (int i = 0; i < 200; i++)
            {
                var c = Workshop.NewCode(rng);
                Assert.Equal(6, c.Length);
                Assert.True(c.All(ch => Workshop.CodeAlphabet.Contains(ch)));
                Assert.Equal(c, Workshop.Normalize(Workshop.Display(c).ToLowerInvariant()));
            }
            Assert.Equal(null, Workshop.Normalize("FAB-7K0"));
            Assert.Equal("FAB-7K2BCD", Workshop.Display("7K2BCD"));
        }

        [Test("A11-01, A11-02")]
        public static void Metinler_AnahtarlarVeYerTutucular()
        {
            var tr = new Strings("tr", File.ReadAllText(D.Path("loc/tr.json")));
            var en = new Strings("en", File.ReadAllText(D.Path("loc/en.json")));
            Assert.Equal("Mavi blok ×1", tr.OrderItem("blok", "blue", 1));
            Assert.Equal("Blue block ×1", en.OrderItem("blok", "blue", 1));
            Assert.Equal("Blok ×2", tr.OrderItem("blok", "none", 2));
            Assert.Equal("Bölüm 7", tr.F("factory.level_n", ("n", 7)));
            foreach (var k in new[] { "fail.dustu", "fail.ters_girdi", "fail.tanimadi", "fail.carpisti", "fail.yanlis_siparis", "fail.dongu", "fail.takildi" })
            { Assert.True(tr.Has(k) && en.Has(k), k); }
        }
    }

    public static class V03Tests
    {
        [Test("SUR-01")]
        public static void Surpriz_RenkDegisseDeCozumGecerli_VeHediyeVerir()
        {
            foreach (var n in Surprise.AfterLevels)
            {
                var s = Surprise.Build(D.L(n));
                Assert.Equal(Surprise.Id(n), s.Id);
                var sim = new Simulation(s, s.StartSolution.Concat(s.Solution), D.Recipes);
                Assert.Equal(Fail.Success, sim.Run(), s.Id);
                Assert.True(s.Order[0].Color != D.L(n).Order[0].Color || s.Order[0].Color == "none", s.Id + " renk değişti");
            }
            var p = new Profile();
            Assert.Equal(0, Surprise.Pending(p));
            p.P(Profile.LevelId(8)).Stars = 1;
            Assert.Equal(8, Surprise.Pending(p));
            var lv = Surprise.Build(D.L(8));
            var r = p.Complete(lv, 99, 5, GameConfig.Default);
            Assert.True(r.Shiny != null, "hediye yıldızdan bağımsız");
            Assert.Equal(0, Surprise.Pending(p));
        }

        [Test("ATL-01")]
        public static void Atolye_SepetHerSeyiAlir_MakinelerCalisir()
        {
            var lv = Atolye.Build("ham_none", "");
            var pl = new List<Cell> { Cell.Belt(1, 1, 'E'), Atolye.NewMachine(CellType.Cutter, 2, 1, 'E'), Atolye.NewMachine(CellType.Painter, 3, 1, 'E'), Cell.Corner(4, 1, 'W', 'S'), Cell.Belt(4, 2, 'E') };
            Atolye.SetBasketGoal(lv, pl);
            Assert.Equal(Atolye.Emits, lv.Cells.First(c => c.T == CellType.Output).Count);
            var sim = new Simulation(lv, pl, D.Recipes);
            Assert.Equal(Fail.Success, sim.Run());
            // boş B sandığı hiç üretmez; yolu olmayan dolu B düşer
            var lv2 = Atolye.Build("ham_none", "top_red");
            Atolye.SetBasketGoal(lv2, pl);
            Assert.Equal(Fail.Dustu, new Simulation(lv2, pl, D.Recipes).Run());
            var c = Atolye.NewMachine(CellType.Painter, 0, 0, 'E');
            Atolye.CycleOption(c); Assert.Equal("blue", c.Color);
        }

        [Test("IAP-01")]
        public static void TamSurum_KilitVeKayit()
        {
            var cfg = GameConfig.Default; var p = new Profile();
            Assert.True(!Rules.NeedsFull(cfg, p, cfg.FreeLevels));
            Assert.True(Rules.NeedsFull(cfg, p, cfg.FreeLevels + 1));
            p.Full = true; p.WorkshopB = "top_red"; p.WorkshopMade.Add("top_red");
            var q = Profile.FromJson(p.ToJson());
            Assert.True(q.Full && q.HasFull && !Rules.NeedsFull(cfg, q, 20));
            Assert.Equal("top_red", q.WorkshopB);
            Assert.True(q.WorkshopMade.Contains("top_red"));
        }
    }

    public static class ArabicTests
    {
        [Test("AR-01")]
        public static void Arapca_BirlestirmeVeGorselSira()
        {
            // "سيارة": س baş, ي orta, ا son (sola bağlanmaz), ر yalın, ة yalın
            Assert.Equal("\uFEB3\uFEF4\uFE8E\uFEAD\uFE93", Arabic.Shape("سيارة"));
            Assert.Equal("\uFEFB", Arabic.Shape("لا"));            // lam-elif bağı
            Assert.Equal("ab", Arabic.Visual("ab"));                  // Latin koşusu yönünü korur
            Assert.Equal("بج", Arabic.Visual("جب"));
            Assert.Equal("3 / 6 ج", Arabic.Visual("ج 3 / 6"));      // sayı koşusu yönünü korur
            Assert.Equal("(ب)", Arabic.Visual("(ب)"));               // parantez aynalanır
            var es = new Strings("es", "{\"order.item\":\"{shape} {color} ×{n}\",\"shape.top\":\"pelota\",\"color.red\":\"rojo\",\"color.red.top\":\"roja\",\"shape.blok\":\"bloque\"}");
            Assert.Equal("Pelota roja ×1", es.OrderItem("top", "red", 1));
            Assert.Equal("Bloque rojo ×2", es.OrderItem("blok", "red", 2));
            Assert.Equal("Pelota ×1", es.OrderItem("top", "none", 1));
        }
    }

    public static class DukkanTests
    {
        [Test("DUK-01")]
        public static void Dukkan_SiparislerYapilabilir_VeAcilimlarSirayla()
        {
            Assert.Equal("top_red", Dukkan.Order(1, 0)[0]);
            for (int day = 1; day <= 30; day++)
                for (int i = 0; i < Dukkan.CustomersPerDay; i++)
                {
                    var o = Dukkan.Order(day, i); var can = Dukkan.Makeable(day);
                    Assert.True(o.Count >= 1 && (o.Count <= 2 || Dukkan.IsBig(day, i)) && o.All(x => can.Contains(Dukkan.Base(x))), $"gün {day} müşteri {i}");
                    Assert.True(Dukkan.Glitter(day) || !o.Any(Dukkan.Shiny), "sim 6. günden önce yok");
                    if (i > 0) { Assert.True(Dukkan.Base(o[0]) != Dukkan.Base(Dukkan.Order(day, i - 1)[0]), $"aynı sipariş art arda gün {day}"); Assert.True(Dukkan.Customer(day, i) != Dukkan.Customer(day, i - 1), "aynı müşteri art arda"); }
                    Assert.True(o.Count == 1 || Dukkan.IsBig(day, i) && o.Distinct().Count() == o.Count || Dukkan.TwoToys(day) && o[0] != o[1], $"çift sipariş gün {day}");
                    Assert.True(Array.IndexOf(Dukkan.Animals, Dukkan.Customer(day, i)) < Dukkan.AnimalsOpen(day), "müşteri açık");
                    Assert.Equal(string.Join(",", o), string.Join(",", Dukkan.Order(day, i)));   // deterministik
                }
            Assert.True(Dukkan.Order(2, 0)[0].EndsWith("_yellow"), "2. gün sarı");
            Assert.True(Dukkan.Order(4, 0)[0].StartsWith("araba_"), "4. gün araba");
            Assert.Equal(2, Dukkan.Order(5, 0).Count);
            Assert.True(Dukkan.Shiny(Dukkan.Order(6, 0)[0]), "6. gün sim");
            Assert.True(Dukkan.Matches("top_red", "top_red!") && Dukkan.Matches("top_red!", "top_red!") && !Dukkan.Matches("top_red!", "top_red") && !Dukkan.Matches("top_red", "top_blue"), "eşleşme");
            Assert.True(!Dukkan.Makeable(1).Any(k => k.Contains("yellow") || k.Contains("araba")), "1. gün sade");
        }

        [Test("ATL-02")]
        public static void AtolyeGorevleri_CozumlerCalisir_Ilerler()
        {
            foreach (var m in Atolye.Missions)
            {
                var lv = Atolye.BuildMission(m);
                var pl = m.Solution.Select(c => c.Clone()).ToList();
                Atolye.SetBasketGoal(lv, pl);
                var sim = new Simulation(lv, pl, D.Recipes);
                var made = new List<string>();
                while (!sim.Done)
                {
                    var kinds = sim.Parts.ToDictionary(pt => pt.Id, pt => Catalog.ToyKey(pt.Shape, pt.Color));
                    foreach (var e in sim.Step()) if (e.Kind == SimEventKind.Packed && kinds.TryGetValue(e.PartId, out var key)) made.Add(key);
                }
                Assert.Equal(Fail.Success, sim.Result);
                Assert.True(Atolye.MissionDone(m, made), m.Id + " hedef: " + string.Join(",", m.Targets) + " yapılan: " + string.Join(",", made));
            }
            var p = new Profile();
            Assert.Equal("m1", Atolye.Current(p).Id);
            Atolye.Advance(p, Atolye.Current(p));
            Assert.True(Atolye.Current(p).Id != "m1");
            p.WorkshopStage = Atolye.Missions.Length; Assert.True(Atolye.Current(p) == null);
            Assert.Equal(Atolye.Missions.Length, Profile.FromJson(p.ToJson()).WorkshopStage);
        }

        [Test("DUK-03")]
        public static void Dukkan_YasKatmani()
        {
            try
            {
                Assert.Equal(0, Dukkan.TierFor(5)); Assert.Equal(1, Dukkan.TierFor(8)); Assert.Equal(2, Dukkan.TierFor(11)); Assert.Equal(1, Dukkan.TierFor(0));
                Dukkan.Tier = 0;
                Assert.False(Dukkan.Yellow(2)); Assert.True(Dukkan.Yellow(3)); Assert.False(Dukkan.Hurry(5, 1));
                for (int d = 1; d <= 20; d++) for (int i = 0; i < 5; i++) Assert.Equal(Dukkan.IsBig(d, i) ? 2 : 1, Dukkan.Order(d, i).Count);   // 5–6 yaş: tek oyuncak (büyük siparişte 2)
                Dukkan.Tier = 2;
                Assert.True(Dukkan.Yellow(1)); Assert.True(Dukkan.Mixing(2)); Assert.True(Dukkan.Cars(3));
                Assert.True(Dukkan.Order(Dukkan.CarsDay, 0)[0].StartsWith("araba_"));
                Assert.Equal(3, Dukkan.Order(Dukkan.ThreeDay, 0).Count);
                int three = 0; for (int d = 6; d <= 30; d++) for (int i = 0; i < 5; i++) { var o = Dukkan.Order(d, i); if (o.Count == 3) three++; Assert.True(o.Distinct().Count() == o.Count); }
                Assert.True(three > 3);
                foreach (var t in new[] { 0, 1, 2 }) { Dukkan.Tier = t; for (int d = 1; d <= 12; d++) for (int i = 0; i < 5; i++) foreach (var k in Dukkan.Order(d, i)) Assert.True(Dukkan.Makeable(d).Contains(Dukkan.Base(k)), k); }
                var p = new Profile { KidAge = 11 }; Assert.Equal(11, Profile.FromJson(p.ToJson()).KidAge);
            }
            finally { Dukkan.Tier = 1; }
        }

        [Test("KAT-01")]
        public static void Katlar_Asansor_VeYuvalar()
        {
            Assert.Equal("k1_020", Profile.LevelId(20)); Assert.Equal("k2_001", Profile.LevelId(21)); Assert.Equal("k2_012", Profile.LevelId(32));
            Assert.Equal(2, Catalog.FloorOf(25)); Assert.Equal(44, Catalog.TotalLevels); Assert.Equal("k3_001", Profile.LevelId(33)); Assert.Equal(3, Catalog.FloorOf(44));
            var p = new Profile();
            Assert.False(p.FloorOpen(2)); Assert.Equal(21, p.NextIn(2));
            p.P("k1_020").Stars = 2; Assert.True(p.FloorOpen(2));
            p.P("k2_001").Stars = 3; Assert.Equal(22, p.NextIn(2));
            p.Coins = 500; var slotType = Catalog.Slots[0].Type; var item = Catalog.ItemsFor(slotType).First().Key;
            Assert.Equal(Profile.DecorBuy.Ok, p.PlaceDecor(Profile.SlotKey(2, Catalog.Slots[0].Number), item, out _));
            Assert.Equal(1, p.DecorFilledOn(2)); Assert.Equal(0, p.DecorFilledOn(1));
            p.Floor = 2; Assert.Equal(2, Profile.FromJson(p.ToJson()).Floor);
            foreach (var n in Enumerable.Range(21, 24)) Assert.True(System.IO.File.Exists(D.Path($"levels/{Profile.LevelId(n)}.json")), Profile.LevelId(n));
        }

        [Test("PIN-01")]
        public static void EbeveynSifresi_OzetKilitVeKayit()
        {
            var p = new Profile();
            Assert.True(ParentPinGate.Valid("2580")); Assert.False(ParentPinGate.Valid("1111")); Assert.False(ParentPinGate.Valid("12a4")); Assert.False(ParentPinGate.Valid("123"));
            p.ParentPin = ParentPinGate.Hash("2580", p.InstallId);
            Assert.False(p.ParentPin.Contains("2580"));
            var g = new ParentPinGate();
            Assert.Equal(ParentGate.Answer.Wrong, g.Check(p, "1234", 0));
            Assert.Equal(ParentGate.Answer.Wrong, g.Check(p, "1235", 1));
            Assert.Equal(ParentGate.Answer.Locked, g.Check(p, "1236", 2));
            Assert.Equal(ParentGate.Answer.Locked, g.Check(p, "2580", 10));      // kilitliyken doğru şifre de beklemeli
            Assert.Equal(ParentGate.Answer.Ok, g.Check(p, "2580", 40));
            p.PlayBest = 17; p.ShopMixed = 3;
            var q = Profile.FromJson(p.ToJson());
            Assert.Equal(p.ParentPin, q.ParentPin); Assert.Equal(17, q.PlayBest); Assert.Equal(3, q.ShopMixed);
            var (a, b) = ParentPinGate.ResetQuestion(new Random(1)); Assert.True(a >= 13 && b >= 13);
        }

        [Test("DUK-02")]
        public static void Dukkan_BoyaKarisimi_VeKayit()
        {
            Assert.Equal("red", Dukkan.Paint("none", "red", true));
            Assert.Equal("orange", Dukkan.Paint("red", "yellow", true));
            Assert.Equal("green", Dukkan.Paint("yellow", "blue", true));
            Assert.Equal("purple", Dukkan.Paint("blue", "red", true));
            Assert.Equal("yellow", Dukkan.Paint("red", "yellow", false));   // karışım kapalıyken üstüne boyar
            Assert.Equal("blue", Dukkan.Paint("orange", "blue", true));     // karışmış rengin üstüne boyar
            Assert.Equal(3, Dukkan.Stars(5)); Assert.Equal(2, Dukkan.Stars(3)); Assert.Equal(1, Dukkan.Stars(0));
            var p = new Profile { ShopDay = 4, ShopServed = 2, ShopPerfect = 1 }; p.ShopToys.Add("araba_purple");
            var q = Profile.FromJson(p.ToJson());
            Assert.Equal(4, q.ShopDay); Assert.Equal(2, q.ShopServed); Assert.True(q.ShopToys.Contains("araba_purple"));
            Assert.Equal(1, Profile.FromJson(new Profile().ToJson()).ShopDay);
            p.ShopOwned.Add("sapka_tac"); p.ShopOwned.Add("sus_saksi");
            Assert.True(Profile.FromJson(p.ToJson()).ShopOwned.Contains("sapka_tac"));
            Assert.Equal("sapka_tac", Dukkan.Hat(p.ShopOwned, 3, 1)); Assert.True(Dukkan.Hat(new string[0], 3, 1) == null);
            // huylar: tilki hep acele eder (2. günden sonra); 1. gün kimse acele etmez; kurbağa çoğunlukla yeşil ister
            int foxes = 0, green = 0, frogs = 0;
            for (int day = 1; day <= 40; day++)
                for (int i = 0; i < Dukkan.CustomersPerDay; i++)
                {
                    string a = Dukkan.Customer(day, i);
                    if (day == 1) Assert.True(!Dukkan.Hurry(day, i), "1. gün acele yok");
                    if (a == "tilki" && day >= 2 && !Dukkan.IsBig(day, i)) { foxes++; Assert.True(Dukkan.Hurry(day, i), "tilki acele eder"); Assert.True(Dukkan.HurrySeconds(day, i) >= 13, "süre"); }
                    if (a == "kurbaga" && i > 0 && day >= 3) { frogs++; if (Dukkan.Order(day, i)[0].Contains("green")) green++; }
                }
            Assert.True(foxes > 5 && frogs > 5 && green * 2 > frogs, $"kurbağa yeşil sever: {green}/{frogs}");
        }
    
        [Test("DAILY-01")]
        public static void GununGorevleri_Sandik_Takvim_Cezasiz()
        {
            var p = new Profile { Coins = 0 };
            var d1 = new DateTime(2026, 12, 9, 10, 0, 0);
            Daily.Roll(p, d1);
            Assert.True(!Daily.CanClaim(p), "görev bitmeden sandık yok");
            Daily.OnOrder(p, new[] { p.Wish }, d1);
            for (int i = 0; i < 5; i++) Daily.OnBasket(p, d1);
            Assert.True(Daily.CanClaim(p) && Daily.Claim(p) == Daily.ChestCoins && !Daily.CanClaim(p), "sandık bir kez");
            var (day, c) = Daily.ClaimCalendar(p, d1);
            Assert.True(day == 1 && c == Daily.Calendar[0] && !Daily.CalendarReady(p, d1), "takvim günde bir");
            var d3 = d1.AddDays(3);   // 2 gün kaçırdı: ceza yok, 2. gün hediyesi
            Assert.True(Daily.ClaimCalendar(p, d3).day == 2, "kaçırınca sıfırlanmaz");
            Daily.Roll(p, d3); Assert.True(p.DOrders == 0 && !p.DClaimed, "yeni gün görevleri sıfır");
            var q = Profile.FromJson(p.ToJson());
            Assert.True(q.CalDay == 2 && q.CalLast == Daily.Key(d3) && q.WOrders == 1, "kayıt");
        }

        [Test("PLAY-01")]
        public static void SuperOyuncak_JetonlaAlinir_KupaKaydedilir()
        {
            var p = new Profile { Coins = 70 };
            Assert.True(p.BuySuper("roket") && p.Coins == 10, "roket 60 jeton");
            Assert.True(!p.BuySuper("roket") && !p.BuySuper("robot"), "tekrar yok, jeton yetmez");
            p.PlayRounds = 11;
            var q = Profile.FromJson(p.ToJson());
            Assert.True(q.PlaySuper.Contains("roket") && q.PlayCups == 2, "kayıt");
        }

        [Test("PUSH-01")]
        public static void Hatirlatma_GeceYok_HaftaIciOgleYok_BesGunleSinirli()
        {
            var p = new Profile();
            var now = new DateTime(2026, 12, 7, 9, 0, 0);   // pazartesi
            Assert.True(Reminders.Plan(p, 0, now).Count == 0, "kapalıyken plan boş");
            var plan = Reminders.Plan(p, 3, now);
            Assert.True(plan.All(n => n.At.Hour >= 8 && n.At.Hour <= 19), "gece hatırlatma yok");
            Assert.True(plan.All(n => n.At.Hour != 12 || n.At.DayOfWeek == DayOfWeek.Saturday || n.At.DayOfWeek == DayOfWeek.Sunday), "hafta içi öğle yok");
            Assert.True(plan.All(n => n.At > now.AddHours(3) && n.At < now.AddDays(Reminders.Days + 1)), "3 saat içinde değil, 5 günü geçmez");
            Assert.True(plan.First().Key.StartsWith("push.k1"), "1. kattaki çocuğa Oyuncakçı hikâyesi");
        }

        [Test("BREAK-07")]
        public static void Paydos_UzunAradanSonraSifirlanir()
        {
            var cfg = GameConfig.Default; var p = new Profile(); p.Settings.BreakEnabled = true; p.Settings.BreakMinutes = 20;
            long t = 1_800_000_000;
            for (int i = 0; i < 18 * 60; i++) BreakRules.Tick(p, cfg, t + i, 1.0);
            Assert.True(p.PlayedSec > 1000, "18 dk birikti");
            t += 18 * 60 + 3600;                       // bir saat sonra (aynı gün) yeniden açıldı
            BreakRules.Tick(p, cfg, t, 1.0);
            Assert.True(p.PlayedSec <= 1.0, "doğal ara: sayaç sıfırlandı");
            for (int i = 1; i <= 120; i++) BreakRules.Tick(p, cfg, t + i, 1.0);
            Assert.True(!BreakRules.Due(p), "2 dk sonra paydos YOK (testçi hatası)");
            // arka plandan dönüş: ilk karenin büyük süresi sayılmaz
            var q = new Profile(); q.Settings.BreakEnabled = true; q.Settings.BreakMinutes = 20;
            BreakRules.Tick(q, cfg, t, 0.02); BreakRules.Tick(q, cfg, t + 120, 120.0);
            Assert.True(q.PlayedSec < 3, "arka plandaki 2 dk oyun süresine eklenmez");
            // kısa ara (1 dk) sayacı sıfırlamaz; 20 dk kesintisiz oyunda paydos gelir
            var r = new Profile(); r.Settings.BreakEnabled = true; r.Settings.BreakMinutes = 20;
            for (int i = 0; i < 10 * 60; i++) BreakRules.Tick(r, cfg, t + i, 1.0);
            for (int i = 0; i < 10 * 60 + 5; i++) BreakRules.Tick(r, cfg, t + 10 * 60 + 60 + i, 1.0);
            Assert.True(BreakRules.Due(r), "kısa aralı 20 dk oyunda paydos gelir");
            // gün değişimi sıfırlar; paydos ekranındayken süre işlemez
            var d = new Profile(); d.Settings.BreakEnabled = true;
            long night = 1_800_000_000 / 86400 * 86400 + 86400 - 30;
            for (int i = 0; i < 25; i++) BreakRules.Tick(d, cfg, night + i, 1.0);
            BreakRules.Tick(d, cfg, night + 40, 1.0);
            Assert.True(d.PlayedSec <= 1.0, "yeni gün: sıfır");
            var e = new Profile(); e.Settings.BreakEnabled = true; BreakRules.StartRest(e, cfg, t);
            for (int i = 0; i < 60; i++) BreakRules.Tick(e, cfg, t + i, 1.0);
            Assert.Equal(0.0, e.PlayedSec, "paydosta süre işlemez");
            // kayıt/yükleme
            var j = Profile.FromJson(e.ToJson()); Assert.Equal(e.LastActiveUnix, j.LastActiveUnix, "lastActive kaydedilir");
        }

        [Test("BREAK-02")]
        public static void Paydos_IkiDakikaOnceUyari()
        {
            var p = new Profile(); p.Settings.BreakEnabled = true; p.Settings.BreakMinutes = 20;
            p.PlayedSec = 17 * 60; Assert.True(!BreakRules.WarnNow(p), "erken uyarmaz");
            p.PlayedSec = 18 * 60 + 5; Assert.True(BreakRules.WarnNow(p) && !BreakRules.Due(p), "2 dk kala uyarır, henüz paydos yok");
            p.PlayedSec = 20 * 60; Assert.True(!BreakRules.WarnNow(p) && BreakRules.Due(p), "süre dolunca paydos (sıradaki bölümde)");
            p.Settings.BreakEnabled = false; p.PlayedSec = 18 * 60 + 5; Assert.True(!BreakRules.WarnNow(p), "kapalıyken uyarı yok");
        }

        [Test("SEASON-01")]
        public static void DukkanSezonu_OnGun_FabrikaKatiKapisi_GunlukSinir()
        {
            var p = new Profile(); var now = new DateTime(2026, 12, 11, 15, 0, 0);
            Assert.True(Season.Of(1) == 1 && Season.Of(10) == 1 && Season.Of(11) == 2 && Season.DayIn(11) == 1 && Season.Finale(20), "10 günlük sezon");
            Assert.True(Season.Open(p, 10) && !Season.Open(p, 11), "2. sezon için 1. kat bitmeli");
            Assert.True(!Season.ClosedToday(p, now), "başta açık");
            for (int d = 8; d <= 10; d++) Season.OnDayDone(p, d, now);
            Assert.True(!Season.ClosedToday(p, now) && p.ShopSeasons == 1, "günlük sınır yok; 10. gün sezonu bitirir");
            Assert.True(!Season.ClosedToday(p, now.AddDays(1)), "ertesi gün yeniden açık");
        }

        [Test("HINT-02")]
        public static void EksikKare_FazladanParcayiSaymaz()
        {
            var lv = new Level { Id = "t", W = 5, H = 3 };
            lv.Solution.Add(Cell.Belt(1, 1, 'E')); lv.Solution.Add(Cell.Belt(2, 1, 'E'));
            var placed = new List<Cell> { Cell.Belt(1, 1, 'E'), Cell.Belt(2, 1, 'E'), Cell.Belt(0, 2, 'E') };
            Assert.True(Rules.MissingCell(lv, placed) == null, "hat tamam: fazladan bant başlatmayı engellemez");
            Assert.True(Rules.HintCell(lv, placed).HasValue, "ipucu fazladan bandı yine işaretler");
            placed.RemoveAt(1);
            Assert.True(Rules.MissingCell(lv, placed) == new Pos(2, 1), "gerçek eksik kare bulunur");
        }

        [Test("ATL2-01")]
        public static void Atolye_Tasarim_KaydetOdulFikirKalicilik()
        {
            var p = new Profile(); var now = new DateTime(2026, 12, 12, 15, 0, 0);
            Assert.True(Tasarim.BodyOpen(p, "top") && !Tasarim.BodyOpen(p, "govde"), "araba gövdesi fabrikada açılır");
            Assert.True(Tasarim.PartOpen(p, "goz") && !Tasarim.PartOpen(p, "kanat"), "kanat jetonla açılır");
            Assert.True(!Tasarim.Buy(p, "kanat"), "jeton yoksa alınmaz");
            p.Coins = 25; Assert.True(Tasarim.Buy(p, "kanat") && p.Coins == 5 && Tasarim.PartOpen(p, "kanat"), "alınır ve kalıcı açılır");
            var idea = Tasarim.Idea(p, now);
            var d = new Design { Body = idea.body, Color = idea.color, Name = 3 };
            d.Parts.Add(new DesignPart { K = idea.part, X = 0.2f, Y = -0.4f, S = 1.3f, C = "blue" });
            int before = p.Coins;
            var res = Tasarim.Save(p, d, now);
            Assert.True(res.first && res.idea && p.Coins == before + 30, "ilk tasarım +10, fikir +20");
            var res2 = Tasarim.Save(p, d, now);
            Assert.True(!res2.first && !res2.idea && res2.coins == 0, "aynı gün ikinci kez ödül yok");
            var back = Profile.FromJson(MiniJson.Parse(MiniJson.Serialize(p.ToJson())) as Dictionary<string, object>);
            Assert.True(back.Designs.Count == 2 && back.Designs[0].Parts[0].K == idea.part && Math.Abs(back.Designs[0].Parts[0].Y + 0.4f) < 0.01f && back.Designs[0].Parts[0].C == "blue", "kayıt geri okunur");
            var sp = Tasarim.Surprise(p, new Random(4));
            Assert.True(sp.Parts.Count >= 2 && sp.Parts.All(x => Tasarim.PartOpen(p, x.K)), "sürpriz yalnız açık parçalardan");
        }

        [Test("TOWN-01")]
        public static void Kasaba_Buyume_JetonParcaVitrin()
        {
            var p = new Profile();
            Assert.True(Kasaba.Buildings.All(b => Kasaba.LevelOf(p, b) == 1) && Kasaba.TownLevel(p) == 0, "her bina 1. seviyede başlar");
            Assert.True(Kasaba.StateOf(p, "dukkan") == Kasaba.State.NotReady, "iş yapılmadan hazır değil");
            p.ShopDay = 4; Assert.True(Kasaba.StateOf(p, "dukkan") == Kasaba.State.NeedCoins, "3 gün kapandı ama jeton yok");
            Assert.True(!Kasaba.Build(p, "dukkan", out _), "jetonsuz inşa yok");
            p.Coins = 100; Assert.True(Kasaba.Build(p, "dukkan", out var np) && p.Coins == 60 && Kasaba.LevelOf(p, "dukkan") == 2 && np.Count == 0, "40 jetonla 2. seviye");
            Assert.True(!Tasarim.PartOpen(p, "gozluk"), "gözlük kasaba 2'de gelir");
            p.PlayRounds = 3; p.Coins = 40;
            Assert.True(Kasaba.Build(p, "oyun", out np) && np.SequenceEqual(new[] { "gozluk" }) && Tasarim.PartOpen(p, "gozluk"), "kasaba 2: gözlük açılır");
            Assert.True(Kasaba.StateOf(p, "vitrin") == Kasaba.State.NeedCoins, "vitrin diğer binalar büyüyünce hazır");
            // en fazla 5. seviye (1.6.2: 3'ten 5'e)
            p.Town["fabrika"] = 3; Assert.True(Kasaba.StateOf(p, "fabrika") != Kasaba.State.Max, "3 artık son seviye değil");
            p.Town["fabrika"] = 5; Assert.True(Kasaba.StateOf(p, "fabrika") == Kasaba.State.Max, "5 son seviye");
            p.Town["fabrika"] = 1;
            // vitrin favorileri: seviye x 3
            for (int i = 0; i < 5; i++) p.Designs.Add(new Design { Name = i });
            Assert.True(Kasaba.FavSlots(p) == 3, "vitrin 1: 3 yer");
            for (int i = 0; i < 3; i++) Assert.True(Kasaba.ToggleFav(p, p.Designs[i]), "favoriye konur");
            Assert.True(!Kasaba.ToggleFav(p, p.Designs[3]) && Kasaba.FavCount(p) == 3, "vitrin dolu");
            Assert.True(Kasaba.Walkers(p, 4).Take(3).All(d => d.Fav), "sokakta önce favoriler yürür");
            // raf dolunca favoriler silinmez
            p.Designs[4].Fav = false; p.Designs.Insert(0, new Design { Name = 9, Fav = true });
            while (p.Designs.Count < Tasarim.MaxSaved) p.Designs.Add(new Design());
            Tasarim.Save(p, new Design { Name = 1 }, new DateTime(2026, 12, 12));
            Assert.True(p.Designs.Count == Tasarim.MaxSaved && p.Designs.Count(d => d.Fav) == 4 && p.DesignsMade >= Tasarim.MaxSaved, "raf taşınca favori olmayan gider; sayaç büyür");
            var back = Profile.FromJson(MiniJson.Parse(MiniJson.Serialize(p.ToJson())) as Dictionary<string, object>);
            Assert.True(back.Town["dukkan"] == 2 && back.Town["oyun"] == 2 && back.Designs.Count(d => d.Fav) == 4 && back.DesignsMade == p.DesignsMade, "kasaba ve vitrin kaydı geri okunur");
        }

        [Test("ORDER-01")]
        public static void TasarimSiparisi_GelirTeslimEdilir()
        {
            var p = new Profile(); var r = new Random(5);
            Assert.True(!Tasarim.MaybeNewOrder(p, 1, "ayi", r), "ilk gün sipariş yok");
            Assert.True(Tasarim.MaybeNewOrder(p, 2, "ayi", r) && Tasarim.Order(p) != null, "2. günden itibaren her gün sipariş gelir");
            var o = Tasarim.Order(p).Value;
            Assert.True(Tasarim.PartOpen(p, o.part), "istenen parça açık");
            Assert.True(!Tasarim.MaybeNewOrder(p, 5, "kedi", r), "bekleyen varken yenisi gelmez");
            var wrong = new Design { Color = o.color == "red" ? "blue" : "red" }; wrong.Parts.Add(new DesignPart { K = o.part });
            Assert.True(!Tasarim.Deliver(p, wrong), "renk yanlışsa teslim yok");
            var ok = new Design { Color = o.color }; ok.Parts.Add(new DesignPart { K = o.part }); int c = p.Coins;
            Assert.True(Tasarim.Deliver(p, ok) && p.Coins == c + Tasarim.OrderCoins && Tasarim.Order(p) == null && p.OrdersDone == 1, "teslim: +30, sipariş kapanır");
            p.DesignOrder = "ayi|green|kanat";
            var back = Profile.FromJson(MiniJson.Parse(MiniJson.Serialize(p.ToJson())) as Dictionary<string, object>);
            Assert.True(back.DesignOrder == "ayi|green|kanat" && back.OrdersDone == 1, "sipariş kaydı geri okunur");
        }

        [Test("PACK-01")]
        public static void TemaPaketleri_KilitVeAcilis()
        {
            var p = new Profile();
            Assert.True(!Tasarim.BodyOpen(p, "dino") && !Tasarim.PartOpen(p, "dikenler"), "paket alınmadan kilitli");
            Assert.True(Tasarim.Surprise(p, new Random(1)).Parts.All(x => Tasarim.PackOfPart(x.K) == null), "sürpriz paket parçası kullanmaz");
            Tasarim.GrantPack(p, "dino");
            Assert.True(Tasarim.BodyOpen(p, "dino") && Tasarim.PartOpen(p, "yaprak") && !Tasarim.PartOpen(p, "kask"), "yalnız alınan paket açılır");
            Tasarim.GrantPack(p, "all");
            Assert.True(Tasarim.Packs.All(x => Tasarim.BodyOpen(p, x.body) && x.parts.All(k => Tasarim.PartOpen(p, k))) && p.Full, "Hepsi: tüm paketler + reklamsız");
            Assert.True(Tasarim.Packs.All(x => Tasarim.PackPreview(x.id).Body == x.body), "ön izleme doğru gövdeyle");
            var back = Profile.FromJson(MiniJson.Parse(MiniJson.Serialize(p.ToJson())) as Dictionary<string, object>);
            Assert.True(back.Packs.Count == 4, "paketler kayıttan geri okunur");
        }

        [Test("BAG-01")]
        public static void BagVeGelisim()
        {
            var now = new DateTime(2026, 12, 16, 10, 0, 0);
            var p = new Profile { Coins = 200 };
            // özel boya: oyun odası puanıyla açılır
            Assert.True(!Bag.PaintOpen(p, "gold") && Bag.PaintOpen(p, "red"), "altın kapalı, normal renk açık");
            Assert.True(Bag.AddPlay(p, 100) == null && Bag.AddPlay(p, 60) == "gold" && Bag.PaintOpen(p, "gold"), "150 puanda altın açılır");
            // süs: kasaba seviyesi ve jeton
            Assert.True(Bag.BuyDecor(p, "agac") && p.Coins == 160 && !Bag.BuyDecor(p, "agac"), "ağaç bir kez alınır");
            Assert.True(!Bag.BuyDecor(p, "cesme"), "çeşme kasaba büyüyünce açılır");
            // vitrin ziyaretçisi: günde bir, sergilenen oyuncak başına jeton
            for (int i = 0; i < 3; i++) p.Designs.Add(new Design { Fav = true, Day = "2026-12-15", Color = "red" });
            int c = p.Coins;
            Assert.True(Bag.Visit(p, now) == 9 && p.Coins == c + 9 && Bag.Visit(p, now) == 0, "ziyaretçi günde bir kez 3x3 jeton");
            Assert.True(Bag.CollectorBadge(p) == "koleksiyon1" && Bag.CollectorBadge(p) == null, "vitrin dolunca rozet bir kez");
            // teşekkür
            Bag.Bought(p, "tavsan"); Assert.True(Bag.TakeThanks(p, "tavsan") && !Bag.TakeThanks(p, "tavsan"), "teşekkür bir kez");
            // tadımlık
            Assert.True(!Tasarim.PackOwned(p, "dino") && Bag.StartTrial(p, "dino") && Tasarim.PackOwned(p, "dino"), "tadımlıkta paket açık");
            Bag.EndTrial(p); Assert.True(!Tasarim.PackOwned(p, "dino") && !Bag.CanTry(p, "dino"), "tadımlık bir kez");
            // haftalık özet
            Bag.Count(p, "designs", 2, now); Bag.Count(p, "designs", 1, now);
            Assert.True(Bag.Week(p, "designs", now) == 3 && Bag.Week(p, "designs", now.AddDays(7)) == 0, "hafta sayacı");
            Bag.Count(p, "designs", 1, now.AddDays(7)); Assert.True(p.LastWeek["designs"] == 3, "geçen hafta saklanır");
            // kayıt
            var q = Profile.FromJson(p.ToJson());
            Assert.True(q.PlayTotal == 160 && q.TownDecor.Contains("agac") && q.Badges.Contains("koleksiyon1") && q.Trials.Contains("dino") && q.TrialActive == null, "kayıt");
        }

        [Test("TOWN-02")]
        public static void BinaOdulleri()
        {
            var p = new Profile { Coins = 1000 };
            foreach (var b in Kasaba.Buildings) for (int l = 2; l <= Kasaba.MaxLevel; l++) { }
            p.Town["atolye"] = 1;
            Assert.True(!Kasaba.PartGateOpen(p, "gozluk"), "başta gözlük kapalı");
            p.Town["atolye"] = 2; Assert.True(Kasaba.PartGateOpen(p, "gozluk") && !Kasaba.PartGateOpen(p, "kulak"), "atölye 2: gözlük");
            p.Town["atolye"] = 3; Assert.True(Kasaba.PartGateOpen(p, "kulak"), "atölye 3: kulak");
            p.Town["fabrika"] = 3; p.Town["dukkan"] = 2;
            Assert.True(Kasaba.FactoryBonus(p) == 2 && Kasaba.ShopBonus(p) == 5, "fabrika ve dükkân ek jeton");
            var q = new Profile { DesignsMade = 10, OrdersDone = 5 };
            var got = Rozet.Sync(q); Assert.True(got.Count == 2 && Rozet.Sync(q).Count == 0, "rozetler bir kez verilir");
        }

        [Test("TOWN-03")]
        public static void Kasaba_BesSeviye_Odul_Senlik_Rozet()
        {
            // 4. ve 5. seviye: bedel ve iş eşiği artar; her binanın ödülü sürer
            Assert.True(Kasaba.Cost(4) == 160 && Kasaba.Cost(5) == 250 && Kasaba.Need("fabrika", 5) == 24 && Kasaba.Need("dukkan", 4) == 20, "bedel ve eşik");
            var p = new Profile { Coins = 2000, PlayRounds = 100 };
            p.Town["dukkan"] = 5; p.Town["fabrika"] = 4;
            Assert.True(Kasaba.ShopBonus(p) == 20 && Kasaba.FactoryBonus(p) == 3, "dükkân +20, fabrika +3");
            p.Town["atolye"] = 4; Assert.True(Kasaba.PartGateOpen(p, "kuyruk") && Tasarim.MaxPartsFor(p) == Tasarim.MaxParts, "atölye 4: kuyruk");
            p.Town["atolye"] = 5; Assert.True(Tasarim.MaxPartsFor(p) == Tasarim.MaxParts + 3, "atölye 5: 3 parça daha");
            p.Town["vitrin"] = 5; Assert.True(Kasaba.FavSlots(p) == 9 && Bag.VisitCoins(p) == 5, "vitrin 5: 9 yer, ziyaretçi 5 jeton");
            // oyun odası: 2-4 tema, 5 süper oyuncak, kalmadıysa jeton
            for (int l = 2; l <= 4; l++) { Assert.True(Kasaba.Build(p, "oyun", out _) && Kasaba.LastTheme != null, "tema hediye " + l); }
            Assert.True(p.PlayThemes.Count == 4 && Kasaba.OyunGift(p, 5).kind == "toy", "temalar bitti, sırada süper oyuncak");
            Assert.True(Kasaba.Build(p, "oyun", out _) && Kasaba.LastToy == "roket" && p.PlaySuper.Contains("roket"), "5. seviye: süper oyuncak");
            var q = new Profile { Coins = 500, PlayRounds = 100 }; foreach (var t in Catalog.PlayThemes) q.PlayThemes.Add(t.id); foreach (var t in Catalog.SuperToys) q.PlaySuper.Add(t.id);
            int before = q.Coins; Assert.True(Kasaba.Build(q, "oyun", out _) && Kasaba.LastCoins == Kasaba.GiftCoins && q.Coins == before - 40 + Kasaba.GiftCoins, "hediye kalmadıysa jeton");
            // şenlik: tekrarlanabilir harcama
            var f = new Profile { Coins = 130 };
            Assert.True(Bag.ThrowFestival(f) && Bag.ThrowFestival(f) && !Bag.ThrowFestival(f) && f.Festivals == 2 && f.Coins == 10, "şenlik 60 jeton, tekrarlanır");
            // süsler ve rozet albümü
            Assert.True(Bag.Decor.Length == 12 && Rozet.Ids.Length == 24 && Rozet.Ids.Distinct().Count() == 24 && Rozet.All.All(b => b.art == "kasaba/rozet_" + b.id), "12 süs, 24 rozet");
            var r = new Profile { ShopDay = 16, ShopMixed = 10, DesignsMade = 30, OrdersDone = 15, SoldTotal = 10, PlayRounds = 50, PlayTotal = 500 };
            var got = Rozet.Sync(r);
            foreach (var id in new[] { "gun5", "gun15", "karisim", "tasarimci", "tasarimci30", "siparis", "siparis15", "satici", "kupa", "kupa10", "yildiz500" }) Assert.True(got.Contains(id), "rozet " + id);
            Assert.True(!got.Contains("gun30") && !got.Contains("yildiz2000") && !got.Contains("koleksiyon1") && Rozet.Sync(r).Count == 0, "kazanılmayan verilmez; bir kez verilir");
            // yıldız basamakları ve Tam Fabrika'nın kozmetik ayrıcalığı
            var s = new Profile { PlayTotal = 790 };
            Assert.True(Bag.NextPaint(s).color == "pink" && Bag.NextPaint(s).need == 800 && Bag.NextPaint(s).from == 400 && Bag.AddPlay(s, 10) == "pink", "800 yıldız: pembe");
            s.PlayTotal = 3000; Assert.True(Bag.NextPaint(s).color == null && Bag.PaintOpen(s, "night"), "3000: hepsi açık");
            var full = new Profile { Full = true };
            Assert.True(Bag.NextPaint(full).color == "pink" && Bag.NextPaint(full).from == 0 && Bag.NextPaintNeed(full) == 800, "Tam Fabrika: sıradaki hedef pembe (0'dan)");
            Assert.True(Bag.PaintOpen(full, "gold") && Bag.PaintOpen(full, "silver") && !Bag.PaintOpen(full, "pink") && Bag.AddPlay(full, 200) == null, "Tam Fabrika: altın ve gümüş hemen açık, yeniden kutlanmaz");
            Assert.True(!Bag.PaintOpen(new Profile(), "gold"), "ücretsizde yıldızla açılır");
            // göç ve kayıt
            var m = new Profile { PlayBest = 77, PlayTotal = 12 }; m.Designs.Add(new Design { Sold = true }); m.Designs.Add(new Design());
            var mNow = new DateTime(2026, 12, 17, 9, 0, 0);
            m.WeekStat = Gift.WeekKey(mNow); m.WShop = 38; m.WBaskets = 22; m.WOrders = 1; m.WDays = 2;
            Assert.True(m.Migrate162(mNow) && m.PlayTotal == 77 && m.SoldTotal == 1 && !m.Migrate162(mNow), "eski rekor yıldıza taşınır; bir kez");
            Assert.True(Bag.Week(m, "shop", mNow) == 38 && Bag.Week(m, "baskets", mNow) == 22 && Bag.Week(m, "puzzles", mNow) == 1 && Bag.Week(m, "days", mNow) == 2, "ebeveyn özeti: haftanın eski sayaçları tek sayaca taşınır");
            Daily.OnShopToy(m, "red", mNow); Daily.OnBasket(m, mNow);
            Assert.True(Bag.Week(m, "shop", mNow) == 39 && Bag.Week(m, "baskets", mNow) == 23 && Bag.Week(m, "days", mNow) == 3, "yeni olaylar tek sayaca yazılır (yeni gün: +1 gün)");
            m.Festivals = 3; m.Town["dukkan"] = 5;
            var back = Profile.FromJson(MiniJson.Parse(MiniJson.Serialize(m.ToJson())) as Dictionary<string, object>);
            Assert.True(back.Festivals == 3 && back.SoldTotal == 1 && back.Town["dukkan"] == 5 && !back.Migrate162(mNow), "kayıt geri okunur");
            // usta işi: 7+ yaş, yardımsız, ilk denemede, 3 yıldız; bölüm başına bir kez
            var u = new Profile { KidAge = 8 }; var lr = new LevelResult { Stars = 3 };
            Assert.True(!u.ClaimMaster("k1_001", lr, 1, true) && !u.ClaimMaster("k1_001", lr, 2, false) && !new Profile { KidAge = 6 }.ClaimMaster("k1_001", lr, 1, false), "yardımla / ikinci denemede / 7 yaş altında yok");
            Assert.True(u.ClaimMaster("k1_001", lr, 1, false) && lr.MasterCoins == Profile.MasterCoins && u.Coins == Profile.MasterCoins && u.Mastered("k1_001") && !u.ClaimMaster("k1_001", new LevelResult { Stars = 3 }, 1, false), "usta işi bir kez ödüllenir");
            Assert.True(Sirada.Sell(m, 1) && m.SoldTotal == 2, "satış sayacı");
            // Vida'nın öneri havuzu: ilk öneri Next ile aynı, tekrar yok
            var o = new Profile { ShopDay = 4, Coins = 100 };
            var opts = Sirada.Options(o, new DateTime(2026, 12, 17));
            Assert.True(opts[0] == Sirada.Next(o, new DateTime(2026, 12, 17)) && opts.Distinct().Count() == opts.Count && opts.Count >= 4, "öneri havuzu");
        }

        [Test("LOC-03")]
        public static void KoddakiMetinAnahtarlariCevrili()
        {
            // 1.6.1'de isim penceresinde çevirisi olmayan "common.cancel" ekrana ham anahtar olarak çıktı.
            // Kodda Loc.T / Loc.F / Guide çağrılarındaki tam (birleştirilmemiş) anahtarların hepsi metin dosyasında olmalı.
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !Directory.Exists(System.IO.Path.Combine(dir.FullName, "Unity", "MinikFabrika", "Assets", "MinikFabrika", "Scripts"))) dir = dir.Parent;
            if (dir == null) return;   // kaynak ağacı yoksa atlanır
            var keys = (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText(D.Path("loc/tr.json")));
            var lit = new System.Text.RegularExpressions.Regex("(?<![+] )(?<![+])\"([a-z][a-z0-9_]*(?:\\.[a-z0-9_]+)+)\"(?!\\s*[+])");
            var missing = new SortedSet<string>();
            foreach (var f in Directory.GetFiles(System.IO.Path.Combine(dir.FullName, "Unity", "MinikFabrika", "Assets", "MinikFabrika"), "*.cs", SearchOption.AllDirectories))
                foreach (var line in File.ReadAllLines(f))
                {
                    if (!(line.Contains("Loc.T(") || line.Contains("Loc.F(") || line.Contains("Guide(") || line.Contains("Refuse("))) continue;
                    foreach (System.Text.RegularExpressions.Match m in lit.Matches(line))
                    {
                        var k = m.Groups[1].Value;
                        if (k.EndsWith(".json") || k.EndsWith(".png") || k.EndsWith(".ogg") || k.StartsWith("com.")) continue;
                        // metin değil, "bir kez söylendi" işareti olarak kullanılan anahtarlar
                        var before = line.Substring(0, m.Index);
                        if (before.EndsWith("Contains(") || before.EndsWith(".Add(") || before.EndsWith("Track(")) continue;
                        if (!keys.ContainsKey(k)) missing.Add(k + " (" + System.IO.Path.GetFileName(f) + ")");
                    }
                }
            Assert.True(missing.Count == 0, "çevirisi olmayan metin anahtarı: " + string.Join(", ", missing));
        }

        [Test("ORDER-02")]
        public static void PaketParcaliSiparis()
        {
            var p = new Profile { OrdersDone = 2 }; var r = new Random(3);
            Assert.True(Tasarim.MaybeNewOrder(p, 3, "ayi", r) && Tasarim.OrderPack(p) == "dino" && Tasarim.OrderPossible(p), "3. sipariş: denenmemiş ilk paketten parça");
            var o = Tasarim.Order(p).Value;
            Assert.True(!Tasarim.PartOpen(p, o.part), "deneme başlamadan parça kapalı");
            Assert.True(Bag.StartTrial(p, "dino") && Tasarim.PartOpen(p, o.part), "deneme: parça açılır");
            var d = new Design { Color = o.color }; d.Parts.Add(new DesignPart { K = o.part });
            Assert.True(Tasarim.Deliver(p, d) && p.OrdersDone == 3 && Tasarim.Order(p) == null, "teslim edilir");
            Bag.EndTrial(p);
            // deneme başka oyuncağa harcandıysa sipariş düşer
            var q = new Profile { OrdersDone = 2 };
            Assert.True(Tasarim.MaybeNewOrder(q, 3, "ayi", new Random(3)), "paket siparişi");
            Bag.StartTrial(q, "dino"); Bag.EndTrial(q);
            Assert.True(!Tasarim.OrderPossible(q) && Tasarim.DropImpossibleOrder(q) && Tasarim.Order(q) == null, "yapılamayan sipariş düşer");
            Assert.True(Tasarim.MaybeNewOrder(q, 4, "ayi", new Random(3)) && Tasarim.OrderPack(q) == "uzay", "sıradaki paket");
            // yapılmayan paket siparişi 3 gün sonra normal siparişe döner; aynı paket bir daha istenmez
            Assert.True(!Tasarim.MaybeNewOrder(q, 6, "ayi", new Random(3)) && Tasarim.OrderPack(q) == "uzay", "2 gün: hâlâ bekliyor");
            Assert.True(Tasarim.MaybeNewOrder(q, 7, "ayi", new Random(3)) && Tasarim.OrderPack(q) == "masal", "3 gün geçti: sıradaki paket (uzay bir daha istenmez)");
            var back = Profile.FromJson(MiniJson.Parse(MiniJson.Serialize(q.ToJson())) as Dictionary<string, object>);
            Assert.True(Tasarim.Order(back) != null && Tasarim.OrderDay(back) == 7, "sipariş günü kayıttan okunur");
            // tüm paketler denendiyse ya da alındıysa normal sipariş
            var z = new Profile { OrdersDone = 2 }; foreach (var pk in Tasarim.Packs) z.Trials.Add(pk.id);
            Assert.True(Tasarim.MaybeNewOrder(z, 3, "ayi", new Random(3)) && Tasarim.OrderPack(z) == null, "paket kalmadıysa normal sipariş");
        }

        [Test("TRIAL-01")]
        public static void TadimlikTekTasarim()
        {
            var p = new Profile(); var pk = Tasarim.Packs[0];
            Assert.True(Bag.StartTrial(p, pk.id), "ilk deneme başlar");
            var d = new Design { Body = pk.body }; d.Parts.Add(new DesignPart { K = pk.parts[0] }); d.Parts.Add(new DesignPart { K = "goz" });
            Assert.True(!Tasarim.Sanitize(p, d), "deneme sürerken dokunulmaz");
            Bag.EndTrial(p);
            Assert.True(Tasarim.Sanitize(p, d) && d.Body == "top" && d.Parts.Count == 1, "deneme bitince paket gövdesi ve parçası çıkar");
            Assert.True(!Bag.CanTry(p, pk.id) && !Tasarim.BodyOpen(p, pk.body), "ikinci deneme yok, gövde kilitli");
        }

        [Test("NAME-01")]
        public static void KendiIsmi()
        {
            Assert.True(Tasarim.CleanName("  Pamuk  ") == "Pamuk" && Tasarim.CleanName("Süper😀Robot!!") == "SüperRobot", "temizlenir");
            Assert.True(Tasarim.CleanName("1234") == "" && Tasarim.CleanName("") == "" && Tasarim.CleanName("AbcdefghijklmnopQ").Length == 12, "sınırlar");
            var d = new Design { Custom = "Pamuk" }; var q = Design.FromJson(d.ToJson());
            Assert.True(q.Custom == "Pamuk" && d.Clone().Custom == "Pamuk", "kayıt");
        }

        [Test("ADS-02")]
        public static void GecisReklami_Siklik()
        {
            var day1 = new DateTime(2026, 12, 14, 10, 0, 0);
            var p = new Profile { ShopDay = 1 }; AdRewards.Seen(p, day1);
            Assert.True(!AdRewards.InterAllowed(p, day1, 200), "yeni oyuncu: ilk 5 dakika reklam yok");
            Assert.True(AdRewards.InterAllowed(p, day1, 301), "5 dakikadan sonra izinli");
            p.ShopDay = 3;
            Assert.True(!AdRewards.InterAllowed(p, day1, AdRewards.InterGapSec - 1) && AdRewards.InterAllowed(p, day1, AdRewards.InterGapSec + 1), "iki reklam arası en az 4 dakika");
            Assert.True(AdRewards.InterGapSec >= 240 && !AdRewards.InterAllowed(p, day1, 280, true) && AdRewards.InterAllowed(p, day1, 301, true), "her oturumun ilk 5 dakikası reklamsız");
            Assert.True(!GameConfig.Default.InterOn, "1.6.6: ara reklam varsayılan kapalı");
            var rc2 = GameConfig.Default; rc2.Apply("{\"inter_on\":1}"); Assert.True(rc2.InterOn, "uzaktan açılabilir");
            var rc = GameConfig.Default; rc.Apply("{\"ad_gap_sec\":60}"); Assert.True(AdRewards.InterGapSec >= 240, "uzaktan ayar 4 dakikanın altına inemez"); AdRewards.InterGapSec = 240;
            p.KidAge = 5; for (int i = 0; i < 3; i++) AdRewards.CountInter(p, day1);
            Assert.True(!AdRewards.InterAllowed(p, day1, 9999), "7 yaş altı günde en çok 3");
            p.KidAge = 8; Assert.True(AdRewards.InterAllowed(p, day1, 9999), "büyük çocuk: 5'e kadar");
            AdRewards.CountInter(p, day1); AdRewards.CountInter(p, day1);
            Assert.True(!AdRewards.InterAllowed(p, day1, 9999), "büyük çocuk: günde en çok 5");
            Assert.True(AdRewards.InterPlace("day_end") && AdRewards.InterPlace("level_next") && !AdRewards.InterPlace("after_sale") && !AdRewards.InterPlace("atelier_new"), "yalnız doğal molalar");
            Assert.True(!AdRewards.RewardedAllowed(new Profile { KidAge = 6 }) && AdRewards.RewardedAllowed(new Profile { KidAge = 7 }) && AdRewards.RewardedAllowed(new Profile()), "7 yaş altına ödüllü reklam yok");
            var cfg = GameConfig.Default;
            Assert.True(!cfg.AdsLiveFor("1.6.2"), "anahtar yokken test reklamı");
            cfg.Apply("{\"ads_live_upto\":\"1.6.2\"}");
            Assert.True(cfg.AdsLiveFor("1.6.2") && cfg.AdsLiveFor("1.6.1") && !cfg.AdsLiveFor("1.6.3") && !cfg.AdsForcedOff, "canlı reklam yalnız mağazadaki sürüme kadar");
            cfg.Apply("{\"ads_live_upto\":\"off\"}");
            Assert.True(cfg.AdsForcedOff && !cfg.AdsLiveFor("1.0.0"), "uzaktan kapatma anahtarı");
            Assert.True(AdRewards.InterAllowed(p, day1.AddDays(1), 9999) && p.InterToday == 0, "ertesi gün sayaç sıfırlanır");
        }

        [Test("ADS-01")]
        public static void OdulluReklam_Sinirlar()
        {
            var p = new Profile { ShopDay = 2 }; var now = new DateTime(2026, 12, 14, 10, 0, 0);
            Assert.True(!AdRewards.CanTopUp(p, now) && !AdRewards.WeekOpen(p, now), "ilk günlerde ödüllü reklam yok");
            p.ShopDay = 3;
            for (int i = 0; i < 3; i++) Assert.True(AdRewards.TopUp(p, now), "jeton desteği");
            Assert.True(!AdRewards.TopUp(p, now) && p.Coins == 45, "günde en çok 3 destek");
            Assert.True(!AdRewards.WeekAd(p, now) && AdRewards.WeekAd(p, now) && p.Designs.Count == 1 && p.Designs[0].Fav, "2 reklam: haftanın oyuncağı vitrine");
            Assert.True(!AdRewards.CanWeekAd(p, now), "haftada bir");
            Assert.True(p.AdsToday == 5 && !AdRewards.CanTopUp(p, now.AddHours(1)), "günde en çok 5");
            Assert.True(AdRewards.CanTopUp(p, now.AddDays(1)), "ertesi gün sıfırlanır");
            Assert.True(AdRewards.Weekly(now).Name == AdRewards.Weekly(now.AddDays(1)).Name, "haftanın oyuncağı hafta boyunca aynı");
            var back = Profile.FromJson(MiniJson.Parse(MiniJson.Serialize(p.ToJson())) as Dictionary<string, object>);
            Assert.True(back.WeekClaimed && back.AdWeek == p.AdWeek, "sayaçlar kayıttan okunur");
        }

        [Test("NEXT-01")]
        public static void SiradakiAdim_DonguyuIzler()
        {
            var p = new Profile { ShopDay = 2 }; var now = new DateTime(2026, 12, 14, 10, 0, 0);
            Assert.True(Sirada.Next(p, now) == "shop", "bugün dükkân açılmadıysa dükkân");
            Season.OnDayDone(p, 2, now);
            Assert.True(Sirada.Next(p, now) == "atelier", "tasarım yoksa atölye");
            p.Designs.Add(new Design());
            Assert.True(Sirada.Next(p, now) == "sell", "satılmamış tasarım: dükkânda sat");
            Assert.True(Sirada.Sell(p, 0) && p.Coins == Sirada.SellCoins && !Sirada.Sell(p, 0), "bir kez satılır");
            Assert.True(Sirada.Next(p, now) == "vitrin", "vitrinde yer var: vitrine koy");
            p.DesignOrder = "ayi|red|kanat";
            Assert.True(Sirada.Next(p, now) == "order", "sipariş öncelikli");
            p.PlayRounds = 3; p.Coins = 100;
            Assert.True(Sirada.Next(p, now) == "build", "bina hazırsa önce büyüt");
            var back = Profile.FromJson(MiniJson.Parse(MiniJson.Serialize(p.ToJson())) as Dictionary<string, object>);
            Assert.True(back.Designs[0].Sold, "satıldı bilgisi kayıtlı");
        }

        [Test("GIFT-01")]
        public static void HediyeKutusu_HaftalikBedava_JetonlaTekrarsiz()
        {
            var p = new Profile { Coins = 0 };
            var mon = new DateTime(2026, 12, 7); var rng = new Random(3);
            int pool0 = Gift.Pool(p).Count;
            Assert.Equal(Dukkan.Upgrades.Length + Catalog.PlayThemes.Length - 1, pool0, "havuz: şapka/süs + oda dışı temalar");
            Assert.True(Gift.FreeReady(p, mon), "haftanın ilk kutusu bedava");
            var a = Gift.Open(p, mon, rng);
            Assert.True(a != null && p.Coins == 0 && !Gift.FreeReady(p, mon.AddDays(3)), "aynı hafta ikinci bedava yok");
            Assert.True(Gift.Open(p, mon.AddDays(3), rng) == null, "jeton yoksa açılmaz");
            p.Coins = Gift.Cost * 20;
            var seen = new HashSet<string> { a };
            string g;
            while ((g = Gift.Open(p, mon.AddDays(3), rng)) != null) Assert.True(seen.Add(g), "tekrar çıkmaz: " + g);
            Assert.Equal(pool0, seen.Count, "koleksiyon tamamlanır");
            Assert.True(Gift.Pool(p).Count == 0 && !Gift.FreeReady(p, mon.AddDays(8)), "koleksiyon bitince kutu kapanır");
            Assert.True(Gift.WeekKey(mon) != Gift.WeekKey(mon.AddDays(7)), "yeni hafta");
        }

        [Test("DUK-04")]
        public static void BuyukSiparis_FabrikaKolisi_YildizKapisi_Temalar()
        {
            Dukkan.Tier = 1;
            Assert.False(Dukkan.IsBig(3, 4)); Assert.True(Dukkan.IsBig(4, 4)); Assert.False(Dukkan.IsBig(4, 3)); Assert.True(Dukkan.IsBig(7, 4));
            var big = Dukkan.Order(4, 4);
            Assert.Equal(3, big.Count, "büyük sipariş 3 oyuncak"); Assert.Equal(3, big.Distinct().Count());
            Assert.False(Dukkan.Hurry(4, 4), "büyük müşteri acele etmez");
            Dukkan.Tier = 0; Assert.Equal(2, Dukkan.Order(6, 4).Count, "5–6 yaş: 2 oyuncak"); Dukkan.Tier = 1;
            // fabrika kolisi: ilk bitirişte renkli çıktı koliye; tekrar bitirince eklenmez; renksiz giremez
            Assert.True(Dukkan.CrateOk("top_red")); Assert.False(Dukkan.CrateOk("blok_none")); Assert.False(Dukkan.CrateOk("govde_red"));
            var p = new Profile();
            var lv = D.L("k2_001");
            var r = p.Complete(lv, lv.Par, 1, GameConfig.Default);
            Assert.True(r.CrateToys.Count > 0, "koliye oyuncak geldi");
            int c1 = p.CrateCount;
            p.Complete(lv, lv.Par, 1, GameConfig.Default);
            Assert.Equal(c1, p.CrateCount, "tekrar bitirişte gelmez");
            var key = r.CrateToys[0];
            Assert.True(p.TakeFromCrate(key)); Assert.Equal(c1 - 1, p.CrateCount);
            var q = Profile.FromJson(p.ToJson()); Assert.Equal(p.CrateCount, q.CrateCount);
            // yıldız kapısı
            var g = new Profile();
            Assert.Equal(24, Catalog.StarGoal(2)); Assert.False(g.StarGateReady(2));
            for (int n = 21; n <= 28; n++) g.P(Profile.LevelId(n)).Stars = 3;
            Assert.True(g.StarGateReady(2)); int coins = g.Coins;
            Assert.True(g.ClaimStarGate(2)); Assert.Equal(coins + Catalog.StarGateCoins, g.Coins); Assert.False(g.ClaimStarGate(2), "bir kez");
            Assert.True(Profile.FromJson(g.ToJson()).StarGates.Contains(2));
            // temalar
            var t = new Profile { Coins = 50 };
            Assert.False(t.BuyTheme("deniz"), "yetmez"); Assert.True(t.BuyTheme("orman")); Assert.Equal(10, t.Coins); Assert.Equal("orman", t.PlayTheme);
            Assert.True(t.BuyTheme("oda")); Assert.Equal("oda", t.PlayTheme); Assert.True(t.BuyTheme("orman")); Assert.Equal(10, t.Coins, "sahip olunan bedava");
            var tt = Profile.FromJson(t.ToJson()); Assert.Equal("orman", tt.PlayTheme); Assert.True(tt.PlayThemes.Contains("orman"));
        }

        [Test("KAT-03")]
        public static void Kat3_KopruBolumleri()
        {
            for (int n = 33; n <= 44; n++)
            {
                var lv = D.L(Profile.LevelId(n));
                Assert.True(lv.Par > 0, lv.Id);
            }
            Assert.Equal("bridge", Catalog.NewElementIntro[33]);
            Assert.Equal(24, Catalog.StarGoal(3));
        }
    }
}

namespace MinikFabrika.Core.Tests
{
    public static class RateAskTests
    {
        private static Profile P(int orders, string first) { var p = new Profile(); p.OrdersDone = orders; p.FirstSeen = first; return p; }

        [Test("RATE-01")]
        public static void YeniOyuncuyaSorulmaz()
        {
            var now = new DateTime(2026, 12, 20);
            Assert.False(RateAsk.Should(P(50, "2026-12-19"), now), "1 gün");
            Assert.False(RateAsk.Should(P(3, "2026-12-01"), now), "az başarı");
            Assert.False(RateAsk.Should(P(50, ""), now), "ilk gün bilinmiyor");
            Assert.True(RateAsk.Should(P(12, "2026-12-18"), now), "2 gün + 12 başarı");
        }

        [Test("RATE-02")]
        public static void EnFazlaIkiKez_OtuzGunAra_PuanlayanaBirDahaYok()
        {
            var now = new DateTime(2026, 12, 20); var p = P(20, "2026-12-01");
            RateAsk.Asked(p, now);
            Assert.False(RateAsk.Should(p, now.AddDays(29)), "30 gün dolmadı");
            Assert.True(RateAsk.Should(p, now.AddDays(30)), "30 gün doldu");
            RateAsk.Asked(p, now.AddDays(30));
            Assert.False(RateAsk.Should(p, now.AddDays(90)), "2 kez soruldu");
            var q = P(20, "2026-12-01"); RateAsk.Done(q);
            Assert.False(RateAsk.Should(q, now), "puanladı");
            var r = Profile.FromJson(q.ToJson()); Assert.True(r.RateDone, "kayıt");
            RateAsk.Asked(p, now); var s = Profile.FromJson(p.ToJson()); Assert.Equal(3, s.RateAsks, "sayaç kayıt");
        }
    }
}


namespace MinikFabrika.Core.Tests
{
    public static class CanliTests
    {
        [Test("WHOLE-04")]
        public static void FikirYarim_SusBonusu_HaftalikOzet()
        {
            var p = new Profile(); var now = new DateTime(2026, 12, 21, 10, 0, 0);
            var idea = Tasarim.Idea(p, now);
            var d = new Design { Body = idea.body, Color = idea.color };   // parça eksik: 3'te 2
            Assert.Equal(2, Tasarim.IdeaScore(d, idea), "3'te 2");
            int c0 = p.Coins; Assert.Equal(Tasarim.IdeaCoins / 2, Tasarim.IdeaHalf(p, d, now), "yarım ödül"); Assert.Equal(c0 + Tasarim.IdeaCoins / 2, p.Coins, "jeton");
            Assert.Equal(0, Tasarim.IdeaHalf(p, d, now), "günde bir kez");
            var far = new Design { Body = idea.body == "top" ? "blok" : "top", Color = idea.color == "red" ? "blue" : "red" };
            Assert.Equal(0, Tasarim.IdeaHalf(new Profile(), far, now), "uzak tasarıma yok");
            var q = new Profile(); q.SeenIntros.Add("atl2.idea:" + now.ToString("yyyy-MM-dd"));
            Assert.Equal(0, Tasarim.IdeaHalf(q, d, now), "tam ödül alındıysa yarım yok");
            var r = new Profile(); Assert.Equal(0, r.DecorBonus(1), "süs yok");
            for (int s2 = 0; s2 < 3; s2++) r.Decor[s2] = "x"; Assert.Equal(1, r.DecorBonus(1), "3 süs +1"); Assert.Equal(0, r.DecorBonus(2), "başka kat");
            Assert.Equal(0, Dukkan.DecorBonus(r), "dükkân süsü yok"); r.ShopOwned.Add(Dukkan.Upgrades[0].id); Assert.Equal(2, Dukkan.DecorBonus(r), "dükkân süsü +2");
            var w = new Profile { DesignsMade = 4 }; w.Happy["kedi"] = 7;
            var plan = Reminders.Plan(w, 1, new DateTime(2026, 12, 23, 9, 0, 0));
            var wk = plan.Where(n => n.Key == "push.week").ToList();
            Assert.True(wk.Count == 1 && wk[0].At.DayOfWeek == DayOfWeek.Sunday && wk[0].N1 == 4 && wk[0].N2 == 7, "pazar akşamı tek haftalık özet");
            Assert.Equal(0, Reminders.Plan(w, 0, DateTime.Now).Count, "kapalıyken yok");
        }

        [Test("WHOLE-01")]
        public static void KendiOyuncagi_DukkandaIstenir()
        {
            var p = new Profile();
            Assert.Equal(-1, ShopDesign.Wanted(p, 3, 2), "stok yokken istenmez");
            p.Designs.Add(new Design { Body = "blok", Color = "blue", Sold = true });
            p.Designs.Add(new Design { Body = "top", Color = "red" });
            Assert.Equal(-1, ShopDesign.Wanted(p, 1, 2), "ilk gün istenmez");
            Assert.Equal(0, ShopDesign.Wanted(p, 3, 2), "3. müşteri satılan oyuncağı ister");
            Assert.Equal(-1, ShopDesign.Wanted(p, 3, 4), "tek oyuncakta 5. müşteri istemez");
            Assert.Equal(-1, ShopDesign.Wanted(p, 3, 1), "diğer müşteriler normal");
            for (int i = 0; i < 3; i++) p.Designs.Add(new Design { Sold = true, Color = "green" });
            Assert.True(ShopDesign.Wanted(p, 5, 4) >= 0 && ShopDesign.Wanted(p, 5, 4) != ShopDesign.Wanted(p, 5, 2), "3+ oyuncakta iki farklı istek");
            for (int d = 2; d < 40; d++) for (int i = 0; i < Dukkan.CustomersPerDay; i++) { int w = ShopDesign.Wanted(p, d, i); Assert.True(w < 0 || p.Designs[w].Sold, "yalnız satılan oyuncak"); if (Dukkan.IsBig(d, i)) Assert.Equal(-1, w, "büyük sipariş bozulmaz"); }
        }

        [Test("WHOLE-02")]
        public static void GunOlayi_Album_Tema()
        {
            Assert.True(DayEvent.Of(1) == "" && DayEvent.Of(2) == "" && DayEvent.Of(3) != "" && DayEvent.Of(4) == "", "her 3. gün");
            Assert.True(DayEvent.Of(10) == "" || !Season.Finale(10), "final gününe karışmaz");
            Assert.True(DayEvent.Of(3) != DayEvent.Of(6) && DayEvent.Of(6) != DayEvent.Of(9), "olaylar döner");
            Assert.True(DayEvent.PerCustomer("yagmur", false) == 2 && DayEvent.PerCustomer("yildiz", true) == 3 && DayEvent.PerCustomer("yildiz", false) == 0 && DayEvent.DayBonus("parti") == 15, "ödüller");
            var p = new Profile();
            for (int i = 0; i < 5; i++) Album.Add(p, "kedi");
            var cl = Album.Claimable(p); Assert.True(cl.Count == 1 && cl[0].animal == "kedi" && cl[0].step == 0, "5 mutlu kedi: ilk ödül");
            int c0 = p.Coins; Assert.Equal(10, Album.Claim(p, "kedi", 0), "ödül"); Assert.Equal(c0 + 10, p.Coins, "jeton");
            Assert.Equal(0, Album.Claim(p, "kedi", 0), "iki kez alınmaz"); Assert.Equal(0, Album.Claim(p, "kedi", 1), "15'e ulaşmadan yok");
            var q = Profile.FromJson(p.ToJson()); Assert.True(Album.Count(q, "kedi") == 5 && q.AlbumGot.Contains("kedi:0"), "kayıt");
            var now = new DateTime(2026, 12, 21);
            var d = new Design { Color = WeekTheme.ColorOf(now) };
            Assert.Equal(WeekTheme.Coins, WeekTheme.OnDesign(p, d, now), "haftanın rengi +15"); Assert.Equal(0, WeekTheme.OnDesign(p, d, now), "haftada bir");
            Assert.True(WeekTheme.Of(now) != WeekTheme.Of(now.AddDays(7)), "tema haftaya göre değişir");
        }

        [Test("WHOLE-03")]
        public static void JetonPaketi_TekKezVerilir()
        {
            var p = new Profile();
            Assert.True(CoinPacks.Grant(p, "minikfabrika.coins.s", "tx1") && p.Coins == 150, "küçük paket");
            Assert.True(!CoinPacks.Grant(p, "minikfabrika.coins.s", "tx1") && p.Coins == 150, "aynı işlem iki kez verilmez");
            Assert.True(CoinPacks.Grant(p, "minikfabrika.coins.l", "tx2") && p.Coins == 1150 && p.CoinsBought == 1150, "büyük paket");
            Assert.True(!CoinPacks.Grant(p, "minikfabrika.full", "tx3"), "başka ürün jeton değil");
            var q = Profile.FromJson(p.ToJson()); Assert.True(q.CoinTx.Contains("tx1") && q.CoinsBought == 1150, "kayıt");
            Assert.True(CoinWays.For(p).Count >= 3, "jeton yetmezse en az 3 yol");
            var d = new Design { Pat = "nokta", Mot = "zipla" }; var e = Design.FromJson(d.ToJson()); Assert.True(e.Pat == "nokta" && e.Mot == "zipla" && d.Clone().Pat == "nokta", "desen ve hareket kaydı");
        }
    }
}
