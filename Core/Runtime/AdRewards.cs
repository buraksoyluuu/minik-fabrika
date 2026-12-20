using System;
using System.Globalization;

namespace MinikFabrika.Core
{
    /// <summary>
    /// İsteğe bağlı ödüllü reklamın çocuk dostu sınırları: ilk 3 gün hiç yok, günde en çok 5 ödüllü reklam,
    /// "jeton yetmedi +15" günde en çok 3, "haftanın oyuncağı" 2 reklamla ve önceden gösterilir (rastgele değil).
    /// Reklamsız alan aile ödülü reklamsız alır (aynı sınırlarla).
    /// </summary>
    public static class AdRewards
    {
        public const int FirstDay = 3, DailyMax = 5, TopUpCoins = 15, TopUpPerDay = 3, WeekAds = 2;

        static string Day(DateTime now) => now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        public static string Week(DateTime now) => now.Year + "-" + CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(now, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);

        static void Roll(Profile p, DateTime now)
        {
            if (p.AdDay != Day(now)) { p.AdDay = Day(now); p.AdsToday = 0; p.TopUpsToday = 0; p.InterToday = 0; }
            if (p.AdWeek != Week(now)) { p.AdWeek = Week(now); p.WeekAdsDone = 0; p.WeekClaimed = false; }
        }

        public static bool Open(Profile p) => p.ShopDay >= FirstDay;

        // ---- geçiş reklamı: yalnız doğal molalarda (gün sonu, bölüm sonu, tur sonu, üretim sonrası) ----
        // 1.6.1: sıklık uzaktan ayarlanır (Remote Config: ad_gap_sec, ad_first_sec, ad_max_day, ad_max_day_young)
        // 1.6.2: günlük üst sınır yarıya indi (8–10 yaş 5, 7 yaş altı 3) ve geçiş reklamı yalnız doğal molalarda (gün/bölüm/tur sonu)
        // 1.6.5: oyun kaydında her ~2 dakikada bir tam ekran reklam akışı kırıyordu → arada en az 4 dk, her oturumun ilk 5 dk reklamsız
        public static int InterGapSec = 240, InterFirstSec = 300, InterMax = 5, InterMaxYoung = 3;
        /// <summary>Geçiş reklamı gösterilebilen yerler; diğerleri (satış sonrası, üretim sonrası) kalktı.</summary>
        public static readonly string[] InterPlaces = { "day_end", "level_done", "level_next", "play_round" };
        public static bool InterPlace(string placement) => Array.IndexOf(InterPlaces, placement) >= 0;
        /// <summary>İsteğe bağlı ödüllü reklam 7 yaşından küçüklere hiç gösterilmez (ödülü reklamsız alırlar ya da düğme görünmez).</summary>
        public static bool RewardedAllowed(Profile p) => !(p.KidAge > 0 && p.KidAge < 7);
        /// <summary>Geçiş reklamı gösterilebilir mi: yalnız doğal molalarda çağrılır; yeni oyuncuda ilk 5 dakika yok,
        /// iki reklam arası en az 2 dakika, günde en çok 5 (7 yaş altı 3). secSinceLast: son reklamdan ya da oturum başından beri.</summary>
        public static bool InterAllowed(Profile p, DateTime now, long secSinceLast, bool firstInSession = false)
        {
            Roll(p, now);
            if (p.FirstSeen == "") p.FirstSeen = Day(now);
            bool young = p.KidAge > 0 && p.KidAge < 7;
            bool brandNew = p.FirstSeen == Day(now) && p.ShopDay <= 1;
            // oturumun ilk reklamı da (her açılışta) en erken 5. dakikada
            return p.InterToday < (young ? InterMaxYoung : InterMax) && secSinceLast >= (brandNew || firstInSession ? Math.Max(InterFirstSec, InterGapSec) : InterGapSec);
        }
        /// <summary>İlk açılış gününü kaydet (uygulama açılışında çağrılır).</summary>
        public static void Seen(Profile p, DateTime now) { if (p.FirstSeen == "") p.FirstSeen = Day(now); }
        public static void CountInter(Profile p, DateTime now) { Roll(p, now); p.InterToday++; }
        public static bool CanTopUp(Profile p, DateTime now) { Roll(p, now); return Open(p) && p.TopUpsToday < TopUpPerDay && p.AdsToday < DailyMax; }
        /// <summary>Jeton yetmedi: +15 (reklam izlendikten ya da reklamsız ailede hemen).</summary>
        public static bool TopUp(Profile p, DateTime now)
        {
            if (!CanTopUp(p, now)) return false;
            p.TopUpsToday++; p.AdsToday++; p.Coins += TopUpCoins; return true;
        }
        /// <summary>Diğer isteğe bağlı ödüllü reklamlar (oyun odası +5) için günlük sınır.</summary>
        public static bool CanOther(Profile p, DateTime now) { Roll(p, now); return Open(p) && p.AdsToday < DailyMax; }
        public const int PlayAdCoins = 5;
        /// <summary>Gün sonu ×2 de günlük sınırdan sayılır.</summary>
        public static void CountOther(Profile p, DateTime now) { Roll(p, now); p.AdsToday++; }

        public static bool WeekOpen(Profile p, DateTime now) { Roll(p, now); return Open(p) && !p.WeekClaimed; }
        public static bool CanWeekAd(Profile p, DateTime now) { Roll(p, now); return WeekOpen(p, now) && p.AdsToday < DailyMax; }
        /// <summary>Haftanın oyuncağı için bir reklam daha; 2. reklamda oyuncak rafa gelir (true).</summary>
        public static bool WeekAd(Profile p, DateTime now)
        {
            if (!CanWeekAd(p, now)) return false;
            p.AdsToday++; p.WeekAdsDone++;
            if (p.WeekAdsDone < WeekAds) return false;
            Claim(p, now); return true;
        }
        /// <summary>Reklamsız aile: tek dokunuşla.</summary>
        public static bool WeekFree(Profile p, DateTime now) { if (!WeekOpen(p, now)) return false; Claim(p, now); return true; }
        static void Claim(Profile p, DateTime now)
        {
            p.WeekClaimed = true;
            var d = Weekly(now); d.Day = Day(now);
            p.Designs.Insert(0, d);
            if (Kasaba.FavCount(p) < Kasaba.FavSlots(p)) d.Fav = true;
            while (p.Designs.Count > Tasarim.MaxSaved) { int i = p.Designs.FindLastIndex(x => !x.Fav); p.Designs.RemoveAt(i < 0 ? p.Designs.Count - 1 : i); }
        }

        /// <summary>Haftanın oyuncağı: haftaya göre belli (herkese aynı, önceden görünür). Paket parçası kullanmaz.</summary>
        public static Design Weekly(DateTime now)
        {
            int w = CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(now, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday) + now.Year * 53;
            var r = new Random(w * 7919);
            string[] bodies = { "top", "blok", "govde", "vagon" };
            var d = new Design { Body = bodies[r.Next(bodies.Length)], Color = Tasarim.Colors[r.Next(6)], Name = r.Next(Tasarim.NameCount) };
            d.Parts.Add(new DesignPart { K = "goz", X = 0, Y = 0.15f, S = 0.9f });
            d.Parts.Add(new DesignPart { K = "agiz", X = 0, Y = -0.3f, S = 0.55f });
            string[] hats = { "sapka_tac", "sapka_sihir", "pervane", "sapka_cicek", "anten", "sapka_fiyonk" };
            d.Parts.Add(new DesignPart { K = hats[r.Next(hats.Length)], X = 0, Y = 0.85f, S = 1f, C = Tasarim.Colors[r.Next(6)] });
            if (r.Next(2) == 0) { var c = Tasarim.Colors[r.Next(6)]; d.Parts.Add(new DesignPart { K = "kanat", X = -0.85f, Y = 0.1f, C = c }); d.Parts.Add(new DesignPart { K = "kanat", X = 0.85f, Y = 0.1f, C = c }); }
            else { d.Parts.Add(new DesignPart { K = "yildiz", X = 0.6f, Y = 0.55f, S = 0.5f, C = "yellow" }); d.Parts.Add(new DesignPart { K = "kalp", X = -0.6f, Y = 0.55f, S = 0.45f, C = "red" }); }
            return d;
        }
    }
}
