#!/usr/bin/env python3
"""Müzikli fabrika: makine notaları (marimba benzeri, pentatonik Do majör) ve tamamlanma akoru.
Çıktı: ogg/sfx_note_0..7.ogg, ogg/sfx_melody_done.ogg → Unity Resources/audio. Yeniden üretim: python3 make_notes.py"""
import numpy as np, os, subprocess
from scipy.io import wavfile
SR = 44100
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "Unity", "MinikFabrika", "Assets", "MinikFabrika", "Resources", "audio")
TMP = os.path.join(HERE, "wav"); os.makedirs(TMP, exist_ok=True)
MIDI = [72, 74, 76, 79, 81, 84, 86, 88]  # C5 D5 E5 G5 A5 C6 D6 E6

def mallet(m, d=0.55, vel=1.0):
    f = 440 * 2 ** ((m - 69) / 12); t = np.arange(int(SR * d)) / SR
    body = np.sin(2*np.pi*f*t) * np.exp(-t*7) + 0.35*np.sin(2*np.pi*f*4*t) * np.exp(-t*22) + 0.12*np.sin(2*np.pi*f*10*t)*np.exp(-t*60)
    click = np.random.default_rng(m).uniform(-1, 1, len(t)) * np.exp(-t*400) * 0.15
    x = (body + click) * vel
    x[:40] *= np.linspace(0, 1, 40)
    return x

def write(name, x):
    x = x / (np.max(np.abs(x)) or 1) * 10 ** (-4 / 20)
    w = os.path.join(TMP, name + ".wav"); wavfile.write(w, SR, (x * 32767).astype(np.int16))
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", w, "-c:a", "libvorbis", "-q:a", "5", os.path.join(OUT, name + ".ogg")], check=True)

for i, m in enumerate(MIDI): write(f"sfx_note_{i}", mallet(m))
total = np.zeros(int(SR * 1.6))
for k, m in enumerate([72, 76, 79, 84, 88]):
    n = mallet(m, 1.2, 0.9); i = int(k * 0.09 * SR); total[i:i+len(n)] += n[:len(total)-i]
write("sfx_melody_done", total)
print("notalar hazır")
