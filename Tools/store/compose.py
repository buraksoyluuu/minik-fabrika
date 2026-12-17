"""Mağaza ekran görüntüleri: ham oyun görüntüsünün üstüne başlık koyar, 5 dilde App Store ve Play boyutlarında üretir.

Girdi : docs/store/raw/<dil>/<n>_<ad>.png   (emülatör görüntüsü, 1080×2340)
Çıktı : fastlane/screenshots/<asc-dili>/<n>_<ad>.png   (1290×2796, iPhone 6,7")
        docs/store/play/<dil>/phone/<n>_<ad>.png       (1080×1920, Play 9:16)
Kullanım: python Tools/store/compose.py [dil ...]
"""
import glob, os, sys
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
FONTS = os.path.join(ROOT, "Unity", "MinikFabrika", "Assets", "MinikFabrika", "Resources", "fonts")
ASC = {"en": ["en-US"], "tr": ["tr"], "es": ["es-ES", "es-MX"], "de": ["de-DE"], "ar": ["ar-SA"]}

# ekran → (arka plan üst, alt), başlıklar
SCREENS = {
    "1_kasaba":  (("#FFE9B8", "#FFD27A"), dict(tr="Kendi oyuncak kasabanı kur", en="Build your own toy town", es="Construye tu pueblo de juguetes", de="Bau deine eigene Spielzeugstadt", ar="ابنِ بلدة ألعابك")),
    "2_atolye":  (("#C9F1E7", "#7FDCC8"), dict(tr="Oyuncağını kendin tasarla", en="Design your very own toys", es="Diseña tus propios juguetes", de="Entwirf dein eigenes Spielzeug", ar="صمّم ألعابك بنفسك")),
    "3_dukkan":  (("#FFD9CF", "#FF9E8A"), dict(tr="Kes, boya, müşteriye teslim et", en="Cut, paint and serve customers", es="Corta, pinta y atiende clientes", de="Schneiden, malen, Kunden bedienen", ar="قُصّ ولوّن وسلّم للزبائن")),
    "4_bulmaca": (("#D6E6FF", "#9CC2FF"), dict(tr="Fabrika bulmacalarını çöz", en="Solve factory puzzles", es="Resuelve puzles de fábrica", de="Löse knifflige Fabrik-Rätsel", ar="حُلّ ألغاز المصنع")),
    "5_vitrin":  (("#EADCFF", "#C3A6FF"), dict(tr="En sevdiklerini vitrine koy", en="Show off your favorites", es="Luce tus favoritos en la vitrina", de="Zeig deine Lieblinge in der Vitrine", ar="اعرض ألعابك المفضلة")),
    "6_rozet":   (("#FFE9B8", "#FFC978"), dict(tr="24 rozeti topla", en="Collect 24 badges", es="Consigue las 24 medallas", de="Sammle alle 24 Abzeichen", ar="اجمع 24 وسامًا")),
    "7_oyun":    (("#D6F0FF", "#9AD4F5"), dict(tr="Oyun odasında sepete at", en="Shoot hoops with your toys", es="Encesta en la sala de juegos", de="Triff den Korb im Spielzimmer", ar="العب بألعابك في غرفة الألعاب")),
    "8_ebeveyn": (("#C9F1E7", "#8FD9CB"), dict(tr="Ebeveyne haftalık özet", en="Weekly summary for parents", es="Resumen semanal para padres", de="Wochenübersicht für Eltern", ar="ملخص أسبوعي للوالدين")),
}
INK = "#3A2A1E"


def hexrgb(h): return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))


def gradient(w, h, top, bot):
    g = Image.new("RGB", (1, h)); a, b = hexrgb(top), hexrgb(bot)
    for y in range(h):
        t = y / (h - 1); g.putpixel((0, y), tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3)))
    return g.resize((w, h))


def fit_text(dr, text, font_path, max_w, max_h, start, lang):
    """Başlığı en çok 2 satıra, verilen alana sığan en büyük puntoyla yerleştir: (satırlar, font)."""
    kw = dict(direction="rtl", language="ar") if lang == "ar" else {}
    words = text.split(" ")
    for size in range(start, 30, -4):
        f = ImageFont.truetype(font_path, size)
        cands = [[text]] + [[" ".join(words[:i]), " ".join(words[i:])] for i in range(1, len(words))]
        best = None
        for lines in cands:
            ws = [dr.textbbox((0, 0), l, font=f, **kw)[2] for l in lines]
            if max(ws) > max_w or len(lines) * size * 1.18 > max_h: continue
            score = (len(lines), max(ws) - min(ws))   # tek satır önce; iki satırda dengeli olan
            if best is None or score < best[0]: best = (score, lines)
        if best: return best[1], f, kw
    return [text], ImageFont.truetype(font_path, 32), kw


def compose(raw, title, colors, w, h, lang):
    img = gradient(w, h, *colors).convert("RGBA")
    dr = ImageDraw.Draw(img)
    font = os.path.join(FONTS, "MF-ArabicBlack.ttf" if lang == "ar" else "MF-Display.ttf")
    top = int(h * 0.035); band = int(h * 0.150)
    lines, f, kw = fit_text(dr, title, font, int(w * 0.88), band, int(w * 0.088), lang)
    lh = int(f.size * 1.16); y = top + (band - lh * len(lines)) // 2
    for l in lines:
        bb = dr.textbbox((0, 0), l, font=f, **kw)
        dr.text(((w - bb[2]) // 2, y), l, font=f, fill=INK, **kw); y += lh
    # oyun görüntüsü: yuvarlak köşeli, gölgeli, alttan taşar
    shot = Image.open(raw).convert("RGB")
    y0 = top + band + int(h * 0.02)
    sw = min(int(w * 0.80), int((h - y0 - int(h * 0.016)) * shot.width / shot.height))   # ekranın tamamı görünsün
    sh = int(shot.height * sw / shot.width)
    shot = shot.resize((sw, sh), Image.LANCZOS)
    r = int(sw * 0.075)
    mask = Image.new("L", (sw, sh), 0); ImageDraw.Draw(mask).rounded_rectangle((0, 0, sw, sh), r, fill=255)
    x0 = (w - sw) // 2
    sha = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(sha).rounded_rectangle((x0 - 6, y0 + 18, x0 + sw + 6, y0 + sh + 30), r, fill=(58, 42, 30, 90))
    img = Image.alpha_composite(img, sha.filter(ImageFilter.GaussianBlur(26)))
    frame = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(frame).rounded_rectangle((x0 - 14, y0 - 14, x0 + sw + 14, y0 + sh + 14), r + 12, fill=(255, 255, 255, 255))
    img = Image.alpha_composite(img, frame)
    img.paste(shot, (x0, y0), mask)
    return img.convert("RGB")


def main():
    langs = sys.argv[1:] or ["tr", "en", "es", "de", "ar"]
    n = 0
    for lang in langs:
        for raw in sorted(glob.glob(os.path.join(ROOT, "docs", "store", "raw", lang, "*.png"))):
            name = os.path.basename(raw)[:-4]
            if name not in SCREENS: continue
            colors, titles = SCREENS[name]
            for loc in ASC[lang]:
                d = os.path.join(ROOT, "fastlane", "screenshots", loc); os.makedirs(d, exist_ok=True)
                compose(raw, titles[lang], colors, 1290, 2796, lang).save(os.path.join(d, name + ".png"))
            d = os.path.join(ROOT, "docs", "store", "play", lang, "phone"); os.makedirs(d, exist_ok=True)
            compose(raw, titles[lang], colors, 1080, 1920, lang).save(os.path.join(d, name + ".png"))
            n += 1
    print(n, "ekran üretildi")


if __name__ == "__main__":
    main()
