"""check_keys.py DİL anahtar...: verilen satırları Whisper ile doğrular; "KOTU a b c" satırı basar. Ortam: REPO, VO."""
import sys, csv, re, os, difflib, librosa, unicodedata
from faster_whisper import WhisperModel
m = WhisperModel("small", device="cpu", compute_type="int8", cpu_threads=int(os.environ.get("VO_THREADS", "4")))
REPO, VO = os.environ["REPO"], os.environ["VO"]
try:
    from num2words import num2words
except ImportError:
    num2words = None
lang, keys = sys.argv[1], set(sys.argv[2:])
def words(m):   # Whisper sayıyı rakamla yazar ("15"); metinde yazıyla durur → karşılaştırmadan önce yazıya çevir
    try: return " " + num2words(int(m.group()), lang=lang) + " "
    except Exception: return m.group()
def norm(s):
    s = unicodedata.normalize("NFKC", s).lower().replace("i̇", "i"); s = re.sub(r"[ً-ٟ]", "", s)
    if num2words: s = re.sub(r"\d+", words, s)
    return re.sub(r"[^\w\s]", " ", s, flags=re.U).split()
rows = [r for r in csv.DictReader(open(f"{REPO}/Tools/voice/lines_{lang}.csv", encoding="utf-8")) if r["file"][:-4] in keys]
bad = []
for r in rows:
    f = f"{VO}/raw/{lang}/{r['file'][:-4]}.wav"
    try: y, _ = librosa.load(f, sr=16000)
    except Exception: bad.append(r["file"][:-4]); continue
    segs, _ = m.transcribe(y, language=lang); got = " ".join(s.text for s in segs)
    ratio = difflib.SequenceMatcher(None, " ".join(norm(r["text"])), " ".join(norm(got))).ratio()
    dur = len(y) / 16000; n = len(r["text"]); cps = n / max(dur, 0.1)
    extra = len(norm(got)) - len(norm(r["text"]))   # kuyrukta uydurma konuşma (model sayıklaması)
    isbad = extra >= 2 or dur > 1.2 + n * 0.115 or ratio < 0.8 or cps > 26 or (cps < 6 if n > 20 else dur > 1.2 + n * 0.12)
    if isbad: bad.append(r["file"][:-4])
    print(f"  {'KOTU' if isbad else 'iyi '} {r['file'][:-4]} oran={ratio:.2f} süre={dur:.1f} sınır={1.2 + n * 0.115:.1f} ek={extra} | {got.strip()}", file=sys.stderr, flush=True)
print("KOTU", " ".join(bad), flush=True)
