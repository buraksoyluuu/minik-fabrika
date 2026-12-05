#!/usr/bin/env python3
"""Vida'nın sesi: ham TTS çıktısını (Chatterbox Multilingual, MIT) çocuksu tona taşır ve oyuna koyar.
Sessizlik kırpılır; Praat "Change gender" (PSOLA) ile perde çocuk aralığına (medyan ~270 Hz) ve formantlar
kısa ses yoluna (×1,17) taşınır — düz perde kaydırmanın "sincap" ve metalik yan etkisi olmaz; seviye eşitlenir.
Kullanım: postprocess.py HAM_KLASÖR  (HAM_KLASÖR/{dil}/{anahtar}.wav) → Resources/voice/{dil}/{anahtar_}.ogg"""
import sys, os, glob, numpy as np, librosa, soundfile as sf, parselmouth
from parselmouth.praat import call
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "Unity", "MinikFabrika", "Assets", "MinikFabrika", "Resources", "voice")
TARGET_F0, FORMANT, RMS_DB = float(os.environ.get("VIDA_F0", 270)), float(os.environ.get("VIDA_FORMANT", 1.17)), -19.0
raw = sys.argv[1]
only = set(sys.argv[2:])

for lang in sorted(os.listdir(raw)):
    files = sorted(glob.glob(os.path.join(raw, lang, "*.wav")))
    if not files: continue
    os.makedirs(os.path.join(OUT, lang), exist_ok=True)
    n = 0
    for f in files:
        key = os.path.basename(f)[:-4]
        if only and key not in only: continue
        y, sr = librosa.load(f, sr=None)
        y, _ = librosa.effects.trim(y, top_db=45)
        snd = parselmouth.Sound(y.astype(np.float64), sampling_frequency=sr)
        y = call(snd, "Change gender", 75, 600, FORMANT, TARGET_F0, 1.15, 1.0).values[0]
        y *= 10 ** (RMS_DB / 20) / (np.sqrt((y ** 2).mean()) + 1e-9)
        pk = np.abs(y).max()
        if pk > 0.89: y *= 0.89 / pk
        k = int(sr * 0.01); y[:k] *= np.linspace(0, 1, k); y[-k:] *= np.linspace(1, 0, k)
        y = np.concatenate([np.zeros(int(sr * 0.03)), y, np.zeros(int(sr * 0.05))])
        sf.write(os.path.join(OUT, lang, key.replace(".", "_") + ".ogg"), y, sr, format="OGG", subtype="VORBIS")
        n += 1
    print(f"{lang}: {n} dosya → medyan {TARGET_F0:.0f} Hz, formant ×{FORMANT}")
