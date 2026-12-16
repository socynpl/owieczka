// "Dusza" 6/9: jezyk - intencje, dobor tresci, etapy mowy, osiem glosow, odmiana imion,
// zasada prawdy, limity mowienia, pytania do czlowieka, rozmowa na zyczenie.
// Projekt: projekt-dusza.md, rozdzial 4 i 6.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Owieczka
{
    partial class Life
    {
        // ------------------------------------------------- szablony
        static readonly Dictionary<string, List<string>> templates = new Dictionary<string, List<string>>();
        public static int TemplateCount;
        static void Tp(string intent, int stage, int mood, params string[] variants)
        {
            string key = intent + "|" + stage + "|" + mood;
            List<string> l;
            if (!templates.TryGetValue(key, out l)) templates[key] = l = new List<string>();
            l.AddRange(variants); TemplateCount += variants.Length;
        }

        static readonly string[][] VoiceWords =
        {
            new[] { "naprawdę", "miło", "ciepło" }, new[] { "ha", "no proszę", "phi" }, new[] { "ciekawe", "hm", "kto wie" }, new[] { "mniam", "pycha", "smakowicie" },
            new[] { "ojej", "chyba", "może" }, new[] { "ech", "też coś", "no tak" }, new[] { "hop", "juhu", "patrz" }, new[] { "spokojnie", "w porządku", "czuwam" }
        };
        // cegielki glosu: [glos][0 = poczatek zdania, 1 = koniec zdania]; odmiana A bierze parzyste, B nieparzyste
        static readonly string[][][] VoiceBricks =
        {
            new[] { new[] { "Wiesz, ", "Posłuchaj, ", "Och, ", "Mój drogi świecie, ", "Wiesz co, ", "Powiem Ci: " }, new[] { " Miło, prawda?", " Tak mi dobrze.", " Lubię to.", " Ciepło mi od tego.", " Dobrze nam tu.", " Miło." } },
            new[] { new[] { "No, ", "Ha! ", "Słuchaj, ", "A co! ", "No proszę, ", "Phi, " }, new[] { " I co Ty na to?", " Ha!", " Tak właśnie.", " Nie ma mocnych.", " Kto jak nie ja?", " I już." } },
            new[] { new[] { "Hm… ", "Ciekawe… ", "Tak sobie myślę: ", "Wiesz… ", "Zastanawiam się… ", "Kto wie… " }, new[] { " Ciekawe dlaczego.", " Tak mi się wydaje.", " Pomyślę o tym.", " Świat jest dziwny.", " Hm.", " Kto to wie." } },
            new[] { new[] { "Mniam… ", "O, ", "Wiesz co? ", "Hmm, ", "Słuchaj, ", "Mmm, " }, new[] { " A teraz coś na ząb.", " Zgłodnia[łem|łam] od tego.", " Pycha.", " Przydałoby się jabłko.", " Mniam.", " I przekąska." } },
            new[] { new[] { "…", "Ojej, ", "Em… ", "Chyba… ", "Przepraszam, ", "Może… " }, new[] { " …chyba.", " Tak myślę.", " Jeśli można.", " …no.", " Przepraszam.", " Tak cichutko mówię." } },
            new[] { new[] { "Ech, ", "No tak. ", "Też coś… ", "Wiadomo: ", "Ech… ", "No i proszę. " }, new[] { " Ech.", " Jak zwykle.", " No trudno.", " Mogło być gorzej.", " Też mi nowina.", " I tyle." } },
            new[] { new[] { "Hop! ", "Patrz! ", "Juhu! ", "Ej, ej! ", "Hej! ", "Raz, dwa: " }, new[] { " Hop!", " Jeszcze raz!", " Juhu!", " Ale jazda!", " Szybko, szybko!", " I skok!" } },
            new[] { new[] { "Melduję: ", "Spokojnie. ", "Sprawdził[em|am]: ", "W porządku. ", "Uwaga: ", "Czuwam. " }, new[] { " Wszystko pod kontrolą.", " Pilnuję.", " Możesz odetchnąć.", " Czuwam.", " Spokojnie.", " Tak ma być." } },
        };

        static void SoulDataInit()
        {
            // etap 1: same dzwieki (nastroj 0 dowolny, 1 pogodny, 2 przygaszony)
            Tp("dzwiek", 1, 0, "Pi!", "Mrr.", "Mi?", "Pip.", "Uu.", "Ha!", "Mm.", "Pi, pi.");
            Tp("dzwiek", 1, 1, "Pi! Pi!", "Mrrr!", "Juu!", "Hi hi!", "Pip pip!", "Aa!");
            Tp("dzwiek", 1, 2, "Mi…", "Uuu…", "Pi…", "Hm…", "Chlip.", "Mm…");
            // intencje, ktorych uzywa tylko silnik
            Tp("przeprosiny", 2, 0, "Przepraszam.", "Zgoda?", "{Kto}… przepraszam.", "Już dobrze?", "Sorki.");
            Tp("przeprosiny", 3, 0, "Przepraszam, {kto}.", "Nie chcę się kłócić.", "Zgoda, {kto}?", "Głupio wyszło. Przepraszam.", "Już się nie gniewam.", "Pogódźmy się, {kto}.", "Chodź, przytulę Cię na zgodę.");
            Tp("przeprosiny", 4, 0, "Przepraszam, {kto}, bo nie lubię, kiedy się kłócimy.", "Głupio mi, więc przysz[edłem|łam] się pogodzić.", "Nie warto się gniewać, kiedy można się przytulić.", "Przepraszam, {kto}. Kłótnia jest gorsza niż zimno.", "Zgoda? Bo bez Ciebie jest tu jakoś pusto.");
            Tp("przeprosiny", 5, 0, "Wiesz, {kto}, gniew stygnie szybciej niż ognisko. Przepraszam.", "Przysz[edłem|łam], bo kłótnia to za mało, żeby stracić przyjaciela.", "Pokłóciliśmy się o drobiazg, a ja pamiętam ważniejsze rzeczy. Zgoda?", "Z każdej kłótni zostaje mi tylko to, że potem się godzimy. Chodź.");
            Tp("roslina_patrzy", 2, 0, "Rośnie!", "Listek!", "Oo, roślinka.", "Większa!", "Zielone.");
            Tp("roslina_patrzy", 3, 0, "Urosła. Jest większa.", "Ma nowy listek.", "Rośnie powoli, ale rośnie.", "Pilnuję jej.", "Lubię na nią patrzeć.", "Jeszcze trochę i będzie duża.");
            Tp("roslina_patrzy", 4, 0, "Urosła, chociaż wcale nie widać, kiedy to robi.", "Przychodzę tu, bo lubię patrzeć, jak rośnie.", "Jest większa niż ostatnio, więc dobrze jej tutaj.", "Pilnuję jej, bo kiedyś będzie z niej drzewo.");
            Tp("roslina_patrzy", 5, 0, "Rośnie tak wolno, że trzeba pamiętać, jaka była, żeby to zobaczyć. Ja pamiętam.", "Roślina nigdzie się nie spieszy. Uczę się tego od niej.", "Kiedyś była nasionkiem w ziemi. Lubię rzeczy, które mają swoją historię.");
            Tp("praca_dlugo", 3, 0, "Długo dziś pracujesz.", "Dużo dziś pracy.", "Może mała przerwa?", "Pracujesz i pracujesz.");
            Tp("praca_dlugo", 4, 0, "Długo dziś pracujesz, więc może chwila przerwy?", "Pracujesz od dawna, a ja tu jestem, gdyby co.", "Dużo dziś pracy, ale zrobisz to. Wiem.");
            Tp("praca_dlugo", 5, 0, "Długo dziś pracujesz. Ja też mam swoje sprawy, ale chętnie popatrzę, jak odpoczywasz.", "Już długo pracujesz. Nawet ognisko czasem musi przygasnąć, żeby potem lepiej grzać.");
            Tp("odp_user", 2, 1, "Tak!", "Juhu!", "Dobrze!", "Mhm!", "Aha!");
            Tp("odp_user", 2, 2, "Aha.", "Och.", "Hm.", "No tak.", "Mhm.");
            Tp("odp_user", 3, 1, "To dobrze!", "Cieszę się.", "Tak myśl[ałem|ałam]!", "Zapamiętam to.", "Miło to słyszeć.");
            Tp("odp_user", 3, 2, "Aha. Zapamiętam.", "Och. No dobrze.", "Rozumiem.", "Szkoda. Ale dziękuję.", "Hm. Pomyślę o tym.");
            Tp("odp_user", 4, 1, "To dobrze, bo właśnie tak myśl[ałem|ałam].", "Cieszę się i zapamiętam to na długo.", "Dziękuję, że mi mówisz.");
            Tp("odp_user", 4, 2, "Rozumiem, chociaż liczy[łem|łam] na coś innego.", "Dobrze, że mówisz prawdę, nawet jeśli trochę kłuje.", "Zapamiętam, ale dalej Cię lubię.");
            Tp("odp_user_cisza", 3, 0, "Nie musisz odpowiadać.", "To może innym razem.", "Cisza też jest odpowiedzią.", "Dobrze, zapytam kiedy indziej.");
            Tp("przypomnienie_snieg", 3, 0, "Pamiętam, że nie przepadasz za śniegiem. A pada!", "Śnieg! A Ty za nim nie przepadasz.", "Pada. Pamiętam, że to nie Twoja pogoda.");
            Tp("przypomnienie_snieg", 4, 0, "Pamiętam, że nie lubisz śniegu, a jednak znowu pada.", "Mówisz, że śnieg to nie Twoja pogoda, ale ja się cieszę za nas dwoje.");
            Tp("odp_plotka", 2, 0, "Naprawdę?", "Oo!", "Coś takiego!", "Serio?", "No, no!", "Aha!");
            Tp("odp_plotka", 3, 0, "Naprawdę? Nie wiedzia[łem|łam].", "Coś takiego!", "No proszę, kto by pomyślał.", "Oo, dobrze wiedzieć.", "Serio? Opowiedz jeszcze.", "Zapamiętam to.", "Ciekawe rzeczy opowiadasz.");
            Tp("odp_plotka", 4, 0, "Naprawdę? Nie wiedzia[łem|łam], ale teraz już wiem.", "Coś takiego, a ja nic nie zauważy[łem|łam]!", "Dobrze, że mówisz, bo lubię wiedzieć, co się dzieje.", "Serio? To zapamiętam, chociaż wiem to tylko od Ciebie.", "No proszę, a myśl[ałem|ałam], że nic mnie już dziś nie zdziwi.");
            Tp("odp_wspomnienie", 2, 0, "Pamiętam!", "Tak, tak!", "Oj, pamiętam.", "No pewnie!", "Mhm!");
            Tp("odp_wspomnienie", 3, 0, "Pamiętam! To było dobre.", "Jak m[ógłbym|ogłabym] zapomnieć.", "Pewnie, że pamiętam.", "Oj tak. Lubię to wspomnienie.", "Pamiętam, jakby to było dziś.", "Tak! Powtórzmy to kiedyś.");
            Tp("odp_wspomnienie", 4, 0, "Pamiętam, bo to jedno z moich lepszych wspomnień.", "Jak m[ógłbym|ogłabym] zapomnieć, skoro by[łem|łam] tam z Tobą.", "Pewnie, że pamiętam, i chętnie bym to powtórzy[ł|ła].", "Pamiętam, a kiedy o tym mówisz, robi mi się cieplej.", "Tak, i dobrze, że pamiętamy to we dwoje.");
            SoulDataLive();
            SoulDataA();
            SoulDataB();
            SoulDataC(); SoulDataD(); SoulDataE(); SoulDataF(); SoulDataG(); SoulDataH(); ExtraSpeech();
        }

        // kwestie do zywszych zachowan: humor dnia, dasy, rozlaka, zaproszenia do zabawy, miejsca, deszcz
        static void SoulDataLive()
        {
            Tp("dzien_dobry", 2, 0, "Dzień dobry!", "Wyspan[y|a]!", "Ale się wyspa[łem|łam]!", "Ziew… dobrze!", "Dobry dzień!");
            Tp("dzien_dobry", 3, 0, "Ale się wyspa[łem|łam]! Dzień dobry!", "Wsta[łem|łam] w dobrym humorze.", "Dobrze mi się spało.", "Dzień zaczyna się dobrze.", "Wyspan[y|a] i gotow[y|a] na wszystko!", "Przeciągam się i już mi wesoło.");
            Tp("dzien_dobry", 4, 0, "Dobrze mi się spało, więc dzień też będzie dobry.", "Wyspa[łem|łam] się jak należy, więc mam siłę na zabawę.", "Kiedy dobrze się śpi, nawet zwykły dzień wygląda ładniej.");
            Tp("dzien_dobry", 5, 0, "Sen był jak ciepły kocyk. Wstaję z niego lekk[i|a] i gotow[y|a] na dzień.", "Wyspa[łem|łam] się tak, że świat wydaje się świeżo umyty.");
            Tp("niewyspany", 2, 0, "Ziew…", "Za wcześnie…", "Śpiąc[y|a].", "Mmm… nie.", "Jeszcze chwilkę…");
            Tp("niewyspany", 3, 0, "Niewyspan[y|a] jestem.", "Ktoś mnie obudził za wcześnie.", "Ziew… nie wyspa[łem|łam] się.", "Wsta[łem|łam] lewą łapą.", "Nie mów do mnie, jeszcze śpię.", "Oczy mi się kleją.");
            Tp("niewyspany", 4, 0, "Nie wyspa[łem|łam] się, więc dziś nie ruszajcie mnie za bardzo.", "Obudzi[łem|łam] się za wcześnie i teraz wszystko mnie drażni.", "Kiedy jestem niewyspan[y|a], nawet słońce świeci za mocno.");
            Tp("niewyspany", 5, 0, "Sen uciekł mi w połowie i zabrał ze sobą dobry humor. Może wróci po drzemce.", "Jestem dziś jak pognieciony kocyk: niby ten sam, ale jakiś krzywy.");
            Tp("dzien_zly", 2, 0, "Ech.", "Zły dzień.", "Buu.", "Nie w humorze.");
            Tp("dzien_zly", 3, 0, "Coś mi się źle spało.", "Mam dziś kiepski humor.", "Wsta[łem|łam] smutn[y|a] i nie wiem czemu.","Ten sen jeszcze za mną chodzi.", "Dziś nie mój dzień.");
            Tp("dzien_zly", 4, 0, "Źle mi się spało, więc dziś jestem trochę marudn[y|a].", "Ten zły sen jeszcze siedzi mi w głowie.", "Wsta[łem|łam] markotn[y|a] i nie wiem, jak to odczarować.");
            Tp("dzien_zly", 5, 0, "Noc zostawiła we mnie szary osad. Trzeba będzie go wytrzepać jak kurz z futra.");
            Tp("dasy_jeszcze", 2, 0, "Nie!", "Hmpf!", "Jeszcze nie.", "Odejdź.", "Phi!");
            Tp("dasy_jeszcze", 3, 0, "Jeszcze się gniewam, {kto}.", "Nie tak szybko, {kto}.", "Hmpf. Pomyślę.", "Przeprosiny przyjęte… prawie. Jeszcze nie.", "Daj mi chwilę, {kto}.");
            Tp("dasy_jeszcze", 4, 0, "Wiem, że przepraszasz, {kto}, ale jeszcze mnie to boli.", "Doceniam, {kto}, ale potrzebuję chwili, żeby przestać się gniewać.");
            Tp("dasy_jeszcze", 5, 0, "Gniew to nie guzik, {kto}. Musi sam ostygnąć. Przyjdź za chwilę.");
            Tp("powitanie_przyjaciela", 2, 0, "{Kto}!", "Jesteś, {kto}!", "Hura, {kto}!", "Tęskni[łem|łam]!");
            Tp("powitanie_przyjaciela", 3, 0, "{Kto}! Tęskni[łem|łam] za Tobą!", "Dawno Cię nie widzia[łem|łam], {kto}!", "Wreszcie jesteś, {kto}!", "Ale się cieszę, {kto}!", "Brakowało mi Ciebie, {kto}.");
            Tp("powitanie_przyjaciela", 4, 0, "{Kto}, tak dawno Cię nie widzia[łem|łam], że aż mi się smutno robiło.", "Dobrze, że jesteś, {kto}, bo bez Ciebie było jakoś pusto.");
            Tp("powitanie_przyjaciela", 5, 0, "{Kto}! Rozłąka jest po to, żeby powitanie smakowało jak pierwsze jabłko.");
            Tp("tesknota_za", 2, 0, "{Kto}?", "Gdzie {kto}?", "Tęsknię…");
            Tp("tesknota_za", 3, 0, "Dawno nie widzia[łem|łam] {kogo_d}.", "Ciekawe, co porabia {kto}.", "Brakuje mi {kogo_d}.", "Tęsknię za {kim}.");
            Tp("tesknota_za", 4, 0, "Dawno nie widzia[łem|łam] {kogo_d} i trochę mi smutno.", "Tęsknię za {kim}, bo razem było weselej.");
            Tp("zabawa_zaproszenie", 2, 0, "Bawimy się?", "Gonimy się?", "Chodź!", "Hop, hop!");
            Tp("zabawa_zaproszenie", 3, 0, "Pobawisz się ze mną, {kto}?", "{Kto}, chodź się pobawić!", "Gonimy się, {kto}?", "Nudzi mi się. Bawimy się, {kto}?");
            Tp("zabawa_zaproszenie", 4, 0, "{Kto}, mam pomysł na zabawę. Wchodzisz w to?", "Chodź, {kto}, zabawa we dwoje jest dwa razy lepsza!");
            Tp("odmowa_zabawy_zmeczenie", 2, 0, "Nie… spać.", "Zmęczon[y|a].", "Potem.", "Ziew… nie.");
            Tp("odmowa_zabawy_zmeczenie", 3, 0, "Nie teraz, {kto}, padam z nóg.", "Jestem zmęczon[y|a], {kto}. Potem.", "Daj mi odpocząć, {kto}.", "Za bardzo chce mi się spać.");
            Tp("odmowa_zabawy_zmeczenie", 4, 0, "Chętnie bym się pobawi[ł|ła], {kto}, ale ledwo stoję na łapkach.");
            Tp("odmowa_zabawy_glod", 2, 0, "Głodn[y|a].", "Najpierw jeść!", "Burczy mi.");
            Tp("odmowa_zabawy_glod", 3, 0, "Najpierw coś zjem, {kto}.", "Z pustym brzuchem się nie bawię.", "Burczy mi w brzuchu, {kto}. Potem!");
            Tp("odmowa_zabawy_glod", 4, 0, "Najpierw muszę coś zjeść, {kto}, bo inaczej będę tylko marudzić.");
            Tp("odmowa_zabawy_zajety", 2, 0, "Zajęt[y|a]!", "Nie teraz!", "Mam sprawę.");
            Tp("odmowa_zabawy_zajety", 3, 0, "Mam coś do zrobienia, {kto}.", "Teraz nie mogę, {kto}. Później?", "Jestem zajęt[y|a], {kto}.");
            Tp("odmowa_zabawy_obraza", 2, 0, "Hmpf!", "Nie z Tobą!", "Phi!");
            Tp("odmowa_zabawy_obraza", 3, 0, "Z Tobą? Teraz? Nie, {kto}.", "Jeszcze się gniewam, {kto}.", "Nie bawię się z Tobą, {kto}.");
            Tp("odmowa_zabawy_humor", 2, 0, "Nie chcę.", "Nie mam ochoty.", "Może potem.", "Nie dziś.");
            Tp("odmowa_zabawy_humor", 3, 0, "Nie mam dziś ochoty, {kto}.", "Może później, {kto}.", "Dziś wolę posiedzieć.", "Nie jestem w humorze, {kto}.");
            Tp("odmowa_zabawy_humor", 4, 0, "Nie gniewaj się, {kto}, ale dziś wolę posiedzieć w spokoju.");
            Tp("miejsce_dobre", 2, 0, "Tu dobrze.", "Moje miejsce.", "Tutaj!");
            Tp("miejsce_dobre", 3, 0, "Tu było mi kiedyś dobrze.", "Lubię to miejsce.", "Tutaj zawsze jest przyjemnie.", "To moje dobre miejsce.");
            Tp("miejsce_dobre", 4, 0, "Wracam tu, bo dobrze mi się to miejsce kojarzy.", "Tu kiedyś wydarzyło się coś miłego, więc lubię tu siedzieć.");
            Tp("miejsce_dobre", 5, 0, "Miejsca też mają pamięć. To pamięta same dobre rzeczy.");
            Tp("miejsce_zle", 2, 0, "Nie tu.", "Brr.", "Tu nie.");
            Tp("miejsce_zle", 3, 0, "Tu było niemiło. Idę stąd.", "Nie lubię tego miejsca.", "Coś mi się tu źle kojarzy.");
            Tp("miejsce_zle", 4, 0, "Nie lubię tu stać, bo kiedyś spotkało mnie tu coś przykrego.");
            Tp("deszcz", 2, 0, "Pada!", "Mokro.", "Kap, kap.", "Deszcz!");
            Tp("deszcz", 3, 0, "O, pada deszcz.", "Mokro się robi.", "Dobrze, że mam parasolkę.", "Kap, kap, kap… pada.", "Schowam się pod parasolkę.");
            Tp("deszcz", 4, 0, "Pada deszcz, więc posiedzę bliżej innych.", "Lubię słuchać, jak krople stukają w parasolkę.");
            Tp("deszcz_fajny", 2, 0, "Kałuże!", "Juhu, pada!", "Hop do kałuży!");
            Tp("deszcz_fajny", 3, 0, "Pada! Będą kałuże!", "Deszcz! Idę skakać!", "Hura, będzie mokro i fajnie!");
            Tp("deszcz_fajny", 4, 0, "Pada, więc zaraz będą kałuże, a w kałużach najlepiej się skacze!");
        }

        // ------------------------------------------------- etap mowy
        public static int StageForce;              // tylko do testow: --dusza-etap N
        // Cztery poziomy mowy (dawne etapy 2 i 3 sa polaczone). Wewnetrzne numery etapow zostaja: 1, 3, 4, 5
        // (od nich zaleza szablony i progi), a czlowiekowi pokazujemy poziom 1-4. Poziom mozna zablokowac (Mind.SpeechLock).
        public int Stage(Mind m)
        {
            var t = m.T;
            if (StageForce > 0) return StageForce;
            if (m.SpeechLock > 0) return LevelToStage(m.SpeechLock);
            return NaturalStage(m);
        }
        int NaturalStage(Mind m)
        {
            var t = m.T;
            if (t.Baby) return 1;
            DateTime adopted; if (!DateTime.TryParse(t.Adopted, out adopted)) adopted = DateTime.Today;
            double days = (SoulNow - adopted).TotalDays;
            if (m.Said < 50) return 3;
            if (days < 30 || m.Auto.Count < 12) return 4;
            return 5;
        }
        public static int StageToLevel(int st) { return st <= 2 ? Math.Max(1, st) : st - 1; }
        public static int LevelToStage(int lvl) { return lvl <= 1 ? 1 : Math.Min(5, lvl + 1); }
        public const int Levels = 4;
        public static readonly string[] LevelNames = { "", "dźwięki", "proste zdania", "pełne zdania", "opowieść" };
        public static string StageName(int st) { return LevelNames[StageToLevel(st)]; }

        // poziom mowy zwierzakow danego gatunku (dla sterownika): -1 = dusza jeszcze nie wczytana
        public int SpeechLevelOfKind(string kind, out bool locked)
        {
            locked = false;
            if (!SoulOn || !soulStarted) return -1;
            foreach (var kv in traits)
                if (kv.Key.Alive && Kind(kv.Key) == kind) { var m = MindOf(kv.Value); locked = m.SpeechLock > 0; return StageToLevel(Stage(m)); }
            return -1;
        }
        // zablokuj (na obecnym poziomie) albo odblokuj mowe wszystkich zwierzakow danego gatunku
        public void SetSpeechLock(string kind, bool on)
        {
            if (!SoulOn || !soulStarted) return;
            foreach (var kv in traits.ToList())
            {
                if (!kv.Key.Alive || Kind(kv.Key) != kind) continue;
                var m = MindOf(kv.Value);
                m.SpeechLock = on ? StageToLevel(NaturalStage(m)) : 0;
                if (on && m.SpeechLock == 0) m.SpeechLock = 1;
                Social.Log("dusza: MOWA " + m.T.Name + (on ? " zablokowana na poziomie " + m.SpeechLock : " odblokowana (poziom " + StageToLevel(NaturalStage(m)) + ")"));
            }
            SoulSave();
        }

        // jednorazowo: kazdy z obecnych zwierzakow dostaje inny poziom mowy (najbardziej rozgadany najwyzszy) i blokade
        bool speechStartDone, soulHadMinds;
        void SpeechStartLevels(List<IPet> all)
        {
            if (speechStartDone) return;
            speechStartDone = true;
            if (!soulHadMinds) return;                       // nowa instalacja: mowa rosnie sama, bez blokad
            var ms = all.Where(p => p.Alive && !Of(p).Baby).Select(p => MindOf(p)).Distinct().OrderByDescending(m => m.Said).ToList();
            for (int i = 0; i < ms.Count && i < Levels; i++)
            {
                ms[i].SpeechLock = Levels - i;
                Social.Log("dusza: MOWA " + ms[i].T.Name + " startowo zablokowana na poziomie " + ms[i].SpeechLock);
            }
            SoulSave();
        }

        // ------------------------------------------------- polska odmiana imion: 0 mianownik, 1 dopelniacz, 2 celownik, 3 biernik, 4 narzednik
        public static string NameCase(string name, int c)
        {
            if (c >= 1 && c <= 4 && name == "Ty") return new[]{"Ty","Ciebie","Tobie","Ciebie","Tobą"}[c];
            if (c == 0 || string.IsNullOrEmpty(name) || name.Length < 3 || name.Contains(" ") || name == "Ty") return name;
            string stem = name.Substring(0, name.Length - 1);
            char last = stem[stem.Length - 1];
            if (name.EndsWith("a"))
            {
                switch (c)
                {
                    case 1: return last == 'i' ? stem : last == 'k' || last == 'g' || last == 'l' ? stem + "i" : stem + "y";
                    case 2:
                        if (last == 'i') return stem;
                        string s2 = stem.Substring(0, stem.Length - 1);
                        switch (last) { case 'k': return s2 + "ce"; case 'g': return s2 + "dze"; case 'r': return stem + "ze"; case 'l': return stem + "i"; case 'ł': return s2 + "le"; case 't': return s2 + "cie"; case 'd': return stem + "zie"; default: return stem + "ie"; }
                    case 3: return stem + "ę";
                    default: return stem + "ą";
                }
            }
            if (name.EndsWith("ś") || name.EndsWith("ź") || name.EndsWith("ć") || name.EndsWith("ń"))
                return stem + "szcn"["śźćń".IndexOf(name[name.Length-1])] + (c==2 ? "iowi" : c==4 ? "iem" : "ia");
            string ms = name.EndsWith("ek") ? name.Substring(0, name.Length - 2) + "k" : name.EndsWith("el") ? name.Substring(0, name.Length - 2) + "l" : name.EndsWith("o") ? stem : name;
            char ml = ms[ms.Length - 1];
            if ("aeiouyąęó".IndexOf(ml) >= 0 && !name.EndsWith("io")) return name;         // nietypowe imie: zostaje w mianowniku
            switch (c)
            {
                case 1: case 3: return ms + "a";
                case 2: return ms + "owi";
                default: return ms + (ml == 'k' || ml == 'g' ? "iem" : "em");
            }
        }

        public int GenderOf(string name)
        {
            foreach (var t in traits.Values) if (t.Name == name && t.Gender != 0) return t.Gender;
            return (name ?? "").Split(' ')[0].EndsWith("a") ? 2 : 1;
        }

        static readonly Regex rxMe = new Regex(@"\[([^\[\]|]*)\|([^\[\]|]*)\]"), rxOther = new Regex(@"<([^<>|]*)\|([^<>|]*)>"), rxWe = new Regex(@"«([^«»|]*)\|([^«»|]*)»"), rxSlot = new Regex(@"\{(\w+)\}");

        // wstawia imie drugiego zwierzaka we wlasciwym przypadku i wybiera formy zalezne od plci
        public string Resolve(Mind m, string text, string other)
        {
            if (text == null) return "";
            if (other != null && other != "")
                text = text.Replace("{kto}", other).Replace("{Kto}", other).Replace("{kogo_d}", NameCase(other, 1)).Replace("{komu}", NameCase(other, 2))
                           .Replace("{kogo}", NameCase(other, 3)).Replace("{z_kim}", NameCase(other, 4)).Replace("{kim}", NameCase(other, 4));
            else text = text.Replace("{Kto}", "Ktoś").Replace("{kto}", "ktoś").Replace("{kogo_d}", "kogoś").Replace("{komu}", "komuś").Replace("{kogo}", "kogoś").Replace("{z_kim}", "kimś").Replace("{kim}", "kimś");
            bool fem = m.T.Gender == 2, ofem = other != null && other != "" && GenderOf(other) == 2;
            text = rxMe.Replace(text, x => x.Groups[fem ? 2 : 1].Value);
            text = rxWe.Replace(text, x => x.Groups[fem && ofem ? 2 : 1].Value);
            return rxOther.Replace(text, x => x.Groups[ofem ? 2 : 1].Value);
        }

        static readonly HashSet<string> symmetric = new HashSet<string> { "spotkanie", "przytulenie", "klotnia", "berek", "zgoda", "przyjazn" };

        // zdanie o zdarzeniu z perspektywy tego zwierzaka (czas przeszly, mala litera)
        static readonly Dictionary<string, string> FindAcc = new Dictionary<string, string>
            { { "patyk", "patyk" }, { "kamień", "kamień" }, { "moneta", "monetę" }, { "kość", "kość" }, { "nasiono", "nasiono" }, { "kryształ", "kryształ" }, { "wełna", "wełnę" } };

        public string PhraseOf(Mind m, Episode ep)
        {
            var info = TypeInfo(ep.Type);
            if (info == null) return ep.Extra ?? "";
            string me = m.T.Name, s, other;
            if (ep.Who == me && info.Me != null) { s = info.Me; other = ep.Whom; }
            else if (ep.Whom == me && ep.Who == "Ty" && info.Me != null) { s = info.Me; other = ""; }
            else if (ep.Whom == me && symmetric.Contains(ep.Type) && info.Me != null) { s = info.Me; other = ep.Who; }
            else if (info.Other != null)
            {
                s = info.Other; other = ep.Who == "Ty" ? ep.Whom : ep.Who;
                if (ep.Whom == me) s = s.Replace("{kogo}", "mnie").Replace("{z_kim}", "mną").Replace("{kim}", "mną").Replace("{komu}", "mi");
                else if (ep.Who != "Ty" && ep.Whom != "" && ep.Who != "")
                    s = s.Replace("{kogo}", NameCase(ep.Whom, 3)).Replace("{z_kim}", NameCase(ep.Whom, 4)).Replace("{kim}", NameCase(ep.Whom, 4)).Replace("{komu}", NameCase(ep.Whom, 2));
            }
            else { s = info.Me ?? ""; other = ep.Whom; }
            s = Resolve(m, s, other);
            if (ep.Type == "znalezisko")
            {
                string acc;                                     // co dokladnie wykopal, zamiast "cos"
                if (FindAcc.TryGetValue(ep.Extra ?? "", out acc)) s = s.Replace("coś z ziemi", acc + " z ziemi");
            }
            if (ep.Extra == "cały dzień") s = "cały dzień " + s;
            else if (ep.Where.StartsWith("przy ") && !s.Contains(ep.Where.Substring(5, Math.Min(3, ep.Where.Length - 5))) && ep.Type != "marzenie" && rnd.Next(3) == 0) s += " " + ep.Where;
            return s;
        }

        public static string WhenText(DateTime d)
        {
            int days = (int)(SoulNow.Date - d.Date).TotalDays;
            if (days <= 0) return "dziś";
            if (days == 1) return "wczoraj";
            if (days < 7) return Num(days, "dzień", "dni", "dni") + " temu";
            if (days < 21) return "jakiś czas temu";
            if (days < 90) return "kilka tygodni temu";
            return "dawno temu";
        }

        // ------------------------------------------------- skladanie zdania
        string Compose(Mind m, string intent, Dictionary<string, string> slots, bool direct, out string pick, out bool question)
        {
            int st = Stage(m);
            double val = m.Valence + (m.T.Happy - 0.5);
            int mood = val > 0.3 ? 1 : val < -0.3 ? 2 : 0;
            if (forceMood != 0) mood = forceMood;
            if (st == 1) { intent = "dzwiek"; }
            question = false;
            pick = PickLine(m,intent,st,mood,slots,direct);
            if (pick == null) return null;
            string text = RenderLine(m,pick,slots);
            return StyleLine(m,intent,st,mood,pick,text,out question);
        }

        string RenderLine(Mind m,string pick,Dictionary<string,string> slots)
        {
            string other = slots != null && slots.ContainsKey("kto") ? slots["kto"] : null;
            string text = rxSlot.Replace(pick, x =>
            {
                string name = x.Groups[1].Value, low = name.ToLowerInvariant(), v;
                if (low == "kto" || low == "kogo" || low == "kogo_d" || low == "komu" || low == "kim" || low == "z_kim")
                    v = NameCase(other, low == "kto" ? 0 : low == "kogo_d" ? 1 : low == "komu" ? 2 : low == "kogo" ? 3 : 4);
                else if (low == "dni_ms") v = SpanLoc(slots["dni"]);
                else if (low == "dni_mian") v = slots["dni"] == "godzinę" ? "godzina" : slots["dni"];
                else v = slots[low];
                return char.IsUpper(name[0]) ? Cap(v) : v;
            });
            return Resolve(m, text, other);
        }

        string StyleLine(Mind m,string intent,int st,int mood,string pick,string text,out bool question)
        {
            question = text.TrimEnd().EndsWith("?");
            if (PlainSpeech(intent) || intent == "dzwiek" || m.Voice < 0 || m.Voice >= VoiceBricks.Length) return text;
            List<string> personal;
            if (templates.TryGetValue("glos"+m.Voice+"_"+intent+"|3|0",out personal) && personal.Contains(pick))
            {
                if (text.Length < 85 && rnd.Next(4)==0 && !text.Contains("?") && mood != 2)
                    return NewWords[m.Voice][m.Variant & 1]+" "+text;
                return text;
            }
            // glos: wtracenia i ulubione slowo
            bool grim = mood == 2 && forceMood == 0 || intent == "boje_sie" || intent == "bol" || intent == "cierpienie" || intent == "zaloba" || intent == "pociesza" || intent == "ulga" || intent == "odmowa_reka" || intent.StartsWith("ekran_") || intent == "strach" || intent == "smutek" || intent == "wstyd" || intent.StartsWith("zlosc") || intent.StartsWith("odp_") || intent.StartsWith("prosba");
            if (grim) { }
            else if (st >= 3 && intent != "dzwiek" && text.Length < 110 && rnd.Next(100) < 38)
            {
                var br = VoiceBricks[Math.Max(0, m.Voice)];
                int i = rnd.Next(Math.Min(br[0].Length,br[1].Length)/2) * 2 + (m.Variant & 1);
                if (rnd.Next(2) == 0 && !text.StartsWith("…") && char.IsUpper(text[0]) && !StartsWithName(text) && text.IndexOfAny(new[] { ' ', ',', '!' }) > 3 && text.IndexOf(',') != text.IndexOf(' ') - 1)
                    text = Resolve(m, br[0][i], null) + (KeepCap(text) || br[0][i].EndsWith("? ") || br[0][i].EndsWith("! ") || br[0][i].EndsWith(". ") ? text : char.ToLower(text[0]) + text.Substring(1));
                else if (text.EndsWith(".") || text.EndsWith("!")) text += Resolve(m, br[1][i], null);
            }
            else if (st >= 3 && rnd.Next(100) < 8 && m.FavWord != "" && text.EndsWith(".")) text = text.Substring(0, text.Length - 1) + ", " + (m.FavWord == "kochanie" ? "naprawdę" : m.FavWord) + ".";
            return text;
        }

        bool StartsWithName(string text) { foreach (var t in traits.Values) if (text.StartsWith(t.Name)) return true; return false; }
        static bool KeepCap(string text) { return text.StartsWith("Ty") || text.StartsWith("Ci") || text.StartsWith("Twoj") || text.StartsWith("Twó") || text.StartsWith("Tob"); }

        static bool Fillable(string tpl, Dictionary<string, string> slots)
        {
            foreach (Match x in rxSlot.Matches(tpl))
            {
                string low = x.Groups[1].Value.ToLowerInvariant();
                if (low == "kogo" || low == "kogo_d" || low == "komu" || low == "kim" || low == "z_kim") low = "kto";
                if (low == "dni_ms" || low == "dni_mian") low = "dni";
                string v;
                if (slots == null || !slots.TryGetValue(low, out v) || string.IsNullOrWhiteSpace(v)) return false;
                if (low=="kto" && v.Contains(" ") && !x.Groups[1].Value.Equals("kto",StringComparison.OrdinalIgnoreCase)) return false;
            }
            return true;
        }

        // ------------------------------------------------- kiedy zwierzak mowi
        class Pending { public Episode Memory; public IPet P; public Mind M; public string Intent; public double Prio; public Dictionary<string, string> Slots; public bool Thought; public int Expire; }
        readonly List<Pending> pending = new List<Pending>();
        int globalSpeechUntil, questionCd = Environment.TickCount + rnd.Next(5, 21) * 60000;

        int forceMood, askHold; bool questionFast;
        bool haveSpeechDeadline;
        bool GlobalSpeechFree(int now)
        {
            if (haveSpeechDeadline && unchecked(now-globalSpeechUntil)<0) return false;
            haveSpeechDeadline=false;
            return true;
        }
        int thoughtAnyAt; bool thoughtAnyDone;      // ostatnia myśl dowolnego zwierzaka (wspólny limit myśli)
        void MarkGlobalSpeech(int until) { haveSpeechDeadline=true; globalSpeechUntil = until + (Talk >= 3 ? 20000 : Talk == 1 ? 120000 : 45000); }

        void QueueSay(IPet p, Mind m, string intent, double prio, string slotKey, string slotVal, bool thought)
        {
            if (!SoulOn || Talk == 0 || p == null || !p.Alive) return;
            if (pending.Any(x => x.P == p && x.Intent == intent)) return;
            if (thought && prio < 0.5 && Environment.TickCount - m.LastThought < 25000) return;       // drobne mysli nie czesciej niz co 25 s
            pending.Add(new Pending { P = p, M = m, Intent = intent, Prio = prio, Slots = slotKey == null ? null : Sl(slotKey, slotVal), Thought = thought, Expire = Environment.TickCount + (prio >= 0.9 ? 90000 : 30000) });
        }
        void QueueSay(IPet p, Mind m, string intent, double prio, Dictionary<string, string> slots, bool thought)
        {
            if (!SoulOn || Talk == 0 || p == null || !p.Alive || pending.Any(x => x.P == p && x.Intent == intent)) return;
            pending.Add(new Pending { P = p, M = m, Intent = intent, Prio = prio, Slots = slots, Thought = thought, Expire = Environment.TickCount + 30000 });
        }

        void SpeechTick(List<IPet> all, int now)
        {
            // rozmowa dwoch zwierzakow liczy sie jako jedna wypowiedz: jej kwestie ida bez limitu
            foreach (var c in conv.Where(x => now - x.At >= 0).ToList())
            {
                conv.Remove(c);
                if (!c.P.Alive || c.P.Sleeping) { conv.Clear(); break; }
                if (c.IfQuestion && !lastWasQuestion) continue;
                var hearer = conv.FirstOrDefault(x => x.P != c.P);           // rozmowca nadstawia ucha
                if (hearer != null && hearer.P.Alive && hearer.P.Free && !hearer.P.Sleeping) hearer.P.Play("listen");
                if(Quiet() || (c.Peer!=null && (!c.Peer.Alive || c.Peer.Sleeping || Math.Abs(c.Peer.CX-c.P.CX)>230 || !SameLevel(c.Peer,c.P))) || !Say(c.P, MindOf(c.P), c.Intent, c.Slots, false, true)){conv.Clear();break;}
                if (c.After != null) c.After();
            }
            pending.RemoveAll(x => now - x.Expire >= 0 || !x.P.Alive);
            if (Supporting) return;
            if (Gentle) pending.RemoveAll(x=> x.Intent=="zaloba" || x.Intent=="skarga_na" || x.Intent=="dzien_zly" || x.Intent=="dasy_jeszcze");
            if (pending.Count > 0 && Talk > 0 && !Fullscreen)
            {
                bool night = Night;
                foreach (var x in pending.OrderByDescending(q => q.Prio).ToList())
                {
                    if (x.P.Sleeping && x.Prio < 0.9) continue;
                    if (Talk == 1 && x.Prio < 0.8) { pending.Remove(x); continue; }
                    bool th = x.Thought || night && x.Prio < 0.8;                       // noca tylko mysli
                    if (!th && !GlobalSpeechFree(now) && x.Prio < 1) continue;
                    if (!th && now - x.M.LastSaidTick < (Talk >= 3 ? 60000 : 180000) && x.Prio < 0.85) continue;
                    pending.Remove(x);
                    if (Say(x.P, x.M, x.Intent, x.Slots, th, false)) { if(x.Memory!=null) x.M.LastSpeechMemory=x.Memory; break; }
                }
            }
            if (!Gentle) QuestionTick(all, now);
        }

        // Wypowiedz albo mysl. Mysl widac tylko wtedy, gdy kursor jest blisko zwierzaka.
        bool sayNoGesture;                                    // gdy gest wybral juz wolajacy (np. kiwniecie po odpowiedzi)
        static bool MowAnim(IPet p, int ms) { var x = p as XmlPet; return x != null ? x.PlayFor("talk", ms) : p.Play("talk"); }
        bool Say(IPet p, Mind m, string intent, Dictionary<string, string> slots, bool thought, bool force)
        {
            if (!SoulOn || Talk == 0 || IsFullNow() || (!force && Quiet())) return false;
            if (Supporting)
            {
                if (!force && !Urgent(intent)) return false;
                StopSupport();
            }
            if (!p.Alive || SpeechBubble.Asking(p)) return false;
            if (thought && !force && thoughtAnyDone && unchecked(Environment.TickCount - thoughtAnyAt) < (SoulSpeed > 1 ? 8000 : ThoughtGapS[Math.Max(0, Math.Min(2, Thoughts))] * 1000)) return false;   // wspólny limit myśli
            if (Stage(m)==1 && (intent.StartsWith("figiel") || intent=="sekret" ||
                intent.StartsWith("odp_figiel") || intent=="odp_sekret")) return false;
            if (thought)
            {
                var cursor = Cursor.Position;
                if (Math.Abs(cursor.X-p.CX)>=420 || Math.Abs(cursor.Y-p.Feet)>=420) return false;
            }
            string line;
            bool question;
            string text = Compose(m,intent,slots,force,out line,out question);
            int now = Environment.TickCount;
            if (text == null)
            {
                // za mlody albo brak danych: zostaje spojrzenie (zachowanie bez slow)
                if (p.Free && !p.Sleeping) p.FaceTo(Math.Sign(Cursor.Position.X - p.CX) == 0 ? p.Facing : Math.Sign(Cursor.Position.X - p.CX));
                return false;
            }
            SpeechBubble.Show(p, text, thought, null, null);
            Spoken(m,line,question,thought);
            if (thought) { m.LastThought = now; thoughtAnyAt = now; thoughtAnyDone = true; } else { Listeners(p); }      // ci obok odwracaja sie do mowiacego
            // gest do slow (animacje zlozone z czesci; kto ich nie ma, po prostu mowi bez gestu)
            if (!sayNoGesture && p.Free && !p.Sleeping && !SpeechBubble.Asking(p))
            {
                string g = intent == "bol" || intent == "cierpienie" || intent == "zaloba" || intent.StartsWith("smut") ? "sad"
                    : intent == "odmowa" || intent == "odmowa_reka" ? "huff"
                    : intent.IndexOf("duma") >= 0 ? "proud"
                    : intent.StartsWith("tesk") ? "gaze"
                    : intent == "przeprosiny" ? "apologize" : intent=="sekret" || intent == "plotka" ? "whisper"
                    : thought ? "think" : "talk";
                // "talk" (ruch pyszczka) trwa zaleznie od dlugosci komunikatu, niezaleznie od czasu dymka: 60 ms na znak
                // (min. 0,6 s; 20 s to tylko bezpiecznik na bardzo dlugi tekst)
                int mowaMs = Math.Max(600, Math.Min(20000, text.Length * 60));
                bool ok = g == "talk" ? MowAnim(p, mowaMs) : p.Play(g);
                if (!ok && g != "talk" && g != "think") { if (thought) p.Play("think"); else MowAnim(p, mowaMs); }
            }
            if (!thought) { m.Said++; m.LastSaidTick = now; if (!force) MarkGlobalSpeech(now); }
            Social.Log("dusza: " + (thought ? "MYSLI " : "MOWI ") + m.T.Name + " [" + intent + ", poziom " + StageToLevel(Stage(m)) + (m.SpeechLock > 0 ? " zablok." : "") + "]");
            return true;
        }

        // ------------------------------------------------- co zdarzenie daje do powiedzenia
        void SpeechPercept(IPet p, Mind m, Percept pc, bool self, bool target, int e, double inten, double sal, int now)
        {
            string ty = pc.Type;
            if (ty == "potrzasanie" && target)
            {
                QueueSay(p, m, "zlosc_na_ciebie", 0.9, null, null, false);
                Later(SoulSpeed > 1 ? 40000 : 300000, () => { if (p.Alive && m.Trust > 0.2) QueueSay(p, m, "przebaczenie", 0.6, null, null, false); });
            }
            else if (e == EPain) QueueSay(p, m, "bol", 0.95, null, null, false);
            else if (ty == "za_duzo" && target) QueueSay(p, m, "glaskanie_dosc", 0.7, null, null, false);
            else if (ty == "pochwala" && target) { var tn = TrickName(m.T.Trick); if (tn != null) QueueSay(p, m, "nauka_pochwala", 0.8, "sztuczka", tn.ToLowerInvariant(), false); }   // czytelna nauka
            else if (ty == "prosba" && self)
                QueueSay(p, m, pc.Extra == "hunger" ? "prosba_glod" : pc.Extra == "cold" ? "prosba_zimno" : pc.Extra == "dirty" ? "prosba_brud" : "prosba_nuda", 0.85, null, null, false);
            else if (ty == "prosba_ok" && target) QueueSay(p, m, "podziekowanie", 0.8, null, null, false);
            else if ((ty == "glaskanie" || ty == "drapanie") && target) { if (rnd.Next(100) < 25) QueueSay(p, m, "glaskanie_dobre", 0.3, null, null, false); }
            else if (ty == "snieg")
            {
                string a; if (m.Answers.TryGetValue("snieg", out a) && a == "Nie") QueueSay(p, m, "przypomnienie_snieg", 0.6, null, null, false);
                else if (rnd.Next(100) < 40) QueueSay(p, m, "snieg", 0.5, null, null, false);
            }
            else if (ty == "muzyka") { if (rnd.Next(100) < 25) QueueSay(p, m, "muzyka", 0.3, null, null, false); }
            else if (ty == "deszcz") { if (rnd.Next(100) < 40) QueueSay(p, m, m.T.Playful > 0.6 ? "deszcz_fajny" : "deszcz", 0.45, null, null, false); }
            else if (e == EEnvy && pc.Info.Has('U') && pc.Whom != "") QueueSay(p, m, "zazdrosc", 0.5, "kto", pc.Whom, false);
            else if (e >= 0 && inten > 0.5)
            {
                var ep = new Episode { Type = ty, Who = pc.Who, Whom = pc.Whom, Where = pc.Where, Extra = "" };
                if ((self || target) && rnd.Next(100) < 45) QueueSay(p, m, "komentarz_ja", 0.35 + inten * 0.2, "fraza", PhraseOf(m, ep), false);
                else if (!self && !target && pc.Who != "" && pc.Who != "Ty" && rnd.Next(100) < 35) QueueSay(p, m, "komentarz_widz", 0.35, "fraza", PhraseOf(m, ep), false);
                else
                {
                    string em = e == EJoy || e == EContent || e == EThanks ? "radosc" : e == ESad ? "smutek" : e == EFear ? "strach" : e == EPride ? "duma" : e == EShame ? "wstyd" : null;
                    if (em != null) QueueSay(p, m, em, 0.3, null, null, true);
                }
            }
        }

        void SayMemory(IPet p, Mind m, Episode ep, bool thought)
        {
            if (!PublicEpisode(ep)) return;
            string intent; Dictionary<string, string> sl;
            if (ep.Type == "wniosek") { intent = "wniosek"; sl = Sl("wniosek", Resolve(m, ep.Extra, null)); }
            else if (ep.Misty) { intent = "wspomnienie_mgla"; sl = Sl("kiedy", WhenText(ep.When), "gdzie", ep.Where == "" ? "gdzieś tutaj" : ep.Where); }
            else if (ep.Source.StartsWith("slysz:")) { intent = "wspomnienie_slysz"; sl = Sl("fraza", PhraseOf(m, ep), "kto", ep.Source.Substring(6)); }
            else if (ep.Source == "widz") { intent = "wspomnienie_widz"; sl = Sl("fraza", PhraseOf(m, ep), "kiedy", WhenText(ep.When)); }
            else if (ep.Type == "dawne_czasy") { intent = "dawne_czasy"; sl = null; }
            else { intent = (SoulNow.Date - ep.When.Date).TotalDays <= 1 ? "wspomnienie_swieze" : "wspomnienie_ja"; sl = Sl("fraza", PhraseOf(m, ep), "kiedy", WhenText(ep.When)); }
            if (thought)
            {
                if (pending.Any(x=>x.P==p && x.Intent==intent)) return;
                QueueSay(p,m,intent,.4,sl,true);
                var queued=pending.FirstOrDefault(x=>x.P==p && x.Intent==intent);
                if (queued!=null) queued.Memory=ep;
            }
            else { pending.RemoveAll(x=>x.P==p); if(Say(p,m,intent,sl,false,true)) m.LastSpeechMemory=ep; }
        }

        // ------------------------------------------------- rozmowa na zyczenie (menu zwierzaka)
        public static readonly string[][] AskItems =
        {
            new[] { "slychac", "Co słychać?" }, new[] { "pamietasz", "Co pamiętasz?" }, new[] { "marzysz", "O czym marzysz?" },
            new[] { "o_mnie", "Co o mnie myślisz?" }, new[] { "lubisz", "Kogo lubisz?" }, new[] { "boisz", "Czego się boisz?" }
        };

        public void AskPet(IPet p, string q)
        {
            if (!SoulOn) return;
            var m = MindOf(p);
            string intent = null; Dictionary<string, string> sl = null;
            bool closed = m.Trust < 0.3;                         // nieufny zbywa, ufny mowi prawde, takze niewygodna
            switch (q)
            {
                case "slychac": intent = m.T.Happy + m.Valence * 0.3 > 0.5 ? "co_slychac_dobrze" : "co_slychac_zle"; break;
                case "pamietasz":
                {
                    if (closed) { intent = "zbywa"; break; }
                    var ep = Recall(m, null, PlaceOf(p), null, m.TopEmo, x => x.Importance > 0.3) ?? m.Auto.OrderBy(x => rnd.Next()).FirstOrDefault(x => !x.Chapter && PublicEpisode(x));
                    if (ep == null) { intent = "nie_pamietam"; break; }
                    SayMemory(p, m, ep, false); return;
                }
                case "marzysz": if (closed) intent = "zbywa"; else if (m.Dream == "") intent = "marzenie_spelnione"; else { intent = "marzenie_mowi"; sl = Sl("marzenie", DreamText(m.Dream)); } break;
                case "o_mnie": intent = closed ? "zbywa" : m.Rough >= 2 && m.Trust < 0.55 ? "co_o_mnie_zle" : "co_o_mnie_dobrze"; break;
                case "lubisz":
                {
                    if (closed) { intent = "zbywa"; break; }
                    var f = BestFriend(p);
                    if (f == null) intent = "nikogo_nie_lubie"; else { intent = "kogo_lubie"; sl = Sl("kto", Of(f).Name); }
                    break;
                }
                case "boisz":
                    if (closed) intent = "zbywa"; else if (m.Fears.Count == 0) intent = "niczego_sie_nie_boje"; else { intent = "boje_sie"; sl = Sl("lek", FearGen(m.Fears[rnd.Next(m.Fears.Count)])); }
                    break;
            }
            if (intent != null) { pending.RemoveAll(x => x.P == p); Say(p, m, intent, sl, false, true); }
        }

        // ------------------------------------------------- pytania do czlowieka
        void QuestionTick(List<IPet> all, int now)
        {
            // pytajacy stoi i patrzy na kursor, dopoki dymek z przyciskami jest na ekranie
            foreach (var q in all)
                if (SpeechBubble.Asking(q))
                {
                    int d = Math.Sign(Cursor.Position.X - q.CX);
                    if (d != 0) q.FaceTo(d);
                    if (SoulSpeed > 1) Social.Log("dusza: STOI " + Of(q).Name + " x=" + q.CX);
                    if (q.Free && now - askHold >= 0) { if (q.Play("ask")) askHold = now + 30000; else { q.Play("wait"); askHold = now + 2500; } }
                }
            if (SoulSpeed > 1 && !questionFast) { questionFast = true; questionCd = now + 25000; }
            if (Quiet() || Talk < 2 || now - questionCd < 0 || soulAway || Fullscreen || IdleSeconds() > 90 || !GlobalSpeechFree(now) || rnd.Next(SoulSpeed > 1 ? 4 : 40) != 0) return;
            foreach (var p in all.OrderBy(x => rnd.Next()))
            {
                var m = MindOf(p);
                if (p.Sleeping || !p.Free || Stage(m) < 3 || m.Trust < 0.35 || (SoulNow - m.LastQuestion).TotalHours < 1.5) continue;
                var keys = new List<string> { "snieg", "praca", "odwazny", "mysli", "krawedz", "smutek", "zapomnisz", "sen", "wolisz", "zmeczenie", "muzyka", "dobry" };
                if (m.Suffer > 0.3 || m.Emo[EPain] > 0.2) keys.Add("boli");
                if (scrTopic != "" && scrTopic != "poczta" && scrTopic != "zakupy") keys.Add("ekran");
                foreach (var k2 in new[] { "praca", "zmeczenie", "smutek", "boli" })          // te pytania wracaja po kilku dniach
                { DateTime ad; if (m.AnswerAt.TryGetValue(k2, out ad) && (SoulNow - ad).TotalDays > 3) m.Answers.Remove(k2); }
                if (all.Count >= 3) keys.Add("ulubieniec");
                keys.RemoveAll(k => m.Answers.ContainsKey(k));
                if (keys.Count == 0) continue;
                string key = keys[rnd.Next(keys.Count)], text; string[] btn;
                switch (key)
                {
                    case "snieg": text = "Lubisz śnieg?"; btn = new[] { "Tak", "Nie" }; break;
                    case "praca": text = "Dużo dziś pracy?"; btn = new[] { "Tak", "Nie" }; break;
                    case "odwazny": text = Resolve(m, "Jestem odważn[y|a]?", null); btn = new[] { "Tak", "Nie" }; break;
                    case "mysli": text = "Myślisz o mnie czasem?"; btn = new[] { "Tak", "Nie" }; break;
                    case "krawedz": text = "Co jest za krawędzią ekranu?"; btn = new[] { "Więcej świata", "Nic", "Nie wiem" }; break;
                    case "smutek": text = "Czy Tobie też bywa smutno?"; btn = new[] { "Tak", "Nie" }; break;
                    case "zapomnisz": text = "Lubisz do nas zaglądać?"; btn = new[] { "Tak", "Czasem" }; break;
                    case "sen": text = "Śni Ci się coś czasem?"; btn = new[] { "Tak", "Nie" }; break;
                    case "wolisz": text = "Wolisz dzień czy noc?"; btn = new[] { "Dzień", "Noc" }; break;
                    case "zmeczenie": text = "Masz dziś siłę?"; btn = new[] { "Tak", "Nie bardzo" }; break;
                    case "muzyka": text = "Lubisz, kiedy gra muzyka?"; btn = new[] { "Tak", "Nie" }; break;
                    case "dobry": text = Resolve(m, "Jestem dobr[ym|ą] przyjaci[elem|ółką]?", null); btn = new[] { "Tak", "Nie" }; break;
                    case "boli": text = "Boli mnie. Posiedzisz ze mną?"; btn = new[] { "Tak", "Nie teraz" }; break;
                    case "ekran": text = "Ciekawe masz dziś zajęcie?"; btn = new[] { "Tak", "Nie" }; break;
                    default:
                        text = "Kogo lubisz najbardziej?";
                        btn = new[] { m.T.Name }.Concat(all.Where(o => o != p).OrderBy(x => rnd.Next()).Take(2).Select(o => Of(o).Name)).Concat(new[] { "Wszystkich!" }).ToArray();
                        break;
                }
                if (IsFullNow()) return;
                m.LastQuestion = SoulNow; questionCd = now + (SoulSpeed > 1 ? 60000 : rnd.Next(10, 61) * 60000);
                MarkGlobalSpeech(now + 20000);
                m.Said++; m.LastSaidTick = now;
                p.FaceTo(Math.Sign(Cursor.Position.X - p.CX) == 0 ? p.Facing : Math.Sign(Cursor.Position.X - p.CX));
                Social.Log("dusza: PYTA " + m.T.Name + " [" + key + "]");
                SpeechBubble.Show(p, text, false, btn, ans => Answered(p, m, key, ans));
                if (p.Play("ask")) askHold = now + 30000; else { p.Play("wait"); askHold = now + 2500; }
                return;
            }
        }

        void Answered(IPet p, Mind m, string key, string ans)
        {
            if (!p.Alive) return;
            if (ans == null) { m.AnswerAt[key]=SoulNow; m.Answers[key]="(cisza)"; return; }       // brak odpowiedzi tez jest odpowiedzia
            m.Answers[key] = ans; m.AnswerAt[key] = SoulNow;
            Trust(m, 0.02);
            bool good = ans == "Tak" || ans == m.T.Name || ans == "Wszystkich!" || ans == "Więcej świata" || ans == "Nigdy" || ans == "Dzień" || ans == "Noc";
            if (key == "boli") { if (good) { m.Suffer = Math.Max(0, m.Suffer - 0.2); m.Warmth = Math.Min(1, m.Warmth + 0.15); } }
            if (key == "zapomnisz") { if (good) { m.Warmth = Math.Min(1, m.Warmth + 0.2); Trust(m, 0.05); } }
            if (key == "smutek" && good) m.Warmth = Math.Min(1, m.Warmth + 0.1);        // wspolny smutek zbliza
            if (key == "praca") good = ans == "Nie";
            if (key == "odwazny") m.Self[2] = Math.Max(0, Math.Min(1, m.Self[2] + (good ? 0.15 : -0.15)));
            if (key == "mysli") m.Warmth = Math.Max(0, Math.Min(1, m.Warmth + (good ? 0.1 : -0.05)));
            if (key == "ulubieniec")
            {
                // odpowiedz ma skutki: wybrany sie cieszy, pytajacy pominiety troche zazdrosci
                if (good) { m.Warmth = Math.Min(1, m.Warmth + 0.15); m.Emo[EPride] = 0.7; }
                else { Opinion(m, ans, "ulubieniec", 1); var o = PetByName(ans); if (o != null) { MindOf(o).Warmth = Math.Min(1, MindOf(o).Warmth + 0.05); } }
            }
            Personal(p, m, "odpowiedz", "Ty", m.T.Name, key + ": " + ans);
            forceMood = good ? 1 : 2;                                    // tresc odpowiedzi wybiera zestaw kwestii
            string reply=ReplyKind(key,ans);
            try
            {
                if (!p.Play(reply=="odp_user" ? (good ? "nod" : "headshake") : "look")) p.Play("look");
                sayNoGesture=true;
                Say(p,m,reply,null,false,true);
            }
            finally { sayNoGesture=false; forceMood=0; }
            Social.Log("dusza: ODPOWIEDZ dla " + m.T.Name + " [" + key + "]");
        }
    }
}
