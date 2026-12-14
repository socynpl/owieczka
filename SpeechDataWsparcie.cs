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
            new[] { "curl", "Pokażę Ci, jak robię się bardzo mały.", "Został ze mnie sam pyszczek." },
            new[] { "sit_front", "Otwieram muzeum kotów.", "Pierwszy eksponat już na miejscu." },
            new[] { "dance", "Oto taniec kota po cichutku.", "Wąsy tańczą jeszcze po muzyce." },
            new[] { "dance", "Oto mój niezwykle poważny występ.", "Prawie się udało." },
            new[] { "listen", "Sprawdzam, czy słychać moje myśli.", "Chyba chodzą na paluszkach." },
            new[] { "nod", "Zaraz zagłosuję za dodatkowym deserem.", "Wynik jednogłośny!" },
            new[] { "curl", "Zwijam się w kolczastą kulkę.", "Kolce na baczność, a ja na luzie." },
            new[] { "listen", "Nasłuchuję, czy gdzieś chrupie jabłko.", "Słyszę tylko swój brzuszek." },
            new[] { "dance", "Taniec jeża: ostrożnie, żeby nikogo nie ukłuć!", "Nikt nie ucierpiał. Sukces!" }
        };

        // ---- gorszy dzień (zasady: zrozumienie bez obiecywania, małe kroki z prawem do odmowy,
        //      kierowanie do ludzi, bez wywoływania winy, bez diagnozowania; poziomy mowy 2, 3, 4)
        // małe kroki (aktywizacja behawioralna)
        static readonly string[][] supportSteps = {
            new[] { "Łyk wody?", "Przeciągniemy się?", "Okno na chwilkę?", "Trzy oddechy?", "Rozprostujesz nogi?" },
            new[] { "Może łyk wody? Ja też się napiję.", "Przeciągnę się. Przeciągniesz się ze mną?", "Otworzysz na chwilę okno? Ciekawe, jak dziś pachnie powietrze.",
                    "Weźmy razem trzy spokojne oddechy.", "Przejdziesz się do kuchni i z powrotem? Popilnuję pulpitu." },
            new[] { "Jedna mała rzecz wystarczy. Może szklanka wody? Ja w tym czasie popilnuję pulpitu.", "Przeciągnijmy się razem: łapki do góry, potem w dół. Od razu trochę lżej.",
                    "Uchylisz okno? Trochę świeżego powietrza dobrze nam zrobi.", "Spróbujmy trzech spokojnych oddechów. Ja liczę, a Ty oddychasz.",
                    "Może krótki spacer po mieszkaniu albo do okna? Poczekam tutaj." }
        };
        static readonly string[][] supportStepDone = {
            new[] { "Brawo!", "Super!", "Udało się!" },
            new[] { "To się liczy. Brawo!", "Mała rzecz, a zrobiona.", "Dobra robota." },
            new[] { "Udało się zrobić coś dobrego dla siebie. To się liczy.", "Mały krok to też krok. Cieszę się razem z Tobą.", "Dziękuję za tę próbę. Na dziś to naprawdę dużo." }
        };
        static readonly string[][] supportStepLater = {
            new[] { "Dobrze.", "Nie szkodzi.", "Innym razem." },
            new[] { "Nie ma pośpiechu.", "Dobrze, odpoczywaj.", "Nic nie musisz." },
            new[] { "Nie szkodzi. Dziś wystarczy, że po prostu jesteś.", "Dobrze, nic na siłę. Zostanę obok.", "Innym razem. Teraz możemy po prostu pobyć razem." }
        };
        // odpowiedź na "Ciężko"
        static readonly string[][] supportGentle = {
            new[] { "Rozumiem.", "Dziękuję, że mówisz.", "Jestem obok." },
            new[] { "Dziękuję, że mi mówisz.", "Gorsze dni też się zdarzają.", "Brzmi, jakby było ciężko." },
            new[] { "Dziękuję, że mi mówisz. Gorsze dni się zdarzają i nie trzeba ich od razu naprawiać.", "Brzmi, jakby dziś było ciężko. Nie musisz udawać, że jest dobrze.",
                    "To w porządku, że jest gorzej. Nie musisz tego nikomu tłumaczyć." }
        };
        // odpowiedź na "Bez sił"
        static readonly string[][] supportTired = {
            new[] { "Odpocznijmy.", "Powoli.", "Bez pośpiechu." },
            new[] { "Możemy odpocząć razem.", "Nie trzeba dziś dużo.", "Powolutku wystarczy." },
            new[] { "Brak sił to znak, że trzeba odpocząć. Możemy zwolnić razem.", "Nie trzeba dziś być w formie. Wystarczy, że jesteś.", "Na dziś możemy zrobić mniej. To też jest w porządku." }
        };
        // przypomnienie o ludziach (zwierzak nie zastępuje bliskich)
        static readonly string[] supportPeople = {
            "Jest ktoś, do kogo można dziś napisać? Trzymam kciuki.",
            "Ja jestem tylko małym zwierzakiem. Ludzie umieją pomóc lepiej niż ja.",
            "Może ktoś bliski chętnie by Cię dziś usłyszał?"
        };
        // kilka ciężkich dni w tygodniu: spokojnie, raz na tydzień, z prawem do odmowy
        const string supportCrisis = "Od kilku dni jest Ci ciężko. Są ludzie, którzy chętnie posłuchają, o każdej porze i za darmo. Pokazać numery? Ja i tak tu będę.";
    }
}
