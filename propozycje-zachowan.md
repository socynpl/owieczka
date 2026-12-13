# Propozycje nowych zachowań zwierzaków

Dokument powstał po przeczytaniu kodu: Social.cs, Life.cs, LifeMore.cs, Fun.cs, Neon.cs, Lights*.cs, Owieczka.cs, Bela.cs, XmlPet.cs, Surfaces.cs oraz pets/tuptus.xml i pets/rudka.xml. Nie zmieniano żadnego pliku .cs ani .xml.

## 1. Co zwierzaki już potrafią (żeby się nie powtarzać)

- **Spotkania par** (Social.React): powitanie, przytulanie, przeskok, wskakiwanie na plecy, zderzenie i zawracanie, foch wrogów, samotnik odchodzi, „zbyt śpiący”, straszenie od tyłu. Do tego **berek** (ChaseTick), **odwiedziny kolegi**, **zarażanie sennością** i reakcje sąsiadów na przeciąganie i upuszczenie.
- **Charakter i pamięć** (Life.Traits, LifeMore): stałe cechy Energy, Social, Brave, Playful, Curious, Greedy, zmienne Tired i Happy, sympatie między parami (Bond, Affinity), przyjaciele i wrogowie, zapis do `owieczka-pamiec.txt`, imiona.
- **Potrzeby**: zmęczenie i zasypianie (w nocy 2× szybciej), nocne spanie przy przyjacielu (GoToSleepNearFriend), samotność i szukanie towarzystwa, chodzenie krok w krok za przyjacielem, **impreza** przy 3+ zwierzakach w kupce.
- **Użytkownik**: głaskanie kliknięciem (a za dużo głaskania złości), zazdrość sąsiada, zawroty głowy po potrząsaniu, reakcje na kursor (ucieczka, „polowanie”, zaciekawienie), drzemka, gdy użytkownika nie ma ponad 3 min, i pobudka po jego powrocie.
- **Zabawki**: jabłka (wyścig, budzenie łakomczucha, skok piętro niżej po jabłko, zazdrość przegranych), piłka z fizyką (kopanie, gonienie, oberwanie piłką), **taniec do muzyki** z AudioMeter (Bop, obrót co 8 uderzeń, głośna muzyka budzi).
- **Rodzina**: młode po przytulaniu się zakochanej pary tego samego gatunku. Dziecko dziedziczy cechy, chodzi za rodzicem i dorasta po GrowMs.
- **Świat**: chodzenie po pasku zadań, górnych krawędziach okien, elementach UI, krawędziach wykrytych na obrazie i po plecach kolegów. Grawitacja, skoki, jazda razem z przesuwanym oknem, neon i LED-y pod łapkami, lampki choinkowe z 9 programami i 4 kolorami.

**Ważne obserwacje z kodu (wpływają na koszt propozycji):**
- Tuptuś i Rudka mają w XML animacje: `walk, idle, turn, run, wave, jump, look, wait, review, fall, land, drag, stomp, leap, sniff, sleep, eat, curl, greet, dizzy`. Rudka ma dodatkowo `dance` i `kick`. **`look`, `wait`, `review`, `stomp`, `sniff` i `wave` (poza Greet) są osiągalne tylko losowo przez łańcuchy `<next>` w XML. Kod (IPet) nie umie ich wywołać.** Bloki `<interact>` nie są używane w żadnym pliku.
- Owca ma pozy `stand, blink, walkA/B, runA/B, grazeA/B, lie, lieBlink, sleep1/2, fall, jump, happy, dragA/B`. Są rysowane **proceduralnie** (Bela.cs, nakładki `Over`: z1, z2, heart, grass), więc nowa poza owcy to kod, a nie praca graficzna. `KickMove()` owcy jest pusty.
- Emotki w EmoteBubble to mapy pikseli w słowniku `icons`. **Nowa emotka to kilka linijek tekstu** (np. płatek śniegu, księżyc, prezent, kropla, żarówka).
- **Wspólny „enabler”** dla wielu propozycji: dodać do `IPet` metodę `bool Play(string name)`. XmlPet wywoływałby wtedy `Def.ByName(name)`, a Sheep mapowałaby nazwę na swój stan (`sniff` → Graze, `look`/`wait` → Stand, `stomp` → Happy/Jump, `curl` → Sit). To ok. 20 linijek, które odblokowują wszystkie nieużywane animacje.

## 2. Propozycje

Legenda: **Grafika**: „nie” = wystarczy to, co jest. **Trudność**: łatwe / średnie / trudne.

### A. Między zwierzakami

**1. Obwąchiwanie nieznajomego**
Gdy spotykają się dwa zwierzaki, które się jeszcze nie znają (|Affinity| < 0,1), najpierw się obwąchują: ciekawski podchodzi, odpala `sniff` i pokazuje „?”. Dopiero potem następuje zwykła reakcja. Potem sympatia lekko rośnie albo maleje, zależnie od Curious i Social.
- Reużycie: `sniff` (jeż, lis), owca: Graze; emotki `?`, `heart`.
- Grafika: nie. Trudność: łatwe (z `IPet.Play`).
- Hak: `Social.React` w Social.cs, nowa gałąź na początku, przed „wrogami”.

**2. Pocieszanie smutnego przyjaciela**
Gdy czyjś humor spadnie poniżej 0,25 (np. po przegranym jabłku albo potrząsaniu), najlepszy przyjaciel podchodzi, przytula go (Cuddle) i pokazuje serduszko. Smutny dostaje +0,15 humoru, a para +0,05 sympatii. Wrogowie zamiast tego pokazują „note”, czyli złośliwą radość.
- Reużycie: `WalkTowards`, `Cuddle`, `Greet`; emotki `heart`, `sweat`, `note`.
- Grafika: nie. Trudność: łatwe.
- Hak: `Life.Think` w Life.cs (już szuka `friend` i zna `t.Happy`). Wystarczy przekazać, że to „misja pocieszania”, np. przez słownik `comforting` obsługiwany jak `following`.

**3. Pociąg (conga)**
Gdy ktoś idzie za przyjacielem, a ktoś trzeci lubi idącego, dołącza na końcu. Powstaje wężyk 3–4 zwierzaków, który maszeruje po pasku z nutkami. Podczas muzyki pociąg pojawia się częściej, a lokomotywa co 8 uderzeń zawraca cały skład.
- Reużycie: istniejący mechanizm `following` i `Follow()`, `Bop`, `TurnAround`; emotka `note`.
- Grafika: nie. Trudność: łatwe.
- Hak: `Life.Think` (pozwolić, by `friend` był tym, kto sam akurat `Following`) i `LifeMore.Music`.

**4. Wieża ze zwierzaków**
Podczas imprezy odważny psotnik wskakuje na plecy kolegi, a następny na niego. Powstaje piramida z gwiazdkami. Jeśli ktoś w dole jest strachliwy (Brave < 0,3), po kilku sekundach pokazuje „sweat”, robi Startle i wieża się rozsypuje (wszyscy spadają, część ma `dizzy`).
- Reużycie: `JumpOnto`, `SupportMount`, `Startle`, `Dizzy`; emotki `star`, `sweat`, `spiral`.
- Grafika: nie. Trudność: średnie (trzeba poczekać, aż pierwszy wyląduje: `SupportMount != null`, zanim skoczy drugi).
- Hak: `Life.Party` w Life.cs, a dalej nowy `Tower(...)` w LifeMore.cs.

**5. Dzielenie się jabłkiem**
Zwierzak o małym łakomstwie (Greedy < 0,35), który dopadł jabłka, po pierwszym gryzie odchodzi i woła przyjaciela („apple”). Przyjaciel dojada. Obaj dostają duży bonus sympatii. Łakomczuch nigdy się nie dzieli, a po cudzym geście może się trochę zawstydzić („sweat”).
- Reużycie: `Apple.Bite`, `EatenBy`, `Eat`; emotki `apple`, `heart`.
- Grafika: nie. Trudność: łatwe.
- Hak: `Life.Apples` w Life.cs, przy `a.Bite()`: zmiana `a.EatenBy` na przyjaciela.

**6. Młode naśladuje rodzica**
Młode, które chodzi za rodzicem, z opóźnieniem ok. 0,5 s powtarza jego czynności: gdy rodzic je, młode też „je” obok; gdy rodzic tańczy albo się wita, młode też. Czasem mu nie wychodzi i siada z `dizzy`.
- Reużycie: wszystkie metody IPet. Wystarczy zapisać ostatnią akcję rodzica.
- Grafika: nie. Trudność: średnie (trzeba logować „ostatnią akcję” w miejscach wywołań albo w opakowaniu IPet).
- Hak: `Life.Follow` w Life.cs plus słownik `lastAction[IPet]` uzupełniany w Social/Life.

**7. Pojedynek tupania (wrogowie)**
Zamiast samego „focha” wrogowie czasem stają naprzeciw siebie i na zmianę tupią (`stomp`) z „anger”. Kto ma większe Brave, wygrywa (gwiazdka), a przegrany ucieka (`Startle`). Po trzecim pojedynku jest szansa na zgodę: oba „?” i sympatia wraca do 0.
- Reużycie: `stomp` (jeż, lis), owca: Jump/Happy; `Startle`; emotki `anger`, `star`.
- Grafika: nie. Trudność: łatwe (z `IPet.Play`).
- Hak: `Social.React`, gałąź `aff < -0.35`.

### B. Z użytkownikiem i myszką

**8. Drapanie za uchem**
Gdy kursor wolno jeździ tam i z powrotem nad zwierzakiem (bez klikania, 3+ zmiany kierunku w 2 s), zwierzak przymyka oczy i nieruchomieje. Owca przechodzi w `lieBlink`, jeż i lis w `wait` albo `look`. Co chwilę pojawia się serduszko. Zmęczony może przy tym zasnąć.
- Reużycie: logika z `Shake` (zmiany kierunku) przeniesiona do `CursorReactions`; emotki `heart`, `zzz`.
- Grafika: nie. Trudność: łatwe.
- Hak: `Life.CursorReactions` w Life.cs (już liczy `speed` i `inside`).

**9. Rzut zwierzakiem z XML**
Owca już ma rzut. Dla Tuptusia i Rudki można liczyć prędkość kursora z ostatnich 3 ruchów i po puszczeniu zrobić `PhysJump(vx, vy)`. Odważny ląduje z gwiazdką, strachliwy z `curl` i `dizzy`. Mocno rzucony psotnik wraca biegiem „jeszcze raz!” („note”).
- Reużycie: `PhysJump`, `leap`, `land`, `curl`, `dizzy`.
- Grafika: nie. Trudność: łatwe/średnie.
- Hak: `XmlPet.OnMouseMove` i `OnMouseUp` w XmlPet.cs, reakcja w `Life.Dropped`.

**10. Wskaźnik laserowy**
W menu tray: „Laser” (włącz/wyłącz). Czerwona kropka (mała AlphaForm, kółko rysowane w kodzie) pada na krawędź pod kursorem. Psotne zwierzaki ją gonią, czają się (`wait`) i skaczą na nią (`HopOver`). Leniwe tylko odwracają głowę.
- Reużycie: `RunTowards`, `HopOver`, `FaceTo`; emotki `!`, `star`. Do znalezienia krawędzi pod kursorem można użyć tego, czego używa `Ground2`.
- Grafika: kropka rysowana w kodzie. Trudność: średnie.
- Hak: nowa klasa `Laser` w Fun.cs (wzorowana na `Ball`), obsługa w nowym `Life.Laser()` w LifeMore.cs, pozycja w menu w `Owieczka.cs` obok „Rzuć piłkę”.

**11. Komitet powitalny**
Reakcja po powrocie użytkownika zależy od długości przerwy. Do 10 min: jak dziś. Ponad godzina: wszyscy przytomni biegną pod kursor i robią mini-imprezę. Cała noc: najpierw poranne przeciąganie (zob. nr 21), potem powitanie.
- Reużycie: `RunTowards`, `Greet`, `Party`; emotki `heart`, `star`.
- Grafika: nie. Trudność: łatwe.
- Hak: `Life.UserPresence` w Life.cs (już zna `IdleSeconds()` i moment powrotu, wystarczy zapamiętać maksymalne `idle`).

**12. Uraza po potrząsaniu**
Zwierzak, który dostał zawrotów głowy, przez 5 minut pamięta: gdy kursor się zbliża, ucieka z „anger”, a kliknięcie nie daje serduszka. Jabłko zrzucone niedaleko albo 3 spokojne drapania (nr 8) wybaczają winę.
- Reużycie: `Startle`; emotki `anger`, `heart`.
- Grafika: nie. Trudność: łatwe.
- Hak: `Life.Dropped` (ustawić `grudgeUntil[p]`), `Life.CursorReactions` i `Life.Clicked`.

**13. Berek z kursorem**
Mini-tryb z menu: przez 30 s kursor „jest berkiem”. Zwierzaki uciekają przed nim, a zwinne przeskakują nad nim. Najechanie na zwierzaka to złapanie: `dizzy` i „spiral”. Na koniec ten, którego nie złapano, dostaje gwiazdkę i +humor.
- Reużycie: `RunTowards`, `HopOver`, `Dizzy`.
- Grafika: nie. Trudność: średnie.
- Hak: nowa metoda `Life.CursorTag(...)` w LifeMore.cs, włączana z menu w Owieczka.cs. Wzór: `Social.ChaseTick`.

### C. Z oknami i ekranem

**14. Trzęsienie ziemi**
Gdy użytkownik szybko przesuwa okno, na którym stoi zwierzak (różnica `Standing.OwnerRect` > X px na tick), zwierzak traci równowagę. Strachliwy zwija się w kulkę (`curl`) albo spada z „!”. Odważny „surfuje” z gwiazdką. Po zatrzymaniu okna wszyscy mają chwilę `dizzy`.
- Reużycie: `Support.OwnerRect`, `Startle`, `Dizzy`, `curl`; emotki `!`, `star`, `spiral`.
- Grafika: nie. Trudność: łatwe/średnie.
- Hak: nowa metoda `Life.Quake()` w LifeMore.cs wołana w `Life.TickCore`. Porównuje `p.Standing.OwnerRect` z poprzednim ticku (tylko prostokąty okien, bez tytułów).

**15. Nowe okno: kto to?**
Gdy na ekranie pojawi się nowe duże okno (nowy uchwyt w liście okien skanowanej przez LedgeMap), ciekawski zwierzak idzie lub skacze na jego górną krawędź i robi `sniff` albo `look` z „?”. Strachliwy na moment się chowa (`curl`).
- Reużycie: `WalkTowards`, `HopOver`, `sniff`, `look`, `curl`.
- Grafika: nie. Trudność: średnie (zdarzenie „nowe okno” z LedgeMap).
- Hak: `LedgeMap` w Surfaces.cs (porównanie zbioru `Owner` między skanami), reakcja w Life.

**16. Zdobywca szczytów**
Ciekawski i odważny zwierzak raz na jakiś czas wspina się na najwyżej położoną krawędź okna (łańcuch skoków), staje tam, robi `look` i pokazuje gwiazdkę: „zdobyty!”. Strachliwy, który przypadkiem tam trafi, drży („sweat”) i szuka zejścia.
- Reużycie: skoki z Surfaces (już skaczą między krawędziami), `look`, `Greet`; emotki `star`, `sweat`.
- Grafika: nie. Trudność: trudne (planowanie trasy między krawędziami).
- Hak: decyzja w `Life.Think`, wykonanie w ruchu XmlPet/Sheep przy wyborze skoku (Surfaces.cs, `Ground2`).

**17. Lęk wysokości**
Prostsza wersja nr 16: gdy strachliwy (Brave < 0,3) stoi wysoko nad paskiem zadań, nie podchodzi do krawędzi (zawraca wcześniej), czasem pokazuje „sweat” i woli zeskoczyć niżej. Odważny siada na skraju (owca: `lie`, jeż i lis: `wait`) i macha łapką (`wave`).
- Reużycie: `TurnAround`, `HopOver` w dół, `wave`, `wait`.
- Grafika: nie. Trudność: łatwe/średnie.
- Hak: `Life.Think` (porównanie `p.Feet` z `Screen.WorkingArea.Bottom`) oraz miejsce w Sheep/XmlPet, gdzie podejmowana jest decyzja „krawędź: zawróć/zeskocz”.

**18. Upał od procesora**
Gdy CPU długo jest powyżej 80% (`GetSystemTimes` przez P/Invoke, bez danych o procesach), zwierzaki „się grzeją”: zwalniają (`SetSpeed(0.7)`), dyszą („sweat”) i częściej leżą. Po ochłodzeniu wracają do formy z „note”.
- Reużycie: `SetSpeed`, `Doze`/`lie`; emotka `sweat`.
- Grafika: nie. Trudność: łatwe.
- Hak: nowa klasa `CpuMeter` w Fun.cs (obok `AudioMeter`), użycie w `Life.Needs`.

### D. Lampki choinkowe i neon

**19. Dyskoteka z lampkami**
Gdy lampki grają szybki program (`Błyski`, `Pościg`, `Iskierki`), zwierzaki stojące pod sznurem lampek kołyszą się w rytm `Lights.Clock`, także bez muzyki. Rudka używa `dance`, reszta `Bop`. Zmiana programu przez użytkownika to „!” i gwiazdki.
- Reużycie: cała logika `Music` (Bop, TurnAround), `Lights.Pattern`, `Lights.Clock`, `Lights.Strings[].AnchorPts`.
- Grafika: nie. Trudność: łatwe.
- Hak: `LifeMore.Music`: drugie źródło „uderzeń” wyliczane z `Lights.Clock` i tempa (`Lights.Speeds[SpeedIdx]`).

**20. Psotnik przełącza lampki**
Bardzo rzadko (np. raz na 10 min) psotny zwierzak pod sznurem lampek tupie (`stomp`) albo podskakuje. Program lampek zmienia się wtedy na następny, a zwierzak pokazuje gwiazdkę. Nocą śpioch może zamiast tego przygasić lampki o 30% (`Brightness`) i zasnąć pod nimi.
- Reużycie: `stomp`, `Bop`, `Doze`; `Lights.Pattern`, `Lights.ResetAuto()`, `Lights.Refresh(true)`.
- Grafika: nie. Trudność: łatwe.
- Hak: `Life.Think` w Life.cs plus wywołania statycznych metod `Lights`. Opcja w menu „Zwierzaki mogą bawić się lampkami”.

**21. Nocne ognisko pod lampkami**
W nocy zwierzaki bez przyjaciela do spania szukają najbliższego sznura lampek na swoim poziomie i zasypiają pod nim, w świetle. Gdy lampki są wyłączone, kulą się do siebie jak dziś.
- Reużycie: `GoToSleepNearFriend` jako wzór, `Lights.Strings[].AnchorPts` i `Samples`.
- Grafika: nie. Trudność: łatwe/średnie.
- Hak: `LifeMore.GoToSleepNearFriend` (fallback, gdy `best == null`).

**22. Neon czuje nastrój**
Neon pod łapkami zmienia odcień zależnie od nastroju: różowy (zadowolony), złoty błysk (gwiazdka), czerwony przy „anger”, przygaszony niebieski podczas snu.
- Reużycie: `NeonStrip`, klucze pasków w `Neon.TickCore`, `Traits.Happy`, `Sleeping`.
- Grafika: nie (kolory z kodu). Trudność: średnie (paleta `profC` jest teraz statyczna i wspólna, trzeba ją sparametryzować kolorem per pasek).
- Hak: `Neon.TickCore` i `NeonStrip` w Neon.cs.

**23. Spacer po kablu lampek**
Sznur lampek staje się linką: zwierzak może na nią wskoczyć i iść po zwisającym kablu (y z `LightString.Samples`), lekko się chwiejąc. Lampki pod łapkami jaśnieją. Strachliwy pokazuje „sweat”, odważny gwiazdkę.
- Reużycie: `Samples` (przebieg kabla już jest liczony), system `Support`.
- Grafika: nie. Trudność: trudne (nowy `Support.Kind = Cable`, nachylenie, kolizja w `Ground2`).
- Hak: `Support` i `Ground2` w Surfaces.cs, `LightString` w Lights.cs.

### E. Pora dnia, kalendarz, święta

**24. Poranna rozgrzewka**
Pierwsza aktywność po 6:00 (albo pierwsza po nocnym spaniu): najbardziej energiczny zwierzak robi `wave`/`jump`, a pozostali powtarzają za nim przez ok. 10 s (Bop, TurnAround). Na końcu wszyscy dostają „star” i −0,2 zmęczenia.
- Reużycie: `Bop`, `TurnAround`, `wave`, `jump`; owca: `happy`.
- Grafika: nie. Trudność: łatwe.
- Hak: nowe `Life.Morning()` w LifeMore.cs wołane z `TickCore`. Flaga dzienna (data) zapisywana w pamięci.

**25. Pora obiadu**
Około 12:30, jeśli użytkownik od rana nie rzucił jabłka, łakomczuchy zaczynają pokazywać emotkę „apple” i chodzić w stronę kursora. Po pół godzinie „z litości” spada jedno jabłko samo z siebie.
- Reużycie: emotka `apple`, `DropApple`, `WalkTowards`.
- Grafika: nie. Trudność: łatwe.
- Hak: `Life.Think` (warunek godziny i `Traits.Greedy`) oraz `DropApple`.

**26. Śnieg w grudniu**
Od 1 do 31 grudnia (lub z menu „Śnieg”) z góry ekranu lecą rzadkie płatki (małe AlphaForm albo jedna warstwowa nakładka). Odkładają się na krawędziach, po których chodzą zwierzaki. Zwierzaki łapią płatki pyszczkiem (`Eat`), a owcy płatek przykleja się do wełny.
- Reużycie: wzorzec `Apple` i `Ball` (spadanie, `Landed`), `Eat`; emotka `star`.
- Grafika: płatek rysowany w kodzie (3×3 albo 5×5 px), nowa emotka „płatek” do słownika `icons`. Trudność: średnie (wydajność: jedna przezroczysta nakładka zamiast wielu okien).
- Hak: nowa klasa `Snow` w Fun.cs, reakcje w LifeMore.cs.

**27. Świąteczne czapeczki i Wigilia**
W grudniu zwierzaki noszą czerwoną czapkę Mikołaja. U owcy to nowa nakładka `Over = "hat"` w Bela.cs. U jeża i lisa to mała AlphaForm śledząca `TopY` i `Facing`, jak EmoteBubble. 24.12 po 17:00 wszyscy schodzą się na „wieczerzę” (impreza z emotką „prezent”). 31.12 o północy jest pokaz fajerwerków: strachliwi robią `curl`, odważni podskakują z gwiazdkami.
- Reużycie: `Party`, `Greet`, `curl`, `Bop`, `Stamp` z Bela.cs.
- Grafika: TAK: czapka 8×6 px (kod), emotki „prezent” i „fajerwerk” (mapy pikseli w `icons`), ewentualnie iskry fajerwerków (kod). Trudność: średnie.
- Hak: `Bela.Render` (nakładka), nowa `HatOverlay` w Social.cs obok EmoteBubble, `Life.Party`, data w `Life.TickCore`.

**28. Urodziny zwierzaka**
W pliku pamięci zapisywać datę adopcji. W rocznicę (albo co „miesiąc życia” dla tempa) zwierzak dostaje imprezę: inni się schodzą, on stoi pośrodku z gwiazdką, a w dymku ma tort (nowa emotka).
- Reużycie: `Party`, `Traits.Born` i `AgeMs` (pole daty trzeba dodać), `Greet`.
- Grafika: emotka „tort” (mapa pikseli). Trudność: łatwe/średnie.
- Hak: `LifeMore.Load` i `Save` (nowe pole), wywołanie w `Life.Party`.

### F. Emocje i cechy

**29. Sny w dymkach**
Śpiący zwierzak co 8–15 s pokazuje dymek, o czym śni: „apple”, jeśli jadł niedawno albo jest łakomczuchem; „heart”, jeśli śpi obok przyjaciela; „note” po tańcu; „!” po oberwaniu piłką (zły sen, z szansą na przebudzenie i „sweat”). Śpioch może mieć dwa „zzz” z rzędu.
- Reużycie: `EmoteBubble.Show` (wszystkie emotki już są), `Sleeping`, `Traits`.
- Grafika: nie. Trudność: łatwe.
- Hak: `Life.Needs` w gałęzi `if (p.Sleeping)` plus słownik `lastEvent[IPet]` ustawiany w Apples, Balls i Music.

**30. Nuda rodzi psoty**
Gdy przez 5+ minut nic się nie dzieje (brak jabłek, piłki, muzyki), psotnik wymyśla zajęcie. Wskakuje na plecy śpiącego kolegi (który budzi się z „anger”), kopie leżącą piłkę z krawędzi albo przegania zwierzaka z ulubionego miejsca. Zrównoważone zwierzaki w nudzie częściej robią `review` lub `look`.
- Reużycie: `JumpOnto`, `WakeUp`, `Ball.Kick`, `review`, `look`.
- Grafika: nie. Trudność: łatwe.
- Hak: `Life.Think` (licznik `lastExcitement` aktualizowany w Apples, Balls, Music i Party).

### G. Mini-gry

**31. Deszcz jabłek: konkurs jedzenia**
Pozycja w menu: spada 6 jabłek naraz w losowych miejscach. Po minucie pokazuje się wynik: zwycięzca (najwięcej `ApplesEaten` w tej rundzie) dostaje gwiazdkę i robi `dance`/`happy`. Przegrany łakomczuch się obraża, a w podpowiedzi ikony tray pojawia się „Wygrał(a): Kluska (3)”.
- Reużycie: `DropApple`, `ApplesEaten`, emotki, `tray.Text`.
- Grafika: nie. Trudność: łatwe.
- Hak: menu w Owieczka.cs, licznik rundy w `Life.Apples`.

**32. Piłkarzyki**
Lewa i prawa krawędź ekranu (albo dwa okna wskazane przez użytkownika) są bramkami. Zwierzaki dzielą się na drużyny według gatunku albo sympatii i kopią piłkę w stronę bramki przeciwnika (dziś kierunek kopnięcia jest losowy). Gol to wspólna impreza drużyny, a wynik pokazuje się w tray.
- Reużycie: `Balls` w LifeMore.cs, `Ball.Kick`, `KickMove` (Rudka ma `kick`), `Party`.
- Grafika: nie (ewentualnie bramka rysowana w kodzie). Trudność: średnie.
- Hak: `LifeMore.Balls` (kierunek kopnięcia według drużyny) i stan meczu w nowej klasie w Fun.cs.

## 3. Top 5 na start (najlepszy stosunek efektu do pracy, bez nowej grafiki)

0. **Enabler: `IPet.Play(string name)`** (XmlPet.cs plus mapowanie w Sheep, ok. 20 linijek). Odblokowuje `sniff`, `look`, `wait`, `review`, `stomp` i `wave`, które już są narysowane, a kod ich nie używa.
1. **Sny w dymkach (nr 29)**: kilkanaście linijek w `Life.Needs` i od razu widać „życie wewnętrzne” śpiących.
2. **Drapanie za uchem (nr 8)**: nowy, przyjemny sposób kontaktu bez klikania, w całości w `CursorReactions`.
3. **Trzęsienie ziemi (nr 14)**: reakcja na coś, co użytkownik i tak robi (przesuwa okna). Efekt „wow” przy małym koszcie.
4. **Pocieszanie smutnego przyjaciela (nr 2)**: domyka pętlę emocji (humor i sympatia), która dziś istnieje, ale jest mało widoczna.
5. **Dyskoteka z lampkami (nr 19)**: łączy dwie najbardziej charakterystyczne funkcje programu (lampki i taniec) i świetnie pasuje do grudnia.

Bonus sezonowy (jest grudzień): **Śnieg (nr 26)** i **czapeczki (nr 27)** wymagają tylko pikseli rysowanych w kodzie, bez plików graficznych.
