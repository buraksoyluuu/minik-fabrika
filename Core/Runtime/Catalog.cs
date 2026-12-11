using System.Collections.Generic;
using System.Linq;

namespace MinikFabrika.Core
{
    public sealed class ToySet { public string Id; public int Floor; public List<(string toy, int level)> Items; public string Costume; }
    public sealed class DecorItem { public string Key, SlotType; public int Cost; }
    public sealed class DecorSlot { public int Number; public string Type; }

    /// <summary>Kat 1 içeriği: setler, dekor, yeni öğe tanıtımları (data/README).</summary>
    public static class Catalog
    {
        public const int Floor1Levels = 20;
        /// <summary>Fabrika katları: numara, ilk bölüm, bölüm sayısı, ad anahtarı, sahne. Bölüm numaraları katlar boyunca sürer (21 = Kat 2'nin 1. bölümü).</summary>
        public static readonly (int floor, int first, int count, string name, string scene, string id)[] Floors =
        {
            (1, 1, 20, "factory.floor1_name", "kat1", "k1"),
            (2, 21, 12, "factory.floor2_name", "kat2", "k2"),
            (3, 33, 12, "factory.floor3_name", "kat3", "k3"),
        };
        public static int TotalLevels => Floors.Sum(f => f.count);
        public static int FloorOf(int n) { foreach (var f in Floors) if (n >= f.first && n < f.first + f.count) return f.floor; return Floors[Floors.Length - 1].floor; }
        public static (int floor, int first, int count, string name, string scene, string id) Floor(int f) => Floors.First(x => x.floor == f);
        public static int LastOf(int f) { var x = Floor(f); return x.first + x.count - 1; }
        /// <summary>Ekranda gösterilen bölüm numarası: katın içindeki sıra (Kat 2'nin ilki "Bölüm 1").</summary>
        public static int Display(int n) => n - Floor(FloorOf(n)).first + 1;
        public const int WorkshopUnlockLevel = 20;
        /// <summary>Yıldız kapısı: katın en çok yıldızının üçte ikisi (12 bölüm → 24★). Ödül bir kez.</summary>
        public static int StarGoal(int f) => Floor(f).count * 2;
        public const int StarGateCoins = 40;
        /// <summary>Oyun odası temaları: kimlik, jeton bedeli (oda = varsayılan, ücretsiz).</summary>
        /// <summary>Oyun odası süper oyuncakları (yalnız kazanılan jetonla): sepette 2 kat puan, Vida onlarla özel oynar.</summary>
        public static readonly (string id, int cost)[] SuperToys = { ("roket", 60), ("robot", 90), ("gokkusagi", 120) };
        /// <summary>Kupa: oyun odasında her 5 tur bir kupa; kupa arttıkça sepet hızlı kayar, ağzı daralır.</summary>
        public const int RoundsPerCup = 5;
        public static readonly (string id, int cost)[] PlayThemes = { ("oda", 0), ("orman", 40), ("deniz", 60), ("uzay", 80) };

        public static readonly ToySet ToyShop = new ToySet
        {
            Id = "oyuncakci", Floor = 1, Costume = "tulum",
            Items = new List<(string, int)> { ("top_red", 1), ("top_blue", 3), ("blok_none", 4), ("blok_blue", 7), ("top_yellow", 8), ("blok_red", 10) },
        };
        public static readonly ToySet Cars = new ToySet
        {
            Id = "arabalar", Floor = 2, Costume = null,
            Items = new List<(string, int)> { ("araba_none", 11), ("araba_red", 13), ("araba_blue", 20) },
        };
        public static readonly ToySet Trains = new ToySet
        {
            Id = "trenler", Floor = 3, Costume = null,
            Items = new List<(string, int)> { ("vagon_green", 41), ("vagon_yellow", 42) },
        };
        public static readonly ToySet[] Sets = { ToyShop, Cars, Trains };

        public static string ToyKey(string shape, string color) => $"{shape}_{color ?? "none"}";

        public static readonly string[] SlotTypes = { "zemin", "duvar", "tavan", "oyuncak", "pencere" };
        public static readonly int[] TierCost = { 30, 45, 70 };

        public static readonly DecorItem[] DecorItems =
        {
            new DecorItem { Key = "zemin_saksi", SlotType = "zemin", Cost = 30 }, new DecorItem { Key = "zemin_bayraklar", SlotType = "zemin", Cost = 45 }, new DecorItem { Key = "zemin_ayicik", SlotType = "zemin", Cost = 70 }, new DecorItem { Key = "zemin_tren", SlotType = "zemin", Cost = 90 },
            new DecorItem { Key = "duvar_saat", SlotType = "duvar", Cost = 30 }, new DecorItem { Key = "duvar_poster", SlotType = "duvar", Cost = 45 }, new DecorItem { Key = "duvar_alet", SlotType = "duvar", Cost = 70 }, new DecorItem { Key = "duvar_resim", SlotType = "duvar", Cost = 90 },
            new DecorItem { Key = "tavan_balon", SlotType = "tavan", Cost = 30 }, new DecorItem { Key = "tavan_avize", SlotType = "tavan", Cost = 45 }, new DecorItem { Key = "tavan_flama", SlotType = "tavan", Cost = 70 }, new DecorItem { Key = "tavan_yildizlar", SlotType = "tavan", Cost = 90 },
            new DecorItem { Key = "oyuncak_kule", SlotType = "oyuncak", Cost = 30 }, new DecorItem { Key = "oyuncak_roket", SlotType = "oyuncak", Cost = 45 }, new DecorItem { Key = "oyuncak_radyo", SlotType = "oyuncak", Cost = 70 }, new DecorItem { Key = "oyuncak_ordek", SlotType = "oyuncak", Cost = 90 },
            new DecorItem { Key = "pencere_perde", SlotType = "pencere", Cost = 30 }, new DecorItem { Key = "pencere_cicek", SlotType = "pencere", Cost = 45 }, new DecorItem { Key = "pencere_yildiz", SlotType = "pencere", Cost = 70 }, new DecorItem { Key = "pencere_gokkusagi", SlotType = "pencere", Cost = 90 },
        };

        /// <summary>15 yuva; numara ve tip görsel kitteki kat1_slots.json ile aynı.</summary>
        public static readonly DecorSlot[] Slots = Enumerable.Range(1, 15).Select(n => new DecorSlot
        {
            Number = n,
            Type = n <= 3 ? "zemin" : n <= 6 ? "duvar" : n <= 9 ? "tavan" : n <= 12 ? "oyuncak" : "pencere",
        }).ToArray();

        public static IEnumerable<DecorItem> ItemsFor(string slotType) => DecorItems.Where(i => i.SlotType == slotType);
        public static DecorItem Item(string key) => DecorItems.FirstOrDefault(i => i.Key == key);

        /// <summary>Bir yeni öğe, ilk geçtiği bölümden önce tanıtılır.</summary>
        public static readonly Dictionary<int, string> NewElementIntro = new Dictionary<int, string>
        {
            [3] = "corner", [4] = "cutter", [6] = "painter", [9] = "wall", [11] = "joiner", [21] = "splitter", [33] = "bridge", [41] = "vagon",
        };
    }
}
