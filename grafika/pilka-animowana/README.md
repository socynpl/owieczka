# Owieczka — piłka z obracanym wzorem

Piłka ma 24 klatki z pełnego obrotu. Kolorowe panele są odwzorowane na powierzchni kuli, więc podczas obrotu zmieniają kształt i wychodzą za krawędź. Wybrana oś jest lekko nachylona do obrazu, by ruch paneli był widoczny także w małym rozmiarze.

## Pliki

- `192x192/`, `48x48/` i `16x16/` zawierają atlasy 6 × 4 i osobne PNG. Klatki liczy się od zera, od lewej do prawej, rzędami. Zakres od 0 do 23 daje pełny obrót bez powtórzenia początkowej pozycji.
- `atlas-kolory.png` oraz `kolory/` zawierają obracany wzór na kuli z kanałem alfa.
- `atlas-gotowe.png` oraz `gotowe/` zawierają gotowe klatki ze stałym oświetleniem.
- `warstwy/cieniowanie.png` odpowiada za zacienienie oraz ciemny kontur, a `warstwy/refleks.png` za połysk. Obie warstwy nakłada się w środku piłki i zachowuje ich orientację względem ekranu.
- `warstwy/cien-na-podlozu.png` to osobna, miękka elipsa do ustawienia na powierzchni pod piłką. Pozycję i krycie można uzależnić od wysokości odbicia.
- `tekstura-UV-1024x512.png` to płaski wzór do ponownego nałożenia na kulę. Bieguny leżą na górnej i dolnej krawędzi mapy. Boki mapy tworzą jeden zamknięty obwód.

## Powiązanie z obecną animacją

Obecna piłka ma logiczne pole 16 × 16 px. Przy skali ×3 można użyć klatek 48 × 48 px. Punkt zaczepienia w każdej wersji to środek pola. Jasność i geometria warstw są wspólne dla wszystkich 24 ujęć.

W obecnej klasie `Ball` w `Fun.cs` zmienna `rot` przechowuje kąt piłki w radianach. Po zawinięciu kąta do zakresu jednego pełnego obrotu wybierz pole odpowiadające jego części z przedziału 0–23. Rosnący numer klatki odpowiada toczeniu w prawo. W lewo animacja korzysta z tych samych pól w odwrotnej kolejności. Siłę refleksu można zmienić przez krycie jego warstwy.

`obrot-pilki.gif` pokazuje obrót ze stałą prędkością i przykładowym cieniem, a `podglad.png` przedstawia osobne warstwy.
