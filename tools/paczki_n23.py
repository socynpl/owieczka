# Arkusz grafik domowych z paczek N23 (jedzenie, okruszki) i N24 (miska z jedzeniem):
# grafika/domowe.png + domowe.txt (nazwa x y w h). Zrodla 4x zmniejszone do 2x (2 px arkusza na punkt pola 1x).
#   python -I tools/paczki_n23.py
import glob, os
from PIL import Image
G = 'C:/GMK/GPT/'
def pk(n, nazwa): return glob.glob(G + 'Owieczka - %s - %s*' % (n, nazwa))[0] + '/'
items = []
def add(name, path):
    im = Image.open(path).convert('RGBA')
    items.append((name, im.resize((im.width // 2, im.height // 2), Image.LANCZOS)))
d = pk('N23', 'Jedzenie')
for f in sorted(glob.glob(d + '*/jedzenie-*-4x.png')):
    if '/paski/' not in f.replace(os.sep, '/'): add(os.path.basename(f)[:-7], f)
for f in sorted(glob.glob(d + 'okruszki/okruszki-[0-9][0-9]-4x.png')): add(os.path.basename(f)[:-7], f)
d = pk('N24', 'Miska')
for f in sorted(glob.glob(d + 'karma/miska-jedzenie-[0-4]-4x.png')):
    add('miska-karma-' + os.path.basename(f)[-8], f)
for z in ['rybki', 'koniczyna', 'jagody']:
    for f in sorted(glob.glob(d + z + '/miska-jedzenie-%s-[0-4]-4x.png' % z)): add('miska-%s-%s' % (z, os.path.basename(f)[-8]), f)
W = 1024; x = y = rh = 0; pos = []
for n, im in sorted(items, key=lambda t: (-t[1].height, t[0])):
    if x + im.width > W: x = 0; y += rh + 2; rh = 0
    pos.append((n, im, x, y)); x += im.width + 2; rh = max(rh, im.height)
at = Image.new('RGBA', (W, y + rh), (0, 0, 0, 0))
for n, im, x, y in pos: at.paste(im, (x, y))
at.save('grafika/domowe.png', optimize=True)
open('grafika/domowe.txt', 'w', encoding='ascii').write(''.join('%s %d %d %d %d\n' % (n, x, y, im.width, im.height) for n, im, x, y in pos))
print('domowe.png', at.size, len(pos), 'pozycji')
