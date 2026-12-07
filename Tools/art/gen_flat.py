"""Üstten (kuşbakışı) tahta karoları: kare hücre, büyük dokunma alanı. Çıktı: Resources/art/flat/*.png (256×256)."""
import math, os
from PIL import Image, ImageDraw
OUT = os.path.join(os.path.dirname(__file__), '../../Unity/MinikFabrika/Assets/MinikFabrika/Resources/art/flat')
S = 4; N = 256 * S
INK = (58, 42, 30, 255)
FLOOR = (246, 233, 208, 255); FLOOR_EDGE = (222, 200, 162, 255)
BELT = (92, 106, 130, 255); BELT_IN = (128, 142, 166, 255); ROLL = (104, 118, 142, 255)
ARROW = (255, 204, 51, 255)

def new(): return Image.new('RGBA', (N, N), (0, 0, 0, 0))
def save(im, name): im.resize((256, 256), Image.LANCZOS).save(os.path.join(OUT, name + '.png'))
def P(x, y): return (x * S, y * S)

def floor():
    im = new(); d = ImageDraw.Draw(im)
    d.rounded_rectangle([*P(6, 6), *P(250, 250)], radius=26 * S, fill=FLOOR, outline=FLOOR_EDGE, width=6 * S)
    save(im, 'floor')

def belt_straight(horiz):
    im = new(); d = ImageDraw.Draw(im)
    if horiz: box = [*P(0, 44), *P(256, 212)]
    else: box = [*P(44, 0), *P(212, 256)]
    d.rectangle(box, fill=BELT)
    inner = [box[0] + 14 * S, box[1] + 14 * S, box[2] - 14 * S, box[3] - 14 * S] if False else None
    if horiz:
        d.rectangle([*P(0, 58), *P(256, 198)], fill=BELT_IN)
        for x in range(10, 256, 32): d.line([*P(x, 58), *P(x, 198)], fill=ROLL, width=6 * S)
        d.line([*P(0, 44), *P(256, 44)], fill=INK, width=8 * S); d.line([*P(0, 212), *P(256, 212)], fill=INK, width=8 * S)
    else:
        d.rectangle([*P(58, 0), *P(198, 256)], fill=BELT_IN)
        for y in range(10, 256, 32): d.line([*P(58, y), *P(198, y)], fill=ROLL, width=6 * S)
        d.line([*P(44, 0), *P(44, 256)], fill=INK, width=8 * S); d.line([*P(212, 0), *P(212, 256)], fill=INK, width=8 * S)
    save(im, 'belt_EW' if horiz else 'belt_NS')

# köşe: iki kenarı birleştiren çeyrek halka; merkez, iki kenarın kesiştiği köşede
CORNER_CENTER = {'NE': (256, 0), 'ES': (256, 256), 'SW': (0, 256), 'WN': (0, 0)}
def corner(key):
    im = new(); d = ImageDraw.Draw(im)
    cx, cy = CORNER_CENTER[key]
    def ring(r0, r1, col):
        d.ellipse([*P(cx - r1, cy - r1), *P(cx + r1, cy + r1)], fill=col)
        d.ellipse([*P(cx - r0, cy - r0), *P(cx + r0, cy + r0)], fill=(0, 0, 0, 0))
    ring(44, 212, BELT); ring(58, 198, BELT_IN)
    for a in range(0, 91, 15):
        # silindirler: merkezden dışa çizgiler
        for q in range(4):
            ang = math.radians(a + q * 90)
            x0, y0 = cx + 58 * math.cos(ang), cy + 58 * math.sin(ang)
            x1, y1 = cx + 198 * math.cos(ang), cy + 198 * math.sin(ang)
            d.line([*P(x0, y0), *P(x1, y1)], fill=ROLL, width=6 * S)
    d.ellipse([*P(cx - 44, cy - 44), *P(cx + 44, cy + 44)], outline=INK, width=8 * S)
    d.ellipse([*P(cx - 212, cy - 212), *P(cx + 212, cy + 212)], outline=INK, width=8 * S)
    im2 = Image.new('RGBA', im.size, (0, 0, 0, 0)); m = Image.new('L', im.size, 0)
    ImageDraw.Draw(m).rectangle([0, 0, N, N], fill=255)
    im2.paste(im, (0, 0), m)
    save(im2, 'corner_' + key)

def arrow(dirc, name, at=(128, 128), size=1.0):
    im = new(); d = ImageDraw.Draw(im)
    pts = [(-34, -46), (30, 0), (-34, 46), (-14, 0)]   # sağa bakan şerit ok
    ang = {'E': 0, 'S': 90, 'W': 180, 'N': 270}[dirc]
    def tr(p):
        a = math.radians(ang); x, y = p[0] * size, p[1] * size
        return P(at[0] + x * math.cos(a) - y * math.sin(a), at[1] + x * math.sin(a) + y * math.cos(a))
    poly = [tr(p) for p in pts]
    d.polygon(poly, fill=ARROW); d.line(poly + [poly[0]], fill=INK, width=7 * S, joint='curve')
    save(im, name)

def corner_arrow(i, o):
    # girişte küçük nokta, çıkış kenarına yakın ok
    off = {'N': (128, 40), 'S': (128, 216), 'E': (216, 128), 'W': (40, 128)}
    im = new(); d = ImageDraw.Draw(im)
    x, y = off[i]; d.ellipse([*P(x - 16, y - 16), *P(x + 16, y + 16)], fill=ARROW, outline=INK, width=5 * S)
    im.save('/tmp/_ca.png')
    a = new(); arrow(o, '_tmp', at=off[o], size=0.8)
    b = Image.open(os.path.join(OUT, '_tmp.png')).resize((N, N))
    im.alpha_composite(b); os.remove(os.path.join(OUT, '_tmp.png'))
    save(im, f'corner_arrow_{i}_{o}')

def port(dirc):
    off = {'N': (128, 18), 'S': (128, 238), 'E': (238, 128), 'W': (18, 128)}
    arrow(dirc, 'port_' + dirc, at=off[dirc], size=0.55)

def overlay(name, fill, outline):
    im = new(); d = ImageDraw.Draw(im)
    d.rounded_rectangle([*P(8, 8), *P(248, 248)], radius=26 * S, fill=fill, outline=outline, width=10 * S)
    save(im, 'over_' + name)

def wall():
    im = new(); d = ImageDraw.Draw(im)
    d.rounded_rectangle([*P(14, 14), *P(242, 242)], radius=18 * S, fill=(176, 110, 84, 255), outline=INK, width=8 * S)
    for r in range(3):
        y = 14 + (r + 1) * 57; d.line([*P(14, y), *P(242, y)], fill=INK, width=5 * S)
    save(im, 'wall')

def bridge():
    im = new(); d = ImageDraw.Draw(im)
    d.rectangle([*P(44, 0), *P(212, 256)], fill=BELT); d.rectangle([*P(58, 0), *P(198, 256)], fill=BELT_IN)
    d.rounded_rectangle([*P(0, 64), *P(256, 192)], radius=20 * S, fill=(196, 150, 96, 255), outline=INK, width=8 * S)
    save(im, 'bridge')

floor(); belt_straight(True); belt_straight(False)
for k in CORNER_CENTER: corner(k)
for d in 'NESW': arrow(d, 'arrow_' + d); port(d)
for i, o in [('N','E'),('N','W'),('E','S'),('E','N'),('S','E'),('S','W'),('W','S'),('W','N')]: corner_arrow(i, o)
overlay('prefill', (120, 200, 255, 70), (90, 160, 230, 255))
overlay('hint', (255, 220, 80, 110), (255, 190, 40, 255))
overlay('error', (255, 90, 80, 90), (220, 60, 50, 255))
overlay('ok', (120, 220, 140, 90), (60, 170, 90, 255))
wall(); bridge()
print('ok')
