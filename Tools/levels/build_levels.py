#!/usr/bin/env python3
"""Kat 1 bölümleri 1–20: tasarım → simülasyonla doğrulama → çözücüyle par/ustaPar → JSON."""
import json, os, math
from sim import simulate, solve, load_recipes

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, "..", "..")
R = load_recipes()

def S(x, y, d, shape="ham", color="none", count=1, every=2, start=0):
    c = dict(x=x, y=y, t="source", dir=d, emit=dict(shape=shape, color=color), count=count, every=every, locked=True)
    if start:
        c["start"] = start
    return c

def O(x, y, shape, color="none", count=1):
    return dict(x=x, y=y, t="output", accepts=dict(shape=shape, color=color), count=count, locked=True)

def CUT(x, y, d, to):   return dict(x=x, y=y, t="cutter", dir=d, to=to, locked=True)
def PAINT(x, y, d, c):  return dict(x=x, y=y, t="painter", dir=d, color=c, locked=True)
def JOIN(x, y, d, r="araba"): return dict(x=x, y=y, t="joiner", dir=d, recipe=r, locked=True)
def WALL(x, y):         return dict(x=x, y=y, t="wall", locked=True)
def LB(x, y, d):        return dict(x=x, y=y, t="belt", dir=d, locked=True)
def B(x, y, d):         return dict(x=x, y=y, t="belt", dir=d)
def K(x, y, i, o):      return {"x": x, "y": y, "t": "corner", "in": i, "out": o}

L = []
def lvl(n, w, h, beat, new, cells, design, extra=None, start=None, order_note=None, reward=None):
    L.append(dict(n=n, w=w, h=h, beat=beat, new=new, cells=cells, design=design, extra=extra or {}, start=start or [], reward=reward))

# 1 Döndür: hazır bant yanlış yönde, dokunup çevir (0 parça)
lvl(1, 4, 4, "teach", "rotate",
    [S(0, 1, "E", "top", "red"), LB(1, 1, "E"), O(3, 1, "top", "red")],
    [], start=[dict(x=2, y=1, t="belt", dir="N")], reward=None)
# 2 Sürükle-bırak
lvl(2, 4, 4, "practice", "drag",
    [S(0, 2, "E", "top", "red"), O(3, 2, "top", "red")],
    [B(1, 2, "E"), B(2, 2, "E")], reward=None)
# 3 Köşe
lvl(3, 5, 4, "teach", "corner",
    [S(0, 1, "E", "top", "blue"), O(2, 3, "top", "blue")],
    [B(1, 1, "E"), K(2, 1, "W", "S"), B(2, 2, "S")], extra={"belt": 1}, reward=None)
# 4 Kesici
lvl(4, 5, 4, "teach", "cutter",
    [S(0, 1, "E"), CUT(2, 1, "E", "blok"), O(4, 2, "blok")],
    [B(1, 1, "E"), K(3, 1, "W", "S"), B(3, 2, "E")], extra={"belt": 1}, reward=None)
# 5 İki kaynak, tek çıkış
lvl(5, 5, 5, "practice", "two_sources",
    [S(0, 1, "E"), S(2, 4, "N"), CUT(2, 1, "E", "blok"), O(4, 1, "blok", count=2)],
    [B(1, 1, "E"), B(2, 3, "N"), B(2, 2, "N"), B(3, 1, "E")], extra={"belt": 1, "corner": 1})
# 6 Boyacı
lvl(6, 5, 5, "teach", "painter",
    [S(0, 0, "E"), CUT(2, 0, "S", "top"), PAINT(2, 2, "E", "red"), O(4, 3, "top", "red")],
    [B(1, 0, "E"), B(2, 1, "S"), K(3, 2, "W", "S"), K(3, 3, "N", "E")], extra={"belt": 1}, reward="shiny:top_red")
# 7 Sıra önemli (kes → boya)
lvl(7, 5, 5, "practice", "order",
    [S(0, 1, "E"), CUT(2, 1, "E", "blok"), PAINT(3, 3, "E", "blue"), O(4, 3, "blok", "blue")],
    [B(1, 1, "E"), K(3, 1, "W", "S"), B(3, 2, "S")], extra={"belt": 1, "corner": 1}, reward=None)
# 8 Dinlenme
lvl(8, 5, 5, "rest", None,
    [S(0, 2, "E", "top", "yellow"), O(2, 0, "top", "yellow")],
    [B(1, 2, "E"), K(2, 2, "W", "N"), B(2, 1, "N")], extra={"belt": 1}, reward=None)
# 9 Engel
lvl(9, 6, 5, "practice", "wall",
    [S(0, 2, "E"), WALL(2, 1), WALL(2, 2), WALL(2, 3), WALL(2, 4), CUT(3, 0, "E", "blok"), O(4, 1, "blok")],
    [K(1, 2, "W", "N"), B(1, 1, "N"), K(1, 0, "S", "E"), B(2, 0, "E"), K(4, 0, "W", "S")], extra={"belt": 1, "corner": 1})
# 10 Boss: 3'lü kırmızı blok
lvl(10, 6, 6, "boss", None,
    [S(0, 0, "E", count=3, every=3), CUT(2, 0, "S", "blok"), PAINT(4, 2, "S", "red"), O(3, 4, "blok", "red", count=3), WALL(3, 0), WALL(1, 2)],
    [B(1, 0, "E"), B(2, 1, "S"), K(2, 2, "N", "E"), B(3, 2, "E"), B(4, 3, "S"), K(4, 4, "N", "W")], extra={"belt": 1, "corner": 1}, reward="costume:tulum")
# 11 Birleştirici
lvl(11, 6, 6, "teach", "joiner",
    [S(0, 1, "E"), CUT(2, 1, "E", "govde"), S(4, 4, "N", "teker"), JOIN(4, 1, "E"), O(5, 1, "araba")],
    [B(1, 1, "E"), B(3, 1, "E"), B(4, 3, "N"), B(4, 2, "N")], extra={"belt": 1}, reward=None)
# 12 Senkron
lvl(12, 6, 6, "practice", "sync",
    [S(0, 3, "E"), CUT(1, 3, "E", "govde"), S(0, 0, "E", "teker"), JOIN(3, 1, "E"), O(4, 1, "araba")],
    [B(2, 3, "E"), K(3, 3, "W", "N"), B(3, 2, "N"), B(1, 0, "E"), K(2, 0, "W", "S"), K(2, 1, "N", "E")], extra={"belt": 1, "corner": 1})
# 13 Birleştirici + boyacı
lvl(13, 6, 6, "practice", "join_paint",
    [S(0, 1, "E"), CUT(2, 1, "E", "govde"), S(4, 4, "N", "teker"), JOIN(4, 1, "E"), PAINT(5, 1, "S", "red"), O(5, 4, "araba", "red")],
    [B(1, 1, "E"), B(3, 1, "E"), B(4, 3, "N"), B(4, 2, "N"), B(5, 2, "S"), B(5, 3, "S")], extra={"belt": 1, "corner": 1}, reward=None)
# 14 Dinlenme
lvl(14, 6, 6, "rest", None,
    [S(0, 2, "E"), CUT(1, 2, "E", "govde"), S(3, 4, "N", "teker"), JOIN(3, 2, "E"), O(5, 3, "araba")],
    [B(2, 2, "E"), B(3, 3, "N"), K(4, 2, "W", "S"), K(4, 3, "N", "E")], extra={"belt": 1})
# 15 Tuzak: kısa yol yanlış boyacıdan geçer
lvl(15, 6, 6, "twist", "trap",
    [S(0, 2, "E"), CUT(1, 2, "E", "blok"), PAINT(3, 2, "E", "red"), PAINT(3, 4, "E", "blue"), O(5, 2, "blok", "blue")],
    [K(2, 2, "W", "S"), B(2, 3, "S"), K(2, 4, "N", "E"), K(4, 4, "W", "N"), B(4, 3, "N"), K(4, 2, "S", "E")], extra={"belt": 2, "corner": 1}, reward="shiny:blok_blue")
# 16 Paylaşım: iki kaynak aynı kesici + boyacı
lvl(16, 7, 6, "practice", "share",
    [S(3, 0, "S"), S(3, 5, "N", start=1), CUT(3, 2, "E", "blok"), PAINT(5, 2, "S", "blue"), O(5, 4, "blok", "blue", count=2)],
    [B(3, 1, "S"), B(3, 4, "N"), B(3, 3, "N"), B(4, 2, "E"), B(5, 3, "S")], extra={"belt": 2, "corner": 1})
# 17 Kilitli hazır bantlar
lvl(17, 7, 6, "twist", "locked_belts",
    [S(0, 1, "E"), LB(2, 1, "S"), CUT(2, 3, "E", "blok"), PAINT(4, 3, "N", "yellow"), O(6, 1, "blok", "yellow"), WALL(3, 1), WALL(3, 2)],
    [B(1, 1, "E"), B(2, 2, "S"), B(3, 3, "E"), B(4, 2, "N"), K(4, 1, "S", "E"), B(5, 1, "E")], extra={"belt": 1, "corner": 1}, reward=None)
# 18 Dinlenme, set tamam
lvl(18, 7, 7, "rest", None,
    [S(0, 3, "E"), CUT(2, 3, "E", "top"), PAINT(4, 3, "S", "green"), WALL(5, 3), O(6, 3, "top", "green")],
    [B(1, 3, "E"), B(3, 3, "E"), K(4, 4, "N", "E"), B(5, 4, "E"), K(6, 4, "W", "N")], extra={"belt": 1}, reward=None)
# 19 Hepsi
lvl(19, 7, 7, "practice", "all",
    [S(0, 0, "E"), CUT(2, 0, "S", "govde"), PAINT(2, 3, "E", "red"), JOIN(5, 3, "E"), S(5, 6, "N", "teker", start=5), O(6, 2, "araba", "red"), WALL(3, 1), WALL(4, 1)],
    [B(1, 0, "E"), B(2, 1, "S"), B(2, 2, "S"), B(3, 3, "E"), B(4, 3, "E"), B(5, 5, "N"), B(5, 4, "N"), K(6, 3, "W", "N")], extra={"belt": 1, "corner": 1})
# 20 Boss: 2 mavi araba
lvl(20, 7, 7, "boss", None,
    [S(0, 0, "E", count=2, every=4), CUT(2, 0, "S", "govde"), PAINT(2, 3, "E", "blue"), JOIN(5, 3, "E"),
     S(5, 6, "N", "teker", count=2, every=4, start=5), O(6, 1, "araba", "blue", count=2), WALL(3, 1), WALL(4, 1), WALL(3, 5)],
    [B(1, 0, "E"), B(2, 1, "S"), B(2, 2, "S"), B(3, 3, "E"), B(4, 3, "E"), B(5, 5, "N"), B(5, 4, "N"), K(6, 3, "W", "N"), B(6, 2, "N")], extra={"belt": 1, "corner": 1}, reward="costume:kask")

ORDER_TR = {"top": "top", "blok": "blok", "araba": "araba"}

def inventory_of(design, extra):
    inv = {}
    for p in design:
        inv[p["t"]] = inv.get(p["t"], 0) + 1
    for k, v in extra.items():
        inv[k] = inv.get(k, 0) + v
    return inv

def build():
    os.makedirs(os.path.join(ROOT, "Data", "levels"), exist_ok=True)
    report = []
    vectors = []
    for d in L:
        lid = f"k1_{d['n']:03d}"
        out = [c for c in d["cells"] if c["t"] == "output"][0]
        level = dict(id=lid, v=1, w=d["w"], h=d["h"],
                     order=[dict(shape=o["accepts"]["shape"], color=o["accepts"]["color"], count=o["count"]) for o in d["cells"] if o["t"] == "output"],
                     cells=d["cells"], inventory=inventory_of(d["design"], d["extra"]), start=d["start"])
        # tasarım çözümü (start parçalarının doğru yönleri dahil)
        start_fixed = []
        if d["n"] == 1:
            start_fixed = [dict(x=2, y=1, t="belt", dir="E")]
        r = simulate(level, start_fixed + d["design"], R)
        assert r["result"] == "success", (lid, r["result"], r["tick"], r["cell"])
        par = len(d["design"])
        mn, sol, nodes = solve(level, R, max_pieces=par)
        assert mn is not None and mn <= par, (lid, mn)
        # çözüm sırası: parçanın ilk ziyaret tiki
        vis = r["visits"]
        ordered = sorted(d["design"], key=lambda p: vis.get((p["x"], p["y"]), 999))
        prefill = ordered[: math.ceil(par / 2)] if par else []
        level.update(par=par, ustaPar=mn, solution=ordered, prefill=[dict(x=p["x"], y=p["y"]) for p in prefill],
                     startSolution=start_fixed, newElement=d["new"], beat=d["beat"], reward=d["reward"],
                     ticksToSolve=r["tick"])
        if not level["start"]:
            del level["start"], level["startSolution"]
        with open(os.path.join(ROOT, "Data", "levels", lid + ".json"), "w", encoding="utf-8") as fh:
            json.dump(level, fh, ensure_ascii=False, indent=1)
        # hatalı yerleşim vektörleri: çözümsüz deneme ilk hata
        bad = simulate(level, list(d['start']), R)
        vectors.append(dict(level=lid, placements=start_fixed + ordered, expect=dict(result="success", tick=r["tick"])))
        vectors.append(dict(level=lid, placements=list(d['start']), expect=dict(result=bad["result"], tick=bad["tick"], cell=bad["cell"])))
        report.append((lid, d["w"], d["h"], d["beat"], d["new"], par, mn, r["tick"], nodes, level["inventory"], bad["result"]))
    with open(os.path.join(ROOT, "Data", "tests", "vectors.json"), "w", encoding="utf-8") as fh:
        json.dump(vectors, fh, ensure_ascii=False, indent=1)
    for row in report:
        print(*row)

if __name__ == "__main__":
    os.makedirs(os.path.join(ROOT, "Data", "tests"), exist_ok=True)
    build()
