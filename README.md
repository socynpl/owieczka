# Owieczka

Zwierzaki na pulpit Windows (C#/WinForms), w duchu eSheep: owieczka Bela, jeż Tuptuś, lisek Rudka i kot Mruczek. Chodzą po pasku zadań i krawędziach okien, zaprzyjaźniają się, kłócą, jedzą jabłka, grają w piłkę i tańczą do muzyki.

Do tego dekoracje świąteczne: lampki choinkowe z własnym sterownikiem i kolędami MIDI, padający śnieg, czapki Mikołaja, szaliki, bitwy na śnieżki i fajerwerki z hukiem i błyskiem.

## Uruchamianie

Gotowy program to `Owieczka.exe`. Ikona w zasobniku ma menu ze wszystkimi opcjami.

## Instalator

`installer\build-installer.ps1` buduje `installer\OwieczkaSetup.exe`: jeden plik, który instaluje Owieczkę dla bieżącego użytkownika (bez uprawnień administratora). Dodaje skróty, opcjonalny autostart i wpis w „Aplikacje i funkcje” z dezinstalatorem. Przenosi też zwierzaki z działającej Owieczki. `OwieczkaSetup.exe /quiet <folder>` instaluje po cichu.

## Kompilacja

Wystarczy kompilator C# dołączony do .NET Framework 4 w Windows:

```powershell
$fw='C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
& "$fw\csc.exe" /nologo /target:winexe /codepage:65001 /nowarn:414 /lib:"$fw\WPF" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll /r:System.Core.dll /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:WindowsBase.dll /out:Owieczka.exe Owieczka.cs XmlPet.cs Social.cs Surfaces.cs Life.cs LifeMore.cs Fun.cs Neon.cs Perf.cs Bela.cs Lights.cs LightsController.cs LightStyles.cs XmasMusic.cs PetLook.cs PetsController.cs Snow.cs Fireworks.cs Behaviors.cs Snowballs.cs Affection.cs
```

## Foldery

- `pets/` – zwierzaki w formacie XML eSheep (Tuptuś, Rudka, Mruczek). Inne zwierzaki eSheep można wrzucić do `pets/esheep/`.
- `muzyka/` – kolędy MIDI dla lampek (źródła w `muzyka/Zrodla.txt`).
- `tools/` – skrypty w Pythonie generujące zwierzaki i kolędy.
- `propozycje-zachowan.md` – lista zachowań (wszystkie są już w programie).
