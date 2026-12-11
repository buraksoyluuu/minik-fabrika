#!/usr/bin/env python3
"""Minik Fabrika ses seti: tüm efektler ve müzik döngüleri sentezle üretilir (örnek/telif yok).
Çıktı: wav (kaynak, 44.1 kHz 16-bit mono) + ogg (oyun, Vorbis q5). Yeniden üretim: python3 make_audio.py"""
import numpy as np, os, subprocess, json
from scipy.io import wavfile
from scipy.signal import butter, lfilter

SR = 44100
HERE = os.path.dirname(os.path.abspath(__file__))
WAV = os.path.join(HERE, "wav"); OGG = os.path.join(HERE, "ogg")
os.makedirs(WAV, exist_ok=True); os.makedirs(OGG, exist_ok=True)
rng = np.random.default_rng(7)

def t(d): return np.arange(int(SR * d)) / SR
def env(n, a=0.005, d=0.1, s=0.0, r=0.05, hold=0.0):
    A, D, H, R = int(a * SR), int(d * SR), int(hold * SR), int(r * SR)
    e = np.concatenate([np.linspace(0, 1, max(A, 1)), np.linspace(1, s, max(D, 1)), np.full(H, s), np.linspace(s, 0, max(R, 1))])
    if len(e) < n: e = np.concatenate([e, np.zeros(n - len(e))])
    return e[:n]
def lp(x, f):
    b, a = butter(2, f / (SR / 2), "low"); return lfilter(b, a, x)
def hp(x, f):
    b, a = butter(2, f / (SR / 2), "high"); return lfilter(b, a, x)
def sine(f, d, ph=0): return np.sin(2 * np.pi * np.cumsum(np.full(int(SR * d), f) if np.isscalar(f) else f) / SR + ph)
def tri(f, d):
    p = np.cumsum(np.full(int(SR * d), f) if np.isscalar(f) else f) / SR
    return 2 * np.abs(2 * (p - np.floor(p + 0.5))) - 1
def sq(f, d, duty=0.5):
    p = np.cumsum(np.full(int(SR * d), f) if np.isscalar(f) else f) / SR
    return np.where((p % 1) < duty, 1.0, -1.0)
def noise(d): return rng.uniform(-1, 1, int(SR * d))
def note(m): return 440 * 2 ** ((m - 69) / 12)
def mix(*xs):
    n = max(len(x) for x in xs); out = np.zeros(n)
    for x in xs: out[:len(x)] += x
    return out
def at(x, sec, total):
    out = np.zeros(int(SR * total)); i = int(sec * SR); out[i:i + len(x)] += x[:len(out) - i]; return out
def norm(x, peak_db=-3.0):
    p = np.max(np.abs(x)) or 1; return x / p * 10 ** (peak_db / 20)
def fade(x, ms=4):
    n = int(SR * ms / 1000); x = x.copy(); x[:n] *= np.linspace(0, 1, n); x[-n:] *= np.linspace(1, 0, n); return x

def pluck(m, d=0.25, vol=1.0, bright=4000):
    f = note(m); x = tri(f, d) * 0.6 + sine(2 * f, d) * 0.25
    return lp(x * env(len(x), 0.002, d * 0.9, 0, 0.02), bright) * vol
def bell(m, d=0.6, vol=1.0):
    f = note(m); x = sine(f, d) + 0.4 * sine(2.76 * f, d) + 0.2 * sine(5.4 * f, d)
    return x * env(len(x), 0.002, d, 0, 0.01) * vol

SFX = {}
def sfx(name, x, peak=-3.0, desc=""):
    SFX[name] = (fade(norm(x, peak)), desc)

# --- UI ---
sfx("ui_tap", hp(sine(np.linspace(1400, 900, int(SR * 0.05)), 0.05) * env(int(SR * 0.05), 0.001, 0.045), 300), -8, "Genel dokunma")
sfx("ui_back", sine(np.linspace(700, 450, int(SR * 0.08)), 0.08) * env(int(SR * 0.08), 0.002, 0.07), -9, "Geri / kapat")
sfx("ui_open", mix(pluck(72, 0.12), at(pluck(76, 0.15), 0.06, 0.25)), -8, "Panel/kart açılır")
sfx("ui_locked", lp(sq(np.linspace(180, 140, int(SR * 0.18)), 0.18, 0.3) * env(int(SR * 0.18), 0.002, 0.16), 1200), -10, "Kilitli öğeye dokunma")
sfx("gate_ok", mix(bell(76, 0.3, .7), at(bell(83, 0.4, .7), 0.08, 0.5)), -8, "Ebeveyn kapısı açıldı")
sfx("gate_wrong", lp(mix(sq(220, 0.12, .3) * env(int(SR * .12), .002, .1), at(sq(185, 0.16, .3) * env(int(SR * .16), .002, .14), 0.1, 0.3)), 1500), -10, "Ebeveyn kapısı yanlış")
# --- planlama ---
def thunk(f0, d=0.09):
    x = sine(np.linspace(f0, f0 * 0.55, int(SR * d)), d) * env(int(SR * d), 0.001, d * 0.9)
    return x + lp(noise(d), 2500) * env(int(SR * d), 0.001, 0.02) * 0.35
sfx("piece_pick", mix(thunk(520, 0.06)), -7, "Tepsiden parça alındı")
sfx("piece_place", thunk(300, 0.1), -5, "Parça hücreye kondu")
sfx("piece_rotate", mix(hp(noise(0.03), 3000) * env(int(SR * .03), .001, .028) * .6, at(thunk(620, 0.05), 0.02, 0.08)), -7, "Parça döndü (90°)")
sfx("piece_return", sine(np.linspace(500, 800, int(SR * 0.09)), 0.09) * env(int(SR * .09), .002, .085), -9, "Parça tepsiye döndü / silindi")
sfx("undo", mix(sine(np.linspace(800, 500, int(SR * .1)), .1) * env(int(SR * .1), .002, .09), at(thunk(400, .06), .05, .15)), -8, "Geri al")
sfx("clear_board", mix(*[at(thunk(500 - i * 60, .06), i * 0.05, 0.4) for i in range(5)]), -6, "Temizle (basılı tutma bitti)")
# --- çalıştırma ---
lever = mix(lp(noise(0.12), 1800) * env(int(SR * .12), .005, .1) * .5, at(thunk(180, .14), .08, .3), at(bell(79, .25, .6), .12, .4))
sfx("run_start", lever, -4, "Başlat kolu çekildi")
sfx("tick_belt", lp(noise(0.03), 900) * env(int(SR * .03), .001, .028), -20, "Her tikte bant sesi (döngü; çok kısık)")
sfx("source_emit", mix(thunk(260, .08), at(pluck(67, .1, .5), .02, .15)), -9, "Kaynak parça verdi")
saw = sq(np.linspace(900, 1300, int(SR * .22)), .22, .5) * (0.5 + 0.5 * np.sin(2 * np.pi * 40 * t(.22)))
sfx("cutter", lp(saw * env(int(SR * .22), .005, .2), 3500), -7, "Kesici çalıştı")
splash = lp(noise(.25), 1800) * env(int(SR * .25), .01, .22) + sine(np.linspace(300, 600, int(SR * .25)), .25) * env(int(SR * .25), .01, .22) * .4
sfx("painter", splash, -7, "Boyacı çalıştı")
sfx("joiner_wait", mix(bell(81, .12, .5), at(bell(81, .12, .4), .18, .35)), -12, "Birleştirici eşini bekliyor")
sfx("joiner", mix(thunk(220, .1), at(thunk(330, .1), .07, .3), at(bell(84, .3, .7), .14, .5)), -5, "Birleştirici oyuncak yaptı")
sfx("splitter", mix(pluck(74, .08), at(pluck(79, .1), .05, .2)), -9, "Ayırıcı yön verdi")
sfx("box_in", mix(thunk(200, .12), at(bell(88, .25, .5), .05, .35)), -5, "Pakete doğru parça girdi")
# --- sonuçlar ---
def arp(ms, step=0.09, d=0.3, v=1.0, inst=pluck):
    total = step * len(ms) + d
    return mix(*[at(inst(m, d, v), i * step, total) for i, m in enumerate(ms)])
sfx("fail_soft", lp(mix(sine(np.linspace(500, 380, int(SR * .25)), .25) * env(int(SR * .25), .005, .24), at(sine(np.linspace(420, 300, int(SR * .3)), .3) * env(int(SR * .3), .005, .29), .2, .55)), 2000), -8, "Hata anı: yumuşak, korkutmayan 'hıı-ıh'")
sfx("hint_blink", bell(86, .2, .6), -12, "İpucu karesi yanıp söner (3 kez çalınır)")
sfx("success", arp([72, 76, 79, 84], 0.1, 0.45), -3, "Sipariş hazır")
sfx("star_1", bell(79, .5), -5, "1. yıldız damgası")
sfx("star_2", bell(83, .5), -5, "2. yıldız damgası")
sfx("star_3", mix(bell(86, .7), at(bell(91, .6, .6), .08, .8)), -4, "3. yıldız damgası")
sfx("coins", mix(*[at(bell(91 + (i % 2) * 3, .12, .5), i * 0.045, 0.5) for i in range(8)]), -8, "Jeton sayacı")
sfx("toy_to_shelf", mix(sine(np.linspace(600, 1200, int(SR * .3)), .3) * env(int(SR * .3), .01, .28) * .5, at(thunk(250, .1), .28, .45)), -7, "Oyuncak rafa uçtu")
sfx("new_item", arp([79, 83, 86, 91], 0.07, 0.4, 1.0, bell), -5, "YENİ rozeti / yeni makine")
sfx("set_complete", mix(arp([72, 76, 79, 84, 88], 0.09, 0.5), at(arp([84, 88, 91, 96], 0.09, 0.6, .8, bell), .5, 1.6)), -3, "Set tamamlandı / kostüm")
sfx("rare", mix(*[at(bell(96 - i, .5, .5), i * 0.05, 1.2) for i in range(0, 12, 2)]), -6, "Nadir renk")
sfx("decor_place", mix(thunk(240, .12), at(arp([76, 79, 84], 0.06, 0.3, .7, bell), .08, .5)), -5, "Dekor yerleşti")
sfx("vida_talk", mix(*[at(sq(note(m), .05, .25) * env(int(SR * .05), .002, .045) * .5, i * 0.06, 0.4) for i, m in enumerate([76, 79, 74, 81, 77])]), -12, "Vida balonu açılırken (metin yerine değil, eşlik)")
sfx("vida_yawn", lp(sine(np.linspace(500, 250, int(SR * .7)), .7) * env(int(SR * .7), .1, .6), 1500), -9, "Paydos: Vida esner")
sfx("code_made", arp([84, 79, 88], 0.08, 0.35, .9, bell), -6, "Atölye kodu oluştu")
sfx("purchase_ok", arp([72, 79, 84, 88, 91], 0.07, 0.5, .9, bell), -5, "Kulüp açıldı")

for name, (x, desc) in SFX.items():
    p = os.path.join(WAV, f"sfx_{name}.wav")
    wavfile.write(p, SR, (x * 32767).astype(np.int16))

# --- müzik ---
def drum_kick(): return sine(np.linspace(120, 45, int(SR * .18)), .18) * env(int(SR * .18), .001, .17)
def drum_snap(): return hp(noise(.08), 1800) * env(int(SR * .08), .001, .07) * .35
def hat(): return hp(noise(.03), 6000) * env(int(SR * .03), .001, .028) * .15

def song(bpm, bars, chords, melody, out, lead_bright=3500, drums=True, swing=0.0):
    beat = 60 / bpm; total = bars * 4 * beat
    buf = np.zeros(int(SR * total) + SR)
    def put(x, sec):
        i = int(sec * SR); buf[i:i + len(x)] += x[:len(buf) - i]
    for b in range(bars):
        root = chords[b % len(chords)]
        for k in range(4):  # bas
            put(lp(tri(note(root - 24 + (7 if k == 2 else 0)), beat * .9) * env(int(SR * beat * .9), .005, beat * .8, .2, .05), 600) * .55, (b * 4 + k) * beat)
        for k in range(8):  # akor arpej (yumuşak)
            m = root + [0, 4, 7, 12, 7, 4, 0, 7][k] + (0 if root % 12 in (0, 5, 7) else 0)
            put(pluck(m, beat * .5, .22, 2200), (b * 4 + k * .5 + (swing if k % 2 else 0)) * beat)
        if drums:
            put(drum_kick() * .7, (b * 4) * beat); put(drum_kick() * .5, (b * 4 + 2) * beat)
            put(drum_snap(), (b * 4 + 1) * beat); put(drum_snap(), (b * 4 + 3) * beat)
            for k in range(8): put(hat(), (b * 4 + k * .5) * beat)
    pos = 0.0
    for m, d in melody:
        if m is not None:
            put(lp((tri(note(m), d * beat) * .5 + sine(note(m) * 2, d * beat) * .2) * env(int(SR * d * beat), .005, d * beat * .8, .3, .05), lead_bright) * .55, pos * beat)
        pos += d
    buf = buf[:int(SR * total)]
    # döngü dikişi: kuyruğu başa ekle
    tail = int(SR * beat)
    buf = norm(buf, -6)
    wavfile.write(os.path.join(WAV, out), SR, (buf * 32767).astype(np.int16))
    return total

C, F, G, Am, Dm, Em = 60, 65, 67, 57, 62, 64
# Fabrika (ana ekran): neşeli, 104 bpm, 16 ölçü, C majör pentatonik
mel_f = [(72, 1), (74, 1), (76, 1), (79, 1), (76, 2), (74, 2), (72, 1), (74, .5), (76, .5), (74, 2), (None, 2),
         (76, 1), (79, 1), (81, 1), (79, 1), (76, 2), (74, 2), (72, 1), (69, 1), (72, 2), (None, 4),
         (79, 1), (81, 1), (79, 1), (76, 1), (74, 2), (76, 2), (79, 1), (76, .5), (74, .5), (72, 2), (None, 2),
         (74, 1), (76, 1), (79, 1), (81, 1), (84, 2), (81, 2), (79, 1), (76, 1), (72, 2), (None, 4)]
len_f = song(104, 16, [C, F, G, C, Am, F, G, G], mel_f, "music_fabrika_loop.wav")
# Planlama: sakin, düşünmeye alan, 84 bpm, davulsuz, 16 ölçü
mel_p = [(76, 2), (74, 2), (72, 4), (None, 4), (79, 2), (76, 2), (74, 4), (None, 4),
         (72, 2), (74, 2), (76, 4), (None, 4), (74, 2), (72, 2), (67, 4), (None, 4)]
len_p = song(84, 16, [C, Am, F, G], mel_p, "music_planlama_loop.wav", 2500, drums=False)
# Oyun odası: kıpır kıpır, 118 bpm, salınımlı, F majör (fabrikadan ayrı his)
mel_o = [(77, .5), (81, .5), (84, 1), (81, .5), (79, .5), (77, 1), (None, 1), (79, .5), (81, .5), (82, 1), (81, 1), (79, 1), (None, 1),
         (77, .5), (81, .5), (84, 1), (86, .5), (84, .5), (81, 1), (None, 1), (79, .5), (77, .5), (79, 1), (77, 2), (None, 1),
         (84, .5), (86, .5), (84, .5), (81, .5), (79, 1), (81, 1), (77, 1), (None, 1), (82, .5), (81, .5), (79, .5), (77, .5), (79, 2), (None, 2),
         (77, .5), (79, .5), (81, .5), (84, .5), (86, 1), (84, 1), (81, 1), (79, 1), (77, 2), (None, 2)]
len_o = song(118, 16, [F, 65 + 5, C + 12, F, Dm, 65 + 5, C + 12, C + 12], mel_o, "music_oyun_loop.wav", 3800, swing=0.08)
# Paydos: çok kısa ninni 8 ölçü, 70 bpm
mel_z = [(76, 2), (72, 2), (74, 4), (72, 2), (67, 2), (72, 4), (None, 16)]
len_z = song(70, 8, [C, F, C, G], mel_z, "music_paydos.wav", 1800, drums=False)

# ogg
for f in sorted(os.listdir(WAV)):
    subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-i", os.path.join(WAV, f), "-c:a", "libvorbis", "-q:a", "5", os.path.join(OGG, f[:-4] + ".ogg")], check=True)

manifest = {"sfx": {f"sfx_{k}": d for k, (x, d) in SFX.items()},
            "music": {"music_fabrika_loop": f"Ana ekran (fabrika katı), sonsuz döngü, 104 bpm, {len_f:.1f} sn",
                      "music_planlama_loop": f"Planlama ve çalıştırma, sakin, davulsuz, 84 bpm, {len_p:.1f} sn",
                      "music_oyun_loop": f"Oyun odası, kıpır kıpır, 118 bpm, {len_o:.1f} sn",
                      "music_paydos": f"Paydos ekranı, ninni, bir kez çalar, {len_z:.1f} sn"}}
json.dump(manifest, open(os.path.join(HERE, "audio_manifest.json"), "w"), ensure_ascii=False, indent=1)
print(len(SFX), "efekt, 4 müzik")
