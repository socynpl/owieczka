# Prompty do ChatGPT: brakujące animacje i obrazki

Ten plik ma gotowe prompty do wklejenia w ChatGPT. Opis potrzeb jest w [propozycje-i-grafika.md](propozycje-i-grafika.md).

Obrazy wzorcowe są w folderze [grafika-wzory](grafika-wzory/):

| Plik | Co to jest |
|---|---|
| `rudka-wzor.png`, `mruczek-wzor.png`, `tuptus-wzor.png` | wzór postaci w komórce 192 × 208 |
| `*-klatki.png` | kilka klatek z różnych animacji (do pilnowania stylu) |
| `bela-arkusz.png` | wszystkie klatki owieczki Beli (pixel art) |

## Jak używać

1. **Najlepiej w tej samej rozmowie, w której powstał zwierzak.** ChatGPT zna wtedy obraz bazowy i układ atlasu. W nowej rozmowie dołącz `*-wzor.png` i `*-klatki.png` danego zwierzaka.
2. Wklej **prompt pakietu** zwierzaka. ChatGPT zrobi wszystkie nowe rzędy naraz.
3. Jeśli zrobi je źle albo pominie któryś rząd, popraw go **promptem pojedynczego rzędu**. Te prompty są krótkie, bo odwołują się do postaci z rozmowy.
4. Gotowe pliki **przeciągnij do tej rozmowy** z Claude. Może to być rozszerzony arkusz albo osobne paski PNG z przezroczystym tłem. Dopiszę je do arkuszy i podepnę pod zachowania zamiast obecnych zastępstw.

Wszystkie animacje mają ten sam układ:

- 8 kolumn, komórki **192 × 208 px**;
- tło **#FF00FF** (wycinane), postać **zwrócona w lewo** (program sam ją odbija);
- łapki zawsze na tej samej wysokości.

Nowe rzędy dopisujemy **pod istniejącymi 21 rzędami (0–20)**, więc numeracja zaczyna się od 21.

> **Siku i kupa:** w promptach jest wyraźnie napisane, że ChatGPT **nie rysuje** ani kałuży, ani kupki. Rysuje tylko pozę: przykucnięcie, minę i ulgę. Resztę dorysowuje program. Dzięki temu poza jest kreskówkowa i grzeczna, a ChatGPT nie powinien odmówić. Gdyby jednak odmówił, użyj zamienników z sekcji „Gdy ChatGPT odmawia”.

---

## 1. Rudka (lisiczka)

### Prompt pakietu

```
Rozszerz arkusz animacji peta Rudka (pet_id "rudka") o nowe rzędy, dopisane pod istniejącymi 21 rzędami (czyli rzędy 21–30).
Zachowaj dokładnie ten sam układ atlasu: 8 kolumn, komórki 192x208, ta sama skala postaci, ta sama linia podłoża (łapki ok. 8 px nad dolną krawędzią komórki), ten sam styl: czysta ilustracja 2D, miękki cel-shading, ciemnobrązowy kontur #34201A.
Postać: Rudka – urocza antropomorficzna lisiczka chibi na dwóch łapach, rude futro #EC7626, kremowy pyszczek i brzuszek #FFEED6, ciemnobrązowe łapki, uszy z ciemnymi czubkami i brzoskwiniowym wnętrzem, jeden puszysty ogon z białym koniuszkiem, duże czarne oczy z błyskiem, pyszczek "ω", brzoskwiniowe rumieńce, turkusowy szalik #22AAA0. Nic więcej nie nosi. Użyj załączonych obrazów wzorcowych jako źródła wyglądu.
Każdy rząd generuj jako pasek na płaskim tle #FF00FF i wyodrębnij do przezroczystego PNG (chroma key, despill, walidacja krawędzi). Puste sloty zostaw przezroczyste. Wszystkie rzędy z kierunkiem: zwrócona W LEWO.
Żadnych różowo-fioletowych odcieni bliskich #FF00FF w postaci (rumieńce i uszy brzoskwiniowe).

Nowe rzędy:
21 hug-left (6 klatek) – przytulanie: robi krok w lewo, rozkłada łapki, obejmuje niewidocznego przyjaciela przed sobą (łapki wyciągnięte w lewo, lekko zgięte, jakby kogoś obejmowała), zamknięte szczęśliwe oczy, lekkie kołysanie na boki; ostatnie 2 klatki tworzą pętlę kołysania
22 kiss-left (4 klatki) – całus: wyciąga szyję i główkę w lewo, zmrużone oczy, ściągnięte usteczka w dzióbek, ostatnia klatka – odsuwa się z dużym rumieńcem i uśmiechem
23 pee (4 klatki) – siku: lekko przykuca z ogonkiem uniesionym do góry, rozgląda się nieśmiało, potem zamyka oczy z ulgą i delikatnym rumieńcem; NIE rysuj żadnej cieczy, kałuży ani anatomii – tylko poza i mina, w stylu grzecznej kreskówki
24 poop (4 klatki) – kupa: przykuca nisko, ogon wysoko w górę, zaciśnięte oczka i nadęte policzki z wysiłku, na końcu ulga i zadowolona mina; NIE rysuj żadnej kupy ani anatomii – tylko poza i mina, grzeczna kreskówka
25 throw-left (5 klatek) – rzut śnieżką: nabiera łapką śnieg z ziemi, zamach łapką za głowę, rzut do przodu w lewo, wyprostowanie; łapka w klatce wyrzutu jest PUSTA (śnieżkę dorysuje program), żadnych efektów ruchu
26 hit (3 klatki) – trafiona śnieżką: zaskoczenie z zamkniętymi oczami i grudką białego śniegu na pyszczku, odchylenie do tyłu, otrząśnięcie z uśmiechem
27 shy (3 klatki) – wstyd: zasłania pyszczek łapkami i odwraca główkę, mocny brzoskwiniowy rumieniec, ogon owinięty wokół nóżek
28 shake (4 klatki) – otrzepywanie się jak mokry pies: futro i ogon rozwichrzone raz w lewo, raz w prawo, oczy zamknięte; bez kropel i efektów
29 stink (3 klatki) – fuj: wącha nosem przy ziemi w lewo, potem odskakuje do tyłu, zatyka nosek łapką i krzywi się z językiem na wierzchu
30 bury (4 klatki) – zakopywanie: odwrócona plecami do widza w lewo, grzebie tylnymi łapkami w ziemi, ogon w górze; żadnej ziemi ani efektów, tylko ruch łapek; pętla

Na końcu pokaż arkusz kontrolny z opisanymi rzędami i zapisz finalny spritesheet-extended.png (8 kolumn x 31 rzędów) oraz zaktualizowany manifest.
```

### Prompty pojedynczych rzędów

Wklejaj w tej samej rozmowie. Zamień tylko numer i opis z listy w prompcie pakietu.

```
Popraw/wygeneruj tylko rząd 21 hug-left dla Rudki: 6 klatek, ta sama postać, skala, linia podłoża i styl co w poprzednich rzędach, komórki 192x208, tło #FF00FF, zwrócona w lewo. Ruch: przytulanie – robi krok w lewo, rozkłada łapki i obejmuje niewidocznego przyjaciela przed sobą, zamknięte szczęśliwe oczy, lekkie kołysanie; ostatnie 2 klatki to pętla kołysania. Wyodrębnij do przezroczystego PNG i pokaż pasek.
```

---

## 2. Mruczek (kotek)

Wygląd z obecnych klatek: szary pręgowany kotek chibi na dwóch łapach, ciemniejsze pręgi na głowie, łapkach i ogonie, biały pyszczek, pierś i brzuszek, różowe wnętrze uszu, duże oczy z błyskiem, turkusowy szalik. Program sam przekolorowuje szalik, dlatego w promptach zostaje turkusowy.

### Prompt pakietu

```
Rozszerz arkusz animacji peta Mruczek (pet_id "mruczek") o nowe rzędy, dopisane pod istniejącymi 21 rzędami (rzędy 21–30).
Ten sam układ: 8 kolumn, komórki 192x208, ta sama skala, ta sama linia podłoża (łapki ok. 8 px nad dolną krawędzią), ten sam styl: czysta ilustracja 2D, miękki cel-shading, ciemny kontur.
Postać: Mruczek – uroczy szary pręgowany kotek chibi, chodzi na dwóch łapach, futro jasnoszare (#A7A7AC) z ciemnoszarymi pręgami (#5E5E66) na czole, łapkach i ogonie, biały pyszczek, pierś i brzuszek, łososiowe wnętrze uszu (nie różowo-fioletowe), duże ciemne oczy z białym błyskiem, mały nosek, pyszczek "ω", długi pręgowany ogon, turkusowy szalik #22AAA0. Nic więcej nie nosi. Użyj załączonych obrazów wzorcowych.
Każdy rząd jako pasek na płaskim #FF00FF, wyodrębniony do przezroczystego PNG. Puste sloty przezroczyste. Kierunek: zwrócony W LEWO.

Nowe rzędy:
21 hug-left (6 klatek) – przytulanie: krok w lewo, rozkłada łapki, obejmuje niewidocznego przyjaciela przed sobą, zamknięte szczęśliwe oczy, ociera się główką, lekkie kołysanie; ostatnie 2 klatki to pętla
22 kiss-left (4 klatki) – całus: wyciąga główkę w lewo, zmrużone oczy, "dzióbek", na końcu odsuwa się zadowolony z rumieńcem
23 pee (4 klatki) – siku: przykuca nisko jak kot w kuwecie, ogon prosto do góry, skupiona mina, potem ulga z zamkniętymi oczami; NIE rysuj żadnej cieczy ani anatomii – tylko poza, grzeczna kreskówka
24 poop (4 klatki) – kupa: przykuca nisko, ogon w górze, zaciśnięte oczka z wysiłku, potem zadowolona mina; NIE rysuj żadnej kupy ani anatomii – tylko poza
25 throw-left (5 klatek) – rzut śnieżką: nabiera śnieg łapką, zamach, rzut do przodu w lewo; łapka w klatce wyrzutu PUSTA, bez efektów
26 hit (3 klatki) – trafiony śnieżką: grudka śniegu na pyszczku, zaskoczenie, otrząśnięcie z uszami po sobie
27 shy (3 klatki) – wstyd: zasłania pyszczek łapkami, odwraca główkę, rumieniec, ogon owinięty wokół nóżek
28 shake (4 klatki) – otrzepywanie się: futro i ogon nastroszone raz w lewo, raz w prawo, oczy zamknięte; bez kropel
29 stink (3 klatki) – fuj: wącha ziemię w lewo, odskakuje z wygiętym grzbietem i nastroszonym ogonem, krzywi się
30 bury (4 klatki) – zakopywanie jak kot: odwrócony tyłem w lewo, grzebie przednimi i tylnymi łapkami, ogon w górze, pętla; bez ziemi i efektów

Na końcu arkusz kontrolny z opisanymi rzędami, finalny spritesheet-extended.png (8 x 31) i manifest.
```

### Prompt pojedynczego rzędu

```
Popraw/wygeneruj tylko rząd 30 bury dla Mruczka: 4 klatki, ta sama postać, skala, linia podłoża i styl co poprzednio, komórki 192x208, tło #FF00FF, zwrócony w lewo. Ruch: kot zakopuje – odwrócony tyłem w lewo, grzebie łapkami w ziemi, ogon w górze, pętla; bez ziemi i efektów. Wyodrębnij do przezroczystego PNG i pokaż pasek.
```

---

## 3. Tuptuś (jeż, styl fotorealistyczny)

Tuptuś ma inny styl niż reszta (realistyczne zdjęcie jeża) i chodzi na czterech łapach. Pozy są więc „jeżowe”: zamiast obejmowania łapkami jest wtulanie się bokiem. Brakuje mu też tańca i kopnięcia, które mają Rudka i Mruczek.

### Prompt pakietu

```
Rozszerz arkusz animacji peta Tuptuś (pet_id "tuptu") o nowe rzędy, dopisane pod istniejącymi 21 rzędami (rzędy 21–32).
Zachowaj dokładnie ten sam układ atlasu (8 kolumn, komórki 192x208), tę samą skalę jeża, tę samą linię podłoża (łapki ok. 8 px nad dolną krawędzią), to samo światło i ten sam fotorealistyczny styl jak w kanonicznym obrazie bazowym: żywy jeż europejski, brązowo-kremowe kolce, płowy pyszczek, czarne oczka, wyraźny czarny nosek. Bez akcesoriów.
Każdy rząd jako pasek na płaskim #FF00FF, wyodrębniony do przezroczystego PNG (chroma key, despill, walidacja). Puste sloty przezroczyste. Kierunek: profil W LEWO.

Nowe rzędy:
21 hug-left (6 klatek) – przytulanie: podchodzi w lewo i wtula się bokiem i noskiem w niewidocznego przyjaciela, przymknięte oczka, kolce przygładzone (zadowolony), lekkie kołysanie; ostatnie 2 klatki to pętla
22 kiss-left (4 klatki) – całus: wyciąga nosek w lewo i delikatnie "cmoka", przymknięte oczka, na końcu cofa się zadowolony
23 pee (4 klatki) – siku: zatrzymuje się, lekko przysiada na tylnych łapkach, rozgląda się, przymyka oczka z ulgą; NIE rysuj żadnej cieczy ani anatomii – tylko poza
24 poop (4 klatki) – kupa: przysiada nisko na tylnych łapkach, kolce lekko nastroszone, zmrużone oczka, potem rozluźnienie; NIE rysuj żadnej kupy ani anatomii – tylko poza
25 throw-left (5 klatek) – "rzut" śnieżką: popycha noskiem w lewo niewidoczną kulkę śniegu (pchnięcie z podrzutem głowy); przed nim nic nie rysuj, program dorysuje śnieżkę
26 hit (3 klatki) – trafiony śnieżką: grudka białego śniegu na kolcach, wzdrygnięcie, otrząśnięcie
27 shy (3 klatki) – wstyd: chowa nosek pod siebie, częściowo zwija się w kulkę i zerka jednym oczkiem
28 shake (4 klatki) – otrzepywanie się: kolce rozwichrzone na boki, ciało kołysze się szybko; bez kropel
29 stink (3 klatki) – fuj: węszy przy ziemi w lewo, nagle odskakuje do tyłu, kolce nastroszone, kicha
30 bury (4 klatki) – grzebanie: odwrócony tyłem w lewo, grzebie tylnymi łapkami w podłożu, pętla; bez ziemi i efektów
31 kick-left (6 klatek) – kopnięcie piłki: rozbieg, pchnięcie noskiem i przednią łapką w lewo, zatrzymanie (piłkę dorysuje program)
32 dance (8 klatek) – taniec: podskakuje w miejscu, kręci się w kółko, kiwa głową w rytm, pętla

Na końcu arkusz kontrolny z opisanymi rzędami i finalny spritesheet-extended.png (8 x 33) oraz manifest.
```

---

## 4. Bela (owieczka, pixel art)

Bela nie jest arkuszem PNG. Jest rysowana w kodzie piksel po pikselu (44 × 36 px, patrzy w **prawo**). Od ChatGPT potrzebuję **wzorów póz w pixel arcie**, które potem przerysuję do kodu. Dołącz `grafika-wzory/bela-arkusz.png`.

```
Na podstawie załączonego arkusza owieczki Bela narysuj nowe pozy w IDENTYCZNYM stylu pixel art.
Bela: biała puszysta owieczka (wełna #FFFFFF z jasnoszarym cieniowaniem), ciemnografitowa główka i nóżki (#2E2630), biały kosmyk wełny na czubku głowy, różowe policzki i uszy, czerwona obróżka ze złotym dzwoneczkiem, ciemny kontur. Patrzy w PRAWO.
Każda klatka dokładnie 44x36 pikseli w siatce, powiększona 8x bez wygładzania (nearest neighbor), ostre piksele, ta sama paleta co w załączniku, bez antyaliasingu, płaskie jasnoniebieskie tło #8EC8F0 jak w załączniku, klatki w jednym rzędzie z odstępem 2 pikseli (w skali 1x).

Pozy (po 2–3 klatki każda, w jednym obrazie, rząd na pozę):
1 przytulanie – opiera się bokiem i główką o kogoś po prawej, zamknięte oczy (^^), mały rumieniec
2 całus – wyciąga główkę w prawo, oczy zamknięte, malutkie serduszko nad głową w ostatniej klatce
3 siku – lekko przykucnięta na tylnych nóżkach, oczy zamknięte z ulgą (bez żadnej cieczy)
4 kupa – przykucnięta nisko, zaciśnięte oczka (><), potem zadowolona (bez żadnej kupy)
5 rzut śnieżką – zamach główką w dół i w górę (nabiera i podrzuca), bez śnieżki
6 wstyd – odwrócona główka, duży rumieniec
7 otrzepywanie – wełna rozwichrzona na boki
```

---

## 5. Przedmioty do nowych pomysłów

Styl jak Rudka i Mruczek: płaska ilustracja 2D, miękki cel-shading, ciemny kontur. Wszystkie przedmioty mieszczą się w jednym obrazie z siatką bez napisów.

```
Narysuj zestaw przedmiotów do aplikacji z uroczymi zwierzątkami na pulpit. Styl: czysta ilustracja 2D chibi, miękki cel-shading, wyraźny ciemnobrązowy kontur #34201A, ograniczona ciepła paleta, czytelne w małym rozmiarze (ok. 64 px), widok z boku/lekko z przodu, każdy przedmiot stoi na niewidocznej linii podłoża.
Układ: siatka 4 kolumny x 4 rzędy, komórki 256x256, po jednym wyśrodkowanym przedmiocie na komórkę, płaskie tło #FF00FF, bez napisów, cieni na tle, ramek i siatki. Żadnych odcieni bliskich #FF00FF w przedmiotach. Wyodrębnij do przezroczystego PNG.

Kolejność (od lewej, rzędami):
1 miska z karmą (pełna, chrupki), 2 ta sama miska pusta, 3 miska z wodą, 4 kuweta z piaskiem,
5 drewniana budka dla zwierzaka z czerwonym daszkiem, 6 mała wanienka z pianą i bańkami, 7 mała choinka w doniczce (bez lampek – dodaje je program), 8 trzy paczki prezentowe ułożone w stosik,
9 drewniane sanki widziane z boku, 10 flaga mety w szachownicę na patyku, 11 złoty medal na wstążce, 12 srebrny i brązowy medal obok siebie,
13 mały bębenek z pałeczkami, 14 dzwonki świąteczne ze wstążką, 15 drewniana ramka na zdjęcie (pusty środek przezroczysty), 16 bałwan z trzech kul z marchewką i szalikiem
```

---

## 6. Grafika programu

### Ikona programu

```
Zaprojektuj ikonę aplikacji "Owieczka" na podstawie załączonej owieczki Bela (pixel art). Pokaż główkę Beli z przodu: ciemnografitowa buzia, biały puszysty kosmyk wełny na czubku, różowe policzki, duże oczy, czerwona obróżka ze złotym dzwoneczkiem widoczna u dołu, wokół główki biała wełna.
Pixel art, ostre piksele bez wygładzania, ta sama paleta co w załączniku. Kompozycja kwadratowa 1024x1024, przezroczyste tło, główka wypełnia ok. 85% kadru, czytelna nawet zmniejszona do 16x16. Bez napisów.
Dodatkowo wersja uproszczona 32x32 pikseli (powiększona 16x), gdzie każdy piksel jest przemyślany do małego rozmiaru.
```

### Baner instalatora (500 × 78, robimy 2× większy)

```
Zaprojektuj poziomy baner 1000x156 px do instalatora aplikacji z uroczymi zwierzątkami na pulpit. Lewa połowa: spokojne, ciemnogranatowe nocne tło (#1C243A) bez żadnych elementów (tu program wypisze tytuł). Prawa połowa: zimowa scenka – śnieżna linia podłoża u dołu, padające płatki śniegu, girlanda kolorowych lampek choinkowych zwisająca łukiem z góry, a na śniegu cztery postacie w czapkach Mikołaja: biała pikselowa owieczka (z załącznika), szary pręgowany kotek, ruda lisiczka w szaliku i jeż. Postacie małe (wysokość ok. 70% baneru), stoją obok siebie, radosne.
Styl: ilustracja 2D, miękkie światło lampek, bez napisów, bez logo. Płynne przejście między połowami.
```

### Obrazek do udostępniania repozytorium (1280 × 640)

```
Zaprojektuj obrazek 1280x640 px do podglądu linku projektu "Owieczka" na GitHubie. Scena: dolna krawędź ekranu komputera z paskiem zadań Windows (uproszczony, ciemny), po którym spacerują urocze zwierzątka: biała pikselowa owieczka z czerwoną obróżką i dzwoneczkiem, szary pręgowany kotek chibi, ruda lisiczka chibi w turkusowym szaliku i realistyczny jeż. Nad nimi łuk kolorowych lampek choinkowych, pada śnieg, w tle na granatowym niebie fajerwerki.
Na górze, wyśrodkowany, duży napis "Owieczka" przyjazną zaokrągloną czcionką, pod nim mniejszy napis "zwierzaki na pulpit Windows". Upewnij się, że napisy są dokładnie takie, bez literówek i polskie znaki są poprawne.
Styl: ciepła ilustracja 2D, czytelna także w małej miniaturze.
```

---

## Gdy ChatGPT odmawia (siku i kupa)

Zdarza się, że ChatGPT odrzuca prośbę ze słowem „kupa”. Wtedy użyj neutralnych nazw. Program i tak wie, do czego są te rzędy.

- **rząd 23 pee** → `squat-relief`: *„kuca lekko z uniesionym ogonkiem, rozgląda się nieśmiało, potem zamyka oczy z ulgą i delikatnym rumieńcem”*;
- **rząd 24 poop** → `squat-effort`: *„kuca nisko z ogonem w górze, zaciska oczka i nadyma policzki jak przy dźwiganiu czegoś ciężkiego, potem odpręża się z zadowoloną miną”*.

---

## Kolejność, którą polecam

1. **Rudka i Mruczek – rzędy 21–25** (przytulanie, całus, siku, kupa, rzut). Te zastąpią najbardziej widoczne „pożyczone” animacje.
2. **Ikona programu**, bo obecna jest rozmyta na pulpicie.
3. **Tuptuś – rzędy 21–25 i 31–32**.
4. **Bela**.
5. Pozostałe rzędy, przedmioty, baner i obrazek do GitHuba.
