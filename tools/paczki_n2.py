# Wdraza paczki N16-N22 (manifest.json) do pets/*.xml; lapki i prezent w lapkach dopisuje do grafika/nakladki.png/.txt
#   python -I tools/paczki_n2.py [--zapisz]
import sys, io, re, glob, json, os
from PIL import Image
sys.argv_save = sys.argv; sys.argv = [sys.argv[0]]
src = open('tools/paczki_n.py', encoding='utf-8').read().replace('\nmain()', '\n')
exec(compile(src, 'paczki_n.py', 'exec'))                       # block(), apply(), TW, TH
sys.argv = sys.argv_save
write = '--zapisz' in sys.argv
G = 'C:/GMK/GPT/'
REP = {'tickle_give': 4, 'sit_lean': 10, 'walk_paired': 6, 'serenade': 5, 'lullaby': 5, 'protect': 5}
NEXT = {'sit_lean': 'sit', 'lullaby': 'sit', 'serenade': 'sit_front'}
sc = Image.open('grafika/sceny.png').convert('RGBA'); gift = None
for l in open('grafika/sceny.txt'):
    t = l.split()
    if t[0] == 'prezent-mak': gift = sc.crop((int(t[1]), int(t[2]), int(t[1]) + int(t[3]), int(t[2]) + int(t[4]))).resize((14, 14), Image.LANCZOS)
def frames_of(base, files):
    fs = [f for f in files if re.search(r'/[a-z_]+-\d\d\.png$', f) and '/klatki-' not in f]
    ims = [Image.open(base + f).convert('RGBA') for f in sorted(fs)]
    assert ims and all(i.size == (TW, TH) for i in ims), (base, files[:2])
    return ims
plans = {}; extra = {}
for d in sorted(glob.glob(G + 'Owieczka - N1[6-9] - *') + glob.glob(G + 'Owieczka - N2[0-2] - *')):
    if not os.path.isdir(d): continue
    for e in json.load(open(d + '/manifest.json', encoding='utf-8')):
        who, r = e['postac'], e['ruch']
        ims = frames_of(d + '/', e['pliki'])
        rf = e['repeatfrom'] or 0; rep = REP.get(r, 0) if e['petla'] else 0
        plans.setdefault(who, []).append([r, ims, e['interwal'], rep, rf, 0, NEXT.get(r, 'idle')])
        lay = frames_of(d + '/', e['lapy']['pliki']) if e.get('lapy') else None
        if e.get('chwyt') and gift is not None:
            lay = []
            for (cx, cy) in e['chwyt']:
                im = Image.new('RGBA', (TW, TH), (0, 0, 0, 0)); im.alpha_composite(gift, (cx - 7, cy - 7)); lay.append(im)
        if lay: extra.setdefault(who, []).append((r, lay))
# chod w parze: ten sam krok x co zwykly chod
def walk_x(path):
    s = open(path, encoding='utf-8').read()
    m = re.search(r'<name>walk</name>\s*<start>\s*<x>(-?\d+)</x>', s); return int(m.group(1))
over = []
for who in ['rudka', 'mruczek', 'bela', 'tuptus']:
    path = 'pets/%s.xml' % who; s = open(path, encoding='utf-8').read()
    have = set(re.findall(r'<name>([^<]+)</name>', s))
    A = []
    for a in plans.get(who, []):
        if a[0] in have: print('pomijam (juz jest):', who, a[0]); continue
        if a[0] == 'walk_paired': a[5] = walk_x(path)
        if a[6] not in have: a[6] = 'idle'
        A.append(tuple(a))
    st = apply(path, A, write)
    for r, lay in extra.get(who, []):
        if r in st:
            for i, im in enumerate(lay): over.append((who, st[r] + i, im))
# atlas nakladek: stare wpisy + nowe
old = Image.open('grafika/nakladki.png').convert('RGBA'); items = []
for l in open('grafika/nakladki.txt'):
    t = l.split()
    if len(t) == 8:
        x, y, w, h = map(int, t[2:6]); items.append((t[0], int(t[1]), old.crop((x, y, x + w, y + h)), int(t[6]), int(t[7])))
for who, f, im in over:
    bb = im.getbbox()
    if bb: items.append((who, f, im.crop(bb), bb[0], bb[1]))
W = 1024; x = y = rh = 0; pos = []
for it in items:
    w, h = it[2].size
    if x + w > W: x = 0; y += rh + 1; rh = 0
    pos.append((x, y)); x += w + 1; rh = max(rh, h)
at = Image.new('RGBA', (W, y + rh), (0, 0, 0, 0)); lines = []
for (who, f, im, ox, oy), (ax, ay) in zip(items, pos):
    at.paste(im, (ax, ay)); lines.append('%s %d %d %d %d %d %d %d' % (who, f, ax, ay, im.width, im.height, ox, oy))
print('nakladki', at.size, len(lines), '(nowych %d)' % len([o for o in over if o[2].getbbox()]))
if write:
    at.save('grafika/nakladki.png', optimize=True)
    open('grafika/nakladki.txt', 'w', encoding='ascii').write('\n'.join(lines) + '\n')
