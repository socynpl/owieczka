# Kopia "na czysto" plikow faktycznie uzywanych przez program Owieczka -> C:\Owieczka\#EXPORT
#   program\  = to, co program wczytuje w trakcie dzialania (obok Owieczka.exe) + sam Owieczka.exe
#   zrodla\   = to, z czego tools\build.ps1 buduje exe (pliki .cs z listy kompilacji + zasoby /resource)
#   SPIS.md   = co skopiowano i dlaczego oraz co w folderze glownym nie jest uzywane (naroslo)
# Zasady wczytywania odczytane z kodu (Owieczka.cs, XmlPet.cs, Fireworks.cs, XmasMusic.cs):
#   pets\*.xml (bez podfolderow), pets\warianty\*.xml, pets\pyszczki.txt; dzwieki\<podfolder>\*.wav (bez fajerwerki),
#   dzwieki\fajerwerki\{start,huk-maly,huk-sredni,huk-duzy,trzask,lont}-*.wav; muzyka\**\*.mid|*.midi bez folderu "nieuzywane";
#   brzmienia\: pierwszy alfabetycznie *.sf2. Pliki profilu i dziennikow (owieczka-*.txt) to dane uzytkownika: pomijane.
# Oryginaly sa tylko czytane. Uruchom z C:\Owieczka:  python -I tools\eksport_uzywanych.py
import hashlib, os, re, shutil, sys
from collections import defaultdict
from datetime import datetime
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / '#EXPORT'
if not (ROOT / 'Owieczka.cs').is_file(): sys.exit('To nie jest folder projektu Owieczki: ' + str(ROOT))

def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()

build = (ROOT / 'tools' / 'build.ps1').read_text('utf-8', errors='replace')
cs = list(dict.fromkeys(re.findall(r'(?<=\s)([A-Za-z0-9_]+\.cs)(?=\s|$)', build)))
res = [r.replace('\\', '/') for r in re.findall(r'/resource:([^,\s]+),', build)]
ico = re.findall(r'/win32icon:(\S+)', build)

wybor = {}   # sciezka wzgledna (posix) -> (czesc, powod)
def dodaj(rel, czesc, powod):
    p = ROOT / rel
    if p.is_file(): wybor[(czesc, Path(rel).as_posix())] = powod

# ---- zrodla: kompilacja ----
dodaj('tools/build.ps1', 'zrodla', 'skrypt budowania exe')
for f in cs: dodaj(f, 'zrodla', 'plik kodu z listy kompilacji (tools\\build.ps1)')
for r in res + [i.replace('\\', '/') for i in ico]: dodaj(r, 'zrodla', 'zasób wbudowany w exe (/resource)')

# ---- program: wczytywane w trakcie dzialania ----
dodaj('Owieczka.exe', 'program', 'program')
pets = ROOT / 'pets'
for p in sorted(pets.glob('*.xml')): dodaj(p.relative_to(ROOT), 'program', 'zwierzak wczytywany przy starcie (pets\\*.xml)')
for p in sorted((pets / 'warianty').glob('*.xml')): dodaj(p.relative_to(ROOT), 'program', 'wariant wyglądu (pets\\warianty)')
dodaj('pets/pyszczki.txt', 'program', 'poprawki pyszczków (XmlPet.cs)')
dz = ROOT / 'dzwieki'
for d in sorted(x for x in dz.iterdir() if x.is_dir()):
    if d.name.lower() == 'fajerwerki':
        for pre in ('start-', 'huk-maly-', 'huk-sredni-', 'huk-duzy-', 'trzask-', 'lont-'):
            for p in sorted(d.glob(pre + '*.wav')): dodaj(p.relative_to(ROOT), 'program', 'dźwięk fajerwerków (Fireworks.cs)')
    else:
        for p in sorted(d.glob('*.wav')): dodaj(p.relative_to(ROOT), 'program', 'dźwięk (Fireworks.cs: dzwieki\\<folder>\\*.wav)')
mu = ROOT / 'muzyka'
for p in sorted(mu.rglob('*')):
    if p.is_file() and p.suffix.lower() in ('.mid', '.midi') and 'nieuzywane' not in [x.lower() for x in p.relative_to(mu).parts[:-1]]:
        dodaj(p.relative_to(ROOT), 'program', 'utwór (XmasMusic.cs: muzyka\\**\\*.mid)')
sf2 = sorted((ROOT / 'brzmienia').glob('*.sf2'), key=lambda p: p.name.lower())
if sf2: dodaj(sf2[0].relative_to(ROOT), 'program', 'brzmienia instrumentów (XmasMusic.cs: pierwszy *.sf2)')

# ---- kopia ----
# czyszczenie poprzedniej kopii: pliki znikaja, puste foldery tez (folder otwarty w Eksploratorze zostaje, nie przerywa pracy)
if OUT.exists():
    for c in ('program', 'zrodla'):
        if not (OUT / c).exists(): continue
        for dp, dn, fn in os.walk(OUT / c, topdown=False):
            for f in fn: (Path(dp) / f).unlink()
            try: Path(dp).rmdir()
            except OSError: pass
OUT.mkdir(exist_ok=True)
zle = 0
for (czesc, rel), _ in sorted(wybor.items()):
    src, dst = ROOT / rel, OUT / czesc / rel
    dst.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(src, dst)
    if sha(src) != sha(dst): zle += 1
(OUT / 'program' / 'laboratorium').mkdir(parents=True, exist_ok=True)   # folder wynikow Laboratorium (program sam go tworzy)

# ---- podglad: animacje zwierzakow z pets\*.xml jako male arkusze (podfolder na zwierzaka, po 6 animacji na plik);
#      kazda animacja = wiersz z podpisem i klatkami w kolejnosci z <sequence>. Tylko do ogladania: program czyta same XML.
import base64, io, xml.etree.ElementTree as ET
from PIL import Image, ImageDraw, ImageFont
pod = OUT / 'zrodla' / 'grafika' / 'podglad_xml'; pod.mkdir(parents=True, exist_ok=True)
def czcionka(n, r):
    for f in (n, 'arial.ttf'):
        try: return ImageFont.truetype(f, r)
        except OSError: pass
    return ImageFont.load_default()
F, FB, FS = czcionka('segoeui.ttf', 13), czcionka('segoeuib.ttf', 15), czcionka('segoeui.ttf', 11)
NA_PLIK, W_RZEDZIE, MAKS, OPIS, NUM = 6, 8, 32, 190, 15   # NUM = pasek na numer pod klatka
spis = []
for x in sorted(pets.glob('*.xml')) + sorted((pets / 'warianty').glob('*.xml')):
    r = ET.parse(x).getroot(); im = r.find('{*}image')
    if im is None or not (im.findtext('{*}png') or '').strip(): continue
    raw = base64.b64decode(im.findtext('{*}png'))
    (pod / ((x.stem if x.parent == pets else x.parent.name + '-' + x.stem) + '.png')).write_bytes(raw)   # caly atlas (jeden dlugi PNG)
    atlas = Image.open(io.BytesIO(raw)).convert('RGBA')
    tx, ty = int(im.findtext('{*}tilesx') or 1), int(im.findtext('{*}tilesy') or 1)
    fw, fh = atlas.width // tx, atlas.height // ty
    nazwa = x.stem
    kat = pod / nazwa; kat.mkdir(exist_ok=True)
    anim = []
    for a in r.findall('{*}animations/{*}animation'):
        fr = [int(f.text) for f in a.findall('{*}sequence/{*}frame') if (f.text or '').strip().isdigit()]
        anim.append((a.get('id', '?'), a.findtext('{*}name') or '(bez nazwy)', fr, (a.findtext('{*}start/{*}interval') or '').strip()))
    pliki = []
    for nr, od in enumerate(range(0, len(anim), NA_PLIK), 1):
        grupa = anim[od:od + NA_PLIK]
        wiersze = [max(1, (min(len(fr), MAKS) + W_RZEDZIE - 1) // W_RZEDZIE) for _, _, fr, _ in grupa]
        H = 40 + sum(w * (fh + NUM + 4) + 16 for w in wiersze)
        ark = Image.new('RGBA', (OPIS + W_RZEDZIE * (fw + 4) + 12, H), (250, 248, 242, 255)); d = ImageDraw.Draw(ark)
        d.text((10, 10), '%s · animacje %d–%d z %d' % (nazwa, od + 1, od + len(grupa), len(anim)), font=FB, fill=(36, 60, 55))
        y = 40
        for (aid, an, fr, iv), w in zip(grupa, wiersze):
            d.line((8, y - 6, ark.width - 8, y - 6), fill=(213, 222, 210))
            d.text((10, y), an, font=FB, fill=(36, 98, 82))
            d.text((10, y + 20), 'ID %s · klatek %d%s' % (aid, len(fr), (' · %s ms' % iv) if iv else ''), font=FS, fill=(81, 101, 92))
            if len(fr) > MAKS: d.text((10, y + 36), 'pokazane %d pierwszych' % MAKS, font=FS, fill=(150, 95, 0))
            for k, f in enumerate(fr[:MAKS]):
                cx, cy = OPIS + (k % W_RZEDZIE) * (fw + 4), y + (k // W_RZEDZIE) * (fh + NUM + 4)
                d.rectangle((cx - 1, cy - 1, cx + fw, cy + fh), outline=(205, 214, 203))
                d.rectangle((cx, cy, cx + fw - 1, cy + fh - 1), fill=(0, 0, 0, 0))          # klatka na przezroczystym tle
                if 0 <= f < tx * ty: ark.paste(atlas.crop(((f % tx) * fw, (f // tx) * fh, (f % tx + 1) * fw, (f // tx + 1) * fh)), (cx, cy))
                d.text((cx + 1, cy + fh + 1), str(f), font=FS, fill=(120, 130, 120))           # numer pod klatka
            y += w * (fh + NUM + 4) + 16
        plik = '%02d-%s.png' % (nr, re.sub(r'[^a-z0-9]+', '-', grupa[0][1].lower()).strip('-')[:24] or 'animacje')
        ark.save(kat / plik, optimize=True)
        pliki.append((plik, [g[1] for g in grupa]))
    spis.append((nazwa, x.relative_to(ROOT).as_posix(), len(anim), pliki))
L2 = ['# Podgląd animacji zwierzaków', '',
      'Arkusze wygenerowane z plików `pets\\*.xml` (atlas klatek z pola `<png>` i kolejność klatek z `<sequence>`). Program korzysta z samych plików XML, te PNG są tylko do oglądania i odświeżają się razem z eksportem.', '',
      'W folderze głównym leżą też całe atlasy w jednym długim PNG na zwierzaka (`rudka.png`, `mruczek.png`, `bela.png`, `tuptus.png`, `warianty-tuptus-foto.png`), dokładnie takie jak w XML.', '',
      'Każdy plik w podfolderze to %d animacji. Wiersz animacji ma nazwę, ID z XML, liczbę klatek i odstęp między klatkami. Klatki mają przezroczyste tło, a pod każdą jest jej numer w atlasie (numerowanie wierszami od lewego górnego rogu, %d klatek w wierszu atlasu).' % (NA_PLIK, 8), '']
for nazwa, zr, n, pliki in spis:
    L2 += ['## %s (`%s`, %d animacji)' % (nazwa, zr, n), '']
    L2 += ['- `%s/%s`: %s' % (nazwa, p, ', '.join(nz)) for p, nz in pliki] + ['']
(pod / 'CZYTAJ.md').write_text('\n'.join(L2), encoding='utf-8')

# ---- podzial atlasow z grafika\ na elementy kazdego zwierzaka (nowe pliki; oryginaly tylko czytane) ----
#      nakladki.txt, kocyk.txt: zwierzak = pierwsze pole wiersza; meble, lozko, balia, sceny: zwierzak w nazwie elementu.
ZW = ('rudka', 'mruczek', 'bela', 'tuptus')
dz = OUT / 'zrodla' / 'grafika' / 'podzial_na_zwierzaki'; dz.mkdir(parents=True, exist_ok=True)
licznik = defaultdict(lambda: defaultdict(int))
for nazwa_atl in ('nakladki', 'kocyk', 'meble', 'lozko', 'balia', 'sceny'):
    png, txt = ROOT / 'grafika' / (nazwa_atl + '.png'), ROOT / 'grafika' / (nazwa_atl + '.txt')
    if not (png.is_file() and txt.is_file()): continue
    atl = Image.open(png).convert('RGBA')
    elementy = defaultdict(list)                       # zwierzak -> [(nazwa pliku, obraz)]
    for wiersz in txt.read_text('utf-8-sig').splitlines():
        p_ = wiersz.split()
        if len(p_) < 5: continue
        if p_[0] in ZW and p_[1].isdigit():            # "rudka 416 x y w h ..." (klatka zwierzaka)
            kto, nazwa_el, xywh = p_[0], '%s-klatka-%s' % (nazwa_atl, p_[1]), p_[2:6]
        else:
            tokeny = re.split(r'[-_]', p_[0])
            kto = next((z for z in ZW if z in tokeny), 'wspolne'); nazwa_el, xywh = p_[0], p_[1:5]
        try: x, y, w, h = map(int, xywh)
        except ValueError: continue
        if w <= 0 or h <= 0: continue
        elementy[kto].append((nazwa_el, atl.crop((x, y, x + w, y + h))))
    for kto, lista in elementy.items():
        kat = dz / kto / nazwa_atl; kat.mkdir(parents=True, exist_ok=True)
        for nazwa_el, obraz in lista: obraz.save(kat / (nazwa_el + '.png'))
        licznik[kto][nazwa_atl] = len(lista)
        # arkusz podgladu: elementy wg nazwy, podpisane (z nazwy znika imie i nazwa atlasu), na przezroczystym tle
        lista = sorted(lista, key=lambda e: e[0])
        kol, pad, opis_h = 8, 6, 15
        cw = min(240, max(o.width for _, o in lista)); ch = min(260, max(o.height for _, o in lista))
        rz = (len(lista) + kol - 1) // kol
        ark = Image.new('RGBA', (kol * (cw + pad) + pad, 34 + rz * (ch + opis_h + pad)), (250, 248, 242, 255)); d = ImageDraw.Draw(ark)
        d.text((8, 8), '%s · %s · %d elementów' % (kto, nazwa_atl, len(lista)), font=FB, fill=(36, 60, 55))
        for k, (nazwa_el, obraz) in enumerate(lista):
            o = obraz.copy(); o.thumbnail((cw, ch))
            cx, cy = pad + (k % kol) * (cw + pad), 34 + (k // kol) * (ch + opis_h + pad)
            d.rectangle((cx - 1, cy - 1, cx + cw, cy + ch), outline=(205, 214, 203)); d.rectangle((cx, cy, cx + cw - 1, cy + ch - 1), fill=(0, 0, 0, 0))
            ark.paste(o, (cx + (cw - o.width) // 2, cy + ch - o.height))
            t = re.sub(r'(^|[-_])(%s|mebel|kapiel)(?=[-_])' % kto, '', nazwa_el).strip('-_') or nazwa_el
            while len(t) > 3 and d.textlength(t, font=FS) > cw: t = t[:-2] + '…' if not t.endswith('…') else t[:-2] + '…'
            d.text((cx + 1, cy + ch + 1), t, font=FS, fill=(100, 110, 100))
        ark.save(dz / kto / ('_podglad-' + nazwa_atl + '.png'), optimize=True)
L3 = ['# Atlasy programu podzielone na zwierzaki', '',
      'Elementy wycięte z atlasów `grafika\\nakladki`, `kocyk`, `meble`, `lozko`, `balia` i `sceny` (współrzędne z plików `.txt`). Oryginały się nie zmieniają, a program dalej używa całych atlasów: to tylko kopia do przeglądania i pracy nad grafikami. Odświeża się razem z eksportem.', '',
      '- Elementy zwierzaka rozpoznane po pierwszym polu wiersza (`nakladki.txt`, `kocyk.txt`: klatka z atlasu zwierzaka, plik `<atlas>-klatka-<numer>.png`) albo po imieniu w nazwie elementu (np. `mebel-rudka-table_eat-01`).',
      '- `wspolne\\` = elementy bez zwierzaka (meble, łóżka, balia, woda, piana, dym, dekoracje scen).',
      '- W każdym folderze zwierzaka leży `_podglad-<atlas>.png`: wszystkie jego elementy z tego atlasu na jednym arkuszu, podpisane.', '',
      '| Folder | ' + ' | '.join(('nakladki', 'kocyk', 'meble', 'lozko', 'balia', 'sceny')) + ' |', '|---|' + '---:|' * 6]
for kto in ZW + ('wspolne',):
    L3.append('| `%s` | ' % kto + ' | '.join(str(licznik[kto].get(a_, '—')) for a_ in ('nakladki', 'kocyk', 'meble', 'lozko', 'balia', 'sceny')) + ' |')
(dz / 'CZYTAJ.md').write_text('\n'.join(L3) + '\n', encoding='utf-8')

# ---- dzwieki: czy kod odtwarza je po nazwie (informacyjnie) ----
kod = ''.join((ROOT / f).read_text('utf-8', errors='replace') for f in cs if (ROOT / f).is_file())
lit = set(re.findall(r'"((?:[^"\\\n]|\\.)*)"', kod))
pref = [l for l in lit if len(l) >= 3 and l[-1] in '-_']
def klucz_dzwieku(n):
    n = Path(n).stem; i = n.rfind('-')
    return n[:i] if i > 0 and n[i + 1:].isdigit() else n
niegrane = sorted({klucz_dzwieku(r) for c, r in wybor if c == 'program' and r.startswith('dzwieki/') and '/fajerwerki/' not in r
                   and klucz_dzwieku(r) not in lit and not any(klucz_dzwieku(r).startswith(p) for p in pref)})

# ---- co nie jest uzywane (folder glowny) ----
uzyte = {rel for _, rel in wybor}
POMIN = {'#EXPORT', '.git', 'GitHub'}
def prywatny(rel): n = Path(rel).name.lower(); return n.startswith('owieczka-') and '.txt' in n
nieuzyte = defaultdict(lambda: [0, 0]); czesciowo = defaultdict(lambda: [0, 0, 0, 0]); prywatne = 0
for dp, dn, fn in os.walk(ROOT):
    rd = Path(dp).relative_to(ROOT)
    if rd.parts and rd.parts[0] in POMIN: dn[:] = []; continue
    for f in fn:
        rel = (rd / f).as_posix(); top = rd.parts[0] if rd.parts else '(folder główny)'
        if prywatny(rel): prywatne += 1; continue
        size = (ROOT / rel).stat().st_size
        if rel in uzyte: czesciowo[top][0] += 1; czesciowo[top][1] += size
        else: czesciowo[top][2] += 1; czesciowo[top][3] += size
lista_cs_nieuzyte = sorted(p.name for p in ROOT.glob('*.cs') if p.name not in cs)
graf_nieuzyte = sorted(p.relative_to(ROOT).as_posix() for p in (ROOT / 'grafika').rglob('*') if p.is_file() and p.relative_to(ROOT).as_posix() not in uzyte)

def mb(b): return ('%.1f MB' % (b / 1048576)) if b >= 104858 else ('%d kB' % max(1, round(b / 1024)))
licz = defaultdict(lambda: [0, 0])
for (c, rel) in wybor: licz[c][0] += 1; licz[c][1] += (ROOT / rel).stat().st_size
L = ['# Owieczka — pliki faktycznie używane przez program', '',
     'Kopia z %s (oryginały w `C:\\Owieczka` są nietknięte). Odświeżanie: `python -I tools\\eksport_uzywanych.py` w `C:\\Owieczka`.' % datetime.now().strftime('%Y-%m-%d %H:%M'), '',
     '| Część | Pliki | Rozmiar | Co to jest |', '|---|---:|---:|---|',
     '| `program\\` | %d | %s | gotowy do uruchomienia: `Owieczka.exe` i to, co program wczytuje w trakcie działania |' % (licz['program'][0], mb(licz['program'][1])),
     '| `zrodla\\` | %d | %s | to, z czego buduje się exe: `tools\\build.ps1`, pliki kodu z listy kompilacji i zasoby wbudowane w exe |' % (licz['zrodla'][0], mb(licz['zrodla'][1])), '',
     'Wszystkie kopie sprawdzone sumą SHA-256: %s.' % ('zgodne' if zle == 0 else 'NIEZGODNE: %d' % zle), '',
     '## Skąd wiadomo, co jest używane', '',
     '- **Kod i zasoby:** lista plików `.cs` i parametrów `/resource` w `tools\\build.ps1`. Grafiki gry są wbudowane w exe (atlasy z `grafika\\`).',
     '- **Zwierzaki:** `pets\\*.xml` (wszystkie z folderu, bez podfolderów), `pets\\warianty\\*.xml` (wygląd foto Tuptusia) i `pets\\pyszczki.txt`. Postaci w XML to gotowe klatki: gra nie składa ich z części (`czesci\\` służy tylko narzędziom i AnimaStudio).',
     '- **Dźwięki:** `dzwieki\\<podfolder>\\*.wav` oraz w `dzwieki\\fajerwerki` tylko pliki zaczynające się od `start-`, `huk-maly-`, `huk-sredni-`, `huk-duzy-`, `trzask-` i `lont-`.',
     '- **Muzyka:** `muzyka\\**\\*.mid` bez folderu `nieuzywane`.',
     '- **Brzmienia:** tylko pierwszy alfabetycznie plik `.sf2` z `brzmienia\\` (%s).' % (sf2[0].name if sf2 else 'brak'),
     '- **Laboratorium:** pusty folder `laboratorium\\` na zrzuty (program sam go tworzy).',
     '- Profil i dzienniki zwierzaków (`owieczka-*.txt`) to dane użytkownika, które program tworzy sam, więc nie są tu kopiowane.',
     '- **Podział atlasów:** `zrodla\\grafika\\podzial_na_zwierzaki\\` zawiera elementy nakładek, kocyka, mebli, łóżka, balii i scen rozdzielone na zwierzaki i elementy wspólne (kopie do przeglądania).',
     '- **Podgląd:** `zrodla\\grafika\\podglad_xml\\<zwierzak>\\` zawiera arkusze animacji (po 6 na plik) wygenerowane z `pets\\*.xml` (tylko do oglądania, program ich nie czyta).', '']
if niegrane:
    L += ['### Dźwięki wczytywane, ale bez odwołania po nazwie w kodzie', '',
          'Program je wczytuje (są w kopii), ale w kodzie nie ma ich nazwy ani wzorca nazwy. Prawdopodobnie nigdy nie grają: ' + ', '.join('`' + n + '`' for n in niegrane) + '.', '']
L += ['## Co w `C:\\Owieczka` nie jest używane przez program (naroslo)', '',
      'Liczone tylko dla uruchomienia i budowania programu. Narzędzia, AnimaStudio, katalog grafik i zamówione grafiki są potrzebne do pracy nad grafikami, ale sam program z nich nie korzysta.', '',
      '| Folder | Używane | Nieużywane |', '|---|---:|---:|']
for top, (nu, su, nn, sn) in sorted(czesciowo.items(), key=lambda q: -q[1][3]):
    L.append('| `%s` | %s | %s |' % (top, ('%d (%s)' % (nu, mb(su))) if nu else '—', ('%d (%s)' % (nn, mb(sn))) if nn else '—'))
L += ['', 'Foldery `GitHub` (kopia do publikacji) i `#EXPORT` pominięte. Pliki profilu i dzienników (%d) pominięte bez czytania.' % prywatne, '']
if lista_cs_nieuzyte:
    L += ['### Pliki kodu w folderze głównym spoza listy kompilacji', '', ', '.join('`' + n + '`' for n in lista_cs_nieuzyte), '']
if graf_nieuzyte:
    L += ['### Pliki w `grafika\\`, których exe nie wbudowuje (%d)' % len(graf_nieuzyte), ''] + ['- `' + g + '`' for g in graf_nieuzyte] + ['']
L += ['## Pełna lista skopiowanych plików', '']
for c in ('program', 'zrodla'):
    L += ['### `%s\\`' % c, '']
    grupy = defaultdict(list)
    for (cz, rel), powod in sorted(wybor.items()):
        if cz == c: grupy[powod].append(rel)
    for powod, pl in grupy.items():
        L.append('- **%s** (%d): ' % (powod, len(pl)) + ', '.join('`' + p + '`' for p in pl))
    L.append('')
(OUT / 'SPIS.md').write_text('\n'.join(L), encoding='utf-8')
print('program: %d plikow, zrodla: %d plikow, niezgodne: %d, dzwieki bez odwolania: %d' % (licz['program'][0], licz['zrodla'][0], zle, len(niegrane)))
