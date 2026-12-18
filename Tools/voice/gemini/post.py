"""Ham Gemini çıktısını oyuna koyar (perde/formant değişikliği YOK): sessizlik kırpma, seviye eşitleme, yumuşak giriş/çıkış.
post.py HAM_KLASÖR → Resources/voice/{dil}/{anahtar_}.ogg"""
import sys, os, glob, subprocess, tempfile, numpy as np, librosa, soundfile as sf
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "..", "Unity", "MinikFabrika", "Assets", "MinikFabrika", "Resources", "voice")
RMS_DB = -19.0
PITCH, FORM = float(os.environ.get("VIDA_PITCH_ST", "0")), float(os.environ.get("VIDA_FORMANT_ST", "0"))
def young(f):
    """Rubber Band R3: önce perde+formant birlikte (FORM yarım ton), sonra formant korunarak kalan perde (PITCH-FORM)."""
    if not PITCH: return f
    a, b = tempfile.mktemp(suffix=".wav"), tempfile.mktemp(suffix=".wav")
    subprocess.run(["rubberband", "-3", "-q", "-p", str(FORM), f, a], check=True, capture_output=True)
    subprocess.run(["rubberband", "-3", "-q", "--formant", "-p", str(PITCH - FORM), a, b], check=True, capture_output=True)
    os.remove(a); return b
raw = sys.argv[1]
for lang in sorted(os.listdir(raw)):
    files = sorted(glob.glob(os.path.join(raw, lang, "*.wav")))
    os.makedirs(os.path.join(OUT, lang), exist_ok=True)
    for f in files:
        key = os.path.basename(f)[:-4]
        g = young(f); y, sr = librosa.load(g, sr=None)
        if g != f: os.remove(g)
        y, _ = librosa.effects.trim(y, top_db=45)
        y = y * (10 ** (RMS_DB / 20) / (np.sqrt((y ** 2).mean()) + 1e-9))
        pk = np.abs(y).max()
        if pk > 0.89: y *= 0.89 / pk
        k = int(sr * 0.01); y[:k] *= np.linspace(0, 1, k); y[-k:] *= np.linspace(1, 0, k)
        y = np.concatenate([np.zeros(int(sr * 0.03)), y, np.zeros(int(sr * 0.05))])
        sf.write(os.path.join(OUT, lang, key.replace(".", "_") + ".ogg"), y, sr, format="OGG", subtype="VORBIS")
    print(f"{lang}: {len(files)} dosya")
