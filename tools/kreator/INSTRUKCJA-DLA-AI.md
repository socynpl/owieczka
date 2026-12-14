# Kreator animacji — instrukcja dla asystentów AI (Claude, ChatGPT)

Ta instrukcja jest dla asystenta AI, który ma przygotować nową animację zwierzaka Owieczki. Opisuje, jak to zrobić **bez klikania w okno**: piszesz plik projektu JSON i uruchamiasz eksport z wiersza poleceń. Użytkownik może potem otworzyć ten sam projekt w oknie Kreatora i go poprawić.

Krótki opis programu dla ludzi jest w `README.md` w tym folderze.

## 1. Co robi Kreator

Kreator składa klatki postaci z gotowych **części** (tułów, głowa, uszy, oczy, pyszczek, łapki, ogon, szalik). Części są wycięte z zamówionych grafik.

- W **klatkach kluczowych** ustawiasz przesunięcie, obrót, skalę i wariant części, np. oczy zamknięte albo uśmiech.
- **Klatki pośrednie** program wylicza sam.
- **Eksport** daje pasek klatek 88×101 w tym samym formacie co `pets/*.xml` oraz fragment XML `<animation>`.

Główne zastosowanie to płynniejsze ruchy: przejścia między pozami, mruganie, machanie ogonem, ruchy łapek i głowy, gesty interakcji. Lista potrzebnych animacji jest w `czesci/zamowienia/interakcje/*.md`.

## 2. Zasady — przeczytaj przed pracą

1. **Pracujesz w `C:\Owieczka`. Ten folder nie jest repozytorium git.**
2. **Nie zmieniaj `pets/*.xml`, plików `*.cs` programu ani folderu `grafika/`** bez wyraźnej prośby użytkownika. Kreator sam z siebie ich nie rusza. „Dopisz do kopii” pisze tylko do `czesci/animacje-projekty/kopie-postaci/` albo do wskazanej kopii.
3. **Nie publikuj nic na GitHub** i nie buduj instalatora, dopóki użytkownik o to nie poprosi.
4. **Programy uruchamiaj niewidocznie i zamykaj po zadaniu.** Eksport z wiersza poleceń nie pokazuje okna. `--zrzut` rysuje okno poza ekranem i samo się zamyka. Główną Owieczkę testuj tylko przez `tools/ukryty.ps1` na kopii exe w folderze tymczasowym. Nigdy nie zamykaj `Owieczka.exe` użytkownika.
5. **Styl:**
   - kamera na wprost, bez głębi;
   - profile patrzą w **lewo**, a program sam odbija je w prawo;
   - linia podłoża ta sama w każdej klatce, bo Kreator sprawdza to przy eksporcie.
6. **Pliki prywatne** (`owieczka-pamiec.txt`, `owieczka-dusze*.txt`, `owieczka-dzienniki.txt`) zostaw w spokoju.
7. **Odpowiadaj użytkownikowi po polsku.**

## 3. Pliki i foldery

| Ścieżka | Co to jest |
| --- | --- |
| `tools/kreator/Kreator.exe` | program (okno i wiersz poleceń) |
| `tools/kreator/build.ps1` | budowanie: `powershell -NoProfile -ExecutionPolicy Bypass -File tools\kreator\build.ps1` (C# 5, csc z .NET Framework) |
| `tools/kreator/Kreator.cs`, `Model.cs` | kod: okno i wiersz poleceń; szkielet, projekt, interpolacja, renderowanie, eksport |
| `czesci/kreator/rigi/<postac>-<widok>.json` | **szkielety** (rigi) z listą części |
| `czesci/kreator/rigi/<postac>-<widok>/` | PNG części |
| `czesci/_skrypty/kreator_rigi.py`, `kreator_rigi_bela_tuptus.py` | skrypty, które robią szkielety z zamówionych atlasów (nadpisują `rigi/`) |
| `czesci/kreator/rigi-dodatki/<rig-id>.json` + `<rig-id>/*.png` | **dodatki do szkieletów**: nowe części i warianty, które przetrwają przebudowę szkieletów (punkt 9) |
| `czesci/kreator/rigi/model-przod.json`, `model-profil.json` | **modelowe zwierzątko**: neutralny szkielet kanoniczny (skrypt `czesci/_skrypty/kreator_rigi_model.py`) |
| `czesci/kreator/ruchy/<nazwa>-<widok>.json` + `czesci/kreator/mapowanie.json` | **ruchy** na modelu i mapowanie na postacie; `Kreator.exe --przenies ruch.json --na wszystkie --eksport` (README, rozdział „Modelowe zwierzątko”, kod w `Przenies.cs`) |
| `czesci/animacje-projekty/*.json` | **projekty animacji** (to piszesz ty) |
| `czesci/animacje-projekty/eksport/<postac>-<nazwa>/` | wyniki eksportu |
| `czesci/animacje-projekty/kopie-postaci/` | kopie plików postaci z dopisanymi animacjami |

**Dostępne szkielety:**
- `rudka-przod`, `rudka-profil`
- `mruczek-przod`, `mruczek-profil`
- `bela-przod`, `bela-profil`
- `tuptus-przod`, `tuptus-profil`

Szkielety Beli i Tuptusia mają mniej części, bez osobnych oczu i pyszczka. Profile Rudki i Mruczka są dopasowane automatycznie i wypadają słabiej niż widoki z przodu.

## 4. Szkielet (rig) — co trzeba z niego odczytać

Najpierw zawsze odczytaj plik szkieletu, bo nazwy części i wariantów mogą się zmieniać:

```
python -I -c "import json,sys; d=json.load(open(sys.argv[1],encoding='utf-8')); print(d['uwaga']); [print(c['nazwa'], '| rodzic:', c.get('rodzic'), '| z:', c.get('z'), '| pivot:', c.get('pivot'), '| ukryta:', c.get('ukryta'), '| warianty:', [w['nazwa'] for w in c['warianty']]) for c in d['czesci']]" czesci/kreator/rigi/rudka-przod.json
```

Ważne pola:
- **Współrzędne** są w komórce **384 × 416 px**. Podłoże leży na `y = 400` (pole `podloze`), a środek postaci na `srodek_x`.
- **`rodzic`:** część podąża za rodzicem. Obrót głowy obraca też oczy, pyszczek i uszy.
- **`pivot`:** punkt obrotu części, np. nasada ogona, bark, szyja.
- **`z`:** kolejność rysowania. Większe `z` jest wyżej.
- **`warianty`:** wymienne rysunki części, np. oczy `otwarte`, `polprzymkniete`, `zamkniete-spokoj`, `zamkniete-radosc`, `w-gore`, `w-lewo`, `smutne`, `stanowcze`, a pyszczek `neutralny`, `usmiech`, `a`, `o-szerokie`, `e`, `smutny`, `nadasany`, `o-zdziwione` (Rudka i Mruczek z przodu).
- **`ukryta: true`:** części `dodatek-*` są domyślnie niewidoczne, np. łapka przy brodzie albo uniesiony ogon. Pokazujesz je w klatce przez `"widoczna": true`. Ich położenie jest tylko przybliżone, więc sprawdź je w podglądzie.
- **Kąt dodatni** oznacza obrót zgodnie z ruchem wskazówek zegara.

## 5. Format projektu animacji (JSON, UTF-8)

```json
{
  "wersja": 1,
  "nazwa": "blink",
  "szkielet": "mruczek-przod",
  "interwal": 120,
  "next": "idle",
  "powtorz": 1,
  "petla": false,
  "kolejnosc": [],
  "opoznienia": { "ucho-L": 1, "ucho-P": 1 },
  "pivoty": {},
  "klatki": [
    { "klucz": true, "przejscie": "lagodnie", "stany": {
        "oczy":  { "wariant": "otwarte" },
        "glowa": { "kat": 0 } } },
    { "klucz": false },
    { "klucz": true, "przejscie": "skok", "stany": {
        "oczy":  { "wariant": "zamkniete-spokoj" },
        "glowa": { "kat": 3, "dy": 2 } } },
    { "klucz": false },
    { "klucz": true, "przejscie": "lagodnie", "stany": {
        "oczy":  { "wariant": "otwarte" },
        "glowa": { "kat": 0 } } }
  ]
}
```

**Pola projektu:**

| Pole | Znaczenie |
| --- | --- |
| `nazwa` | nazwa animacji, trafia do `<name>` (małe litery i podkreślenia, np. `pet_get`, `lie_enter`) |
| `szkielet` | `id` szkieletu, np. `rudka-przod` |
| `interwal` | ms na klatkę (spokojnie 120–200, chód 70–90, szybkie ruchy 60–80) |
| `next` | nazwa animacji, która gra po tej, zwykle `idle` |
| `powtorz` | ile razy powtórzyć sekwencję (`repeat` w XML) |
| `petla` | `true`: klatki po ostatnim kluczu wracają płynnie do pierwszego klucza (do animacji zapętlonych) |
| `kolejnosc` | opcjonalnie własna kolejność warstw (lista nazw części); `[]` oznacza kolejność ze szkieletu |
| `opoznienia` | część → liczba klatek opóźnienia, np. ogon i uszy podążają za ruchem z opóźnieniem, co daje miękkość |
| `pivoty` | opcjonalnie poprawione punkty obrotu: `"ogon": [207, 345]` |
| `klatki` | lista klatek w kolejności odtwarzania |

**Klatka:**
- `{"klucz": false}` to klatka pośrednia, którą program wylicza sam.
- Klatka kluczowa: `"klucz": true`, `"przejscie"` (jak przejść do **następnego** klucza) i `"stany"`.
- Wartości `przejscie`: `liniowo`, `lagodnie` (domyślne, najbardziej naturalne), `rozpedzanie`, `hamowanie`, `skok` (bez klatek pośrednich: zmiana skokowa).

**Stan części w kluczu** (pomijane pola mają wartości domyślne):

| Pole | Domyślnie | Znaczenie |
| --- | --- | --- |
| `dx`, `dy` | 0 | przesunięcie w px komórki 384×416 (dodatnie `dy` w dół) |
| `kat` | 0 | obrót w stopniach wokół `pivot` |
| `sx`, `sy` | 1 | skala w poziomie i w pionie (np. lekkie spłaszczenie przy przysiadzie) |
| `odbicie` | false | lustro w poziomie |
| `widoczna` | true (dla `dodatek-*`: false) | czy część jest rysowana |
| `wariant` | pierwszy | nazwa wariantu z szkieletu |
| `z` | 0 | przesunięcie warstwy w górę (+) lub w dół (−) tylko w tej klatce |

**Jak liczone są klatki pośrednie:**
- `dx`, `dy`, `kat`, `sx` i `sy` są interpolowane według przejścia klucza, a kąty najkrótszą drogą;
- `wariant`, `widoczna` i `odbicie` zmieniają się skokowo, w klatce następnego klucza;
- część, której klucz nie wymienia, ma stan domyślny, więc wymieniaj w każdym kluczu wszystkie części, które w animacji się ruszają.

**Skala:** komórka 384×416 jest zmniejszana do pola 88×101, mniej więcej 4,4 raza. Ruch o 4 px w projekcie to około 1 px na ekranie przy skali 1. Drobne ruchy (oddech, mrugnięcie głową) to 2–6 px albo 2–5°. Wyraźne ruchy (machanie ogonem, uniesiona łapka) to 10–40°.

## 6. Eksport i sprawdzenie

```
tools\kreator\Kreator.exe --eksport czesci\animacje-projekty\mruczek-blink.json
tools\kreator\Kreator.exe --eksport projekt.json --wyjscie KATALOG
tools\kreator\Kreator.exe --eksport projekt.json --dopisz-do-kopii KOPIA.xml
tools\kreator\Kreator.exe --zrzut okno.png projekt.json
```

- Uruchamiaj z folderu `C:\Owieczka` jako folderu roboczego. Kreator szuka `czesci\kreator\rigi` w górę od exe i od folderu roboczego.
- Kod wyjścia 0 oznacza sukces, a 1 błąd. W trybie wiersza poleceń błąd idzie na stderr, bez okienka.
- Z Git Bash najprościej przez PowerShell: `Start-Process ... -WorkingDirectory C:\Owieczka -Wait -PassThru -WindowStyle Hidden` i sprawdź `ExitCode`.

**Wyniki** w `czesci/animacje-projekty/eksport/<postac>-<nazwa>/` (albo w `--wyjscie`):
- `<nazwa>-88x101.png`: pasek, 8 kolumn, gotowy do arkusza postaci;
- `<nazwa>-192x208.png`: wersja robocza;
- `<nazwa>-podglad.png`: **obejrzyj go zawsze** (np. narzędziem do czytania obrazów). Złote romby oznaczają klucze;
- `<nazwa>-animacja.xml`: fragment `<animation>`. Jego `id`, numery klatek oraz `next` i `gravity` trzeba dopasować do pliku postaci. Robi to automatycznie `--dopisz-do-kopii`.

**Sprawdź po eksporcie:**
1. Podgląd: czy części się nie rozjeżdżają (szczeliny przy szyi, barkach, nasadzie ogona) i czy ruch jest płynny.
2. Czy postać stoi na linii podłoża we wszystkich klatkach.
3. Przy `--dopisz-do-kopii`: czy kopia ma o jedną animację więcej, czy `tilesy` urosło o jeden rząd i czy numery klatek mieszczą się w arkuszu.
4. Aby obejrzeć animację w Owieczce: skopiuj exe i `pets` do folderu tymczasowego, podmień tam plik postaci na kopię i uruchom przez `tools/ukryty.ps1`.

Do `pets/*.xml` przenosi się animację dopiero na prośbę użytkownika.

## 7. Wskazówki do dobrych animacji

- **Wejście, pętla, wyjście.** Dłuższą animację zaczynaj i kończ w pozie `idle`. Część zapętloną oznacz w XML przez `repeatfrom`.
- **Łagodne przejścia** (`lagodnie`) wszędzie tam, gdzie ruch zaczyna się i kończy w spoczynku. `skok` daje na przykład natychmiastowe zamknięcie oczu.
- **Opóźnienia** dla ogona i uszu (1–2 klatki) dają efekt bezwładności.
- **Mruganie** trwa 2–3 klatki: otwarte, półprzymknięte albo zamknięte, otwarte.
- **Mówienie:** zmieniaj warianty pyszczka (`a`, `e`, `o-szerokie`, `neutralny`) co klatkę.
- **Oddech:** tułów `sy` 1,00 → 1,02 i głowa `dy` 0 → −2, wolno (interwał 200+).
- **Za dużo obrotu** odsłania szczeliny między częściami. Barki i szyja znoszą zwykle ±15°, ogon ±40°.
- **Liczba klatek:** 6–8 na krótki gest, 8–16 na dłuższy. Pasek ma 8 kolumn, więc dłuższe animacje zajmują kilka rzędów.

## 8. Typowy przebieg pracy asystenta

1. Odczytaj szkielet (punkt 4) i przejrzyj części oraz warianty.
2. Napisz projekt w `czesci/animacje-projekty/<postac>-<nazwa>.json`.
3. Uruchom `--eksport` i obejrzyj `*-podglad.png`.
4. Popraw klucze, jeśli trzeba, i powtórz.
5. Opcjonalnie dopisz do kopii postaci i sprawdź w ukrytej Owieczce.
6. Pokaż użytkownikowi podgląd i powiedz, gdzie są pliki. Do `pets/*.xml` nic nie przenoś bez jego zgody.

## 9. Gdy czegoś brakuje

- **Brak części albo wariantu**, np. Bela nie ma osobnych oczu, albo potrzebny rekwizyt: zaproponuj użytkownikowi zamówienie części w ImageGen. Ten sam styl, przezroczyste tło, kamera na wprost i skala istniejącego szkieletu. Gotowe PNG dołącz jako **dodatki do szkieletu** (format niżej), a nie przez skrypty generatora.
- **Nowa poza, której nie da się złożyć z części** (leżenie na grzbiecie, przewrotka): to zadanie dla ImageGen, nie dla Kreatora.
- **Asystent bez dostępu do plików** (np. ChatGPT w przeglądarce) może napisać sam plik projektu JSON według punktu 5. Użytkownik zapisuje go w `czesci/animacje-projekty/` i uruchamia eksport albo otwiera projekt w oknie Kreatora („Otwórz…”). Najpierw poproś użytkownika o wynik polecenia z punktu 4, żeby znać części i warianty.

### Dodatki do szkieletów (`rigi-dodatki`)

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
