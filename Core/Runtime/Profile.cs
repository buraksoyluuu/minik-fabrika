using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace MinikFabrika.Core
{
    public sealed class LevelProgress
    {
        public int Stars, BestPieces = int.MaxValue, Tries, FailedRunsSinceWin;
        public List<Cell> Draft = new List<Cell>();
    }

    public sealed class Settings
    {
        public bool Music = true, Sfx = true, Voice = true, Patterns = true, Speed2x;
        public bool BreakEnabled = true;
        public int BreakMinutes = 20;
        public string Lang = "";          // boş = cihaz dili
        public bool? ShareEnabled;        // null = yaşa göre varsayılan
        public int Remind = -1;           // hatırlatma: -1 sorulmadı, 0 kapalı, 1 akşam, 2 sabah+akşam, 3 +öğle (hafta sonu)
        public string RemindAsked = "";   // ebeveyne en son sorulan gün
    }

    /// <summary>Bir bölüm bitince oyuncuya gösterilecek her şey.</summary>
    public sealed class LevelResult
    {
        public int Stars, OldStars, Coins;
        public string Toy;
        public bool ToyIsNew;
        public string SetCompleted, Costume, Shiny;
        public int SetHave, SetTotal;
        /// <summary>Fabrikadan dükkânın kolisine gönderilen oyuncaklar (ilk bitirişte).</summary>
        public List<string> CrateToys = new List<string>();
        /// <summary>Büyük fabrikanın (kasaba) bu bölüme kattığı jeton; "usta işi" (7+ yaş, rehbersiz + ilk denemede + 3 yıldız) ödülü.</summary>
        public int TownBonus, MasterCoins;
    }

    /// <summary>Cihazda kalan tüm oyuncu verisi (Spec 1 §9). Kurallar burada; Unity yalnız gösterir.</summary>
    public sealed class Profile
    {
        public int Version = 1;
        public long Seq;
        public AgeBand Age = AgeBand.Unset;
        public bool IntroSeen;
        public int Coins;
        public Dictionary<string, LevelProgress> Levels = new Dictionary<string, LevelProgress>();
        public HashSet<string> Toys = new HashSet<string>();
        public HashSet<string> Rare = new HashSet<string>();
        public HashSet<string> NewToys = new HashSet<string>();
        public HashSet<string> Costumes = new HashSet<string>();
        public string Costume = "";
        public Dictionary<int, string> Decor = new Dictionary<int, string>();
        public HashSet<string> SeenIntros = new HashSet<string>();
        public Settings Settings = new Settings();
        public double PlayedSec;
        public long RestUntilUnix;
        public long LastActiveUnix;   // 1.6.7: oyunun en son önde açık olduğu an (doğal ara tespiti)
        public bool Club, NoAds;
        /// <summary>Tam sürüm (tek seferlik satın alma; ebeveyn kapısı arkasında).</summary>
        public bool Full;
        public string WorkshopA = "ham_none", WorkshopB = "";
        public HashSet<string> WorkshopMade = new HashSet<string>();
        /// <summary>Atölye görevlerinden kaçı bitti.</summary>
        public int WorkshopStage;
        public bool HasFull => Full || Club;
        // Oyuncak Dükkânı
        public int ShopDay = 1, ShopServed, ShopPerfect, ShopBestCombo;
        public HashSet<string> ShopToys = new HashSet<string>(), ShopOwned = new HashSet<string>();
        /// <summary>Tamamlanan karışık renk siparişi sayısı (ilk birkaçında tarif oku hep yanar).</summary>
        public int ShopMixed;
        /// <summary>Çocuğun seçtiği yaş (0 = sorulmadı). Dükkânın zorluk katmanı buna göre.</summary>
        public int KidAge;
        /// <summary>Oyun odası: en iyi puan; bugünkü oyun odası jetonu (günlük sınır).</summary>
        public int PlayBest, PlayCoins; public string PlayCoinsDate = "";
        /// <summary>Fabrika kolisi: fabrikada yapılan oyuncaklar dükkâna gelir (anahtar → adet).</summary>
        public Dictionary<string, int> Crate = new Dictionary<string, int>();
        /// <summary>Ödülü alınmış yıldız kapıları (kat numarası).</summary>
        public HashSet<int> StarGates = new HashSet<int>();
        /// <summary>Oyun odası teması ve sahip olunan temalar.</summary>
        public string PlayTheme = "oda"; public HashSet<string> PlayThemes = new HashSet<string> { "oda" };
        /// <summary>5–6 yaş: sade ekran, sayaç yok, 3. yıldız kaçmaz.</summary>
        public bool Little => KidAge > 0 && KidAge <= 6;
        public HashSet<string> PlaySuper = new HashSet<string>(); public int PlayRounds;
        // günlük görevler, Vida takvimi, Vida'nın dileği, ebeveyn haftalık özeti (bkz. Daily)
        public string DayKey = "", Wish = "red", CalLast = "", WeekStat = "";
        public int DOrders, DBaskets, CalDay, WOrders, WShop, WBaskets, WDays, GoldToday; public bool DWish, DClaimed;
        public int PlayCups => PlayRounds / Catalog.RoundsPerCup;
        /// <summary>Ebeveyn şifresi: yalnız tuzlu özet saklanır (boşsa şifre yok).</summary>
        public string ParentPin = "";
        /// <summary>Hediye kutusu: son bedava (haftalık) kutunun hafta anahtarı ve açılan kutu sayısı.</summary>
        public string GiftWeek = ""; public int GiftsOpened;
        /// <summary>Dükkân sezonu: tamamlanan sezon sayısı; bugün bitirilen dükkân günü (günlük sınır).</summary>
        public int ShopSeasons, ShopDaysToday; public string ShopDaysDate = "";
        /// <summary>Atölyede tasarlanan oyuncaklar (en yeni başta) ve yapılan "Vida'nın fikri" sayısı.</summary>
        public List<Design> Designs = new List<Design>(); public int IdeasDone;
        /// <summary>Minik Kasaba: bina → seviye (yoksa 1). Üretilen toplam tasarım (raf 30 ile sınırlı, bu sayaç değil).</summary>
        public Dictionary<string, int> Town = new Dictionary<string, int>(); public int DesignsMade;
        /// <summary>Dükkândan gelen tasarım siparişi: "müşteri|renk|parça" (boş = yok).</summary>
        public string DesignOrder = ""; public int OrdersDone;
        /// <summary>Satın alınan tema paketleri (mağaza makbuzundan da geri yüklenir).</summary>
        public HashSet<string> Packs = new HashSet<string>();
        /// <summary>Ödüllü reklam sayaçları (AdRewards).</summary>
        /// <summary>Ebeveynden mağaza puanı isteme (RateAsk): kaç kez soruldu, son soru günü, ebeveyn puanlamaya gitti mi.</summary>
        public int RateAsks; public string RateLast = ""; public bool RateDone;
        /// <summary>1.6.5: müşteri albümü (hayvan → mutlu müşteri sayısı), alınan albüm ödülleri ("kedi:1"), işlenen jeton paketi işlemleri.</summary>
        public Dictionary<string, int> Happy = new Dictionary<string, int>(); public HashSet<string> AlbumGot = new HashSet<string>(), CoinTx = new HashSet<string>();
        /// <summary>1.6.5: ebeveynin aldığı jeton (analitik ve ebeveyn özeti).</summary>
        public int CoinsBought;
        public string FirstSeen = "";   // ilk açılış günü (yyyy-MM-dd): geçiş reklamı en erken ertesi takvim günü
        public string AdDay = "", AdWeek = ""; public int AdsToday, TopUpsToday, WeekAdsDone; public bool WeekClaimed;
        public int InterToday;   // bugün gösterilen geçiş reklamı
        /// <summary>Çocuğun dilek listesi ("full", "pack:dino"…): ebeveyn panelinde görünür.</summary>
        public HashSet<string> Wishes = new HashSet<string>();
        /// <summary>1.6 bağ ve gelişim (Bag): oyun odası toplam puanı, kasaba süsleri, rozetler, vitrin ziyaret günü, teşekkür bekleyen müşteriler, denenen paketler, haftalık özet.</summary>
        /// <summary>1.6.2: atılan şenlik sayısı; ömür boyu satılan tasarım.</summary>
        public int Festivals, SoldTotal;
        public int PlayTotal; public HashSet<string> TownDecor = new HashSet<string>(), Badges = new HashSet<string>(), Thanks = new HashSet<string>(), Trials = new HashSet<string>();
        public string VitrinVisitDay = "", WeekOf = "";
        public Dictionary<string, int> Week = new Dictionary<string, int>(), LastWeek = new Dictionary<string, int>();
        public string TrialActive;   // kaydedilmez: yalnız açık atölye oturumunda
        public string InstallId = Guid.NewGuid().ToString();

        public PlayMode Mode => Ages.Mode(Age);
        public bool ShareAllowed => Settings.ShareEnabled ?? Age != AgeBand.Age5to8;

        public LevelProgress P(string id)
        {
            if (!Levels.TryGetValue(id, out var p)) Levels[id] = p = new LevelProgress();
            return p;
        }

        public int StarsTotal => Levels.Values.Sum(l => l.Stars);

        /// <summary>
        /// 1.6.2 göçü (bir kez): eski oyun odası rekoru yıldız toplamına taşınır (rekor sayacı kalkmıştı),
        /// satılan tasarım sayacı raftakilerden başlatılır.
        /// </summary>
        public bool Migrate162(DateTime now)
        {
            if (!SeenIntros.Add("mig162")) return false;
            if (PlayTotal < PlayBest) PlayTotal = PlayBest;
            SoldTotal = Math.Max(SoldTotal, Designs.Count(d => d.Sold));
            // ebeveyn özeti tek sayaca geçti: bu haftanın eski sayaçları (dükkân oyuncağı, sepet, gün, bulmaca) yeni sayaca taşınır
            if (WeekStat == Gift.WeekKey(now))
            {
                Bag.Count(this, "shop", 0, now);   // hafta anahtarını güncelle
                void Seed(string key, int v) { if (v > (Week.TryGetValue(key, out var have) ? have : 0)) Week[key] = v; }
                Seed("shop", WShop); Seed("baskets", WBaskets); Seed("puzzles", WOrders); Seed("days", Math.Max(1, WDays));
            }
            return true;
        }

        /// <summary>Açık en yüksek bölüm (1'den başlar): bitirilen en yüksek + 1.</summary>
        public int HighestUnlocked(int max)
        {
            int n = 1;
            for (int i = 1; i <= max; i++) if (P(LevelId(i)).Stars > 0) n = Math.Min(max, i + 1);
            return n;
        }

        public static string LevelId(int n)
        {
            var f = Catalog.Floor(Catalog.FloorOf(n));
            return $"{f.id}_{n - f.first + 1:000}";
        }

        /// <summary>Fabrikada şu an bakılan kat (asansörle değişir).</summary>
        public int Floor = 1;
        /// <summary>Kat açık mı: 1. kat hep; diğerleri bir alttaki katın son bölümü bitince (asansör).</summary>
        public bool FloorOpen(int f) => f <= 1 || P(LevelId(Catalog.LastOf(f - 1))).Stars > 0;
        public bool FloorDone(int f) => P(LevelId(Catalog.LastOf(f))).Stars > 0;
        /// <summary>Kat içindeki sıradaki bölüm (bitirilen en yüksek + 1, katın sonunu aşmaz).</summary>
        public int NextIn(int f)
        {
            var fl = Catalog.Floor(f); int n = fl.first;
            for (int i = fl.first; i < fl.first + fl.count; i++) if (P(LevelId(i)).Stars > 0) n = Math.Min(fl.first + fl.count - 1, i + 1);
            return n;
        }
        /// <summary>Dekor yuvası kat kat ayrıdır: kat 2'nin 3. yuvası = 103.</summary>
        public static int SlotKey(int floor, int slot) => (floor - 1) * 100 + slot;
        public int DecorFilledOn(int floor) => Decor.Keys.Count(k => k / 100 == floor - 1);
        /// <summary>1.6.5: süsün oyunda karşılığı var: katta her 3 süs o kattaki her bölüme +1 jeton.</summary>
        public int DecorBonus(int floor) => DecorFilledOn(floor) / 3;

        // ---- Yıldız kapısı: katta yeterli yıldız toplanınca bir kez hediye ----
        public int FloorStars(int f) { var fl = Catalog.Floor(f); int n = 0; for (int i = fl.first; i < fl.first + fl.count; i++) n += P(LevelId(i)).Stars; return n; }
        public bool StarGateReady(int f) => !StarGates.Contains(f) && FloorStars(f) >= Catalog.StarGoal(f);
        public bool ClaimStarGate(int f)
        {
            if (!StarGateReady(f)) return false;
            StarGates.Add(f);
            Coins += Catalog.StarGateCoins;
            return true;
        }

        // ---- Fabrika kolisi ----
        public int CrateCount => Crate.Values.Sum();
        public bool TakeFromCrate(string key)
        {
            if (!Crate.TryGetValue(key, out var n) || n <= 0) return false;
            if (n == 1) Crate.Remove(key); else Crate[key] = n - 1;
            return true;
        }

        // ---- Oyun odası temaları ----
        public bool BuySuper(string id)
        {
            var t = Catalog.SuperToys.FirstOrDefault(x => x.id == id);
            if (t.id == null || PlaySuper.Contains(id) || Coins < t.cost) return false;
            Coins -= t.cost; PlaySuper.Add(id); return true;
        }

        public bool BuyTheme(string id)
        {
            var t = Catalog.PlayThemes.FirstOrDefault(x => x.id == id);
            if (t.id == null) return false;
            if (PlayThemes.Contains(id)) { PlayTheme = id; return true; }
            if (Coins < t.cost) return false;
            Coins -= t.cost; PlayThemes.Add(id); PlayTheme = id;
            return true;
        }

        public const int MasterCoins = 2;
        /// <summary>
        /// Usta işi (1.6.2, isteğe bağlı zor hedef): 7 yaş ve üstü, rehber/ipucu olmadan, ilk denemede ve 3 yıldızla bitirirse
        /// bölüm başına bir kez +2 jeton. Erken bölümler büyük çocuğa kolay geliyordu; ceza yok, yalnız ek övgü.
        /// </summary>
        public bool ClaimMaster(string levelId, LevelResult r, int runs, bool helped)
        {
            if (KidAge < 7 || helped || runs != 1 || r.Stars < 3 || !SeenIntros.Add("master:" + levelId)) return false;
            r.MasterCoins = MasterCoins; Coins += MasterCoins; return true;
        }
        public bool Mastered(string levelId) => SeenIntros.Contains("master:" + levelId);

        public void RecordRun(string id, bool success)
        {
            var p = P(id);
            p.Tries++;
            if (!success) p.FailedRunsSinceWin++;
        }

        /// <summary>Başarılı bitiş: yıldız, jeton, oyuncak, set, kostüm, nadir.</summary>
        public LevelResult Complete(Level lv, int piecesUsed, int runs, GameConfig cfg)
        {
            var p = P(lv.Id);
            var r = new LevelResult { OldStars = p.Stars };
            r.Stars = Rules.Stars(piecesUsed, lv.Par, runs, Little);
            Daily.OnOrder(this, lv.Order.Select(o => o.Color), DateTime.Now);
            r.Coins = Rules.Coins(cfg, p.Stars, r.Stars);
            if (r.Coins > 0) { r.TownBonus = Kasaba.FactoryBonus(this) + DecorBonus(Floor); r.Coins += r.TownBonus; }   // büyük fabrika + süslü kat (1.6.5): bölüm başına ek jeton
            Coins += r.Coins;
            p.Stars = Math.Max(p.Stars, r.Stars);
            p.BestPieces = Math.Min(p.BestPieces, piecesUsed);
            p.FailedRunsSinceWin = 0;
            p.Draft.Clear();

            if (r.OldStars == 0)
                foreach (var oo in lv.Order)
                {
                    var key = Catalog.ToyKey(oo.Shape, oo.Color);
                    if (!Dukkan.CrateOk(key)) continue;
                    int n = Math.Min(2, Math.Max(1, oo.Count));
                    Crate[key] = (Crate.TryGetValue(key, out var have) ? have : 0) + n;
                    for (int i = 0; i < n; i++) r.CrateToys.Add(key);
                }
            var o = lv.Order[0];
            r.Toy = Catalog.ToyKey(o.Shape, o.Color);
            r.ToyIsNew = Toys.Add(r.Toy);
            if (r.ToyIsNew) NewToys.Add(r.Toy);

            foreach (var set in Catalog.Sets)
            {
                if (!set.Items.Any(i => i.toy == r.Toy)) continue;
                r.SetTotal = set.Items.Count;
                r.SetHave = set.Items.Count(i => Toys.Contains(i.toy));
                if (r.ToyIsNew && r.SetHave == r.SetTotal)
                {
                    r.SetCompleted = set.Id;
                    if (set.Costume != null && Costumes.Add(set.Costume)) { r.Costume = set.Costume; Costume = set.Costume; }   // kazanılan kostüm hemen giyilir
                }
            }
            if (!string.IsNullOrEmpty(lv.Reward))
            {
                var parts = lv.Reward.Split(':');
                if (parts[0] == "shiny" && r.Stars == 3 && Rare.Add(parts[1])) r.Shiny = parts[1];
                if (parts[0] == "gift" && Rare.Add(parts[1])) r.Shiny = parts[1];
                if (parts[0] == "costume" && Costumes.Add(parts[1])) { r.Costume = parts[1]; Costume = parts[1]; }
            }
            return r;
        }

        public int DecorFilled => Decor.Count;

        public enum DecorBuy { Ok, NotEnough, Same }

        /// <summary>Yuvaya dekor koy. Yuvada başka öğe varsa onun bedeli %100 iade edilir.</summary>
        public DecorBuy PlaceDecor(int slot, string itemKey, out int need)
        {
            need = 0;
            var item = Catalog.Item(itemKey) ?? throw new ArgumentException(itemKey);
            if (Catalog.Slots.First(s => s.Number == slot % 100).Type != item.SlotType) throw new ArgumentException("yuva tipi");
            Decor.TryGetValue(slot, out var cur);
            if (cur == itemKey) return DecorBuy.Same;
            int refund = cur != null ? Catalog.Item(cur).Cost : 0;
            if (Coins + refund < item.Cost) { need = item.Cost - Coins - refund; return DecorBuy.NotEnough; }
            Coins += refund - item.Cost;
            Decor[slot] = itemKey;
            return DecorBuy.Ok;
        }

        /// <summary>Yaklaşık kaç bölüm: ortalama 2,5★ ilk bitiriş jetonuna göre.</summary>
        public static int LevelsForCoins(int coins, GameConfig cfg)
        {
            double perLevel = cfg.CoinBase + cfg.CoinPerStar * 2.5;
            return Math.Max(1, (int)Math.Ceiling(coins / perLevel));
        }

        // ---------------- kayıt ----------------
        public Dictionary<string, object> ToJson()
        {
            var lv = new Dictionary<string, object>();
            foreach (var kv in Levels)
                lv[kv.Key] = new Dictionary<string, object>
                {
                    ["stars"] = kv.Value.Stars, ["best"] = kv.Value.BestPieces == int.MaxValue ? -1 : kv.Value.BestPieces,
                    ["tries"] = kv.Value.Tries, ["fails"] = kv.Value.FailedRunsSinceWin,
                    ["draft"] = kv.Value.Draft.Select(c => (object)c.ToJson()).ToList(),
                };
            var s = Settings;
            return new Dictionary<string, object>
            {
                ["v"] = Version, ["seq"] = Seq, ["ageBand"] = Ages.Key(Age), ["intro"] = IntroSeen, ["coins"] = Coins,
                ["levels"] = lv,
                ["toys"] = Toys.OrderBy(x => x).Cast<object>().ToList(),
                ["rare"] = Rare.OrderBy(x => x).Cast<object>().ToList(),
                ["newToys"] = NewToys.OrderBy(x => x).Cast<object>().ToList(),
                ["costumes"] = Costumes.OrderBy(x => x).Cast<object>().ToList(),
                ["costume"] = Costume,
                ["decor"] = Decor.ToDictionary(k => k.Key.ToString(CultureInfo.InvariantCulture), k => (object)k.Value),
                ["intros"] = SeenIntros.OrderBy(x => x).Cast<object>().ToList(),
                ["settings"] = new Dictionary<string, object>
                {
                    ["music"] = s.Music, ["sfx"] = s.Sfx, ["voice"] = s.Voice, ["patterns"] = s.Patterns, ["speed2x"] = s.Speed2x,
                    ["breakOn"] = s.BreakEnabled, ["breakMin"] = s.BreakMinutes, ["lang"] = s.Lang,
                    ["share"] = s.ShareEnabled.HasValue ? (object)s.ShareEnabled.Value : null, ["remind"] = s.Remind, ["remindAsked"] = s.RemindAsked,
                },
                ["session"] = new Dictionary<string, object> { ["playedSec"] = PlayedSec, ["restUntil"] = RestUntilUnix, ["lastActive"] = LastActiveUnix },
                ["club"] = Club, ["noAds"] = NoAds, ["full"] = Full, ["installId"] = InstallId,
                ["shopDay"] = ShopDay, ["shopServed"] = ShopServed, ["shopPerfect"] = ShopPerfect, ["shopToys"] = ShopToys.OrderBy(x => x).Cast<object>().ToList(), ["shopOwned"] = ShopOwned.OrderBy(x => x).Cast<object>().ToList(),
                ["shopMixed"] = ShopMixed, ["kidAge"] = KidAge, ["floor"] = Floor, ["playBest"] = PlayBest, ["playCoins"] = PlayCoins, ["playCoinsDate"] = PlayCoinsDate, ["pin"] = ParentPin,
                ["wsA"] = WorkshopA, ["wsB"] = WorkshopB, ["wsMade"] = WorkshopMade.OrderBy(x => x).Cast<object>().ToList(), ["wsStage"] = WorkshopStage,
                ["crate"] = Crate.ToDictionary(k => k.Key, k => (object)k.Value), ["starGates"] = StarGates.OrderBy(x => x).Cast<object>().ToList(),
                ["giftWeek"] = GiftWeek, ["gifts"] = GiftsOpened, ["shopSeasons"] = ShopSeasons, ["shopDaysToday"] = ShopDaysToday, ["shopDaysDate"] = ShopDaysDate, ["designs"] = Designs.Select(d => (object)d.ToJson()).ToList(), ["ideas"] = IdeasDone, ["town"] = Town.ToDictionary(k => k.Key, k => (object)k.Value), ["designsMade"] = DesignsMade, ["designOrder"] = DesignOrder, ["adDay"] = AdDay, ["adWeek"] = AdWeek, ["adsToday"] = AdsToday, ["topUps"] = TopUpsToday, ["weekAds"] = WeekAdsDone, ["weekClaimed"] = WeekClaimed, ["interToday"] = InterToday, ["firstSeen"] = FirstSeen, ["rateAsks"] = RateAsks, ["rateLast"] = RateLast, ["rateDone"] = RateDone, ["happy"] = Happy.ToDictionary(k => k.Key, k => (object)k.Value), ["albumGot"] = AlbumGot.OrderBy(x => x).Cast<object>().ToList(), ["coinTx"] = CoinTx.OrderBy(x => x).Cast<object>().ToList(), ["coinsBought"] = CoinsBought, ["wishes"] = Wishes.OrderBy(x => x).Cast<object>().ToList(), ["playTotal"] = PlayTotal, ["fests"] = Festivals, ["sold"] = SoldTotal, ["townDecor"] = TownDecor.OrderBy(x => x).Cast<object>().ToList(), ["badges"] = Badges.OrderBy(x => x).Cast<object>().ToList(), ["thanks"] = Thanks.OrderBy(x => x).Cast<object>().ToList(), ["trials"] = Trials.OrderBy(x => x).Cast<object>().ToList(), ["vitrinVisit"] = VitrinVisitDay, ["weekOf"] = WeekOf, ["week"] = Week.ToDictionary(k => k.Key, k => (object)k.Value), ["lastWeek"] = LastWeek.ToDictionary(k => k.Key, k => (object)k.Value), ["packs"] = Packs.OrderBy(x => x).Cast<object>().ToList(), ["ordersDone"] = OrdersDone, ["playTheme"] = PlayTheme, ["playThemes"] = PlayThemes.OrderBy(x => x).Cast<object>().ToList(), ["playSuper"] = PlaySuper.OrderBy(x => x).Cast<object>().ToList(), ["playRounds"] = PlayRounds,
                ["daily"] = new Dictionary<string, object> { ["day"] = DayKey, ["wish"] = Wish, ["o"] = DOrders, ["b"] = DBaskets, ["w"] = DWish, ["c"] = DClaimed, ["g"] = GoldToday,
                    ["calDay"] = CalDay, ["calLast"] = CalLast, ["week"] = WeekStat, ["wo"] = WOrders, ["ws"] = WShop, ["wb"] = WBaskets, ["wd"] = WDays },
            };
        }

        public static Profile FromJson(Dictionary<string, object> j)
        {
            int I(object v) => v == null ? 0 : Convert.ToInt32(v, CultureInfo.InvariantCulture);
            bool B(Dictionary<string, object> d, string k, bool def) => d.TryGetValue(k, out var v) && v is bool b ? b : def;
            HashSet<string> Set(string k) => j.TryGetValue(k, out var v) && v is List<object> l ? new HashSet<string>(l.Cast<string>()) : new HashSet<string>();
            var p = new Profile
            {
                Version = I(j["v"]),
                Seq = j.TryGetValue("seq", out var sq) ? Convert.ToInt64(sq, CultureInfo.InvariantCulture) : 0,
                Age = Ages.Parse(j.TryGetValue("ageBand", out var ab) ? ab as string : ""),
                IntroSeen = B(j, "intro", false),
                Coins = I(j.TryGetValue("coins", out var c) ? c : 0),
                Toys = Set("toys"), Rare = Set("rare"), NewToys = Set("newToys"), Costumes = Set("costumes"), SeenIntros = Set("intros"),
                Costume = j.TryGetValue("costume", out var cs) ? cs as string ?? "" : "",
                Club = B(j, "club", false), NoAds = B(j, "noAds", false), Full = B(j, "full", false),
                ShopDay = Math.Max(1, I(j.TryGetValue("shopDay", out var shD) ? shD : 1)), ShopServed = I(j.TryGetValue("shopServed", out var shS) ? shS : 0),
                ShopPerfect = I(j.TryGetValue("shopPerfect", out var shP) ? shP : 0), ShopToys = Set("shopToys"), ShopOwned = Set("shopOwned"),
                ShopMixed = I(j.TryGetValue("shopMixed", out var smx) ? smx : 0), KidAge = I(j.TryGetValue("kidAge", out var kag) ? kag : 0), Floor = Math.Max(1, I(j.TryGetValue("floor", out var flr) ? flr : 1)), PlayBest = I(j.TryGetValue("playBest", out var pbs) ? pbs : 0),
                PlayCoins = I(j.TryGetValue("playCoins", out var pcs) ? pcs : 0), PlayCoinsDate = j.TryGetValue("playCoinsDate", out var pcd) && pcd is string pcds ? pcds : "",
                ParentPin = j.TryGetValue("pin", out var pin) && pin is string pins ? pins : "",
                GiftWeek = j.TryGetValue("giftWeek", out var gw) && gw is string gws ? gws : "",
                ShopSeasons = I(j.TryGetValue("shopSeasons", out var sse) ? sse : 0), ShopDaysToday = I(j.TryGetValue("shopDaysToday", out var sdt) ? sdt : 0),
                ShopDaysDate = j.TryGetValue("shopDaysDate", out var sdd) && sdd is string sdds ? sdds : "",
                GiftsOpened = I(j.TryGetValue("gifts", out var gfo) ? gfo : 0),
                WorkshopA = j.TryGetValue("wsA", out var wa) && wa is string was ? was : "ham_none",
                WorkshopB = j.TryGetValue("wsB", out var wb) && wb is string wbs ? wbs : "",
                WorkshopMade = Set("wsMade"), WorkshopStage = I(j.TryGetValue("wsStage", out var wst) ? wst : 0),
                InstallId = j.TryGetValue("installId", out var iid) && iid is string ids ? ids : Guid.NewGuid().ToString(),
            };
            if (j.TryGetValue("crate", out var cr) && cr is Dictionary<string, object> crd)
                foreach (var kv in crd) { int n = I(kv.Value); if (n > 0) p.Crate[kv.Key] = n; }
            if (j.TryGetValue("starGates", out var sg) && sg is List<object> sgl)
                foreach (var g in sgl) p.StarGates.Add(I(g));
            if (j.TryGetValue("playTheme", out var pt) && pt is string pts) p.PlayTheme = pts;
            foreach (var t in Set("playThemes")) p.PlayThemes.Add(t);
            foreach (var t in Set("playSuper")) p.PlaySuper.Add(t);
            p.PlayRounds = I(j.TryGetValue("playRounds", out var prn) ? prn : 0);
            if (j.TryGetValue("designs", out var dso) && dso is List<object> dsl)
                foreach (var o in dsl) if (o is Dictionary<string, object> dsd) p.Designs.Add(Design.FromJson(dsd));
            p.IdeasDone = I(j.TryGetValue("ideas", out var ido) ? ido : 0);
            if (j.TryGetValue("town", out var two) && two is Dictionary<string, object> twd)
                foreach (var kv in twd) p.Town[kv.Key] = Math.Max(1, Math.Min(Kasaba.MaxLevel, I(kv.Value)));
            p.DesignsMade = Math.Max(I(j.TryGetValue("designsMade", out var dmo) ? dmo : 0), p.Designs.Count);
            p.DesignOrder = j.TryGetValue("designOrder", out var dor) ? dor as string ?? "" : "";
            p.OrdersDone = I(j.TryGetValue("ordersDone", out var odn) ? odn : 0);
            foreach (var pk in Set("packs")) p.Packs.Add(pk);
            p.FirstSeen = j.TryGetValue("firstSeen", out var fsn) ? fsn as string ?? "" : "";
            p.AdDay = j.TryGetValue("adDay", out var ady) ? ady as string ?? "" : ""; p.AdWeek = j.TryGetValue("adWeek", out var adw) ? adw as string ?? "" : "";
            p.AdsToday = I(j.TryGetValue("adsToday", out var adt) ? adt : 0); p.TopUpsToday = I(j.TryGetValue("topUps", out var tup) ? tup : 0);
            p.WeekAdsDone = I(j.TryGetValue("weekAds", out var wka) ? wka : 0); p.WeekClaimed = B(j, "weekClaimed", false);
            p.InterToday = I(j.TryGetValue("interToday", out var itd) ? itd : 0); foreach (var w in Set("wishes")) p.Wishes.Add(w);
            p.PlayTotal = I(j.TryGetValue("playTotal", out var ptt) ? ptt : 0);
            p.Festivals = I(j.TryGetValue("fests", out var fst) ? fst : 0); p.SoldTotal = I(j.TryGetValue("sold", out var sld) ? sld : 0);
            foreach (var x in Set("townDecor")) p.TownDecor.Add(x); foreach (var x in Set("badges")) p.Badges.Add(x);
            foreach (var x in Set("thanks")) p.Thanks.Add(x); foreach (var x in Set("trials")) p.Trials.Add(x);
            p.VitrinVisitDay = j.TryGetValue("vitrinVisit", out var vvd) ? vvd as string ?? "" : "";
            p.RateAsks = I(j.TryGetValue("rateAsks", out var rak) ? rak : 0);
            p.RateLast = j.TryGetValue("rateLast", out var rla) ? rla as string ?? "" : "";
            p.RateDone = j.TryGetValue("rateDone", out var rdo) && rdo is bool rdb && rdb;
            if (j.TryGetValue("happy", out var hp) && hp is Dictionary<string, object> hpd) foreach (var kv in hpd) p.Happy[kv.Key] = I(kv.Value);
            foreach (var x in Set("albumGot")) p.AlbumGot.Add(x); foreach (var x in Set("coinTx")) p.CoinTx.Add(x);
            p.CoinsBought = I(j.TryGetValue("coinsBought", out var cbo) ? cbo : 0);
            p.WeekOf = j.TryGetValue("weekOf", out var wko) ? wko as string ?? "" : "";
            if (j.TryGetValue("week", out var wkd) && wkd is Dictionary<string, object> wkdd) foreach (var kv in wkdd) p.Week[kv.Key] = I(kv.Value);
            if (j.TryGetValue("lastWeek", out var lwd) && lwd is Dictionary<string, object> lwdd) foreach (var kv in lwdd) p.LastWeek[kv.Key] = I(kv.Value);
            if (j.TryGetValue("daily", out var dyo) && dyo is Dictionary<string, object> dy)
            {
                string Sx(string k) => dy.TryGetValue(k, out var v) ? v as string ?? "" : "";
                int Ix(string k) => dy.TryGetValue(k, out var v) ? I(v) : 0;
                bool Bx(string k) => dy.TryGetValue(k, out var v) && v is bool b && b;
                p.DayKey = Sx("day"); p.Wish = Sx("wish") == "" ? "red" : Sx("wish"); p.DOrders = Ix("o"); p.DBaskets = Ix("b"); p.DWish = Bx("w"); p.DClaimed = Bx("c"); p.GoldToday = Ix("g");
                p.CalDay = Ix("calDay"); p.CalLast = Sx("calLast"); p.WeekStat = Sx("week"); p.WOrders = Ix("wo"); p.WShop = Ix("ws"); p.WBaskets = Ix("wb"); p.WDays = Ix("wd");
            }
            if (!p.PlayThemes.Contains(p.PlayTheme)) p.PlayTheme = "oda";
            if (j.TryGetValue("levels", out var lv) && lv is Dictionary<string, object> lvd)
                foreach (var kv in lvd)
                {
                    var d = (Dictionary<string, object>)kv.Value;
                    var lp = new LevelProgress { Stars = I(d["stars"]), Tries = I(d["tries"]), FailedRunsSinceWin = d.TryGetValue("fails", out var f) ? I(f) : 0 };
                    int best = I(d["best"]); lp.BestPieces = best < 0 ? int.MaxValue : best;
                    if (d.TryGetValue("draft", out var dr) && dr is List<object> dl)
                        foreach (Dictionary<string, object> cd in dl) lp.Draft.Add(Cell.FromJson(cd));
                    p.Levels[kv.Key] = lp;
                }
            if (j.TryGetValue("decor", out var de) && de is Dictionary<string, object> dd)
                foreach (var kv in dd) p.Decor[int.Parse(kv.Key, CultureInfo.InvariantCulture)] = (string)kv.Value;
            if (j.TryGetValue("settings", out var st) && st is Dictionary<string, object> sd)
            {
                p.Settings = new Settings
                {
                    Music = B(sd, "music", true), Sfx = B(sd, "sfx", true), Voice = B(sd, "voice", true), Patterns = B(sd, "patterns", true),
                    Speed2x = B(sd, "speed2x", false), BreakEnabled = B(sd, "breakOn", true),
                    BreakMinutes = sd.TryGetValue("breakMin", out var bm) ? I(bm) : 20,
                    Lang = sd.TryGetValue("lang", out var lg) ? lg as string ?? "" : "",
                    ShareEnabled = sd.TryGetValue("share", out var sh) && sh is bool shb ? shb : (bool?)null,
                    Remind = sd.TryGetValue("remind", out var rm) ? I(rm) : -1,
                    RemindAsked = sd.TryGetValue("remindAsked", out var ra) ? ra as string ?? "" : "",
                };
            }
            if (j.TryGetValue("session", out var se) && se is Dictionary<string, object> sed)
            {
                p.PlayedSec = sed.TryGetValue("playedSec", out var ps) ? Convert.ToDouble(ps, CultureInfo.InvariantCulture) : 0;
                p.RestUntilUnix = sed.TryGetValue("restUntil", out var ru) ? Convert.ToInt64(ru, CultureInfo.InvariantCulture) : 0;
                p.LastActiveUnix = sed.TryGetValue("lastActive", out var la) ? Convert.ToInt64(la, CultureInfo.InvariantCulture) : 0;
            }
            return p;
        }
    }
}
