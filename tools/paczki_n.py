# Wdraza animacje z paczek N01-N15 (C:/GMK/GPT/Owieczka - Nxx - ...) do pets/*.xml
# oraz warstwy lap (przytulanie, masaz) do grafika/nakladki.png + nakladki.txt.
#   python -I tools/paczki_n.py [--zapisz]
import sys, io, re, glob, base64, os
from PIL import Image
G = 'C:/GMK/GPT/'
TW, TH = 88, 101
def pk(n): return glob.glob(G + 'Owieczka - %s - *' % n)[0] + '/'
def frames(n, who, ruch, sl=None):
    d = pk(n) + who + '/' + ruch + '/'
    fs = sorted(f for f in glob.glob(d + ruch + '-[0-9][0-9].png'))
    ims = [Image.open(f).convert('RGBA') for f in fs]
    assert ims and all(i.size == (TW, TH) for i in ims), (d, len(ims))
    return ims[sl[0]:sl[1]] if sl else ims
# nazwa, klatki, interval, repeat, repeatfrom, x (ruch na klatke), nastepna
def plan(who, foto=False):
    A = []
    if foto:
        for r in ['lie_enter', 'lie_exit', 'sit_enter', 'sit_exit', 'sit_front_enter', 'sit_front_exit', 'sleep_enter', 'sleep_exit']:
            A.append((r, frames('N15', 'tuptus-foto', r), 110, 0, 0, 0, None))
        A.append(('turn', frames('N15', 'tuptus-foto', 'turn'), 70, 0, 0, 0, 'walk'))
        A.append(('turn_reverse', frames('N15', 'tuptus-foto', 'turn_reverse'), 70, 0, 0, 0, None))
        A.append(('run', frames('N15', 'tuptus-foto', 'run'), 57, 15, 0, -10, 'walk'))
        return A
    A.append(('hurt', frames('N01', who, 'hurt'), 260, 0, 0, 0, 'idle'))
    A.append(('climb_down', frames('N02', who, 'climb_down'), 160, 40, 0, 0, 'idle'))
    A.append(('hug_in', frames('N03', who, 'hug-body', (0, 3)), 130, 0, 0, 0, 'hug_hold'))
    A.append(('hug_hold', frames('N03', who, 'hug-body', (3, 7)), 220, 3, 0, 0, 'hug_out'))
    A.append(('hug_out', frames('N03', who, 'hug-body', (7, 10)), 130, 0, 0, 0, 'idle'))
    B = {'baby_idle': (220, 6, 0), 'baby_walk': (90, 8, -3), 'baby_run': (60, 10, -7), 'baby_sit': (260, 6, 0), 'baby_sleep_curl': (420, 20, 0),
         'baby_wake': (160, 0, 0), 'baby_tumble': (110, 0, 0), 'baby_hop': (120, 2, 0), 'baby_beg': (200, 4, 0), 'baby_cry': (180, 4, 0),
         'baby_hide': (220, 3, 0), 'baby_play': (140, 3, 0), 'baby_grow': (240, 0, 0)}
    for r, (iv, rep, x) in B.items():
        A.append((r, frames('N05', who, r), iv, rep, 0, x, 'baby_idle'))
    if who in ('rudka', 'mruczek'):
        A.append(('adult_carry', frames('N06', who, 'adult_carry'), 100, 10, 0, -5, 'idle'))
        A.append(('baby_carried', frames('N06', who, 'baby_carried'), 100, 10, 0, 0, 'baby_idle'))
    else:
        A.append(('baby_ride', frames('N06', who, 'baby_ride'), 200, 10, 0, 0, 'baby_idle'))
    if who != 'tuptus':
        A.append(('tickle_in', frames('N07', who, 'tickle_get', (0, 8)), 120, 0, 0, 0, 'tickle'))
        A.append(('tickle', frames('N07', who, 'tickle_get', (8, 12)), 120, 4, 0, 0, 'tickle_out'))
        A.append(('tickle_out', frames('N07', who, 'tickle_get', (12, 16)), 130, 0, 0, 0, 'idle'))
    if who == 'mruczek':
        A.append(('push_away', frames('N07', who, 'push_away'), 150, 0, 0, 0, 'idle'))
    A.append(('lie_belly', frames('N08', who, 'lie_belly'), 260, 12, 3, 0, 'lie_exit'))
    A.append(('massage_in', frames('N08', who, 'massage_give-body', (0, 2)), 150, 0, 0, 0, 'massage'))
    A.append(('massage', frames('N08', who, 'massage_give-body', (2, 8)), 150, 3, 0, 0, 'massage_out'))
    A.append(('massage_out', frames('N08', who, 'massage_give-body', (8, 10)), 150, 0, 0, 0, 'idle'))
    A.append(('bath', frames('N09', who, 'bath'), 220, 30, 0, 0, 'idle'))
    A.append(('expect_idle', frames('N14', who, 'expect_idle'), 260, 6, 0, 0, 'expect_idle'))
    A.append(('expect_walk', frames('N14', who, 'expect_walk'), 120, 12, 0, -4, 'expect_idle'))
    A.append(('expect_sit', frames('N14', who, 'expect_sit'), 300, 8, 0, 0, 'expect_idle'))
    A.append(('expect_lie', frames('N14', who, 'expect_lie'), 320, 10, 0, 0, 'expect_idle'))
    return A

def block(aid, name, fr, iv, rep, rfrom, x, nxt, fall):
    f = ''.join('        <frame>%d</frame>\n' % v for v in fr)
    return ('    <animation id="%d">\n      <name>%s</name>\n      <start>\n        <x>%d</x>\n        <y>0</y>\n        <offsety>0</offsety>\n        <opacity>1</opacity>\n        <interval>%d</interval>\n      </start>\n'
            '      <end>\n        <x>%d</x>\n        <y>0</y>\n        <offsety>0</offsety>\n        <opacity>1</opacity>\n        <interval>%d</interval>\n      </end>\n      <sequence repeat="%d" repeatfrom="%d">\n%s        <action>none</action>\n        <next probability="100" only="none">%d</next>\n      </sequence>\n      <gravity>\n        <next probability="100" only="none">%d</next>\n      </gravity>\n    </animation>\n'
            % (aid, name, x, iv, x, iv, rep, rfrom, f, nxt, fall))

def apply(path, A, write):
    s = io.open(path, encoding='utf-8', newline='').read(); nl = '\r\n' if '\r\n' in s else '\n'
    m = re.search(r'(<png>\s*(?:<!\[CDATA\[)?)([A-Za-z0-9+/=\s]+?)((?:\]\]>)?\s*</png>)', s)
    sheet = Image.open(io.BytesIO(base64.b64decode(m.group(2)))).convert('RGBA')
    ids = dict((n, int(i)) for i, n in re.findall(r'<animation id="(\d+)">\s*<name>([^<]+)</name>', s))
    nid = max(ids.values()) + 1
    for a in A:
        if a[0] not in ids: ids[a[0]] = nid; nid += 1
    start = {}
    rows = sum((len(a[1]) + 7) // 8 for a in A)
    base = sheet.height // TH
    big = Image.new('RGBA', (sheet.width, sheet.height + rows * TH), (0, 0, 0, 0)); big.alpha_composite(sheet); sheet = big
    row = base; add = ''
    for name, ims, iv, rep, rfrom, x, nxt in A:
        first = row * 8; start[name] = first
        for i, c in enumerate(ims): sheet.paste(c, ((first + i) % 8 * TW, (first + i) // 8 * TH))
        row += (len(ims) + 7) // 8
        fr = list(range(first, first + len(ims)))
        nx = ids.get(nxt or name, ids['idle'])
        if nxt is None:                                    # przejscia: nastepna jak w starym bloku albo idle
            nx = ids['idle']
        b = block(ids[name], name, fr, iv, rep, rfrom, x, nx, ids.get('fall', ids['idle'])).replace('\n', nl)
        old = re.search(r'    <animation id="%d">.*?</animation>\r?\n' % ids[name], s, re.S)
        if old:
            if nxt is None:                                # zachowaj stare zakonczenie (np. sen przodem) i czasy
                o = old.group(0)
                body = re.sub(r'(<sequence[^>]*>)(.*?)(\s*<action>)', lambda mm: mm.group(1) + nl + ''.join('        <frame>%d</frame>%s' % (v, nl) for v in fr).rstrip('\r\n') + mm.group(3), o, flags=re.S)
                s = s.replace(o, body)
            else:
                s = s.replace(old.group(0), b)
        else: add += b
    buf = io.BytesIO(); sheet.save(buf, 'PNG', optimize=True)
    s = s[:m.start(2)] + base64.b64encode(buf.getvalue()).decode('ascii') + s[m.end(2):]
    s = re.sub(r'<tilesy>\d+</tilesy>', '<tilesy>%d</tilesy>' % (sheet.height // TH), s)
    k = s.index('</animations>')                          # wewnetrzna lista animacji (korzen tez nazywa sie <animations>)
    if add: s = s[:k] + nl + add + '  ' + s[k:]
    print(os.path.basename(path), 'rzedy', base, '->', sheet.height // TH, 'animacji +', len(A))
    if write: io.open(path, 'w', encoding='utf-8', newline='').write(s)
    return start

def main():
    write = '--zapisz' in sys.argv
    over = []                                               # warstwy lap: zwierzak, klatka arkusza, obraz
    for who in ['rudka', 'mruczek', 'bela', 'tuptus']:
        st = apply('pets/%s.xml' % who, plan(who), write)
        for anim, ruch, sl in [('hug_in', 'hug-arms', (0, 3)), ('hug_hold', 'hug-arms', (3, 7)), ('hug_out', 'hug-arms', (7, 10)),
                               ('massage_in', 'massage_give-arms', (0, 2)), ('massage', 'massage_give-arms', (2, 8)), ('massage_out', 'massage_give-arms', (8, 10))]:
            n = 'N03' if ruch.startswith('hug') else 'N08'
            for i, im in enumerate(frames(n, who, ruch, sl)): over.append((who, st[anim] + i, im))
    apply('pets/warianty/tuptus-foto.xml', plan('tuptus', True), write)
    # atlas nakladek: tylko pole z trescia, z przesunieciem w komorce
    items = []
    for who, f, im in over:
        bb = im.getbbox()
        if bb: items.append((who, f, im.crop(bb), bb[0], bb[1]))
    W = 1024; x = y = rh = 0; atlas_pos = []
    for it in items:
        w, h = it[2].size
        if x + w > W: x = 0; y += rh + 1; rh = 0
        atlas_pos.append((x, y)); x += w + 1; rh = max(rh, h)
    at = Image.new('RGBA', (W, y + rh), (0, 0, 0, 0)); lines = []
    for (who, f, im, ox, oy), (ax, ay) in zip(items, atlas_pos):
        at.paste(im, (ax, ay)); lines.append('%s %d %d %d %d %d %d %d' % (who, f, ax, ay, im.width, im.height, ox, oy))
    print('nakladki', at.size, len(lines))
    if write:
        at.save('grafika/nakladki.png', optimize=True)
        open('grafika/nakladki.txt', 'w', encoding='ascii').write('\n'.join(lines) + '\n')
main()
