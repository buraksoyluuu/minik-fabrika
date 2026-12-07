#!/usr/bin/env python3
"""Kat 2 (Şekerci) bölümleri 21–32: renk ayırıcı (splitter) üstüne kurulu. Tasarım → simülasyon → çözücü → JSON (k2_001..)."""
import json, os, math, sys
from sim import simulate, solve, load_recipes
from build_levels import S, O, CUT, PAINT, JOIN, WALL, LB, B, K, inventory_of

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, "..", "..")
R = load_recipes()
def SP(x, y, color, match, other): return dict(x=x, y=y, t="splitter", color=color, dirMatch=match, dirElse=other, locked=True)

L = []
def lvl(n, w, h, beat, new, cells, design, extra=None, reward=None):
    L.append(dict(n=n, w=w, h=h, beat=beat, new=new, cells=cells, design=design, extra=extra or {}, reward=reward))

# 21 Ayırıcı tanıtım: kırmızı düz gider, mavi aşağı
lvl(21, 5, 4, "teach", "splitter",
    [S(0, 1, "E", "top", "red", count=2, every=4), S(1, 3, "N", "top", "blue", count=2, every=4, start=2), SP(2, 1, "red", "E", "S"),
     O(4, 1, "top", "red", count=2), O(2, 3, "top", "blue", count=2)],
    [B(1, 2, "N"), B(1, 1, "E"), B(3, 1, "E"), B(2, 2, "S")])
# 22 Ayırıcının yönü: eşleşmeyen yukarı
lvl(22, 5, 5, "practice", "splitter_dir",
    [S(0, 2, "E", "blok", "yellow", count=2, every=4), S(0, 4, "E", "blok", "red", count=2, every=4), SP(2, 2, "yellow", "E", "N"),
     O(4, 2, "blok", "yellow", count=2), O(2, 0, "blok", "red", count=2)],
    [B(1, 2, "E"), B(1, 4, "E"), K(2, 4, "W", "N"), B(2, 3, "N"), B(3, 2, "E"), B(2, 1, "N")])
# 23 Boya sonra ayır
lvl(23, 6, 4, "practice", "paint_split",
    [S(0, 1, "E", "top", "none", count=2, every=4), S(0, 3, "E", "top", "red", count=2, every=4, start=2), PAINT(2, 1, "E", "blue"),
     SP(4, 1, "blue", "E", "S"), O(5, 1, "top", "blue", count=2), O(4, 3, "top", "red", count=2)],
    [B(1, 1, "E"), B(3, 1, "E"), B(1, 3, "E"), B(2, 3, "E"), K(3, 3, "W", "N"), B(3, 2, "N"), B(4, 2, "S")], extra={"belt": 1})
# 24 Dinlenme
lvl(24, 5, 5, "rest", None,
    [S(0, 0, "E", "top", "green", count=1), S(0, 4, "E", "top", "yellow", count=1, start=2), SP(2, 2, "green", "E", "S"),
     O(4, 2, "top", "green"), O(2, 4, "top", "yellow")],
    [K(1, 0, "W", "S"), B(1, 1, "S"), K(1, 2, "N", "E"), B(3, 2, "E"), B(2, 3, "S"), B(1, 4, "E")], extra={"corner": 1})
# 25 Kes, ayır
lvl(25, 6, 5, "practice", "cut_split",
    [S(0, 2, "E", "ham", "none", count=2, every=4), CUT(1, 2, "E", "blok"), S(3, 4, "N", "top", "blue", count=2, every=4, start=3),
     SP(3, 2, "none", "E", "N"), O(5, 2, "blok", "none", count=2), O(3, 0, "top", "blue", count=2)],
    [B(2, 2, "E"), B(3, 3, "N"), B(4, 2, "E"), B(3, 1, "N")], extra={"belt": 1})
# 26 Boss: boyanan sarılar sağa, kırmızılar aşağı
lvl(26, 6, 6, "boss", None,
    [S(0, 1, "E", "blok", "none", count=2, every=4), PAINT(2, 1, "S", "yellow"), S(0, 3, "E", "blok", "red", count=2, every=4),
     SP(2, 3, "yellow", "E", "S"), O(4, 1, "blok", "yellow", count=2), O(2, 5, "blok", "red", count=2), WALL(3, 2), WALL(1, 4)],
    [B(1, 1, "E"), B(2, 2, "S"), B(1, 3, "E"), B(3, 3, "E"), K(4, 3, "W", "N"), B(4, 2, "N"), B(2, 4, "S")], extra={"belt": 1}, reward="shiny:blok_yellow")
# 27 İki ayırıcı, üç renk
lvl(27, 6, 5, "teach", "two_splitters",
    [S(0, 1, "E", "top", "red", count=1), S(2, 4, "N", "top", "blue", count=1), S(2, 0, "S", "top", "yellow", count=1),
     SP(3, 1, "red", "E", "S"), SP(3, 3, "blue", "S", "E"), O(5, 1, "top", "red"), O(3, 4, "top", "blue"), O(5, 3, "top", "yellow")],
    [B(1, 1, "E"), B(2, 1, "E"), B(2, 3, "N"), B(2, 2, "N"), B(4, 1, "E"), B(3, 2, "S"), B(4, 3, "E")])
# 28 Kırmızı gövde arabaya, mavi gövde pakete
lvl(28, 5, 5, "practice", "split_join",
    [S(0, 1, "E", "govde", "red", count=1), S(1, 4, "N", "govde", "blue", count=1, start=2), SP(2, 1, "red", "E", "S"),
     JOIN(3, 1, "E"), S(3, 4, "N", "teker", count=1, start=1), O(4, 1, "araba", "red"), O(2, 4, "govde", "blue")],
    [B(1, 3, "N"), B(1, 2, "N"), B(1, 1, "E"), B(3, 3, "N"), B(3, 2, "N"), B(2, 2, "S"), B(2, 3, "S")])
# 29 Dinlenme
lvl(29, 5, 4, "rest", None,
    [S(0, 0, "E", "blok", "blue", count=1), S(0, 2, "E", "blok", "green", count=1, start=2), SP(2, 1, "blue", "E", "S"),
     O(4, 1, "blok", "blue"), O(2, 3, "blok", "green")],
    [K(1, 0, "W", "S"), B(1, 2, "N"), B(1, 1, "E"), B(3, 1, "E"), B(2, 2, "S")], extra={"belt": 1})
# 30 Tuzak: kırmızı boyacıya girmemeli (boyalıyı boyamaz)
lvl(30, 5, 5, "twist", "split_trap",
    [S(0, 1, "E", "top", "none", count=2, every=4), S(1, 4, "N", "top", "red", count=2, every=4), SP(2, 1, "red", "E", "S"),
     PAINT(2, 2, "S", "blue"), O(4, 1, "top", "red", count=2), O(2, 4, "top", "blue", count=2)],
    [B(1, 1, "E"), B(1, 3, "N"), B(1, 2, "N"), B(3, 1, "E"), B(2, 3, "S")], extra={"belt": 1, "corner": 1})
# 31 Kes, ayır, boya
lvl(31, 6, 5, "practice", "cut_split_paint",
    [S(0, 2, "E", "ham", "none", count=2, every=4), CUT(1, 2, "E", "top"), S(3, 4, "N", "top", "blue", count=2, every=4, start=3),
     SP(3, 2, "blue", "N", "E"), PAINT(5, 2, "S", "green"), O(3, 0, "top", "blue", count=2), O(5, 4, "top", "green", count=2)],
    [B(2, 2, "E"), B(3, 3, "N"), B(3, 1, "N"), B(4, 2, "E"), B(5, 3, "S")], extra={"belt": 1})
# 32 Boss: üç renk, üç kutu, duvarlar
lvl(32, 7, 6, "boss", None,
    [S(0, 1, "E", "blok", "red", count=2, every=6), S(2, 5, "N", "blok", "blue", count=2, every=6, start=2), S(2, 0, "S", "blok", "yellow", count=2, every=6, start=4),
     SP(3, 1, "red", "E", "S"), SP(3, 3, "blue", "S", "E"), O(6, 1, "blok", "red", count=2), O(3, 5, "blok", "blue", count=2), O(6, 3, "blok", "yellow", count=2),
     WALL(4, 2), WALL(1, 3)],
    [B(1, 1, "E"), B(2, 1, "E"), B(2, 4, "N"), B(2, 3, "N"), B(2, 2, "N"), B(4, 1, "E"), B(5, 1, "E"), B(3, 2, "S"), B(3, 4, "S"), B(4, 3, "E"), B(5, 3, "E")], extra={"belt": 1}, reward="costume:kask")


def build():
    out_dir = os.path.join(ROOT, "Data", "levels")
    vec_path = os.path.join(ROOT, "Data", "tests", "vectors.json")
    vectors = [v for v in json.load(open(vec_path, encoding="utf-8")) if not v["level"].startswith("k2_")]
    for d in L:
        lid = f"k2_{d['n'] - 20:03d}"
        level = dict(id=lid, v=1, w=d["w"], h=d["h"],
                     order=[dict(shape=o["accepts"]["shape"], color=o["accepts"]["color"], count=o["count"]) for o in d["cells"] if o["t"] == "output"],
                     cells=d["cells"], inventory=inventory_of(d["design"], d["extra"]))
        r = simulate(level, d["design"], R)
        assert r["result"] == "success", (lid, r)
        par = len(d["design"])
        mn, sol, nodes = solve(level, R, max_pieces=par)
        assert mn is not None and mn <= par, (lid, mn)
        vis = r["visits"]
        ordered = sorted(d["design"], key=lambda p: vis.get((p["x"], p["y"]), 999))
        prefill = ordered[: math.ceil(par / 2)]
        level.update(par=par, ustaPar=mn, solution=ordered, prefill=[dict(x=p["x"], y=p["y"]) for p in prefill],
                     newElement=d["new"], beat=d["beat"], reward=d["reward"], ticksToSolve=r["tick"])
        json.dump(level, open(os.path.join(out_dir, lid + ".json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        bad = simulate(level, [], R)
        vectors.append(dict(level=lid, placements=ordered, expect=dict(result="success", tick=r["tick"])))
        vectors.append(dict(level=lid, placements=[], expect=dict(result=bad["result"], tick=bad["tick"], cell=bad["cell"])))
        print(lid, d["w"], d["h"], d["beat"], d["new"], "par", par, "min", mn, "tick", r["tick"], "nodes", nodes)
    json.dump(vectors, open(vec_path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)

if __name__ == "__main__":
    build()
