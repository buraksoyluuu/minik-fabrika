import sys, time, csv, os, torch, torchaudio
torch.set_num_threads(2)
from chatterbox.mtl_tts import ChatterboxMultilingualTTS
m = ChatterboxMultilingualTTS.from_pretrained(device="cpu")
# kullanım: gen.py DİL TOHUM [anahtar ...]  (anahtar verilirse yalnız onlar yeniden üretilir)
lang, seed, keys = sys.argv[1], int(sys.argv[2]), set(sys.argv[3:])
rows = list(csv.DictReader(open(f"/home/claude/minik-fabrika/Tools/voice/lines_{lang}.csv", encoding="utf-8")))
rows = [r for r in rows if r["file"].startswith(os.environ.get("ONLY", ""))]
os.makedirs(f"/home/claude/vo/raw/{lang}", exist_ok=True)
for i, r in enumerate(rows):
    key = r["file"][:-4]
    out = f"/home/claude/vo/raw/{lang}/{key}.wav"
    if keys and key not in keys: continue
    if not keys and os.path.exists(out): continue
    torch.manual_seed(seed * 1000 + i)
    # tohum büyüdükçe daha sakin ayar: kısa cümlelerde uydurma ek sesleri azaltır
    wav = m.generate(r["text"], language_id=lang, exaggeration=0.7 if seed == 7 else 0.5, cfg_weight=0.4 if seed == 7 else 0.5,
                     temperature=0.8 if seed == 7 else 0.6)
    torchaudio.save(out, wav, m.sr)
    print(key, round(wav.shape[-1] / m.sr, 1), flush=True)
