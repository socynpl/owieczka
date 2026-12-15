# Balia na wprost w 4 stanach wody (0 pusta .. 3 pelna): piana nad rantem splaszczana w dol do rantu.
# Rant wyznaczany w kazdej kolumnie: od wnetrza wanienki w gore, dopoki piksel nie jest niebieskawy (piana) ani przezroczysty.
# Wynik: grafika/na-wprost/balia-stany.png (4 pola obok siebie). Uzycie (z C:\Owieczka): python -I grafika/na-wprost/balia_stany.py
import os
import numpy as np
from PIL import Image

D = os.path.dirname(os.path.abspath(__file__))
P = np.array(Image.open(os.path.join(D, 'balia.png')).convert('RGBA')).astype(float)
H, W = P.shape[:2]
r, g, b, a = P[..., 0], P[..., 1], P[..., 2], P[..., 3]
foamish = ((b - r > 6) & (r > 120)) | (a < 100)
rim = np.full(W, H, dtype=int)                     # pierwszy wiersz wanienki (od gory) w kolumnie
for x in range(W):
    y0 = 100
    if a[y0, x] < 100: continue                     # poza wanienka (np. pod nozkami): nic nie zmieniamy
    y = y0
    while y > 0 and not foamish[y - 1, x]: y -= 1
    rim[x] = y
# wygladzenie rantu (pojedyncze kolumny z ciemnym obrysem babelka)
ok = rim < H
xs = np.arange(W)
sm = rim.copy()
for x in xs[ok]:
    lo, hi = max(0, x - 3), min(W, x + 4)
    v = rim[lo:hi][rim[lo:hi] < H]
    sm[x] = int(np.median(v))
rim = sm

frames = []
for f in (0.0, 0.4, 0.7, 1.0):
    out = np.zeros_like(P)
    for x in range(W):
        col = P[:, x, :]
        if rim[x] >= H:
            # kolumna bez wanienki: tylko piana/babelki -> splaszczone wzgledem najblizszego rantu
            ref = 90
        else:
            ref = rim[x]
        out[ref:, x, :] = col[ref:]
        if f == 0:                                      # pusta: bez resztek piany na rancie
            for y in range(ref, min(H, ref + 6)):
                if out[y, x, 2] - out[y, x, 0] > 15: out[y, x, :] = 0
        if f > 0:
            ys = np.arange(ref)                         # docelowe wiersze nad rantem
            src = ref - (ref - ys) / f                  # skad brac piksel (rozciagniecie w gore)
            m = src >= 0
            si = np.clip(src[m], 0, H - 1)
            lo = np.floor(si).astype(int); hi = np.minimum(lo + 1, H - 1); t = (si - lo)[:, None]
            out[ys[m], x, :] = col[lo] * (1 - t) + col[hi] * t
    frames.append(out)
sheet = np.concatenate(frames, axis=1)
Image.fromarray(np.clip(sheet, 0, 255).astype(np.uint8), 'RGBA').save(os.path.join(D, 'balia-stany.png'))
print('rant min/max', rim[rim < H].min(), rim[rim < H].max(), 'arkusz', sheet.shape[1], 'x', sheet.shape[0])
