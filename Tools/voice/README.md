# Vida'nın stüdyo sesi

Oyun her cümleyi önce kayıttan çalar, kayıt yoksa cihazın metin okuma sesine düşer. Kod değişikliği gerekmez.

1. `python3 Tools/voice/export_lines.py` → `lines_{tr,en,es,de,ar}.csv` (dosya adı + metin).
2. Sanatçı her satırı ayrı kaydeder: mono, 44.1 kHz, sessizlik kırpılmış, −16 LUFS civarı, OGG Vorbis.
3. Dosyaları `Unity/MinikFabrika/Assets/MinikFabrika/Resources/voice/{dil}/` altına CSV'deki adla koyun
   (örn. `voice/tr/tut.l2.ogg`).
4. Metin değişirse dosya adı (anahtar) aynı kalır; yalnız kaydı yenileyin.

Notlar: yer tutuculu cümleler ({n}) listede yoktur, cihaz sesiyle okunur. Çocuk sesi sanatçısıyla
sözleşmede ses haklarının oyun içi kullanım ve mağaza tanıtım videolarını kapsadığından emin olun.
