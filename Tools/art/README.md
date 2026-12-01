# Minik Fabrika – Görsel Kit v1.1 (Kat 1)

128 asset, her biri SVG (kaynak) + PNG (@1x, @2x; sahneler @3x). Tüm çizimler `gen.py` ile üretilir: renk, ölçü veya yeni varyant gerekirse script düzenlenip yeniden çalıştırılır (`python3 gen.py`, PNG için `rsvg-convert`). Elle düzenleme yapılmaz; tek kaynak script.

## Stil kuralları
- Çizgi: mürekkep `#1E2A4A`, 3 px (128 px karo ölçeğinde), yuvarlak birleşim. Karakter ve dekorda 4–6 px.
- Gölge: ışık sol-üstten. Üst yüz en açık, ön-sol yüz orta, ön-sağ yüz en koyu ton.
- Gradyan yok, doku yok, düz renk. Parlama yalnızca beyaz yarı saydam elips.
- Renkler yalnız aşağıdaki paletten. Her oyun rengi ayrıca desen taşır (renk körlüğü): kırmızı = nokta, mavi = çizgi, sarı = yıldız, yeşil = üçgen.

## Palet (üst / ön-sol / ön-sağ)
| Ad | Ton 1 | Ton 2 | Ton 3 |
|---|---|---|---|
| red | #FF5A4E | #D9433A | #B8342D |
| blue | #2F7BF6 | #1F5FCC | #174AA3 |
| yellow | #FFC531 | #E0A400 | #B98700 |
| green | #3DBE6A | #2A9A52 | #1F7A40 |
| teal (Vida, kesici) | #12A594 | #0C8576 | #08685C |
| slate (bant, hücre) | #4D5880 | #3B4566 | #2A3352 |
| lav (ayırıcı) | #8FA0C7 | #6F80AA | #56658C |
| wood (kaynak) | #D9A86C | #C98B4B | #A8723C |
| cream (zemin, zamanlayıcı) | #F3E9D7 | #E3D3B6 | #CDB993 |
| UI zemin | gökyüzü #BFE6FF · açık #E8F6FF · krem #F3E9D7 | | |

Yazı tipi: başlık Baloo 2 (800), metin Nunito (600/800). İkisi de Google Fonts, OFL lisanslı, Türkçe karakter destekli.

## Klasörler ve Unity içe aktarma
| Klasör | Tuval | Pivot (normalize) | Sorting layer | Not |
|---|---|---|---|---|
| tiles/ | 160×200 | (0.5, 0.25) = karo elmasının merkezi | Floor (0) | Elmas 128×64, üst köşe (80,118) |
| decals/ | 160×200 | (0.5, 0.25) | Decal (1) | Bant/makine üstüne aynı pivotla bindirilir |
| machines/ | 160×200 | (0.5, 0.25) | Objects (2) | Gövdeler yönsüz; yön = decals/port_X |
| parts/ | 64×64 | (0.5, 0.15) | Parts (3) | Bant üstünde y +14 px (@1x) |
| vida/ | 256×256 | (0.5, 0.06) | Character (4) | |
| decor/ | 192×192 | zemin/oyuncak: (0.5, 0.08) · duvar/pencere: (0.5, 0.5) · tavan: (0.5, 1.0) | Decor (2) | |
| overlays/ | 160×200 | (0.5, 0.25) | Overlay (5) | Durum katmanları, karonun üstüne aynı pivotla |
| ui/ | 96×96 | (0.5, 0.5) | UI | 9-slice yok |
| scenes/ | telefon 390×844 (@3x), tablet yatay 1180×820 ve dikey 820×1180 (@2x) | (0.5, 0.5) | Background (-10) | kat1_preview ve kat1_slots yalnızca referans |
| app/ | 1024×1024 | – | – | Mağaza maskeyi kendisi uygular, köşe yuvarlatma yok |

- Izgaradaki konum: `ekran.x = (gx − gy) × 64`, `ekran.y = −(gx + gy) × 32` (Unity px, @1x, PPU 100 önerilir). Sıralama: `order = (gx + gy) × 10 + katman`.
- Yön eşlemesi: E = +gx (ekranda sağ-aşağı), S = +gy (sol-aşağı), W = −gx, N = −gy.
- PNG import ayarları: Sprite (2D), Mesh Type: Full Rect, Filter: Bilinear, Compression: tiles/machines/parts için ASTC 6×6 (iOS) ve ETC2 (Android); ui için ASTC 4×4. Mipmap kapalı.
- Atlas: `SpriteAtlas_Gameplay` (tiles + decals + machines + parts), `SpriteAtlas_UI` (ui + vida + decor). Sahne arka planı atlasa girmez.
- Tablet: @2x dosyalar kullanılır. Telefonda hücre 52–64 pt ise @2x yeterli.

## Asset listesi
- **tiles:** floor, cell_empty (oynanabilir boş hücre), wall, belt_EW, belt_NS, corner_NE / ES / SW / WN (iki kenarı birleştiren çeyrek bant), bridge
- **decals:** arrow_N/E/S/W (bant yönü), port_N/E/S/W (makine çıkışı), corner_arrow_{giriş}_{çıkış} (8 adet)
- **machines:** source, output, cutter, joiner, timer, painter_{red, blue, yellow, green}, splitter_{red, blue, yellow, green}
- **parts:** ham, teker, blok_{renk}, top_{renk}, govde_{renk}, araba_{renk}
- **vida:** idle (bekleme, planlama), mutlu (başarı), saskin (hata anı), uykulu (paydos), tulum (bölüm 10 kostümü), kask (bölüm 20 kostümü)
- **overlays:** select (seçili hücre), hint (ipucu yanıp sönen kare), prefill (Çırak hazır parça, kesikli turkuaz), error (hata hücresi), lock (kilitli/hazır parça rozeti), ghost (sürüklerken hedef hücre)
- **decor:** 5 yuva tipi × 3 seçenek = 15 öğe. Zemin: saksı, bayraklar, ayıcık · Duvar: saat, poster, alet panosu · Tavan: balon, avize, flama · Oyuncak: kule, roket, radyo · Pencere: perde, çiçek kutusu, yıldız
- **ui:** coin, star, star_empty, lock, key, back, close, play, pause, undo, hint, lightbulb_off, gear, home, check, sound_on, sound_off, speed1x, speed2x, trash, share, music, voice, palette (renk desenleri), book (makine kitabı), ad_reward (yalnız 13+), report, trophy (sıralama), badge_usta, badge_workshop, grid_size, order
- **Atölye araç tepsisi:** tool_source, tool_output, tool_wall, tool_machine (makine sekmesi); makinelerin kendisi tepside machines/ sprite'larının @1x hâliyle gösterilir
- **scenes:** kat1_bg (telefon), kat1_bg_tablet_land, kat1_bg_tablet_port, kat1_preview (yerleşim referansı), kat1_slots (yuva numaraları)
- **app:** app_icon (1024)

## Animasyon (kod ile, ek sprite gerekmez)
| Öğe | Hareket |
|---|---|
| Bant | Çizgiler yön boyunca kayar; UV offset, 1 karo / 0,8 sn (2×'te 0,4 sn) |
| Kesici | Testereler tik başına 90° döner |
| Boyacı | Kova 1 tikte ±4 px zıplar |
| Ayırıcı | Lamba eşleşmede 1,15× büyür |
| Vida | Bekleme: 2,4 sn ±6 px nefes. Mutlu: 2 zıplama. Şaşkın: 0,5 sn ±6° sallanma. Uykulu: z'ler yükselir |
| Paket | Doğru parça girince kapaklar kapanır (scale y 0 → 1, 0,2 sn) |

## Durum katmanı kuralları
| Durum | Katman | Davranış |
|---|---|---|
| Seçili parça | overlays/select | Sabit |
| İpucu | overlays/hint | 3 kez yanıp söner (0,25 sn açık / 0,25 sn kapalı) |
| Çırak hazır parça | overlays/prefill + overlays/lock | Sabit; parça döndürülemez/taşınamaz |
| Kilitli makine/bant (locked: true) | overlays/lock yalnız dokununca 1 sn | Dokununca sfx_ui_locked |
| Hata hücresi | overlays/error | Kamera yakınlaşırken 0,3 sn'de belirir |
| Sürükleme hedefi | overlays/ghost | Parmak altındaki geçerli boş hücre |

## Tablet
Tablet sahneleri aynı odanın geniş hâlidir. Dekor yuvaları `kat1_slots_tablet_land.json` ve `kat1_slots_tablet_port.json` dosyalarında hazır (sahne @1x pikseli). Her dosyada dekor ölçeği (`decor_scale`), Vida'nın yeri ve üretim hattı bölgesi de yazılı; referans görseller `scenes/kat1_slots_tablet_*`. Planlama ekranında ızgara sola, tepsi sağa; bkz. Spec 2.

## Kat 1 dekor yuvaları
Koordinatlar `kat1_slots.json` dosyasında (kat1_bg @1x piksel, sol üst köşe orijin). Görsel referans: `scenes/kat1_slots`.
- 15 yuva = 5 tip × 3: zemin (1–3), duvar (4–6), tavan (7–9), oyuncak (10–12), pencere (13–15).
- Her yuvada o tipin 3 seçeneğinden biri durur; "Kat dekoru x/15" dolu yuva sayısıdır. Değiştirmede eski öğenin jetonu %100 iade edilir.
- Dekor ölçeği 0,4 (@1x). Pivot: zemin ve oyuncak tabanda (y 0,92), duvar ve pencere ortada, tavan üstte (askı noktası).
- Vida'nın sabit yeri (70, 745), ayak noktası. Üretim hattı sol-üstten sağ-alta çapraz uzanır; yuvalar hattın üstünde değil.
- Alt UI kartı ekranın en alttaki ~95 pt'sini kaplar; o bölgeye yuva konmaz.

## Lisans
Tüm çizimler Minik Fabrika için bu kitte üretildi; üçüncü taraf görsel içermez. Fontlar OFL.
