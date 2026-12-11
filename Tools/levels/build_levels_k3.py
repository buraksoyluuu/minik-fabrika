#!/usr/bin/env python3
"""Kat 3 (Tren Atölyesi) bölümleri 33–44: köprü (bridge) — iki hat birbirinin üstünden geçer.
Tasarım → simülasyon → çözücü → JSON (k3_001..). Çalıştır: python3 Tools/levels/build_levels_k3.py"""
import json, os, math, sys
from sim import simulate, solve, load_recipes
from build_levels import S, O, CUT, PAINT, JOIN, WALL, LB, B, K, inventory_of

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, "..", "..")
R = load_recipes()
def BR(x, y): return dict(x=x, y=y, t="bridge")
def SP(x, y, color, match, other): return dict(x=x, y=y, t="splitter", color=color, dirMatch=match, dirElse=other, locked=True)

L = []
def lvl(n, w, h, beat, new, cells, design, extra=None, reward=None):
    L.append(dict(n=n, w=w, h=h, beat=beat, new=new, cells=cells, design=design, extra=extra or {}, reward=reward))

# 33 Köprü tanıtım: kırmızı sağa, mavi aşağı; ortada kesişir
lvl(33, 5, 5, "teach", "bridge",
    [S(0, 2, "E", "top", "red", count=1), S(2, 0, "S", "top", "blue", count=1, start=1), O(4, 2, "top", "red"), O(2, 4, "top", "blue")],
    [B(1, 2, "E"), BR(2, 2), B(3, 2, "E"), B(2, 1, "S"), B(2, 3, "S")])
# 34 Köprü + dönüş
lvl(34, 5, 5, "practice", "bridge_turn",
    [S(0, 3, "E", "blok", "yellow", count=2, every=4), S(2, 4, "N", "blok", "green", count=2, every=4, start=2),
     O(4, 1, "blok", "yellow", count=2), O(2, 0, "blok", "green", count=2)],
    [B(1, 3, "E"), BR(2, 3), K(3, 3, "W", "N"), B(3, 2, "N"), K(3, 1, "S", "E"), B(2, 2, "N"), B(2, 1, "N")])
# 35 Boya, sonra köprüden geç
lvl(35, 6, 5, "practice", "bridge_paint",
    [S(0, 2, "E", "top", "none", count=2, every=4), PAINT(1, 2, "E", "red"), S(3, 0, "S", "top", "blue", count=2, every=4, start=1),
     O(5, 2, "top", "red", count=2), O(3, 4, "top", "blue", count=2)],
    [B(2, 2, "E"), BR(3, 2), B(4, 2, "E"), B(3, 1, "S"), B(3, 3, "S")], extra={"belt": 1})
# 36 Dinlenme
lvl(36, 5, 4, "rest", None,
    [S(0, 1, "E", "top", "green", count=1), S(2, 3, "N", "top", "yellow", count=1, start=1), O(4, 1, "top", "green"), O(2, 0, "top", "yellow")],
    [B(1, 1, "E"), BR(2, 1), B(3, 1, "E"), B(2, 2, "N")], extra={"corner": 1})
# 37 İki köprü
lvl(37, 6, 6, "teach", "two_bridges",
    [S(0, 2, "E", "blok", "red", count=1), S(2, 0, "S", "blok", "blue", count=1, start=1), S(4, 0, "S", "blok", "yellow", count=1, start=3),
     O(5, 2, "blok", "red"), O(2, 5, "blok", "blue"), O(4, 5, "blok", "yellow")],
    [B(1, 2, "E"), BR(2, 2), B(3, 2, "E"), BR(4, 2), B(2, 1, "S"), B(2, 3, "S"), B(2, 4, "S"), B(4, 1, "S"), B(4, 3, "S"), B(4, 4, "S")])
# 38 Boss: kes, boya, köprü
lvl(38, 7, 6, "boss", None,
    [S(0, 2, "E", "ham", "none", count=2, every=4), CUT(1, 2, "E", "top"), PAINT(3, 2, "E", "red"),
     S(4, 0, "S", "blok", "blue", count=2, every=4, start=2), O(6, 2, "top", "red", count=2), O(4, 5, "blok", "blue", count=2), WALL(2, 4), WALL(5, 4)],
    [B(2, 2, "E"), BR(4, 2), B(5, 2, "E"), B(4, 1, "S"), B(4, 3, "S"), B(4, 4, "S")], extra={"belt": 1}, reward="shiny:top_red")
# 39 Ayırıcı + köprü: eşleşmeyen mavi aşağı iner, sarı hattın üstünden geçer
lvl(39, 6, 6, "teach", "bridge_split",
    [S(0, 1, "E", "top", "blue", count=1), SP(2, 1, "red", "E", "S"), S(0, 3, "E", "top", "yellow", count=1),
     O(2, 5, "top", "blue"), O(5, 3, "top", "yellow"), WALL(4, 1)],
    [B(1, 1, "E"), B(2, 2, "S"), BR(2, 3), B(2, 4, "S"), B(1, 3, "E"), B(3, 3, "E"), B(4, 3, "E")])
# 40 Araba: tekerlek hattı gövde hattını keser
lvl(40, 6, 5, "practice", "bridge_join",
    [S(0, 2, "E", "govde", "blue", count=1), S(2, 0, "S", "teker", count=1, start=1), JOIN(4, 2, "E"), S(4, 4, "N", "teker", count=1, start=1),
     O(5, 2, "araba", "blue"), O(2, 4, "teker", "none")],
    [B(1, 2, "E"), BR(2, 2), B(3, 2, "E"), B(2, 1, "S"), B(2, 3, "S"), B(4, 3, "N")])
# 41 Yeni araç: VAGON = blok + teker (Tren Atölyesi'nin kendi aracı)
lvl(41, 6, 5, "teach", "vagon",
    [S(0, 2, "E", "blok", "green", count=1), S(3, 0, "S", "teker", count=1, start=1), JOIN(3, 2, "E", "vagon"), O(5, 2, "vagon", "green")],
    [B(1, 2, "E"), B(2, 2, "E"), B(3, 1, "S"), B(4, 2, "E")])
# 42 Vagon treni: iki vagon, tekerlek aşağıdan gelir, blok köprüden geçer
lvl(42, 6, 5, "practice", "vagon_bridge",
    [S(0, 1, "E", "blok", "yellow", count=2, every=4), S(3, 4, "N", "teker", count=2, every=4, start=1), JOIN(3, 1, "E", "vagon"),
     O(5, 1, "vagon", "yellow", count=2), S(1, 0, "S", "top", "red", count=1, start=2), O(1, 4, "top", "red")],
    [BR(1, 1), B(2, 1, "E"), B(3, 3, "N"), B(3, 2, "N"), B(4, 1, "E"), B(1, 2, "S"), B(1, 3, "S")])
# 43 Kes, ayır, köprü
lvl(43, 7, 6, "practice", "cut_bridge",
    [S(0, 1, "E", "ham", "none", count=2, every=4), CUT(1, 1, "E", "blok"), PAINT(3, 1, "S", "yellow"),
     S(1, 3, "E", "blok", "blue", count=2, every=4, start=2), O(3, 5, "blok", "yellow", count=2), O(6, 3, "blok", "blue", count=2)],
    [B(2, 1, "E"), B(3, 2, "S"), B(2, 3, "E"), BR(3, 3), B(4, 3, "E"), B(5, 3, "E"), B(3, 4, "S")], extra={"belt": 1})
# 44 Boss: üç hat, iki köprü, ayırıcı
lvl(44, 7, 7, "boss", None,
    [S(0, 3, "E", "blok", "red", count=2, every=6), SP(2, 3, "red", "E", "S"),
     S(4, 0, "S", "blok", "blue", count=2, every=6, start=2), S(0, 5, "E", "blok", "yellow", count=2, every=6, start=4),
     O(6, 3, "blok", "red", count=2), O(4, 6, "blok", "blue", count=2), O(6, 5, "blok", "yellow", count=2), WALL(1, 1), WALL(5, 1)],
    [B(1, 3, "E"), B(3, 3, "E"), BR(4, 3), B(5, 3, "E"), B(4, 1, "S"), B(4, 2, "S"), B(4, 4, "S"), BR(4, 5), B(1, 5, "E"), B(2, 5, "E"), B(3, 5, "E"), B(5, 5, "E")],
    reward="costume:tren")


def check(only=None):
    ok = True
    for d in L:
        if only and d["n"] not in only: continue
        level = dict(id=str(d["n"]), w=d["w"], h=d["h"], cells=d["cells"], inventory=inventory_of(d["design"], d["extra"]))
        r = simulate(level, d["design"], R)
        print(d["n"], r["result"], r.get("tick"), r.get("cell"))
        ok &= r["result"] == "success"
    return ok


def build():
    out_dir = os.path.join(ROOT, "Data", "levels")
    vec_path = os.path.join(ROOT, "Data", "tests", "vectors.json")
    vectors = [v for v in json.load(open(vec_path, encoding="utf-8")) if not v["level"].startswith("k3_")]
    for d in L:
        lid = f"k3_{d['n'] - 32:03d}"
        level = dict(id=lid, v=1, w=d["w"], h=d["h"],
                     order=[dict(shape=o["accepts"]["shape"], color=o["accepts"]["color"], count=o["count"]) for o in d["cells"] if o["t"] == "output"],
                     cells=d["cells"], inventory=inventory_of(d["design"], d["extra"]))
        r = simulate(level, d["design"], R)
        assert r["result"] == "success", (lid, r)
        par = len(d["design"])
        mn, sol, nodes = solve(level, R, max_pieces=par, limit_nodes=1500000)
        assert mn is not None and mn <= par, (lid, mn)
        vis = r["visits"]
        ordered = sorted(d["design"], key=lambda p: vis.get((p["x"], p["y"]), 999))
        prefill = [p for p in ordered if p["t"] != "bridge"][: math.ceil(par / 2)]   # köprüyü çocuk kendisi kursun (çizerek)
        level.update(par=par, ustaPar=mn, solution=ordered, prefill=[dict(x=p["x"], y=p["y"]) for p in prefill],
                     newElement=d["new"], beat=d["beat"], reward=d["reward"], ticksToSolve=r["tick"])
        json.dump(level, open(os.path.join(out_dir, lid + ".json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        bad = simulate(level, [], R)
        vectors.append(dict(level=lid, placements=ordered, expect=dict(result="success", tick=r["tick"])))
        vectors.append(dict(level=lid, placements=[], expect=dict(result=bad["result"], tick=bad["tick"], cell=bad["cell"])))
        print(lid, d["w"], d["h"], d["beat"], d["new"], "par", par, "min", mn, "tick", r["tick"], "nodes", nodes)
    json.dump(vectors, open(vec_path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    if len(sys.argv) > 1 and sys.argv[1] == "check":
        sys.exit(0 if check([int(a) for a in sys.argv[2:]] or None) else 1)
    build()
