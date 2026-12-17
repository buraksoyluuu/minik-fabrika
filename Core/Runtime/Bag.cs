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
        // 1.6.2: basamaklar uzadı (800 / 1500 / 3000): yıldızın hep bir sonraki hedefi var
        public static readonly (string color, int need)[] SpecialPaints = { ("gold", 150), ("silver", 400), ("pink", 800), ("turquoise", 1500), ("night", 3000) };
        /// <summary>Tam Fabrika'nın kozmetik ayrıcalığı: altın ve gümüş boya hemen açık (jeton ×2 yerine; oyunu kolaylaştırmaz).</summary>
        public static bool FullPaint(string c) => c == "gold" || c == "silver";
        public static bool PaintOpen(Profile p, string c) => SpecialPaints.All(s => s.color != c) || (p.HasFull && FullPaint(c)) || p.PlayTotal >= SpecialPaints.First(s => s.color == c).need;
        /// <summary>Oyun odası turu puanı eklenir; yeni açılan boya varsa adı döner.</summary>
        public static string AddPlay(Profile p, int points)
        {
            int before = p.PlayTotal; p.PlayTotal += Math.Max(0, points);
            foreach (var s in SpecialPaints) if (before < s.need && p.PlayTotal >= s.need && !(p.HasFull && FullPaint(s.color))) return s.color;
            return null;
        }
        public static int NextPaintNeed(Profile p) => NextPaint(p).need;
        /// <summary>Sıradaki yıldız ödülü: (boya, gereken, önceki basamak); hepsi açıldıysa boya null. Tam Fabrika ile zaten açık olan boyalar atlanır.</summary>
        public static (string color, int need, int from) NextPaint(Profile p)
        {
            int from = 0;
            foreach (var s in SpecialPaints)
            {
                if (!PaintOpen(p, s.color)) return (s.color, s.need, from);
                if (p.PlayTotal >= s.need) from = s.need;
            }
            return (null, 0, from);
        }
        /// <summary>Kupa hediyesi (her yeni kupada; günlük oyun odası jeton sınırından ayrı).</summary>
        public const int CupCoins = 10;

        // ---- kasaba süsleri: uzun vadeli hedef + jeton harcama yeri
        public static readonly (string id, int cost, int needTown)[] Decor =
        {
            ("agac", 40, 0), ("cicek", 40, 0), ("balon", 70, 2), ("fener", 70, 3), ("bank", 90, 4), ("cesme", 140, 6),
            // 1.6.2: jetonun hep bir hedefi olsun (kasaba 20 seviyeye kadar büyüyor)
            ("ucurtma", 60, 5), ("salincak", 110, 7), ("dondurma", 130, 9), ("degirmen", 160, 11), ("heykel", 200, 13), ("donence", 260, 15),
        };
        // ---- şenlik: tekrarlanabilir, tükenmeyen jeton harcama yeri (havai fişek + balonlar; hiçbir şeyi kolaylaştırmaz)
        public const int FestivalCost = 60;
        public static bool ThrowFestival(Profile p)
        {
            if (p.Coins < FestivalCost) return false;
            p.Coins -= FestivalCost; p.Festivals++; return true;
        }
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
        /// <summary>Vitrin 4. ve 5. seviyede ziyaretçi oyuncak başına 4 / 5 jeton bırakır.</summary>
        public static int VisitCoins(Profile p) => VisitCoinsPerToy + Math.Max(0, Kasaba.LevelOf(p, "vitrin") - 3);
        public static int VisitorCoins(Profile p, DateTime now) =>
            p.VitrinVisitDay == now.ToString("yyyy-MM-dd") ? 0 : Kasaba.FavCount(p) * VisitCoins(p);
        public static int Visit(Profile p, DateTime now)
        {
            int c = VisitorCoins(p, now); if (c <= 0) return 0;
            p.VitrinVisitDay = now.ToString("yyyy-MM-dd"); p.Coins += c; return c;
        }
        /// <summary>Vitrin dolu mu; doluysa o seviyenin rozeti (ilk kez) verilir ve adı döner.</summary>
        public static string CollectorBadge(Profile p)
        {
            if (Kasaba.FavCount(p) < Kasaba.FavSlots(p)) return null;
            var id = "koleksiyon" + Math.Min(3, Kasaba.LevelOf(p, "vitrin"));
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
        /// <summary>Rozet albümü (1.6.2: 7 → 24). Sıra albümdeki sıradır: dükkân, fabrika, atölye, oyun odası, kasaba.</summary>
        public static readonly string[] Ids =
        {
            "gun5", "gun15", "gun30", "karisim", "oyuncak12",
            "bulmaca5", "bulmaca15", "yildiz3",
            "tasarimci", "tasarimci30", "siparis", "siparis15", "satici",
            "kupa", "kupa10", "yildiz500", "yildiz2000",
            "koleksiyon1", "koleksiyon2", "koleksiyon3", "insaat5", "insaat12", "sus6", "senlik",
        };
        public static readonly (string id, string art)[] All = Ids.Select(id => (id, "kasaba/rozet_" + id)).ToArray();
        public const int DesignsNeed = 10, OrdersNeed = 5, CupsNeed = 3;
        /// <summary>Sayaçla kazanılan rozetin (şu anki, gereken) değeri; olayla verilen rozetler (koleksiyon, şenlik) için (0, 0).</summary>
        public static (int have, int need) Progress(Profile p, string id)
        {
            switch (id)
            {
                case "gun5": return (p.ShopDay - 1, 5);
                case "gun15": return (p.ShopDay - 1, 15);
                case "gun30": return (p.ShopDay - 1, 30);
                case "karisim": return (p.ShopMixed, 10);
                case "oyuncak12": return (p.ShopToys.Count, 12);
                case "bulmaca5": return (p.Levels.Values.Count(l => l.Stars > 0), 5);
                case "bulmaca15": return (p.Levels.Values.Count(l => l.Stars > 0), 15);
                case "yildiz3": return (p.Levels.Values.Count(l => l.Stars >= 3), 10);
                case "tasarimci": return (p.DesignsMade, DesignsNeed);
                case "tasarimci30": return (p.DesignsMade, 30);
                case "siparis": return (p.OrdersDone, OrdersNeed);
                case "siparis15": return (p.OrdersDone, 15);
                case "satici": return (p.SoldTotal, 10);
                case "kupa": return (p.PlayCups, CupsNeed);
                case "kupa10": return (p.PlayCups, 10);
                case "yildiz500": return (p.PlayTotal, 500);
                case "yildiz2000": return (p.PlayTotal, 2000);
                case "insaat5": return (Kasaba.TownLevel(p), 5);
                case "insaat12": return (Kasaba.TownLevel(p), 12);
                case "sus6": return (p.TownDecor.Count, 6);
            }
            return (0, 0);
        }
        /// <summary>Sayaçla kazanılan rozetleri ver; yeni kazanılanlar döner.</summary>
        public static List<string> Sync(Profile p)
        {
            var got = new List<string>();
            foreach (var id in Ids)
            {
                var (have, need) = Progress(p, id);
                if (need > 0 && have >= need && p.Badges.Add(id)) got.Add(id);
            }
            return got;
        }
    }
}
