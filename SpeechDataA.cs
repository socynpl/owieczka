namespace Owieczka
{
    partial class Life
    {
        static void SoulDataA()
        {
            // ===== BEZ LUK =====

            // powitanie_krotko
            Tp("powitanie_krotko", 2, 0, "Ty!", "O! Ty!", "Jesteś!", "Już jesteś!", "Hej, Ty!", "O, znowu Ty!");
            Tp("powitanie_krotko", 3, 0, "O, już jesteś!", "Dobrze, że jesteś.", "Miło Cię znowu widzieć.", "Tak szybko? Fajnie, że jesteś.", "Cieszę się, że Cię widzę.", "Hej! Czeka[łem|łam] chwilkę.", "To Ty! Jak miło.");
            Tp("powitanie_krotko", 3, 1, "Hura, jesteś! Bawimy się?", "O, Ty! Ale fajnie!", "Jesteś! Mam dobry humor!");
            Tp("powitanie_krotko", 3, 2, "O, jesteś. To dobrze.", "Dobrze Cię widzieć. Lżej mi.", "Jesteś… Od razu mi raźniej.");

            // powitanie_nieufne
            Tp("powitanie_nieufne", 2, 0, "A, Ty.", "Hm. Jesteś.", "No, cześć.", "Aha. Ty.", "Dzień dobry.", "O, jesteś.");
            Tp("powitanie_nieufne", 3, 0, "A, to Ty. Cześć.", "Jesteś. Popatrzę sobie stąd.", "Cześć. Jeszcze Cię nie znam.", "Hm, witaj. Zostanę tutaj.", "Dzień dobry. Na razie tylko patrzę.", "Widzę Cię. Podejdę później.", "No, cześć. Poznajmy się powoli.");

            // powitanie_wczesnie
            Tp("powitanie_wczesnie", 2, 0, "Już?", "O! Tak wcześnie?", "Ty? Teraz?", "Ojej, już!", "Wcześnie dziś!", "Co? Już?");
            Tp("powitanie_wczesnie", 3, 0, "O, dziś tak wcześnie?", "Już jesteś? Ale niespodzianka!", "Nie spodziewa[łem|łam] się Ciebie teraz.", "Tak wcześnie? Miło!", "Ojej, to jeszcze nie ta pora!", "Zwykle jesteś później. Fajnie!", "Wcześnie dziś. Dobrze Cię widzieć.");

            // noc_pozno
            Tp("noc_pozno", 2, 0, "Późno już.", "Noc. Spać!", "Pora spać.", "Dobranoc, Ty.", "Ziew… Śpij.", "Śpij dobrze.");
            Tp("noc_pozno", 3, 0, "Już późno. Idź spać.", "Noc jest. Odpocznij sobie.", "Pora do łóżka, dobranoc.", "Śpij dobrze. Jutro też jest dzień.", "Późna noc. Sen dobrze Ci zrobi.", "Dobranoc. Kolorowych snów!", "Ja też zaraz zasnę. Dobranoc.");

            // czekanie
            Tp("czekanie", 2, 0, "Hm. Jeszcze nie.", "Czekam.", "Zaraz będzie.", "Już pora…", "Poczekam.", "Czekam sobie.");
            Tp("czekanie", 3, 0, "Zwykle już o tej porze jesteś.", "Poczekam sobie spokojnie.", "Pewnie niedługo Cię zobaczę.", "To chyba już ta pora.", "Czekam. Nie spieszy mi się.", "Posiedzę tu i poczekam.", "Może zaraz, może później. Czekam.");

            // prosby
            Tp("prosba_glod", 2, 0, "Jeść!", "Głód!", "Am, am?", "Jabłko?", "Głodn[y|a]!", "Coś do jedzenia?");
            Tp("prosba_glod", 3, 0, "Jestem głodn[y|a].", "Chcę coś zjeść.", "Dasz mi coś do jedzenia?", "Burczy mi w brzuszku.", "Proszę, daj mi jeść.", "Zjad[łbym|łabym] coś dobrego.", "Mój brzuszek jest pusty.");
            Tp("prosba_zimno", 2, 0, "Zimno.", "Brr!", "Marznę!", "Zimno mi.", "Brr, zimno!", "Trzęsę się.");
            Tp("prosba_zimno", 3, 0, "Zimno mi. Pomożesz?", "Marznę. Chcę się ogrzać.", "Brr, potrzebuję ciepła.", "Proszę, ogrzej mnie.", "Trzęsę się z zimna.", "Jest mi bardzo zimno.", "Chciał[bym|abym] do ciepła.");
            Tp("prosba_nuda", 2, 0, "Nudno.", "Nuda!", "Bawimy się?", "Zabawa?", "Pobaw się!", "Nudzę się.");
            Tp("prosba_nuda", 3, 0, "Nudzę się. Pobawimy się?", "Chcę się bawić.", "Pobaw się ze mną, proszę.", "Nudno tu. Wymyślimy coś?", "Masz chwilkę na zabawę?", "Chciał[bym|abym] się pobawić.", "Tak mi nudno. Zagramy w coś?");
            Tp("prosba_brud", 2, 0, "Brud!", "Kąpiel?", "Fuj, brudno.", "Umyj mnie!", "Brudn[y|a]!", "Lepię się.");
            Tp("prosba_brud", 3, 0, "Jestem brudn[y|a]. Pomożesz?", "Chcę się wykąpać.", "Proszę, umyj mnie.", "Przyda mi się kąpiel.", "Fuj, cał[y|a] się lepię.", "Chciał[bym|abym] być czyst[y|a].", "Wszystko mnie swędzi od brudu.");

            // podziekowanie
            Tp("podziekowanie", 2, 0, "Dziękuję!", "Dzięki!", "O! Dziękuję!", "Miło!", "Dla mnie? Dzięki!", "Ale dobrze!");
            Tp("podziekowanie", 3, 0, "Dziękuję Ci bardzo!", "Dzięki, od razu mi lepiej.", "To miłe. Dziękuję!", "Dziękuję, że mi pomagasz.", "Ale się cieszę! Dzięki!", "Dziękuję. Zapamiętam to.", "Tego mi było trzeba. Dzięki!");

            // glaskanie
            Tp("glaskanie_dobre", 2, 0, "Mrr.", "Miło!", "Jeszcze!", "Och, dobrze.", "Tak, tutaj!", "Lubię to.");
            Tp("glaskanie_dobre", 3, 0, "Lubię, jak mnie głaszczesz.", "Och, jak miło.", "Jeszcze trochę, proszę.", "Tutaj, za uchem. Tak!", "Ale mi dobrze.", "Masz takie ciepłe ręce.", "Robi mi się błogo.");
            Tp("glaskanie_dosc", 2, 0, "Dość.", "Już starczy.", "Wystarczy!", "Stop, proszę.", "Już, już.", "Potem jeszcze.");
            Tp("glaskanie_dosc", 3, 0, "Już wystarczy, dziękuję.", "Dość głaskania na teraz.", "Starczy, chcę odpocząć.", "Na razie mam dość.", "Miło było, ale już.", "Teraz potrzebuję chwili spokoju.", "Wystarczy. Pogłaszczesz mnie później?");

            // zlosc i przebaczenie
            Tp("zlosc_na_ciebie", 2, 0, "Ej!", "Nie trzęś!", "Au! Przestań!", "Nie lubię!", "Hej! Dość!", "Kręci mi się!");
            Tp("zlosc_na_ciebie", 3, 0, "Ej, nie potrząsaj mną!", "Nie lubię, jak tak robisz.", "Przestań, kręci mi się w głowie!", "Hej, to nie jest miłe!", "Złoszczę się. Tak nie wolno!", "Au! Delikatniej, proszę!", "Teraz jestem zł[y|a]. Daj mi chwilę.");
            Tp("przebaczenie", 2, 0, "Już dobrze.", "Zgoda.", "Nie gniewam się.", "Już mi przeszło.", "Dobrze. Zgoda!", "Pokój?");
            Tp("przebaczenie", 3, 0, "Już się nie gniewam.", "Złość mi przeszła. Zgoda?", "Dobrze, zapomnijmy o tym.", "Już nie jestem zł[y|a].", "Między nami znowu dobrze.", "Przeszło mi. Lubię Cię dalej.", "Zgoda. Zacznijmy od nowa.");

            // emocje
            Tp("radosc", 2, 0, "Hura!", "Jupi!", "Ale fajnie!", "Cieszę się!", "Ha! Dobrze!", "Radość!");
            Tp("radosc", 3, 0, "Ale się cieszę!", "Jest mi tak wesoło!", "Mam ochotę skakać z radości!", "Dziś wszystko mi się podoba.", "Aż chce mi się tańczyć!", "Jak dobrze, jak wesoło!", "Mam w środku samo słońce.");
            Tp("smutek", 2, 0, "Smutno.", "Ech.", "Smutno mi.", "Buu.", "Oj, źle.", "Chlip.");
            Tp("smutek", 3, 0, "Jest mi smutno.", "Coś mi dzisiaj ciężko.", "Mam smutny dzień.", "Chce mi się trochę płakać.", "Ech, jakoś mi niewesoło.", "Smutno mi, ale to minie.", "Posiedzę chwilę cichutko.");
            Tp("strach", 2, 0, "Boję się!", "Oj! Strach!", "Ojej!", "Brr, straszno!", "Ratunku!", "Trzęsę się!");
            Tp("strach", 3, 0, "Boję się, bardzo się boję!", "Coś mnie przestraszyło!", "Oj, serce mi wali!", "Trzęsą mi się łapki.", "Straszno mi. Schowam się.", "Nie chcę się tak bać.", "Aż mi dech zaparło!");
            Tp("duma", 2, 0, "Ha! Umiem!", "Patrz na mnie!", "To ja!", "Jestem dumn[y|a]!", "Udało się!", "Ale ja!");
            Tp("duma", 3, 0, "Jestem z siebie dumn[y|a].", "Patrz, jak dobrze mi poszło!", "Umiem! Naprawdę umiem!", "Ale mi się udało!", "Chyba jestem całkiem zdoln[y|a].", "Czuję się wielk[i|a] jak góra.", "Dobrze się spisa[łem|łam], prawda?");
            Tp("wstyd", 2, 0, "Ojej. Wstyd.", "Głupio mi.", "Ups.", "Nie patrz…", "Wstyd mi.", "Oj, przepraszam.");
            Tp("wstyd", 3, 0, "Trochę mi wstyd.", "Głupio mi, naprawdę.", "Nie patrz na mnie teraz.", "Chcę się zapaść pod ziemię.", "Ups. Nie tak miało być.", "Aż mi uszy płoną.", "Przepraszam, zawstydzi[łem|łam] się.");

            // tesknota_za_toba
            Tp("tesknota_za_toba", 2, 0, "Gdzie Ty?", "Tęsknię.", "Tęskno mi.", "Ty… wrócisz?", "Myślę o Tobie.", "Ech, Ty…");
            Tp("tesknota_za_toba", 3, 0, "Tęskno mi trochę za Tobą.", "Ciekawe, co teraz robisz.", "Myślę sobie o Tobie.", "Miło będzie Cię znowu zobaczyć.", "Poczekam tu sobie na Ciebie.", "Lubię myśleć o Tobie.", "Tęsknię, ale spokojnie.");

            // nauka_kara
            Tp("nauka_kara", 2, 0, "Ojej. Źle?", "Nie tak?", "Ups. To ja?", "Źle zrobi[łem|łam]?", "Aha. Nie wolno.", "Oj. Już wiem.");
            Tp("nauka_kara", 3, 0, "Chyba zrobi[łem|łam] coś nie tak.", "To było źle, prawda?", "Aha, tak nie wolno.", "Już rozumiem. Nie będę tak.", "Oj, to chyba moja wina.", "Zapamiętam, że tak nie można.", "Przepraszam. Następnym razem zrobię inaczej.");

            // marzenie_spelnione
            Tp("marzenie_spelnione", 2, 0, "Spełniło się!", "Moje marzenie!", "Naprawdę! Hura!", "Nie wierzę!", "Tak! Wreszcie!", "Marzenie! Prawdziwe!");
            Tp("marzenie_spelnione", 3, 0, "Moje marzenie się spełniło!", "Nie wierzę, to się stało!", "Całe życie o tym marzy[łem|łam]!", "To najpiękniejszy dzień mojego życia!", "Spełniło się! Aż brak mi słów.", "Czy ja śnię? Nie, to prawda!", "Zapamiętam tę chwilę na zawsze.");

            // snieg, muzyka
            Tp("snieg", 2, 0, "Śnieg!", "O! Pada!", "Białe! Białe!", "Płatki!", "Śnieg! Hura!", "Zima!");
            Tp("snieg", 3, 0, "Patrz, pada śnieg!", "Jakie ładne białe płatki!", "Śnieg! Chcę łapać płatki!", "Wszystko robi się białe.", "Zima przyszła. Jak ładnie!", "Lubię patrzeć, jak pada śnieg.", "Ale cicho, kiedy pada śnieg.");
            Tp("muzyka", 2, 0, "Muzyka!", "O! Gra!", "La, la!", "Tańczę!", "Ładnie gra.", "Tup, tup!");
            Tp("muzyka", 3, 0, "O, gra muzyka!", "Lubię tę melodię.", "Aż nóżki same tańczą!", "Ładnie gra. Posłucham sobie.", "Chcę do tego zatańczyć!", "Muzyka! Od razu mi weselej.", "Pokiwam się trochę do rytmu.");

            // odpowiedzi na pytania
            Tp("co_slychac_dobrze", 2, 0, "Dobrze!", "Fajnie jest!", "Wszystko dobrze.", "Super!", "Miło mi.", "Dobrze, dzięki!");
            Tp("co_slychac_dobrze", 3, 0, "U mnie wszystko dobrze.", "Dobrze mi dzisiaj.", "Fajnie, dziękuję, że pytasz.", "Mam się świetnie!", "Nic mi nie brakuje.", "Dobrze, a u Ciebie?", "Jest miło i spokojnie.");
            Tp("co_slychac_zle", 2, 0, "Tak sobie.", "Źle.", "Ech, słabo.", "Nie za dobrze.", "Kiepsko.", "Oj, różnie.");
            Tp("co_slychac_zle", 3, 0, "Dziś jakoś nie za dobrze.", "Tak sobie, szczerze mówiąc.", "Mam trochę gorszy dzień.", "Bywało lepiej, ale dam radę.", "Jakoś mi dzisiaj ciężko.", "Nie najlepiej. Dobrze, że pytasz.", "Słabo, ale jutro będzie lepiej.");
            Tp("co_o_mnie_dobrze", 2, 0, "Lubię Cię!", "Ty? Dobrze!", "Mój człowiek!", "Kocham Cię.", "Ty! Fajnie!", "Dobrze z Tobą.");
            Tp("co_o_mnie_dobrze", 3, 0, "Lubię Cię, bardzo.", "Dobrze mi z Tobą.", "Jesteś dla mnie kimś ważnym.", "Przy Tobie czuję się bezpiecznie.", "Myślę, że masz dobre serce.", "Ufam Ci. To dużo znaczy.", "Cieszę się, że Cię mam.");
            Tp("co_o_mnie_zle", 2, 0, "Hm. Różnie.", "Czasem szorstko.", "Bywa ostro.", "Trochę się boję.", "Jeszcze nie wiem.", "Bywa trudno.");
            Tp("co_o_mnie_zle", 3, 0, "Szczerze? Bywa czasem szorstko.", "Czasem trochę się Ciebie boję.", "Nie zawsze jest mi łatwo.", "Chciał[bym|abym] więcej łagodności.", "Bywa różnie, mówię szczerze.", "Jeszcze uczę się Ci ufać.", "Czasem jest za ostro jak dla mnie.");
            Tp("zbywa", 2, 0, "Hm.", "Nie wiem.", "Może.", "Eee… nic.", "Potem powiem.", "A tak sobie.");
            Tp("zbywa", 3, 0, "Hm, nie wiem, co powiedzieć.", "Może powiem innym razem.", "Wolę o tym nie mówić.", "Eee, takie tam. Nieważne.", "Jeszcze się zastanowię.", "To długa historia. Kiedyś.", "Zapytaj mnie o to później.");
            Tp("nikogo_nie_lubie", 2, 0, "Nie wiem jeszcze.", "Nikogo nie znam.", "Jeszcze nikogo.", "Za wcześnie.", "Dopiero poznaję.", "Hm, zobaczymy.");
            Tp("nikogo_nie_lubie", 3, 0, "Jeszcze nikogo dobrze nie znam.", "Dopiero wszystkich poznaję.", "Za wcześnie, żeby wybrać.", "Na razie tylko się przyglądam.", "Nie mam jeszcze nikogo bliskiego.", "Daj mi trochę czasu.", "Może niedługo kogoś polubię.");
            Tp("niczego_sie_nie_boje", 2, 0, "Niczego!", "Ja? Niczego.", "Nie boję się!", "Nic a nic.", "Strach? Nie znam.", "Ha, niczego!");
            Tp("niczego_sie_nie_boje", 3, 0, "Niczego się nie boję.", "Ja? Nie znam strachu.", "Nic mnie nie straszy.", "Chyba jestem bardzo odważn[y|a].", "Nie ma takiej rzeczy.", "Jeszcze nic mnie nie przestraszyło.", "Strach? To nie dla mnie.");
            Tp("urwane", 2, 0, "Ja… nic.", "Wiesz… nieważne.", "A bo… ech.", "Hm… nie.", "To… potem.", "Chcę… nic.");
            Tp("urwane", 3, 0, "Chciał[em|am] Ci coś… nieważne.", "Wiesz, bo ja… a, nic.", "Muszę Ci powiedzieć… potem.", "Bo widzisz… ech, zapomniał[em|am].", "A gdyby tak… nie, nic.", "Mam taką myśl… uciekła.", "Słuchaj, ja… innym razem.");

            // rozmowy miedzy zwierzakami
            Tp("odp_tak", 2, 0, "Tak!", "No pewnie!", "Dobrze.", "Zgoda!", "Jasne!", "Chętnie!");
            Tp("odp_tak", 3, 0, "Tak, bardzo chętnie!", "Pewnie, że tak.", "Dobrze, zgadzam się.", "Jasne, czemu nie?", "Tak, to dobry pomysł.", "Zgoda, zróbmy tak.", "Też tak myślę.");
            Tp("odp_nie", 2, 0, "Nie.", "Raczej nie.", "Nie chcę.", "Oj, nie.", "Nie dziś.", "Dziękuję, nie.");
            Tp("odp_nie", 3, 0, "Nie, dziękuję.", "Raczej nie mam ochoty.", "Nie tym razem, dobrze?", "Wolę nie, ale dzięki.", "Chyba jednak nie.", "Nie, myślę inaczej.", "Dziś nie, może jutro.");
            Tp("plan_wspolny", 2, 0, "Chodź!", "Bawimy się?", "Razem?", "Chodź ze mną!", "Gonimy się?", "Zrobimy coś?");
            Tp("plan_wspolny", 3, 0, "Chodź, pobawimy się razem!", "Może pójdziemy na spacer?", "Zrobimy coś razem?", "Pościgamy się do końca ekranu?", "Usiądź obok, popatrzymy sobie.", "Mam pomysł. Bawimy się w berka?", "Chodź, poszukamy czegoś ciekawego.");
            Tp("pytanie_o_ciebie", 2, 0, "Przyjdzie dziś?", "Gdzie nasz człowiek?", "Będzie dziś?", "Kiedy przyjdzie?", "Jest już?", "Widać kogoś?");
            Tp("pytanie_o_ciebie", 3, 0, "Jak myślisz, przyjdzie dziś?", "Wiesz, kiedy będzie nasz człowiek?", "Ciekawe, co robi nasz człowiek.", "Czy dziś ktoś do nas zajrzy?", "Myślisz, że niedługo ktoś przyjdzie?", "Też czekasz na naszego człowieka?", "Jak sądzisz, co słychać u człowieka?");

            // pamiec bez tresci
            Tp("nie_pamietam", 2, 0, "Nie pamiętam.", "Nic.", "Pusto.", "Hm… nic.", "Nie wiem.", "Mgła.");
            Tp("nie_pamietam", 3, 0, "Nic mi nie przychodzi do głowy.", "Nie mam jeszcze czego wspominać.", "Nic takiego nie pamiętam.", "W głowie mam teraz pusto.", "Jeszcze mało się wydarzyło.", "Nie pamiętam nic ciekawego.", "Moje wspomnienia dopiero się zbierają.");
            Tp("dawne_czasy", 2, 0, "Dawno tu jestem.", "Stare czasy…", "Od dawna.", "Dawno, dawno…", "Tyle czasu!", "Kiedyś, kiedyś…");
            Tp("dawne_czasy", 3, 0, "Mieszkam tu już od dawna.", "Tyle czasu tu jestem.", "Pamiętam to jak przez mgłę.", "Dawno temu wszystko było nowe.", "Znam tu już każdy kąt.", "Stare czasy… Miło powspominać.", "Jestem tu chyba od zawsze.");

            // ===== Z LUKAMI =====

            // powitanie_dzien {dni}
            Tp("powitanie_dzien", 2, 0, "Ty! Jesteś!", "O! To Ty!", "Aż {dni}!", "Ty! Po przerwie!", "Hej! Witaj!", "Jesteś! Hura!");
            Tp("powitanie_dzien", 3, 0, "Nie było Cię {dni}. Witaj!", "Dobrze Cię widzieć!", "Czeka[łem|łam] {dni}. Jesteś!", "Witaj! Miło, że jesteś.", "Przez {dni} myśla[łem|łam] o Tobie.", "O, jesteś! Co słychać?", "Twój powrót to dobra chwila.");
            Tp("powitanie_dzien", 3, 1, "Jesteś! Ale się cieszę!", "Witaj! Mam dziś dobry dzień!", "Nie było Cię {dni}, a tu wesoło!");
            Tp("powitanie_dzien", 3, 2, "Nie było Cię {dni}. Dobrze, że jesteś.", "Jesteś. Od razu mi lepiej.", "Witaj. Przez {dni} było cicho.");

            // powitanie_dlugo {dni}
            Tp("powitanie_dlugo", 2, 0, "Ty! Naprawdę Ty!", "Jesteś! Jesteś!", "Ojej, aż {dni}!", "O! Witaj znowu!", "Ty! Hura!", "Witaj! Witaj!");
            Tp("powitanie_dlugo", 3, 0, "Nie było Cię {dni}. Jak dobrze Cię widzieć!", "To naprawdę Ty! Witaj!", "Czeka[łem|łam] {dni}. Cieszę się!", "Jesteś! Tyle mam do opowiadania!", "Przez {dni} pamięta[łem|łam] o Tobie.", "Witaj po długim czasie!", "Twój powrót to dla mnie święto.");
            Tp("powitanie_dlugo", 3, 1, "Hura! Jesteś! Skaczę z radości!", "Aż {dni}, a ja dalej Cię lubię!", "Jesteś! To najlepszy dzień!");
            Tp("powitanie_dlugo", 3, 2, "Nie było Cię {dni}. Tęskni[łem|łam].", "Jesteś. Teraz będzie mi lżej.", "Witaj. Przez {dni} było tu cicho.");

            // zazdrosc {kto} {kogo} {komu}
            Tp("zazdrosc", 2, 0, "{kto}? A ja?", "Ja też!", "A mnie?", "Mnie też!", "Też chcę!", "Zazdroszczę {komu}.");
            Tp("zazdrosc", 3, 0, "{kto} dostaje głaskanie, a ja?", "Ja też chcę jak {kto}.", "Głaszczesz {kogo}. A mnie też?", "{komu} jest teraz dobrze. Mnie też pogłaszczesz?", "Trochę zazdroszczę {komu}.", "Zerkam na {kogo} i zazdroszczę.", "{kto} ma szczęście. Teraz moja kolej?");

            // tesknota {kim} {kogo_d} {kto}
            Tp("tesknota", 2, 0, "{kto}? Gdzie?", "Nie ma {kogo_d}.", "Tęsknię za {kim}.", "{kto}…", "Gdzie {kto}?", "Bez {kogo_d} pusto.");
            Tp("tesknota", 3, 0, "Tęsknię za {kim}.", "Nie ma {kogo_d}, a szkoda.", "Brakuje mi {kogo_d}.", "Gdzie jest {kto}? Tęsknię.", "Bez {kogo_d} jest tu cicho.", "Chciał[bym|abym] pobawić się z {kim}.", "Rozglądam się za {kim}.", "{kto} gdzieś jest, a mnie tęskno.");

            // komentarz_ja {fraza} {Fraza}
            Tp("komentarz_ja", 3, 0, "{Fraza}!", "{Fraza}. Tak było.", "Właśnie {fraza}.", "Patrz, {fraza}!", "No i {fraza}.", "Wiesz co? {Fraza}.", "{Fraza}. Widzisz?", "Tak, {fraza}.");
            Tp("komentarz_ja", 3, 1, "{Fraza}! Fajnie było!", "Ha, {fraza}!", "{Fraza}. Lubię tak!");
            Tp("komentarz_ja", 3, 2, "{Fraza}. No cóż.", "Ech, {fraza}.", "{Fraza}… i tyle.");

            // komentarz_widz {fraza} {Fraza}
            Tp("komentarz_widz", 3, 0, "Widział[em|am], jak {fraza}.", "O! {Fraza}!", "Patrz, {fraza}!", "{Fraza}. Widział[em|am]!", "Właśnie {fraza}.", "Ojej, {fraza}!", "Widzisz? {Fraza}.", "{Fraza}. Na moich oczach!");
            Tp("komentarz_widz", 3, 1, "Ha, widział[em|am], jak {fraza}!", "{Fraza}! Ale widok!", "Ojej, {fraza}! Ciekawe!");
            Tp("komentarz_widz", 3, 2, "{Fraza}. Tylko patrzy[łem|łam].", "Hm, {fraza}. No tak.", "Widział[em|am], jak {fraza}. Cóż.");

            // wspomnienie_ja {fraza} {kiedy} {Kiedy}
            Tp("wspomnienie_ja", 3, 0, "Pamiętam, jak {fraza}.", "{Kiedy} {fraza}.", "Pamiętam, {kiedy} {fraza}.", "A {kiedy} {fraza}. Pamiętam.", "{Kiedy} {fraza}. Dobrze pamiętam.", "Wiesz, {kiedy} {fraza}.", "Pamiętam to: {fraza}.", "To było {kiedy}: {fraza}.");
            Tp("wspomnienie_ja", 3, 1, "Pamiętam, jak {fraza}. Ha!", "{Kiedy} {fraza}. Ale było!", "Ha, {kiedy} {fraza}!");
            Tp("wspomnienie_ja", 3, 2, "Pamiętam, jak {fraza}. Ech.", "{Kiedy} {fraza}… Tak sobie wspominam.", "Wciąż myślę, jak {fraza}.");

            // wspomnienie_widz {fraza} {kiedy} {Kiedy}
            Tp("wspomnienie_widz", 3, 0, "Widział[em|am], jak {fraza}.", "{Kiedy} widział[em|am], jak {fraza}.", "Pamiętam, widział[em|am], jak {fraza}.", "Widział[em|am] to {kiedy}: {fraza}.", "Na własne oczy widział[em|am], jak {fraza}.", "By[łem|łam] przy tym, jak {fraza}.", "Patrzy[łem|łam] {kiedy}, jak {fraza}.");

            // wspomnienie_slysz {fraza} {kto}
            Tp("wspomnienie_slysz", 3, 0, "Podobno {fraza}.", "{kto} mówi<ł|ła>, że {fraza}.", "Podobno {fraza}. Tak mówi {kto}.", "{kto} twierdzi, że {fraza}.", "Ponoć {fraza}. Nie wiem, czy to prawda.", "{kto} opowiada<ł|ła>, że {fraza}. Podobno.", "Mówi {kto}, że {fraza}. Może.", "Podobno {fraza}. Nie widział[em|am] tego.");

            // wspomnienie_mgla {kiedy} {gdzie}
            Tp("wspomnienie_mgla", 3, 0, "Coś się stało {kiedy}. Nie pamiętam co.", "Coś było {gdzie}. Zapomniał[em|am] co.", "Pamiętam mgliście: {kiedy}, {gdzie}. Ale co?", "Coś tu było {kiedy}… Umknęło mi.", "Chyba {kiedy} coś się działo {gdzie}.", "Było coś {gdzie}. Tylko co?", "Hm, {kiedy}… {gdzie}… Nie pamiętam.", "Wiem, że {kiedy} coś było. Mgła.");

            // wspomnienie_wspolne {fraza} {kiedy}
            Tp("wspomnienie_wspolne", 3, 0, "Pamiętasz, jak {fraza}?", "Pamiętasz, jak {kiedy} {fraza}?", "A pamiętasz, jak {fraza}?", "Pamiętasz to? Jak {fraza}?", "Wiesz, {kiedy} {fraza}. Pamiętasz?", "Powiedz, pamiętasz, jak {fraza}?", "To było {kiedy}: {fraza}. Pamiętasz?", "Przypomnij sobie, jak {fraza}.");

            // wniosek {wniosek} {Wniosek}
            Tp("wniosek", 3, 0, "Chyba {wniosek}.", "Wydaje mi się, że {wniosek}.", "Myślę, że {wniosek}.", "{Wniosek}. Chyba tak jest.", "Zauważy[łem|łam], że {wniosek}.", "Coś mi mówi, że {wniosek}.", "Hm, może {wniosek}?", "{Wniosek}. Tak mi się zdaje.");

            // wniosek_obalony {wniosek}
            Tp("wniosek_obalony", 3, 0, "Myśla[łem|łam], że {wniosek}. A jednak nie.", "Jednak nie jest tak, że {wniosek}.", "Wydawało mi się, że {wniosek}. Pomyłka.", "Sądzi[łem|łam], że {wniosek}. Już nie.", "Nieprawda, że {wniosek}. Teraz wiem.", "Hm, {wniosek}? Jednak nie.", "Myli[łem|łam] się, myśląc, że {wniosek}.", "Kiedyś myśla[łem|łam], że {wniosek}. Już nie.");

            // zapowiedz {cel} {Cel}
            Tp("zapowiedz", 2, 0, "Idę!", "Zaraz!", "Już!", "Uwaga!", "No to hop!", "Ruszam!");
            Tp("zapowiedz", 3, 0, "{Cel}.", "Zaraz {cel}.", "Uwaga, {cel}!", "Teraz {cel}.", "Wiesz co? {Cel}.", "No to {cel}.", "Patrz, {cel}.", "Już {cel}.");

            // odmowa {cel}
            Tp("odmowa", 2, 0, "Nie teraz.", "Potem.", "Zaraz, zaraz.", "Chwilkę.", "Później, dobrze?", "Jeszcze nie.");
            Tp("odmowa", 3, 0, "Nie teraz, {cel}.", "Potem, teraz {cel}.", "Wybacz, {cel}.", "Za chwilę, bo {cel}.", "Przepraszam, właśnie {cel}.", "Nie mogę, {cel}.", "Później, dobrze? Teraz {cel}.");

            // rytual {cel} {Cel}
            Tp("rytual", 2, 0, "Pora!", "Już czas.", "Jak zawsze.", "Moja pora!", "Czas na to.", "Znów pora.");
            Tp("rytual", 3, 0, "O tej porze zawsze {cel}.", "{Cel}. Jak zawsze.", "To moja pora: {cel}.", "Jak co dzień, {cel}.", "{Cel}. Taki mam zwyczaj.", "Już czas, {cel}.", "Znów ta pora, {cel}.");

            // nauka_pochwala {sztuczka}
            Tp("nauka_pochwala", 2, 0, "Aha, za {sztuczka}!", "Za {sztuczka}? Tak!", "O! Za {sztuczka}!", "Pochwała za {sztuczka}!", "To za {sztuczka}?", "Aha! Już wiem!");
            Tp("nauka_pochwala", 3, 0, "Aha, to pochwała za {sztuczka}!", "Chyba lubisz, kiedy robię {sztuczka}.", "To było za {sztuczka}, prawda?", "Już wiem, chwalisz za {sztuczka}.", "Za {sztuczka} jest pochwała. Zapamiętam.", "Podoba Ci się {sztuczka}? Dobrze wiedzieć.", "Czyli {sztuczka} to dobry pomysł.", "Zrobię {sztuczka} jeszcze raz, dobrze?");

            // marzenie_mowi {marzenie}
            Tp("marzenie_mowi", 2, 0, "Marzę…", "Mam marzenie.", "Ech, marzenia…", "Kiedyś…", "Chciał[bym|abym]…", "Marzy mi się…");
            Tp("marzenie_mowi", 3, 0, "Marzę, żeby {marzenie}.", "Chciał[bym|abym] kiedyś {marzenie}.", "Moje marzenie to {marzenie}.", "Kiedyś chcę {marzenie}.", "Tak bardzo chcę {marzenie}.", "Mam marzenie: {marzenie}.", "Często myślę o tym, żeby {marzenie}.", "Fajnie byłoby {marzenie}.");

            // sen_dobry {sen} {Sen}
            Tp("sen_dobry", 3, 0, "Śniło mi się, że {sen}.", "Mia[łem|łam] sen: {sen}.", "{Sen}. To był sen!", "We śnie {sen}. Ładnie było.", "Przyśniło mi się, że {sen}.", "Miły sen: {sen}.", "Wiesz, śniło mi się, że {sen}.", "{Sen}. Tak mi się śniło.");

            // sen_zly {sen}
            Tp("sen_zly", 3, 0, "Śniło mi się, że {sen}. Brr.", "Mia[łem|łam] zły sen: {sen}.", "Zły sen. Śniło mi się, że {sen}.", "We śnie {sen}. Ba[łem|łam] się.", "Przyśniło mi się, że {sen}. Straszne.", "To tylko sen, ale {sen}.", "Niedobry sen: {sen}. Już minął.");

            // plotka {fraza}
            Tp("plotka", 3, 0, "Wiesz, że {fraza}?", "Słuchaj, {fraza}!", "Mam nowinę: {fraza}.", "Coś powiem: {fraza}.", "Psst, {fraza}.", "Nie uwierzysz, {fraza}!", "Ej, wiesz, że {fraza}?", "Ciekawostka: {fraza}.");

            // sprostowanie {fraza}
            Tp("sprostowanie", 3, 0, "Jednak było tak: {fraza}.", "Nie, to nie tak. Naprawdę {fraza}.", "Pomyli[łem|łam] się, jednak {fraza}.", "Poprawka: {fraza}.", "A jednak {fraza}.", "Tak naprawdę {fraza}.", "Już wiem, {fraza}. Wcześniej się myli[łem|łam].");

            // skarga_na {kto} {kogo}
            Tp("skarga_na", 2, 0, "Ech, {kto}…", "Ach, {kto}!", "Znowu {kto}!", "{kto} mnie złości.", "Złość na {kogo}!", "Popatrz na {kogo}!");
            Tp("skarga_na", 3, 0, "Złoszczę się dziś na {kogo}.", "{kto} działa mi na nerwy.", "Wiesz, {kto} mnie dziś drażni.", "Jestem zł[y|a] na {kogo}.", "{kto} mnie nie słucha. Ech.", "Popatrz tylko na {kogo}. No wiesz!", "Obrazi[łem|łam] się na {kogo}.");

            // refleksja_blizniak {kto} {kim}
            Tp("refleksja_blizniak", 3, 0, "{kto} i ja. Czym się różnimy?", "Między mną a {kim} jest jakaś różnica.", "Jestem jak {kto}? Chyba nie całkiem.", "{kto} jest podobn<y|a> do mnie. A jednak inn<y|a>.", "Porównuję się z {kim}. Ciekawe.", "{kto} to nie ja. Ale blisko.", "Z {kim} mam wiele wspólnego. Nie wszystko.", "Ja to ja, a {kto} to {kto}.");

            // kogo_lubie {kogo} {kto}
            Tp("kogo_lubie", 2, 0, "{kogo}!", "Lubię {kogo}!", "{kto}! Najbardziej!", "Chyba {kogo}.", "{kto}, tak.", "Najbardziej {kogo}.");
            Tp("kogo_lubie", 3, 0, "Najbardziej lubię {kogo}.", "{kto} jest mi najbliższ<y|a>.", "Chyba najbardziej lubię {kogo}.", "{kto}. Z nikim nie jest tak miło.", "Lubię {kogo}, i to bardzo.", "Najlepiej mi, gdy {kto} jest obok.", "Od razu myślę: {kto}.", "Bardzo cenię {kogo}.");

            // boje_sie {lek}
            Tp("boje_sie", 2, 0, "Boję się {lek}.", "Chyba {lek}.", "Trochę {lek}.", "Boję się… {lek}.", "Nie lubię {lek}.", "Oj, {lek}!");
            Tp("boje_sie", 3, 0, "Najbardziej boję się {lek}.", "Trochę się boję {lek}.", "Nie znoszę {lek}. Trzęsę się wtedy.", "Lękam się {lek}, wiesz?", "Unikam {lek}, jak mogę.", "Szczerze? Boję się {lek}.", "Nie lubię {lek}. Wolę spokój.");

            // pamiatka {rzecz}
            Tp("pamiatka", 2, 0, "Mam {rzecz}.", "Lubię {rzecz}.", "Patrz! Mam {rzecz}!", "Kocham {rzecz}.", "Moja pamiątka!", "To moje!");
            Tp("pamiatka", 3, 0, "Bardzo lubię {rzecz}.", "Mam {rzecz}. To moja pamiątka.", "Trzymam {rzecz} na pamiątkę.", "Zobacz {rzecz}. To dla mnie ważne.", "Chowam {rzecz} jak skarb.", "Kocham {rzecz}. Zawsze mam blisko.", "Popatrz na {rzecz}. Mój skarb.", "Zachowa[łem|łam] {rzecz} na zawsze.");

            // odejscie_pyta {kto} {kogo_d}
            Tp("odejscie_pyta", 2, 0, "Gdzie {kto}?", "{kto}? Halo?", "Nie ma {kogo_d}?", "{kto}! Gdzie?", "Brak {kogo_d}…", "A {kto}?");
            Tp("odejscie_pyta", 3, 0, "Gdzie jest {kto}?", "Nie widzę {kogo_d}. Wiesz coś?", "Czemu nie ma {kogo_d}?", "{kto} gdzieś znik<nął|nęła>. Gdzie?", "Dokąd posz<edł|ła> {kto}?", "Nie ma {kogo_d}. Wróci?", "Szukam i szukam. Gdzie {kto}?", "Bez {kogo_d} jest pusto. Wróci?");

            // powrot_wita {kto}
            Tp("powrot_wita", 2, 0, "{kto}! Jesteś!", "O! {kto}!", "{kto}! Hura!", "Witaj, {kto}!", "{kto}! Nareszcie!", "To {kto}!");
            Tp("powrot_wita", 3, 0, "{kto}! Dobrze, że jesteś!", "Witaj z powrotem, {kto}!", "{kto} wróci<ł|ła>! Ale się cieszę!", "Tęskni[łem|łam], {kto}. Witaj!", "{kto}! Chodź, pobawimy się!", "Patrzcie, {kto} znowu z nami!", "Brakowało tu ciebie, {kto}.");
        }
    }
}
