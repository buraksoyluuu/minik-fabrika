#!/usr/bin/env python3
"""CI: her bölüm çözümüyle başarıya ulaşır, tik ve par değişmemiştir, şema geçerlidir."""
import json, glob, os, sys
from sim import simulate, solve, load_recipes, Fail  # noqa
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, "..", "..")
R = load_recipes()
bad = 0
try:
    import jsonschema
    schema = json.load(open(os.path.join(ROOT, "Data", "level.schema.json")))
except ImportError:
    jsonschema = None
for f in sorted(glob.glob(os.path.join(ROOT, "Data", "levels", "*.json"))):
    lv = json.load(open(f, encoding="utf-8"))
    if jsonschema: jsonschema.validate(lv, schema)
    r = simulate(lv, lv.get("startSolution", []) + lv["solution"], R)
    ok = r["result"] == "success" and r["tick"] == lv["ticksToSolve"] and len(lv["solution"]) == lv["par"]
    mn, _, _ = solve(lv, R, max_pieces=lv["par"], limit_nodes=1500000)
    ok = ok and mn == lv["ustaPar"]
    print(("OK  " if ok else "HATA"), lv["id"], r["result"], r["tick"], "par", lv["par"], "min", mn)
    bad += 0 if ok else 1
sys.exit(1 if bad else 0)
