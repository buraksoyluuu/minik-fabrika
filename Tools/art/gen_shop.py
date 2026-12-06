#!/usr/bin/env python3
"""Oyuncak Dükkânı görselleri: müşteriler (6 hayvan × 3 ifade), karışım renkli parçalar (turuncu, mor),
boya kovaları, dükkân arka planı ve simgeler. Stil gen.py ile aynı (mürekkep çizgi, düz renk, yumuşak gölge)."""
import os, subprocess, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import gen as G
INK = G.INK
RES = os.path.join(HERE, "..", "..", "Unity", "MinikFabrika", "Assets", "MinikFabrika", "Resources", "art")

def write(sub, name, w, h, body, zoom):
    os.makedirs(os.path.join(RES, sub), exist_ok=True)
    p = f"/tmp/{name}.svg"
    open(p, "w").write(G.svg(w, h, body))
    subprocess.run(["rsvg-convert", "-z", str(zoom), p, "-o", os.path.join(RES, sub, name + ".png")], check=True)

# ---- karışım renkleri ----
G.C["orange"] = ("#FF9838", "#E07A1C", "#B85F10")
G.C["purple"] = ("#9B5DE5", "#7B41C4", "#5E2FA0")
G.PATTERN["orange"] = ""; G.PATTERN["purple"] = ""
for col in ("orange", "purple"):
    write("parts", f"blok_{col}", 64, 64, G.part_blok(col), 2)
    write("parts", f"top_{col}", 64, 64, G.part_top(col), 2)
    write("parts", f"govde_{col}", 64, 64, G.part_govde(col), 2)
    write("parts", f"araba_{col}", 64, 64, G.part_govde(col, True), 2)

# ---- müşteriler ----
def eyes(mood, y=70, dx=17, r=5):
    if mood == "mutlu":
        return "".join(f'<path d="M{80+s*dx-7},{y+2} q7,-10 14,0" fill="none" stroke="{INK}" stroke-width="4" stroke-linecap="round"/>' for s in (-1, 1))
    if mood == "saskin":
        return "".join(f'<circle cx="{80+s*dx}" cy="{y}" r="{r+4}" fill="#fff" stroke="{INK}" stroke-width="3"/><circle cx="{80+s*dx}" cy="{y+1}" r="3" fill="{INK}"/>' for s in (-1, 1))
    return "".join(f'<circle cx="{80+s*dx}" cy="{y}" r="{r}" fill="{INK}"/><circle cx="{80+s*dx+2}" cy="{y-2}" r="1.6" fill="#fff"/>' for s in (-1, 1))

def mouth(mood, y=88):
    if mood == "mutlu": return f'<path d="M68,{y-2} q12,16 24,0z" fill="#E8485A" stroke="{INK}" stroke-width="3" stroke-linejoin="round"/>'
    if mood == "saskin": return f'<ellipse cx="80" cy="{y+3}" rx="5" ry="7" fill="#7A2E3A" stroke="{INK}" stroke-width="3"/>'
    return f'<path d="M72,{y} q8,7 16,0" fill="none" stroke="{INK}" stroke-width="3.5" stroke-linecap="round"/>'

def cheeks(y=84): return "".join(f'<ellipse cx="{80+s*28}" cy="{y}" rx="7" ry="5" fill="#FF8FA3" opacity=".7"/>' for s in (-1, 1))
def shadow(): return f'<ellipse cx="80" cy="150" rx="40" ry="7" fill="{INK}" opacity=".16"/>'
def body(col, belly=None, lift=0):
    s = f'<path d="M48,{150-lift} q-4,-44 32,-44 q36,0 32,44z" fill="{col}" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/>'
    if belly: s += f'<ellipse cx="80" cy="{134-lift}" rx="17" ry="15" fill="{belly}"/>'
    return s
def arms(col, mood, lift=0):
    if mood == "mutlu":   # kollar havada
        return "".join(f'<path d="M{80+s*30},{118-lift} q{s*18},-14 {s*20},-30" fill="none" stroke="{INK}" stroke-width="13" stroke-linecap="round"/><path d="M{80+s*30},{118-lift} q{s*18},-14 {s*20},-30" fill="none" stroke="{col}" stroke-width="7" stroke-linecap="round"/>' for s in (-1, 1))
    return "".join(f'<path d="M{80+s*31},{120-lift} q{s*10},10 {s*6},22" fill="none" stroke="{INK}" stroke-width="13" stroke-linecap="round"/><path d="M{80+s*31},{120-lift} q{s*10},10 {s*6},22" fill="none" stroke="{col}" stroke-width="7" stroke-linecap="round"/>' for s in (-1, 1))
def head(col, r=40, cy=72): return f'<circle cx="80" cy="{cy}" r="{r}" fill="{col}" stroke="{INK}" stroke-width="4"/>'

def animal(kind, mood):
    lift = 6 if mood == "mutlu" else 0
    g = lambda s: f'<g transform="translate(0,{-lift})">{s}</g>'
    if kind == "kedi":
        c = "#FFB05C"; ears = "".join(f'<path d="M{80+s*36},56 l{s*4},-34 l{-s*26},16z" fill="{c}" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/><path d="M{80+s*33},50 l{s*2},-18 l{-s*14},9z" fill="#FF8FA3"/>' for s in (-1, 1))
        extra = f'<path d="M77,80 l3,3 l3,-3z" fill="#E8485A" stroke="{INK}" stroke-width="2"/>' + "".join(f'<path d="M{80+s*30},82 l{s*16},-3 M{80+s*30},87 l{s*16},3" stroke="{INK}" stroke-width="2" stroke-linecap="round"/>' for s in (-1, 1))
        return shadow() + g(body(c, "#FFE2BF") + arms(c, mood) + ears + head(c) + cheeks() + eyes(mood) + mouth(mood) + extra)
    if kind == "ayi":
        c = "#B9814F"; ears = "".join(f'<circle cx="{80+s*31}" cy="40" r="13" fill="{c}" stroke="{INK}" stroke-width="4"/><circle cx="{80+s*31}" cy="40" r="6" fill="#8C5A32"/>' for s in (-1, 1))
        muzzle = f'<ellipse cx="80" cy="88" rx="17" ry="13" fill="#E9C9A0"/><ellipse cx="80" cy="81" rx="6" ry="4.5" fill="{INK}"/>'
        return shadow() + g(body(c, "#E9C9A0") + arms(c, mood) + ears + head(c) + cheeks() + muzzle + eyes(mood, 68) + mouth(mood, 91))
    if kind == "tavsan":
        c = "#F4F6FB"; ears = "".join(f'<ellipse cx="{80+s*17}" cy="24" rx="11" ry="27" fill="{c}" stroke="{INK}" stroke-width="4" transform="rotate({s*10} {80+s*17} 40)"/><ellipse cx="{80+s*17}" cy="24" rx="5" ry="18" fill="#FF8FA3" transform="rotate({s*10} {80+s*17} 40)"/>' for s in (-1, 1))
        extra = f'<path d="M77,80 l3,3 l3,-3z" fill="#FF8FA3" stroke="{INK}" stroke-width="2"/>'
        return shadow() + g(body(c, "#FFFFFF") + arms(c, mood) + ears + head(c, 37, 76) + cheeks(88) + eyes(mood, 74) + mouth(mood, 91) + extra)
    if kind == "kurbaga":
        c = "#6CCB6E"; ey = "".join(f'<circle cx="{80+s*22}" cy="42" r="16" fill="{c}" stroke="{INK}" stroke-width="4"/>' for s in (-1, 1))
        return shadow() + g(body(c, "#D8F5C8") + arms(c, mood) + head(c, 40, 76) + ey + eyes(mood, 43, 22, 6) + cheeks(88) + (mouth(mood, 90) if mood != "idle" else f'<path d="M58,86 q22,14 44,0" fill="none" stroke="{INK}" stroke-width="3.5" stroke-linecap="round"/>'))
    if kind == "penguen":
        c = "#3B4566"; face = f'<path d="M80,46 c-26,-12 -40,22 -22,44 q22,14 44,0 c18,-22 4,-56 -22,-44z" fill="#FFFFFF"/>'
        beak = f'<path d="M72,82 l8,9 l8,-9z" fill="#FFB02E" stroke="{INK}" stroke-width="3" stroke-linejoin="round"/>'
        m = "" if mood == "idle" else mouth(mood, 98)
        return shadow() + g(body(c, "#FFFFFF") + arms(c, mood) + head(c) + face + cheeks(86) + eyes(mood, 70, 15) + beak + m)
    if kind == "tilki":
        c = "#FF8A3D"; ears = "".join(f'<path d="M{80+s*38},58 l{s*2},-40 l{-s*28},20z" fill="{c}" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/><path d="M{80+s*35},50 l{s*1},-22 l{-s*15},11z" fill="{INK}"/>' for s in (-1, 1))
        face = f'<path d="M42,80 q14,34 38,34 q24,0 38,-34 q-18,6 -38,-10 q-20,16 -38,10z" fill="#FFFFFF"/>'
        nose = f'<ellipse cx="80" cy="84" rx="5" ry="4" fill="{INK}"/>'
        return shadow() + g(body(c, "#FFFFFF") + arms(c, mood) + ears + head(c) + face + cheeks(90) + eyes(mood, 68) + nose + mouth(mood, 94))
    raise ValueError(kind)

ANIMALS = ("kedi", "ayi", "tavsan", "kurbaga", "penguen", "tilki")
for a in ANIMALS:
    for m in ("idle", "mutlu", "saskin"):
        write("musteri", f"{a}_{m}", 160, 160, animal(a, m), 2.5)

# ---- boya kovaları ----
def bucket(col):
    top, mid, dark = G.C[col] if col != "su" else ("#BFE6FF", "#8CCBF2", "#5FA9DA")
    s = f'<ellipse cx="48" cy="86" rx="30" ry="6" fill="{INK}" opacity=".16"/>'
    s += f'<path d="M18,34 l6,48 q24,10 48,0 l6,-48z" fill="#E8EDF6" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/>'
    s += f'<path d="M22,60 l2,22 q24,10 48,0 l2,-22 q-27,9 -54,0z" fill="#C5CEDF"/>'
    s += f'<ellipse cx="48" cy="34" rx="30" ry="11" fill="{top}" stroke="{INK}" stroke-width="4"/>'
    s += f'<path d="M30,33 q8,-6 18,-2 q10,4 18,-1" fill="none" stroke="#FFFFFF" stroke-width="3" stroke-linecap="round" opacity=".7"/>'
    s += f'<path d="M62,42 q2,14 -3,22 q-7,2 -8,-6 q0,-9 3,-16z" fill="{top}" stroke="{INK}" stroke-width="3" stroke-linejoin="round"/>'
    s += f'<path d="M16,36 q32,-40 64,0" fill="none" stroke="{INK}" stroke-width="4" stroke-linecap="round"/>'
    return s
for col in ("red", "blue", "yellow", "su"):
    write("dukkan", f"kova_{col}", 96, 96, bucket(col), 2.5)

# ---- simgeler ----
bell = (f'<ellipse cx="48" cy="84" rx="30" ry="6" fill="{INK}" opacity=".16"/><rect x="14" y="70" width="68" height="12" rx="6" fill="{G.C["wood"][1]}" stroke="{INK}" stroke-width="4"/>'
        f'<path d="M22,70 q0,-40 26,-40 q26,0 26,40z" fill="{G.C["yellow"][0]}" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/><path d="M30,64 q0,-24 14,-28" fill="none" stroke="#fff" stroke-width="4" stroke-linecap="round" opacity=".8"/>'
        f'<circle cx="48" cy="24" r="7" fill="{G.C["red"][0]}" stroke="{INK}" stroke-width="4"/>')
write("dukkan", "zil", 96, 96, bell, 2.5)
saw = (f'<ellipse cx="48" cy="84" rx="30" ry="6" fill="{INK}" opacity=".16"/><rect x="12" y="50" width="72" height="30" rx="8" fill="{G.C["teal"][0]}" stroke="{INK}" stroke-width="4"/>'
       f'<path d="M48,50 m-26,0 a26,26 0 0 1 52,0z" fill="#E8EDF6" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/>'
       + "".join(f'<path d="M{24+i*8},50 l4,-{8 if i%2 else 12} l4,{8 if i%2 else 12}" fill="none" stroke="{INK}" stroke-width="3" stroke-linejoin="round"/>' for i in range(6))
       + f'<circle cx="48" cy="46" r="5" fill="{INK}"/><rect x="22" y="60" width="52" height="8" rx="4" fill="{G.C["teal"][2]}"/>')
write("dukkan", "kesici", 96, 96, saw, 2.5)
chest = (f'<ellipse cx="48" cy="86" rx="32" ry="6" fill="{INK}" opacity=".16"/><rect x="14" y="44" width="68" height="38" rx="6" fill="{G.C["wood"][1]}" stroke="{INK}" stroke-width="4"/>'
         f'<path d="M14,46 q0,-24 34,-24 q34,0 34,24z" fill="{G.C["wood"][0]}" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/>'
         f'<rect x="42" y="38" width="12" height="16" rx="3" fill="{G.C["yellow"][0]}" stroke="{INK}" stroke-width="3"/><path d="M14,58 h68" stroke="{INK}" stroke-width="3"/>')
write("dukkan", "sandik", 96, 96, chest, 2.5)
room = (f'<rect x="14" y="30" width="68" height="52" rx="8" fill="{G.C["blue"][0]}" stroke="{INK}" stroke-width="4"/><circle cx="36" cy="26" r="13" fill="{G.C["red"][0]}" stroke="{INK}" stroke-width="4"/>'
        f'<rect x="50" y="12" width="24" height="24" rx="4" fill="{G.C["yellow"][0]}" stroke="{INK}" stroke-width="4" transform="rotate(12 62 24)"/><path d="M14,48 h68" stroke="{INK}" stroke-width="3"/>'
        f'<path d="M40,62 l8,-8 l8,8 l-8,8z" fill="#fff" stroke="{INK}" stroke-width="3" stroke-linejoin="round"/>')
write("dukkan", "oyun_odasi", 96, 96, room, 2.5)
heart = f'<path d="M48,80 C10,52 18,20 48,36 C78,20 86,52 48,80z" fill="#FF5A7A" stroke="{INK}" stroke-width="5" stroke-linejoin="round"/><path d="M30,38 q6,-8 14,-2" fill="none" stroke="#fff" stroke-width="5" stroke-linecap="round" opacity=".8"/>'
write("dukkan", "kalp", 96, 96, heart, 2)
factory = (f'<path d="M12,82 v-34 l20,12 v-12 l20,12 v-12 l20,12 v22z" fill="{G.C["slate"][0]}" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/><rect x="66" y="16" width="14" height="40" fill="{G.C["red"][0]}" stroke="{INK}" stroke-width="4"/>'
           f'<rect x="22" y="66" width="12" height="10" fill="{G.C["yellow"][0]}"/><rect x="42" y="66" width="12" height="10" fill="{G.C["yellow"][0]}"/><circle cx="74" cy="10" r="6" fill="#fff" opacity=".8"/>')
write("dukkan", "fabrika", 96, 96, factory, 2)

# ---- dükkân arka planı (390×844) ----
def shop_bg():
    W, H = 390, 844
    s = f'<rect width="{W}" height="{H}" fill="#FFF1D6"/>'
    for i in range(0, 14):   # duvar kâğıdı şeritleri
        if i % 2 == 0: s += f'<rect x="{i*30}" y="0" width="30" height="470" fill="#FFE7BD"/>'
    # raf + oyuncak gölgeleri
    for y in (150, 250):
        s += f'<rect x="-10" y="{y}" width="410" height="12" fill="{G.C["wood"][1]}" stroke="{INK}" stroke-width="3"/><rect x="-10" y="{y+12}" width="410" height="6" fill="{INK}" opacity=".12"/>'
    # tente
    s += f'<rect width="{W}" height="64" fill="{G.C["red"][0]}"/>'
    for i in range(0, 13):
        col = "#FFFFFF" if i % 2 else G.C["red"][0]
        s += f'<path d="M{i*30},0 h30 v64 q-15,22 -30,0z" fill="{col}" stroke="{INK}" stroke-width="3" stroke-linejoin="round"/>'
    # zemin
    s += f'<rect y="470" width="{W}" height="374" fill="#E9C99A"/>'
    for i in range(0, 8): s += f'<path d="M0,{470+i*48} h{W}" stroke="#D9B27C" stroke-width="2"/>'
    s += f'<rect y="462" width="{W}" height="12" fill="{G.C["wood"][2]}" stroke="{INK}" stroke-width="3"/>'
    return s
write("dukkan", "bg", 390, 844, shop_bg(), 3)
# tezgâh (çalışma masası) – 9-dilim değil, sabit oranlı şerit
bench = (f'<rect x="4" y="18" width="382" height="150" rx="18" fill="{G.C["wood"][0]}" stroke="{INK}" stroke-width="4"/><rect x="4" y="18" width="382" height="26" rx="12" fill="#EBC08A" stroke="{INK}" stroke-width="4"/>'
         + "".join(f'<path d="M{30+i*60},60 q10,40 0,90" fill="none" stroke="{G.C["wood"][1]}" stroke-width="3" opacity=".6"/>' for i in range(6)))
write("dukkan", "tezgah", 390, 172, bench, 3)
print("ok")
jar = (f'<ellipse cx="48" cy="86" rx="26" ry="5" fill="{INK}" opacity=".16"/><rect x="24" y="30" width="48" height="54" rx="12" fill="#FFF3CC" stroke="{INK}" stroke-width="4"/>'
       f'<rect x="28" y="16" width="40" height="16" rx="5" fill="{G.C["purple"][0]}" stroke="{INK}" stroke-width="4"/>'
       + "".join(f'<path d="M{x},{y} l3,7 l7,3 l-7,3 l-3,7 l-3,-7 l-7,-3 l7,-3z" fill="{c}" stroke="{INK}" stroke-width="1.5" stroke-linejoin="round"/>' for x, y, c in ((40, 40, "#FFC531"), (58, 52, "#FF5A7A"), (42, 62, "#2F7BF6"), (60, 34, "#3DBE6A"))))
write("dukkan", "sim", 96, 96, jar, 2.5)

# ---- şapkalar (jetonla alınır; müşteriler takar) ----
def hat(kind):
    Y, R, B, P = G.C["yellow"][0], G.C["red"][0], G.C["blue"][0], G.C["purple"][0]
    if kind == "parti":
        return (f'<path d="M48,8 l26,66 h-52z" fill="{B}" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/><path d="M38,34 l22,-8 M32,50 l36,-12 M26,66 l46,-14" stroke="{Y}" stroke-width="5" stroke-linecap="round"/>'
                f'<circle cx="48" cy="9" r="8" fill="{R}" stroke="{INK}" stroke-width="4"/><ellipse cx="48" cy="76" rx="30" ry="7" fill="#fff" stroke="{INK}" stroke-width="4"/>')
    if kind == "kep":
        return (f'<path d="M20,66 q0,-40 28,-40 q28,0 28,40z" fill="{R}" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/><path d="M20,66 h56 q16,2 18,12 q-30,-6 -74,-4z" fill="{G.C["red"][2]}" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/>'
                f'<circle cx="48" cy="26" r="5" fill="{Y}" stroke="{INK}" stroke-width="3"/><path d="M48,30 v34" stroke="{INK}" stroke-width="2" opacity=".4"/>')
    if kind == "fiyonk":
        return (f'<path d="M48,54 l-34,-20 q-6,20 0,40z" fill="#FF7FA8" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/><path d="M48,54 l34,-20 q6,20 0,40z" fill="#FF7FA8" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/>'
                f'<circle cx="48" cy="54" r="10" fill="#FF5A7A" stroke="{INK}" stroke-width="4"/>')
    if kind == "cicek":
        s = "".join(f'<circle cx="{48+22*__import__("math").cos(a*1.0472):.1f}" cy="{48+22*__import__("math").sin(a*1.0472):.1f}" r="13" fill="#fff" stroke="{INK}" stroke-width="4"/>' for a in range(6))
        return s + f'<circle cx="48" cy="48" r="13" fill="{Y}" stroke="{INK}" stroke-width="4"/><path d="M48,74 q-4,10 2,16" fill="none" stroke="{G.C["green"][0]}" stroke-width="5" stroke-linecap="round"/>'
    if kind == "tac":
        return (f'<path d="M16,74 l-4,-44 l18,18 l18,-30 l18,30 l18,-18 l-4,44z" fill="{Y}" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/><rect x="16" y="66" width="64" height="12" rx="4" fill="{G.C["yellow"][2]}" stroke="{INK}" stroke-width="4"/>'
                f'<circle cx="48" cy="52" r="6" fill="{R}" stroke="{INK}" stroke-width="3"/><circle cx="28" cy="56" r="4" fill="{B}" stroke="{INK}" stroke-width="3"/><circle cx="68" cy="56" r="4" fill="{B}" stroke="{INK}" stroke-width="3"/>')
    if kind == "sihir":
        return (f'<path d="M26,70 l10,-58 h24 l10,58z" fill="{P}" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/><ellipse cx="48" cy="72" rx="40" ry="9" fill="{G.C["purple"][2]}" stroke="{INK}" stroke-width="4"/>'
                f'<path d="M31,52 h34 l2,12 h-38z" fill="{Y}" stroke="{INK}" stroke-width="3"/>'
                + "".join(f'<path d="M{x},{y} l2,5 l5,2 l-5,2 l-2,5 l-2,-5 l-5,-2 l5,-2z" fill="{Y}"/>' for x, y in ((42, 22), (56, 36), (40, 40))))
for h in ("parti", "kep", "fiyonk", "cicek", "tac", "sihir"):
    write("dukkan", f"sapka_{h}", 96, 96, hat(h), 2.5)
bolt = f'<path d="M54,8 l-30,44 h20 l-8,36 l32,-48 h-20z" fill="{G.C["yellow"][0]}" stroke="{INK}" stroke-width="5" stroke-linejoin="round"/>'
write("dukkan", "acele", 96, 96, bolt, 2)
