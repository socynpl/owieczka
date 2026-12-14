# Arkusz scen z paczek N04, N10, N11, N12: grafika/sceny.png + sceny.txt (nazwa x y w h), pelne pola (wyrownanie warstw w 0,0).
import glob, os
from PIL import Image
G = 'C:/GMK/GPT/'
def pk(n): return glob.glob(G + 'Owieczka - %s - *' % n)[0] + '/'
items = []
def add(name, path, half=False):
    im = Image.open(path).convert('RGBA')
    if half: im = im.resize((im.width // 2, im.height // 2), Image.LANCZOS)   # 2 px arkusza na punkt wystarczy
    items.append((name, im))
d = pk('N04')
for f in sorted(glob.glob(d + 'czesci/*.png')): add('domek-' + os.path.basename(f)[:-4], f, True)
for f in sorted(glob.glob(d + 'budowa/*.png')): add('domek-' + os.path.basename(f)[:-4], f, True)
for f in sorted(glob.glob(d + 'domki/*.png')): add(os.path.basename(f)[:-4], f, True)
d = pk('N11')
add('drzwi-zamkniete', d + 'drzwi-domku/zamkniete.png', True); add('drzwi-zamkniete-swiatlo', d + 'drzwi-domku/zamkniete-z-swiatlem.png', True)
for f in sorted(glob.glob(d + 'krzaczek/*.png')): add(os.path.basename(f)[:-4], f, True)
for f in sorted(glob.glob(d + 'uszy/*.png')): add('uszy-' + os.path.basename(f)[:-4], f, True)
for f in sorted(glob.glob(d + 'zawieszka/*.png')): add(os.path.basename(f)[:-4], f, True)
d = pk('N10')
for sub in ['bocian-lot', 'bocian-opuszcza', 'chmurka-serduszek', 'gniazdko', 'kapusta', 'zawiniatko']:
    for f in sorted(glob.glob(d + sub + '/' + sub + '-[0-9][0-9].png')): add(os.path.basename(f)[:-4], f, True)
for f in sorted(glob.glob(d + 'prezenty/*.png')): add('prezent-' + os.path.basename(f)[:-4], f, True)
d = pk('N12')
for f in sorted(glob.glob(d + 'plomien/plomien-[0-9][0-9].png')): add('ogien-' + os.path.basename(f)[:-4], f, True)
for f in sorted(glob.glob(d + 'dym/dym-[0-9][0-9].png')): add('ogien-' + os.path.basename(f)[:-4], f, True)
for f in sorted(glob.glob(d + 'podstawy/*.png')): add('ogien-' + os.path.basename(f)[:-4], f, True)
W = 1024; x = y = rh = 0; pos = []
for n, im in sorted(items, key=lambda t: -t[1].height):
    if x + im.width > W: x = 0; y += rh + 2; rh = 0
    pos.append((n, im, x, y)); x += im.width + 2; rh = max(rh, im.height)
at = Image.new('RGBA', (W, y + rh), (0, 0, 0, 0))
for n, im, x, y in pos: at.paste(im, (x, y))
at.save('grafika/sceny.png', optimize=True)
open('grafika/sceny.txt', 'w', encoding='ascii').write(''.join('%s %d %d %d %d\n' % (n, x, y, im.width, im.height) for n, im, x, y in pos))
print('sceny.png', at.size, len(pos), 'pozycji')
for n, im, x, y in pos[:3] + pos[-3:]: print(' ', n, im.size)
