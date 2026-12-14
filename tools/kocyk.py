# Kocyk do spania dopasowany do wlasnej animacji snu kazdego zwierzaka.
# Z paczki "kocyk-animacja" bierze przykrycie (oddech) danego zwierzaka i wpasowuje je w kazda klatke snu:
# od szyi do ogona i od grzbietu (z ta klatka oddechu) do ziemi. Wynik: grafika/kocyk.png + kocyk.txt
#   linie:  <zwierzak> <klatka> <x> <y> <w> <h> <cx> <cy> <cw> <ch>   (pole w atlasie, polozenie w komorce 88x101 *4)
#           podloze <x> <y> <w> <h>
import sys, re, io, base64, os
from PIL import Image
PACK = r'C:/GMK/GPT/Owieczka - propozycje do katalogu/kocyk-animacja/'
if not os.path.isdir(PACK): PACK = 'czesci/zamowione/kocyk-animacja/'
S = 4                                   # rozdzielczosc: 4 px atlasu na 1 px komorki
NECK = {'rudka': 46, 'mruczek': 50, 'bela': 47, 'tuptus': 47}      # gdzie konczy sie glowa (komorka 88x101)
def sheet(p):
    s = open('pets/%s.xml' % p, encoding='utf-8').read()
    png = Image.open(io.BytesIO(base64.b64decode(re.search(r'<png>(.*?)</png>', s, re.S).group(1).strip()))).convert('RGBA')
    seq = re.search(r'<name>sleep</name>.*?<sequence[^>]*>(.*?)</sequence>', s, re.S).group(1)
    return png, [int(v) for v in re.findall(r'<frame>(\d+)</frame>', seq)]
items = []
for p, neck in NECK.items():
    png, frames = sheet(p)
    for i, f in enumerate(frames):
        cell = png.crop((f % 8 * 88, f // 8 * 101, f % 8 * 88 + 88, f // 8 * 101 + 101))
        a = cell.split()[3]
        body = a.crop((neck, 0, 88, 101)).getbbox()
        top, right, feet = body[1], neck + body[2], body[3]
        br = round(i * 8 / len(frames)) % 8
        cov = Image.open(PACK + 'przykrycie/%s/oddech/384x176/%02d.png' % (p, br)).convert('RGBA')
        cov = cov.crop(cov.getbbox())
        x0, y0, x1, y1 = neck - 6, top - 2, right + 18, feet + 2
        im = cov.resize(((x1 - x0) * S, (y1 - y0) * S), Image.LANCZOS)
        items.append((p, f, im, x0 * S, y0 * S))
pod = Image.open(PACK + 'podloze/384x176.png').convert('RGBA'); pod = pod.crop(pod.getbbox())
items.append(('podloze', 0, pod, 0, 0))
W = 1024; x = y = rh = 0; pos = []
for it in items:
    im = it[2]
    if x + im.width > W: x = 0; y += rh + 2; rh = 0
    pos.append((x, y)); x += im.width + 2; rh = max(rh, im.height)
atlas = Image.new('RGBA', (W, y + rh), (0, 0, 0, 0)); lines = []
for (p, f, im, cx, cy), (ax, ay) in zip(items, pos):
    atlas.paste(im, (ax, ay))
    lines.append('%s %d %d %d %d %d %d %d %d %d' % (p, f, ax, ay, im.width, im.height, cx, cy, im.width, im.height) if p != 'podloze'
                 else 'podloze %d %d %d %d' % (ax, ay, im.width, im.height))
atlas.save('grafika/kocyk.png', optimize=True)
open('grafika/kocyk.txt', 'w', encoding='ascii').write('\n'.join(lines) + '\n')
print('kocyk.png', atlas.size, len(lines), 'pozycji')
if len(sys.argv) > 1:                       # podglad: kazda klatka snu z kocykiem
    o = Image.new('RGBA', (6 * 100 * 2, 4 * 110 * 2), (200, 210, 200, 255)); r = 0
    for p in NECK:
        png, frames = sheet(p)
        for i, f in enumerate(frames):
            cell = png.crop((f % 8 * 88, f // 8 * 101, f % 8 * 88 + 88, f // 8 * 101 + 101)).resize((88 * S, 101 * S), Image.LANCZOS)
            c = Image.new('RGBA', (100 * S, 110 * S), (0, 0, 0, 0))
            pw = pod.resize((96 * S, int(96 * S * pod.height / pod.width)), Image.LANCZOS)
            c.alpha_composite(pw, (0, 101 * S - pw.height + 3 * S)); c.alpha_composite(cell, (2 * S, 0))
            it = next(t for t in items if t[0] == p and t[1] == f)
            c.alpha_composite(it[2], (2 * S + it[3], it[4]))
            o.alpha_composite(c.resize((200, 220), Image.LANCZOS), (i * 200, r * 220))
        r += 1
    o.save(sys.argv[1])
