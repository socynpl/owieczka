# Owieczka – dalsze propozycje i potrzeby graficzne

Stan na 13.12.2026. W programie jest już wszystko z [propozycje-zachowan.md](propozycje-zachowan.md), a do tego fajerwerki, śnieżki, przytulanie, całusy i potrzeby (siku, kupa).

Plik ma dwie części:

1. **Nowe pomysły** – czego jeszcze w programie nie ma.
2. **Grafika** – czego brakuje w obrazkach. Dziś część zachowań „pożycza” inne animacje, np. całus to zwykłe podskoczenie z emotką.

---

## Część 1. Nowe pomysły

Trudność: ★ łatwe (godzina), ★★ średnie, ★★★ duże. Kolumna „Grafika” mówi, czy pomysł wymaga nowych obrazków (szczegóły w części 2).

### Opieka i codzienne życie

| # | Pomysł | Na czym polega | Trudność | Grafika |
|---|---|---|---|---|
| 1 | **Miski z jedzeniem i wodą** | Stawiasz miskę na pasku zadań. Głodne zwierzaki do niej podchodzą. Pusta miska smutno brzęczy, a woda szybciej napełnia pęcherz. | ★★ | miska pełna i pusta |
| 2 | **Kuweta i budka** | Kot chodzi do kuwety zamiast zakopywać kupki byle gdzie. Inne zwierzaki mają swoje stałe miejsce. Zwierzak, który trafi do kuwety, dostaje gwiazdkę. | ★★ | kuweta, budka |
| 3 | **Kąpiel** | Brudny zwierzak (po kałuży lub kupce) ma szarą chmurkę. Przeciągnięty nad ikonę wanny kąpie się w bańkach i otrząsa. | ★★ | wanna, bańki, otrzepywanie się |
| 4 | **Szczotkowanie** | Przytrzymanie prawego przycisku i jeżdżenie myszką po zwierzaku czesze go. Wypadają kłaczki, a zwierzak mruczy. | ★ | kłaczki (mogą być rysowane w kodzie) |
| 5 | **Choroba i lekarstwo** | Bardzo rzadko po zimnie (długi śnieg) zwierzak kicha i ma gorączkę. Pomaga kocyk i ciepła herbatka z menu. | ★★ | kichanie, kocyk |
| 6 | **Pamiętnik zwierzaka** | Okienko z dziennikiem: „Kropka zjadła 3 jabłka, przytuliła Gapcia, wdepnęła w kupkę”. Do tego statystyki i wykres humoru z tygodnia. | ★★ | brak |

### Zabawy

| # | Pomysł | Na czym polega | Trudność | Grafika |
|---|---|---|---|---|
| 7 | **Bałwan** | Przy śniegu zwierzaki toczą kulki i składają bałwana na pasku zadań. Bałwan topnieje, gdy śnieg się skończy. | ★★ | 3 kule, marchewka, oczy (kod) |
| 8 | **Sanki** | Zwierzak zjeżdża na sankach po pochyłym kablu lampek albo po krawędzi okna. | ★★★ | sanki, poza siedząca |
| 9 | **Chowany** | Zwierzaki chowają się za oknami. Klikasz okno, za którym się schował, a znaleziony wyskakuje z „!”. | ★★ | brak |
| 10 | **Prezenty pod choinką** | Na pasku zadań stoi mała choinka. Zwierzaki przynoszą pod nią znalezione rzeczy (jabłko, piłkę, śnieżkę). 24.12 możesz kliknąć i rozpakować prezenty. | ★★ | choinka, paczki |
| 11 | **Wyścigi** | Zwierzaki biegną od lewej do prawej krawędzi ekranu. Na koniec jest podium z medalami, a Ty możesz obstawić zwycięzcę. | ★★ | flaga mety, medale |
| 12 | **Muzykowanie** | Zwierzaki dostają instrumenty (bębenek, dzwonki) i grają do kolęd z lampek. | ★★★ | instrumenty, poza grania |

### Relacje

| # | Pomysł | Na czym polega | Trudność | Grafika |
|---|---|---|---|---|
| 13 | **Zakochani** | Para z sympatią powyżej 0,8 chodzi razem, trzyma się blisko i śpi przytulona. Nad parą czasem pojawia się serduszko ze strzałą. | ★ | brak (emotka w kodzie) |
| 14 | **Zazdrość o całusa** | Ktoś, kto lubi jedno ze zwierzaków, widzi całusa i robi foch albo się wtrąca. | ★ | brak |
| 15 | **Rodzinne zdjęcie** | Przycisk zbiera wszystkich w rzędzie i robi zrzut ekranu z ramką do folderu Obrazy. | ★★ | ramka |

### Program

| # | Pomysł | Na czym polega | Trudność | Grafika |
|---|---|---|---|---|
| 16 | **Automatyczne aktualizacje** | Program sprawdza nowe wydania na GitHubie i proponuje pobranie instalatora. | ★★ | brak |
| 17 | **Okno ustawień** | Zamiast długiego menu: jedno okno z zakładkami Zwierzaki / Zabawy / Dekoracje / Ustawienia. | ★★★ | ikonki zakładek |
| 18 | **Tryb pracy** | Skrót klawiszowy chowa wszystkie zwierzaki (np. na spotkanie), a drugie wciśnięcie je przywołuje. | ★ | brak |
| 19 | **Dźwięki zwierzaków** | Ciche „bee”, mruczenie, prychnięcie. Każdy dźwięk można wyłączyć. Byłyby generowane w programie, tak jak huk fajerwerków. | ★★ | brak (dźwięk) |
| 20 | **Podpis cyfrowy instalatora** | Windows przestaje ostrzegać o „nieznanym wydawcy”. Wymaga płatnego certyfikatu, więc to decyzja dla Ciebie. | ★ | brak |

Moje typy na start:

- **Bałwan (7)** – pasuje do śniegu, który już jest.
- **Miski (1)** – domyka temat potrzeb.
- **Tryb pracy (18)** – bardzo praktyczny.
- **Zakochani (13)** – mały koszt, dużo uroku.

---

## Część 2. Potrzeby graficzne

### Jak wyglądają obecne grafiki

- **Tuptuś, Rudka, Mruczek** to arkusze PNG w plikach XML (format eSheep). Jeden arkusz ma siatkę **8 × 21 klatek**, a każda klatka ma **88 × 101 px**. Tło jest przezroczyste, zwierzak patrzy w lewo (program sam odbija go w prawo).
- **Owieczka Bela** jest rysowana w kodzie jako pixel art **44 × 36 px**, potem powiększana. Nowa poza dla niej to rysunek piksel po pikselu. Wystarczy mi szkic albo opis, a przerysuję go w kodzie.
- **Emotki, kupki, śnieżki, serduszka i fajerwerki** są rysowane w kodzie, więc nie potrzebują plików.

Najwygodniej przygotować nowe klatki tak:

- osobny plik PNG na każdą animację, klatki w jednym rzędzie, każda 88 × 101 px;
- stopy na tej samej wysokości co w obecnych klatkach (dolna krawędź około 6 px nad dołem klatki);
- ta sama paleta i obrys co w obecnych zwierzakach.

Dołożę je do arkuszy skryptem `tools/build_tuptus.py`.

### A. Brakujące animacje zwierzaków

Kolumna „Teraz zastępuje” mówi, co program pokazuje dziś zamiast tej animacji.

| Priorytet | Animacja | Klatki | Kto | Teraz zastępuje | Opis |
|---|---|---|---|---|---|
| ★★★ | **przytulanie** (`hug`) | 4–6, pętla | wszyscy + Bela | `greet` (powitanie) | Zwierzak przechyla się do przodu z łapkami lub głową wyciągniętymi przed siebie. Dwa zwierzaki stojące naprzeciwko powinny wyglądać na objęte. Na końcu lekkie kołysanie. |
| ★★★ | **całus** (`kiss`) | 4 | wszyscy + Bela | podskok i emotka | Wyciągnięcie szyi do przodu, zmrużone oczy, ściągnięte usta lub nosek. Ostatnia klatka z małym czerwonym rumieńcem. |
| ★★★ | **siku** (`pee`) | 3–4 + pętla 2 | Rudka: podniesiona tylna łapka; Mruczek, Tuptuś, Bela: przykucnięcie | `wait` (stanie) | Poza musi być czytelna, ale niewulgarna, w stylu kreskówki. Bez rysowania strumienia: kałużę dorysowuje program. |
| ★★★ | **kupa** (`poop`) | 3–4 + pętla 2 | wszyscy + Bela | `curl` (zwinięcie) | Przykucnięcie z zadartym ogonkiem, zaciśnięte oczka, na końcu ulga. Kupkę dorysowuje program. |
| ★★ | **zakopywanie** (`bury`) | 4, pętla | Mruczek (koniecznie), Rudka | `kick` | Kot odwrócony tyłem grzebie tylnymi łapkami. W klatkach mogą lecieć grudki ziemi. |
| ★★ | **rzut śnieżką** (`throw`) | 4–5 | wszyscy + Bela | `stomp` (tupnięcie) | Zamach łapką (Bela: główką) i wyrzut. Śnieżkę dorysowuje program, więc łapka w klatce wyrzutu ma być pusta. |
| ★★ | **trafiony śnieżką** (`hit`) | 3 | wszyscy | `dizzy` lub odskok | Śnieg na pyszczku, zaskoczenie, otrząśnięcie. |
| ★★ | **wstyd / rumieniec** (`shy`) | 3 | wszyscy | emotka `blush` | Zasłanianie pyszczka łapką albo odwrócenie główki z rumieńcem. Przyda się po całusie u nieśmiałych i po „wpadce” z siku. |
| ★★ | **otrzepywanie się** (`shake`) | 4, szybka | wszyscy | brak | Po kąpieli, śniegu, kałuży. Futerko „rozmyte” na boki. |
| ★ | **wąchanie i fuj** (`stink`) | 3 | wszyscy | `sniff` i emotka | Wąchanie, a potem zatkany nos albo cofnięcie się ze zmarszczonym pyszczkiem. |
| ★ | **kichanie** (`sneeze`) | 4 | wszyscy | brak | Do pomysłu z chorobą (5). |
| ★ | **siedzenie z instrumentem**, **sanki**, **kąpiel** | po 3–4 | wszyscy | brak | Tylko jeśli wybierzesz pomysły 3, 8 lub 12. |
| ★ | **kopnięcie** (`kick`) | 4 | Tuptuś | `stomp` | Rudka i Mruczek mają już tę animację, Tuptuś nie (piłka, zakopywanie). |
| ★ | **taniec** (`dance`) | 6, pętla | Tuptuś | podskoki | j.w., Tuptuś nie ma tańca. |

Bela potrzebuje szkiców tych samych póz w swoim stylu (44 × 36 px): przytulanie, całus, siku, kupa, rzut śnieżką i wstyd. Obecnie Bela tylko podskakuje albo siada.

### B. Przedmioty (do nowych pomysłów)

Rozmiar dowolny, najlepiej 32–64 px, przezroczyste tło, ten sam styl co zwierzaki.

| Przedmiot | Do pomysłu | Uwagi |
|---|---|---|
| miska (pełna, pusta) + miska z wodą | 1 | Najlepiej z imieniem zwierzaka do wypisania przez program. |
| kuweta, budka | 2 | Budka w kilku kolorach. |
| wanna z pianą | 3 | |
| choinka (mała) + 3 paczki | 10 | Choinkę może oświetlić program, lampki są już gotowe. |
| sanki | 8 | Widok z boku. |
| flaga mety, 3 medale | 11 | |
| bębenek, dzwonki | 12 | |
| ramka zdjęcia | 15 | |

### C. Grafika programu

| Priorytet | Co | Rozmiar | Uwagi |
|---|---|---|---|
| ★★★ | **ikona programu** | 16, 24, 32, 48, 256 px w jednym pliku `.ico` | Dziś ikona ma tylko **32 × 32** (generuje ją program), więc w eksploratorze i na pulpicie jest rozmyta. Wystarczy jeden PNG 256 × 256 z główką Beli, resztę rozmiarów zrobię sam. |
| ★★ | **baner instalatora** | 500 × 78 px | Pasek u góry okna instalatora. Dziś ma granatowe tło z małą ikonką. Może pokazywać wszystkie cztery zwierzaki w czapkach na śniegu. |
| ★★ | **zrzuty i GIF do README na GitHubie** | 1280 × 720 | Sam mogę je nagrać: zwierzaki na pasku, lampki, śnieg, fajerwerki. Strona repozytorium jest teraz publiczna, a nie ma ani jednego obrazka. |
| ★ | **obrazek społecznościowy repozytorium** | 1280 × 640 | Pokazuje się przy udostępnianiu linku (ustawienia repozytorium na GitHubie). |
| ★ | **emotki w wyższej rozdzielczości** | 16 × 16 zamiast 7 × 7 | Obecne pikselowe są czytelne, ale małe. Opcjonalnie. |

### Co mogę zrobić sam, a co wymaga rysownika

- **Sam, w kodzie:** przedmioty z części B w stylu wektorowym (tak jak kupki i śnieżki), emotki, ikonę w wielu rozmiarach (z obecnej Beli), zrzuty i GIF do README, proste pozy Beli (pixel art).
- **Najlepiej rysownik albo generator obrazków:** nowe animacje Tuptusia, Rudki i Mruczka z części A. Żeby pasowały, muszą trzymać styl istniejących klatek. Prompty do generatora są w [prompty-tuptus.md](prompty-tuptus.md) i [prompty-lis.md](prompty-lis.md). Mogę dopisać do nich prompty dla przytulania, całusa, siku, kupy i rzutu.
