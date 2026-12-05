import sys, csv, glob, re, difflib, unicodedata, librosa, numpy as np
from faster_whisper import WhisperModel
m = WhisperModel("small", device="cpu", compute_type="int8", cpu_threads=2)
def norm(s):
    s = unicodedata.normalize("NFKC", s).lower().replace("i̇", "i"); s = re.sub(r"[ً-ٟ]", "", s)
    return " ".join(re.sub(r"[^\w\s]", " ", s, flags=re.U).split())
for lang in sys.argv[1:]:
    D = f'/home/claude/minik-fabrika/Unity/MinikFabrika/Assets/MinikFabrika/Resources/voice/{lang}/'
    rows = list(csv.DictReader(open(f"/home/claude/minik-fabrika/Tools/voice/lines_{lang}.csv", encoding="utf-8")))
    rs, bad, f0s = [], [], []
    for r in rows:
        import os
        fp = D + r['file'][:-4].replace('.', '_') + '.ogg'
        if not os.path.exists(fp): continue
        y, _ = librosa.load(fp, sr=16000)
        segs, _ = m.transcribe(y, language=lang); got = ' '.join(s.text for s in segs)
        q = difflib.SequenceMatcher(None, norm(r['text']), norm(got)).ratio(); rs.append(q)
        if q < 0.8: bad.append(f"{r['file'][:-4]} {q:.2f} | {got.strip()[:60]}")
        if len(rs) % 5 == 0:
            f0, v, _ = librosa.pyin(y, fmin=100, fmax=600, sr=16000); f0s += list(f0[v])
    print(lang, 'ortalama benzerlik', round(float(np.mean(rs)), 3), '| <0.8:', len(bad), '| medyan perde', round(float(np.median(f0s))), 'Hz')
    for b in bad: print('  ', b)
