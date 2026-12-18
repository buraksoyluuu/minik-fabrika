"""Google Cloud TTS (Chirp 3 HD, Leda) ile satır üretir: gen_cloud.py DİL anahtar... → $VO/raw/DİL/anahtar.wav (24 kHz mono)."""
import os, sys, csv, json, base64, time, urllib.request, urllib.error, concurrent.futures as cf
KEY = os.environ["TTS_API_KEY"].strip()
print("anahtar ön eki:", KEY[:4], "uzunluk:", len(KEY), flush=True)
VOICE = os.environ.get("VIDA_VOICE", "Leda")
LOC = {"tr": "tr-TR", "en": "en-US", "es": "es-ES", "de": "de-DE", "ar": "ar-XA"}
REPO, VO = os.environ["REPO"], os.environ["VO"]
lang, keys = sys.argv[1], sys.argv[2:]
text = {r["file"][:-4]: r["text"] for r in csv.DictReader(open(f"{REPO}/Tools/voice/lines_{lang}.csv", encoding="utf-8"))}
os.makedirs(f"{VO}/raw/{lang}", exist_ok=True)
def tts(t):
    body = {"input": {"text": t}, "voice": {"languageCode": LOC[lang], "name": f"{LOC[lang]}-Chirp3-HD-{VOICE}"},
            "audioConfig": {"audioEncoding": "LINEAR16", "sampleRateHertz": 24000, "speakingRate": float(os.environ.get("VIDA_RATE", "0.95"))}}
    req = urllib.request.Request("https://texttospeech.googleapis.com/v1/text:synthesize",
        data=json.dumps(body).encode(), headers={"Content-Type": "application/json", "X-Goog-Api-Key": KEY})
    return base64.b64decode(json.load(urllib.request.urlopen(req, timeout=120))["audioContent"])
def one(k):
    for a in range(6):
        try:
            open(f"{VO}/raw/{lang}/{k}.wav", "wb").write(tts(text[k])); return f"  ok {k}"
        except urllib.error.HTTPError as e:
            m = e.read().decode()[:900].replace("\n", " "); print("  hata", k, e.code, m, flush=True)
            if e.code not in (429, 500, 503): return f"  ÜRETİLEMEDİ {k}"
            time.sleep(5 * (a + 1))
        except Exception as e: print("  hata", k, e, flush=True); time.sleep(5)
    return f"  ÜRETİLEMEDİ {k}"
with cf.ThreadPoolExecutor(6) as ex:
    for r in ex.map(one, keys): print(r, flush=True)
