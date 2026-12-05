# Vida'nın stüdyo sesi

Oyun her cümleyi önce kayıttan çalar, kayıt yoksa cihazın metin okuma sesine düşer. Kod değişikliği gerekmez.

1. `python3 Tools/voice/export_lines.py` → `lines_{tr,en,es,de,ar}.csv` (dosya adı + metin).
2. Sanatçı her satırı ayrı kaydeder: mono, 44.1 kHz, sessizlik kırpılmış, −16 LUFS civarı, OGG Vorbis.
3. Dosyaları `Unity/MinikFabrika/Assets/MinikFabrika/Resources/voice/{dil}/` altına CSV'deki adla koyun
   (örn. `voice/tr/tut.l2.ogg`).
4. Metin değişirse dosya adı (anahtar) aynı kalır; yalnız kaydı yenileyin.

Notlar: yer tutuculu cümleler ({n}) listede yoktur, cihaz sesiyle okunur. Çocuk sesi sanatçısıyla
sözleşmede ses haklarının oyun içi kullanım ve mağaza tanıtım videolarını kapsadığından emin olun.

## Şu anki ses (v0.3.1): yapay, çocuksu Vida

Gerçek bir çocuğun kaydı ya da klonu değildir. Üretim hattı (`Tools/voice/gen/`):
1. `gen.py` — Chatterbox Multilingual (Resemble AI, MIT lisansı; tr/en/es/de/ar) ile her replik üretilir.
2. `check.py` + `fix.sh` — her dosya konuşma tanıma (Whisper) ile metne karşı doğrulanır; tutmayan satır başka
   tohumla yeniden üretilir (kısa cümlelerde model bazen ek ses uydurur).
3. `postprocess.py` — Praat "Change gender" ile perde ~270 Hz, formant ×1,17 (çocuk ses yolu); seviye eşitleme; OGG.
4. `final_check.py` — oyuna giren son dosyalar yeniden tanıtılır (TR: ortalama benzerlik 0,95).
Ton ayarı: `VIDA_F0=290 VIDA_FORMANT=1.2 python3 postprocess.py HAM` (daha küçük çocuk) — yeniden üretim gerekmez.
