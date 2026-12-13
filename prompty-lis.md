# Rudka: własny lisek w stylu furry

Szkic postaci: [lisek-szkic.png](lisek-szkic.png) (pixel-art, tylko jako wzór wyglądu).

## Projekt postaci

- **Kim jest:** mała, antropomorficzna lisiczka chodząca na dwóch łapach, w stylu chibi: duża głowa, krótkie łapki, puszysty ogon.
- **Kolory:** rude futro (#EC7626), kremowy pyszczek, policzki i brzuszek (#FFEED6), ciemnobrązowe „skarpetki” na łapach i czubki uszu (#46302A), biały koniuszek ogona.
- **Znak rozpoznawczy:** turkusowy, robiony na drutach szalik (#22AAA0) z jednym końcem zwisającym na boku. Nic więcej nie nosi.
- **Twarz:** duże, okrągłe, czarne oczy z białym błyskiem, mały czarny nosek, pyszczek w kształcie „ω”, delikatne brzoskwiniowe rumieńce.
- **Charakter (do animacji):** ciekawska psotnica. Dużo podskakuje, macha ogonem, przechyla głowę.
- **Celowo inna niż znane lisy z filmów i gier:** jeden ogon, bez krawata, koszuli czy kurtki, bez zielonych ubrań. Jedyny dodatek to turkusowy szalik.

Uwaga dla ChatGPT: różowe elementy (wnętrze uszu, rumieńce) muszą być **brzoskwiniowe lub łososiowe, a nie różowo-fioletowe**. Zbyt bliskie magencie #FF00FF zostałyby wycięte razem z tłem.

---

## Krok 1: obraz bazowy (wklej w nowej rozmowie z ChatGPT, dołącz lisek-szkic.png)

```
Stwórz kanoniczny obraz bazowy nowego peta do animacji: "Rudka", oryginalna postać.

Postać: urocza antropomorficzna lisiczka w stylu furry/chibi, stoi na dwóch łapach, przodem do widza. Duża głowa (ok. 45% wysokości postaci), duże spiczaste uszy z ciemnobrązowymi czubkami i brzoskwiniowym wnętrzem, rude futro (#EC7626), kremowy pyszczek, puszyste policzki i brzuszek (#FFEED6), ciemnobrązowe łapki jak skarpetki (#46302A), jeden duży puszysty ogon z białym koniuszkiem, zakręcony do góry za prawym bokiem. Duże okrągłe czarne oczy z białym błyskiem, mały czarny nosek, pyszczek "ω", delikatne brzoskwiniowe rumieńce. Turkusowy szalik robiony na drutach (#22AAA0), jeden koniec zwisa po lewej stronie. Żadnych innych ubrań ani dodatków.

Styl: czysta ilustracja 2D, miękki cel-shading, wyraźny ciemnobrązowy kontur (#34201A), ograniczona paleta, czytelna sylwetka w małym rozmiarze (komórka 192x208 px). Przyjazna, pogodna, odpowiednia dla każdego wieku.

Tło: płaskie czyste #FF00FF, bez cieni, bez podłoża, bez tekstu. Postać cała w kadrze, łapki ok. 8 px nad dolną krawędzią komórki.
Użyj załączonego szkicu pixel-art tylko jako wzoru kolorów i proporcji, nie jako stylu (finał ma być gładką ilustracją, nie pixel-artem).
```

Jeśli wolisz Rudkę w pixel-arcie jak na szkicu, zamień akapit „Styl” na:
`Styl: pixel-art 32x36 px powiększony bez wygładzania, ciemnobrązowy kontur 1 px, płaskie kolory, 2 odcienie na kolor.`

---

## Krok 2: arkusz animacji (w tej samej rozmowie, po zaakceptowaniu obrazu bazowego)

```
Na podstawie zaakceptowanego obrazu bazowego Rudki zbuduj arkusz animacji pet o id "rudka":
8 kolumn, 21 rzędów, komórki 192x208, przezroczyste tło, ta sama skala postaci i ta sama linia podłoża we wszystkich klatkach.
Każdy rząd generuj jako osobny pasek na płaskim tle #FF00FF i wyodrębnij do przezroczystego PNG (chroma key, despill, walidacja krawędzi), tak jak przy pecie Tuptuś.
Puste sloty w rzędzie zostaw przezroczyste. Rzędy z kierunkiem: postać zwrócona i idąca W LEWO (program sam odbija je w prawo).
Bez cieni, kurzu, linii ruchu, efektów, tekstu i dodatkowych postaci. Rekwizyty tylko tam, gdzie opisano.

Rzędy (numer, nazwa, liczba klatek, ruch):
0  idle (6) – stoi przodem, oddycha, mruga, ogon lekko się kołysze
1  running-right (8) – bieg w prawo, profil, łapki na przemian, ogon za sobą
2  running-left (8) – to samo w lewo (lustrzane odbicie rzędu 1)
3  waving (4) – macha łapką do widza, uśmiech
4  jumping (5) – podskok w miejscu: przysiad, wybicie, szczyt, opadanie, lądowanie
5  dizzy (8) – kręci jej się w głowie: chwieje się, oczy jak spiralki narysowane w oczach (bez osobnych symboli), siada i otrząsa się
6  waiting (6) – przestępuje z łapki na łapkę, przechyla głowę
7  running (6) – drepcze w miejscu przodem, podekscytowana
8  review (6) – przygląda się czemuś z bliska, łapka przy brodzie, przechyla głowę
9  dance (8) – taneczne podskoki: na boki, obrót bioderek, łapki w górze, ogon macha w rytm
10 kick-left (6) – kopnięcie piłki w lewo: zamach nogą, kopnięcie, radość (bez piłki w kadrze)
11 leap-left (6) – skok w bok na wyższą półkę: przysiad, wybicie, lot z wyciągniętymi łapkami, lądowanie
12 sleeping (6) – śpi zwinięta w kłębek, otulona ogonem, oddycha, oczy zamknięte
13 curl-defense (6) – wystraszona: podskok z nastroszonym futrem, chowa się za ogonem, wygląda zza niego, wraca
14 falling (4) – spada przodem, łapki rozłożone, zaskoczona, szalik powiewa do góry
15 landing (4) – lądowanie: dotyk, przysiad, odbicie, normalna poza
16 carried (4) – podniesiona za kark niewidzialną ręką, łapki i ogon zwisają, lekko machają
17 greeting-left (6) – wita kolegę po lewej: profil, wyciąga nosek, obwąchuje, macha ogonem
18 turn-left (3) – obrót z przodu do profilu w lewo
19 eating (6) – je małe czerwone jabłko trzymane w łapkach (jedyny rekwizyt), przeżuwa
20 sniff-walk-left (8) – powolne skradanie się i węszenie w lewo, nosek przy ziemi, ogon nisko

Na końcu pokaż arkusz kontrolny z opisanymi rzędami i zapisz spritesheet-extended.png oraz extended-manifest.json (z nazwami rzędów i liczbą klatek).
```

---

## Prompt pojedynczego rzędu (gdy ChatGPT robi rzędy osobno)

Wstaw nazwę, liczbę klatek i ruch z listy powyżej:

```
Create one horizontal animation strip for ChatGPT pet `rudka`, state `<NAZWA>`.

Use the attached canonical base for identity. Output exactly <N> full-body frames in one left-to-right row on flat pure magenta #FF00FF. Treat the row as <N> invisible equal-width slots: one centered complete pose per slot, evenly spaced, no overlap, clipping, empty slots, labels, or borders.

Identity: same character in every frame: Rudka, a cute original anthropomorphic chibi fox girl in furry style, bipedal, big head, large pointed ears with dark brown tips and peach inner ears, orange fur #EC7626, cream muzzle, cheeks and belly #FFEED6, dark brown sock-like paws, one big fluffy tail with a white tip, big round black eyes with white highlights, small black nose, "ω" mouth, soft peach blush, teal knitted scarf #22AAA0 with one end hanging on the left. No other clothing or accessories.
Style: clean 2D illustration, soft cel shading, crisp dark brown outline #34201A, limited palette, readable silhouette in a 192x208 cell, family-friendly. Keep scale and baseline stable across frames.

State action: <RUCH>

Clean extraction: crisp opaque edges, safe padding, no scenery, text, shadows, glows, motion blur, speed lines, dust, detached effects, stray pixels, or magenta/pink tones close to #FF00FF inside the character.
```

---

## Co dalej

Gotowe pliki (`spritesheet-extended.png` i `extended-manifest.json`) zapisz w dowolnym folderze i podaj mi ścieżkę. Zbuduję z nich `pets/rudka.xml` tym samym skryptem co Tuptusia, z dwiema nowościami:
- rząd **dance** podepnę pod taniec do muzyki,
- rząd **kick-left** pod kopanie piłki.

Rudka będzie wtedy chodzić po „podłodze” i skakać po półkach jak Tuptuś, a nie latać po całym ekranie jak lis z eSheep.
