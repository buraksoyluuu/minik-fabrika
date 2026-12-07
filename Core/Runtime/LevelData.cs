using System;
using System.Collections.Generic;
using System.Globalization;

namespace MinikFabrika.Core
{
    /// <summary>Izgara konumu. (0,0) sol üst; x sağa, y aşağı.</summary>
    public readonly struct Pos : IEquatable<Pos>
    {
        public readonly int X, Y;
        public Pos(int x, int y) { X = x; Y = y; }
        public bool Equals(Pos o) => X == o.X && Y == o.Y;
        public override bool Equals(object o) => o is Pos p && Equals(p);
        public override int GetHashCode() => X * 397 ^ Y;
        public static bool operator ==(Pos a, Pos b) => a.Equals(b);
        public static bool operator !=(Pos a, Pos b) => !a.Equals(b);
        public Pos Step(char d) { var v = Dirs.Vec(d); return new Pos(X + v.X, Y + v.Y); }
        public override string ToString() => $"({X},{Y})";
    }

    public static class Dirs
    {
        public const string All = "NESW";
        public static Pos Vec(char d)
        {
            switch (d)
            {
                case 'N': return new Pos(0, -1);
                case 'E': return new Pos(1, 0);
                case 'S': return new Pos(0, 1);
                case 'W': return new Pos(-1, 0);
                default: throw new ArgumentException("yön: " + d);
            }
        }
        public static char Opp(char d) => d == 'N' ? 'S' : d == 'S' ? 'N' : d == 'E' ? 'W' : 'E';
        /// <summary>Saat yönünde 90°.</summary>
        public static char Cw(char d) => d == 'N' ? 'E' : d == 'E' ? 'S' : d == 'S' ? 'W' : 'N';
    }

    public static class CellType
    {
        public const string Wall = "wall", Source = "source", Output = "output", Belt = "belt", Corner = "corner",
            Cutter = "cutter", Painter = "painter", Joiner = "joiner", Splitter = "splitter", Bridge = "bridge", Timer = "timer";
        public static bool IsMachine(string t) => t == Cutter || t == Painter || t == Joiner || t == Splitter || t == Timer;
        public static bool IsPlayerPiece(string t) => t == Belt || t == Corner || t == Bridge;
    }

    /// <summary>Izgaradaki bir hücre (sabit hücre ya da oyuncu parçası). Alanlar tipe göre doludur.</summary>
    public sealed class Cell
    {
        public int X, Y;
        public string T;
        public char Dir, In, Out, DirMatch, DirElse;
        public string EmitShape = "ham", EmitColor = "none";
        public int Count = 1, Every = 2, Start, Period = 2;
        public string AcceptShape, AcceptColor = "none";
        public string To, Color = "none", Recipe;
        public bool Locked;
        public Pos P => new Pos(X, Y);

        public Cell Clone() => (Cell)MemberwiseClone();

        public static Cell Belt(int x, int y, char d) => new Cell { X = x, Y = y, T = CellType.Belt, Dir = d };
        public static Cell Corner(int x, int y, char i, char o) => new Cell { X = x, Y = y, T = CellType.Corner, In = i, Out = o };
        public static Cell Bridge(int x, int y) => new Cell { X = x, Y = y, T = CellType.Bridge };

        /// <summary>Köşenin 8 yönelimi (giriş, çıkış); dokunuş sıradakine geçer. Sıra çözücüdeki ile aynı.</summary>
        public static readonly (char In, char Out)[] CornerOrients =
            { ('N','E'), ('N','W'), ('E','S'), ('E','N'), ('S','E'), ('S','W'), ('W','S'), ('W','N') };

        /// <summary>Dokunuş: bant saat yönünde 90°, köşe sıradaki yönelim.</summary>
        public void RotateCw()
        {
            if (T == CellType.Belt) Dir = Dirs.Cw(Dir);
            else if (T == CellType.Corner)
            {
                int i = Array.FindIndex(CornerOrients, o => o.In == In && o.Out == Out);
                var n = CornerOrients[(i + 1) % CornerOrients.Length];
                In = n.In; Out = n.Out;
            }
        }

        public bool SameShapeAs(Cell o) => o != null && o.T == T && o.X == X && o.Y == Y &&
            (T == CellType.Belt ? o.Dir == Dir : T == CellType.Corner ? (o.In == In && o.Out == Out) : true);

        internal static char D(object v) => v is string s && s.Length > 0 ? s[0] : '\0';
        internal static int I(object v, int def) => v == null ? def : Convert.ToInt32(v, CultureInfo.InvariantCulture);

        public static Cell FromJson(Dictionary<string, object> j)
        {
            var c = new Cell
            {
                X = I(j["x"], 0), Y = I(j["y"], 0), T = (string)j["t"],
                Dir = j.TryGetValue("dir", out var d) ? D(d) : '\0',
                In = j.TryGetValue("in", out var i) ? D(i) : '\0',
                Out = j.TryGetValue("out", out var o) ? D(o) : '\0',
                DirMatch = j.TryGetValue("dirMatch", out var dm) ? D(dm) : '\0',
                DirElse = j.TryGetValue("dirElse", out var de) ? D(de) : '\0',
                Count = j.TryGetValue("count", out var n) ? I(n, 1) : 1,
                Every = j.TryGetValue("every", out var e) ? I(e, 2) : 2,
                Start = j.TryGetValue("start", out var st) ? I(st, 0) : 0,
                Period = j.TryGetValue("period", out var pr) ? I(pr, 2) : 2,
                To = j.TryGetValue("to", out var to) ? (string)to : null,
                Color = j.TryGetValue("color", out var col) ? (string)col : "none",
                Recipe = j.TryGetValue("recipe", out var r) ? (string)r : null,
                Locked = j.TryGetValue("locked", out var l) && l is bool b && b,
            };
            if (j.TryGetValue("emit", out var em) && em is Dictionary<string, object> emd)
            {
                c.EmitShape = (string)emd["shape"];
                c.EmitColor = emd.TryGetValue("color", out var ec) ? (string)ec : "none";
            }
            if (j.TryGetValue("accepts", out var ac) && ac is Dictionary<string, object> acd)
            {
                c.AcceptShape = (string)acd["shape"];
                c.AcceptColor = acd.TryGetValue("color", out var acc) ? (string)acc : "none";
            }
            return c;
        }

        public Dictionary<string, object> ToJson()
        {
            var j = new Dictionary<string, object> { ["x"] = X, ["y"] = Y, ["t"] = T };
            if (T == CellType.Corner) { j["in"] = In.ToString(); j["out"] = Out.ToString(); }
            else if (Dir != '\0') j["dir"] = Dir.ToString();
            if (To != null) j["to"] = To;                       // atölye makine ayarları
            if (Color != null && Color != "none") j["color"] = Color;
            if (Recipe != null) j["recipe"] = Recipe;
            return j;
        }
    }

    public sealed class OrderLine { public string Shape, Color; public int Count; }

    public sealed class Level
    {
        public string Id;
        public int W, H, Par, UstaPar, TicksToSolve;
        public List<OrderLine> Order = new List<OrderLine>();
        public List<Cell> Cells = new List<Cell>();
        public Dictionary<string, int> Inventory = new Dictionary<string, int>();
        public List<Cell> Start = new List<Cell>();
        public List<Cell> StartSolution = new List<Cell>();
        public List<Cell> Solution = new List<Cell>();
        public List<Pos> Prefill = new List<Pos>();
        public string NewElement, Beat, Reward;

        public int Number => int.TryParse(Id.Substring(Id.LastIndexOf('_') + 1), out var n) ? n : 0;

        public Cell FixedAt(Pos p)
        {
            foreach (var c in Cells) if (c.X == p.X && c.Y == p.Y) return c;
            return null;
        }

        public static Level Parse(string json) => FromJson((Dictionary<string, object>)MiniJson.Parse(json));

        public static Level FromJson(Dictionary<string, object> j)
        {
            var lv = new Level
            {
                Id = (string)j["id"],
                W = Cell.I(j["w"], 0), H = Cell.I(j["h"], 0),
                Par = j.TryGetValue("par", out var p) ? Cell.I(p, 0) : 0,
                UstaPar = j.TryGetValue("ustaPar", out var u) ? Cell.I(u, 0) : 0,
                TicksToSolve = j.TryGetValue("ticksToSolve", out var tt) ? Cell.I(tt, 0) : 0,
                NewElement = j.TryGetValue("newElement", out var ne) ? ne as string : null,
                Beat = j.TryGetValue("beat", out var be) ? be as string : null,
                Reward = j.TryGetValue("reward", out var rw) ? rw as string : null,
            };
            if (lv.W < 4 || lv.W > 8 || lv.H < 4 || lv.H > 8) throw new FormatException("ızgara boyutu");
            foreach (Dictionary<string, object> o in (List<object>)j["order"])
                lv.Order.Add(new OrderLine { Shape = (string)o["shape"], Color = (string)o["color"], Count = Cell.I(o["count"], 1) });
            foreach (Dictionary<string, object> c in (List<object>)j["cells"]) lv.Cells.Add(Cell.FromJson(c));
            foreach (var kv in (Dictionary<string, object>)j["inventory"]) lv.Inventory[kv.Key] = Cell.I(kv.Value, 0);
            if (j.TryGetValue("start", out var s)) foreach (Dictionary<string, object> c in (List<object>)s) lv.Start.Add(Cell.FromJson(c));
            if (j.TryGetValue("startSolution", out var ss)) foreach (Dictionary<string, object> c in (List<object>)ss) lv.StartSolution.Add(Cell.FromJson(c));
            if (j.TryGetValue("solution", out var so)) foreach (Dictionary<string, object> c in (List<object>)so) lv.Solution.Add(Cell.FromJson(c));
            if (j.TryGetValue("prefill", out var pf)) foreach (Dictionary<string, object> c in (List<object>)pf) lv.Prefill.Add(new Pos(Cell.I(c["x"], 0), Cell.I(c["y"], 0)));
            foreach (var c in lv.Cells)
                if (c.X < 0 || c.Y < 0 || c.X >= lv.W || c.Y >= lv.H) throw new FormatException("hücre ızgara dışında");
            return lv;
        }
    }

    public sealed class Recipe { public string Name, Result, ColorFrom; public List<string> Parts = new List<string>(); }

    public static class Recipes
    {
        public static Dictionary<string, Recipe> Parse(string json)
        {
            var d = new Dictionary<string, Recipe>();
            foreach (var kv in (Dictionary<string, object>)MiniJson.Parse(json))
            {
                var j = (Dictionary<string, object>)kv.Value;
                var r = new Recipe { Name = kv.Key, Result = (string)j["result"], ColorFrom = (string)j["colorFrom"] };
                foreach (var p in (List<object>)j["parts"]) r.Parts.Add((string)p);
                d[kv.Key] = r;
            }
            return d;
        }
    }
}
