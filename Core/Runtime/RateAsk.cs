using System;
using System.Globalization;

namespace MinikFabrika.Core
{
    /// <summary>
    /// Mağaza puanı isteme kuralı. Soru çocuğa değil ebeveyne gider (ebeveyn kilidi arkasında sistem penceresi).
    /// Ancak oyun gerçekten oynandıktan sonra sorulur: ilk açılıştan en az 2 takvim günü geçmiş, yeterli başarı
    /// (sipariş + müşteri + yıldız) birikmiş olmalı. En çok 2 kez, aralarında en az 30 gün; ebeveyn puanlamaya
    /// gittiyse bir daha sorulmaz.
    /// </summary>
    public static class RateAsk
    {
        public const int MaxAsks = 2, GapDays = 30, MinDays = 2, MinWins = 12;
        private const string Fmt = "yyyy-MM-dd";

        public static int Wins(Profile p) => p.OrdersDone + p.ShopServed + p.StarsTotal;

        public static bool Should(Profile p, DateTime now)
        {
            if (p.RateDone || p.RateAsks >= MaxAsks) return false;
            if (Wins(p) < MinWins) return false;
            if (!DateTime.TryParseExact(p.FirstSeen, Fmt, CultureInfo.InvariantCulture, DateTimeStyles.None, out var first)) return false;
            if ((now.Date - first.Date).TotalDays < MinDays) return false;
            if (DateTime.TryParseExact(p.RateLast, Fmt, CultureInfo.InvariantCulture, DateTimeStyles.None, out var last)
                && (now.Date - last.Date).TotalDays < GapDays) return false;
            return true;
        }

        /// <summary>Kart gösterildi (ebeveyn "sonra" dese de sayılır).</summary>
        public static void Asked(Profile p, DateTime now) { p.RateAsks++; p.RateLast = now.ToString(Fmt, CultureInfo.InvariantCulture); }

        /// <summary>Ebeveyn kilidini geçip puanlamaya gitti: bir daha sorulmaz.</summary>
        public static void Done(Profile p) => p.RateDone = true;
    }
}
