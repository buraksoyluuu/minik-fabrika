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
    public static class Dukkan
    {
        public const int CustomersPerDay = 5;
        public const int CoinsRight = 5, CoinsFirstTry = 3, CoinsWrong = 1, CoinsDay = 10;
        public static readonly string[] Animals = { "kedi", "ayi", "tavsan", "kurbaga", "penguen", "tilki" };
        public static readonly string[] Primary = { "red", "blue", "yellow" };

        public static bool Yellow(int day) => day >= 2;
        public static bool Mixing(int day) => day >= 3;
        public static bool Cars(int day) => day >= 4;
        public static bool TwoToys(int day) => day >= 5;
        public static bool Glitter(int day) => day >= 6;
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
            if (day == 2) return all.Where(k => k.EndsWith("_yellow")).ToList();
            if (day == 3) return all.Where(k => k.EndsWith("_orange") || k.EndsWith("_purple") || k.EndsWith("_green")).ToList();
            if (day == 4) return all.Where(k => k.StartsWith("araba_")).ToList();
            return all;
        }

        private static Random Rng(int day, int index) => new Random(day * 7919 + index * 104729 + 17);

        /// <summary>Günün index'inci (0 tabanlı) müşterisinin siparişi: 1 ya da 2 oyuncak anahtarı.</summary>
        public static List<string> Order(int day, int index)
        {
            if (day <= 1 && index == 0) return new List<string> { "top_red" };   // ilk oyuncak: kes + boya
            var r = Rng(day, index);
            var pool = index == 0 ? Showcase(day) : Makeable(day);
            int pick = r.Next(pool.Count);
            if (index > 0 && pool.Count > 1 && pool[pick] == Base(Order(day, index - 1)[0])) pick = (pick + 1) % pool.Count;   // art arda aynı sipariş gelmez
            var first = pool[pick];
            var o = new List<string> { first };
            bool two = TwoToys(day) && (index == 0 && day == 5 || r.Next(100) < Math.Min(60, 25 + (day - 5) * 5));
            if (two)
            {
                var rest = Makeable(day).Where(k => k != first).ToList();
                o.Add(rest[r.Next(rest.Count)]);
            }
            if (Glitter(day))
                for (int i = 0; i < o.Count; i++)
                    if (day == 6 && index == 0 && i == 0 || r.Next(100) < 35) o[i] += "!";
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
            return n == 2 ? "yellow" : n == 3 ? "mix" : n == 4 ? "car" : n == 5 ? "two" : n == 6 ? "glitter" : null;
        }

        public static int Stars(int perfect) => perfect >= CustomersPerDay ? 3 : perfect >= 3 ? 2 : 1;
        public static int DayBonus(int perfect) => CoinsDay + Stars(perfect) * 5;
    }
}
