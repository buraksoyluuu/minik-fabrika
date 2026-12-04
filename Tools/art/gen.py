#!/usr/bin/env python3
"""Minik Fabrika – görsel asset üretici (SVG). Tüm çizimler buradan çıkar; değiştirilip yeniden çalıştırılabilir."""
import math, os, json

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "svg")

INK = "#1E2A4A"
C = {
    "red":    ("#FF5A4E", "#D9433A", "#B8342D"),
    "blue":   ("#2F7BF6", "#1F5FCC", "#174AA3"),
    "yellow": ("#FFC531", "#E0A400", "#B98700"),
    "green":  ("#3DBE6A", "#2A9A52", "#1F7A40"),
    "teal":   ("#12A594", "#0C8576", "#08685C"),
    "slate":  ("#4D5880", "#3B4566", "#2A3352"),
    "white":  ("#F4F6FB", "#D5DCEA", "#B7C0D6"),
    "grey":   ("#E8EDF6", "#C5CEDF", "#A3AFC8"),
    "wood":   ("#D9A86C", "#C98B4B", "#A8723C"),
    "cream":  ("#F3E9D7", "#E3D3B6", "#CDB993"),
    "lav":    ("#8FA0C7", "#6F80AA", "#56658C"),
}
SW = 3  # çizgi kalınlığı (128 px karo ölçeğinde)

def f(x):
    return f"{x:.1f}".rstrip("0").rstrip(".")

def pts(ps):
    return " ".join(f"{f(x)},{f(y)}" for x, y in ps)

def poly(ps, fill, stroke=INK, sw=SW, extra=""):
    return f'<polygon points="{pts(ps)}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}" stroke-linejoin="round" {extra}/>'

def pline(ps, stroke, sw, extra=""):
    return f'<polyline points="{pts(ps)}" fill="none" stroke="{stroke}" stroke-width="{sw}" stroke-linecap="round" stroke-linejoin="round" {extra}/>'

def svg(w, h, body, title=""):
    t = f"<title>{title}</title>" if title else ""
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{w}" height="{h}">{t}{body}</svg>\n'

# ---------------- izometrik projeksiyon (karo 128x64, tuval 160x200) ----------------
TW, TH = 128, 64
OX, OY = 80, 118   # (u=0,v=0) üst köşe

def P(u, v, z=0.0, ox=OX, oy=OY, s=1.0):
    return (ox + (u - v) * TW / 2 * s, oy + (u + v) * TH / 2 * s - z * s)

def box(u0, v0, u1, v1, z0, z1, col, **kw):
    top, left, right = col
    p = lambda u, v, z: P(u, v, z, **kw)
    out = []
    out.append(poly([p(u0, v1, z0), p(u1, v1, z0), p(u1, v1, z1), p(u0, v1, z1)], left))   # ön-sol yüz (v=v1)
    out.append(poly([p(u1, v0, z0), p(u1, v1, z0), p(u1, v1, z1), p(u1, v0, z1)], right))  # ön-sağ yüz (u=u1)
    out.append(poly([p(u0, v0, z1), p(u1, v0, z1), p(u1, v1, z1), p(u0, v1, z1)], top))
    return "".join(out)

def top_ellipse(cu, cv, r, z, fill, n=40, **kw):
    ps = [P(cu + r * math.cos(t), cv + r * math.sin(t), z, **kw) for t in [i * 2 * math.pi / n for i in range(n)]]
    return poly(ps, fill)

def cylinder(cu, cv, r, z0, z1, col, n=40, **kw):
    top, side, _ = col
    # yan yüz: ekranda görünen yarım
    ring0 = [P(cu + r * math.cos(t), cv + r * math.sin(t), z0, **kw) for t in [i * 2 * math.pi / n for i in range(n)]]
    ring1 = [P(cu + r * math.cos(t), cv + r * math.sin(t), z1, **kw) for t in [i * 2 * math.pi / n for i in range(n)]]
    # görünen yay: ekran-aşağı yönündeki noktalar (u+v büyük) -> açı -45..135 derece
    a0, a1 = -math.pi / 4, 3 * math.pi / 4
    arc = lambda z: [P(cu + r * math.cos(t), cv + r * math.sin(t), z, **kw) for t in [a0 + (a1 - a0) * i / 24 for i in range(25)]]
    side_ps = arc(z0) + list(reversed(arc(z1)))
    return poly(side_ps, side) + poly(ring1, top)

# ---------------- katmanlar: zemin ve bant ----------------
SLAB = 14

def floor_tile():
    return box(0, 0, 1, 1, 0, 8, C["cream"]) + poly([P(.12, .12, 8), P(.88, .12, 8), P(.88, .88, 8), P(.12, .88, 8)], "none", "#E3D3B6", 2)

def grid_cell():
    return box(0, 0, 1, 1, 0, SLAB, ("#5D6A93", C["slate"][1], C["slate"][2])) + \
        poly([P(.1, .1, SLAB), P(.9, .1, SLAB), P(.9, .9, SLAB), P(.1, .9, SLAB)], "none", "#6E7BA6", 2)

def wall_tile():
    s = box(0.02, 0.02, 0.98, 0.98, 0, 64, ("#D5DEF0", "#9AA6C3", "#7F8BAA"))
    # tuğla derzleri
    for z in (22, 43):
        s += pline([P(0.02, 0.98, z), P(0.98, 0.98, z)], "#6E7BA0", 2)
        s += pline([P(0.98, 0.02, z), P(0.98, 0.98, z)], "#66729A", 2)
    return s

BELT_TOP = ("#2E3756", C["slate"][1], C["slate"][2])

def belt_straight(axis):
    s = box(0, 0, 1, 1, 0, SLAB, BELT_TOP)
    if axis == "EW":
        s += poly([P(0, .2, SLAB), P(1, .2, SLAB), P(1, .8, SLAB), P(0, .8, SLAB)], "#46517A", INK, 2)
        for u in (.1, .3, .5, .7, .9):
            s += pline([P(u, .22, SLAB), P(u, .78, SLAB)], "#5F6B95", 3)
    else:
        s += poly([P(.2, 0, SLAB), P(.8, 0, SLAB), P(.8, 1, SLAB), P(.2, 1, SLAB)], "#46517A", INK, 2)
        for v in (.1, .3, .5, .7, .9):
            s += pline([P(.22, v, SLAB), P(.78, v, SLAB)], "#5F6B95", 3)
    return s

CORNER_CENTER = {"NE": (1, 0), "ES": (1, 1), "SW": (0, 1), "WN": (0, 0)}

def _arc(cu, cv, r, a0, a1, z, n=20):
    return [P(cu + r * math.cos(a0 + (a1 - a0) * i / n), cv + r * math.sin(a0 + (a1 - a0) * i / n), z) for i in range(n + 1)]

def belt_corner(key):
    cu, cv = CORNER_CENTER[key]
    a = math.atan2(.5 - cv, .5 - cu)
    a0, a1 = a - math.pi / 4, a + math.pi / 4
    s = box(0, 0, 1, 1, 0, SLAB, BELT_TOP)
    outer = _arc(cu, cv, .8, a0, a1, SLAB)
    inner = _arc(cu, cv, .2, a1, a0, SLAB)
    s += poly(outer + inner, "#46517A", INK, 2)
    for k in range(1, 5):
        t = a0 + (a1 - a0) * k / 5
        s += pline([P(cu + .22 * math.cos(t), cv + .22 * math.sin(t), SLAB), P(cu + .78 * math.cos(t), cv + .78 * math.sin(t), SLAB)], "#5F6B95", 3)
    return s

def bridge():
    s = belt_straight("EW")
    s += box(.2, -.02, .8, .25, SLAB, 30, ("#8FA0C7", "#6F80AA", "#56658C"))
    s += box(.2, .75, .8, 1.02, SLAB, 30, ("#8FA0C7", "#6F80AA", "#56658C"))
    s += box(.2, .0, .8, 1.0, 30, 38, ("#46517A", "#3B4566", "#2A3352"))
    for v in (.15, .35, .55, .75, .9):
        s += pline([P(.24, v, 38), P(.76, v, 38)], "#5F6B95", 3)
    return s

# ---------------- yön okları ----------------
DIRV = {"E": 0, "S": math.pi / 2, "W": math.pi, "N": -math.pi / 2}

def _rot(ps, ang, c=(.5, .5)):
    out = []
    for u, v in ps:
        du, dv = u - c[0], v - c[1]
        out.append((c[0] + du * math.cos(ang) - dv * math.sin(ang), c[1] + du * math.sin(ang) + dv * math.cos(ang)))
    return out

ARROW = [(.28, .43), (.54, .43), (.54, .31), (.76, .5), (.54, .69), (.54, .57), (.28, .57)]

def arrow(d, z=SLAB + 1, fill="#FFC531"):
    return poly([P(u, v, z) for u, v in _rot(ARROW, DIRV[d])], fill, INK, 2.5)

PORT = [(.86, .44), (.97, .44), (.97, .38), (1.07, .5), (.97, .62), (.97, .56), (.86, .56)]

def port(d):
    return poly([P(u, v, SLAB + 1) for u, v in _rot(PORT, DIRV[d])], "#FFC531", INK, 2.5)

EDGE_MID = {"N": (.5, 0), "E": (1, .5), "S": (.5, 1), "W": (0, .5)}

def corner_arrow(i, o):
    shared = {frozenset("NE"): (1, 0), frozenset("ES"): (1, 1), frozenset("SW"): (0, 1), frozenset("WN"): (0, 0)}
    cu, cv = shared[frozenset(i + o)]
    pe, px = EDGE_MID[i], EDGE_MID[o]
    ae = math.atan2(pe[1] - cv, pe[0] - cu)
    ax = math.atan2(px[1] - cv, px[0] - cu)
    while ax - ae > math.pi: ax -= 2 * math.pi
    while ae - ax > math.pi: ax += 2 * math.pi
    a0 = ae + (ax - ae) * .12
    a1 = ae + (ax - ae) * .62
    z = SLAB + 1
    line = _arc(cu, cv, .5, a0, a1, z, 16)
    # ok başı: bitiş teğeti
    tu, tv = cu + .5 * math.cos(a1), cv + .5 * math.sin(a1)
    sgn = 1 if ax > ae else -1
    du, dv = -math.sin(a1) * sgn, math.cos(a1) * sgn
    nu, nv = -dv, du
    head = [(tu + nu * .14, tv + nv * .14), (tu + du * .22, tv + dv * .22), (tu - nu * .14, tv - nv * .14)]
    return pline(line, INK, 13) + pline(line, "#FFC531", 7) + poly([P(u, v, z) for u, v in head], "#FFC531", INK, 2.5)

# ---------------- desen işaretleri (renk körlüğü) ----------------
PATTERN = {"red": "dots", "blue": "stripes", "yellow": "star", "green": "tri"}

def pattern_on_face(kind, origin, du, dv, size=1.0):
    """origin: yüz üzerindeki merkez (ekran px), du/dv: yüz eksenleri (ekran vektörleri, birim=yarım genişlik)."""
    ox, oy = origin
    m = lambda a, b: (ox + du[0] * a + dv[0] * b, oy + du[1] * a + dv[1] * b)
    s = ""
    if kind == "dots":
        for a, b in ((-.45, -.35), (.45, -.35), (0, .3)):
            c = [m(a + .18 * math.cos(t), b + .18 * math.sin(t)) for t in [k * math.pi / 8 for k in range(16)]]
            s += poly(c, "#FFFFFF", INK, 1.5)
    elif kind == "stripes":
        for a in (-.5, 0, .5):
            s += poly([m(a - .12, -.7), m(a + .12, -.7), m(a + .12, .7), m(a - .12, .7)], "#FFFFFF", INK, 1.5)
    elif kind == "star":
        st = []
        for k in range(10):
            r = .62 if k % 2 == 0 else .27
            t = -math.pi / 2 + k * math.pi / 5
            st.append(m(r * math.cos(t), r * math.sin(t)))
        s += poly(st, "#FFFFFF", INK, 1.5)
    elif kind == "tri":
        s += poly([m(0, -.6), m(.6, .45), m(-.6, .45)], "#FFFFFF", INK, 1.5)
    return s

def face_frame(u0, u1, v, z0, z1, **kw):
    """v sabit (ön-sol) yüz için merkez ve eksenler"""
    cu, cz = (u0 + u1) / 2, (z0 + z1) / 2
    o = P(cu, v, cz, **kw)
    a = P(cu + (u1 - u0) / 2, v, cz, **kw)
    b = P(cu, v, cz - (z1 - z0) / 2, **kw)
    return o, (a[0] - o[0], a[1] - o[1]), (b[0] - o[0], b[1] - o[1])

# ---------------- makineler (gövde, yönsüz; yön = ok/port çıkartması) ----------------
BODY = (.16, .16, .84, .84)

def m_cutter():
    s = box(0, 0, 1, 1, 0, SLAB, BELT_TOP)
    s += box(*BODY[:2], *BODY[2:], SLAB, 70, C["teal"])
    for cu in (.36, .64):
        teeth = [P(cu + (.17 if k % 2 == 0 else .12) * math.cos(k * math.pi / 8), .5 + (.17 if k % 2 == 0 else .12) * math.sin(k * math.pi / 8), 70) for k in range(16)]
        s += poly(teeth, "#D5DEF0", INK, 2.5)
        s += top_ellipse(cu, .5, .05, 70, "#FF5A4E")
    s += poly([P(.3, .84, 28), P(.7, .84, 28), P(.7, .84, 44), P(.3, .84, 44)], "#2A3352", INK, 2)
    return s

def m_painter(col):
    s = box(0, 0, 1, 1, 0, SLAB, BELT_TOP)
    s += box(*BODY[:2], *BODY[2:], SLAB, 58, C["white"])
    s += box(.16, .16, .84, .84, 40, 48, C[col])
    s += cylinder(.5, .5, .2, 58, 84, C[col])
    s += top_ellipse(.5, .5, .15, 84, C[col][2])
    o, du, dv = face_frame(.3, .7, .84, 18, 38)
    s += pattern_on_face(PATTERN[col], o, (du[0] * .5, du[1] * .5), (dv[0] * .7, dv[1] * .7))
    return s

def m_joiner():
    s = box(0, 0, 1, 1, 0, SLAB, BELT_TOP)
    s += box(*BODY[:2], *BODY[2:], SLAB, 62, C["yellow"])
    s += cylinder(.36, .4, .13, 62, 76, C["slate"])
    s += cylinder(.64, .6, .13, 62, 76, C["slate"])
    s += top_ellipse(.36, .4, .08, 76, INK)
    s += top_ellipse(.64, .6, .08, 76, INK)
    o, du, dv = face_frame(.3, .7, .84, 22, 46)
    gear = []
    for k in range(16):
        r = .95 if k % 2 == 0 else .7
        t = k * math.pi / 8
        gear.append((o[0] + du[0] * r * .5 * math.cos(t) + dv[0] * r * .8 * math.sin(t), o[1] + du[1] * r * .5 * math.cos(t) + dv[1] * r * .8 * math.sin(t)))
    s += poly(gear, "#FFFFFF", INK, 2)
    return s

def m_splitter(col):
    s = box(0, 0, 1, 1, 0, SLAB, BELT_TOP)
    s += box(*BODY[:2], *BODY[2:], SLAB, 54, C["lav"])
    s += cylinder(.5, .5, .1, 54, 62, C["slate"])
    lamp = [P(.5 + .2 * math.cos(t), .5 + .2 * math.sin(t), 80) for t in [k * math.pi / 12 for k in range(24)]]
    cx, cy = P(.5, .5, 78)
    s += f'<circle cx="{f(cx)}" cy="{f(cy)}" r="17" fill="{C[col][0]}" stroke="{INK}" stroke-width="{SW}"/>'
    s += f'<circle cx="{f(cx - 6)}" cy="{f(cy - 6)}" r="5" fill="#FFFFFF" opacity=".8"/>'
    o, du, dv = face_frame(.3, .7, .84, 22, 42)
    s += pattern_on_face(PATTERN[col], o, (du[0] * .5, du[1] * .5), (dv[0] * .7, dv[1] * .7))
    return s

def m_timer():
    s = box(0, 0, 1, 1, 0, SLAB, BELT_TOP)
    s += box(*BODY[:2], *BODY[2:], SLAB, 66, C["cream"])
    o, du, dv = face_frame(.22, .78, .84, 20, 60)
    ring = [(o[0] + du[0] * .8 * math.cos(t) + dv[0] * .8 * math.sin(t), o[1] + du[1] * .8 * math.cos(t) + dv[1] * .8 * math.sin(t)) for t in [k * math.pi / 16 for k in range(32)]]
    s += poly(ring, "#FFFFFF", INK, 2.5)
    s += pline([o, (o[0] + dv[0] * -.55, o[1] + dv[1] * -.55)], INK, 3)
    s += pline([o, (o[0] + du[0] * .45, o[1] + du[1] * .45)], "#FF5A4E", 3)
    s += cylinder(.5, .5, .08, 66, 80, C["red"])
    return s

def m_source():
    s = box(0, 0, 1, 1, 0, SLAB, BELT_TOP)
    s += box(.12, .12, .88, .88, SLAB, 54, C["wood"])
    for z in (28, 41):
        s += pline([P(.12, .88, z), P(.88, .88, z)], C["wood"][2], 2)
        s += pline([P(.88, .12, z), P(.88, .88, z)], C["wood"][2], 2)
    s += poly([P(.2, .2, 54), P(.8, .2, 54), P(.8, .8, 54), P(.2, .8, 54)], "#5A3B1C", INK, 2)
    s += box(.3, .3, .5, .5, 46, 62, C["grey"])
    s += box(.52, .44, .7, .62, 44, 58, C["grey"])
    return s

def m_output():
    s = box(0, 0, 1, 1, 0, SLAB, BELT_TOP)
    s += box(.12, .12, .88, .88, SLAB, 56, ("#E9BE86", "#D9A86C", "#C98B4B"))
    s += poly([P(.12, .12, 56), P(.5, .12, 56), P(.5, -.1, 74), P(.12, -.1, 74)], "#F0CD9C")
    s += poly([P(.12, .12, 56), P(.12, .5, 56), P(-.1, .5, 74), P(-.1, .12, 74)], "#F0CD9C")
    s += poly([P(.2, .2, 56), P(.8, .2, 56), P(.8, .8, 56), P(.2, .8, 56)], "#6B4A22", INK, 2)
    s += poly([P(.42, .88, 20), P(.58, .88, 20), P(.58, .88, 56), P(.42, .88, 56)], "#FFFFFF", INK, 2)
    o, du, dv = face_frame(.6, .84, .88, 22, 44)
    st = [(o[0] + du[0] * (.55 if k % 2 == 0 else .24) * math.cos(-math.pi / 2 + k * math.pi / 5) + dv[0] * (.55 if k % 2 == 0 else .24) * math.sin(-math.pi / 2 + k * math.pi / 5),
           o[1] + du[1] * (.55 if k % 2 == 0 else .24) * math.cos(-math.pi / 2 + k * math.pi / 5) + dv[1] * (.55 if k % 2 == 0 else .24) * math.sin(-math.pi / 2 + k * math.pi / 5)) for k in range(10)]
    s += poly(st, "#FF5A4E", INK, 2)
    return s

# ---------------- parçalar ve oyuncaklar (64x64, taban merkezi = 32,52) ----------------
PK = dict(ox=32, oy=30, s=.34)  # küçük ölçek projeksiyon

def p_box(u0, v0, u1, v1, z0, z1, col):
    return box(u0, v0, u1, v1, z0, z1, col, **PK)

def part_ham():
    s = p_box(.2, .2, .8, .8, 0, 46, C["grey"])
    s += poly([P(.8, .62, 46, **PK), P(.8, .8, 46, **PK), P(.8, .8, 30, **PK)], C["grey"][2], INK, 2)
    return s

def part_blok(col):
    s = p_box(.2, .2, .8, .8, 0, 52, C[col])
    o, du, dv = face_frame(.2, .8, .8, 0, 52, **PK)
    s += pattern_on_face(PATTERN[col], o, (du[0] * .55, du[1] * .55), (dv[0] * .6, dv[1] * .6))
    return s

def part_top(col):
    cx, cy, r = 32, 36, 20
    s = f'<ellipse cx="32" cy="55" rx="16" ry="5" fill="{INK}" opacity=".18"/>'
    s += f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="{C[col][0]}" stroke="{INK}" stroke-width="{SW}"/>'
    s += f'<path d="M{cx-r+3},{cy+4} A{r},{r} 0 0 0 {cx+r-3},{cy+4} A{r-4},{r-8} 0 0 1 {cx-r+3},{cy+4}z" fill="{C[col][1]}"/>'
    s += pattern_on_face(PATTERN[col], (cx + 2, cy - 1), (11, 0), (0, 11))
    s += f'<circle cx="{cx-8}" cy="{cy-9}" r="4" fill="#FFFFFF" opacity=".85"/>'
    return s

def part_teker():
    s = f'<ellipse cx="32" cy="56" rx="14" ry="4" fill="{INK}" opacity=".18"/>'
    s += f'<ellipse cx="32" cy="36" rx="15" ry="20" fill="#3B4566" stroke="{INK}" stroke-width="{SW}"/>'
    s += f'<ellipse cx="34" cy="36" rx="7" ry="10" fill="#C5CEDF" stroke="{INK}" stroke-width="2"/>'
    s += f'<ellipse cx="34" cy="36" rx="2.5" ry="3.5" fill="{INK}"/>'
    return s

def part_govde(col, wheels=False):
    s = ""
    s += p_box(.05, .25, .95, .75, 10, 34, C[col])
    s += p_box(.3, .3, .72, .7, 34, 54, ("#DDF1FF", "#BFE6FF", "#9ED3F5"))
    s += p_box(.3, .3, .72, .7, 52, 58, C[col])
    o, du, dv = face_frame(.08, .5, .75, 10, 34, **PK)
    s += pattern_on_face(PATTERN[col], o, (du[0] * .5, du[1] * .5), (dv[0] * .6, dv[1] * .6))
    if wheels:
        for u in (.22, .78):
            cx, cy = P(u, .76, 8, **PK)
            s += f'<ellipse cx="{f(cx)}" cy="{f(cy)}" rx="4.5" ry="5.5" fill="#3B4566" stroke="{INK}" stroke-width="2"/>'
            s += f'<ellipse cx="{f(cx)}" cy="{f(cy)}" rx="1.6" ry="2" fill="#C5CEDF"/>'
    return s

# ---------------- Vida ----------------
def vida(pose="idle", costume=False):
    s = ""
    tilt = -8 if pose == "uykulu" else 0
    s += f'<ellipse cx="128" cy="240" rx="58" ry="10" fill="{INK}" opacity=".15"/>'
    # gövde
    s += f'<rect x="84" y="164" width="88" height="62" rx="22" fill="{C["teal"][0]}" stroke="{INK}" stroke-width="6"/>'
    if costume:
        s += f'<path d="M87 196 h82 v8 a20 20 0 0 1 -20 20 h-42 a20 20 0 0 1 -20 -20z" fill="#FF5A4E" stroke="{INK}" stroke-width="5"/>'
        s += f'<path d="M102 196 v-30 M154 196 v-30" stroke="#FF5A4E" stroke-width="8"/>'
        s += f'<path d="M102 196 v-30 M154 196 v-30" stroke="{INK}" stroke-width="2" opacity=".0"/>'
        s += f'<circle cx="102" cy="198" r="4" fill="#FFC531" stroke="{INK}" stroke-width="2"/><circle cx="154" cy="198" r="4" fill="#FFC531" stroke="{INK}" stroke-width="2"/>'
    else:
        s += f'<rect x="112" y="182" width="32" height="22" rx="6" fill="#FFC531" stroke="{INK}" stroke-width="4"/>'
        s += f'<circle cx="120" cy="193" r="3" fill="{INK}"/><circle cx="136" cy="193" r="3" fill="#FF5A4E"/>'
    # kollar
    arms = {
        "idle":   ("M84 184 q-22 6 -26 26", "M172 184 q22 6 26 26"),
        "mutlu":  ("M86 176 q-26 -14 -30 -44", "M170 176 q26 -14 30 -44"),
        "saskin": ("M84 186 q-30 -2 -40 -16", "M172 186 q30 -2 40 -16"),
        "uykulu": ("M86 190 q-14 14 -12 32", "M170 190 q14 14 12 32"),
    }[pose]
    for d in arms:
        s += f'<path d="{d}" fill="none" stroke="{INK}" stroke-width="14" stroke-linecap="round"/>'
        s += f'<path d="{d}" fill="none" stroke="{C["teal"][0]}" stroke-width="7" stroke-linecap="round"/>'
    hands = {"idle": [(58, 212), (198, 212)], "mutlu": [(56, 130), (200, 130)], "saskin": [(44, 170), (212, 170)], "uykulu": [(74, 224), (182, 224)]}[pose]
    for x, y in hands:
        s += f'<circle cx="{x}" cy="{y}" r="9" fill="#FFC531" stroke="{INK}" stroke-width="4"/>'
    # baş
    s += f'<g transform="rotate({tilt} 128 110)">'
    s += f'<path d="M128 56 v-22" stroke="{INK}" stroke-width="7" stroke-linecap="round"/>'
    s += f'<circle cx="128" cy="28" r="11" fill="#FF5A4E" stroke="{INK}" stroke-width="5"/>'
    s += f'<rect x="62" y="56" width="132" height="108" rx="40" fill="{C["teal"][0]}" stroke="{INK}" stroke-width="6"/>'
    s += f'<rect x="80" y="74" width="96" height="70" rx="26" fill="#DFF7F3" stroke="{INK}" stroke-width="4"/>'
    s += f'<circle cx="62" cy="110" r="10" fill="#FFC531" stroke="{INK}" stroke-width="4"/><circle cx="194" cy="110" r="10" fill="#FFC531" stroke="{INK}" stroke-width="4"/>'
    if pose == "idle":
        s += f'<rect x="100" y="92" width="14" height="22" rx="7" fill="{INK}"/><rect x="142" y="92" width="14" height="22" rx="7" fill="{INK}"/>'
        s += f'<path d="M114 126 q14 10 28 0" fill="none" stroke="{INK}" stroke-width="5" stroke-linecap="round"/>'
    elif pose == "mutlu":
        s += f'<path d="M98 106 q9 -14 18 0 M140 106 q9 -14 18 0" fill="none" stroke="{INK}" stroke-width="6" stroke-linecap="round"/>'
        s += f'<path d="M110 118 h36 q-4 18 -18 18 q-14 0 -18 -18z" fill="#FF5A4E" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/>'
        s += f'<circle cx="96" cy="124" r="6" fill="#FF9C94" opacity=".8"/><circle cx="160" cy="124" r="6" fill="#FF9C94" opacity=".8"/>'
    elif pose == "saskin":
        s += f'<rect x="100" y="96" width="12" height="16" rx="6" fill="{INK}"/><circle cx="149" cy="102" r="11" fill="#FFFFFF" stroke="{INK}" stroke-width="4"/><circle cx="149" cy="103" r="5" fill="{INK}"/>'
        s += f'<path d="M110 130 q6 -6 12 0 q6 6 12 0 q6 -6 12 0" fill="none" stroke="{INK}" stroke-width="4" stroke-linecap="round"/>'
    else:
        s += f'<path d="M98 106 q9 8 18 0 M140 106 q9 8 18 0" fill="none" stroke="{INK}" stroke-width="5" stroke-linecap="round"/>'
        s += f'<ellipse cx="128" cy="128" rx="7" ry="5" fill="{INK}"/>'
    s += "</g>"
    if pose == "mutlu":
        for x, y, r in ((34, 70, 9), (222, 64, 11), (210, 22, 6)):
            s += f'<path d="M{x} {y-r} L{x+r*.3} {y-r*.3} L{x+r} {y} L{x+r*.3} {y+r*.3} L{x} {y+r} L{x-r*.3} {y+r*.3} L{x-r} {y} L{x-r*.3} {y-r*.3}z" fill="#FFC531" stroke="{INK}" stroke-width="3" stroke-linejoin="round"/>'
    if pose == "saskin":
        s += f'<circle cx="214" cy="46" r="24" fill="#FFFFFF" stroke="{INK}" stroke-width="5"/><text x="214" y="60" text-anchor="middle" font-family="Arial Rounded MT Bold, Arial, sans-serif" font-weight="900" font-size="36" fill="{INK}">?</text>'
    if pose == "uykulu":
        s += f'<text x="196" y="52" font-family="Arial, sans-serif" font-weight="900" font-size="34" fill="#8FA0C7" stroke="{INK}" stroke-width="2">z</text>'
        s += f'<text x="222" y="26" font-family="Arial, sans-serif" font-weight="900" font-size="24" fill="#8FA0C7" stroke="{INK}" stroke-width="2">z</text>'
    return s

# ---------------- dekor (192x192, ön 3/4 görünüm, taban merkezi 96,176) ----------------
def shadow(cx=96, cy=178, rx=60):
    return f'<ellipse cx="{cx}" cy="{cy}" rx="{rx}" ry="10" fill="{INK}" opacity=".15"/>'

def d_saksi():
    s = shadow()
    s += f'<path d="M62 120 h68 l-8 56 h-52z" fill="#E8744F" stroke="{INK}" stroke-width="5" stroke-linejoin="round"/>'
    s += f'<rect x="56" y="110" width="80" height="16" rx="6" fill="#FF8A63" stroke="{INK}" stroke-width="5"/>'
    for d in ("M96 112 q-40 -30 -30 -80 q30 20 30 80z", "M96 112 q40 -26 34 -74 q-34 18 -34 74z", "M96 112 q2 -50 -6 -90 q24 30 6 90z"):
        s += f'<path d="{d}" fill="#3DBE6A" stroke="{INK}" stroke-width="5" stroke-linejoin="round"/>'
    return s

def d_bayraklar():
    s = shadow(rx=40)
    s += f'<rect x="90" y="30" width="10" height="148" rx="4" fill="#C5CEDF" stroke="{INK}" stroke-width="5"/>'
    s += f'<rect x="72" y="164" width="46" height="16" rx="6" fill="#8FA0C7" stroke="{INK}" stroke-width="5"/>'
    s += f'<path d="M100 36 h62 l-16 22 l16 22 h-62z" fill="#FF5A4E" stroke="{INK}" stroke-width="5" stroke-linejoin="round"/>'
    s += f'<path d="M100 84 h46 l-12 16 l12 16 h-46z" fill="#FFC531" stroke="{INK}" stroke-width="5" stroke-linejoin="round"/>'
    s += f'<circle cx="95" cy="28" r="9" fill="#FFC531" stroke="{INK}" stroke-width="5"/>'
    return s

def d_ayicik():
    s = shadow(rx=66)
    b = "#C98B4B"; l = "#E9BE86"
    s += f'<circle cx="56" cy="44" r="18" fill="{b}" stroke="{INK}" stroke-width="5"/><circle cx="136" cy="44" r="18" fill="{b}" stroke="{INK}" stroke-width="5"/>'
    s += f'<ellipse cx="96" cy="140" rx="58" ry="42" fill="{b}" stroke="{INK}" stroke-width="5"/>'
    s += f'<ellipse cx="96" cy="146" rx="30" ry="24" fill="{l}" stroke="{INK}" stroke-width="4"/>'
    s += f'<circle cx="96" cy="72" r="46" fill="{b}" stroke="{INK}" stroke-width="5"/>'
    s += f'<ellipse cx="96" cy="88" rx="20" ry="15" fill="{l}" stroke="{INK}" stroke-width="4"/>'
    s += f'<ellipse cx="96" cy="82" rx="7" ry="5" fill="{INK}"/><circle cx="78" cy="64" r="5" fill="{INK}"/><circle cx="114" cy="64" r="5" fill="{INK}"/>'
    s += f'<ellipse cx="50" cy="168" rx="20" ry="13" fill="{b}" stroke="{INK}" stroke-width="5"/><ellipse cx="142" cy="168" rx="20" ry="13" fill="{b}" stroke="{INK}" stroke-width="5"/>'
    s += f'<path d="M80 112 l16 10 l16 -10 l-4 18 h-24z" fill="#FF5A4E" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/>'
    return s

def d_saat():
    s = f'<circle cx="96" cy="96" r="70" fill="#FFFFFF" stroke="{INK}" stroke-width="6"/><circle cx="96" cy="96" r="58" fill="none" stroke="#FFC531" stroke-width="8"/>'
    for k in range(12):
        t = k * math.pi / 6
        s += f'<line x1="{f(96+46*math.cos(t))}" y1="{f(96+46*math.sin(t))}" x2="{f(96+52*math.cos(t))}" y2="{f(96+52*math.sin(t))}" stroke="{INK}" stroke-width="4" stroke-linecap="round"/>'
    s += f'<path d="M96 96 v-34 M96 96 h24" stroke="{INK}" stroke-width="6" stroke-linecap="round"/><circle cx="96" cy="96" r="6" fill="#FF5A4E" stroke="{INK}" stroke-width="3"/>'
    return s

def d_poster():
    s = f'<rect x="30" y="20" width="132" height="156" rx="8" fill="#FFF3CC" stroke="{INK}" stroke-width="6"/>'
    s += f'<g transform="translate(46 40) scale(.4)">{vida("mutlu")}</g>'
    s += f'<rect x="48" y="146" width="96" height="14" rx="7" fill="#FF5A4E" stroke="{INK}" stroke-width="3"/>'
    s += f'<circle cx="40" cy="30" r="5" fill="#8FA0C7" stroke="{INK}" stroke-width="2"/><circle cx="152" cy="30" r="5" fill="#8FA0C7" stroke="{INK}" stroke-width="2"/>'
    return s

def d_alet():
    s = f'<rect x="20" y="30" width="152" height="132" rx="10" fill="#C98B4B" stroke="{INK}" stroke-width="6"/>'
    for x in range(40, 170, 22):
        for y in range(48, 150, 22):
            s += f'<circle cx="{x}" cy="{y}" r="3" fill="#8A5A2B"/>'
    s += f'<path d="M50 60 v70" stroke="#C5CEDF" stroke-width="10" stroke-linecap="round"/><path d="M50 60 v70" stroke="{INK}" stroke-width="2" opacity=".4"/>'
    s += f'<rect x="38" y="52" width="24" height="18" rx="4" fill="#3B4566" stroke="{INK}" stroke-width="3"/>'
    s += f'<path d="M92 60 l0 60" stroke="#FFC531" stroke-width="12" stroke-linecap="round"/><path d="M84 56 h16 v14 h-16z" fill="#C5CEDF" stroke="{INK}" stroke-width="3"/>'
    s += f'<circle cx="136" cy="80" r="18" fill="none" stroke="#C5CEDF" stroke-width="9"/><path d="M136 98 v34" stroke="#FF5A4E" stroke-width="10" stroke-linecap="round"/>'
    return s

def d_balon():
    s = ""
    for cx, cy, col in ((70, 70, "#FF5A4E"), (120, 58, "#2F7BF6"), (98, 100, "#FFC531")):
        s += f'<path d="M{cx} {cy+38} q-8 30 {96-cx} {176-cy-38}" fill="none" stroke="{INK}" stroke-width="3"/>'
    for cx, cy, col in ((70, 70, "#FF5A4E"), (120, 58, "#2F7BF6"), (98, 100, "#FFC531")):
        s += f'<ellipse cx="{cx}" cy="{cy}" rx="30" ry="36" fill="{col}" stroke="{INK}" stroke-width="5"/><ellipse cx="{cx-10}" cy="{cy-14}" rx="6" ry="9" fill="#FFFFFF" opacity=".7"/>'
    return s

def d_avize():
    s = f'<path d="M96 0 v40" stroke="{INK}" stroke-width="5"/>'
    s += f'<path d="M40 110 q56 -90 112 0z" fill="#FFC531" stroke="{INK}" stroke-width="6" stroke-linejoin="round"/>'
    s += f'<ellipse cx="96" cy="112" rx="58" ry="10" fill="#E0A400" stroke="{INK}" stroke-width="5"/>'
    s += f'<circle cx="96" cy="124" r="16" fill="#FFF3CC" stroke="{INK}" stroke-width="5"/>'
    s += f'<path d="M50 150 l-14 22 M96 150 v28 M142 150 l14 22" stroke="#FFC531" stroke-width="6" stroke-linecap="round" opacity=".8"/>'
    return s

def d_flama():
    s = f'<path d="M6 30 q90 50 180 0" fill="none" stroke="{INK}" stroke-width="5"/>'
    cols = ["#FF5A4E", "#FFC531", "#12A594", "#2F7BF6", "#FF5A4E", "#FFC531"]
    for i, col in enumerate(cols):
        t = (i + .5) / len(cols)
        x = 6 + 180 * t
        y = 30 + 50 * 4 * t * (1 - t) * .5 * 2 * .5
        s += f'<path d="M{f(x-13)} {f(y)} h26 l-13 30z" fill="{col}" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/>'
    return s

def d_kule():
    s = shadow(rx=50)
    cols = [("#2F7BF6", 60, 132, 72), ("#FF5A4E", 66, 92, 60), ("#FFC531", 72, 56, 48), ("#3DBE6A", 78, 24, 36)]
    for col, x, y, w in cols:
        s += f'<rect x="{x}" y="{y}" width="{w}" height="{44 if y==132 else 40 if y==92 else 36 if y==56 else 32}" rx="6" fill="{col}" stroke="{INK}" stroke-width="5"/>'
    return s

def d_roket():
    s = shadow(rx=44)
    s += f'<path d="M96 14 q34 30 30 100 h-60 q-4 -70 30 -100z" fill="#F4F6FB" stroke="{INK}" stroke-width="6" stroke-linejoin="round"/>'
    s += f'<circle cx="96" cy="70" r="14" fill="#BFE6FF" stroke="{INK}" stroke-width="5"/>'
    s += f'<path d="M66 100 l-22 36 h24z M126 100 l22 36 h-24z" fill="#FF5A4E" stroke="{INK}" stroke-width="5" stroke-linejoin="round"/>'
    s += f'<path d="M80 114 h32 l-6 22 h-20z" fill="#3B4566" stroke="{INK}" stroke-width="5" stroke-linejoin="round"/>'
    s += f'<path d="M86 140 q10 30 20 0" fill="#FFC531" stroke="{INK}" stroke-width="4"/>'
    return s

def d_radyo():
    s = shadow(rx=62)
    s += f'<path d="M60 60 l70 -40" stroke="{INK}" stroke-width="5" stroke-linecap="round"/><circle cx="132" cy="18" r="7" fill="#FF5A4E" stroke="{INK}" stroke-width="3"/>'
    s += f'<rect x="28" y="60" width="136" height="112" rx="22" fill="#12A594" stroke="{INK}" stroke-width="6"/>'
    s += f'<circle cx="72" cy="116" r="30" fill="#DFF7F3" stroke="{INK}" stroke-width="5"/><circle cx="72" cy="116" r="10" fill="{INK}"/>'
    s += f'<rect x="114" y="86" width="34" height="20" rx="4" fill="#FFF3CC" stroke="{INK}" stroke-width="4"/>'
    s += f'<circle cx="122" cy="138" r="9" fill="#FFC531" stroke="{INK}" stroke-width="4"/><circle cx="144" cy="138" r="9" fill="#FFC531" stroke="{INK}" stroke-width="4"/>'
    return s

def d_perde():
    s = f'<rect x="10" y="14" width="172" height="10" rx="5" fill="#8FA0C7" stroke="{INK}" stroke-width="4"/>'
    s += f'<path d="M16 22 h56 q-10 70 4 150 h-60z" fill="#FF5A4E" stroke="{INK}" stroke-width="5" stroke-linejoin="round"/>'
    s += f'<path d="M176 22 h-56 q10 70 -4 150 h60z" fill="#FF5A4E" stroke="{INK}" stroke-width="5" stroke-linejoin="round"/>'
    for x in (30, 50, 142, 162):
        s += f'<circle cx="{x}" cy="{70 if x<100 else 110}" r="5" fill="#FFFFFF" opacity=".9"/>'
    return s

def d_cicek():
    s = f'<rect x="16" y="124" width="160" height="46" rx="8" fill="#C98B4B" stroke="{INK}" stroke-width="6"/>'
    for i, (x, col) in enumerate(((44, "#FF5A4E"), (78, "#FFC531"), (114, "#2F7BF6"), (148, "#FF5A4E"))):
        s += f'<path d="M{x} 126 v-46" stroke="#3DBE6A" stroke-width="6"/>'
        for k in range(5):
            t = k * 2 * math.pi / 5
            s += f'<circle cx="{f(x+11*math.cos(t))}" cy="{f(72+11*math.sin(t))}" r="9" fill="{col}" stroke="{INK}" stroke-width="3"/>'
        s += f'<circle cx="{x}" cy="72" r="6" fill="#FFF3CC" stroke="{INK}" stroke-width="3"/>'
    return s

def d_yildiz():
    st = []
    for k in range(10):
        r = 76 if k % 2 == 0 else 34
        t = -math.pi / 2 + k * math.pi / 5
        st.append((96 + r * math.cos(t), 100 + r * math.sin(t)))
    return poly(st, "#FFC531", INK, 6) + f'<circle cx="80" cy="96" r="6" fill="{INK}"/><circle cx="112" cy="96" r="6" fill="{INK}"/><path d="M84 114 q12 10 24 0" fill="none" stroke="{INK}" stroke-width="5" stroke-linecap="round"/>'

DECOR = {
    "zemin_saksi": d_saksi, "zemin_bayraklar": d_bayraklar, "zemin_ayicik": d_ayicik,
    "duvar_saat": d_saat, "duvar_poster": d_poster, "duvar_alet": d_alet,
    "tavan_balon": d_balon, "tavan_avize": d_avize, "tavan_flama": d_flama,
    "oyuncak_kule": d_kule, "oyuncak_roket": d_roket, "oyuncak_radyo": d_radyo,
    "pencere_perde": d_perde, "pencere_cicek": d_cicek, "pencere_yildiz": d_yildiz,
}

# ---------------- UI ikonları (96x96) ----------------
def ui(name):
    k = f'stroke="{INK}" stroke-width="6" stroke-linecap="round" stroke-linejoin="round"'
    star = lambda fill, dash="": poly([(48 + (40 if i % 2 == 0 else 17) * math.cos(-math.pi / 2 + i * math.pi / 5), 52 + (40 if i % 2 == 0 else 17) * math.sin(-math.pi / 2 + i * math.pi / 5)) for i in range(10)], fill, INK, 5, dash)
    d = {
        "coin": f'<circle cx="48" cy="48" r="38" fill="#FFC531" stroke="#B98700" stroke-width="7"/><circle cx="48" cy="48" r="24" fill="none" stroke="#E0A400" stroke-width="5"/><path d="M48 34 v28" stroke="#B98700" stroke-width="7" stroke-linecap="round"/>',
        "star": star("#FF5A4E"),
        "star_empty": star("#FFFFFF", 'stroke-dasharray="7 5" fill-opacity=".6"'),
        "lock": f'<rect x="18" y="42" width="60" height="44" rx="10" fill="#FFC531" {k}/><path d="M30 42 v-10 a18 18 0 0 1 36 0 v10" fill="none" {k}/><circle cx="48" cy="62" r="6" fill="{INK}"/>',
        "key": f'<circle cx="30" cy="34" r="18" fill="#FFC531" {k}/><circle cx="30" cy="34" r="6" fill="{INK}"/><path d="M42 46 l38 38 M64 68 l10 -10 M72 76 l8 -8" fill="none" {k}/>',
        "back": f'<path d="M58 18 l-30 30 l30 30" fill="none" stroke="{INK}" stroke-width="10" stroke-linecap="round" stroke-linejoin="round"/>',
        "close": f'<path d="M24 24 l48 48 M72 24 l-48 48" fill="none" stroke="{INK}" stroke-width="10" stroke-linecap="round"/>',
        "play": f'<path d="M28 16 l50 32 l-50 32z" fill="#FF5A4E" {k}/>',
        "pause": f'<rect x="22" y="18" width="18" height="60" rx="5" fill="#FFFFFF" {k}/><rect x="56" y="18" width="18" height="60" rx="5" fill="#FFFFFF" {k}/>',
        "undo": f'<path d="M34 54 l-20 -20 l20 -20" fill="none" {k}/><path d="M16 34 h40 a24 24 0 0 1 0 48 h-14" fill="none" {k}/>',
        "hint": f'<path d="M48 10 a28 28 0 0 1 16 51 v11 h-32 v-11 a28 28 0 0 1 16 -51z" fill="#FFC531" {k}/><path d="M34 84 h28" fill="none" {k}/><path d="M48 50 v12" stroke="{INK}" stroke-width="5" stroke-linecap="round"/>',
        "gear": "".join(f'<rect x="42" y="8" width="12" height="20" rx="3" fill="#8FA0C7" stroke="{INK}" stroke-width="4" transform="rotate({a} 48 48)"/>' for a in range(0, 360, 45)) + f'<circle cx="48" cy="48" r="26" fill="#8FA0C7" {k}/><circle cx="48" cy="48" r="10" fill="#FFFFFF" {k}/>',
        "home": f'<path d="M12 46 l36 -32 l36 32" fill="none" {k}/><path d="M22 40 v42 h52 v-42" fill="#FFC531" {k}/><rect x="40" y="58" width="16" height="24" fill="#FFFFFF" {k}/>',
        "check": f'<circle cx="48" cy="48" r="40" fill="#3DBE6A" {k}/><path d="M28 50 l14 14 l26 -30" fill="none" stroke="#FFFFFF" stroke-width="9" stroke-linecap="round" stroke-linejoin="round"/>',
        "sound_on": f'<path d="M14 36 h16 l22 -18 v60 l-22 -18 h-16z" fill="#FFC531" {k}/><path d="M64 34 q10 14 0 28 M74 24 q18 24 0 48" fill="none" {k}/>',
        "sound_off": f'<path d="M14 36 h16 l22 -18 v60 l-22 -18 h-16z" fill="#C5CEDF" {k}/><path d="M64 36 l20 24 M84 36 l-20 24" fill="none" {k}/>',
        "speed2x": f'<path d="M8 20 l26 24 l-26 24z M38 20 l26 24 l-26 24z" fill="#12A594" {k}/><text x="64" y="88" font-family="Arial, sans-serif" font-weight="900" font-size="22" fill="{INK}">2×</text>',
        "trash": f'<path d="M22 28 h52 l-6 56 h-40z" fill="#E8EDF6" {k}/><path d="M14 28 h68 M38 28 v-10 h20 v10 M40 42 v30 M56 42 v30" fill="none" {k}/>',
        "share": f'<rect x="10" y="26" width="76" height="44" rx="12" fill="#FFF3CC" {k}/><path d="M26 48 h44" stroke="{INK}" stroke-width="5" stroke-dasharray="8 6" stroke-linecap="round"/>',
        "lightbulb_off": f'<path d="M48 10 a28 28 0 0 1 16 51 v11 h-32 v-11 a28 28 0 0 1 16 -51z" fill="#E8EDF6" {k}/><path d="M34 84 h28" fill="none" {k}/>',
    }[name]
    return d

# ---------------- uygulama ikonu (1024) ----------------
def app_icon():
    s = '<rect width="1024" height="1024" fill="#FFC531"/>'
    for a in range(0, 360, 30):
        s += f'<path d="M512 512 L{f(512+900*math.cos(math.radians(a)))} {f(512+900*math.sin(math.radians(a)))} L{f(512+900*math.cos(math.radians(a+15)))} {f(512+900*math.sin(math.radians(a+15)))}z" fill="#FFD35E"/>'
    s += '<rect x="0" y="820" width="1024" height="204" fill="#3B4566"/>'
    for x in range(-40, 1100, 120):
        s += f'<rect x="{x}" y="850" width="70" height="140" rx="14" fill="#4D5880"/>'
    s += f'<g transform="translate(160 150) scale(2.75)">{vida("mutlu")}</g>'
    return s

SLOTS = [  # v0.3: arayüzün (HUD, sipariş panosu, raf, Vida balonu) altında kalmayacak şekilde yerleştirildi
    ("zemin", 1, 70, 540), ("zemin", 2, 345, 540), ("zemin", 3, 175, 560),
    ("duvar", 4, 262, 360), ("duvar", 5, 352, 400), ("duvar", 6, 110, 462),
    ("tavan", 7, 42, 138), ("tavan", 8, 166, 140), ("tavan", 9, 102, 138),
    ("oyuncak", 10, 255, 575), ("oyuncak", 11, 275, 640), ("oyuncak", 12, 350, 640),
    ("pencere", 13, 53, 235), ("pencere", 14, 133, 275), ("pencere", 15, 338, 296),
]
VIDA_SPOT = (70, 745)
DECOR_SCALE = .4
PIVOT_Y = {"zemin": .92, "oyuncak": .92, "duvar": .5, "pencere": .5, "tavan": 0.0}

def place_decor(body, tip, x, y, sc=DECOR_SCALE):
    w = 192 * sc
    return f'<g transform="translate({f(x - w / 2)} {f(y - w * PIVOT_Y[tip])}) scale({sc})">{body}</g>'

# ---------------- kat 1 arka planı (390x844 telefon, 3x export) ----------------
def kat1_bg(preview=False):
    W, H = 390, 844
    s = f'<rect width="{W}" height="{H}" fill="#BFE6FF"/>'
    # izometrik oda: arka iki duvar, tepe noktası (195, 140)
    s += f'<polygon points="195,170 -10,67 -10,470 195,573" fill="#FFE7A8" stroke="{INK}" stroke-width="3"/>'
    s += f'<polygon points="195,170 400,67 400,470 195,573" fill="#FFD77A" stroke="{INK}" stroke-width="3"/>'
    # pervaz şeridi
    s += f'<polygon points="195,500 -10,397 -10,430 195,533" fill="#F0B94A"/><polygon points="195,500 400,397 400,430 195,533" fill="#E0A43A"/>'
    # pencereler (sol duvar)
    for i, x0 in enumerate((22, 102)):
        y0 = 120 + (x0 - 22) * .5
        pts_ = [(x0, y0 + 40), (x0 + 62, y0 + 71), (x0 + 62, y0 + 181), (x0, y0 + 150)]
        s += poly(pts_, "#BFE6FF", INK, 4)
        mid = [(x0 + 31, y0 + 55.5), (x0 + 31, y0 + 165.5)]
        s += pline(mid, INK, 3)
        s += pline([(x0, y0 + 95), (x0 + 62, y0 + 126)], INK, 3)
        s += poly([(x0 + 8, y0 + 52), (x0 + 22, y0 + 59), (x0 + 22, y0 + 80), (x0 + 8, y0 + 73)], "#FFFFFF", "none", 0, 'opacity=".6"')
    # sağ duvar penceresi (3. pencere yuvası)
    x0, y0 = 300, 160
    pts_ = [(x0, y0 + 40), (x0 + 56, y0 + 12), (x0 + 56, y0 + 112), (x0, y0 + 140)]
    s += poly(pts_, "#BFE6FF", INK, 4)
    s += pline([(x0 + 28, y0 + 26), (x0 + 28, y0 + 126)], INK, 3)
    s += pline([(x0, y0 + 90), (x0 + 56, y0 + 62)], INK, 3)
    # sağ duvar: boru
    s += f'<path d="M230 120 v300" stroke="#8FA0C7" stroke-width="16"/><path d="M230 120 v300" stroke="{INK}" stroke-width="3" opacity=".0"/>'
    s += f'<rect x="222" y="118" width="16" height="304" fill="none" stroke="{INK}" stroke-width="3"/>'
    s += f'<path d="M238 200 h50" stroke="#8FA0C7" stroke-width="14"/><rect x="238" y="193" width="52" height="14" fill="none" stroke="{INK}" stroke-width="3"/>'
    s += f'<circle cx="230" cy="200" r="13" fill="#FF5A4E" stroke="{INK}" stroke-width="3"/>'
    # zemin
    s += f'<polygon points="195,573 -10,470 -10,{H} 400,{H} 400,470" fill="#E9C99A" stroke="{INK}" stroke-width="3"/>'
    for k in range(-6, 14):
        x = 195 + k * 40
        s += f'<line x1="{x}" y1="{573 + abs(k)*0}" x2="{x - 400}" y2="{573 + 200}" stroke="#D9B27C" stroke-width="2"/>' if False else ""
    for k in range(1, 12):
        y = 573 + k * 26
        s += f'<path d="M-10 {470 + k*26} L195 {y} L400 {470 + k*26}" fill="none" stroke="#D9B27C" stroke-width="2"/>'
    # yuva işaretleri (dekor alanları) – geliştirici için referans katmanı ayrı dosyada
    if preview:
        def put(svgbody, x, y, sc, w=160):
            return f'<g transform="translate({f(x)} {f(y)}) scale({sc})">{svgbody}</g>'
        # bant hattı (izometrik sıra) ve makineler
        row = [("src", None), ("b", "E"), ("cut", None), ("b", "E"), ("paint", None), ("b", "E"), ("out", None)]
        bx, by, sc = 20, 520, .62
        for i, (kind, d) in enumerate(row):
            x = bx + i * TW / 2 * sc
            y = by + i * TH / 2 * sc
            body = {"src": m_source(), "b": belt_straight("EW") + arrow("E"), "cut": m_cutter(), "paint": m_painter("blue"), "out": m_output()}[kind]
            s += put(body, x, y, sc)
        sl = {n: (t, x, y) for t, n, x, y in SLOTS}
        for n, body in ((1, d_saksi()), (12, d_kule()), (5, d_saat()), (7, d_balon()), (14, d_perde())):
            t, x, y = sl[n]
            s += place_decor(body, t, x, y)
        vx, vy = VIDA_SPOT
        s += put(vida("idle"), vx - 56.3, vy - 105, .44)
    return s

def kat1_slots():
    s = kat1_bg(False)
    for tip, n, x, y in SLOTS:
        s += f'<circle cx="{x}" cy="{y}" r="16" fill="#FF5A4E" fill-opacity=".85" stroke="{INK}" stroke-width="3"/>'
        s += f'<text x="{x}" y="{y+5}" text-anchor="middle" font-family="Arial, sans-serif" font-weight="900" font-size="14" fill="#FFFFFF">{n}</text>'
    return s


# ---------------- v1.1 ekleri: durum katmanları, Atölye/Usta ikonları, kask, tablet sahneleri ----------------
def diamond(z=SLAB + 1, inset=0.04):
    return [P(inset, inset, z), P(1 - inset, inset, z), P(1 - inset, 1 - inset, z), P(inset, 1 - inset, z)]

def ov_select():
    return poly(diamond(), "none", "#FFFFFF", 6) + poly(diamond(), "none", INK, 2)

def ov_hint():
    return poly(diamond(inset=.02), "#FFC531", "#FFC531", 6, 'fill-opacity=".35"') + poly(diamond(inset=.02), "none", INK, 2)

def ov_prefill():
    return poly(diamond(), "#12A594", "#12A594", 4, 'fill-opacity=".18" stroke-dasharray="8 6"')

def ov_error():
    return poly(diamond(inset=.0), "#FF8A63", "#FF5A4E", 6, 'fill-opacity=".35"') + poly(diamond(inset=.0), "none", INK, 2)

def ov_lock():
    cx, cy = P(.82, .82, SLAB + 30)
    return (f'<g transform="translate({f(cx-14)} {f(cy-14)})">'
            f'<rect x="2" y="12" width="24" height="18" rx="5" fill="#FFC531" stroke="{INK}" stroke-width="3"/>'
            f'<path d="M7 12 v-4 a7 7 0 0 1 14 0 v4" fill="none" stroke="{INK}" stroke-width="3"/>'
            f'<circle cx="14" cy="21" r="2.5" fill="{INK}"/></g>')

def ov_ghost():
    return poly(diamond(), "#FFFFFF", "#FFFFFF", 3, 'fill-opacity=".35" stroke-dasharray="6 6"')

def ui_extra(name):
    k = f'stroke="{INK}" stroke-width="6" stroke-linecap="round" stroke-linejoin="round"'
    d = {
        "grid_size": f'<rect x="14" y="14" width="68" height="68" rx="10" fill="#E8F6FF" {k}/><path d="M37 14 v68 M59 14 v68 M14 37 h68 M14 59 h68" stroke="{INK}" stroke-width="4"/>',
        "order": f'<rect x="18" y="14" width="60" height="72" rx="10" fill="#FFF3CC" {k}/><rect x="34" y="8" width="28" height="14" rx="5" fill="#8FA0C7" {k}/><path d="M30 44 h36 M30 60 h24" stroke="{INK}" stroke-width="5" stroke-linecap="round"/>',
        "tool_source": f'<rect x="16" y="30" width="64" height="50" rx="8" fill="#C98B4B" {k}/><rect x="34" y="16" width="28" height="24" rx="5" fill="#E8EDF6" {k}/>',
        "tool_output": f'<path d="M16 38 h64 v40 h-64z" fill="#D9A86C" {k}/><path d="M16 38 l-8 -16 h30 l10 16 M80 38 l8 -16 h-30 l-10 16" fill="#F0CD9C" {k}/><path d="M44 50 h8 v28 h-8z" fill="#FFFFFF" stroke="{INK}" stroke-width="3"/>',
        "tool_wall": f'<rect x="12" y="20" width="72" height="60" rx="6" fill="#9AA6C3" {k}/><path d="M12 40 h72 M12 60 h72 M40 20 v20 M60 40 v20 M32 60 v20 M64 60 v20" stroke="{INK}" stroke-width="4"/>',
        "tool_machine": "".join(f'<rect x="42" y="10" width="12" height="18" rx="3" fill="#FFC531" stroke="{INK}" stroke-width="4" transform="rotate({a} 48 48)"/>' for a in range(0, 360, 45)) + f'<circle cx="48" cy="48" r="24" fill="#FFC531" {k}/><circle cx="48" cy="48" r="9" fill="#FFFFFF" {k}/>',
        "report": f'<path d="M24 86 V12" {k} fill="none"/><path d="M24 14 h50 l-10 16 l10 16 h-50z" fill="#FF5A4E" {k}/>',
        "trophy": f'<path d="M28 14 h40 v22 a20 20 0 0 1 -40 0z" fill="#FFC531" {k}/><path d="M28 22 h-12 a12 12 0 0 0 14 16 M68 22 h12 a12 12 0 0 1 -14 16" fill="none" {k}/><path d="M48 56 v14 M32 84 h32 v-14 h-32z" fill="#E0A400" {k}/>',
        "badge_usta": "".join(f'<rect x="41" y="2" width="14" height="20" rx="4" fill="#8FA0C7" stroke="{INK}" stroke-width="4" transform="rotate({a} 48 48)"/>' for a in range(0, 360, 30)) + f'<circle cx="48" cy="48" r="34" fill="#1E2A4A" stroke="{INK}" stroke-width="5"/><circle cx="48" cy="48" r="27" fill="#FFC531"/>' + poly([(48 + (20 if i % 2 == 0 else 9) * math.cos(-math.pi / 2 + i * math.pi / 5), 50 + (20 if i % 2 == 0 else 9) * math.sin(-math.pi / 2 + i * math.pi / 5)) for i in range(10)], "#FF5A4E", INK, 3),
        "badge_workshop": f'<circle cx="48" cy="48" r="38" fill="#12A594" {k}/><path d="M30 64 l22 -22 M46 30 a12 12 0 1 0 16 16 l-6 -6 l6 -6 z" fill="#FFFFFF" {k}/>',
        "ad_reward": f'<rect x="8" y="20" width="80" height="56" rx="12" fill="#2F7BF6" {k}/><path d="M40 34 l20 14 l-20 14z" fill="#FFFFFF" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/>',
        "speed1x": f'<path d="M24 20 l34 28 l-34 28z" fill="#12A594" {k}/><text x="64" y="88" font-family="Arial, sans-serif" font-weight="900" font-size="22" fill="{INK}">1×</text>',
        "book": f'<path d="M48 22 q-18 -10 -36 -4 v60 q18 -6 36 4 q18 -10 36 -4 v-60 q-18 -6 -36 4z" fill="#FFF3CC" {k}/><path d="M48 22 v60" {k}/>',
        "voice": f'<path d="M14 36 h16 l22 -18 v60 l-22 -18 h-16z" fill="#12A594" {k}/><path d="M62 30 q12 18 0 36 M72 22 q20 26 0 52" fill="none" {k}/>',
        "palette": f'<path d="M48 10 a38 38 0 1 0 0 76 a8 8 0 0 0 4 -14 a8 8 0 0 1 6 -14 h12 a16 16 0 0 0 16 -16 a38 38 0 0 0 -38 -32z" fill="#FFF3CC" {k}/><circle cx="30" cy="40" r="7" fill="#FF5A4E" stroke="{INK}" stroke-width="3"/><circle cx="46" cy="26" r="7" fill="#FFC531" stroke="{INK}" stroke-width="3"/><circle cx="66" cy="32" r="7" fill="#2F7BF6" stroke="{INK}" stroke-width="3"/><circle cx="30" cy="62" r="7" fill="#3DBE6A" stroke="{INK}" stroke-width="3"/>',
        "music": f'<path d="M36 70 V22 l40 -8 v48" fill="none" {k}/><ellipse cx="28" cy="72" rx="12" ry="9" fill="#FFC531" {k}/><ellipse cx="68" cy="64" rx="12" ry="9" fill="#FFC531" {k}/>',
    }[name]
    return d

def vida_kask():
    s = vida("mutlu")
    s += f'<path d="M58 72 q70 -70 140 0 z" fill="#FFC531" stroke="{INK}" stroke-width="6" stroke-linejoin="round"/>'
    s += f'<rect x="50" y="66" width="156" height="14" rx="7" fill="#E0A400" stroke="{INK}" stroke-width="5"/>'
    s += f'<path d="M128 26 v40" stroke="#E0A400" stroke-width="10"/><path d="M118 30 h20" stroke="{INK}" stroke-width="0"/>'
    s += f'<circle cx="128" cy="42" r="9" fill="#FFFFFF" stroke="{INK}" stroke-width="4"/>'
    return s

ROOM_WINDOWS = []

def room(W, H, apex_frac=.2, windows_left=2, windows_right=1):
    """Telefon sahnesinin oranlı genellemesi: duvarlar, pencereler, boru, ahşap zemin."""
    ax, ay = W / 2, H * apex_frac
    wall_h = H * .48
    k = .5
    ROOM_WINDOWS.clear()
    s = f'<rect width="{W}" height="{H}" fill="#BFE6FF"/>'
    ly0, ry0 = ay - ax * k, ay - (W - ax) * k
    s += poly([(ax, ay), (-10, ly0 - 5), (-10, ly0 + wall_h), (ax, ay + wall_h)], "#FFE7A8", INK, 3)
    s += poly([(ax, ay), (W + 10, ry0 - 5), (W + 10, ry0 + wall_h), (ax, ay + wall_h)], "#FFD77A", INK, 3)
    band = wall_h * .82
    s += poly([(ax, ay + band), (-10, ly0 + band), (-10, ly0 + band + 33), (ax, ay + band + 33)], "#F0B94A", "none", 0)
    s += poly([(ax, ay + band), (W + 10, ry0 + band), (W + 10, ry0 + band + 33), (ax, ay + band + 33)], "#E0A43A", "none", 0)
    def win(x0, side):
        ww, wh = 62, 110
        slope = -k if side == "L" else k
        base_y = (ay - (ax - x0) * k) if side == "L" else (ay - (x0 - ax) * k)
        y0 = max(base_y + wall_h * .18, 40 + (k * ww if side == 'R' else 0))
        ps = [(x0, y0), (x0 + ww, y0 + (k * ww if side == "L" else -k * ww)), (x0 + ww, y0 + (k * ww if side == "L" else -k * ww) + wh), (x0, y0 + wh)]
        out = poly(ps, "#BFE6FF", INK, 4)
        ROOM_WINDOWS.append((side, x0 + ww / 2, y0 + wh / 2 + (k * ww / 2 if side == "L" else -k * ww / 2)))
        mx = x0 + ww / 2; my = y0 + (k * ww / 2 if side == "L" else -k * ww / 2)
        out += pline([(mx, my), (mx, my + wh)], INK, 3)
        out += pline([(x0, y0 + wh * .5), (x0 + ww, y0 + wh * .5 + (k * ww if side == "L" else -k * ww))], INK, 3)
        return out
    gapL = (ax - 40) / (windows_left + 1)
    for i in range(windows_left):
        s += win(20 + i * gapL + gapL * .2, "L")
    gapR = (W - ax - 40) / (windows_right + 1)
    for i in range(windows_right):
        s += win(ax + 50 + i * gapR + gapR * .3, "R")
    px = ax + 36
    s += f'<rect x="{f(px-8)}" y="{f(ay-30)}" width="16" height="{f(wall_h*.85)}" fill="#8FA0C7" stroke="{INK}" stroke-width="3"/>'
    s += f'<circle cx="{f(px)}" cy="{f(ay+50)}" r="13" fill="#FF5A4E" stroke="{INK}" stroke-width="3"/>'
    fy = ay + wall_h
    s += poly([(ax, fy), (-10, ly0 + wall_h), (-10, H + 10), (W + 10, H + 10), (W + 10, ry0 + wall_h)], "#E9C99A", INK, 3)
    for kk in range(1, 40):
        y = fy + kk * 26
        if y > H + 400: break
        s += f'<path d="M-10 {f(ly0 + wall_h + kk*26)} L{f(ax)} {f(y)} L{W+10} {f(ry0 + wall_h + kk*26)}" fill="none" stroke="#D9B27C" stroke-width="2"/>'
    return s

# ---------------- yazdır ----------------
def write(rel, w, h, body, title=""):
    p = os.path.join(OUT, rel)
    os.makedirs(os.path.dirname(p), exist_ok=True)
    with open(p, "w", encoding="utf-8") as fh:
        fh.write(svg(w, h, body, title))
    return rel

def main():
    files = []
    T = (160, 200)
    files.append(write("tiles/floor.svg", *T, floor_tile(), "Zemin karosu"))
    files.append(write("tiles/cell_empty.svg", *T, grid_cell(), "Boş ızgara hücresi"))
    files.append(write("tiles/wall.svg", *T, wall_tile(), "Duvar"))
    files.append(write("tiles/belt_EW.svg", *T, belt_straight("EW"), "Bant D-B"))
    files.append(write("tiles/belt_NS.svg", *T, belt_straight("NS"), "Bant K-G"))
    for k in CORNER_CENTER:
        files.append(write(f"tiles/corner_{k}.svg", *T, belt_corner(k), f"Köşe {k}"))
    files.append(write("tiles/bridge.svg", *T, bridge(), "Köprü"))
    for d in "NESW":
        files.append(write(f"decals/arrow_{d}.svg", *T, arrow(d), f"Ok {d}"))
        files.append(write(f"decals/port_{d}.svg", *T, port(d), f"Çıkış portu {d}"))
    for i in "NESW":
        for o in "NESW":
            if i != o and frozenset(i + o) in (frozenset("NE"), frozenset("ES"), frozenset("SW"), frozenset("WN")):
                files.append(write(f"decals/corner_arrow_{i}_{o}.svg", *T, corner_arrow(i, o), f"Köşe oku {i}->{o}"))
    files.append(write("machines/cutter.svg", *T, m_cutter(), "Kesici"))
    files.append(write("machines/joiner.svg", *T, m_joiner(), "Birleştirici"))
    files.append(write("machines/timer.svg", *T, m_timer(), "Zamanlayıcı"))
    files.append(write("machines/source.svg", *T, m_source(), "Kaynak (ham kutusu)"))
    files.append(write("machines/output.svg", *T, m_output(), "Paket"))
    for col in ("red", "blue", "yellow", "green"):
        files.append(write(f"machines/painter_{col}.svg", *T, m_painter(col), f"Boyacı {col}"))
        files.append(write(f"machines/splitter_{col}.svg", *T, m_splitter(col), f"Ayırıcı {col}"))
    P64 = (64, 64)
    files.append(write("parts/ham.svg", *P64, part_ham(), "Ham"))
    files.append(write("parts/teker.svg", *P64, part_teker(), "Teker"))
    for col in ("red", "blue", "yellow", "green"):
        files.append(write(f"parts/blok_{col}.svg", *P64, part_blok(col), f"Blok {col}"))
        files.append(write(f"parts/top_{col}.svg", *P64, part_top(col), f"Top {col}"))
        files.append(write(f"parts/govde_{col}.svg", *P64, part_govde(col), f"Gövde {col}"))
        files.append(write(f"parts/araba_{col}.svg", *P64, part_govde(col, True), f"Araba {col}"))
    for pose in ("idle", "mutlu", "saskin", "uykulu"):
        files.append(write(f"vida/vida_{pose}.svg", 256, 256, vida(pose), f"Vida {pose}"))
    files.append(write("vida/vida_tulum.svg", 256, 256, vida("idle", True), "Vida iş tulumu"))
    for name, fn in DECOR.items():
        files.append(write(f"decor/{name}.svg", 192, 192, fn(), name))
    for name in ("coin", "star", "star_empty", "lock", "key", "back", "close", "play", "pause", "undo", "hint", "gear", "home", "check", "sound_on", "sound_off", "speed2x", "trash", "share", "lightbulb_off"):
        files.append(write(f"ui/{name}.svg", 96, 96, ui(name), name))
    files.append(write("app/app_icon.svg", 1024, 1024, app_icon(), "Uygulama ikonu"))
    files.append(write("scenes/kat1_bg.svg", 390, 844, kat1_bg(False), "Kat 1 arka plan"))
    files.append(write("scenes/kat1_preview.svg", 390, 844, kat1_bg(True), "Kat 1 kompozisyon önizleme"))
    files.append(write("scenes/kat1_slots.svg", 390, 844, kat1_slots(), "Kat 1 dekor yuvaları (referans)"))
    with open(os.path.join(OUT, "..", "kat1_slots.json"), "w", encoding="utf-8") as fh:
        json.dump([{"slot": n, "type": t, "x": x, "y": y} for t, n, x, y in SLOTS], fh, ensure_ascii=False, indent=1)
    for name, fn in (("select", ov_select), ("hint", ov_hint), ("prefill", ov_prefill), ("error", ov_error), ("lock", ov_lock), ("ghost", ov_ghost)):
        files.append(write(f"overlays/{name}.svg", 160, 200, fn(), f"Durum katmanı {name}"))
    for name in ("grid_size", "order", "tool_source", "tool_output", "tool_wall", "tool_machine", "report", "trophy", "badge_usta", "badge_workshop", "ad_reward", "speed1x", "book", "voice", "palette", "music"):
        files.append(write(f"ui/{name}.svg", 96, 96, ui_extra(name), name))
    files.append(write("vida/vida_kask.svg", 256, 256, vida_kask(), "Vida kask"))
    for nm, (TWd, THd, af, wl, wr) in {"tablet_land": (1180, 820, .16, 3, 3), "tablet_port": (820, 1180, .18, 2, 2)}.items():
        body = room(TWd, THd, af, wl, wr)
        files.append(write(f"scenes/kat1_bg_{nm}.svg", TWd, THd, body, f"Kat 1 {nm}"))
        L_ = [w for w in ROOM_WINDOWS if w[0] == "L"]; R_ = [w for w in ROOM_WINDOWS if w[0] == "R"]
        ax, ay, wall_h = TWd / 2, THd * af, THd * .48
        fy = ay + wall_h
        pts = {13: L_[0][1:], 14: L_[1][1:], 15: R_[0][1:]}
        # duvar: pencerelerin altında, pervaz şeridinin üstünde
        lw = lambda x: ay - (ax - x) * .5 + wall_h * .62
        rw = lambda x: ay - (x - ax) * .5 + wall_h * .62
        pts[6] = (ax * .45, lw(ax * .45)); pts[4] = (ax + (TWd - ax) * .28, rw(ax + (TWd - ax) * .28)); pts[5] = (ax + (TWd - ax) * .52, rw(ax + (TWd - ax) * .52) + 20)
        for i, xf in zip((7, 8, 9), (.22, .5, .78)):
            pts[i] = (TWd * xf, THd * .05)
        fl = lambda xf, yf: (TWd * xf, fy + (THd - fy) * yf)
        pts[1] = fl(.3, .12); pts[2] = fl(.72, .12); pts[3] = fl(.88, .35)
        pts[10] = fl(.58, .28); pts[11] = fl(.7, .55); pts[12] = fl(.86, .7)
        tip = {1: "zemin", 2: "zemin", 3: "zemin", 4: "duvar", 5: "duvar", 6: "duvar", 7: "tavan", 8: "tavan", 9: "tavan", 10: "oyuncak", 11: "oyuncak", 12: "oyuncak", 13: "pencere", 14: "pencere", 15: "pencere"}
        sl = [dict(slot=n, type=tip[n], x=round(pts[n][0]), y=round(pts[n][1])) for n in range(1, 16)]
        meta = dict(scene=nm, w=TWd, h=THd, decor_scale=round(.4 * THd * .48 / 403, 3), vida=dict(x=round(TWd * .1), y=round(THd * .9)),
                    line_zone=dict(note="Üretim hattı dekoru sol-alt çeyrekte, (x 0–45%, y zemin+%30 – %95)"), slots=sl)
        with open(os.path.join(OUT, "..", f"kat1_slots_{nm}.json"), "w", encoding="utf-8") as fh:
            json.dump(meta, fh, ensure_ascii=False, indent=1)
        ref = body + "".join(f'<circle cx="{e["x"]}" cy="{e["y"]}" r="18" fill="#FF5A4E" fill-opacity=".85" stroke="{INK}" stroke-width="3"/><text x="{e["x"]}" y="{e["y"]+6}" text-anchor="middle" font-family="Arial, sans-serif" font-weight="900" font-size="16" fill="#FFFFFF">{e["slot"]}</text>' for e in sl)
        files.append(write(f"scenes/kat1_slots_{nm}.svg", TWd, THd, ref, f"Kat 1 {nm} yuvaları"))
    with open(os.path.join(OUT, "..", "manifest.json"), "w", encoding="utf-8") as fh:
        json.dump(files, fh, ensure_ascii=False, indent=1)
    print(len(files), "dosya")

if __name__ == "__main__":
    main()
