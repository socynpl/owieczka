# Arkusz balii (N27) i kapieli zwierzakow (N28): grafika/balia.png + balia.txt
# linia: nazwa x y w h ox oy  (wyciete do obrysu; ox, oy = lewy gorny rog wycinka w polu 1x, liczby z ulamkiem)
# zrodla 4x zmniejszone do 2x.   python -I tools/paczki_n27.py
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
d = pk('N27', 'Balia')
for f in sorted(glob.glob(d + 'warstwy/*-4x.png')): add(os.path.basename(f)[:-7], f)
for a in ['piana-faluje', 'woda-faluje', 'babelki', 'chlap', 'para', 'kaczuszka']:
    for n in '123':
        for f in sorted(glob.glob(d + 'balia-%s-%s/*-4x.png' % (a, n))): add(os.path.basename(f)[:-7], f)
for f in sorted(glob.glob(d + 'balia-napelnianie/*-4x.png')): add(os.path.basename(f)[:-7], f)
d = pk('N28', 'Kąpiel')
for zw in ['rudka', 'mruczek', 'bela', 'tuptus']:
    for a in ['bath', 'bath_scrub', 'bath_splash', 'bath_duck', 'shake_wet', 'wet_idle']:
        fs = sorted(glob.glob(d + '%s/%s/%s-%s-[0-9][0-9]-4x.png' % (zw, a, zw, a)))
        assert fs, (zw, a)
        for f in fs: add('kapiel-%s-%s-%s' % (zw, a, os.path.basename(f)[-9:-7]), f)
W = 2048; x = y = rh = 0; pos = []
for n, im, ox, oy in sorted(items, key=lambda t: (-t[1].height, t[0])):
    if x + im.width > W: x = 0; y += rh + 2; rh = 0
    pos.append((n, im, x, y, ox, oy)); x += im.width + 2; rh = max(rh, im.height)
at = Image.new('RGBA', (W, y + rh), (0, 0, 0, 0))
for n, im, x, y, ox, oy in pos: at.paste(im, (x, y))
at.save('grafika/balia.png', optimize=True)
open('grafika/balia.txt', 'w', encoding='ascii').write(''.join('%s %d %d %d %d %g %g\n' % (n, x, y, im.width, im.height, ox, oy) for n, im, x, y, ox, oy in pos))
print('balia.png', at.size, len(pos), 'pozycji', os.path.getsize('grafika/balia.png') // 1024, 'KB')
