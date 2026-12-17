"""CI ses üretimi (Chatterbox Multilingual, varsayılan ses; klon yok). Kullanım: gen.py DİL TOHUM anahtar...
Ortam: REPO (depo kökü), VO (çalışma klasörü; ham dosyalar VO/raw/DİL/anahtar.wav)."""
import sys, csv, os, torch, torchaudio
torch.set_num_threads(int(os.environ.get("VO_THREADS", "4")))
from chatterbox.mtl_tts import ChatterboxMultilingualTTS
m = ChatterboxMultilingualTTS.from_pretrained(device="cpu")
REPO, VO = os.environ["REPO"], os.environ["VO"]
lang, seed, keys = sys.argv[1], int(sys.argv[2]), set(sys.argv[3:])
rows = list(csv.DictReader(open(f"{REPO}/Tools/voice/lines_{lang}.csv", encoding="utf-8")))
os.makedirs(f"{VO}/raw/{lang}", exist_ok=True)
for i, r in enumerate(rows):
    key = r["file"][:-4]
    if key not in keys: continue
    torch.manual_seed(seed * 1000 + i)
    # tohum büyüdükçe daha sakin ayar: kısa cümlelerde uydurma ek sesleri azaltır
    wav = m.generate(r["text"], language_id=lang, exaggeration=0.7 if seed == 7 else 0.5, cfg_weight=0.4 if seed == 7 else 0.5,
                     temperature=0.8 if seed == 7 else 0.6)
    torchaudio.save(f"{VO}/raw/{lang}/{key}.wav", wav, m.sr)
    print(key, round(wav.shape[-1] / m.sr, 1), flush=True)
