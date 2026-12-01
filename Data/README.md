# Minik Fabrika – Bölüm verisi (Kat 1, bölüm 1–20)

Bu klasör geliştiricinin oyuna doğrudan yükleyeceği veridir. Her bölüm referans simülatörle (`sim.py`) oynatılıp başarıya ulaştığı, çözücüyle de par değerinin en az parça olduğu doğrulanmıştır (`build_report.txt`).

## Dosyalar
| Dosya | İçerik |
|---|---|
| `levels/k1_001.json` … `k1_020.json` | Bölümler (şema: `level.schema.json`) |
| `recipes.json` | Birleştirici tarifleri (v1: araba = gövde + teker, renk gövdeden) |
| `level.schema.json` | JSON Schema 2020-12; yüklemede doğrulanır |
| `../tests/vectors.json` | 40 test vektörü (her bölüm için çözüm → başarı ve boş/başlangıç yerleşim → ilk hata). C# ve TS simülatörleri bu vektörlerle birebir aynı sonucu vermeli; CI kırmızıya düşer. |
| `../previews/` | Her bölümün izometrik başlangıç ve çözüm görüntüsü (QA ve seviye incelemesi için) |
| `../sim.py` | Referans simülatör + çözücü (Python). Oyuna gömülmez; araç ve CI içindir. |
| `../build_levels.py` | Bölümleri tasarımdan üretir, doğrular, JSON yazar |

## Spec 1'e eklenen netleştirmeler (bu teslimle kesinleşti)
1. **`start` alanı:** Oyuncunun döndürebildiği, envanterden düşmeyen hazır parçalar (yalnız bölüm 1: yanlış yöne bakan bant). Par'a sayılmaz.
2. **Kaynak `start` alanı:** İlk üretim tiki (varsayılan 0). Birleştiricinin iki girdisinin 3 tik penceresine denk gelmesi için kullanılır (bölüm 16, 19, 20).
3. **Par ve Usta:** `par` = tasarım çözümünün parça sayısı, `ustaPar` = çözücünün bulduğu en az parça. Kat 1'de tüm bölümlerde eşit; Spec 1 kuralı gereği Usta hedefi = par.
4. **Çözüm sırası:** `solution` parçaların ilk geçiş tikine göre sıralıdır. İpucu bu sıradaki ilk yanlış/eksik hücreyi gösterir. Çırak ön-doldurma = ilk ⌈par/2⌉ parça (`prefill`).
5. **Kaynak görseli:** Kaynak kutusu her zaman aynı çizim (`machines/source`); ürettiği parça kutunun üstünde küçük ikon olarak gösterilir (`parts/<shape>_<color>` @1x, %60 ölçek).
6. **Fazla doğru parça:** Sipariş dolduktan sonra pakete giren doğru parça sessizce kabul edilir; başarı ilk dolum anında ilan edilir.
7. **Çözücü algoritması:** "Tembel tamamlama": simülasyon çalışır, ilk hata boş hücreye düşme ise o hücreye envanterdeki her parça ve yön denenir; dal-sınır ile en az parçalı çözüm aranır. Atölye'de yaratanın kanıtı zaten zorunlu olduğundan çözücü yalnız resmi bölümlerde ve CI'da kullanılır.

## Bölüm özeti
| Bölüm | Izgara | Ritim | Yeni | Sipariş | Par | Envanter | Çözüm tiki |
|---|---|---|---|---|---|---|---|
| 1 | 4×4 | öğret | döndür | kırmızı top | 0 | – (1 hazır bant) | 3 |
| 2 | 4×4 | pekiştir | sürükle | kırmızı top | 2 | 2 bant | 3 |
| 3 | 5×4 | öğret | köşe | mavi top | 3 | 3 bant, 1 köşe | 4 |
| 4 | 5×4 | öğret | kesici | blok | 3 | 3 bant, 1 köşe | 6 |
| 5 | 5×5 | pekiştir | 2 kaynak | 2 blok | 4 | 5 bant, 1 köşe | 7 |
| 6 | 5×5 | öğret | boyacı | kırmızı top | 4 | 3 bant, 2 köşe | 9 |
| 7 | 5×5 | pekiştir | sıra | mavi blok | 3 | 3 bant, 2 köşe | 8 |
| 8 | 5×5 | dinlenme | – | sarı top | 3 | 3 bant, 1 köşe | 4 |
| 9 | 6×5 | pekiştir | duvar | blok | 5 | 3 bant, 4 köşe | 8 |
| 10 | 6×6 | boss | – | 3 kırmızı blok | 6 | 5 bant, 3 köşe | 17 |
| 11 | 6×6 | öğret | birleştirici | araba | 4 | 5 bant | 6 |
| 12 | 6×6 | pekiştir | senkron | araba | 6 | 4 bant, 4 köşe | 7 |
| 13 | 6×6 | pekiştir | birleştir + boya | kırmızı araba | 6 | 7 bant, 1 köşe | 10 |
| 14 | 6×6 | dinlenme | – | araba | 4 | 3 bant, 2 köşe | 7 |
| 15 | 6×6 | ters köşe | tuzak | mavi blok | 6 | 4 bant, 5 köşe | 11 |
| 16 | 7×6 | pekiştir | paylaşım | 2 mavi blok | 5 | 7 bant, 1 köşe | 10 |
| 17 | 7×6 | ters köşe | kilitli bant | sarı blok | 6 | 6 bant, 2 köşe | 12 |
| 18 | 7×7 | dinlenme | – | yeşil top | 5 | 4 bant, 2 köşe | 10 |
| 19 | 7×7 | pekiştir | hepsi | kırmızı araba | 8 | 8 bant, 2 köşe | 12 |
| 20 | 7×7 | boss | – | 2 mavi araba | 9 | 9 bant, 2 köşe | 17 |

Envanter = çözümün parçaları + şaşırtmaca (bölüm 3'ten itibaren 1–2 fazla parça), böylece 2★ "par'a eşit ya da altında" anlamlı olur.

## Koleksiyon ve ödüller
- Her bölümde siparişle üretilen oyuncak rafa otomatik girer (ilk kez üretildiyse "YENİ" rozeti).
- **Oyuncakçı seti (6):** kırmızı top (1), mavi top (3), blok (4), mavi blok (7), sarı top (8), kırmızı blok (10). Set bölüm 10'da tamamlanır ve Vida'ya iş tulumu kostümü açılır.
- **Arabalar seti** (2. kat sekmesi, kat 1'de önizleme): araba (11), kırmızı araba (13), mavi araba (20).
- **`reward` alanı ek ödüldür:** `shiny:<oyuncak>` = nadir parlak varyant, yalnız o bölüm 3★ bitirilince (6 ve 15). `costume:<ad>` = Vida kostümü (10: tulum, set tamamlanınca; 20: kask). Satın alınamaz.

## Yeniden üretim
```
python3 build_levels.py   # doğrular, JSON + vectors.json yazar; hata varsa assert ile durur
python3 render_levels.py  # önizlemeler
```
