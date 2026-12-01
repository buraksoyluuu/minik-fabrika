# Metin tablosu (TR / EN)

- `strings.csv`: Unity Localization "String Table" içe aktarma formatı (Key, Context, tr, en, MaxLength). 343 anahtar.
- `tr.json`, `en.json`: aynı içerik, anahtar → metin. Kod yalnız anahtar kullanır; ekranda sabit metin yok.
- Tek kaynak `build_strings.py`. Script çalışırken iki kontrol yapar: anahtarlar tekil mi, yer tutucular ({n}, {name}…) iki dilde aynı mı, MaxLength aşılıyor mu (yer tutucular dahil sayılır). Kontrol geçmezse dosya yazılmaz.

## Kurallar
- Marka adı "Minik Fabrika" çevrilmez (Kilim'deki gibi). İngilizce mağaza alt başlığı "Tiny Factory Puzzle".
- Dil: cihaz dili TR ise Türkçe, diğer her durumda İngilizce. Ebeveyn köşesinden değiştirilir, anında uygulanır.
- Sipariş satırı `order.item`: renk boşsa (`none`) `{color} ` kısmı boşlukla birlikte düşer. TR ve EN'de sıfat isimden önce gelir.
- Çocuğa giden metinlerde hata kodu, "hata", "başarısız" kelimesi yok; Vida konuşur.
- Ebeveyn metinleri "siz" diliyle, çocuk metinleri "sen" diliyle.
- İsim üretici: bölüm ve takma adlar `name.adj.NN` + `name.noun.NN` + 1–99 sayı. Sunucuya ve kayda **indeksler** gider (ör. `[3,7,42]`), metin değil; her oyuncu kendi dilinde görür. 24 × 24 × 99 = 57.024 kombinasyon.

## Sesli anlatım (Çırak modu ve "Tekrar dinle")
v1'de kayıtlı seslendirme yok; cihazın kendi metin-okuma motoru kullanılır (iOS AVSpeechSynthesizer, Android TextToSpeech), ağ gerekmez, veri dışarı çıkmaz.
- Okunan anahtarlar: `onb.*`, `tut.*`, `fail.*`, `newel.*`, `result.title`, `break.title`, `state.*.title`.
- Hız 0,45 (iOS) / 0,9 (Android), perde 1,15. Dil = oyun dili. Cihazda o dilin sesi yoksa sesli anlatım düğmesi gizlenir.
- Kayıtlı profesyonel seslendirme Kat 2 ile değerlendirilecek; anahtar yapısı değişmez.
