"""Üretilen satırları konuşma tanıma ile doğrular: tanınan metin ile beklenen metnin benzerliği (0–1)."""
import sys, csv, os, re, difflib, librosa, unicodedata
from faster_whisper import WhisperModel
m = WhisperModel("small", device="cpu", compute_type="int8", cpu_threads=1)
def norm(s):
    s = unicodedata.normalize("NFKC", s).lower().replace("i̇", "i")
    s = re.sub(r"[ً-ٟ]", "", s)
    return re.sub(r"[^\w\s]", " ", s, flags=re.U).split()
for lang in sys.argv[1:]:
    rows = list(csv.DictReader(open(f"/home/claude/minik-fabrika/Tools/voice/lines_{lang}.csv", encoding="utf-8")))
    rows = [r for r in rows if r["file"].startswith(os.environ.get("ONLY", ""))]
    bad = []
    for r in rows:
        f = f"/home/claude/vo/raw/{lang}/{r['file'][:-4]}.wav"
        if not os.path.exists(f): continue
        y, _ = librosa.load(f, sr=16000)
        segs, _ = m.transcribe(y, language=lang)
        got = " ".join(s.text for s in segs)
        a, b = norm(r["text"]), norm(got)
        ratio = difflib.SequenceMatcher(None, " ".join(a), " ".join(b)).ratio()
        dur = len(y) / 16000
        cps = len(r["text"]) / max(dur, 0.1)
        n = len(r['text'])
        flag = ratio < 0.8 or cps > 26 or (cps < 6 if n > 20 else dur > 1.2 + n * 0.12)   # kısa ünlemler doğal olarak yavaştır
        if flag: bad.append(r["file"][:-4])
        print(f"{'!!' if flag else 'ok'} {lang} {r['file'][:-4]:22s} {ratio:.2f} {dur:4.1f}sn | {got.strip()[:70]}", flush=True)
    print("KOTU", lang, " ".join(bad), flush=True)
