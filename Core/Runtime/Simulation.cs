using System;
using System.Collections.Generic;
using System.Linq;

namespace MinikFabrika.Core
{
    public static class Fail
    {
        public const string Dustu = "dustu", TersGirdi = "ters_girdi", Tanimadi = "tanimadi", Carpisti = "carpisti",
            YanlisSiparis = "yanlis_siparis", Dongu = "dongu", Takildi = "takildi", Success = "success";
    }

    public sealed class SimConfig
    {
        public int JoinerWaitTicks = 3, StallTicks = 12, LoopRepeat = 3, MaxTicks = 200;
    }

    /// <summary>Hareket eden bir parça (oyuncak/ham madde).</summary>
    public sealed class Part
    {
        public int Id;
        public Pos Pos;
        public char Head;
        public int Wait;
        public string Shape, Color;
        internal Dictionary<(Pos, char), int> Visits = new Dictionary<(Pos, char), int>();
        public Part Snapshot() => new Part { Id = Id, Pos = Pos, Head = Head, Wait = Wait, Shape = Shape, Color = Color };
    }

    public enum SimEventKind { Emit, Move, Transform, JoinWait, Join, Packed }

    /// <summary>Animasyon için tik olayları. From/To ızgara konumu.</summary>
    public struct SimEvent
    {
        public SimEventKind Kind;
        public int PartId;
        public Pos From, To;
        public string Machine;
    }

    /// <summary>
    /// Deterministik simülasyon (Spec 1 §4). tools/sim.py ile birebir aynı sonucu ve tiki verir;
    /// tests/vectors.json bunu CI'da doğrular. Step() bir tik ilerletir; Run() sona kadar koşar.
    /// </summary>
    public sealed class Simulation
    {
        private readonly Level _lv;
        private readonly Dictionary<string, Recipe> _recipes;
        private readonly SimConfig _cfg;
        private readonly Dictionary<Pos, Cell> _grid = new Dictionary<Pos, Cell>();
        private readonly List<Cell> _sources = new List<Cell>();
        private readonly List<Cell> _outputs = new List<Cell>();
        private readonly Dictionary<Pos, int> _emitted = new Dictionary<Pos, int>();
        private readonly Dictionary<Pos, int> _filled = new Dictionary<Pos, int>();
        private readonly List<(Pos pos, Hold hold)> _holds = new List<(Pos, Hold)>();
        private List<Part> _parts = new List<Part>();
        private int _nid, _idle;

        private sealed class Hold { public List<Part> Parts = new List<Part>(); public List<char> Sides = new List<char>(); public int Since; }

        public int Tick { get; private set; }
        public bool Done { get; private set; }
        public string Result { get; private set; }
        public int ResultTick { get; private set; }
        public Pos? ResultCell { get; private set; }
        public IReadOnlyList<Part> Parts => _parts;
        public IEnumerable<Part> HeldParts => _holds.SelectMany(h => h.hold.Parts);
        public readonly Dictionary<Pos, int> FirstVisit = new Dictionary<Pos, int>();
        public int Filled(Pos p) => _filled.TryGetValue(p, out var n) ? n : 0;

        public Simulation(Level level, IEnumerable<Cell> placements, Dictionary<string, Recipe> recipes, SimConfig cfg = null)
        {
            _lv = level; _recipes = recipes; _cfg = cfg ?? new SimConfig();
            foreach (var c in level.Cells) _grid[c.P] = c;
            foreach (var p in placements) _grid[p.P] = p;
            foreach (var c in _grid.Values)
            {
                if (c.T == CellType.Source) { _sources.Add(c); _emitted[c.P] = 0; }
                if (c.T == CellType.Output) { _outputs.Add(c); _filled[c.P] = 0; }
            }
        }

        private Cell At(Pos p)
        {
            if (p.X < 0 || p.Y < 0 || p.X >= _lv.W || p.Y >= _lv.H) return null;
            return _grid.TryGetValue(p, out var c) ? c : null;
        }

        private sealed class FailEx : Exception { public string Kind; public Pos? Cell; public FailEx(string k, Pos? c) { Kind = k; Cell = c; } }

        public string Run()
        {
            while (!Done) Step();
            return Result;
        }

        /// <summary>Bir tik. Olaylar animasyon içindir; sonuç Done/Result ile okunur.</summary>
        public List<SimEvent> Step()
        {
            var ev = new List<SimEvent>();
            if (Done) return ev;
            int t = Tick;
            try
            {
                StepInner(t, ev);
            }
            catch (FailEx f)
            {
                Finish(f.Kind, t, f.Cell);
            }
            Tick++;
            if (!Done && Tick > _cfg.MaxTicks) Finish(Fail.Takildi, _cfg.MaxTicks, null);
            return ev;
        }

        private void Finish(string kind, int tick, Pos? cell) { Done = true; Result = kind; ResultTick = tick; ResultCell = cell; }

        private void StepInner(int t, List<SimEvent> ev)
        {
            bool movedAny = false;
            // 1) hareket niyetleri
            var intents = new List<(Part pt, Pos tgt, char d)>();
            foreach (var pt in _parts)
            {
                if (pt.Wait > 0) continue;
                var c = At(pt.Pos);
                char d;
                switch (c.T)
                {
                    case CellType.Source: d = c.Dir; break;
                    case CellType.Belt: d = c.Dir; break;
                    case CellType.Corner: d = c.Out; break;
                    case CellType.Bridge: d = pt.Head; break;
                    case CellType.Splitter: d = pt.Color == c.Color ? c.DirMatch : c.DirElse; break;
                    case CellType.Timer:
                        if (t % c.Period != 0) continue;
                        d = c.Dir; break;
                    default:
                        if (CellType.IsMachine(c.T)) { d = c.Dir; break; }
                        continue;
                }
                intents.Add((pt, pt.Pos.Step(d), d));
            }
            // 2) doğrulama: hedefin (y, x) sırasıyla; eşitlikte parça sırası korunur (kararlı sıralama)
            var order = intents.Select((v, i) => (v, i)).OrderBy(z => z.v.tgt.Y).ThenBy(z => z.v.tgt.X).ThenBy(z => z.i).Select(z => z.v).ToList();
            var accepted = new Dictionary<int, (Pos tgt, char d, char side)>();
            var acceptedOrder = new List<int>();
            foreach (var (pt, tgt, d) in order)
            {
                var c = At(tgt);
                char side = Dirs.Opp(d);
                if (c == null || c.T == CellType.Wall || c.T == CellType.Source) throw new FailEx(Fail.Dustu, tgt);
                switch (c.T)
                {
                    case CellType.Belt:
                        if (side == c.Dir) throw new FailEx(Fail.TersGirdi, tgt);
                        break;
                    case CellType.Corner:
                        if (side != c.In) throw new FailEx(Fail.TersGirdi, tgt);
                        break;
                    case CellType.Bridge: break;
                    case CellType.Output:
                        if (c.AcceptShape != "*" && (pt.Shape != c.AcceptShape || pt.Color != (c.AcceptColor ?? "none"))) throw new FailEx(Fail.YanlisSiparis, tgt);   // "*": Atölye sepeti her şeyi alır
                        break;
                    case CellType.Splitter:
                        if (side == c.DirMatch || side == c.DirElse) throw new FailEx(Fail.TersGirdi, tgt);
                        break;
                    default:
                        if (CellType.IsMachine(c.T))
                        {
                            if (side == c.Dir) throw new FailEx(Fail.TersGirdi, tgt);
                            if (c.T == CellType.Cutter && pt.Shape != "ham") throw new FailEx(Fail.Tanimadi, tgt);
                            if (c.T == CellType.Painter && (pt.Shape == "ham" || pt.Color != "none")) throw new FailEx(Fail.Tanimadi, tgt);
                            if (c.T == CellType.Joiner)
                            {
                                var rec = _recipes[c.Recipe];
                                if (!rec.Parts.Contains(pt.Shape)) throw new FailEx(Fail.Tanimadi, tgt);
                                var h = HoldAt(tgt);
                                if (h != null && h.Parts.Any(q => q.Shape == pt.Shape)) throw new FailEx(Fail.Tanimadi, tgt);
                                if (h != null && h.Sides.Contains(side)) throw new FailEx(Fail.Tanimadi, tgt);
                            }
                        }
                        break;
                }
                accepted[pt.Id] = (tgt, d, side);
                acceptedOrder.Add(pt.Id);
            }
            // 3) çarpışma ve doluluk
            var targets = new Dictionary<Pos, List<int>>();
            var targetOrder = new List<Pos>();
            foreach (var pid in acceptedOrder)
            {
                var tgt = accepted[pid].tgt;
                if (!targets.TryGetValue(tgt, out var l)) { targets[tgt] = l = new List<int>(); targetOrder.Add(tgt); }
                l.Add(pid);
            }
            foreach (var tgt in targetOrder.OrderBy(p => p.Y).ThenBy(p => p.X))
            {
                var ids = targets[tgt];
                var c = At(tgt);
                if (ids.Count > 1 && !(c.T == CellType.Joiner && ids.Count == 2 && HoldAt(tgt) == null))
                    throw new FailEx(Fail.Carpisti, tgt);
            }
            var occupied = new Dictionary<Pos, Part>();
            foreach (var pt in _parts) occupied[pt.Pos] = pt;
            var go = new HashSet<int>(accepted.Keys);
            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach (var pid in go.OrderBy(i => i).ToList())
                {
                    if (!go.Contains(pid)) continue;
                    var tgt = accepted[pid].tgt;
                    var c = At(tgt);
                    if (c.T == CellType.Output || c.T == CellType.Joiner) continue;
                    if (occupied.TryGetValue(tgt, out var occ) && !go.Contains(occ.Id)) { go.Remove(pid); changed = true; }
                }
            }
            // 4) uygula
            var byId = _parts.ToDictionary(p => p.Id);
            var newParts = _parts.Where(p => !go.Contains(p.Id)).ToList();
            var arrivals = new List<(Pos tgt, Part pt, char side)>();
            foreach (var pid in go.OrderBy(i => i))
            {
                var pt = byId[pid];
                var (tgt, d, side) = accepted[pid];
                var c = At(tgt);
                movedAny = true;
                var from = pt.Pos;
                if (c.T == CellType.Output)
                {
                    _filled[tgt]++;
                    if (!FirstVisit.ContainsKey(tgt)) FirstVisit[tgt] = t;
                    ev.Add(new SimEvent { Kind = SimEventKind.Packed, PartId = pid, From = from, To = tgt });
                    continue;
                }
                pt.Pos = tgt; pt.Head = d;
                if (!FirstVisit.ContainsKey(tgt)) FirstVisit[tgt] = t;
                var key = (tgt, d);
                pt.Visits[key] = pt.Visits.TryGetValue(key, out var n) ? n + 1 : 1;
                ev.Add(new SimEvent { Kind = SimEventKind.Move, PartId = pid, From = from, To = tgt });
                if (pt.Visits[key] >= _cfg.LoopRepeat) throw new FailEx(Fail.Dongu, tgt);
                switch (c.T)
                {
                    case CellType.Cutter:
                        pt.Shape = c.To; pt.Color = "none"; pt.Wait = 1;
                        ev.Add(new SimEvent { Kind = SimEventKind.Transform, PartId = pid, From = tgt, To = tgt, Machine = c.T });
                        break;
                    case CellType.Painter:
                        pt.Color = c.Color; pt.Wait = 1;
                        ev.Add(new SimEvent { Kind = SimEventKind.Transform, PartId = pid, From = tgt, To = tgt, Machine = c.T });
                        break;
                    case CellType.Splitter: pt.Wait = 0; break;
                    case CellType.Timer: pt.Wait = 0; break;
                    case CellType.Joiner:
                        arrivals.Add((tgt, pt, side));
                        continue;
                }
                newParts.Add(pt);
            }
            _parts = newParts;
            var arrivalTargets = new List<Pos>();
            foreach (var a in arrivals) if (!arrivalTargets.Contains(a.tgt)) arrivalTargets.Add(a.tgt);
            foreach (var tgt in arrivalTargets)
            {
                var h = HoldAt(tgt);
                if (h == null) { h = new Hold { Since = t }; _holds.Add((tgt, h)); }
                foreach (var a in arrivals.Where(a => a.tgt == tgt)) { h.Parts.Add(a.pt); h.Sides.Add(a.side); }
                var rec = _recipes[At(tgt).Recipe];
                var have = h.Parts.Select(q => q.Shape).OrderBy(s => s, StringComparer.Ordinal).ToList();
                var need = rec.Parts.OrderBy(s => s, StringComparer.Ordinal).ToList();
                if (have.SequenceEqual(need))
                {
                    var bas = h.Parts.First(q => q.Shape == rec.ColorFrom);
                    _nid++;
                    _parts.Add(new Part { Id = _nid, Pos = tgt, Head = bas.Head, Wait = 1, Shape = rec.Result, Color = bas.Color });
                    ev.Add(new SimEvent { Kind = SimEventKind.Join, PartId = _nid, From = tgt, To = tgt, Machine = CellType.Joiner });
                    _holds.RemoveAll(x => x.pos == tgt);
                }
                else ev.Add(new SimEvent { Kind = SimEventKind.JoinWait, PartId = h.Parts[0].Id, From = tgt, To = tgt, Machine = CellType.Joiner });
            }
            foreach (var (pos, h) in _holds.ToList())
                if (t - h.Since > _cfg.JoinerWaitTicks) throw new FailEx(Fail.Takildi, pos);
            if (_outputs.All(o => _filled[o.P] >= o.Count)) { Finish(Fail.Success, t, null); return; }
            // 5) bekleme sayaçları
            foreach (var pt in _parts) if (pt.Wait > 0 && !go.Contains(pt.Id)) pt.Wait--;
            // 6) kaynak üretimi
            foreach (var c in _sources)
            {
                var pos = c.P;
                if (_emitted[pos] < c.Count && t >= c.Start && (t - c.Start) % c.Every == 0 && !_parts.Any(p => p.Pos == pos))
                {
                    _nid++;
                    _parts.Add(new Part { Id = _nid, Pos = pos, Head = c.Dir, Wait = 0, Shape = c.EmitShape, Color = c.EmitColor });
                    _emitted[pos]++;
                    if (!FirstVisit.ContainsKey(pos)) FirstVisit[pos] = t;
                    ev.Add(new SimEvent { Kind = SimEventKind.Emit, PartId = _nid, From = pos, To = pos });
                    movedAny = true;
                }
            }
            _idle = movedAny ? 0 : _idle + 1;
            if (_idle >= _cfg.StallTicks) throw new FailEx(Fail.Takildi, _parts.Count > 0 ? _parts[0].Pos : (Pos?)null);
            if (_parts.Count == 0 && _sources.All(c => _emitted[c.P] >= c.Count) && _holds.Count == 0) throw new FailEx(Fail.Takildi, null);
        }

        private Hold HoldAt(Pos p)
        {
            foreach (var (pos, h) in _holds) if (pos == p) return h;
            return null;
        }
    }
}
