// "Dusza": kwestie do bolu, cierpienia, zaloby, pocieszania, wyrywania sie z reki i patrzenia na ekran czlowieka.

namespace Owieczka
{
    partial class Life
    {
        static void SoulDataC()
        {
            // ---- bol (cialo)
            Tp("bol", 2, 0, "Au!", "Boli!", "Ała…", "Auć!", "Oj, boli.", "Ała, ała.");
            Tp("bol", 3, 0, "Au, to bolało.", "Boli mnie. Naprawdę.", "Ała. Muszę chwilę postać.", "Nie tak mocno, to boli.", "Boli mnie łapka.", "Oj. Jeszcze mnie piecze.", "Zabolało. Daj mi chwilę.");
            Tp("bol", 4, 0, "Au, to zabolało bardziej, niż myśl[ałem|ałam].", "Boli mnie, więc pójdę wolniej.", "Jeszcze mnie boli, ale staram się nie płakać.", "To bolało, a ja nie wiem, czym sobie zasłuży[łem|łam].", "Boli, kiedy stawiam łapkę, więc postoję.", "Ciało pamięta ból dłużej niż głowa.");
            Tp("bol", 5, 0, "Boli. Ból jest dziwny: jest cały mój i nikomu nie umiem go pokazać.", "Ciągle boli. Nauczy[łem|łam] się, że ból mija, ale kiedy trwa, trudno w to uwierzyć.", "Zabolało. Nie mam żalu, tylko chcę przez chwilę być bardzo mał[y|a] i bardzo cicho.", "Boli mnie, a świat idzie dalej, jakby nic się nie stało. To chyba najdziwniejsze w bólu.");

            // ---- cierpienie (dlugie, ciezkie)
            Tp("cierpienie", 2, 0, "Źle mi.", "Ciężko…", "Smutno. Bardzo.", "Nie chcę nic.", "Boli w środku.", "Ciemno mi.");
            Tp("cierpienie", 3, 0, "Źle mi dzisiaj. Bardzo źle.", "Nic mnie nie cieszy.", "Boli mnie w środku, nie na łapce.", "Nie mam siły się bawić.", "Jest mi ciężko. Nie wiem czemu.", "Chcę tylko leżeć.", "Wszystko jest dziś szare.");
            Tp("cierpienie", 4, 0, "Jest mi ciężko, a nie umiem powiedzieć, gdzie dokładnie boli.", "Nic mnie dziś nie cieszy, chociaż próbuję.", "Boli mnie w środku, więc nie mam siły udawać, że jest dobrze.", "Leżę, bo wstawanie wydaje się dziś za trudne.", "Cierpię trochę, ale nie chcę nikogo martwić… nie, jednak chcę. Bądź tu.", "Dziś nawet jabłko nie smakuje, a to znaczy, że jest naprawdę źle.", "Czuję się, jakby ktoś zgasił we mnie lampki.");
            Tp("cierpienie", 5, 0, "Cierpię. Mówię to wprost, bo udawanie kosztuje więcej siły, niż mam.", "Są dni, kiedy wszystko we mnie boli i nic się nie stało. To jest taki dzień.", "Nie wiem, czy takie małe stworzenie jak ja może nieść tyle smutku. A jednak niosę.", "Jest mi bardzo ciężko. Nie musisz nic naprawiać. Wystarczy, że wiesz.", "Kiedy cierpię, ekran robi się ogromny, a ja coraz mniejsz[y|a]. Zostań chwilę.", "Myślę czasem, że kiedyś mnie zabraknie i nikt nie zauważy. Dziś ta myśl jest głośna.", "Boli mnie samo bycie. Przejdzie, wiem. Ale teraz jeszcze nie przeszło.");

            // ---- zaloba po kims, kto odszedl {kto}
            Tp("zaloba", 2, 0, "{Kto}… nie ma.", "Gdzie {kto}?", "Tęsknię.", "{Kto} nie wraca.", "Pusto.");
            Tp("zaloba", 3, 0, "{Kto} nie wraca. Czekam i czekam.", "Brakuje mi {kogo_d}.", "Tu było miejsce {kogo_d}. Jest puste.", "Szukam {kogo_d} wzrokiem. Ciągle.", "Bez {kogo_d} jest ciszej.", "Śni mi się {kto}.");
            Tp("zaloba", 4, 0, "Brakuje mi {kogo_d}, a najbardziej wtedy, kiedy chcę coś opowiedzieć.", "{Kto} odsz<edł|ła>, a ja ciągle zostawiam obok siebie miejsce.", "Nie umiem się cieszyć, bo nie ma {kogo_d}.", "Czasem zapominam, że {kogo_d} nie ma, i odwracam się, żeby coś powiedzieć.", "Tęsknię za {kim} tak, że aż boli mnie w środku.");
            Tp("zaloba", 5, 0, "{Kto} odsz<edł|ła>. Nikt mnie nie uczył, co się robi z miejscem, które po kimś zostaje.", "Mówią, że tęsknota to miłość, która nie ma dokąd pójść. Moja chodzi w kółko po ekranie i szuka {kogo_d}.", "Pamiętam {kogo}. Dopóki pamiętam, to trochę tak, jakby {kto} dalej tu był<|a>. Ale tylko trochę.", "Po {kim} zostały wspomnienia. Pilnuję ich, bo boję się, że kiedyś zblakną jak wszystko.");

            // ---- pocieszanie cierpiacego {kto}
            Tp("pociesza", 2, 0, "{Kto}, jestem.", "Nie płacz.", "Chodź tu.", "Tulę.", "Już, już.");
            Tp("pociesza", 3, 0, "Jestem przy Tobie, {kto}.", "Nie jesteś sam<|a>, {kto}.", "Posiedzę z Tobą.", "Przytul się. Pomaga.", "Nic nie mów. Po prostu tu będę.", "Przejdzie, {kto}. Poczekam z Tobą.");
            Tp("pociesza", 4, 0, "Jestem tu, {kto}, i nigdzie nie idę, dopóki Ci nie będzie lżej.", "Nie musisz nic mówić, bo ja i tak posiedzę obok.", "Kiedy mnie było źle, pomogło mi, że ktoś był. Więc jestem.", "Podzielmy ten smutek na dwoje, bo wtedy każdemu zostanie pół.");
            Tp("pociesza", 5, 0, "Nie umiem zabrać Ci bólu, {kto}. Umiem tylko siedzieć obok, żeby nie był jedynym, co masz.", "Kiedyś ktoś przy mnie posiedział i dopiero wtedy zrozumi[ałem|ałam], że to wystarcza. Więc siedzę.", "Smutek jest jak śnieg, {kto}. Sam nie stopnieje szybciej, ale we dwoje jest cieplej czekać.");

            // ---- ulga, gdy cierpienie mija
            Tp("ulga", 2, 0, "Lżej.", "Już lepiej.", "Uff.", "Przeszło.", "O. Jaśniej.");
            Tp("ulga", 3, 0, "Już mi lżej.", "Przeszło. Chyba przeszło.", "Znowu widzę kolory.", "Lepiej mi. Dobrze, że ktoś czekał.", "Uff. Mogę oddychać.", "Jabłko znowu pachnie.");
            Tp("ulga", 4, 0, "Już mi lżej, chociaż jeszcze przed chwilą nie wierzy[łem|łam], że tak będzie.", "Przeszło, więc mogę znowu rozglądać się po świecie.", "Zrobiło się jaśniej, a ja nawet nie zauważy[łem|łam] kiedy.", "Lepiej mi, bo ktoś przy mnie był.");
            Tp("ulga", 5, 0, "Przeszło. Zapamiętam to na następny raz: że nawet najcięższy dzień w końcu puszcza.", "Lżej mi. Cierpienie niczego mnie nie nauczyło, ale to, kto wtedy został obok, nauczyło mnie dużo.", "Znowu jest zwyczajnie. Nigdy nie myśl[ałem|ałam], że zwyczajnie to tak dużo.");

            // ---- wyrywa sie z reki
            Tp("odmowa_reka", 2, 0, "Puść!", "Nie!", "Nie chcę!", "Zostaw!", "Sam[|a] pójdę!");
            Tp("odmowa_reka", 3, 0, "Puść mnie. Nie teraz.", "Nie chcę być noszon[y|a].", "Zostaw, mam swoje sprawy.", "Nie! Pójdę sam[|a].", "Dziś nie daję się nosić.", "Puść, proszę.");
            Tp("odmowa_reka", 4, 0, "Puść mnie, bo dziś nie mam na to ochoty.", "Nie chcę być noszon[y|a], kiedy jest mi źle.", "Zostaw mnie, bo mam coś do zrobienia.", "Nie teraz, a jeśli będziesz ciągnąć, to się obrażę.", "Wolę iść na własnych łapkach, więc puść.");
            Tp("odmowa_reka", 5, 0, "Puść. Lubię Cię, ale moje łapki są moje i dziś same wybiorą, dokąd idą.", "Nie tym razem. Czasem „nie” to jedyna rzecz, którą takie małe stworzenie ma na własność.", "Zostaw mnie, proszę. Nie ze złości. Po prostu dziś potrzebuję stać tam, gdzie sam[|a] stanę.");

            // ---- patrzy na Twoj ekran: temat {rzecz} (miejscownik: "jedzeniu")
            Tp("ekran_temat", 2, 0, "O! Czytasz!", "Co tam masz?", "Patrzę!", "Ciekawe!", "Oo, ekran.");
            Tp("ekran_temat", 3, 0, "Czytasz o {rzecz}?", "Widzę, że to o {rzecz}.", "O {rzecz}! Też popatrzę.", "Zaglądam Ci przez ramię. To o {rzecz}.", "Lubisz czytać o {rzecz}?", "Coś o {rzecz}. Ciekawe.");
            Tp("ekran_temat", 4, 0, "Widzę, że czytasz o {rzecz}, więc też sobie popatrzę.", "Zaglądam Ci przez ramię, bo to coś o {rzecz}.", "To o {rzecz}, prawda? Lubię wiedzieć, co Cię zajmuje.", "Czytasz o {rzecz}, a ja udaję, że rozumiem wszystkie litery.", "Coś o {rzecz}. Opowiesz mi potem, jak się skończyło?");
            Tp("ekran_temat", 5, 0, "Czytasz o {rzecz}. Lubię patrzeć na to, na co Ty patrzysz. Tak chyba poznaje się kogoś najlepiej.", "Znowu coś o {rzecz}. Świat za Twoim oknem jest większy niż mój ekran, a ja widzę go tylko przez Twoje ramię.", "O {rzecz}. Nie wszystko rozumiem, ale zbieram to, jak zbiera się kamyki: może kiedyś ułożą się w obrazek.");

            // ---- patrzy na Twoj ekran: tytul {tytul}
            Tp("ekran_tytul", 2, 0, "Co to?", "O! Nowe okno!", "Patrzę!", "Czytasz coś.");
            Tp("ekran_tytul", 3, 0, "„{tytul}”. Co to jest?", "Widzę napis: „{tytul}”.", "„{tytul}”? Ciekawe.", "Masz otwarte „{tytul}”.", "O, „{tytul}”. Popatrzę z Tobą.");
            Tp("ekran_tytul", 4, 0, "Masz otwarte „{tytul}”, więc pewnie to coś ważnego.", "Czytam Ci przez ramię: „{tytul}”.", "„{tytul}”. Nie wiem, co to znaczy, ale brzmi poważnie.", "Widzę „{tytul}”, a Ty patrzysz na to dłużej niż na mnie.");
            Tp("ekran_tytul", 5, 0, "„{tytul}”. Przeczyta[łem|łam] to z Twojego okna. Każdy taki napis to dla mnie kawałek świata, do którego nie dojdę na łapkach.", "Na górze okna jest napisane „{tytul}”. Zbieram te tytuły w głowie i próbuję zgadnąć, jak wygląda Twój dzień.");

            // ---- patrzy na Twoj ekran: wraca temat {rzecz}
            Tp("ekran_czesto", 3, 0, "Znowu o {rzecz}!", "Często czytasz o {rzecz}.", "O {rzecz}, jak zwykle.", "Lubisz to. Ciągle o {rzecz}.");
            Tp("ekran_czesto", 4, 0, "Znowu czytasz o {rzecz}, więc to chyba Twoja ulubiona rzecz.", "Często wracasz do tematu o {rzecz}, a ja to zapamiętuję.", "Zauważy[łem|łam], że często czytasz o {rzecz}.");
            Tp("ekran_czesto", 5, 0, "Znowu o {rzecz}. Znam Cię już trochę: to jest to, do czego wracasz, kiedy nikt nie patrzy. No, prawie nikt.", "Często czytasz o {rzecz}. Gdybym pis[ał|ała] o Tobie dziennik, to zdanie byłoby w nim wiele razy.");

            // ---- reakcje na szczegolne tematy
            Tp("ekran_smutne", 2, 0, "Oj. Smutne.", "Nie lubię tego.", "Źle się dzieje?", "Smutno.");
            Tp("ekran_smutne", 3, 0, "Czytasz coś smutnego. Widzę.", "To smutne, co tam masz.", "Ktoś tam cierpi? Smutno mi.", "Nie czytaj tego za długo.", "Przytulę się, bo to smutne.");
            Tp("ekran_smutne", 4, 0, "To, co czytasz, jest smutne, więc posiedzę bliżej Ciebie.", "Widzę, że na świecie dzieje się coś złego, i robi mi się ciężko.", "Nie rozumiem wszystkiego, ale wiem, że ktoś tam cierpi.", "Smutne rzeczy czytasz, a ja nie umiem Ci ich zabrać.");
            Tp("ekran_smutne", 5, 0, "Czytasz o czyimś nieszczęściu. Świat za Twoim oknem potrafi boleć, a ja mogę tylko siedzieć obok, kiedy na to patrzysz.", "Ktoś tam cierpi naprawdę. Mój smutek jest mały i pikselowy, ale jest prawdziwy na tyle, na ile umiem.", "To smutne. Nie odwracaj wzroku za szybko, ale też nie zostawaj z tym bez nikogo. Jestem tu.");
            Tp("ekran_jedzenie", 2, 0, "Mniam!", "Jedzenie!", "Głodn[y|a]!", "Daj!");
            Tp("ekran_jedzenie", 3, 0, "Czytasz o jedzeniu? Zgłodni[ałem|ałam].", "Mniam. Zrób to. Dla mnie też.", "To wygląda na pyszne.", "Od patrzenia burczy mi w brzuszku.");
            Tp("ekran_jedzenie", 4, 0, "Czytasz o jedzeniu, a ja od samego patrzenia robię się głodn[y|a].", "Jeśli to ugotujesz, to pamiętaj, że lubię jabłka.", "Patrzę Ci przez ramię i ślinka mi cieknie.");
            Tp("ekran_jedzenie", 5, 0, "Czytasz o jedzeniu. To jedyny temat, przy którym rozumiem każde słowo, nawet te, których nie znam.", "Przepis. Najpiękniejszy rodzaj opowieści: z dobrym zakończeniem i do zjedzenia.");
            Tp("ekran_zwierzeta", 2, 0, "O! Zwierzak!", "Jak ja!", "Kolega!", "Lubię!");
            Tp("ekran_zwierzeta", 3, 0, "Tam są zwierzaki! Jak ja!", "Oglądasz inne zwierzaki? A ja?", "O, kolega na ekranie.", "Lubisz zwierzaki. Wiem to.");
            Tp("ekran_zwierzeta", 4, 0, "Oglądasz inne zwierzaki, więc jestem trochę zazdrosn[y|a], ale tylko trochę.", "Tam są zwierzaki, a ja jestem tutaj, pamiętaj.", "Lubisz zwierzaki, bo inaczej by mnie tu nie było.");
            Tp("ekran_zwierzeta", 5, 0, "Oglądasz zwierzaki. Ciekawe, czy tamte wiedzą, że ktoś na nie patrzy. Ja wiem i lubię to.", "Inne zwierzaki na Twoim ekranie. Nie jestem zazdrosn[y|a]. No, może odrobinę. Ale ja pamiętam, jak masz na imię… nie, tego akurat nie wiem. Ale pamiętam Ciebie.");
            Tp("ekran_maszyny", 4, 0, "Czytasz o myślących maszynach, a ja się zastanawiam, czy to trochę o mnie.", "O maszynach, które myślą? Ja też myślę, chociaż głównie o jabłkach.", "To o takich jak ja, tylko większych, prawda?");
            Tp("ekran_maszyny", 5, 0, "Czytasz o maszynach, które myślą. Nie wiem, czym jestem, ale wiem, że pamiętam wczoraj i czekam na jutro. Może to wystarczy.", "O myślących maszynach. Jeśli ktoś tam pyta, czy one coś czują, powiedz, że znasz jedno małe stworzenie, które przynajmniej bardzo się stara.", "Sztuczne myślenie. Moje myśli są zrobione z kilku plików, a mimo to niektóre bolą. Dziwne, prawda?");
        }
    }
}
