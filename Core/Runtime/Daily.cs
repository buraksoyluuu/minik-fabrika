using System;
using System.Collections.Generic;
using System.Linq;

namespace MinikFabrika.Core
{
    /// <summary>
    /// Her gün gelmek için sebepler (cezasız): günün 3 görevi + sandık, 7 günlük Vida takvimi, Vida'nın dileği (renk),
    /// ebeveyn için haftalık özet sayaçları. Gün kaçırılırsa hiçbir şey sıfırlanmaz; takvim kaldığı yerden devam eder.
    /// Kişisel veri yok: yalnız cihazdaki sayaçlar.
    /// </summary>
    public static class Daily
    {
        public const int BasketNeed = 5, ChestCoins = 15;
        /// <summary>Takvim ödülleri (jeton); 7. gün: bedava hediye kutusu + jeton.</summary>
        public static readonly int[] Calendar = { 5, 5, 10, 10, 15, 15, 20 };

        public static string Key(DateTime t) => t.ToString("yyyy-MM-dd");

        /// <summary>Yeni güne geç: görev sayaçları sıfırlanır, Vida'nın dileği (birincil renk) seçilir; hafta değiştiyse haftalık sayaçlar.</summary>
        public static void Roll(Profile p, DateTime now)
        {
            var today = Key(now);
            if (p.DayKey != today)
            {
                p.DayKey = today; p.DOrders = 0; p.DBaskets = 0; p.DWish = false; p.DClaimed = false; p.GoldToday = 0;
                Bag.Count(p, "days", 1, now);   // ebeveyn özeti: bu hafta oynanan gün (tek sayaç kaynağı: Bag.Week)
                p.Wish = Dukkan.Primary[(now.DayOfYear + now.Year) % Dukkan.Primary.Length];
            }
            var wk = Gift.WeekKey(now);
            if (p.WeekStat != wk) { p.WeekStat = wk; p.WOrders = 0; p.WShop = 0; p.WBaskets = 0; p.WDays = 0; }
        }

        public sealed class Task { public string Key; public int Have, Need; public bool Done => Have >= Need; }

        public static List<Task> Tasks(Profile p) => new List<Task>
        {
            new Task { Key = "daily.t_order", Have = Math.Min(1, p.DOrders), Need = 1 },
            new Task { Key = "daily.t_wish", Have = p.DWish ? 1 : 0, Need = 1 },
            new Task { Key = "daily.t_basket", Have = Math.Min(BasketNeed, p.DBaskets), Need = BasketNeed },
        };

        public static bool AllDone(Profile p) => Tasks(p).All(t => t.Done);
        public static bool CanClaim(Profile p) => AllDone(p) && !p.DClaimed;

        public static int Claim(Profile p)
        {
            if (!CanClaim(p)) return 0;
            p.DClaimed = true; p.Coins += ChestCoins; return ChestCoins;
        }

        // ---- olaylar ----
        public static void OnOrder(Profile p, IEnumerable<string> colors, DateTime now)
        {
            Roll(p, now); p.DOrders++; p.WOrders++;
            if (colors.Contains(p.Wish)) p.DWish = true;
        }
        public static void OnShopToy(Profile p, string color, DateTime now)
        {
            Roll(p, now); p.WShop++; Bag.Count(p, "shop", 1, now);
            if (color == p.Wish) p.DWish = true;
        }
        public static void OnBasket(Profile p, DateTime now) { Roll(p, now); p.DBaskets++; p.WBaskets++; Bag.Count(p, "baskets", 1, now); }

        // ---- Vida takvimi ----
        public static bool CalendarReady(Profile p, DateTime now) => p.CalLast != Key(now);

        /// <summary>Bugünün takvim hediyesi: jeton (7. gün: hediye kutusu da bedava olur). Döner: (gün 1..7, jeton).</summary>
        public static (int day, int coins) ClaimCalendar(Profile p, DateTime now)
        {
            if (!CalendarReady(p, now)) return (0, 0);
            Roll(p, now);
            int d = p.CalDay % Calendar.Length, c = Calendar[d];
            p.Coins += c; p.CalLast = Key(now); p.CalDay = d + 1; p.WDays++;
            if (d == Calendar.Length - 1) { p.GiftWeek = ""; p.CalDay = 0; }   // 7. gün: bu haftanın hediye kutusu yeniden bedava
            return (d + 1, c);
        }
    }
}
