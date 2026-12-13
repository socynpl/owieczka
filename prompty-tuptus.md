# Prompty na brakujące animacje Tuptusia

Tuptuś ma dziś 11 rzędów: idle, bieg w prawo i w lewo, machanie, podskok, „failed”, czekanie, bieg w miejscu, „review” i rozglądanie się.
Do nowych zachowań programu (skoki na półki, spanie, płoszenie się, noszenie myszką, witanie się z kolegami) brakuje poniższych rzędów.
Teraz program zastępuje je istniejącymi klatkami, więc np. skok na półkę wygląda jak „lewitujący” jeż patrzący na wprost.

## Jak użyć

1. Otwórz w ChatGPT rozmowę, w której powstał Tuptuś („Create a lifelike hedgehog pet”), i wklej **prompt główny** poniżej.
2. Jeśli ChatGPT poprosi o osobne rzędy albo zechcesz je robić pojedynczo, wklejaj prompty rzędów (1–10) po kolei.
3. Gotowy, rozszerzony arkusz (`spritesheet-extended.png`) albo pojedyncze paski PNG zapisz w folderze Tuptusia (`...\work\tuptus\final`) i daj znać. Dopiszę je do `pets/tuptus.xml` i podepnę pod zachowania.

Najważniejsze są rzędy 1–5. Rzędy 6–10 to miłe dodatki.

---

## Prompt główny (do wklejenia w ChatGPT)

```
Rozszerz arkusz animacji pet Tuptuś (pet_id "tuptu") o 10 nowych rzędów, dopisanych pod istniejącymi 11 (czyli rzędy 11–20).
Zachowaj dokładnie ten sam układ atlasu: 8 kolumn, komórki 192x208, ta sama skala jeża, ta sama linia podłoża (łapki ok. 8 px nad dolną krawędzią komórki), to samo światło i ten sam fotorealistyczny styl jak w kanonicznym obrazie bazowym.
Każdy rząd generuj jako pasek na płaskim tle #FF00FF i wyodrębnij do przezroczystego PNG tak jak poprzednio (chroma key, despill, walidacja).
Puste sloty w rzędzie zostaw przezroczyste. Wszystkie rzędy z kierunkiem mają być zwrócone W LEWO (program sam odbija je w prawo).

Nowe rzędy:
11 leap-left (6 klatek) – skok w bok na wyższą półkę, lot łukiem w lewo
12 sleeping (6 klatek) – śpi zwinięty, oddycha, oczy zamknięte
13 curl-defense (6 klatek) – wystraszony zwija się w kolczastą kulkę i z powrotem
14 falling (4 klatki) – spada, łapki rozłożone, zaskoczony
15 landing (4 klatki) – lądowanie: przysiad, odbicie, wyprostowanie
16 carried (4 klatki) – podniesiony i niesiony, łapki zwisają i lekko machają
17 greeting-left (6 klatek) – wita kolegę: wyciąga nosek w lewo, obwąchuje, kiwa głową
18 turn-left (3 klatki) – obrót z pozycji na wprost do profilu w lewo
19 eating (6 klatek) – je małe czerwone jabłko leżące przed nim (jedyny dozwolony rekwizyt)
20 sniff-walk-left (8 klatek) – powolne węszenie przy ziemi, idzie w lewo z noskiem przy podłożu

Na końcu pokaż arkusz kontrolny z opisanymi rzędami (jak tuptus-klatki-wszystkie.png) i zapisz finalny spritesheet-extended.png oraz zaktualizowany extended-manifest.json.
```

---

## Prompty pojedynczych rzędów (format jak w oryginalnych promptach Tuptusia)

Każdy prompt zakłada, że do rozmowy dołączony jest kanoniczny obraz bazowy i siatka pomocnicza, tak jak przy oryginalnych rzędach.

### 1. leap-left (rząd 11, 6 klatek) – skoki na półki

```
Create one horizontal animation strip for ChatGPT pet `tuptu`, state `leap-left`.

Use the attached canonical base for identity. Use the attached layout guide only for slot count, spacing, centering, and padding; do not draw the guide.

Output exactly 6 full-body frames in one left-to-right row on flat pure magenta #FF00FF. Treat the row as 6 invisible equal-width slots: one centered complete pose per slot, evenly spaced, with no overlap, clipping, empty slots, labels, or borders.

Identity: same pet in every frame: Photorealistic live European hedgehog, Erinaceus europaeus, like a sharply focused wildlife photograph. Grounded natural anatomy: oval domed coat of coarse banded warm dark brown and cream quills, tawny brown short fur on face, small glossy black natural eyes, distinct matte-black tapered nose, small rounded ears, four short natural paws. No accessories. Soft diffuse overhead light, fully visible including tiny paws. Compact, natural, inquisitive. Keep quill tips coherent and the tapered nose very readable at small scale. Preserve silhouette, face, proportions, markings, palette, material, style, and props.
Style: Pet-safe sprite: compact full-body mascot, readable in a 192x208 cell, clear silhouette, simple face, stable palette/materials, and crisp edges for chroma-key extraction. Keep the exact style of the existing Tuptuś rows.
Animation continuity: keep apparent pet scale stable. Move the pose within the slot instead of redrawing the pet larger or smaller frame to frame.

State action: Side-view leap to the left onto a higher ledge: crouch anticipation, push-off with hind paws, airborne stretch with front paws reaching forward-left, airborne tuck, front paws reaching down to land, compact landing pose.

State requirements:
- Side profile facing and traveling left in every frame, like the running-left row.
- Show height through body pose and position within the slot: frames 3-4 sit higher in the slot, frames 1 and 6 rest on the normal baseline.
- Do not draw ground shadows, motion trails, speed lines, dust, or detached effects.

Clean extraction: crisp opaque edges, safe padding, no scenery, text, guide marks, checkerboard, shadows, glows, motion blur, speed lines, dust, detached effects, stray pixels, or chroma-key colors inside the pet.
```

### 2. sleeping (rząd 12, 6 klatek) – spanie i zarażanie się sennością

```
Create one horizontal animation strip for ChatGPT pet `tuptu`, state `sleeping`.

[te same akapity "Use the attached canonical base…", "Output exactly 6 full-body frames…", "Identity…", "Style…", "Animation continuity…" co w prompcie 1, z liczbą 6 klatek]

State action: Calm sleeping loop: the hedgehog lies loosely curled on the ground, face tucked toward the paws, eyes fully closed, slow breathing visible as a gentle rise and fall of the quill dome; one frame has a tiny ear twitch.

State requirements:
- Eyes closed in every frame; nose still readable.
- Breathing cycle: frames 1-3 inhale (dome slightly higher), frames 4-6 exhale.
- Stay on the same baseline as the idle row; no pillow, bed, "Z" letters, or sleep symbols (the program draws its own).

Clean extraction: [jak w prompcie 1]
```

### 3. curl-defense (rząd 13, 6 klatek) – płoszenie się

```
Create one horizontal animation strip for ChatGPT pet `tuptu`, state `curl-defense`.

[wspólne akapity jak w prompcie 1, 6 klatek]

State action: Startled defensive curl: frame 1 surprised alert pose with quills raised, frames 2-3 tucking head and paws in, frame 4 fully rolled into a tight spiky ball with no face visible, frame 5 peeking out with nose and one eye, frame 6 back to a cautious standing pose.

State requirements:
- The rolled ball in frame 4 must stay the same overall scale as the standing hedgehog (no shrinking).
- Quills look sharper and more raised in frames 2-5.
- No exclamation marks, sweat drops, or symbols (the program draws its own).

Clean extraction: [jak w prompcie 1]
```

### 4. falling (rząd 14, 4 klatki)

```
Create one horizontal animation strip for ChatGPT pet `tuptu`, state `falling`.

[wspólne akapity, 4 klatki]

State action: Falling loop seen from the front: paws spread outward, belly slightly visible, eyes wide and surprised, small wobble between frames as if tumbling gently in the air.

State requirements:
- Centered in the slot (not on the baseline), same scale as other rows.
- No motion lines, wind marks, or shadows.

Clean extraction: [jak w prompcie 1]
```

### 5. landing (rząd 15, 4 klatki)

```
Create one horizontal animation strip for ChatGPT pet `tuptu`, state `landing`.

[wspólne akapity, 4 klatki]

State action: Landing after a fall or jump, front view: frame 1 paws touching down, frame 2 soft squash (dome lower and wider, legs bent), frame 3 small rebound, frame 4 neutral standing pose identical to idle frame 1.

State requirements:
- All frames on the normal baseline.
- No dust clouds, impact marks, or shadows.

Clean extraction: [jak w prompcie 1]
```

### 6. carried (rząd 16, 4 klatki) – przeciąganie myszką

```
Create one horizontal animation strip for ChatGPT pet `tuptu`, state `carried`.

[wspólne akapity, 4 klatki]

State action: Being gently lifted and carried by an invisible hand: body hangs slightly lower at the back, all four paws dangling below the body and paddling softly, curious expression looking down.

State requirements:
- No hand, fingers, cursor, rope, or any holder drawn.
- Pose sits higher in the slot than the idle baseline (lifted), consistent across frames.

Clean extraction: [jak w prompcie 1]
```

### 7. greeting-left (rząd 17, 6 klatek) – witanie się z kolegą

```
Create one horizontal animation strip for ChatGPT pet `tuptu`, state `greeting-left`.

[wspólne akapity, 6 klatek]

State action: Friendly greeting toward a friend on the left: side-profile facing left, stretches the nose forward, sniffs twice (nose tip moves), gives a small happy head nod, then relaxes.

State requirements:
- Facing left in every frame, same profile as the running-left row but standing still.
- No hearts, symbols, or second animal (the program draws the friend and emotes).

Clean extraction: [jak w prompcie 1]
```

### 8. turn-left (rząd 18, 3 klatki)

```
Create one horizontal animation strip for ChatGPT pet `tuptu`, state `turn-left`.

[wspólne akapity, 3 klatki]

State action: Turning in place from facing the viewer (like idle frame 1) to a left side profile (like running-left frame 1): front view, three-quarter view, side view facing left.

State requirements:
- All frames on the normal baseline, standing still.

Clean extraction: [jak w prompcie 1]
```

### 9. eating (rząd 19, 6 klatek)

```
Create one horizontal animation strip for ChatGPT pet `tuptu`, state `eating`.

[wspólne akapity, 6 klatek; w akapicie "Identity" zamień "No accessories" na "No accessories except one small red apple on the ground in front of the paws"]

State action: Eating loop, front three-quarter view: lowers nose to a small red apple on the ground, takes a bite, lifts head and chews (cheeks move), lowers again.

State requirements:
- The apple stays in the same place in every frame and gets a tiny bite mark after frame 2.
- Apple must not use magenta or pink tones close to #FF00FF.

Clean extraction: [jak w prompcie 1]
```

### 10. sniff-walk-left (rząd 20, 8 klatek)

```
Create one horizontal animation strip for ChatGPT pet `tuptu`, state `sniff-walk-left`.

[wspólne akapity, 8 klatek]

State action: Slow foraging walk to the left: nose low near the ground, sniffing from side to side, short careful steps, much slower and calmer than the running-left row.

State requirements:
- Side profile facing and traveling left in every frame.
- Alternating paw cadence visible across the 8 frames.
- No dust, leaves, or ground marks.

Clean extraction: [jak w prompcie 1]
```

---

## Co program zrobi z nowymi rzędami

| Rząd | Użycie w programie |
|---|---|
| leap-left | skoki na półki, przeskakiwanie kolegów, zeskakiwanie |
| sleeping | spanie, zarażanie się sennością od owieczek |
| curl-defense | reakcja „wystraszony” i berek (złapany zwija się w kulkę) |
| falling / landing | spadanie z krawędzi i po puszczeniu myszką |
| carried | przeciąganie myszką (dziś: machanie) |
| greeting-left | powitanie i przytulanie z kolegą |
| turn-left | zawracanie (dziś: natychmiastowe odbicie) |
| eating | odpoczynek, jak skubanie trawki u owieczki |
| sniff-walk-left | spokojne spacery po półkach |
