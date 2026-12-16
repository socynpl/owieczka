# N31 doniczki + N32 rosliny -> grafika/ogrod.png + ogrod.txt;  N33 lozka -> dopisane do grafika/lozko.png + lozko.txt
# linia: nazwa x y w h ox oy  (wyciete do obrysu; ox, oy = lewy gorny rog wycinka w polu 1x)
# zrodla 4x zmniejszone do 2x.   python -I tools/paczki_n31.py
import glob, os
from PIL import Image
G = 'C:/GMK/GPT/'
def pk(n): return glob.glob(G + 'Owieczka - %s - *' % n)[0] + '/'
def prep(path):
    im = Image.open(path).convert('RGBA')
    im = im.resize((im.width // 2, im.height // 2), Image.LANCZOS)
    bb = im.getchannel('A').point(lambda a: 255 if a > 2 else 0).getbbox()
    if bb is None: bb = (0, 0, 1, 1)
    return im.crop(bb), bb[0] / 2.0, bb[1] / 2.0
def pack(items, name, W):
    x = y = rh = 0; pos = []
    for n, im, ox, oy in sorted(items, key=lambda t: (-t[1].height, t[0])):
        if x + im.width > W: x = 0; y += rh + 2; rh = 0
        pos.append((n, im, x, y, ox, oy)); x += im.width + 2; rh = max(rh, im.height)
    at = Image.new('RGBA', (W, y + rh), (0, 0, 0, 0))
    for n, im, x, y, ox, oy in pos: at.paste(im, (x, y))
    at.save('grafika/%s.png' % name, optimize=True)
    open('grafika/%s.txt' % name, 'w', encoding='ascii').write(''.join('%s %d %d %d %d %g %g\n' % (n, x, y, im.width, im.height, ox, oy) for n, im, x, y, ox, oy in pos))
    print(name + '.png', at.size, len(pos), 'pozycji', os.path.getsize('grafika/%s.png' % name) // 1024, 'KB')

items = []
def add(path): n = os.path.basename(path)[:-7]; items.append((n,) + prep(path))
d = pk('N31')
for sub in ['warstwy', 'ozdoby', 'stany']:
    for f in sorted(glob.glob(d + sub + '/*-4x.png')): add(f)
d = pk('N32')
for g in ['jablonka', 'slonecznik', 'koniczyna', 'kocimieta', 'borowki', 'grzybek', 'paproc', 'dodatki']:
    for f in sorted(glob.glob(d + g + '/*-4x.png')): add(f)
for f in sorted(glob.glob(d + 'animacje/*/*-4x.png')): add(f)
pack(items, 'ogrod', 2048)

# lozko: stare komorki N26 zostaja, dochodza N33
items = []
old = Image.open('grafika/lozko.png').convert('RGBA')
for ln in open('grafika/lozko.txt', encoding='ascii'):
    s = ln.split()
    if len(s) != 7: continue
    if s[0].startswith(('lozko1-', 'lozko3-', 'poza-srodek-', 'wspin3-', 'zejscie-')): continue
    x, y, w, h = map(int, s[1:5])
    items.append((s[0], old.crop((x, y, x + w, y + h)), float(s[5]), float(s[6])))
d = pk('N33')
for f in sorted(glob.glob(d + 'lozko[13]/warstwy/*-4x.png') + glob.glob(d + 'lozko[13]/kocyki/*-4x.png') + glob.glob(d + 'pozy/*-4x.png')
                + glob.glob(d + '*/wspin3/*-4x.png') + glob.glob(d + '*/zejscie/*-4x.png')): add(f)
pack(items, 'lozko', 2048)
