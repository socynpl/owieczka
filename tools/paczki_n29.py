# Arkusz mebli (N29) i poz zwierzakow na meblach (N30): grafika/meble.png + meble.txt
# linia: nazwa x y w h ox oy  (wyciete do obrysu; ox, oy = lewy gorny rog wycinka w polu 1x, liczby z ulamkiem)
# zrodla 4x zmniejszone do 2x.   python -I tools/paczki_n29.py
import glob, os
from PIL import Image
G = 'C:/GMK/GPT/'
def pk(n, nazwa): return glob.glob(G + 'Owieczka - %s - %s*' % (n, nazwa))[0] + '/'
items = []
def add(name, path):
    im = Image.open(path).convert('RGBA')
    im = im.resize((im.width // 2, im.height // 2), Image.LANCZOS)
    bb = im.getchannel('A').point(lambda a: 255 if a > 2 else 0).getbbox()
    if bb is None: bb = (0, 0, 1, 1)
    items.append((name, im.crop(bb), bb[0] / 2.0, bb[1] / 2.0))
d = pk('N29', 'Meble')
for f in sorted(glob.glob(d + 'warstwy/*-4x.png')): add(os.path.basename(f)[:-7], f)
for f in sorted(glob.glob(d + 'animacje/*/*-4x.png')): add(os.path.basename(f)[:-7], f)
d = pk('N30', 'Pozy na meblach')
akcje = ['chair_sit', 'chair_sit_side', 'table_eat', 'table_chat', 'sofa_sit', 'sofa_nap', 'sofa_cuddle_left', 'sofa_cuddle_right', 'sofa_bounce', 'table_hide', 'table_peek']
for zw in ['rudka', 'mruczek', 'bela', 'tuptus']:
    for a in akcje:
        fs = sorted(glob.glob(d + '%s/%s/%s-%s-[0-9][0-9]-4x.png' % (zw, a, zw, a)))
        assert fs, (zw, a)
        for f in fs: add('mebel-%s-%s-%s' % (zw, a, os.path.basename(f)[-9:-7]), f)
W = 2048; x = y = rh = 0; pos = []
for n, im, ox, oy in sorted(items, key=lambda t: (-t[1].height, t[0])):
    if x + im.width > W: x = 0; y += rh + 2; rh = 0
    pos.append((n, im, x, y, ox, oy)); x += im.width + 2; rh = max(rh, im.height)
at = Image.new('RGBA', (W, y + rh), (0, 0, 0, 0))
for n, im, x, y, ox, oy in pos: at.paste(im, (x, y))
at.save('grafika/meble.png', optimize=True)
open('grafika/meble.txt', 'w', encoding='ascii').write(''.join('%s %d %d %d %d %g %g\n' % (n, x, y, im.width, im.height, ox, oy) for n, im, x, y, ox, oy in pos))
print('meble.png', at.size, len(pos), 'pozycji', os.path.getsize('grafika/meble.png') // 1024, 'KB')
