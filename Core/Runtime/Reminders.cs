using System;
using System.Collections.Generic;
using System.Linq;

namespace MinikFabrika.Core
{
    /// <summary>
    /// Yerel hatırlatma planı (sunucu yok, kişisel veri yok). Vida, çocuğun kaldığı yere göre hikâyeli bir çağrı yapar.
    /// Plan her açılış/arka plana geçişte baştan kurulur ve en fazla <see cref="Days"/> gün ileriye gider:
    /// çocuk bir hafta açmazsa hatırlatmalar kendiliğinden biter (ısrar yok).
    /// Mod: 0 kapalı, 1 akşam, 2 sabah + akşam, 3 sabah + öğle + akşam. Gece ve okul saati yok (öğle yalnız hafta sonu).
    /// </summary>
    public static class Reminders
    {
        public const int Days = 5;
        public static readonly (int h, int m)[] Slots = { (8, 15), (12, 45), (18, 30) };

        public sealed class Note { public DateTime At; public string Key; public string Arg; public int N1, N2; }

        public static IEnumerable<int> SlotsFor(int mode) =>
            mode == 1 ? new[] { 2 } : mode == 2 ? new[] { 0, 2 } : mode >= 3 ? new[] { 0, 1, 2 } : new int[0];

        /// <summary>Hikâye anahtarı: kaldığı kata göre ("push.k2" = Şekerci kazanları soğudu…), ara ara hediye/oyun odası.</summary>
        public static (string key, string arg) Story(Profile p, int i, bool giftReady)
        {
            if (giftReady && i % 3 == 1) return ("push.gift", null);
            if (i % 4 == 3 && p.ShopToys.Count > 0) return ("push.play", null);
            int f = 1;
            foreach (var fl in Catalog.Floors) if (p.FloorOpen(fl.floor) && !p.FloorDone(fl.floor)) { f = fl.floor; break; }
            if (Catalog.Floors.All(fl => p.FloorDone(fl.floor))) return ("push.workshop", null);
            return ("push.k" + f + (i % 2 == 0 ? "" : "b"), Catalog.Floor(f).name);
        }

        public static List<Note> Plan(Profile p, int mode, DateTime now)
        {
            var list = new List<Note>();
            var slots = SlotsFor(mode).ToArray();
            if (slots.Length == 0) return list;
            int i = 0;
            for (int d = 0; d <= Days; d++)
            {
                var day = now.Date.AddDays(d);
                bool weekend = day.DayOfWeek == DayOfWeek.Saturday || day.DayOfWeek == DayOfWeek.Sunday;
                foreach (var s in slots)
                {
                    if (s == 1 && !weekend) continue;   // hafta içi öğle: okul saati
                    var at = day.AddHours(Slots[s].h).AddMinutes(Slots[s].m);
                    if (at < now.AddHours(3)) continue;  // az önce oynadı: aynı gün hemen çağırma
                    // 1.6.5: pazar akşamı ebeveyne haftalık özet (yerel; sunucu yok): tasarım ve mutlu müşteri sayısı
                    if (s == 2 && day.DayOfWeek == DayOfWeek.Sunday && (p.DesignsMade > 0 || p.Happy.Count > 0))
                    {
                        list.Add(new Note { At = at, Key = "push.week", N1 = p.DesignsMade, N2 = p.Happy.Values.Sum() });
                        continue;
                    }
                    var (k, a) = Story(p, i++, Gift.FreeReady(p, at));
                    list.Add(new Note { At = at, Key = k, Arg = a });
                }
            }
            return list;
        }
    }
}
