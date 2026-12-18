"""Ham Gemini çıktısını oyuna koyar (perde/formant değişikliği YOK): sessizlik kırpma, seviye eşitleme, yumuşak giriş/çıkış.
post.py HAM_KLASÖR → Resources/voice/{dil}/{anahtar_}.ogg"""
import sys, os, glob, numpy as np, librosa, soundfile as sf
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "..", "Unity", "MinikFabrika", "Assets", "MinikFabrika", "Resources", "voice")
RMS_DB = -19.0
raw = sys.argv[1]
for lang in sorted(os.listdir(raw)):
    files = sorted(glob.glob(os.path.join(raw, lang, "*.wav")))
    os.makedirs(os.path.join(OUT, lang), exist_ok=True)
    for f in files:
        key = os.path.basename(f)[:-4]
        y, sr = librosa.load(f, sr=None)
        y, _ = librosa.effects.trim(y, top_db=45)
        y = y * (10 ** (RMS_DB / 20) / (np.sqrt((y ** 2).mean()) + 1e-9))
        pk = np.abs(y).max()
        if pk > 0.89: y *= 0.89 / pk
        k = int(sr * 0.01); y[:k] *= np.linspace(0, 1, k); y[-k:] *= np.linspace(1, 0, k)
        y = np.concatenate([np.zeros(int(sr * 0.03)), y, np.zeros(int(sr * 0.05))])
        sf.write(os.path.join(OUT, lang, key.replace(".", "_") + ".ogg"), y, sr, format="OGG", subtype="VORBIS")
    print(f"{lang}: {len(files)} dosya")
