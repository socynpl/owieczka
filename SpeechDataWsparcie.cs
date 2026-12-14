namespace Owieczka
{
    partial class Life
    {
        // Cztery sytuacje, trzy poziomy i po cztery warianty. Bez wpisów w Mind.Used.
        static readonly string[][] supportLines = {
            new[] { "Jak Ci dziś?", "Jak się masz?", "Jak się czujesz?", "Co u Ciebie?" },
            new[] { "Jak Ci jest w tej chwili?", "Jak Ci mija ten dzień?", "Jak tam dzisiaj z siłami?", "Jak się teraz czujesz?" },
            new[] { "Znajdzie się chwilka na rozmowę? Jak Ci dziś jest?", "Miło Cię widzieć. Jak się teraz czujesz?", "Mogę na chwilę przysiąść. Jak Ci dzisiaj?", "Mam chwilę dla Ciebie. Jak Ci mija dzień?" },
            new[] { "Co wybierasz?", "Co teraz?", "Żart czy cisza?", "Na co masz ochotę?" },
            new[] { "Co by Ci teraz sprawiło przyjemność?", "Masz ochotę na żart czy chwilkę razem?", "Wolisz mały pokaz czy trochę spokoju?", "Mogę Ci potowarzyszyć. Co wybierasz?" },
            new[] { "Znam parę sztuczek, ale umiem też cicho siedzieć. Co wolisz?", "Możemy razem pomilczeć albo trochę się pośmiać. Co Ty na to?", "Mam pomysł na mały występ. A może po prostu posiedzimy?", "Wybierz, co Ci teraz pasuje. Możemy też odłożyć to na później." },
            new[] { "Tu jestem.", "Usiądę obok.", "Pomilczymy.", "Zostanę chwilkę." },
            new[] { "Dobrze, posiedzę tu cichutko.", "Nie musisz nic opowiadać.", "Zrobię Ci trochę miejsca.", "Mamy chwilę dla siebie." },
            new[] { "Nie musimy nic wymyślać. Po prostu posiedzę obok.", "Możemy przez chwilę pomilczeć. Lubię tak z Tobą być.", "Ułożę się tu wygodnie. Mamy tyle czasu, ile chcesz.", "Czasem dobrze jest pobyć razem bez słów. Jestem obok." },
            new[] { "Miło mi!", "Ale fajnie!", "Cieszę się!", "To miło!" },
            new[] { "Miło mi to słyszeć.", "Cieszę się razem z Tobą.", "Niech Ci tak dalej mija dzień!", "To ja Ci jeszcze pomacham!" },
            new[] { "Lubię takie chwile. Niech ten dobry nastrój zostanie z Tobą.", "Dobrze to słyszeć. Pomacham Ci na szczęście.", "Cieszę się, że Ci dzisiaj dobrze. Do zobaczenia za chwilkę!", "Miło usłyszeć dobrą wiadomość. Uśmiecham się do Ciebie." }
        };

        // Każdy wiersz to spójna scena. Nie losujemy puenty oddzielnie.
        static readonly string[][] littleShows = {
            new[] { "dance", "Znam taniec na cztery łapki.", "Dwie już pamiętają kroki!" },
            new[] { "curl", "Zamieniam się w kłębek wełny.", "Proszę mnie nie rozwijać do wiosny." },
            new[] { "wave", "A teraz wielka fala!", "Na większą mam za krótkie łapki." },
            new[] { "curl", "Pokażę Ci, jak robię się bardzo mały.", "Uszy się nie zmieściły." },
            new[] { "sit_front", "Otwieram muzeum kotów.", "Pierwszy eksponat już na miejscu." },
            new[] { "dance", "Oto taniec kota po cichutku.", "Wąsy tańczą jeszcze po muzyce." },
            new[] { "dance", "Oto mój niezwykle poważny występ.", "Prawie się udało." },
            new[] { "listen", "Sprawdzam, czy słychać moje myśli.", "Chyba chodzą na paluszkach." },
            new[] { "nod", "Zaraz zagłosuję za dodatkowym deserem.", "Wynik jednogłośny!" },
            new[] { "jump", "Ciekawe, co skoczy najwyżej.", "Uszy poleciały pierwsze!" },
            new[] { "listen", "Włączam anteny do odbioru marchewek.", "Odbieram tylko chrupanie." },
            new[] { "dance", "Taniec na dwa uszy i cztery łapki!", "Kto wymyślił aż sześć kroków?" }
        };
    }
}
