#!/usr/bin/env python3
"""Minik Fabrika – referans simülatör (Spec 1 tik kuralları). C# ve TS portları bu dosyanın
test vektörleriyle (tests/vectors.json) birebir aynı sonucu vermek zorundadır."""
import json, copy

DIRS = {"N": (0, -1), "E": (1, 0), "S": (0, 1), "W": (-1, 0)}
OPP = {"N": "S", "S": "N", "E": "W", "W": "E"}
MACHINES = {"cutter", "painter", "joiner", "splitter", "timer"}
PLAYER_TYPES = {"belt", "corner", "bridge"}

DEFAULTS = dict(joiner_wait_ticks=3, stall_ticks=12, loop_repeat=3, max_ticks=200)


def load_recipes(path=None):
    import os
    p = path or os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Data", "recipes.json")
    with open(p, encoding="utf-8") as fh:
        return json.load(fh)


class Fail(Exception):
    def __init__(self, kind, tick, cell, part=None):
        self.kind, self.tick, self.cell, self.part = kind, tick, cell, part


def simulate(level, placements, recipes, cfg=None, trace=False):
    """placements: [{'x','y','t','dir' | 'in','out'}] oyuncu parçaları (start parçaları dahil, son yönleriyle).
    Dönüş: dict(result='success'|hata tipi, tick, cell, visits{cell:first_tick}, frames?)"""
    cfg = dict(DEFAULTS, **(cfg or {}))
    W, H = level["w"], level["h"]
    grid = {}
    for c in level["cells"]:
        grid[(c["x"], c["y"])] = dict(c)
    for p in placements:
        grid[(p["x"], p["y"])] = dict(p)
    parts = []  # dict(id,pos,head,wait,shape,color,visits{(pos,head):n}, held)
    nid = [0]
    emitted = {k: 0 for k, c in grid.items() if c["t"] == "source"}
    filled = {k: 0 for k, c in grid.items() if c["t"] == "output"}
    joiner_hold = {}  # pos -> {"parts":[part], "since":tick, "sides":set}
    first_visit = {}
    frames = []
    idle = 0

    def cell(pos):
        if not (0 <= pos[0] < W and 0 <= pos[1] < H):
            return None
        return grid.get(pos)

    def fail(kind, tick, pos, part=None):
        raise Fail(kind, tick, pos, part)

    def need_done():
        return all(filled[k] >= grid[k]["count"] for k in filled)

    try:
        for t in range(cfg["max_ticks"] + 1):
            moved_any = False
            # 1) hareket niyetleri
            intents = {}
            for pt in parts:
                if pt["wait"] > 0:
                    continue
                c = cell(pt["pos"])
                typ = c["t"]
                if typ == "source":
                    d = c["dir"]
                elif typ == "belt":
                    d = c["dir"]
                elif typ == "corner":
                    d = c["out"]
                elif typ == "bridge":
                    d = pt["head"]
                elif typ == "splitter":
                    d = c["dirMatch"] if pt["color"] == c["color"] else c["dirElse"]
                elif typ == "timer":
                    if t % c.get("period", 2) != 0:
                        continue
                    d = c["dir"]
                elif typ in MACHINES:
                    d = c["dir"]
                else:
                    continue
                dx, dy = DIRS[d]
                intents[pt["id"]] = ((pt["pos"][0] + dx, pt["pos"][1] + dy), d)
            byid = {pt["id"]: pt for pt in parts}
            # 2) hedef doğrulama (sıra: en küçük (y,x) hedef)
            order = sorted(intents.items(), key=lambda kv: (kv[1][0][1], kv[1][0][0]))
            accepted = {}
            for pid, (tgt, d) in order:
                pt = byid[pid]
                c = cell(tgt)
                side = OPP[d]
                if c is None or c["t"] in ("wall", "source"):
                    fail("dustu", t, tgt, pt)
                typ = c["t"]
                if typ == "belt":
                    if side == c["dir"]:
                        fail("ters_girdi", t, tgt, pt)
                elif typ == "corner":
                    if side != c["in"]:
                        fail("ters_girdi", t, tgt, pt)
                elif typ == "bridge":
                    pass
                elif typ == "output":
                    acc = c["accepts"]
                    if acc["shape"] != "*" and (pt["shape"] != acc["shape"] or pt["color"] != acc.get("color", "none")):
                        fail("yanlis_siparis", t, tgt, pt)
                elif typ == "splitter":
                    if side in (c["dirMatch"], c["dirElse"]):
                        fail("ters_girdi", t, tgt, pt)
                elif typ in MACHINES:
                    if side == c["dir"]:
                        fail("ters_girdi", t, tgt, pt)
                    if typ == "cutter" and pt["shape"] != "ham":
                        fail("tanimadi", t, tgt, pt)
                    if typ == "painter" and (pt["shape"] == "ham" or pt["color"] != "none"):
                        fail("tanimadi", t, tgt, pt)
                    if typ == "joiner":
                        rec = recipes[c["recipe"]]
                        if pt["shape"] not in rec["parts"]:
                            fail("tanimadi", t, tgt, pt)
                        h = joiner_hold.get(tgt)
                        if h and any(q["shape"] == pt["shape"] for q in h["parts"]):
                            fail("tanimadi", t, tgt, pt)
                        if h and side in h["sides"]:
                            fail("tanimadi", t, tgt, pt)
                accepted[pid] = (tgt, d, side)
            # 3) çarpışma ve doluluk
            targets = {}
            for pid, (tgt, d, side) in accepted.items():
                targets.setdefault(tgt, []).append(pid)
            for tgt, ids in sorted(targets.items(), key=lambda kv: (kv[0][1], kv[0][0])):
                c = cell(tgt)
                if len(ids) > 1 and not (c["t"] == "joiner" and len(ids) == 2 and not joiner_hold.get(tgt)):
                    fail("carpisti", t, tgt, byid[ids[0]])
            occupied = {pt["pos"]: pt for pt in parts}
            go = set(accepted)
            changed = True
            while changed:
                changed = False
                for pid in sorted(go):
                    tgt = accepted[pid][0]
                    c = cell(tgt)
                    if c["t"] in ("output",):
                        continue
                    if c["t"] == "joiner":
                        continue  # joiner tutar; doluluk hold ile yönetilir
                    occ = occupied.get(tgt)
                    if occ is not None and occ["id"] not in go:
                        go.discard(pid)
                        changed = True
            # 4) uygula
            newparts = []
            leaving = set(go)
            for pt in parts:
                if pt["id"] in leaving:
                    continue
                newparts.append(pt)
            arrivals_joiner = {}
            for pid in sorted(go):
                pt = byid[pid]
                tgt, d, side = accepted[pid]
                c = cell(tgt)
                moved_any = True
                if c["t"] == "output":
                    filled[tgt] += 1
                    first_visit.setdefault(tgt, t)
                    continue
                pt = dict(pt)
                pt["pos"], pt["head"] = tgt, d
                first_visit.setdefault(tgt, t)
                key = (tgt, d)
                pt["visits"] = dict(pt["visits"])
                pt["visits"][key] = pt["visits"].get(key, 0) + 1
                if pt["visits"][key] >= cfg["loop_repeat"]:
                    fail("dongu", t, tgt, pt)
                typ = c["t"]
                if typ == "cutter":
                    pt["shape"], pt["color"], pt["wait"] = c["to"], "none", 1
                elif typ == "painter":
                    pt["color"], pt["wait"] = c["color"], 1
                elif typ in ("splitter",):
                    pt["wait"] = 0
                elif typ == "timer":
                    pt["wait"] = 0
                elif typ == "joiner":
                    arrivals_joiner.setdefault(tgt, []).append((pt, side))
                    continue
                newparts.append(pt)
            parts = newparts
            for tgt, arr in arrivals_joiner.items():
                h = joiner_hold.setdefault(tgt, {"parts": [], "since": t, "sides": set()})
                for pt, side in arr:
                    h["parts"].append(pt)
                    h["sides"].add(side)
                rec = recipes[cell(tgt)["recipe"]]
                if sorted(q["shape"] for q in h["parts"]) == sorted(rec["parts"]):
                    base = [q for q in h["parts"] if q["shape"] == rec["colorFrom"]][0]
                    nid[0] += 1
                    parts.append(dict(id=nid[0], pos=tgt, head=base["head"], wait=1, shape=rec["result"],
                                      color=base["color"], visits={}))
                    del joiner_hold[tgt]
            for tgt, h in list(joiner_hold.items()):
                if t - h["since"] > cfg["joiner_wait_ticks"]:
                    fail("takildi", t, tgt, h["parts"][0])
            if need_done():
                return dict(result="success", tick=t, cell=None, visits=first_visit, frames=frames)
            # 5) bekleme sayaçları
            for pt in parts:
                if pt["wait"] > 0 and pt["id"] not in go:
                    pt["wait"] -= 1
            # 6) kaynak üretimi
            for pos, c in grid.items():
                if c["t"] != "source":
                    continue
                st = c.get("start", 0)
                if emitted[pos] < c["count"] and t >= st and (t - st) % c.get("every", 2) == 0:
                    if not any(pt["pos"] == pos for pt in parts):
                        nid[0] += 1
                        e = c["emit"]
                        parts.append(dict(id=nid[0], pos=pos, head=c["dir"], wait=0, shape=e["shape"],
                                          color=e.get("color", "none"), visits={}))
                        emitted[pos] += 1
                        first_visit.setdefault(pos, t)
                        moved_any = True
            if trace:
                frames.append([(pt["pos"], pt["shape"], pt["color"]) for pt in parts])
            idle = 0 if moved_any else idle + 1
            if idle >= cfg["stall_ticks"]:
                pos = parts[0]["pos"] if parts else None
                fail("takildi", t, pos)
            if not parts and all(emitted[k] >= grid[k]["count"] for k in emitted) and not joiner_hold:
                fail("takildi", t, None)
        raise Fail("takildi", cfg["max_ticks"], None)
    except Fail as e:
        return dict(result=e.kind, tick=e.tick, cell=e.cell, visits=first_visit, frames=frames)


# ---------------- çözücü ----------------
def orientations(kind):
    if kind == "belt":
        return [dict(t="belt", dir=d) for d in "NESW"]
    if kind == "corner":
        out = []
        for i in "NESW":
            for o in "NESW":
                if i != o and OPP[i] != o:
                    out.append(dict(t="corner", **{"in": i, "out": o}))
        return out
    if kind == "bridge":
        return [dict(t="bridge")]
    return []


def solve(level, recipes, max_pieces=None, cfg=None, limit_nodes=200000):
    """Tembel tamamlama araması: simülasyonu çalıştırır; ilk hata boş hücreye 'düştü' ise o hücreye
    envanterdeki her parça/yön denenir. Dal-sınır ile en az parçalı çözüm bulunur."""
    W, H = level["w"], level["h"]
    fixed = {(c["x"], c["y"]) for c in level["cells"]}
    inv0 = dict(level.get("inventory", {}))
    starts = level.get("start", [])
    best = {"n": max_pieces + 1 if max_pieces is not None else 99, "sol": None}
    nodes = [0]

    def start_variants():
        if not starts:
            yield []
            return
        import itertools
        opts = [[dict(s, x=s["x"], y=s["y"], **o) for o in orientations(s["t"])] for s in starts]
        for combo in itertools.product(*opts):
            yield list(combo)

    def dfs(pl, inv, used, sv):
        nodes[0] += 1
        if nodes[0] > limit_nodes or used >= best["n"]:
            return
        r = simulate(level, sv + pl, recipes, cfg)
        if r["result"] == "success":
            best["n"], best["sol"] = used, (sv, list(pl))
            return
        if r["result"] != "dustu" or r["cell"] is None:
            return
        x, y = r["cell"]
        if not (0 <= x < W and 0 <= y < H) or (x, y) in fixed or any((p["x"], p["y"]) == (x, y) for p in sv + pl):
            return
        if used + 1 >= best["n"]:
            return
        for kind, n in inv.items():
            if n <= 0:
                continue
            for o in orientations(kind):
                inv[kind] -= 1
                pl.append(dict(x=x, y=y, **o))
                dfs(pl, inv, used + 1, sv)
                pl.pop()
                inv[kind] += 1

    for sv in start_variants():
        dfs([], dict(inv0), 0, sv)
    return best["n"] if best["sol"] else None, best["sol"], nodes[0]
