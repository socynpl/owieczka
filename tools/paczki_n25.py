# Arkusz miski z woda (N25) i lozka pietrowego (N26): grafika/lozko.png + lozko.txt
# linia: nazwa x y w h ox oy  (wyciete do obrysu; ox, oy = lewy gorny rog wycinka w polu 1x, liczby z ulamkiem)
# zrodla 4x zmniejszone do 2x.   python -I tools/paczki_n25.py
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
d = pk('N25', 'Miska z')
for f in sorted(glob.glob(d + 'stany/miska-woda-[0-4]-4x.png')): add(os.path.basename(f)[:-7], f)
for f in sorted(glob.glob(d + 'fala/miska-woda-fala-*-4x.png')): add(os.path.basename(f)[:-7], f)
for f in sorted(glob.glob(d + 'picie/miska-woda-picie-*-4x.png')): add(os.path.basename(f)[:-7], f)
for f in sorted(glob.glob(d + 'chlap/miska-woda-chlap-*-4x.png')): add(os.path.basename(f)[:-7], f)
d = pk('N26', 'Łóżko')
for n in ['lozko-tyl', 'lozko-przod', 'lozko-drabinka']: add(n, d + 'warstwy/%s-4x.png' % n)
for f in sorted(glob.glob(d + 'kocyki/*-4x.png')): add(os.path.basename(f)[:-7], f)
for f in sorted(glob.glob(d + 'podglady/pozy/sleep-*-4x.png')): add('poza-' + os.path.basename(f)[6:-7], f)
for zw in ['rudka', 'mruczek', 'bela', 'tuptus']:
    for f in sorted(glob.glob(d + zw + '/climb_ladder/climb_ladder-[0-9][0-9]-4x.png')): add('wspin-%s-%s' % (zw, os.path.basename(f)[-9:-7]), f)
W = 1024; x = y = rh = 0; pos = []
for n, im, ox, oy in sorted(items, key=lambda t: (-t[1].height, t[0])):
    if x + im.width > W: x = 0; y += rh + 2; rh = 0
    pos.append((n, im, x, y, ox, oy)); x += im.width + 2; rh = max(rh, im.height)
at = Image.new('RGBA', (W, y + rh), (0, 0, 0, 0))
for n, im, x, y, ox, oy in pos: at.paste(im, (x, y))
at.save('grafika/lozko.png', optimize=True)
open('grafika/lozko.txt', 'w', encoding='ascii').write(''.join('%s %d %d %d %d %g %g\n' % (n, x, y, im.width, im.height, ox, oy) for n, im, x, y, ox, oy in pos))
print('lozko.png', at.size, len(pos), 'pozycji', os.path.getsize('grafika/lozko.png') // 1024, 'KB')
