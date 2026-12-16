using System;
using System.Collections.Generic;
using System.Linq;

namespace MinikFabrika.Core
{
    /// <summary>
    /// 1.6 "bağ ve gelişim" kuralları (çocuk psikolojisi): yeterlilik (özel boyalar), sahiplenme (kasaba süsleri,
    /// vitrin ziyaretçisi, koleksiyon rozeti), bağ (müşteri teşekkürü), merak (paket tadımlığı) ve ebeveyne haftalık özet.
    /// Ceza yok, seri kırılması yok, süre baskısı yok.
    /// </summary>
    public static class Bag
    {
        // ---- özel boyalar: oyun odası puanları birikince açılır (yeterlilik: "ben büyüdüm")
        public static readonly (string color, int need)[] SpecialPaints = { ("gold", 150), ("silver", 400) };
        public static bool PaintOpen(Profile p, string c) => SpecialPaints.All(s => s.color != c) || p.PlayTotal >= SpecialPaints.First(s => s.color == c).need;
        /// <summary>Oyun odası turu puanı eklenir; yeni açılan boya varsa adı döner.</summary>
        public static string AddPlay(Profile p, int points)
        {
            int before = p.PlayTotal; p.PlayTotal += Math.Max(0, points);
            foreach (var s in SpecialPaints) if (before < s.need && p.PlayTotal >= s.need) return s.color;
            return null;
        }
        public static int NextPaintNeed(Profile p) => SpecialPaints.Where(s => p.PlayTotal < s.need).Select(s => s.need).DefaultIfEmpty(0).First();

        // ---- kasaba süsleri: uzun vadeli hedef + jeton harcama yeri
        public static readonly (string id, int cost, int needTown)[] Decor =
        {
            ("agac", 40, 0), ("cicek", 40, 0), ("balon", 70, 2), ("fener", 70, 3), ("bank", 90, 4), ("cesme", 140, 6),
        };
        public static bool DecorOwned(Profile p, string id) => p.TownDecor.Contains(id);
        public static bool DecorUnlocked(Profile p, string id) => Kasaba.TownLevel(p) >= Decor.First(d => d.id == id).needTown;
        public static bool BuyDecor(Profile p, string id)
        {
            var d = Decor.FirstOrDefault(x => x.id == id);
            if (d.id == null || DecorOwned(p, id) || !DecorUnlocked(p, id) || p.Coins < d.cost) return false;
            p.Coins -= d.cost; p.TownDecor.Add(id); return true;
        }
        /// <summary>Kasaba tamam: tüm binalar en üst seviyede ve tüm süsler alınmış. Şenlik bir kez kutlanır.</summary>
        public static bool TownComplete(Profile p) => Kasaba.Buildings.All(b => Kasaba.LevelOf(p, b) >= Kasaba.MaxLevel) && Decor.All(d => p.TownDecor.Contains(d.id));
        public static bool FestivalDue(Profile p) => TownComplete(p) && !p.Badges.Contains("senlik");

        // ---- vitrin: günde bir ziyaretçi, sergilenen her oyuncak için jeton; raflar dolunca rozet
        public const int VisitCoinsPerToy = 3;
        public static int VisitorCoins(Profile p, DateTime now) =>
            p.VitrinVisitDay == now.ToString("yyyy-MM-dd") ? 0 : Kasaba.FavCount(p) * VisitCoinsPerToy;
        public static int Visit(Profile p, DateTime now)
        {
            int c = VisitorCoins(p, now); if (c <= 0) return 0;
            p.VitrinVisitDay = now.ToString("yyyy-MM-dd"); p.Coins += c; return c;
        }
        /// <summary>Vitrin dolu mu; doluysa o seviyenin rozeti (ilk kez) verilir ve adı döner.</summary>
        public static string CollectorBadge(Profile p)
        {
            if (Kasaba.FavCount(p) < Kasaba.FavSlots(p)) return null;
            var id = "koleksiyon" + Kasaba.LevelOf(p, "vitrin");
            return p.Badges.Add(id) ? id : null;
        }

        // ---- müşteri teşekkürü: oyuncak alan müşteri bir sonraki gelişinde teşekkür eder
        public static void Bought(Profile p, string customer) { if (!string.IsNullOrEmpty(customer)) p.Thanks.Add(customer); }
        public static bool TakeThanks(Profile p, string customer) => p.Thanks.Remove(customer);

        // ---- paket tadımlığı: her paket bir kez ücretsiz denenir (tek tasarım)
        public static bool CanTry(Profile p, string pack) => !Tasarim.PackOwned(p, pack) && !p.Trials.Contains(pack);
        public static bool StartTrial(Profile p, string pack)
        {
            if (!CanTry(p, pack)) return false;
            p.Trials.Add(pack); p.TrialActive = pack; return true;
        }
        public static void EndTrial(Profile p) => p.TrialActive = null;

        // ---- ebeveyn için haftalık özet (cihazda kalır)
        public static string WeekKey(DateTime now)
        {
            var monday = now.Date.AddDays(-(((int)now.DayOfWeek + 6) % 7));
            return monday.ToString("yyyy-MM-dd");
        }
        public static void Count(Profile p, string key, int n, DateTime now)
        {
            var wk = WeekKey(now);
            if (p.WeekOf != wk) { p.LastWeek = new Dictionary<string, int>(p.Week); p.Week.Clear(); p.WeekOf = wk; }
            p.Week[key] = (p.Week.TryGetValue(key, out var v) ? v : 0) + n;
        }
        public static int Week(Profile p, string key, DateTime now) => p.WeekOf == WeekKey(now) && p.Week.TryGetValue(key, out var v) ? v : 0;
        /// <summary>Bu hafta tasarımlarda kullanılan farklı renkler.</summary>
        public static string[] WeekColors(Profile p, DateTime now)
        {
            var wk = WeekKey(now);
            return p.Designs.Where(d => string.CompareOrdinal(d.Day ?? "", wk) >= 0 && d.Color != "none").Select(d => d.Color).Distinct().ToArray();
        }
    }
    /// <summary>Rozetler: çocuğun kazandığı madalyalar (vitrindeki rozet rafında görünür).</summary>
    public static class Rozet
    {
        public static readonly (string id, string art)[] All =
        {
            ("koleksiyon1", "kasaba/rozet_koleksiyon1"), ("tasarimci", "kasaba/rozet_tasarimci"), ("siparis", "kasaba/rozet_siparis"), ("kupa", "kasaba/rozet_kupa"),
            ("koleksiyon2", "kasaba/rozet_koleksiyon2"), ("koleksiyon3", "kasaba/rozet_koleksiyon3"), ("senlik", "kasaba/rozet_senlik"),
        };
        public const int DesignsNeed = 10, OrdersNeed = 5, CupsNeed = 3;
        /// <summary>Sayaçla kazanılan rozetleri ver; yeni kazanılanlar döner.</summary>
        public static List<string> Sync(Profile p)
        {
            var got = new List<string>();
            if (p.DesignsMade >= DesignsNeed && p.Badges.Add("tasarimci")) got.Add("tasarimci");
            if (p.OrdersDone >= OrdersNeed && p.Badges.Add("siparis")) got.Add("siparis");
            if (p.PlayCups >= CupsNeed && p.Badges.Add("kupa")) got.Add("kupa");
            return got;
        }
    }
}
