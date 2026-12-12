using System;
using System.Collections.Generic;
using System.Linq;

namespace MinikFabrika.Core
{
    /// <summary>
    /// Atölye (serbest kurma): başarısızlık cezası yok, sipariş yok. İki sandık (A üstte, B altta) ve her şeyi alan sepet.
    /// Çocuk sandığın malzemesini seçer, açtığı makineleri yerleştirir; sepete ne düşerse onun yaptığı oyuncaktır.
    /// </summary>
    public static class Atolye
    {
        public const string Id = "atolye";
        public const int W = 6, H = 6, Emits = 3, UnlockAfterLevel = 3;
        public static readonly Pos SourceA = new Pos(0, 1), SourceB = new Pos(0, 4), Basket = new Pos(5, 2);

        /// <summary>Sandık malzemeleri (şekil_renk). "" = boş sandık.</summary>
        public static readonly string[] Materials =
        {
            "ham_none", "teker_none",
            "top_none", "top_red", "top_blue", "top_yellow", "top_green",
            "blok_none", "blok_red", "blok_blue", "blok_yellow", "blok_green",
            "govde_none", "govde_red", "govde_blue", "govde_yellow", "govde_green",
        };
        public static readonly string[] CutTargets = { "top", "blok", "govde" };
        public static readonly string[] Colors = { "red", "blue", "yellow", "green" };
        public static readonly string[] Machines = { CellType.Cutter, CellType.Painter, CellType.Joiner };

        /// <summary>Atölye artık serbest tasarım alanı: baştan açık.</summary>
        public static bool IsOpen(Profile p) => true;

        /// <summary>Makine atölyede kullanılabilir mi: tanıtıldığı bölüm bitirildiyse.</summary>
        public static bool MachineOpen(Profile p, string kind)
        {
            var intro = Catalog.NewElementIntro.FirstOrDefault(kv => kv.Value == kind);
            return intro.Value == null || p.P(Profile.LevelId(intro.Key)).Stars > 0;
        }

        /// <summary>Malzeme açık mı: teker birleştiriciyle, gövde kesiciyle, renkliler boyacıyla açılır.</summary>
        public static bool MaterialOpen(Profile p, string key)
        {
            var (shape, color) = Split(key);
            if (shape == "teker") return MachineOpen(p, CellType.Joiner);
            if (shape == "govde" && !MachineOpen(p, CellType.Cutter)) return false;
            return color == "none" || MachineOpen(p, CellType.Painter);
        }

        public static (string shape, string color) Split(string key)
        {
            if (string.IsNullOrEmpty(key)) return (null, null);
            int i = key.LastIndexOf('_');
            return i < 0 ? (key, "none") : (key.Substring(0, i), key.Substring(i + 1));
        }

        public static Level Build(string a, string b)
        {
            var lv = new Level { Id = Id, W = W, H = H };
            lv.Cells.Add(Source(SourceA, a));
            lv.Cells.Add(Source(SourceB, b));
            lv.Cells.Add(new Cell { X = Basket.X, Y = Basket.Y, T = CellType.Output, AcceptShape = "*", AcceptColor = "none", Count = 1, Locked = true });
            lv.Inventory[CellType.Belt] = 30;
            lv.Inventory[CellType.Corner] = 12;
            foreach (var m in Machines) lv.Inventory[m] = 3;
            lv.Order.Add(new OrderLine { Shape = "*", Color = "none", Count = 1 });
            return lv;
        }

        /// <summary>
        /// Atölye görevleri: serbest kurmadan önce sırayla yapılan küçük hedefler (ilerleme hissi).
        /// İlki tamamen rehberli: çocuk parlayan kareye dokunur, doğru parça kendiliğinden gelir.
        /// Makinesi henüz açılmamış görev atlanır; hepsi bitince atölye serbest kalır.
        /// </summary>
        public sealed class Mission
        {
            public string Id, A, B; public string[] Targets, Needs; public Cell[] Solution;
        }

        public static readonly Mission[] Missions =
        {
            new Mission { Id = "m1", A = "top_red", B = "", Targets = new[] { "top_red" }, Needs = new string[0],
                Solution = new[] { Cell.Belt(1, 1, 'E'), Cell.Belt(2, 1, 'E'), Cell.Belt(3, 1, 'E'), Cell.Corner(4, 1, 'W', 'S'), Cell.Belt(4, 2, 'E') } },
            new Mission { Id = "m2", A = "ham_none", B = "", Targets = new[] { "top_none" }, Needs = new[] { CellType.Cutter },
                Solution = new[] { Cell.Belt(1, 1, 'E'), M(CellType.Cutter, 2, 1, "top", null), Cell.Belt(3, 1, 'E'), Cell.Corner(4, 1, 'W', 'S'), Cell.Belt(4, 2, 'E') } },
            new Mission { Id = "m3", A = "top_none", B = "", Targets = new[] { "top_blue" }, Needs = new[] { CellType.Painter },
                Solution = new[] { Cell.Belt(1, 1, 'E'), Cell.Belt(2, 1, 'E'), M(CellType.Painter, 3, 1, null, "blue"), Cell.Corner(4, 1, 'W', 'S'), Cell.Belt(4, 2, 'E') } },
            new Mission { Id = "m4", A = "ham_none", B = "", Targets = new[] { "blok_yellow" }, Needs = new[] { CellType.Cutter, CellType.Painter },
                Solution = new[] { Cell.Belt(1, 1, 'E'), M(CellType.Cutter, 2, 1, "blok", null), M(CellType.Painter, 3, 1, null, "yellow"), Cell.Corner(4, 1, 'W', 'S'), Cell.Belt(4, 2, 'E') } },
            new Mission { Id = "m5", A = "top_red", B = "top_blue", Targets = new[] { "top_red", "top_blue" }, Needs = new string[0],
                Solution = new[] { Cell.Belt(1, 1, 'E'), Cell.Belt(2, 1, 'E'), Cell.Belt(3, 1, 'E'), Cell.Corner(4, 1, 'W', 'S'), Cell.Belt(4, 2, 'E'),
                                   Cell.Belt(1, 4, 'E'), Cell.Belt(2, 4, 'E'), Cell.Belt(3, 4, 'E'), Cell.Corner(4, 4, 'W', 'N'), Cell.Belt(4, 3, 'N') } },
        };

        private static Cell M(string kind, int x, int y, string to, string color)
        {
            var c = NewMachine(kind, x, y, 'E');
            if (to != null) c.To = to; if (color != null) c.Color = color;
            return c;
        }

        /// <summary>Sıradaki açık görev (makineleri açılmış olan ilk tamamlanmamış), yoksa null = serbest atölye.</summary>
        public static Mission Current(Profile p)
        {
            for (int i = p.WorkshopStage; i < Missions.Length; i++)
                if (Missions[i].Needs.All(n => MachineOpen(p, n))) return Missions[i];
            return null;
        }
        public static int MissionNo(Mission m) => Array.IndexOf(Missions, m) + 1;

        public static Level BuildMission(Mission m)
        {
            var lv = Build(m.A, m.B);
            lv.Solution.AddRange(m.Solution.Select(c => c.Clone()));
            lv.Order.Clear();
            foreach (var t in m.Targets) { var (sh, co) = Split(t); lv.Order.Add(new OrderLine { Shape = sh, Color = co, Count = 1 }); }
            return lv;
        }

        /// <summary>Görev tamam mı: sepete hedef oyuncakların hepsi düştü.</summary>
        public static bool MissionDone(Mission m, IEnumerable<string> made) => m.Targets.All(t => made.Contains(t));

        /// <summary>Görev bitti: bir sonrakine geç (atlanan görevler de geçilir).</summary>
        public static void Advance(Profile p, Mission m) => p.WorkshopStage = Math.Max(p.WorkshopStage, Array.IndexOf(Missions, m) + 1);

        /// <summary>Sepetin hedefi: dolu sandık sayısı kadar (birleştirici varsa bir eksik) oyuncak — en az 1.</summary>
        public static void SetBasketGoal(Level lv, IEnumerable<Cell> placed)
        {
            int sources = lv.Cells.Count(c => c.T == CellType.Source && c.Count > 0);
            bool join = placed.Any(c => c.T == CellType.Joiner);
            var basket = lv.Cells.First(c => c.T == CellType.Output);
            basket.Count = Math.Max(1, (join ? Math.Max(1, sources - 1) : sources) * Emits);
        }

        private static Cell Source(Pos p, string key)
        {
            var (shape, color) = Split(key);
            return new Cell
            {
                X = p.X, Y = p.Y, T = CellType.Source, Dir = 'E', Locked = true,
                EmitShape = shape ?? "ham", EmitColor = color ?? "none",
                Count = shape == null ? 0 : Emits, Every = 3, Start = p == SourceB ? 1 : 0,
            };
        }

        /// <summary>Yeni yerleştirilen makine için varsayılan ayar.</summary>
        public static Cell NewMachine(string kind, int x, int y, char dir) => new Cell
        {
            X = x, Y = y, T = kind, Dir = dir,
            To = kind == CellType.Cutter ? "top" : null,
            Color = kind == CellType.Painter ? "red" : "none",
            Recipe = kind == CellType.Joiner ? "araba" : null,
        };

        /// <summary>Makinenin seçeneğini sıradakine geçir (kesici hedefi, boyacı rengi).</summary>
        public static void CycleOption(Cell c)
        {
            if (c.T == CellType.Cutter) c.To = CutTargets[(Array.IndexOf(CutTargets, c.To) + 1) % CutTargets.Length];
            else if (c.T == CellType.Painter) c.Color = Colors[(Array.IndexOf(Colors, c.Color) + 1) % Colors.Length];
        }
    }

    /// <summary>Sürpriz sipariş: bazı bölümlerden sonra, o bölümün renkleri değişmiş bonus hâli; ödül parlak oyuncak.</summary>
    public static class Surprise
    {
        public static readonly int[] AfterLevels = { 8, 10, 12 };
        public static string Id(int n) => $"s_{n:000}";

        /// <summary>Fabrikada bekleyen sürpriz (bitirilen ama henüz oynanmamış), yoksa 0.</summary>
        public static int Pending(Profile p)
        {
            foreach (var n in AfterLevels)
                if (p.P(Profile.LevelId(n)).Stars > 0 && p.P(Id(n)).Stars == 0) return n;
            return 0;
        }

        /// <summary>Renk değişimi: kırmızı→mavi→sarı→yeşil→kırmızı. Tüm renk alanlarına tutarlı uygulanır; çözüm aynen geçerli kalır.</summary>
        public static string Shift(string c)
        {
            int i = Array.IndexOf(Atolye.Colors, c);
            return i < 0 ? c : Atolye.Colors[(i + 1) % Atolye.Colors.Length];
        }

        public static Level Build(Level baseLv)
        {
            var lv = new Level
            {
                Id = Id(baseLv.Number), W = baseLv.W, H = baseLv.H, Par = baseLv.Par, UstaPar = baseLv.UstaPar,
                TicksToSolve = baseLv.TicksToSolve, Inventory = new Dictionary<string, int>(baseLv.Inventory),
                Prefill = baseLv.Prefill.ToList(), Beat = baseLv.Beat,
            };
            Cell S(Cell c) { var n = c.Clone(); n.EmitColor = Shift(n.EmitColor); n.AcceptColor = Shift(n.AcceptColor); n.Color = Shift(n.Color); return n; }
            lv.Cells = baseLv.Cells.Select(S).ToList();
            lv.Start = baseLv.Start.Select(S).ToList();
            lv.StartSolution = baseLv.StartSolution.Select(S).ToList();
            lv.Solution = baseLv.Solution.Select(S).ToList();
            lv.Order = baseLv.Order.Select(o => new OrderLine { Shape = o.Shape, Color = Shift(o.Color), Count = o.Count }).ToList();
            var o0 = lv.Order[0];
            lv.Reward = "gift:" + Catalog.ToyKey(o0.Shape, o0.Color);
            return lv;
        }
    }
}
