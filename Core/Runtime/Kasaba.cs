using System;
using System.Collections.Generic;
using System.Linq;

namespace MinikFabrika.Core
{
    /// <summary>
    /// Minik Kasaba: ana ekrandaki her bina (Dükkân, Fabrika, Atölye, Oyun Odası, Vitrin) 1–3 seviye.
    /// Bir seviye, o binada yapılan işle "hazır" olur; çocuk jetonla inşa eder (gerçek para yok).
    /// Kasaba seviyesi = binaların kazandığı seviyelerin toplamı (0–10); atölyeye yeni parçalar açar.
    /// </summary>
    public static class Kasaba
    {
        public const int MaxLevel = 3;
        public static readonly string[] Buildings = { "dukkan", "fabrika", "atolye", "oyun", "vitrin" };
        /// <summary>Seviye 2 ve 3 için jeton bedeli.</summary>
        public static int Cost(int toLevel) => toLevel == 2 ? 40 : toLevel == 3 ? 90 : 0;
        /// <summary>Kasaba seviyesinin açtığı atölye parçaları.</summary>
        public static readonly (string part, int town)[] PartGates = { ("gozluk", 2), ("kulak", 4), ("kuyruk", 6) };

        public static int LevelOf(Profile p, string b) => p.Town.TryGetValue(b, out var l) ? Math.Max(1, Math.Min(MaxLevel, l)) : 1;
        public static int TownLevel(Profile p) => Buildings.Sum(b => LevelOf(p, b) - 1);

        /// <summary>Binanın ilerleme ölçüsü (çocuğun o binada yaptığı iş).</summary>
        public static int Progress(Profile p, string b)
        {
            switch (b)
            {
                case "dukkan": return Math.Max(0, p.ShopDay - 1);                       // kapanan gün
                case "fabrika": return p.Levels.Values.Count(l => l.Stars > 0);          // biten bölüm
                case "atolye": return Math.Max(p.DesignsMade, p.Designs.Count);         // üretilen tasarım
                case "oyun": return p.PlayRounds;                                        // oyun odası turu
                case "vitrin": return Buildings.Where(x => x != "vitrin").Sum(x => LevelOf(p, x) - 1);   // diğer binaların büyümesi
            }
            return 0;
        }

        /// <summary>Bir sonraki seviye için gereken ilerleme.</summary>
        public static int Need(string b, int toLevel)
        {
            bool two = toLevel == 2;
            switch (b)
            {
                case "dukkan": return two ? 3 : 10;
                case "fabrika": return two ? 6 : 16;
                case "atolye": return two ? 3 : 8;
                case "oyun": return two ? 3 : 10;
                case "vitrin": return two ? 2 : 5;
            }
            return int.MaxValue;
        }

        public enum State { Max, NotReady, NeedCoins, Ready }

        public static State StateOf(Profile p, string b)
        {
            int l = LevelOf(p, b);
            if (l >= MaxLevel) return State.Max;
            if (Progress(p, b) < Need(b, l + 1)) return State.NotReady;
            return p.Coins < Cost(l + 1) ? State.NeedCoins : State.Ready;
        }

        /// <summary>İnşa et: hazırsa jeton düşer, seviye artar. Dönen liste: bu büyümeyle açılan atölye parçaları.</summary>
        public static bool Build(Profile p, string b, out List<string> newParts)
        {
            newParts = new List<string>();
            if (StateOf(p, b) != State.Ready) return false;
            int l = LevelOf(p, b);
            var closed = PartGates.Where(g => !PartGateOpen(p, g.part)).Select(g => g.part).ToList();
            p.Coins -= Cost(l + 1);
            p.Town[b] = l + 1;
            foreach (var part in closed) if (PartGateOpen(p, part)) newParts.Add(part);
            // oyun odası büyüdü: sahip olunmayan ilk tema hediye (her binanın kendi ödülü var)
            LastTheme = null;
            if (b == "oyun") foreach (var t in Catalog.PlayThemes) if (!p.PlayThemes.Contains(t.id)) { p.PlayThemes.Add(t.id); LastTheme = t.id; break; }
            return true;
        }

        /// <summary>Kasaba seviyesi bu parçayı açtı mı (kapısı olmayan parça için true).</summary>
        public static bool PartGateOpen(Profile p, string part)
        {
            foreach (var g in PartGates) if (g.part == part) return TownLevel(p) >= g.town || (AtolyeGate(part) > 0 && LevelOf(p, "atolye") >= AtolyeGate(part));
            return true;
        }
        /// <summary>1.6.1: atölyeyi büyütmek parçayı hemen getirir (gözlük 2. seviye, kulak 3. seviye); eski kasaba eşiği de geçerli kalır.</summary>
        public static int AtolyeGate(string part) => part == "gozluk" ? 2 : part == "kulak" ? 3 : 0;
        /// <summary>Oyun odası büyüyünce hediye edilen tema (son inşaatta; yoksa null).</summary>
        public static string LastTheme;
        /// <summary>Fabrika büyüdükçe her yeni bitirilen bölüm +1/+2 jeton.</summary>
        public static int FactoryBonus(Profile p) => LevelOf(p, "fabrika") - 1;
        /// <summary>Dükkân büyüdükçe gün sonu ödülü +5/+10 jeton.</summary>
        public static int ShopBonus(Profile p) => (LevelOf(p, "dukkan") - 1) * 5;
        public static int PartGate(string part) { foreach (var g in PartGates) if (g.part == part) return g.town; return 0; }

        /// <summary>Vitrinde sergilenebilecek favori sayısı (seviye başına 3).</summary>
        public static int FavSlots(Profile p) => LevelOf(p, "vitrin") * 3;
        public static int FavCount(Profile p) => p.Designs.Count(d => d.Fav);

        /// <summary>Favori aç/kapat; vitrin doluysa false.</summary>
        public static bool ToggleFav(Profile p, Design d)
        {
            if (d.Fav) { d.Fav = false; return true; }
            if (FavCount(p) >= FavSlots(p)) return false;
            d.Fav = true; return true;
        }

        /// <summary>Sokakta yürüyen tasarımlar: önce favoriler, sonra en yeniler (en fazla n).</summary>
        public static List<Design> Walkers(Profile p, int n) =>
            p.Designs.Where(d => d.Fav).Concat(p.Designs.Where(d => !d.Fav)).Take(n).ToList();
    }
}
