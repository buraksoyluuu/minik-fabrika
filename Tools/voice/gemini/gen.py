"""Gemini TTS (Leda) ile satır üretir: gen.py DİL anahtar...  → $VO/raw/DİL/anahtar.wav (24 kHz mono)."""
import os, sys, csv, json, base64, wave, time, urllib.request, urllib.error
KEY = os.environ["GEMINI_API_KEY"].strip()
MODEL = os.environ.get("GEMINI_TTS_MODEL", "gemini-3.8-flash-tts")
VOICE = os.environ.get("VIDA_VOICE", "Leda")
REPO, VO = os.environ["REPO"], os.environ["VO"]
lang, keys = sys.argv[1], sys.argv[2:]
text = {r["file"][:-4]: r["text"] for r in csv.DictReader(open(f"{REPO}/Tools/voice/lines_{lang}.csv", encoding="utf-8"))}
os.makedirs(f"{VO}/raw/{lang}", exist_ok=True)
def tts(t):
    body = {"contents": [{"role": "user", "parts": [{"text": "## Transcript:\n" + t}]}],
            "generationConfig": {"temperature": 1, "responseModalities": ["AUDIO"],
              "speechConfig": {"voiceConfig": {"prebuiltVoiceConfig": {"voiceName": VOICE}}}}}
    req = urllib.request.Request(f"https://generativelanguage.googleapis.com/v1beta/models/{MODEL}:generateContent",
        data=json.dumps(body).encode(), headers={"Content-Type": "application/json", "x-goog-api-key": KEY})
    r = json.load(urllib.request.urlopen(req, timeout=180))
    return b"".join(base64.b64decode(p["inlineData"]["data"]) for p in r["candidates"][0]["content"]["parts"] if "inlineData" in p)
for k in keys:
    for a in range(8):
        try: pcm = tts(text[k]); break
        except urllib.error.HTTPError as e:
            msg = e.read().decode()[:200]; print("  hata", k, e.code, msg.replace("\n", " "), flush=True)
            time.sleep(min(90, 10 * (a + 1)) if e.code in (429, 500, 503) else 5)
        except Exception as e: print("  hata", k, e, flush=True); time.sleep(10)
    else: print("  ÜRETİLEMEDİ", k, flush=True); continue
    with wave.open(f"{VO}/raw/{lang}/{k}.wav", "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(24000); f.writeframes(pcm)
    print("  ok", k, flush=True)
