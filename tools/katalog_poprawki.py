# (wywolywane automatycznie na koncu tools/katalog.py)
# Dopisuje do katalog-grafik.html sekcje "Do poprawy": obecne grafiki, ktore nie pasuja stylem,
# obok gotowych grafik z projektu, ktorymi mozna je zastapic. Uruchamiane z C:\Owieczka.
import sys, io, re, html, base64
from PIL import Image

SRC = sys.argv[1] if len(sys.argv) > 1 else 'katalog-grafik.html'
E = html.escape
t = io.open(SRC, encoding='utf-8').read()

# usun poprzednia wersje sekcji (skrypt mozna puszczac wielokrotnie)
t = re.sub(r'<section id="do-poprawy">.*?</section>', '', t, flags=re.S)
t = t.replace('<a href="#do-poprawy">Do poprawy: styl</a>', '')

def uri(im, maxw=None):
    im = im.convert('RGBA')
    bb = im.getbbox()
    if bb: im = im.crop(bb)
    if maxw and max(im.size) > maxw:
        s = maxw / float(max(im.size)); im = im.resize((max(1, int(im.width * s)), max(1, int(im.height * s))), Image.LANCZOS)
    b = io.BytesIO(); im.save(b, 'WEBP', lossless=True, method=6)
    return 'data:image/webp;base64,' + base64.b64encode(b.getvalue()).decode('ascii')

# --- obecne grafiki z katalogu (po podpisie)
i = t.index('const S=[')
S = re.findall(r'"data:image/webp;base64,([A-Za-z0-9+/=]+)"', t[i:])
a, b = t.index('<section id="przedmioty">'), t.index('<section id="pogoda">')
cur = {}
for m in re.finditer(r'<figure[^>]*>(.*?)</figure>', t[a:b], re.S):
    body = m.group(1)
    name = html.unescape(re.search(r'<b>(.*?)</b>', body).group(1))
    im = re.search(r'<img src="(data:image/[^"]+)"', body)
    if im:
        cur[name] = Image.open(io.BytesIO(base64.b64decode(im.group(1).split(',', 1)[1])))
    else:
        sp = re.search(r'data-s="(\d+)" data-f="([0-9,]+)"[^>]*data-w="(\d+)" data-h="(\d+)"', body)
        s, f, w, h = int(sp.group(1)), [int(x) for x in sp.group(2).split(',')], int(sp.group(3)), int(sp.group(4))
        sheet = Image.open(io.BytesIO(base64.b64decode(S[s])))
        cur[name] = sheet.crop((f[0], f[1], f[0] + w, f[1] + h))

# --- gotowe grafiki z projektu
P44 = Image.open('grafika/przedmioty-4x4.png')
def cell(c, r): return P44.crop((c * 256, r * 256, c * 256 + 256, r * 256 + 256))
ICO = 'czesci/zamowione/ikony-i-dodatki/ikony-48x48/'
KRET = 'czesci/zamowione/kret-handlarz/stoisko/czesci/'
NW = 'grafika/na-wprost/'          # przedmioty z arkusza 4x4 przerobione na widok na wprost (grafika/na-wprost/na_wprost.py)
def f(p): return Image.open(p)
PR = 'czesci/zamowione/propozycje-katalogu/propozycje/'      # propozycje wstawione do programu (grafika/przedmioty.png)
ZP = 'czesci/zamowione/propozycje-katalogu/z-projektu/'

def fig(im, cap, sub='', size=120):
    return ('<figure class="c"><img src="%s" style="max-width:%dpx;max-height:%dpx"><figcaption><b>%s</b>%s</figcaption></figure>'
            % (uri(im, size * 2), size, size, E(cap), ('<span>%s</span>' % E(sub)) if sub else ''))

# (stan, element, [obecne], [gotowe], skad, co zrobic)
#  stan: ok = gotowe do podpiecia, part = gotowe czesciowo, none = brak, trzeba zamowic
ROWS = [
 ('ok', 'Miska', [('miska 0', 'pusta'), ('miska 4', 'pełna')],
  [(f(NW + 'miska-pusta.png'), 'pusta'), (f(NW + 'miska-z-karma.png'), 'z karmą'), (f(NW + 'miska-z-woda.png'), 'z wodą')],
  'grafika/na-wprost/miska-*.png (z grafika/przedmioty-4x4.png, 1. rząd, spłaszczone do widoku na wprost)',
  'Podpiąć w Props.cs. Dziś miska wygląda jak apteczka. Pośrednie poziomy karmy (1/4–3/4) można pokazać, obniżając kopczyk karmy.'),
 ('ok', 'Balia', [('balia 0', 'pusta'), ('balia 3', 'pełna')],
  [(f(NW + 'balia.png'), 'z pianą')],
  'grafika/na-wprost/balia.png (z grafika/przedmioty-4x4.png, 2. rząd, pole 2, spłaszczony brzeg)',
  'Podpiąć w Props.cs. Gotowa jest tylko pełna balia; pustą można uzyskać, chowając pianę albo zostawić obecną.'),
 ('done', 'Skarby w skrzyni', [('patyk', ''), ('kamień', ''), ('moneta', ''), ('kość', ''), ('nasiono', ''), ('kryształ', ''), ('wełna', '')],
  [(f(ICO + 'stick.png'), 'patyk'), (f(ICO + 'stone.png'), 'kamień'), (f(KRET + 'moneta.png'), 'moneta'), (f(ICO + 'bone.png'), 'kość'),
   (f(ICO + 'seed.png'), 'kiełek'), (f(ICO + 'gem.png'), 'kryształ')],
  'czesci/zamowione/ikony-i-dodatki/ikony-48x48/ (te same co w dymkach), moneta z kret-handlarz/stoisko/czesci/moneta.png',
  'Wstawione: ikonki z dymków, moneta kreta i rysunkowa wełna (też w pamiątkach, które zwierzaki noszą).'),
 ('done', 'Jabłko z deszczu jabłek', [('jabłko', 'pikselowe')],
  [(f(ICO + 'apple.png'), 'jabłko')],
  'czesci/zamowione/ikony-i-dodatki/ikony-48x48/apple.png',
  'Wstawione: rysunkowe jabłko, kęsy wycinają półkola z prawej strony.'),
 ('done', 'Kopczyk ziemi', [('kopczyk ziemi', 'po zakopaniu skarbu')],
  [(f(KRET + 'kopiec-przod.png'), 'kopiec')],
  'grafika/kret.png, pole 31 (przód kopca kreta)',
  'Wstawione: kopczyk to przednia część kopca, z którego wychodzi kret.'),
 ('part', 'Domek', [('domek 4', 'w budowie'), ('domek 9', 'gotowy')],
  [(f(NW + 'buda.png'), 'buda'), (f(PR + 'domek-02-szkielet.png'), 'szkic: szkielet'), (f(PR + 'domek-04-front.png'), 'szkic: front'), (f(PR + 'domek-06-pelny.png'), 'szkic: gotowy')],
  'grafika/na-wprost/buda.png (z grafika/przedmioty-4x4.png, 2. rząd, pole 1, bez bocznej ścianki)',
  'Pasuje jako gotowy domek. Nie ma 9 etapów budowy: można odsłaniać budę od dołu w trakcie budowania albo zamówić etapy.'),
 ('done', 'Choinka', [('choinka 0', 'bez ozdób'), ('choinka 33', 'ubrana')],
  [(f(ZP + 'choinka-rysunkowa.png'), 'rysunkowa'), (f(ZP + 'choinka-klasyczna.png'), 'klasyczna')],
  'grafika/choinka-rysunkowa.png, choinka-klasyczna.png, choinka-ozdoby.png',
  'Już w programie: dwa warianty drzewka i 33 etapy ubierania z rysunkowymi ozdobami.'),
 ('done', 'Kocyk', [('kocyk', '')], [(f(PR + 'kocyk-rozlozony.png'), 'rozłożony'), (f(PR + 'kocyk-przymiarka.png'), 'ze śpiącą Rudką')],
  'czesci/zamowione/propozycje-katalogu/kocyk-animacja/ (12 etapów przykrywania i 8 klatek oddechu dla każdego zwierzaka)',
  'Wstawione: zwierzak śpi we własnej animacji snu, a przykrycie z paczki jest dopasowane do każdej klatki snu i oddycha razem z nim (tools/kocyk.py). Pod kocykiem śpi jeden zwierzak naraz.'),
 ('none', 'Ognisko', [('ognisko 100', 'pali się'), ('ognisko 0', 'wygasłe')], [], '—', 'Zamówić polana i kamienie z obrysem oraz osobny pasek rysunkowych płomieni (6–8 klatek).'),
 ('done', 'Rakietka', [('rakietka', 'w programie')], [(f(PR + 'rakietka.png'), 'rakietka'), (f(PR + 'iskra.png'), 'iskra')],
  'grafika/przedmioty.png (z czesci/zamowione/propozycje-katalogu)', 'Wstawione: po podpaleniu iskra biegnie po loncie.'),
 ('done', 'Skrzynia', [('skrzynia', 'w programie')], [(f(PR + 'skrzynia-zamknieta.png'), 'zamknięta'), (f(PR + 'skrzynia-otwarta.png'), 'otwarta')],
  'grafika/przedmioty.png', 'Wstawione: oba stany w tej samej skali, otwarta po kliknięciu.'),
 ('done', 'Roślina i jabłonka', [('roslina 0', 'kiełek'), ('roslina 2', 'drzewko'), ('roslina 5', 'jabłonka')],
  [(f(PR + 'roslina-01-kielek.png'), 'kiełek'), (f(PR + 'roslina-02-sadzonka.png'), 'sadzonka'), (f(PR + 'roslina-03-mlode-drzewko.png'), 'drzewko'), (f(PR + 'roslina-04-jablonka.png'), 'jabłonka'), (f(PR + 'owoc-jablko.png'), 'jabłko')],
  'grafika/przedmioty.png', 'Wstawione: 4 etapy z doniczką tej samej szerokości, 1–3 jabłka doklejane według liczby owoców.'),
 ('done', 'Bączek', [('baczek lezy', 'leży')], [(f(ZP + 'baczek-lezy.png'), 'leży'), (f(ZP + 'baczek-wiruje.png'), 'wiruje')],
  'grafika/baczek-klatki.png', 'Już w programie: leży i 7 klatek wirowania.'),
 ('done', 'List', [('list', 'od zwierzaka')], [(f(PR + 'kartka.png'), 'kartka'), (f(PR + 'koperta.png'), 'koperta')],
  'grafika/przedmioty.png', 'Wstawione: okno listu to kartka z tekstem, z kopertą w rogu.'),
 ('done', 'Ślady pazurów', [('ślady pazurów', 'na oknie')], [(f(PR + 'slady-pazurow.png'), 'propozycja')],
  'czesci/zamowione/propozycje-katalogu/propozycje/slady-pazurow.png', 'Wstawione: zadrapania na oknie po drapaniu.'),
]

LBL = {'done': ('w programie', 'done'), 'ok': ('gotowe', 'ok'), 'part': ('częściowo', 'part'), 'none': ('brak, zamówić', 'none')}
n_ok = sum(1 for r in ROWS if r[0] == 'ok'); n_part = sum(1 for r in ROWS if r[0] == 'part'); n_none = sum(1 for r in ROWS if r[0] == 'none')
out = ['<section id="do-poprawy"><h2>Do poprawy: grafiki niepasujące stylem</h2>',
       '<p class="intro">Wzorem jest styl Rudki, Mruczka, Beli i rysunkowego Tuptusia: ciemnobrązowy obrys, miękkie cieniowanie, '
       'pastelowe kolory. Poniżej obecne grafiki, które od niego odstają (płaskie, bez obrysu albo pikselowe), obok gotowych grafik z projektu, '
       'którymi można je zastąpić. %d już wymieniono w programie, %d ma gotowy zamiennik, %d częściowy, %d trzeba zamówić.</p>' % (sum(1 for r in ROWS if r[0] == 'done'), n_ok, n_part, n_none),
       '<p class="intro"><b>Kamera patrzy na wprost.</b> Zwierzaki i przedmioty widać z ich wysokości, z boku albo z przodu, '
       'więc przedmiot nie może pokazywać wnętrza ani górnej płaszczyzny (owalu brzegu miski, dachu z boku, bocznej ścianki). '
       'Miski, balię i budę z arkusza 4×4 (rysowane lekko z góry) przerobiłem skryptem grafika/na-wprost/na_wprost.py: '
       'owale brzegu są spłaszczone, a buda jest prosto z przodu. Nowe grafiki trzeba zamawiać od razu w tym widoku.</p>'
       '<p class="intro">Pasują i nie wymagają zmian: ikonki nad głową, parasolki, krople i kałuże, rudzik, piłka, czapki i kret handlarz. '
       'Realistyczny Tuptuś i pikselowe płatki śniegu mają inny styl, ale z wyboru w ustawieniach.</p>',
       '<table class="cmp"><thead><tr><th>Stan</th><th>Element</th><th>Teraz w programie</th><th></th><th>Gotowa grafika w projekcie</th><th>Co zrobić</th></tr></thead><tbody>']
for st, name, now, ready, src, todo in ROWS:
    lbl, cls = LBL[st]
    nowh = ''.join(fig(cur[k], k, s, 96) for k, s in now)
    rdh = ''.join(fig(im, c, '', 96) for im, c in ready) if ready else '<span class="none-txt">brak gotowej grafiki</span>'
    out.append('<tr class="%s"><td><span class="st %s">%s</span></td><td><b>%s</b></td><td><div class="grid">%s</div></td><td class="arr">→</td>'
               '<td><div class="grid">%s</div>%s</td><td>%s</td></tr>'
               % (cls, cls, lbl, E(name), nowh, rdh, ('<div class="src">%s</div>' % E(src)) if src != '—' else '', E(todo)))
out.append('</tbody></table></section>')
SEC = ''.join(out)

CSS = ('<style>.cmp td{vertical-align:middle}.cmp .grid{gap:6px}.cmp figure.c{width:auto}.cmp figure img{margin:auto}'
       '.cmp .arr{font-size:26px;color:var(--acc);text-align:center;padding:0 4px}.cmp .src{font-size:11.5px;color:var(--mute);margin-top:6px;max-width:420px}'
       '.st{display:inline-block;padding:1px 9px;border-radius:20px;font-size:12px;font-weight:600;white-space:nowrap}'
       '.st.done{background:#cfe3f3;color:#1f4a6e}.st.ok{background:#dbe7d3;color:#2f5520}.st.part{background:#f3e5bf;color:#6b5210}.st.none{background:#f6d4c6;color:#8a2f0f}'
       '.none-txt{color:var(--mute);font-style:italic;font-size:13px}</style>')
if '.cmp td{vertical-align' not in t:
    t = t.replace('</head>', CSS + '</head>', 1)

t = t.replace('<section id="propozycje">', SEC + '<section id="propozycje">', 1)
t = t.replace('<a href="#propozycje">', '<a href="#do-poprawy">Do poprawy: styl</a><a href="#propozycje">', 1)
io.open(SRC, 'w', encoding='utf-8', newline='').write(t)
print('ok', n_ok, n_part, n_none, len(SEC))
