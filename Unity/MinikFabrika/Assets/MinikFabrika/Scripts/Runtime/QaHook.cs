#if MF_QA
using System;
using System.Linq;
using MinikFabrika.Core;
using UnityEngine;

namespace MinikFabrika.Game
{
    /// <summary>
    /// Yalnız test APK'sında (MF_QA; mağaza build'lerinde derlenmez). Emülatör testi:
    ///   adb shell am start -n PKG/ACT --es qa "reset;age=7;done=3;draft=solution:4;screen=plan:4"
    /// Komutlar ; ile: reset | age=N | intro | done=N (1..N üç yıldızla) | coins=N | seen=all |
    ///   draft=solution:N | draft=wrong:N | break | screen=door|age|factory|plan:N|newel:N|shelf|settings|parent|break|result:N
    /// </summary>
    public static class QaHook
    {
        public static string Read()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var act = up.GetStatic<AndroidJavaObject>("currentActivity");
                using var intent = act.Call<AndroidJavaObject>("getIntent");
                var qa = intent.Call<string>("getStringExtra", "qa");
                intent.Call("removeExtra", "qa");
                return qa;
            }
            catch (Exception e) { Debug.LogWarning("[QA] " + e.Message); return null; }
#else
            return Environment.GetEnvironmentVariable("MF_QA");
#endif
        }

        /// <summary>Profili hazırlar; gösterilecek ekranı döndürür (null: normal akış).</summary>
        public static string Apply(App app, string qa)
        {
            string screen = null;
            foreach (var raw in qa.Split(';'))
            {
                var cmd = raw.Trim(); if (cmd.Length == 0) continue;
                var kv = cmd.Split(new[] { '=' }, 2);
                var k = kv[0]; var v = kv.Length > 1 ? kv[1] : "";
                var p = app.Profile;
                switch (k)
                {
                    case "reset": app.Store.DeleteAll(); app.ResetProfile(); break;
                    case "age": p.Age = Ages.FromAge(int.Parse(v)); p.KidAge = int.Parse(v); p.IntroSeen = true; break;
                    case "intro": p.IntroSeen = true; break;
                    case "lang": p.Settings.Lang = v; Loc.Load(v); Speech.SetLang(v); break;
                    case "coins": p.Coins = int.Parse(v); break;
                    case "seen": foreach (var e in Catalog.NewElementIntro.Values) p.SeenIntros.Add(e); break;
                    case "done":
                        for (int n = 1; n <= int.Parse(v); n++)
                        {
                            var lv = app.Level(n);
                            if (lv == null) continue;
                            p.RecordRun(lv.Id, true);
                            p.Complete(lv, lv.Par, 1, app.Config);
                            if (Catalog.NewElementIntro.TryGetValue(n, out var el)) p.SeenIntros.Add(el);
                        }
                        break;
                    case "draft":
                    {
                        var parts = v.Split(':');
                        var lv = app.Level(int.Parse(parts[1]));
                        if (parts[0] == "surprise") lv = Core.Surprise.Build(lv);
                        var cells = lv.StartSolution.Concat(lv.Solution).Select(c => c.Clone()).ToList();
                        if (parts[0] == "wrong" && cells.Count > 0) cells[cells.Count - 1].RotateCw();
                        p.P(lv.Id).Draft = cells;
                        break;
                    }
                    case "rateready": p.OrdersDone = 20; p.FirstSeen = DateTime.Now.AddDays(-5).ToString("yyyy-MM-dd"); p.RateAsks = 0; p.RateLast = ""; p.RateDone = false; break;
                    case "caldone": p.CalLast = DateTime.Now.ToString("yyyy-MM-dd"); break;
                    case "wsjunk": PlanScreen.QaJunk = int.Parse(v); break;
                    case "fails": { var ab = v.Split(':'); p.P(app.Level(int.Parse(ab[0])).Id).FailedRunsSinceWin = int.Parse(ab[1]); break; }
                    case "junk":
                    {
                        // takılma testi: tüm bantlar çözüm dışı karelerde (Bölüm 8 videosundaki durum)
                        var lv = app.Level(int.Parse(v));
                        int belts = lv.Inventory.TryGetValue(CellType.Belt, out var nb) ? nb : 0;
                        var junk = new System.Collections.Generic.List<Cell>();
                        for (int y = lv.H - 1; y >= 0 && junk.Count < belts; y--)
                            for (int x = 0; x < lv.W && junk.Count < belts; x++)
                            {
                                var pp = new Pos(x, y);
                                if (lv.FixedAt(pp) != null || lv.Solution.Concat(lv.StartSolution).Any(c => c.P == pp) || lv.Prefill.Contains(pp)) continue;
                                junk.Add(Cell.Belt(x, y, 'E'));
                            }
                        p.P(lv.Id).Draft = junk;
                        break;
                    }
                    case "break": p.Settings.BreakEnabled = true; p.Settings.BreakMinutes = 10; BreakRules.StartRest(p, app.Config, App.Now); break;
                    case "full": p.Full = v == "1"; break;
                    case "shopday": p.ShopDay = int.Parse(v); p.ShopServed = 0; p.ShopPerfect = 0; break;
                    case "shopserved": p.ShopServed = int.Parse(v); p.ShopPerfect = int.Parse(v); break;
                    case "playtotal": p.PlayTotal = int.Parse(v); break;
                    case "towndecor": foreach (var d in v.Split(',')) p.TownDecor.Add(d); break;
                    case "thanks": p.Thanks.Add(v); break;
                    case "week": { Bag.Count(p, "designs", 6, DateTime.Now); Bag.Count(p, "orders", 2, DateTime.Now); Bag.Count(p, "puzzles", 9, DateTime.Now); Bag.Count(p, "sales", 4, DateTime.Now); Bag.Count(p, "sec", 2460, DateTime.Now); break; }
                    case "shoptoys": foreach (var t in v.Split(',')) p.ShopToys.Add(t); break;
                    case "shopdone": p.ShopDaysDate = DateTime.Now.ToString("yyyy-MM-dd"); p.ShopDaysToday = int.Parse(v); break;
                    case "hurry": ShopScreen.QaHurry = v == "1"; break;
                    case "pin": p.ParentPin = ParentPinGate.Hash(v, p.InstallId); break;
                    case "mixed": p.ShopMixed = int.Parse(v); break;
                    case "shopowned": foreach (var t in v.Split(',')) p.ShopOwned.Add(t); break;
                    case "playrounds": p.PlayRounds = int.Parse(v); break;
                    case "town": foreach (var tp in v.Split(',')) { var tkv = tp.Split(':'); if (tkv.Length == 2) p.Town[tkv[0]] = int.Parse(tkv[1]); } break;
                    case "designs":
                        {
                            var rnd = new System.Random(7); p.Designs.Clear();
                            for (int di = 0; di < int.Parse(v); di++) { var dz = Tasarim.Surprise(p, rnd); dz.Day = "2026-12-01"; p.Designs.Add(dz); }
                            p.DesignsMade = p.Designs.Count; break;
                        }
                    case "order": p.DesignOrder = v.Replace('/', '|'); break;
                    case "noremind": p.Settings.Remind = 0; break;
                    case "packs": foreach (var pk in v.Split(',')) Tasarim.GrantPack(p, pk); break;
                    case "favs": for (int fi = 0; fi < p.Designs.Count; fi++) p.Designs[fi].Fav = fi < int.Parse(v); break;
                    case "super": foreach (var t in v.Split(',')) p.PlaySuper.Add(t); break;
                    case "wsstage": p.WorkshopStage = int.Parse(v); break;
                    case "ws": { var ab = v.Split(','); p.WorkshopA = ab[0]; p.WorkshopB = ab.Length > 1 ? ab[1] : ""; break; }
                    case "wsdraft":
                        p.P(Atolye.Id).Draft = new System.Collections.Generic.List<Cell> { Cell.Belt(1, 1, 'E'), Atolye.NewMachine(CellType.Cutter, 2, 1, 'E'),
                            Atolye.NewMachine(CellType.Painter, 3, 1, 'E'), Cell.Corner(4, 1, 'W', 'S'), Cell.Belt(4, 2, 'E') };
                        break;
                    case "floor": p.Floor = int.Parse(v); break;
                    case "giftweek": p.GiftWeek = v; break;
                    case "kidage": p.KidAge = int.Parse(v); break;
                    case "ownname": NameInput.QaName = v; break;
                    // 1.6.2
                    case "badge": foreach (var bid in v.Split(',')) p.Badges.Add(bid); break;
                    case "sold": p.SoldTotal = int.Parse(v); break;
                    case "cups": p.PlayRounds = int.Parse(v) * Catalog.RoundsPerCup - 1; break;   // bir tur sonra yeni kupa
                    case "trial": Bag.StartTrial(p, v); break;
                    case "wish": p.Wishes.Add(v); break;
                    case "master": p.SeenIntros.Add("master:" + app.Level(int.Parse(v)).Id); break;
                    case "weekall": { foreach (var wk in new[] { "days", "shop", "baskets", "puzzles", "designs", "orders", "sales" }) Bag.Count(p, wk, 3, DateTime.Now); Bag.Count(p, "sec", 1500, DateTime.Now); break; }
                    case "shopgrow": ShopScreen.ShowGrow = true; break;
                    case "toast": _toast = true; break;   // ekran açıldıktan sonra örnek bildirim şeridi (yerini denetlemek için)
                    case "adgap": AdRewards.InterGapSec = int.Parse(v); AdRewards.InterFirstSec = int.Parse(v); break;
                    case "minver": app.ApplyRemote("{\"min_supported_version\":\"" + v + "\"}"); break;
                    case "recver": app.ApplyRemote("{\"recommended_version\":\"" + v + "\"}"); break;
                    case "theme": p.PlayThemes.Add(v); p.PlayTheme = v; break;
                    case "screen": screen = v; break;
                    case "soldall": foreach (var sd in p.Designs) sd.Sold = true; break;
                    case "happy": { var hk = v.Split(':'); p.Happy[hk[0]] = int.Parse(hk[1]); break; }
                    case "decorn": for (int di2 = 0; di2 < int.Parse(v); di2++) p.Decor[Profile.SlotKey(1, Catalog.Slots[di2].Number)] = Catalog.ItemsFor(Catalog.Slots[di2].Type).First().Key; break;
                }
            }
            app.Save();
            Debug.Log("[QA] uygulandı: " + qa);
            return screen;
        }

        private static bool _toast;

        public static void Show(App app, string screen)
        {
            ShowScreen(app, screen);
            if (_toast)
            {
                _toast = false;
                Fx.To(app, 0.01f, Ease.Linear, _ => { }, () => app.Nav.Toast("Örnek bildirim şeridi: düğmeleri ve oyuncağı kapatmamalı", 25f), 1.5f, "qatoast");
            }
        }

        private static void ShowScreen(App app, string screen)
        {
            var parts = screen.Split(':');
            int n = parts.Length > 1 ? int.Parse(parts[1]) : 1;
            switch (parts[0])
            {
                case "door": app.Nav.Show(new DoorScreen()); break;
                case "age": app.Nav.Show(new AgeScreen(false)); break;
                case "plan": app.Nav.Show(new PlanScreen(n)); break;
                case "newel": app.Nav.Show(new NewElementScreen(n, Catalog.NewElementIntro[n])); break;
                case "shelf": app.Nav.Show(new ShelfScreen()); break;
                case "settings": app.Nav.Show(new SettingsScreen()); break;
                case "break": app.Nav.Show(new BreakScreen()); break;
                case "factory": app.Nav.Show(new FactoryScreen()); break;
                case "shop": app.Nav.Show(new ShopScreen()); break;
                case "decor": { var h = new HomeScreen(); app.Nav.Show(h); h.QaDecor(); break; }
                case "dayend": { var ss = new ShopScreen(); app.Nav.Show(ss); ss.QaDayEnd(); break; }
                case "home": app.Nav.Show(new HomeScreen()); break;
                case "gohome": app.GoHome(); break;
                case "offer": app.Nav.Show(new HomeScreen()); Offer.Open(app); break;
                case "remind": app.Nav.Show(new HomeScreen()); Notify.Choose(app); break;
                case "calendar": app.Nav.Show(new HomeScreen()); DailyUi.Calendar(app); break;
                case "tasks": app.Nav.Show(new HomeScreen()); DailyUi.Tasks(app); break;
                case "pushask": app.Nav.Show(new HomeScreen()); Notify.MaybeAsk(app); break;
                case "gift": app.Nav.Show(new HomeScreen()); GiftBox.Open(app); break;
                case "updatehard": app.Nav.Show(new UpdateRequiredScreen()); break;
                case "gate": app.Nav.Show(new HomeScreen()); ParentGateModal.Open(app, () => app.Nav.Show(new ParentScreen())); break;
                case "parentscreen": app.Nav.Show(new ParentScreen()); break;
                case "reviewtest": StoreReview.QaLaunch(); break;
                case "playroom":
                    app.Nav.Show(new PlayroomScreen());
                    // test: 5 sn sonra her oyuncağın durumu logcat'e
                    Fx.To(app.Nav.ScreenLayer, 0.01f, Ease.Linear, _ => { }, () =>
                    {
                        foreach (var tb in ToyBody.All)
                            if (tb != null) Debug.Log($"[toy] {tb.name} pos={tb.Pos} r={tb.R:0} sleep={tb.Sleeping} frozen={tb.Frozen} held={tb.Held} v={tb.Vel}");
                    }, 5f, "qadump");
                    break;
                case "atolye": app.Nav.Show(new AtolyeScreen()); break;
                case "atolyestyle": AtolyeScreen.QaTab = "style"; app.Nav.Show(new AtolyeScreen()); break;
                case "coinhelp": app.Nav.Show(new HomeScreen()); CoinHelp.Open(app, Math.Max(1, n), Art.Get("kasaba/dukkan_2")); break;
                case "parentmoment": app.Nav.Show(new HomeScreen()); ParentMoment.Show(app, true); break;
                case "album": app.Nav.Show(new ShopScreen()); AlbumModal.Open(app); break;
                case "grow": { var h = new HomeScreen(); app.Nav.Show(h); h.QaGrow(Kasaba.Buildings[Mathf.Clamp(n, 0, 4)]); break; }
                case "reward": { var h = new HomeScreen(); app.Nav.Show(h); h.QaReward(Kasaba.Buildings[Mathf.Clamp(n, 0, 4)]); break; }
                case "nameask": { var at = new AtolyeScreen(); app.Nav.Show(at); at.QaMake(); break; }
                // 1.6.2
                case "fest": { var h = new HomeScreen(); app.Nav.Show(h); h.QaFestival(); break; }
                case "festgo": { var h = new HomeScreen(); app.Nav.Show(h); h.QaFestGo(); break; }
                case "build": { var h = new HomeScreen(); app.Nav.Show(h); h.QaBuild(Kasaba.Buildings[Mathf.Clamp(n, 0, 4)]); break; }
                case "badges": { app.Nav.Show(new VitrinScreen()); VitrinScreen.BadgeModal(app, n); break; }
                case "wishask": { var at = new AtolyeScreen(); app.Nav.Show(at); at.QaWishAsk(Tasarim.Packs[Mathf.Clamp(n, 0, Tasarim.Packs.Length - 1)].id); break; }
                case "privacy": { app.Nav.Show(new ParentScreen()); ParentScreen.PrivacyModal(app); break; }
                case "offerfull": { app.Nav.Show(new ParentScreen()); Offer.Open(app); break; }
                case "curtain": app.Nav.Show(new HomeScreen()); Ads.QaCurtain(); break;
                case "atolyetoy": { var at = new AtolyeScreen(); app.Nav.Show(at); at.QaDesign(n); break; }
                case "resultx":
                {
                    // usta işi + büyük fabrika satırı
                    var lv = app.Level(n); app.Profile.KidAge = 8; app.Profile.Town["fabrika"] = 3;
                    var r = app.Profile.Complete(lv, lv.Par, 1, app.Config);
                    app.Profile.ClaimMaster(lv.Id, r, 1, false);
                    app.Nav.Show(new ResultScreen(n, r));
                    break;
                }
                case "showoff": { var at = new AtolyeScreen(); app.Nav.Show(at); at.QaShowOff(); break; }
                case "roundcard": { var pr = new PlayroomScreen(); app.Nav.Show(pr); pr.QaRound(); break; }
                case "tower": { var pr = new PlayroomScreen(); app.Nav.Show(pr); pr.QaTower(); break; }
                case "vitrin": app.Nav.Show(new VitrinScreen()); break;
                case "packs": { var at = new AtolyeScreen(); app.Nav.Show(at); at.QaPacks(); break; }
                case "packpreview": { var at = new AtolyeScreen(); app.Nav.Show(at); at.QaPreview(new[] { "dino", "uzay", "masal", "deniz" }[Mathf.Clamp(n, 0, 3)]); break; }
                case "packbuy": { var at = new AtolyeScreen(); app.Nav.Show(at); at.QaBuy("dino"); break; }
                case "packuse": { var at = new AtolyeScreen(); app.Nav.Show(at); at.QaUse(new[] { "dino", "uzay", "masal", "deniz" }[Mathf.Clamp(n, 0, 3)]); break; }
                case "atolyeold": app.Nav.Show(PlanScreen.Workshop()); break;
                case "surprise": app.Nav.Show(PlanScreen.Surprise(n, Core.Surprise.Build(app.Level(n)))); break;
                case "lock": app.Nav.Show(new LockScreen()); break;
                case "sell": ShopScreen.SellIndex = Sirada.FirstUnsold(app.Profile); app.Nav.Show(new ShopScreen()); break;
                case "wish": app.Profile.Wishes.Add("full"); app.Profile.Wishes.Add("pack:dino"); app.Save(); break;
                case "next": Debug.Log("[next] " + Sirada.Next(app.Profile, System.DateTime.Now)); break;
                case "result":
                {
                    var lv = app.Level(n);
                    var r = app.Profile.Complete(lv, lv.Par, 1, app.Config);
                    app.Nav.Show(new ResultScreen(n, r));
                    break;
                }
                default: app.GoHome(); break;
            }
        }
    }
}
#endif
