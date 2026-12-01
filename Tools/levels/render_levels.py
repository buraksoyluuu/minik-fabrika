#!/usr/bin/env python3
"""Bölüm önizlemeleri: görsel kitin çizim fonksiyonlarıyla izometrik başlangıç ve çözüm görüntüsü."""
import json, os, sys, subprocess, glob
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "art"))
import gen as G
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "docs", "level-previews"); os.makedirs(OUT, exist_ok=True)

def piece_svg(c):
    t = c["t"]
    if t == "belt":
        return G.belt_straight("EW" if c["dir"] in "EW" else "NS") + G.arrow(c["dir"])
    if t == "corner":
        key = {frozenset("NE"): "NE", frozenset("ES"): "ES", frozenset("SW"): "SW", frozenset("WN"): "WN"}[frozenset(c["in"] + c["out"])]
        return G.belt_corner(key) + G.corner_arrow(c["in"], c["out"])
    if t == "wall": return G.wall_tile()
    if t == "source": return G.m_source() + G.port(c["dir"])
    if t == "output": return G.m_output()
    if t == "cutter": return G.m_cutter() + G.port(c["dir"])
    if t == "painter": return G.m_painter(c["color"]) + G.port(c["dir"])
    if t == "joiner": return G.m_joiner() + G.port(c["dir"])
    return G.grid_cell()

def render(level, with_solution):
    W, H = level["w"], level["h"]
    items = {(c["x"], c["y"]): c for c in level["cells"]}
    if with_solution:
        for p in level.get("startSolution", []) + level["solution"]:
            items[(p["x"], p["y"])] = p
    else:
        for p in level.get("start", []):
            items[(p["x"], p["y"])] = p
    pre = {(p["x"], p["y"]) for p in level.get("prefill", [])}
    span = (W + H) * 64
    w = span + 40
    h = (W + H) * 32 + 200
    ox = H * 64 + 20 - 80
    s = f'<rect width="{w}" height="{h}" fill="#F3E9D7"/>'
    cells = sorted(((x, y) for x in range(W) for y in range(H)), key=lambda p: (p[0] + p[1], p[0]))
    for x, y in cells:
        sx = ox + (x - y) * 64
        sy = (x + y) * 32 + 40
        body = piece_svg(items[(x, y)]) if (x, y) in items else G.grid_cell()
        s += f'<g transform="translate({sx} {sy})">{body}</g>'
    return G.svg(w, h, s)

for f in sorted(glob.glob(os.path.join(HERE, "..", "..", "Data", "levels", "*.json"))):
    lv = json.load(open(f, encoding="utf-8"))
    for tag, sol in (("start", False), ("solution", True)):
        sp = os.path.join(OUT, f"{lv['id']}_{tag}.svg")
        open(sp, "w").write(render(lv, sol))
        subprocess.run(["rsvg-convert", "-w", "520", sp, "-o", sp[:-4] + ".png"], check=True)
print("ok")
