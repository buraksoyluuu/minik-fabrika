using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace MinikFabrika.Core
{
    /// <summary>
    /// Hediye kutusu: yalnız oynayarak kazanılan jetonla (ya da haftada bir bedava) açılır; gerçek parayla satılmaz.
    /// Her açılış, henüz sahip olunmayan bir şapka / dükkân süsü / oyun odası teması verir (tekrar yok).
    /// İçerik listesi açmadan önce gösterilir; koleksiyon bitince kutu kapanır.
    /// </summary>
    public static class Gift
    {
        public const int Cost = 60;

        /// <summary>Kutudan çıkabilecekler: "shop:sapka_kep", "theme:uzay" biçiminde.</summary>
        public static List<string> Pool(Profile p) =>
            Dukkan.Upgrades.Select(u => u.id).Where(id => !p.ShopOwned.Contains(id)).Select(id => "shop:" + id)
                .Concat(Catalog.PlayThemes.Select(t => t.id).Where(id => !p.HasFull && !p.PlayThemes.Contains(id)).Select(id => "theme:" + id))
                .ToList();

        /// <summary>ISO hafta anahtarı (2026-W50): her hafta bir bedava kutu.</summary>
        public static string WeekKey(DateTime local)
        {
            var cal = CultureInfo.InvariantCulture.Calendar;
            int w = cal.GetWeekOfYear(local, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
            return local.Year.ToString(CultureInfo.InvariantCulture) + "-W" + w.ToString("00", CultureInfo.InvariantCulture);
        }

        public static bool FreeReady(Profile p, DateTime local) => Pool(p).Count > 0 && p.GiftWeek != WeekKey(local);
        public static bool CanBuy(Profile p) => Pool(p).Count > 0 && p.Coins >= Cost;

        /// <summary>Kutuyu açar: bedavaysa haftayı işaretler, değilse jeton düşer. Çıkan ödülün anahtarını döner (yoksa null).</summary>
        public static string Open(Profile p, DateTime local, Random rng)
        {
            var pool = Pool(p);
            if (pool.Count == 0) return null;
            bool free = p.GiftWeek != WeekKey(local);
            if (!free && p.Coins < Cost) return null;
            if (free) p.GiftWeek = WeekKey(local); else p.Coins -= Cost;
            var prize = pool[rng.Next(pool.Count)];
            var id = prize.Substring(prize.IndexOf(':') + 1);
            if (prize.StartsWith("shop:")) p.ShopOwned.Add(id); else p.PlayThemes.Add(id);
            p.GiftsOpened++;
            return prize;
        }
    }
}
