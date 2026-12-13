using System;
using System.Linq;

namespace MinikFabrika.Core
{
    /// <summary>
    /// Oyun bütünlüğü: Vida'nın "sıradaki adım" önerisi. Fabrikada üret → dükkânda sat → jetonla kasabayı büyüt →
    /// atölyede tasarla → dükkânda sat / vitrine koy → oyun odasında oyna. Ana ekran ve sonuç ekranları bunu kullanır.
    /// </summary>
    public static class Sirada
    {
        /// <summary>Anahtar: build, order, sell, shop, atelier, vitrin, factory, playroom.</summary>
        public static string Next(Profile p, DateTime now)
        {
            if (Kasaba.Buildings.Any(b => Kasaba.StateOf(p, b) == Kasaba.State.Ready)) return "build";
            if (Tasarim.Order(p) != null) return "order";
            if (p.Designs.Any(d => !d.Sold)) return "sell";
            if (Season.DoneToday(p, now) == 0) return "shop";
            if (Kasaba.FavCount(p) < Kasaba.FavSlots(p) && p.Designs.Any(d => !d.Fav)) return "vitrin";
            if (p.Designs.Count == 0 || p.Designs.All(d => d.Sold)) return "atelier";
            return p.Levels.Values.Count(l => l.Stars > 0) < 6 ? "factory" : "playroom";
        }

        public const int SellCoins = 10;
        /// <summary>İlk satılmamış tasarım (en yeni).</summary>
        public static int FirstUnsold(Profile p) => p.Designs.FindIndex(d => !d.Sold);
        /// <summary>Dükkânda tasarım satışı: müşteri alır (+10), oyuncak rafta kalır (kopyası satıldı).</summary>
        public static bool Sell(Profile p, int index)
        {
            if (index < 0 || index >= p.Designs.Count || p.Designs[index].Sold) return false;
            p.Designs[index].Sold = true; p.Coins += SellCoins; return true;
        }
    }
}
