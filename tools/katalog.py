# Katalog grafik Owieczki: jeden plik HTML ze wszystkimi grafikami projektu,
# z ruchomymi animacjami zwierzakow i lista brakujacych grafik.
# Uzycie (z C:\Owieczka):
#   Owieczka.exe --katalog KATALOG          (zapisuje grafiki rysowane w kodzie)
#   python -I tools/katalog.py KATALOG [wyjscie.html]
import sys, io, os, re, base64, glob, html, json
from PIL import Image

KAT = sys.argv[1]
OUT = sys.argv[2] if len(sys.argv) > 2 else 'katalog-grafik.html'
E = html.escape

def uri(im, lossless=True, q=85, maxw=None):
    im = im.convert('RGBA')
    if maxw and im.width > maxw: im = im.resize((maxw, int(im.height * maxw / im.width)), Image.LANCZOS)
    b = io.BytesIO()
    if lossless: im.save(b, 'WEBP', lossless=True, method=6)
    else: im.save(b, 'WEBP', quality=q, method=6)
    return 'data:image/webp;base64,' + base64.b64encode(b.getvalue()).decode('ascii')

PL = {'idle': 'stoi', 'walk': 'chodzi', 'run': 'biegnie', 'turn': 'obraca się', 'wave': 'macha', 'jump': 'podskakuje',
      'look': 'rozgląda się', 'wait': 'czeka', 'review': 'ogląda z bliska', 'fall': 'spada', 'land': 'ląduje', 'drag': 'niesiony',
      'stomp': 'tupie', 'leap': 'skacze', 'sniff': 'węszy', 'sleep': 'śpi', 'eat': 'je', 'curl': 'zwija się', 'lie': 'leży', 'sit_front': 'siedzi przodem', 'sit': 'siedzi bokiem', 'greet': 'wita się',
      'dizzy': 'kręci mu się w głowie', 'hug': 'przytula', 'kiss': 'całuje', 'pee': 'siusiu', 'poop': 'kupka', 'throw': 'rzuca',
      'hit': 'oberwał', 'shy': 'wstydzi się', 'shake': 'otrzepuje się', 'stink': 'czuje smrodek', 'bury': 'zakopuje', 'kick': 'kopie',
      'dance': 'tańczy', 'ask': 'pyta', 'talk': 'mówi', 'think': 'myśli', 'nod': 'kiwa głową (tak)', 'headshake': 'kręci głową (nie)',
      'sad': 'smutek', 'proud': 'duma', 'huff': 'obraża się', 'whisper': 'szepcze', 'listen': 'słucha', 'gaze': 'wypatruje',
      'write': 'pisze dziennik', 'nuzzle_give': 'wtula nosek', 'nuzzle_get': 'daje się wtulić', 'tickle_give': 'łaskocze', 'sit_lean': 'siedzi oparty o partnera',
      'walk_paired': 'spacer we dwoje', 'serenade': 'śpiewa serenadę', 'gift_give': 'wręcza prezent', 'gift_get': 'dostaje prezent', 'lullaby': 'kołysanka',
      'feed_give': 'karmi malucha', 'protect': 'broni malucha', 'hurt': 'boli po upadku', 'climb_down': 'schodzi w dół', 'hug_in': 'przytula (początek)',
      'hug_hold': 'przytula', 'hug_out': 'przytula (koniec)', 'bath': 'kąpie się w balii', 'massage_in': 'masuje (początek)', 'massage': 'masuje',
      'massage_out': 'masuje (koniec)', 'lie_belly': 'leży na brzuchu', 'tickle_in': 'łaskotany (początek)', 'tickle': 'łaskotany', 'tickle_out': 'łaskotany (koniec)',
      'push_away': 'odpycha', 'adult_carry': 'niesie malucha', 'baby_carried': 'niesiony maluch', 'baby_ride': 'maluch jedzie na grzbiecie',
      'expect_idle': 'czeka na młode', 'expect_walk': 'chodzi z brzuszkiem', 'expect_sit': 'siedzi z brzuszkiem', 'expect_lie': 'leży z brzuszkiem'}
SOUL = {'ask', 'talk', 'think', 'nod', 'headshake', 'sad', 'proud', 'huff', 'whisper', 'listen', 'gaze', 'write'}

def read_pet(path):
    s = io.open(path, encoding='utf-8', errors='replace').read()
    m = re.search(r'<png>\s*(?:<!\[CDATA\[)?([A-Za-z0-9+/=\s]+?)(?:\]\]>)?\s*</png>', s)
    sheet = Image.open(io.BytesIO(base64.b64decode(m.group(1))))
    tx = int(re.search(r'<tilesx>(\d+)</tilesx>', s).group(1)); ty = int(re.search(r'<tilesy>(\d+)</tilesy>', s).group(1))
    title = (re.search(r'<title>([^<]*)</title>', s) or re.search(r'<petname>([^<]*)', s))
    info = re.search(r'<info>(.*?)</info>', s, re.S)
    anims = []
    for am in re.finditer(r'<animation id="(\d+)">(.*?)</animation>', s, re.S):
        body = am.group(2); name = re.search(r'<name>([^<]+)', body).group(1).strip()
        seq = re.search(r'<sequence[^>]*>(.*?)</sequence>', body, re.S)
        fr = [int(v) for v in re.findall(r'<frame>(\d+)</frame>', seq.group(1) if seq else '')]
        iv = re.search(r'<start>.*?<interval>(\d+)</interval>', body, re.S)
        if fr: anims.append((name, fr, int(iv.group(1)) if iv else 150))
    return dict(sheet=sheet, tx=tx, ty=ty, tw=sheet.width // tx, th=sheet.height // ty, title=title.group(1) if title else os.path.basename(path),
                info=re.sub(r'<[^>]+>|&[a-z]+;', ' ', info.group(1)).strip() if info else '', anims=anims, path=path)

sheets = []          # obrazy arkuszy (JS odwoluje sie po numerze)
def add_sheet(im):
    sheets.append(uri(im)); return len(sheets) - 1

parts = []
nav = []
def section(id_, title, intro=''):
    nav.append((id_, title))
    parts.append('<section id="%s"><h2>%s</h2>%s' % (id_, E(title), ('<p class="intro">%s</p>' % intro) if intro else ''))
def end(): parts.append('</section>')

def anim_cell(si, pet, frames, ms, label, sub='', scale=1.0):
    fx = ','.join('%d,%d' % ((f % pet['tx']) * pet['tw'], (f // pet['tx']) * pet['th']) for f in frames)
    w, h = pet['tw'], pet['th']
    return ('<figure class="a"><div class="spr" style="width:%dpx;height:%dpx;--s:%s" data-s="%d" data-f="%s" data-ms="%d" data-w="%d" data-h="%d"></div>'
            '<figcaption><b>%s</b>%s</figcaption></figure>') % (int(w * scale), int(h * scale), scale, si, fx, ms, w, h, E(label), ('<span>%s</span>' % E(sub)) if sub else '')

# ------------------------------------------------------------------ zwierzaki
PETS = [('pets/rudka.xml', 'Rudka', 'lisica'), ('pets/mruczek.xml', 'Mruczek', 'kot'), ('pets/tuptus.xml', 'Tuptuś', 'jeż, wygląd rysunkowy (domyślny)'),
        ('pets/bela.xml', 'Bela', 'owieczka, wygląd rysunkowy (nowa)'), ('pets/warianty/tuptus-foto.xml', 'Tuptuś realistyczny', 'jeż, wariant do wyboru w ustawieniach')]
total_anims = 0
section('zwierzaki', 'Zwierzaki i ich animacje',
        'Każda animacja odtwarza się tutaj z prawdziwego arkusza zwierzaka, w tej samej kolejności klatek i z tym samym tempem co w programie. '
        'Złotą ramką oznaczone są gesty Duszy (mowa, myślenie, reakcje w rozmowie, pisanie dziennika).')
for path, name, kind in PETS:
    if not os.path.exists(path): continue
    p = read_pet(path); si = add_sheet(p['sheet']); total_anims += len(p['anims'])
    parts.append('<div class="pet"><h3>%s <small>%s · %d animacji · %d klatek w arkuszu %d×%d</small></h3>' %
                 (E(name), E(kind), len(p['anims']), len(set(f for a in p['anims'] for f in a[1])), p['tw'], p['th']))
    if p['info']: parts.append('<p class="info">%s</p>' % E(p['info']))
    parts.append('<div class="grid">')
    for an, fr, ms in p['anims']:
        cell = anim_cell(si, p, fr, ms, PL.get(an, an), '%s · %d kl.' % (an, len(fr)))
        if an in SOUL: cell = cell.replace('<figure class="a">', '<figure class="a soul">')
        parts.append(cell)
    parts.append('</div></div>')
end()

# ------------------------------------------------------------------ grafiki rysowane w kodzie
rows = [l.split('|') for l in io.open(os.path.join(KAT, 'lista.txt'), encoding='utf-8-sig').read().splitlines() if l.strip()]
def code_cells(sec, scale_max=260):
    out = []
    for r in rows:
        if r[0] != sec: continue
        files = r[3].split(','); ims = [Image.open(os.path.join(KAT, f)).convert('RGBA') for f in files]
        w, h = ims[0].size
        if len(ims) == 1:
            out.append('<figure class="c"><img src="%s" style="max-width:%dpx"><figcaption><b>%s</b>%s</figcaption></figure>' %
                       (uri(ims[0]), scale_max, E(r[1]), ('<span>%s</span>' % E(r[2])) if r[2] else ''))
        else:
            strip = Image.new('RGBA', (w * len(ims), h), (0, 0, 0, 0))
            for i, im in enumerate(ims): strip.paste(im, (i * w, 0))
            si = add_sheet(strip); sc = min(1.0, scale_max / float(max(w, h)))
            fake = dict(tx=len(ims), tw=w, th=h)
            out.append(anim_cell(si, fake, list(range(len(ims))), int(r[4]) or 150, r[1], r[2], sc).replace('<figure class="a">', '<figure class="a c">'))
    return ''.join(out)

section('przedmioty', 'Przedmioty na pulpicie', 'Rysowane w kodzie (Props.cs, Skarby.cs, Dreams.cs). Każdy pokazany w kolejnych stanach; ruchome są te, które w programie się animują.')
parts.append('<div class="grid wide">%s</div>' % code_cells('przedmioty'))
parts.append('<h3>Skarby</h3><p class="intro">Znajdowane, wykopywane i wymieniane u kreta handlarza; trafiają do skrzyni.</p><div class="grid">%s</div>' % code_cells('skarby'))
end()

# ------------------------------------------------------------------ sceny z paczek N04, N10, N11, N12 i lapki (grafika/sceny.png, nakladki.png)
if os.path.exists('grafika/sceny.txt'):
    sc_at = Image.open('grafika/sceny.png').convert('RGBA'); sc_cells = {}
    for l in open('grafika/sceny.txt', encoding='ascii'):
        t = l.split()
        if len(t) == 5: sc_cells[t[0]] = sc_at.crop((int(t[1]), int(t[2]), int(t[1]) + int(t[3]), int(t[2]) + int(t[4])))
    def sc_anim(names, label, sub, ms=150, smax=170):
        ims = [sc_cells[n] for n in names if n in sc_cells]
        if not ims: return ''
        w, h = ims[0].size; strip = Image.new('RGBA', (w * len(ims), h), (0, 0, 0, 0))
        for i, im in enumerate(ims): strip.paste(im, (i * w, 0))
        si = add_sheet(strip); k = min(1.0, smax / float(max(w, h)))
        return anim_cell(si, dict(tx=len(ims), tw=w, th=h), list(range(len(ims))), ms, label, sub, k).replace('<figure class="a">', '<figure class="a c">')
    def seq(pre, n): return ['%s%02d' % (pre, i) for i in range(1, n + 1)]
    section('sceny', 'Sceny: domek, ognisko, narodziny, chwila we dwoje',
            'Rysunki z paczek N04, N10, N11 i N12 (arkusz grafika/sceny.png). W programie pokazywane w osobnych okienkach nad zwierzakami.')
    g = []
    g.append(sc_anim(['domek-budowa-%02d' % i for i in range(1, 10)], 'domek: budowa', '9 etapów (fundament → okienko)', 600))
    g.append(sc_anim(['domek-gotowy', 'domek-noca', 'domek-otwarty'], 'domek gotowy', 'dzień · noc ze światłem · otwarty, gdy ktoś w środku', 900))
    g.append(sc_anim(['domek-gotowy', 'drzwi-zamkniete', 'drzwi-zamkniete-swiatlo'], 'drzwi domku', 'chwila we dwoje: zamknięte, w nocy ze światłem', 900))
    g.append(sc_anim(seq('zawieszka-', 2), 'zawieszka „Nie przeszkadzać!”', 'na drzwiach domku', 400))
    g.append(sc_anim(seq('ogien-plomien-', 8), 'ognisko: płomień', 'styl „Nowe rysunkowe” (Opcje → Ognisko)', 110))
    g.append(sc_anim(['ogien-swieze-polano', 'ogien-nadpalone-polano', 'ogien-zar'], 'ognisko: podstawa', 'świeże polano · nadpalone · żar', 900))
    g.append(sc_anim(seq('ogien-dym-', 4), 'ognisko: dym', 'po zgaśnięciu', 250))
    g.append(sc_anim(seq('bocian-lot-', 6), 'bocian leci', 'narodziny', 110))
    g.append(sc_anim(seq('bocian-opuszcza-', 4), 'bocian opuszcza zawiniątko', '', 220))
    g.append(sc_anim(seq('zawiniatko-', 3), 'zawiniątko', '', 500))
    g.append(sc_anim(seq('gniazdko-', 3), 'gniazdko', '', 500))
    g.append(sc_anim(seq('kapusta-', 3), 'kapusta', 'maluch wychodzi z kapusty', 600))
    g.append(sc_anim(seq('chmurka-serduszek-', 4), 'chmurka serduszek', 'chwila we dwoje, styl 1', 220))
    g.append(sc_anim(seq('krzaczek-', 6), 'trzęsący się krzaczek', 'chwila we dwoje', 140))
    for n in sorted(x for x in sc_cells if x.startswith('uszy-')):
        g.append(sc_anim([n], 'uszy nad krzaczkiem', n[5:], 1000, 90))
    for n in sorted(x for x in sc_cells if x.startswith('prezent-')):
        g.append(sc_anim([n], 'prezent przy zalotach', n[8:], 1000, 60))
    parts.append('<div class="grid wide">%s</div>' % ''.join(g))
    if os.path.exists('grafika/nakladki.txt'):
        na = Image.open('grafika/nakladki.png').convert('RGBA'); by = {}
        for l in open('grafika/nakladki.txt', encoding='ascii'):
            t = l.split()
            if len(t) == 8: by.setdefault(t[0], []).append(na.crop((int(t[2]), int(t[3]), int(t[2]) + int(t[4]), int(t[3]) + int(t[5]))))
        cells = []
        for pet, ims in sorted(by.items()):
            w = max(i.width for i in ims); h = max(i.height for i in ims)
            strip = Image.new('RGBA', (w * len(ims), h), (0, 0, 0, 0))
            for i, im in enumerate(ims): strip.paste(im, (i * w, 0))
            si = add_sheet(strip)
            cells.append(anim_cell(si, dict(tx=len(ims), tw=w, th=h), list(range(len(ims))), 200, pet, '%d warstw łapek' % len(ims), min(2.0, 90.0 / max(w, h))).replace('<figure class="a">', '<figure class="a c">'))
        parts.append('<h3>Łapki nad partnerem</h3><p class="intro">Osobna warstwa (grafika/nakladki.png) rysowana nad drugim zwierzakiem przy przytulaniu, masażu i łaskotaniu.</p><div class="grid">%s</div>' % ''.join(cells))
    end()

section('lampki', 'Lampki i kable', 'Rodzaje żarówek (w programie mrugają według wybranego trybu) i rodzaje kabli. Rysowane w kodzie (LightStyles.cs).')
parts.append('<div class="grid wide">%s</div><h3>Kable</h3><div class="grid wide">%s</div>' % (code_cells('lampki', 300), code_cells('kable', 300)))
end()

section('ikonki', 'Ikonki nad głową i drobiazgi',
        'Ikonki pokazują emocje i myśli zwierzaków w dymku nad głową. Rysowane w dymku z pliku grafika/ikony-emocji.png. Drobiazgi to małe okienka, które pojawiają się w czasie zabaw.')
parts.append('<div class="grid icons">%s</div><h3>Drobiazgi</h3><div class="grid">%s</div>' % (code_cells('ikonki', 80), code_cells('drobiazgi', 160)))
end()

section('pogoda', 'Pogoda: śnieg i deszcz',
        'Wygląd płatków śniegu do wyboru w menu Ozdoby → Śnieg → Wygląd płatków (rysowane w kodzie, Snow.cs). Do tego grafiki deszczu z parasolkami (grafika/pogoda.png, Pogoda.cs).')
parts.append('<div class="grid wide">%s</div>' % code_cells('pogoda', 360))
end()

# ------------------------------------------------------------------ pliki graficzne
section('pliki', 'Pliki graficzne projektu', 'Obrazki zapisane w projekcie jako pliki: baner instalatora, grafika na GitHub i plansze. Program ich nie wczytuje.')
parts.append('<div class="grid files">')
for f in sorted(glob.glob('grafika/*.png')) + sorted(glob.glob('*.png')):
    im = Image.open(f); big = os.path.getsize(f) > 200000
    parts.append('<figure class="f"><img src="%s"><figcaption><b>%s</b><span>%d×%d px · %d KB</span></figcaption></figure>' %
                 (uri(im, lossless=not big, maxw=900), E(f.replace('\\', '/')), im.width, im.height, os.path.getsize(f) // 1024))
parts.append('</div>'); end()

section('zrodla', 'Materiały źródłowe (części z ChatGPT)',
        'Z tych zestawów skrypty w czesci/_skrypty składają klatki zwierzaków. Poniżej podglądy całych zestawów.')
parts.append('<div class="grid files">')
for f in ['czesci/zamowione/podglad.png', 'czesci/zamowione/tuptus/podglad.png', 'czesci/zamowione/tuptus-rysunkowy/podglad.png', 'czesci/zamowione/bela-rysunkowa/podglad.png']:
    if not os.path.exists(f): continue
    im = Image.open(f)
    n = len([x for x in glob.glob(os.path.join(os.path.dirname(f), '**', '*.png'), recursive=True)])
    parts.append('<figure class="f big"><img src="%s"><figcaption><b>%s</b><span>%d plików PNG w zestawie</span></figcaption></figure>' %
                 (uri(im, lossless=False, maxw=1100), E(os.path.dirname(f).replace('\\', '/')), n))
parts.append('</div>'); end()

# ------------------------------------------------------------------ eSheep
# ------------------------------------------------------------------ propozycje
PROP = [
 ('Ruchy, które dziś są zastępowane innymi', [
  ('wysoki', 'Schodzenie z wysokości', 'Wszyscy', 'Gdy zwierzak sam schodzi z okna, powoli opada, przebierając nogami jak w chodzie. Lepiej wyglądałoby zsuwanie się albo wspinanie w dół.', 'Tył albo profil, 4 klatki w pętli.'),
  ('wysoki', 'Ból po zrzuceniu', 'Wszyscy', 'Po upadku z dużej wysokości zwierzak tylko ma zawroty głowy i ikonkę spirali. Brakuje lądowania na pupie, rozcierania guza i łez.', '6 klatek z przodu.'),
  ('średni', 'Kąpiel w balii', 'Wszyscy', 'Balia z wodą i kaczuszką stoi na pulpicie, ale zwierzaka nie widać w środku: tylko otrząsa się obok.', 'Zwierzak siedzący w wodzie (bez dolnej części), 4 klatki, piana.'),
  ('średni', 'Ubieranie choinki i budowa domku', 'Wszyscy', 'Zwierzaki wieszają ozdoby i budują domek, ale robią to gestem zakopywania.', 'Wspinanie się na palce z bombką; niesienie deski; stukanie młotkiem.'),
  ('niski', 'Grzanie się przy ognisku', 'Wszyscy', 'Przy ognisku zwierzaki już siadają, ale nie wyciągają łapek do ognia.', 'Profil, łapki wyciągnięte do ognia, 4 klatki.'),
  ('niski', 'Podlewanie rośliny', 'Wszyscy', 'Roślina rośnie i można ją podlać, ale bez widocznej konewki.', 'Konewka jako część plus 4 klatki podlewania.'),
 ]),
 ('Gotowe grafiki, których program jeszcze nie używa', [
  ('wysoki', 'Arkusz przedmiotów 4×4', 'Przedmioty', 'grafika/przedmioty-4x4.png ma rysunkowe miski (z karmą, pustą i z wodą), kuwetę, budę, balię z pianą, choinkę w doniczce, prezenty, sanki, flagę, medale, bębenek, dzwonki, ramkę i bałwana. Miska i balia nadal są rysowane w kodzie.', 'Nic nie trzeba rysować: wyciąć pola 256×256 i podpiąć w Props.cs.'),
  ('niski', 'Ikonki skarbów w oknie skrzyni', 'Ikonki przedmiotów', 'Atlas ikony-emocji.png ma już rysunkowe monetę, patyk, kamień, kość, kiełek i kryształ (w dymkach), ale okno skrzyni rysuje proste kształty. Brakuje tylko ikonki wełny.', '1 ikona 48×48 (wełna); reszta to podpięcie atlasu.'),
 ]),
 ('Przedmioty w stylu rysunkowym', [
  ('wysoki', 'Kocyk', 'Przedmiot', 'Dziś to płaski pasek w kratkę, mało czytelny. Przydałby się kocyk z fałdami, także w wersji, na której śpi zwierzak.', 'Około 46×30 punktów w programie; rysunek 4× większy.'),
  ('wysoki', 'Ognisko', 'Przedmiot', 'Płomienie i żar są rysowane prostymi plamami. Rysunkowe płomienie (6–8 klatek) pasowałyby do zwierzaków.', 'Polana, kamienie i osobny pasek płomieni.'),
  ('średni', 'Domek', 'Przedmiot', 'Wnętrze jest szarym prostokątem. Brakuje drzwi, wnętrza z posłaniem i światła w okienku nocą.', '9 etapów budowy jak teraz, plus wnętrze.'),
  ('średni', 'Pozostałe przedmioty', 'Przedmioty', 'Skrzynia, roślina (4 etapy i jabłka), bączek, list i jabłko są rysowane w kodzie, innym stylem niż zwierzaki. Miski i balię ma już arkusz przedmiotów 4×4.', 'Jeden zestaw w stylu Rudki i Mruczka, PNG z przezroczystym tłem.'),
 ]),
 ('Dodatki', [
  ('niski', 'Szaliki dla każdej postaci', 'Dodatki', 'Czapki są już rysunkowe dla wszystkich czworga (grafika/czapki.png). Szalik ma tylko Tuptuś, przemalowywany na wybrany kolor.', 'Szalik z przodu i z profilu dla każdej postaci.'),
 ]),
]
section('propozycje', 'Propozycje brakujących grafik',
        'Na podstawie porównania tego, o co prosi kod, z tym, co mają arkusze, i tego, jak grafiki wyglądają obok siebie. Priorytet to moja ocena.')
for title, items in PROP:
    parts.append('<h3>%s</h3><table><thead><tr><th>Priorytet</th><th>Grafika</th><th>Dla</th><th>Dlaczego</th><th>Co zamówić</th></tr></thead><tbody>' % E(title))
    for pr, what, who, why, spec in items:
        parts.append('<tr><td><span class="pr %s">%s</span></td><td><b>%s</b></td><td>%s</td><td>%s</td><td>%s</td></tr>' %
                     ({'wysoki': 'hi', 'średni': 'mid', 'niski': 'lo'}[pr], pr, E(what), E(who), E(why), E(spec)))
    parts.append('</tbody></table>')
end()

count_code = len(rows)
CSS = '''
:root{--bg:#f6f3ee;--card:#fff;--ink:#2b2622;--mute:#7a7068;--line:#e6dfd6;--acc:#c0623b;--soul:#d9a441;--chk:#ece6dd}
*{box-sizing:border-box}body{margin:0;font:15px/1.5 "Segoe UI",system-ui,sans-serif;background:var(--bg);color:var(--ink)}
header{padding:40px 48px 24px;background:linear-gradient(135deg,#fbe9d9,#e9f0f7)}
header h1{margin:0 0 6px;font-size:34px;letter-spacing:-.5px}header p{margin:0;color:var(--mute)}
.stats{display:flex;gap:28px;margin-top:18px;flex-wrap:wrap}.stats div{font-size:13px;color:var(--mute)}.stats b{display:block;font-size:26px;color:var(--ink)}
nav{position:sticky;top:0;z-index:5;background:rgba(246,243,238,.94);backdrop-filter:blur(6px);border-bottom:1px solid var(--line);padding:10px 48px;display:flex;gap:18px;flex-wrap:wrap}
nav a{color:var(--ink);text-decoration:none;font-size:14px}nav a:hover{color:var(--acc)}
nav label{margin-left:auto;font-size:13px;color:var(--mute);cursor:pointer}
main{padding:8px 48px 64px;max-width:1500px}
section{margin-top:40px}h2{font-size:24px;margin:0 0 6px;border-bottom:2px solid var(--acc);display:inline-block;padding-bottom:2px}
h3{font-size:18px;margin:26px 0 8px}h3 small{font-weight:400;color:var(--mute);font-size:13px;margin-left:8px}
.intro,.info{color:var(--mute);max-width:900px;margin:6px 0 12px}.info{font-style:italic}
.pet{background:var(--card);border:1px solid var(--line);border-radius:14px;padding:6px 20px 18px;margin:18px 0}
.grid{display:flex;flex-wrap:wrap;gap:10px}
figure{margin:0;background:var(--chk);background-image:linear-gradient(45deg,#e3dcd1 25%,transparent 25%,transparent 75%,#e3dcd1 75%),linear-gradient(45deg,#e3dcd1 25%,transparent 25%,transparent 75%,#e3dcd1 75%);background-size:16px 16px;background-position:0 0,8px 8px;border-radius:10px;padding:8px 8px 0;display:flex;flex-direction:column;align-items:center;border:1px solid var(--line)}
body.dark figure{background-color:#2e3440;background-image:none}
figure img{display:block;max-width:100%;height:auto;image-rendering:auto}
.icons figure img{image-rendering:pixelated}
figcaption{background:var(--card);margin:8px -8px 0;align-self:stretch;padding:5px 8px 6px;border-radius:0 0 10px 10px;font-size:12.5px;text-align:center;line-height:1.3}
figcaption b{display:block;font-weight:600}figcaption span{color:var(--mute);font-size:11.5px}
figure.a{width:118px}figure.a.c{width:auto;min-width:118px}.soul{border:2px solid var(--soul)}
.spr{background-repeat:no-repeat}
.files figure{max-width:440px}.files figure.big{max-width:720px}
table{border-collapse:collapse;width:100%;background:var(--card);border-radius:12px;overflow:hidden;border:1px solid var(--line);font-size:14px}
th{background:#f0e9df;text-align:left;font-weight:600;padding:9px 12px}td{padding:9px 12px;border-top:1px solid var(--line);vertical-align:top}
.pr{display:inline-block;padding:1px 9px;border-radius:20px;font-size:12px;font-weight:600}.pr.hi{background:#f6d4c6;color:#8a2f0f}.pr.mid{background:#f3e5bf;color:#6b5210}.pr.lo{background:#dbe7d3;color:#2f5520}
footer{padding:24px 48px;color:var(--mute);font-size:12.5px;border-top:1px solid var(--line)}
'''
JS = '''
const S=%s;const els=[...document.querySelectorAll('.spr')];
els.forEach(e=>{const sc=parseFloat(e.style.getPropertyValue('--s'))||1;e.style.backgroundImage='url('+S[+e.dataset.s]+')';
 const f=e.dataset.f.split(',').map(Number);e._f=[];for(let i=0;i<f.length;i+=2)e._f.push([f[i],f[i+1]]);e._i=0;e._t=0;e._ms=+e.dataset.ms||150;e._sc=sc;
 const im=new Image();im.onload=()=>{e.style.backgroundSize=(im.width*sc)+'px '+(im.height*sc)+'px';};im.src=S[+e.dataset.s];
 if(sc<1||sc>1)e.style.imageRendering='pixelated';show(e);});
function show(e){const p=e._f[e._i];e.style.backgroundPosition=(-p[0]*e._sc)+'px '+(-p[1]*e._sc)+'px';}
let run=true;function tick(t){if(run)for(const e of els){if(t-e._t>=e._ms){e._t=t;e._i=(e._i+1)%%e._f.length;show(e);}}requestAnimationFrame(tick);}requestAnimationFrame(tick);
document.getElementById('stop').onchange=e=>{run=!e.target.checked};document.getElementById('dark').onchange=e=>document.body.classList.toggle('dark',e.target.checked);
'''
doc = ('<!DOCTYPE html><html lang="pl"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">'
       '<title>Owieczka – katalog grafik</title><style>%s</style></head><body>'
       '<header><h1>Owieczka – katalog grafik</h1><p>Wszystkie grafiki używane w programie: zwierzaki z animacjami, rzeczy rysowane w kodzie, pliki i materiały źródłowe. Na końcu propozycje brakujących grafik.</p>'
       '<div class="stats"><div><b>%d</b>zwierzaków z arkuszami</div><div><b>%d</b>animacji zwierzaków</div><div><b>%d</b>grafik rysowanych w kodzie</div><div><b>%d</b>propozycji</div></div></header>'
       '<nav>%s<label><input type="checkbox" id="dark"> ciemne tło</label><label><input type="checkbox" id="stop"> zatrzymaj animacje</label></nav><main>%s</main>'
       '<footer>Wygenerowano skryptem tools/katalog.py z plików projektu C:\\Owieczka. Grafiki rysowane w kodzie zapisał program uruchomiony z przełącznikiem --katalog.</footer>'
       '<script>%s</script></body></html>') % (
    CSS, len([1 for p, _, _ in PETS if os.path.exists(p)]), total_anims, count_code, sum(len(i) for _, i in PROP),
    ''.join('<a href="#%s">%s</a>' % (i, E(t)) for i, t in nav), ''.join(parts), JS % json.dumps(sheets))
io.open(OUT, 'w', encoding='utf-8').write(doc)
print(OUT, len(doc) // 1024, 'KB,', len(sheets), 'arkuszy')
# sekcja "Do poprawy" (grafiki niepasujace stylem obok gotowych zamiennikow) - tools/katalog_poprawki.py
import subprocess, sys as _sys
subprocess.call([_sys.executable, '-I', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'katalog_poprawki.py'), OUT])
