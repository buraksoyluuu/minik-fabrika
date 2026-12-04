#!/usr/bin/env python3
"""Arapça font hazırlığı: uGUI OpenType şekillendirme yapmadığından oyun harfleri kendisi birleştirir
(Arapça Sunum Biçimleri-B, U+FE70–FEFC). Bu betik Baloo Bhaijaan 2'yi (OFL) sabit ağırlığa indirir ve
GSUB'daki init/medi/fina/rlig biçimlerini sunum biçimi kod noktalarına cmap ile bağlar.
Kullanım: make_arabic.py BalooBhaijaan2[wght].ttf ÇIKTI_KLASÖRÜ"""
import sys, os
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer

# temel harf → (isol, fina, init, medi) sunum biçimleri; init/medi olmayanlar sağa bağlanmaz
FORMS = {
 0x0621:(0xFE80,None,None,None),0x0622:(0xFE81,0xFE82,None,None),0x0623:(0xFE83,0xFE84,None,None),0x0624:(0xFE85,0xFE86,None,None),
 0x0625:(0xFE87,0xFE88,None,None),0x0626:(0xFE89,0xFE8A,0xFE8B,0xFE8C),0x0627:(0xFE8D,0xFE8E,None,None),0x0628:(0xFE8F,0xFE90,0xFE91,0xFE92),
 0x0629:(0xFE93,0xFE94,None,None),0x062A:(0xFE95,0xFE96,0xFE97,0xFE98),0x062B:(0xFE99,0xFE9A,0xFE9B,0xFE9C),0x062C:(0xFE9D,0xFE9E,0xFE9F,0xFEA0),
 0x062D:(0xFEA1,0xFEA2,0xFEA3,0xFEA4),0x062E:(0xFEA5,0xFEA6,0xFEA7,0xFEA8),0x062F:(0xFEA9,0xFEAA,None,None),0x0630:(0xFEAB,0xFEAC,None,None),
 0x0631:(0xFEAD,0xFEAE,None,None),0x0632:(0xFEAF,0xFEB0,None,None),0x0633:(0xFEB1,0xFEB2,0xFEB3,0xFEB4),0x0634:(0xFEB5,0xFEB6,0xFEB7,0xFEB8),
 0x0635:(0xFEB9,0xFEBA,0xFEBB,0xFEBC),0x0636:(0xFEBD,0xFEBE,0xFEBF,0xFEC0),0x0637:(0xFEC1,0xFEC2,0xFEC3,0xFEC4),0x0638:(0xFEC5,0xFEC6,0xFEC7,0xFEC8),
 0x0639:(0xFEC9,0xFECA,0xFECB,0xFECC),0x063A:(0xFECD,0xFECE,0xFECF,0xFED0),0x0641:(0xFED1,0xFED2,0xFED3,0xFED4),0x0642:(0xFED5,0xFED6,0xFED7,0xFED8),
 0x0643:(0xFED9,0xFEDA,0xFEDB,0xFEDC),0x0644:(0xFEDD,0xFEDE,0xFEDF,0xFEE0),0x0645:(0xFEE1,0xFEE2,0xFEE3,0xFEE4),0x0646:(0xFEE5,0xFEE6,0xFEE7,0xFEE8),
 0x0647:(0xFEE9,0xFEEA,0xFEEB,0xFEEC),0x0648:(0xFEED,0xFEEE,None,None),0x0649:(0xFEEF,0xFEF0,None,None),0x064A:(0xFEF1,0xFEF2,0xFEF3,0xFEF4),
}
LAMALEF = {0x0622:(0xFEF5,0xFEF6),0x0623:(0xFEF7,0xFEF8),0x0625:(0xFEF9,0xFEFA),0x0627:(0xFEFB,0xFEFC)}

def singles(gsub, tag):
    out = {}
    for fr in gsub.FeatureList.FeatureRecord:
        if fr.FeatureTag != tag: continue
        for li in fr.Feature.LookupListIndex:
            lk = gsub.LookupList.Lookup[li]
            for st in lk.SubTable:
                if lk.LookupType == 7: st = st.ExtSubTable
                if hasattr(st, "mapping"): out.update(st.mapping)
    return out

def ligs(gsub, tags):
    out = {}
    for fr in gsub.FeatureList.FeatureRecord:
        if fr.FeatureTag not in tags: continue
        for li in fr.Feature.LookupListIndex:
            lk = gsub.LookupList.Lookup[li]
            for st in lk.SubTable:
                if lk.LookupType == 7: st = st.ExtSubTable
                if hasattr(st, "ligatures"):
                    for first, lst in st.ligatures.items():
                        for l in lst: out[(first,) + tuple(l.Component)] = l.LigGlyph
    return out

def build(src, wght, dst):
    f = TTFont(src)
    f = instancer.instantiateVariableFont(f, {"wght": wght})
    cmap = f.getBestCmap(); g = f["GSUB"].table
    fina, init, medi = singles(g, "fina"), singles(g, "init"), singles(g, "medi")
    lig = ligs(g, ("rlig", "liga"))
    add = {}
    for base, (iso, fi, ini, me) in FORMS.items():
        bg = cmap.get(base)
        if bg is None: continue
        add[iso] = bg
        if fi and bg in fina: add[fi] = fina[bg]
        if ini and bg in init: add[ini] = init[bg]
        if me and bg in medi: add[me] = medi[bg]
    lam = cmap.get(0x0644)
    for al, (iso, fi) in LAMALEF.items():
        a = cmap.get(al)
        for key, lg in lig.items():
            if len(key) == 2 and a and key[1] in (a, fina.get(a)) and key[0] in (lam, init.get(lam), medi.get(lam)):
                add.setdefault(iso if key[0] in (lam, init.get(lam)) else fi, lg)
    for t in f["cmap"].tables:
        if t.isUnicode(): t.cmap.update(add)
    f.save(dst)
    print(os.path.basename(dst), "biçim:", len(add))

if __name__ == "__main__":
    src, out = sys.argv[1], sys.argv[2]
    build(src, 600, os.path.join(out, "MF-Arabic.ttf"))
    build(src, 800, os.path.join(out, "MF-ArabicBlack.ttf"))
