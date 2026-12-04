#!/usr/bin/env python3
"""Boyasız (none) parça görselleri: doğal ahşap tonu, renk deseni yok (desen yalnız boyalı parçada anlamlı)."""
import os, subprocess, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import gen as G
G.C["none"] = ("#EBD3B0", "#D9B98C", "#BF9B6B")
G.PATTERN["none"] = ""
OUT = os.path.join(HERE, "..", "..", "Unity", "MinikFabrika", "Assets", "MinikFabrika", "Resources", "art", "parts")
for name, body in (("blok_none", G.part_blok("none")), ("top_none", G.part_top("none")),
                   ("govde_none", G.part_govde("none")), ("araba_none", G.part_govde("none", True))):
    p = f"/tmp/{name}.svg"
    open(p, "w").write(G.svg(64, 64, body))
    subprocess.run(["rsvg-convert", "-z", "2", p, "-o", os.path.join(OUT, name + ".png")], check=True)
print("ok")
