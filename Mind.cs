// "Dusza" 1/9: umysl zwierzaka - percepcja, uwaga, ocena zdarzen, emocje, nastroj, cialo.
// Projekt: projekt-dusza.md, rozdzialy 3.1-3.4.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Owieczka
{
    // rodzaj zdarzenia: jak je rozpoznac w dzienniku programu i jak o nim mowic
    class PType
    {
        public string Prefix, Type, Flags, Me, Other, Icon;
        public double Weight, Charge;
        public bool Has(char f) { return Flags.IndexOf(f) >= 0; }
    }

    class Percept
    {
        public string EventId=Guid.NewGuid().ToString("N"); public PType Info;
        public string Type, Who = "", Whom = "", Where = "", Extra = "";
        public DateTime When;
        public double Weight, Charge;
        public bool Loud;
    }

    class Episode
    {
        public string Type, Who = "", Whom = "", Where = "", Extra = "";
        public DateTime When, LastRecall;
        public int Emotion = -1; public double EmoStr, Importance;
        public string EventId=""; public int Recalls, Against;
        public int Repeats;                // ile razy powtorzone i scalone (bez zapisu): do listow liczy sie waznosc bez tej premii
        public string Source = "ja";       // ja / widz / slysz:Imie / sen / wniosek / dawno
        public bool Misty, Chapter;
        public string Tag = "";            // pora dnia i pogoda w chwili zdarzenia
    }

    class Core { public string Text, Trait; public double Delta; public DateTime When; }
    class Note2 { public DateTime When; public string Text; public bool Read; }
    class Goal { public string Kind, Target = ""; public double Weight; public DateTime Created; public int Tries; }

    class Mind
    {
        public Psy Psy = new Psy();
        public Episode LastSpeechMemory; // tylko bieżąca sesja
        public Clock Timers = new Clock();
        public const int NE = 13;
        public static readonly string[] EmoNames = { "wdzięczność", "zadowolenie", "radość", "zazdrość", "złość", "smutek", "strach", "ciekawość", "wstyd", "duma", "tęsknota", "ból", "cierpienie" };
        public static readonly double[] EmoVal = { 0.8, 0.6, 0.6, -0.5, -0.7, -0.7, -0.8, 0.3, -0.5, 0.8, -0.4, -0.9, -1.0 };

        public string Id; public Traits T;
        public string Name = "", ArchLine = "";
        public bool SleptSeen; public string[] DreamIcons = new string[0]; public int DreamShowAt;
        public readonly double[] Emo = new double[NE];
        public double Stress = 0.2, Warmth = 0.5, Vigor = 0.6, Focus = 0.6;
        public readonly Dictionary<string, double> Seen = new Dictionary<string, double>();      // nowosc: ile razy ostatnio widzial dany typ
        public readonly List<KeyValuePair<Percept, double[]>> Inbox = new List<KeyValuePair<Percept, double[]>>();

        // pamiec
        public readonly List<Episode> Work = new List<Episode>(), Epi = new List<Episode>(), Auto = new List<Episode>();
        public readonly List<Core> Cores = new List<Core>();
        public readonly HashSet<string> Firsts = new HashSet<string>();
        public double InferAcc; public DateTime LastCore = DateTime.MinValue, LastRumin = DateTime.MinValue;
        public bool WasAsleep; public int AsleepAt; public bool Consolidated;

        // przekonania i obraz siebie
        public double Trust = 0.5; public int Petted, Asked, Helped, Rough;
        public readonly Dictionary<string, string> Answers = new Dictionary<string, string>();
        public readonly Dictionary<string, Dictionary<string, double>> Opin = new Dictionary<string, Dictionary<string, double>>();
        public readonly double[] Self = new double[6];
        public string[] Values = new string[0];
        public readonly List<string> Fears = new List<string>();
        public string Style = "";          // styl wiezi: ufny / lękowy / zdystansowany
        public string Role = "";
        public int Consoled, Pranks, AloneTicks, Led;
        public bool Worried;

        // cele
        public readonly List<Goal> Goals = new List<Goal>();
        public Goal Cur; public int CurUntil, GoalAt = Environment.TickCount, WalkNudge = Environment.TickCount;
        public string Side = ""; public int SideUntil;
        public string Dream = ""; public DateTime DreamSince; public readonly List<string> DreamsDone = new List<string>();
        public readonly Dictionary<string, Dictionary<string, double>> Ways = new Dictionary<string, Dictionary<string, double>>();
        public readonly Dictionary<string, int> RitualHits = new Dictionary<string, int>();
        public readonly List<string> Rituals = new List<string>();
        public string LastDeed = ""; public int LastDeedAt, LastThought;
        public readonly Dictionary<string, DateTime> AnswerAt = new Dictionary<string, DateTime>();
        public double Suffer; public bool WasSuffering; public int SufferSaidAt, DragSince, DragRefuseAt;      // dlugie cierpienie; wyrywanie sie z reki
        public double PrevCold, PrevBored, PrevHunger, PrevStress;
        public string Keepsake = "", KeepsakeWhy = "";
        public int RefuseAt, ExprCd;

        // jezyk
        public int Said, Voice = -1, Variant; public string FavWord = "";
        public int LastSaidTick = unchecked(Environment.TickCount-999999);
        public readonly Dictionary<string, DateTime> Used = new Dictionary<string, DateTime>();
        public readonly List<string> UserWords = new List<string>();
        public DateTime LastReflect = DateTime.MinValue, LastQuestion = DateTime.MinValue;
        public int EdgeVisits;

        // kontakt
        public readonly List<Note2> Diary = new List<Note2>(), Letters = new List<Note2>(), Dreams = new List<Note2>();
        public DateTime LastSeen = DateTime.MinValue, LastLetter = DateTime.MinValue;
        public string LastLetterType = "";          // temat ostatniego listu (bez zapisu): kolejny list jest o czym innym
        public string LastDream = ""; public bool DreamBad;

        // humor dnia (jak sie spalo) i mapa miejsc: gdzie bylo dobrze, a gdzie zle (pasy szerokosci ekranu, tylko podloga)
        public double DayMood; public DateTime DayAt = DateTime.MinValue;
        public int SpeechLock;             // zablokowany poziom mowy 1-4 (0 = rosnie sam); zdjac mozna w sterowniku zwierzakow
        public const int PlaceN = 32;
        public readonly double[] Places = new double[PlaceN];

        public double Valence { get { double v = 0; for (int i = 0; i < NE; i++) v += Emo[i] * EmoVal[i]; return Math.Max(-1, Math.Min(1, v)); } }
        public int TopEmo { get { int b = -1; double bv = 0.25; for (int i = 0; i < NE; i++) if (Emo[i] > bv) { bv = Emo[i]; b = i; } return b; } }
        public bool Bold { get { return T.Brave * 0.6 + T.Playful * 0.4 >= 0.5; } }
    }

    partial class Life
    {
        public static bool SoulOn = true;
        public static int Thoughts = 1;             // myśli (chmurki): 0 rzadko, 1 normalnie, 2 często - wspólny limit dla wszystkich zwierzaków
        public static readonly int[] ThoughtGapS = { 180, 90, 45 };       // co najmniej tyle sekund między dowolnymi dwiema myślami
        public static int Talk = 2;                 // 0 cisza, 1 tylko wazne, 2 zwykle, 3 gadatliwe
        public static bool TupanieAlt = true;                 // Bela i Tuptus tupia wersja z unoszonymi nozkami (stomp_alt)
        public static bool TuptusFoto;                 // wyglad Tuptusia: false = rysunkowy, true = realistyczny
        public static bool WatchApps = true;        // zwierzaki patrza na ekran czlowieka: rodzaj programu, tytul okna, tresc strony
        public static double SoulSpeed = 1;         // test: ile razy szybciej plynie czas duszy
        static DateTime soulBase = DateTime.Now; static int soulBaseTick = Environment.TickCount;
        public static DateTime SoulNow { get { return SoulSpeed == 1 ? DateTime.Now : soulBase.AddSeconds((Environment.TickCount - soulBaseTick) / 1000.0 * SoulSpeed); } }

        readonly Dictionary<Traits, Mind> minds = new Dictionary<Traits, Mind>();
        readonly List<Mind> loadedMinds = new List<Mind>();
        readonly Queue<string> logQueue = new Queue<string>();
        List<IPet> soulAll = new List<IPet>();
        int soulTickAt;
        int lastSnow = -1; bool soulStarted; int soulStartAt;

        const int EThanks = 0, EContent = 1, EJoy = 2, EEnvy = 3, EAnger = 4, ESad = 5, EFear = 6, ECurious = 7, EShame = 8, EPride = 9, EMiss = 10, EPain = 11, ESuffer = 12;

        // ------------------------------------------------- tabela zdarzen
        // Flagi: U sprawca to czlowiek, N zdarzenie swiata (widza wszyscy, ktorzy nie spia), L glosne,
        //        A osiagniecie (duma), S powod do wstydu, F budzi strach
        static readonly List<PType> ptypes = new List<PType>();
        static readonly Dictionary<string, PType> ptypeBy = new Dictionary<string, PType>();
        static void PT(string prefix, string type, double w, double ch, string flags, string me, string other, string icon)
        {
            var t = new PType { Prefix = prefix, Type = type, Weight = w, Charge = ch, Flags = flags, Me = me, Other = other, Icon = icon };
            if (prefix != null) ptypes.Add(t);
            if (type != null) ptypeBy[type] = t;
        }
        public static PType TypeInfo(string type) { PType t; return ptypeBy.TryGetValue(type, out t) ? t : null; }

        static Life()
        {
            // --- czlowiek
            PT("drapanie", "drapanie", .4, .6, "U", "by[łem|łam] drapan[y|a] za uchem", "{kto} by<ł|ła> drapan<y|a> za uchem", "heart");
            PT("glaskanie: ", "glaskanie", .35, .5, "U", "dosta[łem|łam] od Ciebie głaski", "{kto} dosta<ł|ła> od Ciebie głaski", "heart");
            PT("za duzo glaskania: ", "za_duzo", .4, -.4, "U", "mia[łem|łam] dość głaskania", "{kto} mia<ł|ła> dość głaskania", "anger");
            PT("potrzasniety", "potrzasanie", .8, -.8, "UFL", "kręciło mi się w głowie od potrząsania", "{kto} by<ł|ła> potrząsan<y|a>", "spiral");
            PT("lek wysokosci: ", "wysokosc", .5, -.5, "F", "ba[łem|łam] się wysokości", "{kto} ba<ł|ła> się wysokości", "sweat");
            PT("pochwala za sztuczke: ", "pochwala", .6, .7, "UA", "dosta[łem|łam] pochwałę za sztuczkę", "{kto} dosta<ł|ła> pochwałę za sztuczkę", "star");
            PT("prosba spelniona", "prosba_ok", .6, .7, "U", "poprosi[łem|łam] o pomoc i ją dosta[łem|łam]", "{kto} dosta<ł|ła> od Ciebie pomoc", "heart");
            PT("prosi o pomoc", "prosba", .3, -.2, "", "prosi[łem|łam] o pomoc", "{kto} prosi<ł|ła> o pomoc", "?");
            PT("zaniedbany", "zaniedbanie", .5, -.5, "", "brakowało mi trochę uwagi", "{kto} chcia<ł|ła> więcej uwagi", "dots");
            PT("miska napelniona przez", "miska_ty", .3, .4, "UN", null, "miska znowu była pełna dzięki Tobie", "hungry");
            PT("balia napelniona przez", "balia_ty", .2, .2, "UN", null, "w balii znowu była woda od Ciebie", "sweat");
            PT("czlowiek dolozyl drewna", "ogien_ty", .3, .4, "UN", null, "ognisko dostało od Ciebie drewna", "stick");
            PT("czlowiek podaje material", "domek_ty", .3, .3, "UN", null, "dostaliśmy od Ciebie materiał na domek", "stone");
            PT("czlowiek podaje ozdobe", "choinka_ty", .3, .3, "UN", null, "dostaliśmy od Ciebie ozdobę na choinkę", "star");
            PT("czlowiek podlal", "podlanie", .3, .3, "UN", null, "roślina dostała od Ciebie wody", "seed");
            PT("postawiono: ", "postawiono", .45, .3, "UN", null, "pojawiła się u nas nowa rzecz", "gift");
            PT("sprzatnieto: ", "sprzatnieto", .35, -.2, "UN", null, "zniknęła jedna z naszych rzeczy", "?");
            PT("jablko spada", "jablko_z_nieba", .2, .3, "N", null, "z nieba spadło jabłko", "apple");
            PT("uzytkownika nie ma", "ty_znikasz", .3, -.2, "UN", null, "czeka[łem|łam], aż wrócisz", "dots");
            PT("uzytkownik wrocil", "ty_wracasz", .5, .6, "UN", null, "znowu Cię zobaczy[łem|łam]", "heart");
            // --- jedzenie
            PT("zjadl jablko: ", "jablko", .3, .5, "", "zjad[łem|łam] jabłko", "{kto} zjad<ł|ła> jabłko", "apple");
            PT("dzieli sie jablkiem: ", "dzielenie", .5, .6, "", "podzieli[łem|łam] się jabłkiem", "{kto} podzieli<ł|ła> się jabłkiem", "apple");
            PT("je z miski: ", "miska", .2, .4, "", "jad[łem|łam] z miski", "{kto} jad<ł|ła> z miski", "hungry");
            PT("glodny: ", "glod", .3, -.4, "", "by[łem|łam] głodn[y|a]", "{kto} by<ł|ła> głodn<y|a>", "hungry");
            PT("straca jablko z jablonki: ", "jablonka", .4, .5, "", "strąci[łem|łam] jabłko z jabłonki", "{kto} strąci<ł|ła> jabłko z jabłonki", "apple");
            PT("chowa do woreczka: ", "woreczek", .3, .4, "", "schowa[łem|łam] skarb do woreczka", "{kto} schowa<ł|ła> skarb do woreczka", "gem");
            PT("podarowal prezent: ", "prezent", .55, .7, "", "da[łem|łam] prezent {komu}", "{kto} da<ł|ła> prezent {komu}", "gift");
            PT("dal ci prezent: ", "prezent_ty", .6, .7, "U", "da[łem|łam] Ci prezent z woreczka", "{kto} da<ł|ła> Ci prezent", "gift");
            PT("zatrzymal prezent na pamiatke: ", "prezent_zatrzymany", .35, .4, "U", "mog[łem|łam] zatrzymać swój skarb", "{kto} zatrzyma<ł|ła> swój skarb", "heart");
            PT("lis zakopal jablko", "zapas", .3, .2, "", "zakopa[łem|łam] jabłko na później", "{kto} zakopa<ł|ła> jabłko na później", "apple");
            PT("kradziez zapasu: ", "kradziez", .6, -.5, "S", "zabra[łem|łam] cudzy zapas", "{kto} zabra<ł|ła> cudzy zapas", "anger");
            // --- inni
            PT("impreza! ", "impreza", .5, .6, "L", "bawi[łem|łam] się na imprezie", "była impreza", "note");
            PT("wieza z trzech", "wieza", .5, .5, "N", null, "stanęła wieża z trzech zwierzaków", "star");
            PT("pojedynek wygral ", "pojedynek", .4, .4, "A", "wygra[łem|łam] pojedynek na tupanie", "{kto} wygra<ł|ła> pojedynek na tupanie", "star");
            PT("zgoda po pojedynkach: ", "zgoda", .5, .6, "", "pogodzi[łem|łam] się z {z_kim}", "{kto} pogodzi<ł|ła> się z {z_kim}", "heart");
            PT("pocieszyl: ", "pocieszenie", .5, .6, "", "pocieszy[łem|łam] {kogo}", "{kto} pocieszy<ł|ła> {kogo}", "hug");
            PT("buziak dla mlodego: ", "buziak", .4, .6, "", "da[łem|łam] buziaka młodemu", "{kto} da<ł|ła> buziaka młodemu", "kiss");
            PT("para! ", "para", .9, .8, "", "zakocha[łem|łam] się i mam parę", "{kto} zakocha<ł|ła> się i ma parę", "heart");
            PT("oczekuje na mlode: ", "oczekiwanie", .8, .7, "", "czeka[łem|łam] na młode", "{kto} czeka<ł|ła> na młode", "heart");
            PT("narodziny! ", "narodziny", .9, .8, "", "przysz[edłem|łam] na świat", "urodzi<ł|ła> się {kto}", "heart");
            PT("doroslo: ", "doroslosc", .8, .6, "A", "doros[łem|łam]", "{kto} doros<ł|ła>", "star");
            PT("zrzucony z bardzo wysoka: ", "zrzucenie_wysokie", .9, -.9, "UL", "spad[łem|łam] z bardzo wysoka i mocno się potłuk[łem|łam]", "{kto} spad<ł|ła> z bardzo wysoka", "spiral");
            PT("zrzucony: ", "zrzucenie", .6, -.7, "UL", "spad[łem|łam] z wysoka i trochę się potłuk[łem|łam]", "{kto} spad<ł|ła> z wysoka", "sweat");
            PT("rzut: ", "rzut", .6, -.6, "UL", "by[łem|łam] rzucon[y|a] i bolało", "{kto} by<ł|ła> rzucon<y|a>", "sweat");
            PT("oberwal pilka: ", "pilka_cios", .3, -.4, "L", "oberwa[łem|łam] piłką", "{kto} oberwa<ł|ła> piłką", "!");
            PT("kopie pilke: ", "pilka", .2, .4, "", "kopa[łem|łam] piłkę", "{kto} kopa<ł|ła> piłkę", "ball");
            PT("berek: koniec zabawy", null, 0, 0, "", null, null, null);
            PT("berek: zlapany", null, 0, 0, "", null, null, null);
            PT("berek: koniec", null, 0, 0, "", null, null, null);
            PT("berek: ", "berek", .3, .4, "", "bawi[łem|łam] się w berka z {z_kim}", "{kto} bawi<ł|ła> się w berka z {z_kim}", "note");
            PT("samotny, szuka", "samotnosc", .3, -.4, "", "czu[łem|łam] się samotnie", "{kto} czu<ł|ła> się samotnie", "dots");
            PT("nuda: ", "nuda", .3, -.3, "", "nudzi[łem|łam] się", "{kto} nudzi<ł|ła> się", "dots");
            // --- gospodarstwo
            PT("marznie: ", "zimno", .4, -.5, "", "marz[łem|łam]", "{kto} marz<ł|ła>", "snow");
            PT("grzeje sie przy ognisku: ", "ognisko", .3, .5, "", "grza[łem|łam] się przy ognisku", "{kto} grza<ł|ła> się przy ognisku", "boom");
            PT("skacze po kaluzy: ", "kaluza", .3, .5, "", "skaka[łem|łam] po kałużach", "{kto} skaka<ł|ła> po kałużach", "note");
            PT("odpala rakietke: ", "rakietka", .5, .6, "L", "odpali[łem|łam] fajerwerk", "{kto} odpali<ł|ła> fajerwerk", "boom");
            PT("grzeje sie na kocyku: ", "kocyk_grzanie", .3, .4, "", "grza[łem|łam] się na kocyku", "{kto} grza<ł|ła> się na kocyku", "heart");
            PT("spi pod kocykiem: ", "kocyk", .3, .5, "", "spa[łem|łam] pod kocykiem", "{kto} spa<ł|ła> pod kocykiem", "zzz");
            PT("kapiel w balii: ", "kapiel", .4, .2, "", "kąpa[łem|łam] się w balii", "{kto} kąpa<ł|ła> się w balii", "sweat");
            PT("fuj! ", "brud", .3, -.4, "", "wdep[nąłem|nęłam] w coś paskudnego", "{kto} wdep<nął|nęła> w coś paskudnego", "stink");
            PT("wykopal: ", "znalezisko", .5, .5, "A", "wykopa[łem|łam] coś z ziemi", "{kto} wykopa<ł|ła> coś z ziemi", "gem");
            PT("domek: ", "domek_krok", .4, .4, "A", "budowa[łem|łam] domek", "{kto} budowa<ł|ła> domek", "stone");
            PT("choinka: ", "choinka", .3, .4, "", "wiesza[łem|łam] ozdobę na choince", "{kto} wiesza<ł|ła> ozdobę na choince", "star");
            PT("posadzil nasiono: ", "sadzenie", .6, .5, "A", "posadzi[łem|łam] nasionko", "{kto} posadzi<ł|ła> nasionko", "seed");
            PT("roslina urosla: ", "roslina", .4, .4, "N", null, "nasza roślina urosła", "seed");
            PT("zbiera nasiona slonecznika: ", "slonecznik", .35, .4, "A", "zebra[łem|łam] nasiona słonecznika", "{kto} zebra<ł|ła> nasiona słonecznika", "seed");
            PT("czterolistna koniczyna: ", "czterolistna", .7, .7, "A", "znalaz[łem|łam] czterolistną koniczynę", "{kto} znalaz<ł|ła> czterolistną koniczynę", "star");
            PT("skubie koniczyne: ", "koniczyna", .4, .5, "", "skuba[łem|łam] koniczynę", "{kto} skuba<ł|ła> koniczynę", "heart");
            PT("tarza sie w kocimiecie: ", "kocimieta", .45, .7, "", "tarza[łem|łam] się w kocimiętce", "{kto} tarza<ł|ła> się w kocimiętce", "heart");
            PT("zbiera borowki: ", "borowki", .4, .5, "", "zbiera[łem|łam] borówki", "{kto} zbiera<ł|ła> borówki", "apple");
            PT("pilnuje grzybka: ", "grzybek", .35, .4, "", "pilnowa[łem|łam] grzybka", "{kto} pilnowa<ł|ła> grzybka", "heart");
            PT("podziwia kwiat paproci: ", "paproc_patrzy", .5, .7, "", "podziwia[łem|łam] kwiat paproci", "{kto} podziwia<ł|ła> kwiat paproci", "star");
            PT("kwiat paproci zakwitl", "paproc", .9, .8, "N", null, "zakwitł kwiat paproci", "star");
            PT("podlewa swoja rosline: ", "podlewanie", .35, .4, "", "podla[łem|łam] swoją roślinkę", "{kto} podla<ł|ła> swoją roślinkę", "heart");
            PT("stawia swoja doniczke: ", "doniczka", .3, .4, "", "postawi[łem|łam] swoją doniczkę", "{kto} postawi<ł|ła> swoją doniczkę", "seed");
            PT("roslina zwiedla: ", "zwiedla", .45, -.4, "", "zwiędła moja roślinka", "{kto} zmartwi<ł|ła> się zwiędłą roślinką", "?");
            PT("uszyl kocyk z welny: ", "szycie", .6, .5, "A", "uszy[łem|łam] kocyk z wełny", "{kto} uszy<ł|ła> kocyk z wełny", "gift");
            PT("doklada drewna do ogniska: ", "drewno", .3, .3, "", "doł[ożyłem|ożyłam] drewna do ogniska", "{kto} doł<ożył|ożyła> drewna do ogniska", "stick");
            PT("ognisko zgaslo", "ogien_zgasl", .4, -.3, "N", null, "zgasło nam ognisko", "snow");
            PT("kreci baczkiem: ", "baczek", .3, .5, "", "kręci[łem|łam] bączkiem", "{kto} kręci<ł|ła> bączkiem", "note");
            // --- goscie
            PT("przylecial ptak", "ptak", .5, .3, "N", null, "przyleciał do nas ptak", "?");
            PT("sploszyl ptaka: ", "ptak_sploszony", .5, -.2, "S", "spłoszy[łem|łam] ptaka", "{kto} spłoszy<ł|ła> ptaka", "!");
            PT("ptak zostawil nasionko", "ptak_nasionko", .6, .5, "N", null, "ptak zostawił nam nasionko", "seed");
            PT("kret handlarz odszedl", "kret", .2, 0, "N", null, "był u nas kret handlarz", "coin");
            // --- swiat
            PT("muzyka! zwierzaki tancza", "muzyka", .3, .4, "NL", null, "grała muzyka i tańczyliśmy", "note");
            PT("ulubiony utwor: ", "ulubiony_utwor", .5, .7, "", "słysza[łem|łam] swój ulubiony utwór", "{kto} słysza<ł|ła> swój ulubiony utwór", "note");
            PT("kolysanka uspila: ", "kolysanka", .3, .4, "", "zasn[ąłem|ęłam] przy kołysance", "{kto} zasn<ął|ęła> przy kołysance", "zzz");
            PT("glosna muzyka obudzila: ", "pobudka", .3, -.3, "L", "obudziła mnie głośna muzyka", "{kogo} obudziła głośna muzyka", "anger");
            PT("zly sen: ", "zly_sen", .4, -.5, "F", "mia[łem|łam] zły sen", "{kto} mia<ł|ła> zły sen", "moon");
            PT("trzesienie ziemi", "trzesienie", .6, -.6, "NLF", null, "zatrzęsła się ziemia", "boom");
            PT("zdobyl szczyt: ", "szczyt", .6, .6, "A", "zdoby[łem|łam] szczyt", "{kto} zdoby<ł|ła> szczyt", "goal");
            PT("spacer po kablu lampek: ", "kabel", .3, .4, "", "chodzi[łem|łam] po kablu lampek", "{kto} chodzi<ł|ła> po kablu lampek", "star");
            PT("psotnik przelaczyl lampki: ", "psota", .3, .4, "", "przełączy[łem|łam] lampki dla psoty", "{kto} przełączy<ł|ła> lampki dla psoty", "star");
            // --- zywsze zachowania: dasy, zabawa, deszcz
            PT("dasy: ", "dasy", .45, -.4, "", "obrazi[łem|łam] się na {kogo}", "{kto} obrazi<ł|ła> się na {kogo}", "anger");
            PT("wspolna zabawa: ", "zabawa", .35, .5, "", "bawi[łem|łam] się z {z_kim}", "{kto} bawi<ł|ła> się z {z_kim}", "note");
            PT("odmowa zabawy: ", "odmowa_zabawy", .3, -.3, "", "nie mia[łem|łam] ochoty bawić się z {z_kim}", "{kto} nie chcia<ł|ła> się bawić z {z_kim}", "dots");
            PT("zaczyna padac deszcz", "deszcz", .5, .1, "N", null, "zaczął padać deszcz", "sweat");
            PT("przestaje padac", "deszcz_ustal", .3, .2, "N", null, "deszcz przestał padać", "note");
            // --- zdarzenia zglaszane przez sama dusze (bez wpisu w dzienniku)
            PT(null, "spotkanie", .15, .3, "", "spotka[łem|łam] się z {z_kim}", "{kto} spotka<ł|ła> się z {z_kim}", "heart");
            PT(null, "przytulenie", .4, .6, "", "przytula[łem|łam] się z {z_kim}", "{kto} przytula<ł|ła> się z {z_kim}", "hug");
            PT(null, "klotnia", .5, -.5, "", "pokłóci[łem|łam] się z {z_kim}", "{kto} pokłóci<ł|ła> się z {z_kim}", "anger");
            PT(null, "domek_gotowy", .9, .8, "NA", null, "nasz domek był gotowy", "gift");
            PT(null, "choinka_gotowa", .8, .8, "NA", null, "choinka była ubrana do końca", "star");
            PT(null, "drzewo", .8, .7, "N", null, "nasza roślina wyrosła na jabłonkę", "apple");
            PT(null, "snieg", .6, .4, "N", null, "zaczął padać śnieg", "snow");
            PT(null, "snieg_ustal", .3, 0, "N", null, "śnieg przestał padać", "snow");
            PT(null, "fajerwerki", .7, .5, "NLF", null, "na niebie strzelały fajerwerki", "boom");
            PT(null, "odejscie", .9, -.7, "N", null, "{kto} znikn<ął|ęła> i nie wraca", "dots");
            PT(null, "powrot", .8, .7, "N", null, "{kto} wróci<ł|ła> do nas", "heart");
            PT(null, "przerwa", .4, 0, "N", null, "świat na chwilę zgasł i wrócił", "moon");
            PT(null, "odpowiedz", .5, .3, "U", "usłysza[łem|łam] Twoją odpowiedź", null, "?");
            PT(null, "rocznica", .8, .6, "N", null, "minęła rocznica mojego przybycia", "cake");
            PT(null, "marzenie", 1, 1, "A", "spełniło się moje marzenie", "{kto} spełni<ł|ła> swoje marzenie", "star");
            PT(null, "dawne_czasy", .7, .3, "", "mieszka[łem|łam] tu już dawniej", null, "moon");
            PT(null, "przyjazn", .8, .7, "", "zaprzyjaźni[łem|łam] się z {z_kim}", "{kto} zaprzyjaźni<ł|ła> się z {z_kim}", "heart");
            PT(null, "pierwszy_dzien", .9, .5, "", "zobaczy[łem|łam] ten ekran pierwszy raz", null, "star");
            PT(null, "pamiatka", .6, .5, "", "zatrzyma[łem|łam] sobie pamiątkę", null, "gem");
            PT(null, "wyspany", .3, .5, "", "obudzi[łem|łam] się wyspan[y|a] i w dobrym humorze", "{kto} obudzi<ł|ła> się w dobrym humorze", "star");
            PT(null, "niewyspany", .3, -.4, "", "wsta[łem|łam] niewyspan[y|a] i nie w humorze", "{kto} wsta<ł|ła> lewą łapą", "anger");
            PT(null, "rozlaka", .5, .6, "", "spotka[łem|łam] {kogo} po długiej rozłące", "{kto} spotka<ł|ła> {kogo} po długiej rozłące", "hug");
            SoulDataInit();
        }

        // ------------------------------------------------- wejscie: dziennik programu
        public static void SoulLog(string what)
        {
            if (!SoulOn || Social.Instance == null || what == null || what.StartsWith("dusza") || what.StartsWith("PERF") || what.StartsWith("test")) return;
            var q = Social.Instance.Life.logQueue;
            lock (q) if (q.Count < 200) q.Enqueue(what);          // wpisy przychodza tez z watku muzyki i polek
        }

        IPet PetByName(string n) { foreach (var kv in traits) if (kv.Value.Name == n && kv.Key.Alive) return kv.Key; return null; }

        public Mind MindOf(IPet p) { return MindOf(Of(p)); }
        Mind MindOf(Traits t)
        {
            Mind m;
            if (minds.TryGetValue(t, out m)) return m;
            if (string.IsNullOrEmpty(t.Id)) t.Id = Guid.NewGuid().ToString("N").Substring(0, 10);
            m = loadedMinds.FirstOrDefault(x => x.Id == t.Id && x.ArchLine == "") ?? loadedMinds.FirstOrDefault(x => string.IsNullOrEmpty(x.Id) && x.Name == t.Name && x.ArchLine == "");   // po imieniu tylko stare dusze bez Id (nie cudza dusza po zwierzaku o tym samym imieniu)
            if (m != null) { m.Id = t.Id; }
            if (m != null) { loadedMinds.Remove(m); m.T = t; }
            else m = NewMind(t);
            minds[t] = m;
            return m;
        }

        Percept Parse(string what)
        {
            PType info = null;
            foreach (var t in ptypes) if (what.StartsWith(t.Prefix)) { info = t; break; }
            string type = info == null ? null : info.Type;
            if (what.StartsWith("spotkanie: "))
            {
                type = what.Contains("przytul") ? "przytulenie" : what.Contains("foch") ? "klotnia" : what.Contains("powitani") || what.Contains("witaja") ? "spotkanie" : null;
            }
            else if (type == "domek_krok" && what.Contains("gotow")) type = "domek_gotowy";
            else if (type == "choinka" && (what.Contains("gotow") || what.Contains("ubrana"))) type = "choinka_gotowa";
            else if (type == "roslina" && what.Contains("jabłonk") || type == "roslina" && what.Contains("jablonk")) type = "drzewo";
            if (type == null) return null;
            info = ptypeBy[type];
            var pc = new Percept { Info = info, Type = type, Weight = info.Weight, Charge = info.Charge, Loud = info.Has('L'), When = SoulNow };
            // uczestnicy: imiona (albo nazwy techniczne) zwierzakow w tresci, w kolejnosci wystapienia
            var found = new List<KeyValuePair<int, string>>();
            foreach (var kv in traits)
            {
                int i = IndexOfWord(what, kv.Value.Name);
                if (i < 0) i = what.IndexOf(kv.Key.ToString(), StringComparison.Ordinal);
                if (i >= 0) found.Add(new KeyValuePair<int, string>(i, kv.Value.Name));
            }
            found.Sort((a, b) => a.Key.CompareTo(b.Key));
            if (info.Has('U')) { pc.Who = "Ty"; if (found.Count > 0) pc.Whom = found[0].Value; }
            else { if (found.Count > 0) pc.Who = found[0].Value; if (found.Count > 1) pc.Whom = found[1].Value; }
            int c = what.IndexOf(": ", StringComparison.Ordinal);
            if (c > 0 && info.Has('N')) pc.Extra = what.Substring(c + 2).Trim();
            if (type == "znalezisko") { int d = what.LastIndexOf(" - ", StringComparison.Ordinal); if (d > 0) pc.Extra = what.Substring(d + 3).Trim(); }     // co wykopal
            if (type == "prosba") { int o1 = what.IndexOf('('), o2 = what.IndexOf(')'); if (o1 >= 0 && o2 > o1) pc.Extra = what.Substring(o1 + 1, o2 - o1 - 1); }
            if (type == "ognisko" || type == "drewno") pc.Where = "przy ognisku";
            else if (type == "kocyk" || type == "kocyk_grzanie") pc.Where = "na kocyku";
            else if (type.StartsWith("domek")) pc.Where = "przy domku";
            else if (type.StartsWith("choinka")) pc.Where = "przy choince";
            else if (type == "kapiel") pc.Where = "przy balii";
            return pc;
        }

        static int IndexOfWord(string s, string w)
        {
            int i = -1;
            while ((i = s.IndexOf(w, i + 1, StringComparison.Ordinal)) >= 0)
            {
                bool l = i == 0 || !char.IsLetterOrDigit(s[i - 1]);
                int e = i + w.Length;
                bool r = e >= s.Length || !char.IsLetterOrDigit(s[e]);
                if (l && r) return i;
            }
            return -1;
        }

        // Zgloszenie zdarzenia wprost (bez dziennika).
        public void Perceive(string type, string who, string whom, string extra)
        {
            PType info; if (!ptypeBy.TryGetValue(type, out info)) return;
            Deliver(new Percept { Info = info, Type = type, Who = who ?? "", Whom = whom ?? "", Extra = extra ?? "", Weight = info.Weight, Charge = info.Charge, Loud = info.Has('L'), When = SoulNow });
        }

        string PlaceOf(IPet p)
        {
            foreach (var o in Prop.All)
                if (!o.IsDisposed && Math.Abs(o.CX - p.CX) < 90 && (o.Kind == "ognisko" || o.Kind == "domek" || o.Kind == "choinka" || o.Kind == "kocyk"))
                    return o.Kind == "ognisko" ? "przy ognisku" : o.Kind == "domek" ? "przy domku" : o.Kind == "choinka" ? "przy choince" : "na kocyku";
            var wa = Screen.FromPoint(new System.Drawing.Point(p.CX, p.Feet)).WorkingArea;
            if (p.Feet < wa.Bottom - 30) return "na oknie";
            double f = (p.CX - wa.Left) / (double)Math.Max(1, wa.Width);
            return f < 0.33 ? "po lewej stronie" : f < 0.66 ? "na środku" : "po prawej stronie";
        }

        // kto to widzi: uczestnicy zawsze; swiadek nie spi, jest na tym samym poziomie, blisko i patrzy w te strone (albo slyszy)
        void Deliver(Percept pc)
        {
            IPet a = PetByName(pc.Who), b = PetByName(pc.Whom);
            IPet subject = a ?? b;
            if (subject != null && pc.Where == "") pc.Where = PlaceOf(subject);
            if (a != null && b != null && pc.Charge > 0.3) Bond(a, b, 0.02);                // wspolne dobre przezycie wzmacnia wiez
            foreach (var p in soulAll)
            {
                if (!p.Alive) continue;
                var m = MindOf(p);
                string n = m.T.Name;
                double role;
                if (n == pc.Who || n == pc.Whom) role = 1;
                else if (p.Sleeping) continue;
                else if (pc.Info.Has('N')) role = pc.Info.Has('U') ? 0.8 : 0.6;
                else if (subject == null) continue;
                else
                {
                    int dx = subject.CX - p.CX;
                    if (Math.Abs(subject.Feet - p.Feet) > 60 || Math.Abs(dx) > 800) continue;
                    bool looks = dx == 0 || Math.Sign(dx) == p.Facing, turned = false;
                    if (!looks && !pc.Loud) { if (!Gawk(p, dx, pc, false)) continue; turned = true; }      // katem oka: czasem sie odwraca
                    else if (!looks) p.FaceTo(Math.Sign(dx));                   // slyszy, ze cos sie stalo - odwraca sie
                    else Gawk(p, dx, pc, true);
                    role = looks ? 0.5 : turned ? 0.4 : 0.3;
                }
                double seen; m.Seen.TryGetValue(pc.Type, out seen);
                double nov = 1 / (1 + seen * 0.6);
                double sal = pc.Weight * (1 + Math.Abs(pc.Charge)) * nov * role;
                m.Inbox.Add(new KeyValuePair<Percept, double[]>(pc, new[] { role, sal, nov }));
            }
        }

        // ------------------------------------------------- petla umyslu: raz na sekunde
        void SoulTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            soulAll = all;
            if (!SoulOn) { if(Supporting) ResetSupport(); lock (logQueue) logQueue.Clear(); return; }
            if (soulStarted && unchecked((uint)(now - soulTickAt)) < 1000u) return;
            soulTickAt = now;
            if (!soulStarted) { soulStarted = true; soulStartAt = now; SoulLoad(); }
            foreach (var p in all) MindOf(p);
            // jednorazowe rozdanie poziomow mowy obecnym zwierzakom uzytkownika (14.12.2026) - wylaczone przed publikacja,
            // zeby nie blokowalo poziomow u osob aktualizujacych program
            // if (!speechStartDone && now - soulStartAt > 5000 && all.Count > 0) SpeechStartLevels(all);
            SoulDepartures(all);

            // pogoda jako zdarzenia swiata
            int snow = SnowOverlay.Level;
            if (lastSnow >= 0 && (snow > 0) != (lastSnow > 0)) Perceive(snow > 0 ? "snieg" : "snieg_ustal", "", "", "");
            lastSnow = snow;
            SoulWorld(all, now);

            string[] wpisy; lock (logQueue) { wpisy = logQueue.ToArray(); logQueue.Clear(); }
            foreach (var w in wpisy) { var pc = Parse(w); if (pc != null) Deliver(pc); }

            foreach (var p in all)
            {
                var m = MindOf(p);
                // uwaga: najwyzej trzy najistotniejsze spostrzezenia na sekunde (skupiony cztery, rozkojarzony dwa)
                if (m.Inbox.Count > 0)
                {
                    int cap = m.Focus > 0.7 ? 4 : m.Focus < 0.3 ? 2 : 3;
                    foreach (var it in m.Inbox.OrderByDescending(x => x.Value[1]).Take(cap)) Process(p, m, it.Key, it.Value[0], it.Value[1], it.Value[2], now);
                    m.Focus = Math.Max(0, m.Focus - 0.02 * Math.Max(0, m.Inbox.Count - 1));
                    m.Inbox.Clear();
                }
                ResumeOnce(p,m);
            BodyTick(p, m);
                SufferTick(p, m, now);
                DragTick(p, m, now);
                double mood=m.Psy.Mood(SoulNow);
                if(mood!=0 && m.Timers.Due("mood",now,30000)){
                    Cheer(p,mood*.012);
                    if(Math.Abs(mood)>.42 && p.Free && !busy(p) && !p.Sleeping && !p.Dragged && m.Cur==null && m.Timers.Due("expression",now,120000))
                        { if(mood>0)p.Play("proud"); else if(!p.Play("idle_sad"))p.Play("sad"); }
                }
            MemoryTick(p, m, now);
                BeliefTick(p, m, all, now);
                if(m.Psy.Choice=="")m.Psy.Options=string.Join(", ", m.Goals.OrderByDescending(g=>g.Weight).Take(3).Select(g=>GoalText(m,g)).ToArray());
            GoalTick(p, m, all, now, busy);
            }
            if(worldTimers.Due("story",now,60000))SharedStory(all,busy);
            SupportTick(all,now,busy);
            HerdTick(all, now, busy);
            SpeechTick(all, now);
            // AutoSave in TickCore now commits the entire profile.
        }

        // ------------------------------------------------- ocena zdarzenia -> emocja
        void Process(IPet p, Mind m, Percept pc, double role, double sal, double nov, int now)
        {
            var t = m.T;
            bool self = pc.Who == t.Name, target = pc.Whom == t.Name, world = pc.Info.Has('N');
            bool userAct = pc.Info.Has('U');
            double seen; m.Seen.TryGetValue(pc.Type, out seen); m.Seen[pc.Type] = seen + 1;

            // 1. czy to dobre dla mnie
            double g = pc.Charge;
            IPet other = self ? PetByName(pc.Whom) : PetByName(pc.Who);
            double aff = other != null ? Affinity(p, other) : 0;
            bool mine = self || target || world;
            if (!mine) g = pc.Charge * (aff >= 0 ? 0.25 + aff * 0.75 : aff - 0.1);
            g += (m.Warmth - 0.5) * 0.2;
            string ty = pc.Type;
            if (ty == "jablko" || ty == "miska" || ty == "miska_ty" || ty == "jablonka" || ty == "jablko_z_nieba") g *= 0.6 + t.Hunger * 0.8 + (HasValue(m, "jedzenie") ? 0.2 : 0);
            // 5. czy to zgodne z tym, kim jestem
            if (HasValue(m, "spokój") && pc.Loud) g -= 0.2;
            if (HasValue(m, "zabawa") && (ty == "pilka" || ty == "berek" || ty == "impreza" || ty == "baczek")) g += 0.2;
            if (HasValue(m, "przyjaźń") && (ty == "przytulenie" || ty == "zgoda" || ty == "pocieszenie" || ty == "dzielenie")) g += 0.2;
            if (HasValue(m, "dom") && (ty.StartsWith("domek") || ty == "ognisko" || ty == "kocyk")) g += 0.2;
            if (HasValue(m, "porządek") && ty == "brud") g -= 0.2;
            if (HasValue(m, "wolność") && ty == "potrzasanie") g -= 0.2;
            if (ty == "fajerwerki" && !m.Fears.Contains("huk")) g = 0.6;
            if (ty == "kapiel" && m.Fears.Contains("kąpiel")) g = -0.4;
            if (ty == "odmowa_zabawy" && self) g *= 0.2;              // odmawiajacy nie przezywa tego mocno
            if (ty == "deszcz") g =t.Playful > 0.6 ? 0.45 : t.Brave < 0.3 || HasValue(m, "spokój") ? -0.3 : 0.05;     // psotnik sie cieszy, strachliwy niepokoi

            // strach: zdarzenie grozne albo trafia w lek zwierzaka
            bool fear = pc.Info.Has('F') && g < 0 || pc.Loud && m.Fears.Contains("huk")
                        || ty == "wysokosc" && m.Fears.Contains("wysokość") || (ty == "samotnosc" || ty == "ty_znikasz") && m.Fears.Contains("samotność")
                        || ty == "kapiel" && m.Fears.Contains("kąpiel");
            double coping = t.Brave * 0.6 + m.Vigor * 0.4 - m.Stress * 0.3;
            int e = -1;
            bool hurt = (self || target) && (ty == "pilka_cios" || ty == "potrzasanie" || ty == "rzut" || ty == "zrzucenie" || ty == "zrzucenie_wysokie");        // bol ciala
            if (hurt) { e = EPain; g = -Math.Max(0.5, Math.Abs(g) + 0.3) * (1.2 - t.Brave * 0.3); }
            else if (fear) { e = EFear; g = Math.Min(g, -0.4) * (1.3 - t.Brave * 0.6) * (1 + m.Stress * 0.5); }
            else if (g > 0.05)
            {
                if (self && pc.Info.Has('A') || target && ty == "pochwala" || ty == "marzenie") e = EPride;
                else if (mine) e = userAct && nov > 0.45 ? EThanks : EContent;
                else if (userAct && other != null && t.Social > 0.45 && PetShare(m) < 0.8) { e = EEnvy; g = -Math.Abs(g) - 0.15; }
                else e = EJoy;
            }
            else if (g < -0.05)
            {
                if (!mine && aff < -0.2 && pc.Charge > 0) e = EEnvy;
                else if (self && pc.Info.Has('S') && (HasValue(m, "sprawiedliwość") || HasValue(m, "przyjaźń") || m.Self[2] > 0.5)) e = EShame;
                else if (ty == "odejscie" || ty == "ty_znikasz") e = EMiss;
                else if (ty == "kradziez" && !self && HasValue(m, "sprawiedliwość")) e = EAnger;
                else e = (userAct || other != null) && coping > 0.5 ? EAnger : ESad;
            }
            else if (nov > 0.8 && t.Curious > 0.3) { e = ECurious; g = 0.3 * t.Curious; }
            double inten = Math.Min(1, Math.Abs(g) * (0.6 + sal));
            if (e >= 0)
            {
                m.Emo[e] = Math.Max(m.Emo[e], inten);
                Cheer(p, Mind.EmoVal[e] * inten * 0.04);
                if (e == EFear || e == EAnger) m.Stress = Math.Min(1, m.Stress + 0.15 * inten);
                if (e == EThanks) m.Warmth = Math.Min(1, m.Warmth + 0.06);
                if (e == EPain) { m.Stress = Math.Min(1, m.Stress + 0.2 * inten); m.Vigor = Math.Max(0, m.Vigor - 0.15 * inten); m.Suffer = Math.Min(1, m.Suffer + 0.08 * inten); }
                if (ty == "glaskanie" || ty == "drapanie" || ty == "prosba_ok" || ty == "przytulenie" || ty == "kocyk") { m.Warmth = Math.Min(1, m.Warmth + 0.04); m.Stress = Math.Max(0, m.Stress - 0.03); }
            }
            if (self && (pc.Info.Me != null)) { m.LastDeed = ty; m.LastDeedAt = now; }
            if (e >= 0 && (self || target || world) && inten > 0.3) PlaceMark(p, m, Mind.EmoVal[e] * inten);     // to miejsce bedzie sie dobrze albo zle kojarzyc

            Remember(p, m, pc, self || target ? "ja" : "widz", e, inten, sal);
            if(other!=null && other!=p && (self || target))
                m.Psy.With(MindOf(other)).Meet(pc.Charge,self);
            if(!mine && other!=null && pc.Charge>0.4 && pc.Whom!="" && m.Psy.With(MindOf(other)).Like>0.65)
                m.Psy.With(MindOf(other)).Envy=Math.Min(1,m.Psy.With(MindOf(other)).Envy+0.03);
            if(e>=0 && mine && inten>.22 && pc.Type!="wniosek")
                {
                    m.Psy.Feel(pc.Type, Mind.EmoVal[e]*inten, SoulNow);
                    if (pc.Type=="fajerwerki" && e==EFear && m.Fears.Contains("huk"))
                        LocalRemark(p,m,"po_huku",now);
                }
            if((target || self) && Math.Abs(pc.Charge)>.25)m.Psy.Grow(t,pc.Charge,ty,SoulNow);
            BeliefPercept(p, m, pc, self, target, e, inten);
            GoalPercept(p, m, pc, self, target, e, inten, now);
            Express(p, m, e, inten, pc, other, now);
            SpeechPercept(p, m, pc, self, target, e, inten, sal, now);
            if (Social.LogPath != null && e >= 0 && inten > 0.3)
                Social.Log("dusza: " + t.Name + " czuje " + Mind.EmoNames[e] + " " + inten.ToString("0.00", IC) + " (" + ty + (self ? ", sam" : target ? ", jemu" : world ? ", swiat" : ", swiadek") + ")");
        }

        static bool HasValue(Mind m, string v) { return Array.IndexOf(m.Values, v) >= 0; }

        // ile glaskania dostaje w porownaniu ze srednia stada (1 = tyle samo)
        double PetShare(Mind m)
        {
            double sum = 0; int n = 0;
            foreach (var x in minds.Values) { sum += x.Petted; n++; }
            if (n < 2 || sum < 6) return 1;
            return m.Petted / (sum / n);
        }

        // ------------------------------------------------- ta sama emocja, kazdy okazuje ja po swojemu
        void Express(IPet p, Mind m, int e, double inten, Percept pc, IPet other, int now)
        {
            if (e < 0 || inten < 0.45 || !p.Free || p.Sleeping || now - m.ExprCd < 0) return;
            m.ExprCd = now + 12000;
            bool bold = m.Bold;
            int toCursor = Math.Sign(Cursor.Position.X - p.CX); if (toCursor == 0) toCursor = 1;
            int toOther = other != null ? Math.Sign(other.CX - p.CX) : p.Facing; if (toOther == 0) toOther = p.Facing;
            bool user = pc.Info.Has('U');
            switch (e)
            {
                case EAnger:
                    if (bold) { p.FaceTo(user ? toCursor : toOther); if (!p.Play("stomp")) p.Bop(); }
                    else { p.FaceTo(-(user ? toCursor : toOther)); EmoteBubble.Show(p, "dots"); }
                    break;
                case EThanks: case EJoy:
                    if (bold) { p.FaceTo(user ? toCursor : toOther); p.Bop(); if (user && m.Warmth > 0.6) p.RunTowards(toCursor); }
                    else { p.FaceTo(user ? toCursor : toOther); if (user) p.WalkTowards(toCursor); }
                    break;
                case EFear:
                    if (bold) { p.FaceTo(toOther); EmoteBubble.Show(p, "!"); }
                    else { p.Startle(-toOther); EmoteBubble.Show(p, "sweat"); }
                    break;
                case ESad:
                    if (bold) { IPet f = BestFriend(p); if (f != null) p.WalkTowards(Math.Sign(f.CX - p.CX)); EmoteBubble.Show(p, "dots"); }
                    else { EmoteBubble.Show(p, "sweat"); GoHomeSpot(p, m, now); }
                    break;
                case EPride: p.FaceTo(toCursor); p.Bop(); EmoteBubble.Show(p, "star"); break;
                case EShame: if(!p.Play("look_down"))p.TurnAround(); EmoteBubble.Show(p, "blush"); break;
                case ECurious: p.FaceTo(toOther); break;
                case EMiss: p.FaceTo(toCursor); EmoteBubble.Show(p, "dots"); break;
                case EPain: EmoteBubble.Show(p, "sweat"); break;
                case EEnvy:
                    if (bold && other != null) { p.WalkTowards(toOther); EmoteBubble.Show(p, "anger"); }
                    else { p.FaceTo(-toOther); EmoteBubble.Show(p, "sweat"); }
                    break;
            }
        }

        IPet BestFriend(IPet p)
        {
            IPet best = null; double ba = 0.25;
            foreach (var o in soulAll) { if (o == p || !o.Alive) continue; double a = Affinity(p, o); if (a > ba) { ba = a; best = o; } }
            return best;
        }

        // ------------------------------------------------- cialo: wolne zmienne, ktore zabarwiaja wszystko
        void BodyTick(IPet p, Mind m)
        {
            var t = m.T;
            double k = SoulSpeed > 1 ? 20 : 1;
            for (int i = 0; i < Mind.NE; i++) m.Emo[i] *= i == EMiss ? 0.995 : i == EPain ? 0.992 : 0.985;
            // zarazanie sie emocjami sasiada, ktorego lubi
            if (rnd.Next(4) == 0)
                foreach (var o in soulAll)
                {
                    if (o == p || o.Sleeping || Math.Abs(o.CX - p.CX) > 300 || !SameLevel(o, p)) continue;
                    double a = Affinity(p, o); if (a < 0.2) continue;
                    var mo = MindOf(o); int te = mo.TopEmo;
                    if (te == EFear || te == EJoy || te == ESad || te == EContent) m.Emo[te] = Math.Max(m.Emo[te], mo.Emo[te] * a * 0.5);
                }
            m.Stress = Math.Max(0, m.Stress - 0.0006 * k * (p.Sleeping ? 3 : 1) - (PropWarmNear(p) ? 0.0006 * k : 0));
            m.Warmth += (0.3 - m.Warmth) * 0.00005 * k;
            double vt = (1 - t.Tired) * 0.6 + (1 - t.Hunger) * 0.25 + (1 - t.Cold) * 0.15;
            m.Vigor += (vt - m.Vigor) * 0.01;
            m.Focus = Math.Min(1, m.Focus + 0.002);
            foreach (var key in m.Seen.Keys.ToList()) { double v = m.Seen[key] * (1 - 0.0005 * k); if (v < 0.05) m.Seen.Remove(key); else m.Seen[key] = v; }
            // zestresowany jest plochliwy
            if (m.Stress > 0.75 && p.Free && !p.Sleeping && rnd.Next(240) == 0) { p.Startle(-p.Facing); EmoteBubble.Show(p, "sweat"); }
        }

        bool PropWarmNear(IPet p)
        {
            foreach (var o in Prop.All) if (!o.IsDisposed && (o.Kind == "ognisko" || o.Kind == "kocyk") && Math.Abs(o.CX - p.CX) < 80) return true;
            return false;
        }

        public static string BodyWord(double v, string low, string mid, string high) { return v < 0.33 ? low : v < 0.66 ? mid : high; }
    }
}
