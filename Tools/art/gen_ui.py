#!/usr/bin/env python3
"""Unity arayüz sprite'ları (9-dilim kutu, hap, parıltı) ve fabrika katı üretim hattı katmanı."""
import os, subprocess, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import gen as G
OUT = os.path.join(HERE, "..", "..", "Unity", "MinikFabrika", "Assets", "MinikFabrika", "Resources", "art", "ui")
os.makedirs(OUT, exist_ok=True)

def write(name, w, h, body, scale=1):
    p = os.path.join("/tmp", name + ".svg")
    open(p, "w").write(G.svg(w, h, body))
    subprocess.run(["rsvg-convert", "-z", str(scale), p, "-o", os.path.join(OUT, name + ".png")], check=True)

write("round", 128, 128, '<rect x="0" y="0" width="128" height="128" rx="40" fill="#FFFFFF"/>')
write("pill", 128, 128, '<rect x="0" y="0" width="128" height="128" rx="64" fill="#FFFFFF"/>')
write("ring", 128, 128, '<rect x="4" y="4" width="120" height="120" rx="38" fill="none" stroke="#FFFFFF" stroke-width="8"/>')
write("glow", 128, 128, '<defs><radialGradient id="g"><stop offset="0" stop-color="#FFFFFF" stop-opacity="1"/><stop offset="1" stop-color="#FFFFFF" stop-opacity="0"/></radialGradient></defs><circle cx="64" cy="64" r="64" fill="url(#g)"/>')
write("sparkle", 64, 64, '<path d="M32 0 L38 26 L64 32 L38 38 L32 64 L26 38 L0 32 L26 26z" fill="#FFFFFF"/>')
write("dot", 32, 32, '<circle cx="16" cy="16" r="16" fill="#FFFFFF"/>')
write("bubble_tail", 64, 64, '<path d="M0 0 H64 L16 56z" fill="#FFFFFF"/>')
# Fabrika katı: üretim hattı (arka plansız), kat1_preview ile aynı yerleşim, 390x844 @3x
row = [("src", None), ("b", "E"), ("cut", None), ("b", "E"), ("paint", None), ("b", "E"), ("out", None)]
bx, by, sc = 20, 520, .62
s = ""
for i, (kind, d) in enumerate(row):
    x = bx + i * G.TW / 2 * sc
    y = by + i * G.TH / 2 * sc
    body = {"src": G.m_source(), "b": G.belt_straight("EW") + G.arrow("E"), "cut": G.m_cutter(), "paint": G.m_painter("blue"), "out": G.m_output()}[kind]
    s += f'<g transform="translate({x:.1f} {y:.1f}) scale({sc})">{body}</g>'
OUT2 = os.path.join(OUT, "..", "scenes")
p = "/tmp/kat1_line.svg"; open(p, "w").write(G.svg(390, 844, s))
subprocess.run(["rsvg-convert", "-z", "3", p, "-o", os.path.join(OUT2, "kat1_line.png")], check=True)
print("ok")
