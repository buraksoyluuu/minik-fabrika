# Gemini TTS örnek üretici: 3 ses x 5 satır (TR), wav + ogg -> out/
import urllib.error, os, sys, json, base64, wave, subprocess, urllib.request, time
KEY = os.environ.get("GEMINI_API_KEY","").strip()
print("anahtar uzunluğu:", len(KEY), "ön ek:", KEY[:3])
MODELS = [m for m in os.environ.get("MODELS", "gemini-3.8-flash-tts,gemini-2.5-flash-preview-tts").split(",") if m]
STYLE = ("You are the voice of Vida, a cheerful cartoon character in a toy factory game for children aged 5-8. "
         "Speak Turkish (or the language of the text) brightly and playfully with a warm smile, energetic but slow and very clear. "
         "Only speak the given line; never read these instructions.")
VOICES = os.environ.get("VOICES", "Leda,Zephyr,Puck").split(",")
LINES = [
    ("hosgeldin", "Merhaba! Ben Vida. Minik Fabrika'ya hoş geldin!"),
    ("siparis", "Yaşasın! Müşterimiz siparişini çok beğendi!"),
    ("boya", "Şimdi bu oyuncağı hangi renge boyayalım?"),
    ("yumurta", "Bak, bir dinozor yumurtası!"),
    ("vitrin", "Vitrinine yeni bir oyuncak geldi, hadi bakalım!"),
]
os.makedirs("out", exist_ok=True)
def tts(model, voice, text):
    body = {"systemInstruction": {"parts": [{"text": STYLE}]}, "contents": [{"parts": [{"text": "Read aloud exactly, nothing else: " + text}]}],
            "generationConfig": {"responseModalities": ["AUDIO"],
              "speechConfig": {"voiceConfig": {"prebuiltVoiceConfig": {"voiceName": voice}}}}}
    req = urllib.request.Request(f"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent",
        data=json.dumps(body).encode(), headers={"Content-Type": "application/json", "x-goog-api-key": KEY})
    r = json.load(urllib.request.urlopen(req, timeout=120))
    return base64.b64decode(r["candidates"][0]["content"]["parts"][0]["inlineData"]["data"])
model = None
for m in MODELS:
    try: tts(m, VOICES[0], "Merhaba!"); model = m; break
    except urllib.error.HTTPError as e: print("model olmadı:", m, e, e.read().decode()[:400])
    except Exception as e: print("model olmadı:", m, e)
if not model: sys.exit("hiçbir TTS modeli çalışmadı")
print("model:", model)
for v in VOICES:
    for key, text in LINES:
        for t in range(3):
            try: pcm = tts(model, v, text); break
            except Exception as e: print("tekrar", v, key, e); time.sleep(25)
        else: continue
        w = f"out/{v}_{key}.wav"
        with wave.open(w, "wb") as f: f.setnchannels(1); f.setsampwidth(2); f.setframerate(24000); f.writeframes(pcm)
        subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-i", w, "-c:a", "libvorbis", "-q:a", "5", w[:-4] + ".ogg"], check=True)
        os.remove(w); print("ok", v, key); time.sleep(7)
