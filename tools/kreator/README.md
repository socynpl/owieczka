# Kreator animacji

Osobny program (`Kreator.exe`) do składania klatek zwierzaków z gotowych części, z klatkami kluczowymi i automatycznymi klatkami pośrednimi.

## Budowanie

    powershell -NoProfile -ExecutionPolicy Bypass -File tools\kreator\build.ps1

Pliki: `Kreator.cs` (okno, wiersz poleceń), `Model.cs` (szkielet, projekt, interpolacja, renderowanie, eksport), `Przenies.cs` (przenoszenie ruchów z modelowego zwierzątka na postacie).

## Szkielety (rigi)

`czesci/kreator/rigi/<postac>-<widok>.json` + PNG części. Tworzy je skrypt:

    python -I czesci/_skrypty/kreator_rigi.py --podglad KATALOG

Są: `rudka-przod`, `rudka-profil`, `mruczek-przod`, `mruczek-profil` (z zamówionych atlasów A/B/C/D/E) oraz `bela-przod`, `bela-profil`, `tuptus-przod`, `tuptus-profil`. Te ostatnie powstały z wersji rysunkowych w `czesci/zamowione/*-rysunkow*/` skryptem:

    python -I czesci/_skrypty/kreator_rigi_bela_tuptus.py --podglad KATALOG

U Beli i Tuptusia miny są całymi głowami, razem z uszami. Część `glowa` ma więc warianty: neutralna, mowa, mrugnięcie, nadąsanie, namysł, radość, smutek, zdziwienie (z przodu) albo neutralna, mowa, mrugnięcie, namysł (w profilu). Głowy dopasowałem do widoków bazowych; tułów po obrysie (IoU), ze stopami na podłożu; obróżkę i szalik po szerokości pikseli w ich kolorze; łapki po kopytku albo dłoni przy boku. Kolce Tuptusia w profilu są osobną częścią. W profilu obróżka i szalik są tylko zwężonym rysunkiem z przodu, więc domyślnie są ukryte. Każda część ma rodzica, kolejność (`z`), punkt obrotu i warianty (oczy: otwarte, półprzymknięte, zamknięte…; pyszczek: neutralny, uśmiech, a, o…). Części `dodatek-*` są domyślnie ukryte i ustawione w przybliżeniu. Współrzędne są w komórce 384×416, podłoże jest na y=400, a profil patrzy w lewo.

## Dodatki do szkieletów (rigi-dodatki)

Nowe części i warianty **nie** idą do `czesci/kreator/rigi/`, bo generator szkieletów nadpisuje ten folder. Dodaje się je osobno i Kreator dołącza je przy każdym wczytaniu szkieletu:

- `czesci/kreator/rigi-dodatki/<rig-id>.json`, np. `rudka-przod.json` (UTF-8),
- PNG w `czesci/kreator/rigi-dodatki/<rig-id>/`; pole `plik` jest ścieżką **względem folderu `rigi-dodatki`**, np. `rudka-przod/mlotek.png`.

```json
{
 "rig": "rudka-przod",
 "czesci": [
  {"nazwa": "mlotek", "opis": "młotek w lewej łapce", "rodzic": "lapka-L", "z": 45,
   "pivot": [140, 300], "ukryta": true,
   "warianty": [{"nazwa": "zwykly", "plik": "rudka-przod/mlotek.png", "x": 110, "y": 215}]}
 ],
 "warianty": {
  "oczy": [{"nazwa": "lezki", "plik": "rudka-przod/oczy-lezki.png", "x": 150, "y": 160}]
 }
}
```

- **`czesci`:** pełne wpisy nowych części, w tym samym układzie co w rigach: `nazwa`, `opis`, `rodzic`, `z`, `pivot` [x, y], `warianty` [{`nazwa`, `plik`, `x`, `y`}], `ukryta`. Współrzędne są w komórce 384×416, a `x`, `y` to lewy górny róg PNG w pozie zerowej. Rekwizyt z `rodzic` ustawionym na łapkę obraca się i przesuwa razem z nią. Nowa część trafia w kolejności rysowania przed pierwszą część o większym `z`.
- **`warianty`:** słownik „nazwa istniejącej części → lista nowych wariantów”, np. dodatkowe oczy, pyszczek, rumieniec, łezki. Wariant ma rysować całą część w tym miejscu, czyli zastępuje dotychczasowy rysunek, a nie dokłada się do niego.
- **Kolizje są błędem.** Kreator nic nie zastępuje po cichu. Jeśli nazwa nowej części jest już w szkielecie, część ma już wariant o tej nazwie, rodzic nie istnieje, brakuje PNG albo pole `rig` nie zgadza się z nazwą pliku, wczytanie kończy się komunikatem `rigi-dodatki\<plik>: …`. Żeby zastąpić rysunek części, dodaj go jako nowy wariant i wybierz go w klatkach.
- Sprawdzenie: `Kreator.exe --eksport projekt.json` na projekcie, który pokazuje nową część lub wariant; obejrzyj `*-podglad.png`.

## Projekt animacji

`czesci/animacje-projekty/*.json`: nazwa, szkielet, interwał, next, powtórz, pętla, kolejność warstw, opóźnienia części (podążanie ogona/uszu w klatkach), poprawione punkty obrotu i klatki. Klatka kluczowa zapisuje stany części: dx, dy, kąt, skala, odbicie, widoczność, wariant, warstwa +/−. Klatka pośrednia jest liczona: przesunięcia, kąty (najkrótszą drogą) i skale interpolowane według przejścia z klucza (liniowo, łagodnie, rozpędzanie, hamowanie, skok). Warianty i widoczność zmieniają się skokowo. Przy włączonej pętli klatki po ostatnim kluczu wracają do pierwszego.

## Eksport

Do `czesci/animacje-projekty/eksport/<postac>-<nazwa>/`:
- `*-88x101.png`: pasek, 8 kolumn pól 88×101, ta sama skala i podłoże co obecne klatki;
- `*-192x208.png`: wersja robocza;
- `*-podglad.png`: powiększony podgląd, złote romby oznaczają klucze;
- `*-animacja.xml`: fragment `<animation>` do wklejenia (id i numery klatek do dopasowania).

Przycisk „Dopisz do kopii postaci…” dopisuje rząd i `<animation>` do KOPII `czesci/animacje-projekty/kopie-postaci/<postac>.xml`. `pets/*.xml` nie jest zmieniany.

## Wiersz poleceń (bez okna)

    Kreator.exe --eksport projekt.json [--wyjscie KATALOG] [--dopisz-do-kopii KOPIA.xml]
    Kreator.exe --zrzut okno.png [projekt.json]     (okno przezroczyste, poza ekranem; zamyka się samo)

## Modelowe zwierzątko i przenoszenie ruchów

`model-przod` i `model-profil` to neutralny szarobeżowy zwierzak bez cech gatunku. Proporcje i punkty obrotu (szyja, bark, nasada ogona i ucha) są uśrednione z czterech postaci. Szkielet rysuje skrypt (`--wysokosci` wypisuje wysokość głowy każdego szkieletu):

    python -I czesci/_skrypty/kreator_rigi_model.py [--podglad KATALOG] [--wysokosci]

Kości z przodu: tulow, ogon, lapka-L/P, szalik, glowa (rodzic: szalik), ucho-L/P, oczy, pyszczek. W profilu: tulow, noga-dalsza, ogon, lapka-dalsza/blizsza, szalik, glowa, ucho-dalsze/blizsze, oczy, pyszczek. Warianty oczu: otwarte, polprzymkniete, zamkniete, w-gore, smutne. Warianty pyszczka: neutralny, usmiech, a, o, smutny.

**Ruch** to zwykły projekt Kreatora na szkielecie `model-*`, zapisany w `czesci/kreator/ruchy/<nazwa>-<widok>.json`. Składa się go w oknie jak każdą animację. Przesunięcia są w pikselach modelu, więc w ułamku wysokości głowy wynoszą dx / `glowa_h` modelu (198 z przodu, 189 w profilu). Kąty są w stopniach, a warianty mają nazwy kanoniczne. Do tego dochodzą przejścia, opóźnienia, interwał i pętla. Przykłady: `kiwniecie-tak-*` i `przechyl-pytanie-*`.

**Mapowanie**: `czesci/kreator/mapowanie.json`. Dla każdego szkieletu postaci podaje model, `glowa_h` i listę części postaci. Każda część ma:
- `z`: kość modelu, z której bierze stan;
- `plus`: kości modelu dodawane do stanu, gdy w modelu są rodzicem, a u postaci nie. Przykład: u Beli i Tuptusia głowa nie wisi na szaliku;
- `amplituda`: mnożnik dla tej części;
- `warianty`: reguły `[warunek, wariant postaci]`, gdzie warunek to `kosc=wariant` albo sam `wariant`; pierwsza pasująca reguła wygrywa. Dzięki temu u Beli i Tuptusia „oczy zamknięte” → `glowa:mrugniecie`, „pyszczek a” → `glowa:mowa`;
- `domyslny`: wariant, gdy żadna reguła nie pasuje i postać nie ma wariantu o tej samej nazwie.

Części postaci spoza listy (dodatki, kolce) zostają w pozie zerowej. Kości modelu, których postać nie ma, są pomijane; powód zapisano w `pominiete`, a Kreator wymienia je w raporcie. Sekcja `postacie` zawiera mnożniki charakteru z raportu o zasadach animacji: Rudka czas 0,8 i amplituda 1,2; Mruczek 1,2 i 0,8; Bela 1,3 i 0,9; Tuptuś 0,7 i 0,6.

Przy przenoszeniu:
- przesunięcia mnoży się przez (glowa_h postaci / glowa_h modelu) × amplituda;
- kąty i (skala − 1) mnoży się przez amplitudę;
- interwał mnoży się przez czas i zaokrągla do 10 ms;
- liczba klatek, klucze, przejścia i opóźnienia zostają;
- jeśli ruch nie zmienia widoczności kości, część dostaje widoczność domyślną postaci (np. ukrytą obróżkę w profilu).

Ruch z przodu przenosi się tylko na szkielety z przodu, a ruch z profilu tylko na szkielety z profilu.

    Kreator.exe --przenies ruch.json --na rudka-przod[,bela-przod...|wszystkie] [--zapisz PLIK.json|KATALOG] [--eksport] [--wyjscie KATALOG] [--czas K] [--amplituda K] [--mapowanie PLIK]

Bez `--wyjscie` eksport trafia do `eksport/<szkielet>-<nazwa>/`, np. `eksport/bela-profil-kiwniecie-tak/`. `--czas` i `--amplituda` zastępują mnożniki charakteru. W oknie przycisk „Przenieś na postać…” zamienia bieżący projekt na modelu w nowy, niezapisany projekt dla wybranej postaci. Plik ruchu się nie zmienia.

Zbiorczy podgląd przykładów: `czesci/animacje-projekty/eksport/model-przeniesienie-zbiorczy.png`. Dla każdego ruchu i widoku jest w nim rząd modelu i rzędy postaci.

Ograniczenia:
- U Beli i Tuptusia oczy i pyszczek zmieniają tylko minę głowy; ich przesunięcia (paralaksa przy kiwnięciu) przepadają.
- Mnożnik czasu zmienia tylko interwał. Dłuższe holdy Mruczka i większy przestrzał Rudki trzeba dorobić ręcznie.
- Poprawione w ruchu punkty obrotu (`pivoty`) nie są przenoszone.

## Obsługa myszy

Ciągnięcie przesuwa część. Shift+ciągnięcie albo prawy przycisk ją obraca. Ctrl+klik ustawia punkt obrotu. Klik wybiera część. Strzałki ←/→ zmieniają klatkę, a spacja odtwarza animację. Edycja klatki pośredniej zamienia ją w kluczową.
