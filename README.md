# Owieczka

Zwierzaki na pulpit Windows (C#/WinForms), w duchu eSheep: owieczka Bela, jeż Tuptuś, lisek Rudka i kot Mruczek. Chodzą po pasku zadań i krawędziach okien, zaprzyjaźniają się, kłócą, jedzą jabłka, grają w piłkę i tańczą do muzyki.

Do tego dekoracje świąteczne: lampki choinkowe z własnym sterownikiem i kolędami MIDI, padający śnieg, czapki Mikołaja, szaliki, bitwy na śnieżki i fajerwerki z hukiem i błyskiem.

Zwierzaki mają też potrzeby (głód, nuda, zimno, czystość) i własne rzeczy: miskę, kocyk, ognisko, balię, domek, skrzynię ze skarbami i choinkę, którą same ubierają.

„Dusza” daje im pamięć, charakter i mowę: zapamiętują, co je spotkało, mają opinie, marzenia, sny i dzienniki, rozmawiają ze sobą, zadają pytania w dymkach i reagują na odpowiedzi. Czują też ból i smutek, pocieszają się nawzajem, a z wysokości schodzą powoli. Mogą komentować to, co widać na ekranie (opcję wyłącza się w ustawieniach; do plików trafia tylko temat, nigdy tytuły okien ani treść stron).

Tuptuś ma dwa wyglądy: rysunkowy (domyślny) i realistyczny, wybierany w ustawieniach.

## Uruchamianie

Gotowy program to `Owieczka.exe`. Ikona w zasobniku ma menu ze wszystkimi opcjami.

## Instalator

`installer\build-installer.ps1` buduje `installer\OwieczkaSetup.exe`: jeden plik, który instaluje Owieczkę dla bieżącego użytkownika (bez uprawnień administratora). Dodaje skróty, opcjonalny autostart i wpis w „Aplikacje i funkcje” z dezinstalatorem. Przenosi też zwierzaki z działającej Owieczki. `OwieczkaSetup.exe /quiet <folder>` instaluje po cichu.

## Kompilacja

Wystarczy kompilator C# dołączony do .NET Framework 4 w Windows:

```powershell
powershell -ExecutionPolicy Bypass -File tools\build.ps1 Owieczka.exe
```

## Foldery

- `pets/` – zwierzaki w formacie XML eSheep (Bela, Tuptuś, Rudka, Mruczek), w `pets/warianty/` realistyczny Tuptuś. Inne zwierzaki eSheep można wczytać z menu „Wczytaj zwierzaka z pliku XML…”.
- `muzyka/` – kolędy MIDI dla lampek (źródła w `muzyka/Zrodla.txt`).
- `tools/` – skrypt budujący program oraz skrypty w Pythonie generujące zwierzaki i kolędy.
