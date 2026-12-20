using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace MinikFabrika.Core
{
    /// <summary>
    /// 1.6.5 "bütünlük" kuralları: oyunun parçaları birbirini beslesin.
    /// Çocuğun atölyede yaptığı oyuncak dükkânda istenir, gün olayları ve haftalık tema döngüyü tazeler,
    /// müşteri albümü bağ kurar, jeton her zaman bir yoldan kazanılabilir (ebeveyn isterse jeton paketi de alır).
    /// </summary>
    public static class ShopDesign
    {
        /// <summary>Çocuğun kendi oyuncağını isteyen müşterinin ödülü (dükkânın en iyi ödemesi: gurur + jeton).</summary>
        public const int Coins = 8;

        /// <summary>Dükkâna konmuş (satılmış) tasarımlar, en yeni başta.</summary>
        public static List<int> Stock(Profile p) => Enumerable.Range(0, p.Designs.Count).Where(i => p.Designs[i].Sold).ToList();

        /// <summary>
        /// Bu müşteri çocuğun kendi oyuncağını mı istiyor: 2. günden itibaren günün 3. müşterisi (stokta 3+ oyuncak varsa 5. müşteri de).
        /// Büyük sipariş gününün son müşterisi hariç. Dönen: p.Designs içindeki sıra; yoksa -1.
        /// </summary>
        public static int Wanted(Profile p, int day, int index)
        {
            if (day < 2 || Dukkan.IsBig(day, index)) return -1;
            var st = Stock(p);
            if (st.Count == 0) return -1;
            bool slot = index == 2 || (index == 4 && st.Count >= 3);
            if (!slot) return -1;
            // aynı gün iki istek farklı oyuncak olsun; günden güne dönsün
            int pick = (day * 2 + (index == 4 ? 1 : 0)) % st.Count;
            return st[pick];
        }
    }

    /// <summary>Gün olayları: her 3. dükkân günü küçük bir sürpriz (görsel + jeton). Sipariş kurallarını değiştirmez.</summary>
    public static class DayEvent
    {
        public static readonly string[] All = { "yagmur", "parti", "yildiz" };
        /// <summary>O günün olayı ("" = olay yok). 3., 6., 9.… günler; 1. sezonun finali (10. gün) kendi kutlamasıyla kalır.</summary>
        public static string Of(int day) => day >= 3 && day % 3 == 0 && !Season.Finale(day) ? All[(day / 3 - 1) % All.Length] : "";
        /// <summary>Müşteri başına ek jeton: yağmurlu gün her doğru teslim +2; yıldız gecesi ilk denemede +3.</summary>
        public static int PerCustomer(string ev, bool firstTry) => ev == "yagmur" ? 2 : ev == "yildiz" && firstTry ? 3 : 0;
        /// <summary>Gün sonu ek jeton: parti günü +15.</summary>
        public static int DayBonus(string ev) => ev == "parti" ? 15 : 0;
    }

    /// <summary>Müşteri albümü: her hayvanın mutlu müşteri sayısı; 5 / 15 / 30'da ödül (bağ + uzun hedef).</summary>
    public static class Album
    {
        public static readonly int[] Steps = { 5, 15, 30 };
        public static readonly int[] Rewards = { 10, 20, 40 };
        public static int Count(Profile p, string animal) => p.Happy.TryGetValue(animal, out var n) ? n : 0;
        public static void Add(Profile p, string animal) { if (!string.IsNullOrEmpty(animal)) p.Happy[animal] = Count(p, animal) + 1; }
        /// <summary>Alınabilir ödüller (hayvan, basamak 0..2).</summary>
        public static List<(string animal, int step)> Claimable(Profile p)
        {
            var list = new List<(string, int)>();
            foreach (var a in Dukkan.Animals)
                for (int i = 0; i < Steps.Length; i++)
                    if (Count(p, a) >= Steps[i] && !p.AlbumGot.Contains(a + ":" + i)) list.Add((a, i));
            return list;
        }
        /// <summary>Ödülü al: jeton eklenir; alınmışsa 0.</summary>
        public static int Claim(Profile p, string animal, int step)
        {
            if (step < 0 || step >= Steps.Length || Count(p, animal) < Steps[step] || !p.AlbumGot.Add(animal + ":" + step)) return 0;
            p.Coins += Rewards[step]; return Rewards[step];
        }
        /// <summary>Hayvanın bir sonraki basamağı (hepsi bittiyse -1).</summary>
        public static int NextStep(Profile p, string animal) { for (int i = 0; i < Steps.Length; i++) if (!p.AlbumGot.Contains(animal + ":" + i)) return i; return -1; }
    }

    /// <summary>Haftalık tema: dükkâna hava (kar, yıldız, kabarcık, çiçek) ve atölyeye haftanın rengi. Tema rengiyle yapılan ilk tasarım +15.</summary>
    public static class WeekTheme
    {
        public static readonly (string id, string color)[] All = { ("kis", "blue"), ("uzay", "purple"), ("deniz", "green"), ("bahar", "yellow") };
        public const int Coins = 15;
        static int Week(DateTime now) => CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(now, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday) + now.Year * 53;
        public static string Of(DateTime now) => All[Week(now) % All.Length].id;
        public static string ColorOf(DateTime now) => All[Week(now) % All.Length].color;
        public static string Key(DateTime now) => "wtheme:" + Week(now);
        /// <summary>Tasarım haftanın renginde mi ve bu hafta ödül alınmadı mı: ödül verilir.</summary>
        public static int OnDesign(Profile p, Design d, DateTime now)
        {
            if (d.Color != ColorOf(now) || !p.SeenIntros.Add(Key(now))) return 0;
            p.Coins += Coins; return Coins;
        }
    }

    /// <summary>Ebeveynin satın alabileceği jeton paketleri (tüketilebilir; yalnız ebeveyn kilidinin arkasında).</summary>
    public static class CoinPacks
    {
        public static readonly (string id, int coins)[] All = { ("minikfabrika.coins.s", 150), ("minikfabrika.coins.m", 400), ("minikfabrika.coins.l", 1000) };
        public static bool Is(string productId) => All.Any(x => x.id == productId);
        public static int CoinsOf(string productId) => All.FirstOrDefault(x => x.id == productId).coins;
        /// <summary>Jetonu ver. Aynı işlem iki kez gelirse (mağaza yeniden gönderirse) ikinci kez verilmez.</summary>
        public static bool Grant(Profile p, string productId, string tx)
        {
            int c = CoinsOf(productId);
            if (c <= 0) return false;
            if (!string.IsNullOrEmpty(tx) && !p.CoinTx.Add(tx)) return false;
            if (p.CoinTx.Count > 60) p.CoinTx.Remove(p.CoinTx.OrderBy(x => x).First());
            p.Coins += c; p.CoinsBought += c; return true;
        }
    }

    /// <summary>Jeton yetmeyince çocuğa gösterilecek en hızlı kazanma yolu ve tahmini ödüller.</summary>
    public static class CoinWays
    {
        /// <summary>Kazanma yolları (sırayla gösterilir): fabrika bölümü, dükkân günü, atölye tasarımı, oyun odası.</summary>
        public static List<(string way, int coins)> For(Profile p)
        {
            var l = new List<(string, int)>
            {
                ("shop", Dukkan.CustomersPerDay * Dukkan.CoinsRight + Dukkan.CoinsDay),
                ("factory", 15 + Kasaba.FactoryBonus(p)),
            };
            if (!p.SeenIntros.Contains("atl2.first:" + DateTime.Now.ToString("yyyy-MM-dd"))) l.Add(("atelier", Tasarim.FirstOfDayCoins));
            if (Tasarim.Order(p) != null) l.Insert(0, ("order", Tasarim.OrderCoins));
            l.Add(("playroom", 6));
            return l;
        }
    }
}
