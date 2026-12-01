# Ses ve müzik – v1.0

Tüm sesler `make_audio.py` ile sentezlendi: örnek kullanılmadı, telif ya da lisans yükü yok. `ogg/` oyuna girer (Vorbis q5, 1,1 MB toplam), `wav/` kaynak arşividir. Bir sesi beğenmezsen script'teki parametreyi değiştirip yeniden üretmek yeterli.

**Durum:** Sesler dosya düzeyinde kontrol edildi (süre, tepe seviye, bozulma yok), ama henüz kulakla dinlenip onaylanmadı. İlk build'de Burak dinleyip onay verecek; ayar gerekirse aynı script'le değiştirilecek.

## Ses kanalları (Unity AudioMixer)
| Kanal | Varsayılan seviye | Not |
|---|---|---|
| Music | −10 dB | Ayarlar > Müzik ile kapanır |
| SFX | −4 dB | Ayarlar > Ses efektleri ile kapanır |
| Voice (cihaz metin okuma) | 0 dB | Okurken Music −8 dB'e iner (0,2 sn), sonra döner |
| UI | −6 dB | SFX anahtarına bağlı |

- Sistem sessiz modu (iOS mute switch) açıkken müzik ve efekt çalmaz. Audio session: `ambient` (başka uygulamanın müziğini kesmez).
- Aynı efekt 60 ms içinde ikinci kez tetiklenirse çalınmaz (spam koruması). `tick_belt` en fazla 1 ses aynı anda.

## Müzik
| Dosya | Nerede | Kural |
|---|---|---|
| `music_fabrika_loop` | Fabrika katı, Raf, Dekor, Atölye ana | Sonsuz döngü (36,9 sn) |
| `music_planlama_loop` | Planlama, Çalıştır, Atölye Kur/Çöz | Sonsuz döngü (45,7 sn). Ekran geçişinde 0,6 sn çapraz geçiş |
| `music_paydos` | Paydos ekranı | Bir kez çalar, sonra sessizlik |

Sonuç ekranında müzik −12 dB'e iner, `success` ve yıldız sesleri öne çıkar; ekran kapanınca 0,5 sn'de geri döner.

## Efekt eşlemesi (olay → dosya)
| Olay | Ses | Dokunsal geri bildirim |
|---|---|---|
| Herhangi bir buton | sfx_ui_tap | hafif |
| Geri / kapat | sfx_ui_back | – |
| Kart/panel açılır | sfx_ui_open | – |
| Kilitli öğe | sfx_ui_locked | hafif ×2 |
| Ebeveyn kapısı doğru / yanlış | sfx_gate_ok / sfx_gate_wrong | – / hata |
| Tepsiden parça al | sfx_piece_pick | hafif |
| Parça bırak | sfx_piece_place | orta |
| Parça döndür | sfx_piece_rotate | hafif |
| Parça tepsiye / sil | sfx_piece_return | – |
| Geri al | sfx_undo | hafif |
| Temizle | sfx_clear_board | orta |
| Başlat | sfx_run_start | orta |
| Bant tiki (çalışırken) | sfx_tick_belt | – |
| Kaynak parça verdi | sfx_source_emit | – |
| Kesici / Boyacı / Ayırıcı | sfx_cutter / sfx_painter / sfx_splitter | – |
| Birleştirici bekliyor / birleştirdi | sfx_joiner_wait / sfx_joiner | – / orta |
| Pakete doğru parça | sfx_box_in | orta |
| Hata anı (her tip) | sfx_fail_soft | yumuşak ×1 (hata titreşimi değil) |
| İpucu karesi | sfx_hint_blink (3 kez, 0,5 sn arayla) | – |
| Sipariş hazır | sfx_success | başarı |
| Yıldız 1/2/3 | sfx_star_1/2/3 (0,35 sn arayla) | hafif her biri |
| Jeton sayacı | sfx_coins | – |
| Oyuncak rafa | sfx_toy_to_shelf | – |
| YENİ rozeti, yeni makine | sfx_new_item | – |
| Set tamamlandı, kostüm | sfx_set_complete | başarı |
| Nadir renk | sfx_rare | başarı |
| Dekor yerleşti | sfx_decor_place | orta |
| Vida balonu açılır | sfx_vida_talk (metin okuma kapalıyken) | – |
| Paydos | sfx_vida_yawn, sonra music_paydos | – |
| Atölye kodu oluştu | sfx_code_made | başarı |
| Kulüp açıldı | sfx_purchase_ok | başarı |

Dokunsal: iOS UIImpactFeedbackGenerator (hafif = light, orta = medium, başarı/hata = UINotificationFeedbackGenerator). Android: HapticFeedbackConstants (hafif = CLOCK_TICK, orta = CONFIRM, hata = REJECT). Ayarlarda ayrı bir anahtar yok; cihazın sistem ayarına uyar.

## Ses tasarımı kuralları
- Hiçbir ses korkutucu değil: hata sesi düşen iki yumuşak ton. Alarm, siren, sert buzzer yok.
- Tüm ödül sesleri C majör pentatonikte; müzikle uyumlu.
- Tepe seviye en fazla −3 dBFS; çocuk kulaklığı için ani yüksek ses yok.
