#!/usr/bin/env python3
"""Efekt seviyelerini eşitler: her efekt hedef RMS'e çekilir (bilerek hafif olanlar kendi hedefinde), tepe 0.7'yi
geçmez, başa/sona 3 ms geçiş eklenir (tık sesi olmasın). Müziğe dokunmaz."""
import glob, os, numpy as np, soundfile as sf
HERE = os.path.dirname(os.path.abspath(__file__))
DIR = os.path.join(HERE, "..", "..", "Unity", "MinikFabrika", "Assets", "MinikFabrika", "Resources", "audio")
TARGET = -18.0
SOFT = {"sfx_tick_belt": -30.0, "sfx_joiner_wait": -22.0, "sfx_hint_blink": -20.0, "sfx_ui_tap": -19.0, "sfx_ui_back": -19.0,
        "sfx_piece_pick": -18.5, "sfx_piece_place": -16.5, "sfx_success": -16.5, "sfx_vida_talk": -19.0}
for f in sorted(glob.glob(os.path.join(DIR, "sfx_*.ogg"))):
    name = os.path.basename(f)[:-4]
    x, sr = sf.read(f)
    if x.ndim > 1: x = x.mean(1)
    rms = 20 * np.log10(np.sqrt((x ** 2).mean()) + 1e-9)
    g = 10 ** ((SOFT.get(name, TARGET) - rms) / 20)
    y = x * g
    pk = np.abs(y).max()
    if pk > 0.7: y *= 0.7 / pk
    n = int(sr * 0.003)
    y[:n] *= np.linspace(0, 1, n); y[-n:] *= np.linspace(1, 0, n)
    sf.write(f, y, sr, format="OGG", subtype="VORBIS")
    print(f"{name:22s} {rms:6.1f} → {20*np.log10(np.sqrt((y**2).mean())+1e-9):6.1f} dB")
