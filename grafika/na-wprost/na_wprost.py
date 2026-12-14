# Przedmioty z grafika/przedmioty-4x4.png przerobione na widok "na wprost": kamera patrzy na zwierzaki
# i przedmioty z ich wysokosci, wiec przedmiot nie moze pokazywac wnetrza ani gornej plaszczyzny.
#  - miski: owal brzegu i dna splaszczony (scianki zachowuja wysokosc), karma jako kopczyk nad brzegiem
#  - balia: owal brzegu splaszczony
#  - buda: lewa polowa (bez prawej scianki bocznej) odbita wzgledem szczytu dachu
# Uzycie (z C:\Owieczka):  python -I grafika/na-wprost/na_wprost.py
import os
import numpy as np
from PIL import Image, ImageOps

SRC = 'grafika/przedmioty-4x4.png'
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '')
P = np.array(Image.open(SRC).convert('RGBA'))


def ell(x, cx, a, b):
    t = 1 - ((x - cx) / a) ** 2
    return b * np.sqrt(t) if t > 0 else 0.0


def flatten(cell, cx, rc, ra, rb, base=None, k=0.2):
    """Splaszcza owal brzegu (srodek rc, polosie ra x rb) i opcjonalnie dna (bc, ba, bb) o czynnik k."""
    a = cell.astype(float)
    a[:, :, :3] *= a[:, :, 3:4] / 255.0                     # premultiplied
    o = np.zeros_like(a)
    ys = np.arange(a.shape[0], dtype=float)
    for x in range(a.shape[1]):
        er = ell(x, cx, ra, rb)
        src = [rc - er - 400, rc - er, rc + er]
        dst = [rc - k * er - 400, rc - k * er, rc + k * er]
        if base:
            bc, ba, bb = base
            eb = ell(x, cx, ba, bb)
            src += [bc + eb, bc + eb + 400]
            dst += [bc + k * eb, bc + k * eb + 400]
        else:
            src += [rc + er + 400]
            dst += [rc + k * er + 400]
        sy = np.interp(ys, dst, src)
        for ch in range(4):
            o[:, x, ch] = np.interp(sy, ys, a[:, x, ch], left=0, right=0)
    al = o[:, :, 3:4]
    o[:, :, :3] = np.where(al > 0, o[:, :, :3] * 255.0 / np.maximum(al, 1e-6), 0)
    return Image.fromarray(np.clip(o, 0, 255).astype(np.uint8))


def trim(im):
    m = np.array(im)[:, :, 3]
    yy, xx = np.where(m > 8)
    return im.crop((xx.min(), yy.min(), xx.max() + 1, yy.max() + 1)), (xx.min(), yy.min())


def cell(c, r):
    return P[r * 256:(r + 1) * 256, c * 256:(c + 1) * 256]


K = 0.2
# miski: (kolumna, srodek x, brzeg: y, polos x, polos y, dno: y, polos x, polos y)
BOWLS = {'pusta': (1, 127, 109, 87, 36, 172, 99, 41), 'z-woda': (2, 127, 110, 88, 40, 163, 99, 45)}
done = {}
for name, (c, cx, rc, ra, rb, bc, ba, bb) in BOWLS.items():
    im, off = trim(flatten(cell(c, 0), cx, rc, ra, rb, (bc, ba, bb), K))
    im.save(OUT + 'miska-%s.png' % name)
    done[name] = (im, off)

# miska z karma: pusta miska + kopczyk karmy z pola 1 (roznica wzgledem pustej), ucięty na przednim brzegu
A0, A1 = cell(0, 0).astype(int), cell(1, 0).astype(int)
R, G, B = A0[:, :, 0], A0[:, :, 1], A0[:, :, 2]
mask = (np.abs(A0[:, :, :3] - A1[:, :, :3]).sum(2) + np.abs(A0[:, :, 3] - A1[:, :, 3]) > 60) & (A0[:, :, 3] > 200)
mask[142:] = False
near = (R > 110) & (R - B > 50) & (R >= G)
for _ in range(2):
    n = near.copy(); n[1:] |= near[:-1]; n[:-1] |= near[1:]; n[:, 1:] |= near[:, :-1]; n[:, :-1] |= near[:, 1:]; near = n
mask &= near & ((R + G + B) < 600)
lab = np.zeros(mask.shape, int); best = (0, 0); nl = 0          # najwiekszy spojny kawalek, bez okruchow
for y0, x0 in zip(*np.where(mask)):
    if lab[y0, x0]: continue
    nl += 1; st = [(y0, x0)]; lab[y0, x0] = nl; cnt = 0
    while st:
        y, x = st.pop(); cnt += 1
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            ny, nx = y + dy, x + dx
            if 0 <= ny < 256 and 0 <= nx < 256 and mask[ny, nx] and not lab[ny, nx]:
                lab[ny, nx] = nl; st.append((ny, nx))
    if cnt > best[0]: best = (cnt, nl)
mask = lab == best[1]
yy, xx = np.where(mask)
food = A0.copy(); food[~mask] = 0
food = Image.fromarray(food.astype(np.uint8)).crop((xx.min(), yy.min(), xx.max() + 1, yy.max() + 1))
food = food.resize((int(food.width * 0.92), max(1, int(food.height * 0.55))), Image.LANCZOS)
empty, (ex, ey) = done['pusta']
_, cx, rc, ra, rb = BOWLS['pusta'][:5]
x0 = (empty.width - food.width) // 2
top = food.height - 8
W = Image.new('RGBA', (empty.width, empty.height + top), (0, 0, 0, 0))
W.alpha_composite(empty, (0, top))
f = np.array(food)
for x in range(food.width):
    er = ell(x + x0 + ex, cx, ra, rb)
    lim = top + int(K * (rb + er)) - 2                     # przedni brzeg miski w tej kolumnie
    if lim < f.shape[0]: f[max(0, lim):, x, 3] = 0
W.alpha_composite(Image.fromarray(f), (x0, 0))
W.save(OUT + 'miska-z-karma.png')

# balia z piana
trim(flatten(cell(1, 1), 127.5, 132, 102, 24, None, 0.45))[0].save(OUT + 'balia.png')

# buda prosto z przodu
L = Image.fromarray(cell(0, 1)).crop((0, 0, 128, 256))
Bd = Image.new('RGBA', (256, 256), (0, 0, 0, 0))
Bd.paste(L, (0, 0)); Bd.paste(ImageOps.mirror(L), (128, 0))
trim(Bd)[0].save(OUT + 'buda.png')
print('zapisano:', ', '.join(sorted(x for x in os.listdir(OUT) if x.endswith('.png'))))
