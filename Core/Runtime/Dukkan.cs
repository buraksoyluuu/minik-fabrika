using System;
using System.Collections.Generic;
using System.Linq;

namespace MinikFabrika.Core
{
    /// <summary>
    /// Vida'nın Oyuncak Dükkânı (5–10 yaş ana oyun): müşteri bir oyuncak ister, çocuk parçayı keser, boyar,
    /// tekerlek takar ve verir. Plan/başarısızlık yok; yanlış oyuncak komik bir tepki ve küçük ödül getirir.
    /// Gün = 5 müşteri; her gün yeni bir şey açılır (renk, karışım, araba, çift sipariş, yeni müşteri).
    /// </summary>
    /// <summary>
    /// Dükkân sezonu: 10 günlük bir yay (her gün bir yenilik, 10. gün Büyük Açılış). Sonraki sezon fabrikada bir kat
    /// bitince açılır (iki mod birbirini besler). Günde en çok 3 dükkân günü: sonrası "yarın gel" (sağlıklı süre + geri dönme sebebi).
    /// </summary>
    public static class Season
    {
        public const int Len = 10, DailyMax = 3, FinaleCoins = 30;
        public static int Of(int day) => (Math.Max(1, day) - 1) / Len + 1;
        public static int DayIn(int day) => (Math.Max(1, day) - 1) % Len + 1;
        public static bool Finale(int day) => DayIn(day) == Len;
        /// <summary>Bu sezonu açmak için bitmesi gereken fabrika katı (0 = koşul yok). Kat sayısı 3: sonrası hep 3.</summary>
        public static int NeedFloor(int season) => season <= 1 ? 0 : Math.Min(season - 1, 3);
        public static bool Open(Profile p, int day) { int f = NeedFloor(Of(day)); return f == 0 || p.FloorDone(f); }
        private static string Today(DateTime now) => now.ToString("yyyy-MM-dd");
        public static int DoneToday(Profile p, DateTime now) => p.ShopDaysDate == Today(now) ? p.ShopDaysToday : 0;
        /// <summary>Günlük sınır kaldırıldı (ürün kararı): dükkân hep açık; sayaç yalnız analitik için tutulur.</summary>
        public static bool ClosedToday(Profile p, DateTime now) => false;
        /// <summary>Gün bitti: günlük sayaç; sezon finali ise sezon sayısı artar. Dönen: sezon bitti mi.</summary>
        public static bool OnDayDone(Profile p, int day, DateTime now)
        {
            if (p.ShopDaysDate != Today(now)) { p.ShopDaysDate = Today(now); p.ShopDaysToday = 0; }
            p.ShopDaysToday++;
            if (!Finale(day)) return false;
            p.ShopSeasons = Math.Max(p.ShopSeasons, Of(day));
            p.Coins += FinaleCoins;
            return true;
        }
    }

    public static class Dukkan
    {
        public const int CustomersPerDay = 5;
        /// <summary>Büyük sipariş: belirli günlerde günün son müşterisi kalabalık bir sipariş getirir (bol jeton).</summary>
        public const int CoinsBig = 15;
        public static int BigDay => Tier == 0 ? 6 : 4;
        public static bool IsBig(int day, int index) => day >= BigDay && day % 3 == BigDay % 3 && index == CustomersPerDay - 1;
        /// <summary>Fabrika kolisine girebilen oyuncak: dükkânda yapılabilen biçim ve renkte olmalı.</summary>
        public static bool CrateOk(string key)
        {
            var (shape, color) = Atolye.Split(key);
            return (shape == "top" || shape == "blok" || shape == "araba") && color != null && color != "none";
        }
        public const int CoinsRight = 5, CoinsFirstTry = 3, CoinsWrong = 1, CoinsDay = 10, CoinsHurry = 5, CoinsNewToy = 3;
        /// <summary>Koleksiyondaki olası oyuncak sayısı: 4 şekil × 7 renk (boyasız dahil) × simli/simsiz.</summary>
        public const int TotalToys = 4 * 7 * 2;

        /// <summary>Jetonla alınanlar: müşteri şapkaları ve dükkân süsleri (id, fiyat).</summary>
        public static readonly (string id, int cost)[] Upgrades =
        {
            ("sapka_parti", 30), ("sapka_kep", 50), ("sus_saksi", 60), ("sapka_fiyonk", 80),
            ("sus_flama", 100), ("sapka_cicek", 120), ("sapka_tac", 160), ("sapka_sihir", 200),
        };
        public static bool IsHat(string id) => id.StartsWith("sapka_");

        /// <summary>Müşterinin taktığı şapka (sahip olunanlardan; yoksa null). Her müşteride değişir.</summary>
        public static string Hat(IEnumerable<string> owned, int day, int index)
        {
            var hats = owned.Where(IsHat).OrderBy(x => x).ToList();
            return hats.Count == 0 ? null : hats[Rng(day, index + 70).Next(hats.Count)];
        }

        /// <summary>Müşterinin huyu: sevdiği renk (kurbağa yeşil, penguen mavi, tilki turuncu); diğerlerinde null.</summary>
        public static string Favorite(string animal) => animal == "kurbaga" ? "green" : animal == "penguen" ? "blue" : animal == "tilki" ? "orange" : null;

        /// <summary>Aceleci müşteri: tilki her zaman; 3. günden sonra ara sıra başkaları. Süre dolarsa ceza yok, bonus kaçar.</summary>
        public static bool Hurry(int day, int index) => Tier != 0 && !IsBig(day, index) && day >= 2 && (Customer(day, index) == "tilki" || day >= 3 && Rng(day, index + 90).Next(100) < (Tier == 2 ? 40 : 20));
        public static float HurrySeconds(int day, int index) => (13 + 8 * (Order(day, index).Count - 1) + (Cars(day) ? 3 : 0) + (Glitter(day) ? 2 : 0)) * (Tier == 2 ? 0.85f : 1f);
        public static readonly string[] Animals = { "kedi", "ayi", "tavsan", "kurbaga", "penguen", "tilki" };
        public static readonly string[] Primary = { "red", "blue", "yellow" };

        /// <summary>
        /// Yaş katmanı: 0 = 5–6 (yavaş açılım, tek oyuncak, ışık hep açık, acele yok), 1 = 7–9 (standart),
        /// 2 = 10–12 (hızlı açılım, çift/üçlü sipariş, sık acele, tarif zamanla gizlenir). Dükkân açılırken profilden ayarlanır.
        /// </summary>
        public static int Tier = 1;
        public static int TierFor(int kidAge) => kidAge <= 0 ? 1 : kidAge <= 6 ? 0 : kidAge <= 9 ? 1 : 2;

        // yeniliklerin ilk açıldığı gün (katmana göre)
        public static int YellowDay => Tier == 0 ? 3 : Tier == 2 ? 1 : 2;
        public static int MixDay => Tier == 0 ? 5 : Tier == 2 ? 2 : 3;
        public static int CarsDay => Tier == 0 ? 7 : Tier == 2 ? 3 : 4;
        public static int TwoDay => Tier == 0 ? int.MaxValue : Tier == 2 ? 4 : 5;
        public static int GlitterDay => Tier == 0 ? 9 : Tier == 2 ? 4 : 6;
        public static int ThreeDay => Tier == 2 ? 6 : int.MaxValue;

        public static bool Yellow(int day) => day >= YellowDay;
        public static bool Mixing(int day) => day >= MixDay;
        public static bool Cars(int day) => day >= CarsDay;
        public static bool TwoToys(int day) => day >= TwoDay;
        public static bool Glitter(int day) => day >= GlitterDay;
        public static bool ThreeToys(int day) => day >= ThreeDay;
        /// <summary>Simli oyuncak anahtarı "top_red!" biçimindedir.</summary>
        public static bool Shiny(string key) => key.EndsWith("!");
        public static string Base(string key) => key.TrimEnd('!');
        /// <summary>Verilen oyuncak siparişi karşılar mı: şekil+renk aynı; sim istendiyse simli olmalı (fazladan sim sorun değil).</summary>
        public static bool Matches(string want, string given) => Base(want) == Base(given) && (!Shiny(want) || Shiny(given));
        public static int AnimalsOpen(int day) => Math.Min(Animals.Length, 2 + day);

        public static string[] Buckets(int day) => Yellow(day) ? Primary : new[] { "red", "blue" };
        public static string[] CutShapes(int day) => Cars(day) ? new[] { "top", "blok", "govde" } : new[] { "top", "blok" };

        /// <summary>İki ana rengin karışımı; karışmıyorsa null.</summary>
        public static string Mix(string a, string b)
        {
            if (a == b) return a;
            bool Has(string x) => a == x || b == x;
            if (Has("red") && Has("yellow")) return "orange";
            if (Has("blue") && Has("yellow")) return "green";
            if (Has("red") && Has("blue")) return "purple";
            return null;
        }

        /// <summary>Kovaya batırınca yeni renk: boyasız → kova rengi; ana renk + başka ana renk → karışım (açıksa); diğer durumda üstüne boyanır.</summary>
        public static string Paint(string current, string bucket, bool mixing)
        {
            if (string.IsNullOrEmpty(current) || current == "none" || !mixing) return bucket;
            return Array.IndexOf(Primary, current) >= 0 ? Mix(current, bucket) ?? bucket : bucket;
        }

        /// <summary>O gün yapılabilen (sipariş edilebilen) oyuncaklar.</summary>
        public static List<string> Makeable(int day)
        {
            var colors = Buckets(day).ToList();
            if (Mixing(day)) { colors.Add("orange"); colors.Add("purple"); if (Yellow(day)) colors.Add("green"); }
            var shapes = new List<string> { "top", "blok" };
            if (Cars(day)) shapes.Add("araba");
            return shapes.SelectMany(s => colors.Select(c => Catalog.ToyKey(s, c))).ToList();
        }

        /// <summary>O gün ilk kez açılan şeyi gösteren oyuncaklar (günün ilk müşterisi bunu ister).</summary>
        private static List<string> Showcase(int day)
        {
            var all = Makeable(day);
            if (day == CarsDay) return all.Where(k => k.StartsWith("araba_")).ToList();
            if (day == MixDay) return all.Where(k => k.EndsWith("_orange") || k.EndsWith("_purple") || k.EndsWith("_green")).ToList();
            if (day == YellowDay && day > 1) return all.Where(k => k.EndsWith("_yellow")).ToList();
            return all;
        }

        private static Random Rng(int day, int index) => new Random(day * 7919 + index * 104729 + 17);

        /// <summary>Günün index'inci (0 tabanlı) müşterisinin siparişi: 1 ya da 2 oyuncak anahtarı.</summary>
        public static List<string> Order(int day, int index)
        {
            if (day <= 1 && index == 0) return new List<string> { "top_red" };   // ilk oyuncak: kes + boya
            if (IsBig(day, index))
            {
                // büyük sipariş: 3 oyuncak (5–6 yaş: 2), parlak yok; o güne kadar yapılabilenlerden farklı üçü
                var rb = Rng(day, index + 300);
                var bpool = Makeable(day).ToList();
                var big = new List<string>();
                int want = Tier == 0 ? 2 : 3;
                while (big.Count < want && bpool.Count > 0) { int i = rb.Next(bpool.Count); big.Add(bpool[i]); bpool.RemoveAt(i); }
                return big;
            }
            var r = Rng(day, index);
            var pool = index == 0 ? Showcase(day) : Makeable(day);
            int pick = r.Next(pool.Count);
            if (index > 0 && pool.Count > 1 && pool[pick] == Base(Order(day, index - 1)[0])) pick = (pick + 1) % pool.Count;   // art arda aynı sipariş gelmez
            var first = pool[pick];
            // huy: bu müşteri sevdiği rengi ister (o gün yapılabiliyorsa ve bir önceki siparişle aynı olmayacaksa)
            string fav = index > 0 ? Favorite(Customer(day, index)) : null;
            if (fav != null && r.Next(100) < 75)
            {
                string alt = first.Substring(0, first.LastIndexOf('_') + 1) + fav;
                if (Makeable(day).Contains(alt) && alt != Base(Order(day, index - 1)[0])) first = alt;
            }
            var o = new List<string> { first };
            bool two = TwoToys(day) && (index == 0 && day == TwoDay || r.Next(100) < Math.Min(Tier == 2 ? 75 : 60, 25 + (day - TwoDay) * (Tier == 2 ? 10 : 5)));
            if (two)
            {
                var rest = Makeable(day).Where(k => k != first).ToList();
                o.Add(rest[r.Next(rest.Count)]);
                if (ThreeToys(day) && (index == 0 && day == ThreeDay || r.Next(100) < 30))
                {
                    rest = rest.Where(k => k != o[1]).ToList();
                    o.Add(rest[r.Next(rest.Count)]);
                }
            }
            if (Glitter(day))
                for (int i = 0; i < o.Count; i++)
                    if (day == GlitterDay && index == 0 && i == 0 && day != CarsDay || r.Next(100) < 35) o[i] += "!";
            return o;
        }

        public static string Customer(int day, int index)
        {
            int open = AnimalsOpen(day);
            if (index == 0) return day >= 2 && day <= 4 ? Animals[open - 1] : Animals[Rng(day, 50).Next(open)];   // yeni açılan müşteri günü başlatır
            int pick = Rng(day, index + 50).Next(open);
            if (Animals[pick] == Customer(day, index - 1)) pick = (pick + 1) % open;   // art arda aynı müşteri gelmez
            return Animals[pick];
        }

        /// <summary>Gün sonunda yarın ne açılacak (ekranda gösterilir): "yellow" | "mix" | "car" | "two" | "glitter" | null.</summary>
        public static string Tomorrow(int day)
        {
            int n = day + 1;
            return n == CarsDay ? "car" : n == MixDay ? "mix" : n == YellowDay ? "yellow" : n == TwoDay ? "two" : n == GlitterDay ? "glitter" : n == ThreeDay ? "three" : null;
        }

        public static int Stars(int perfect) => perfect >= CustomersPerDay ? 3 : perfect >= 3 ? 2 : 1;
        public static int DayBonus(int perfect) => CoinsDay + Stars(perfect) * 5;
        /// <summary>1.6.5: dükkân süsleri (şapka/saksı/flama) gün sonunda her biri +2 jeton: süs alınca dükkân daha çok kazanır.</summary>
        public static int DecorBonus(Profile p) => Upgrades.Count(u => p.ShopOwned.Contains(u.id)) * 2;
    }
}
