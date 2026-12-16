// "Dusza" 5/9: sny, dziennik i listy.
// Projekt: projekt-dusza.md, rozdzialy 6.2, 6.4, 6.5.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Owieczka
{
    // koperta z listem: lezy na ziemi, klikniecie otwiera kartke
    class Envelope : Prop
    {
        public static readonly List<Envelope> Open = new List<Envelope>();
        readonly Note2 note; readonly string from;
        public Envelope(Note2 note, string from, int cx, int k) : base("list", cx, 14, 10, k)
        {
            this.note = note; this.from = from;
            Open.Add(this);
            FormClosed += (s, e) => Open.Remove(this);
        }
        public override int State { get { return 0; } set { } }
        public override bool Persist { get { return false; } }
        public override bool Unique { get { return false; } }
        protected override void Render(Graphics g)
        {
            if (Przedmioty.DrawAt(g, "koperta", LW / 2f, LH, LW / 200f)) return;      // rysunkowa koperta z pieczecia
            F(g, Color.FromArgb(40, 36, 50), 0, 1, 14, 9);
            F(g, Color.FromArgb(250, 246, 232), 1, 2, 12, 7);
            using (var pen = new Pen(Color.FromArgb(170, 150, 120), 1)) { g.DrawLine(pen, 1, 2, 7, 6); g.DrawLine(pen, 13, 2, 7, 6); }
            F(g, Color.FromArgb(215, 50, 60), 6, 5, 2, 2);
        }
        protected override void Used()
        {
            note.Read = true;
            LetterForm.ShowLetter(from, note);
            Dzwieki.Play("papier");
            Close();
        }
    }

    class LetterForm : Form
    {
        public static void ShowLetter(string from, Note2 n)
        {
            var f = new LetterForm(from, n);
            f.Show();
        }
        LetterForm(string from, Note2 n)
        {
            Text = "List od: " + from; StartPosition = FormStartPosition.CenterScreen; FormBorderStyle = FormBorderStyle.FixedToolWindow;
            ClientSize = new Size(400, 300); BackColor = Color.FromArgb(214, 196, 160); TopMost = true; DoubleBuffered = true;
            text = n.Text + "\r\n\r\n" + n.When.ToString("d MMMM, HH:mm");
            paper = Przedmioty.Has("kartka");
            if (!paper)
            {
                BackColor = Color.FromArgb(250, 246, 232); ClientSize = new Size(380, 230);
                var l = new Label { Text = text, Font = new Font("Segoe UI", 11f), ForeColor = Color.FromArgb(60, 50, 40), Dock = DockStyle.Fill, Padding = new Padding(22) };
                Controls.Add(l);
            }
        }
        readonly string text; readonly bool paper;
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!paper) return;
            var g = e.Graphics; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var r = new RectangleF(10, 8, ClientSize.Width - 20, ClientSize.Height - 16);
            Przedmioty.Draw(g, "kartka", r);                                   // kartka listu
            Przedmioty.Draw(g, "koperta", new RectangleF(ClientSize.Width - 92, ClientSize.Height - 66, 72, 45), 200);   // koperta w rogu kartki
            using (var f = new Font("Segoe UI", 11f))
            using (var b = new SolidBrush(Color.FromArgb(60, 50, 40)))
                g.DrawString(text, f, b, new RectangleF(r.X + 26, r.Y + 24, r.Width - 52, r.Height - 70));
        }
    }

    partial class Life
    {
        class DreamNoun { public string Nom, Acc; public int G; }
        static DreamNoun DN(string nom, string acc, int g) { return new DreamNoun { Nom = nom, Acc = acc, G = g }; }

        DreamNoun NounOf(Mind m, Episode ep)
        {
            switch (ep.Type)
            {
                case "jablko": case "jablonka": case "jablko_z_nieba": case "dzielenie": return DN("wielkie jabłko", "wielkie jabłko", 3);
                case "ptak": case "ptak_sploszony": case "ptak_nasionko": return DN("ptak", "ptaka", 1);
                case "choinka": case "choinka_gotowa": case "choinka_ty": return DN("choinka", "choinkę", 2);
                case "ognisko": case "drewno": case "ogien_ty": return DN("ognisko", "ognisko", 3);
                case "snieg": return DN("śnieg", "śnieg", 1);
                case "pilka": case "pilka_cios": return DN("piłka", "piłkę", 2);
                case "domek_krok": case "domek_gotowy": case "domek_ty": return DN("domek", "domek", 1);
                case "kocyk": case "kocyk_grzanie": case "szycie": return DN("kocyk", "kocyk", 1);
                case "kapiel": return DN("balia", "balię", 2);
                case "muzyka": case "ulubiony_utwor": case "kolysanka": return DN("muzyka", "muzykę", 2);
                case "fajerwerki": return DN("spadająca gwiazda", "spadającą gwiazdę", 2);
                case "kret": return DN("kret", "kreta", 1);
                case "roslina": case "sadzenie": case "drzewo": case "podlanie": return DN("drzewo", "drzewo", 3);
                case "znalezisko": return DN("skarb", "skarb", 1);
                case "glaskanie": case "drapanie": case "pochwala": case "prosba_ok": return DN("Twoja ręka", "Twoją rękę", 2);
            }
            string o = ep.Who == m.T.Name ? ep.Whom : ep.Who;
            if (!string.IsNullOrEmpty(o) && o != "Ty") return DN(o, NameCase(o, 3), GenderOf(o));
            return null;
        }

        static readonly string[][] dreamVerbs =
        {
            new[] { "niósł", "niosła", "niosło" }, new[] { "gonił", "goniła", "goniło" }, new[] { "chował", "chowała", "chowało" },
            new[] { "ogrzewał", "ogrzewała", "ogrzewało" }, new[] { "tulił", "tuliła", "tuliło" }, new[] { "wołał", "wołała", "wołało" }, new[] { "malował", "malowała", "malowało" },
            new[] { "łapał", "łapała", "łapało" }, new[] { "huśtał", "huśtała", "huśtało" }, new[] { "łaskotał", "łaskotała", "łaskotało" }, new[] { "budował", "budowała", "budowało" },
            new[] { "szukał", "szukała", "szukało" }, new[] { "karmił", "karmiła", "karmiło" }, new[] { "czesał", "czesała", "czesało" }, new[] { "ozdabiał", "ozdabiała", "ozdabiało" },
            new[] { "podrzucał", "podrzucała", "podrzucało" }, new[] { "głaskał", "głaskała", "głaskało" }, new[] { "zapraszał na herbatkę", "zapraszała na herbatkę", "zapraszało na herbatkę" }
        };
        static readonly string[] dreamTails = { "", "", "", ", a wszystko było z waty", ", a ekran nie miał końca", ", a ja umia[łem|łam] latać", ", i nikt się nie dziwił",
            ", a niebo pachniało jabłkami", ", a wszystko świeciło jak lampki", ", a trawa była miękka jak kocyk", ", i trwało to całą noc", ", a w tle grała muzyka",
            ", a gwiazdy mrugały do mnie", ", a ja się śmia[łem|łam] na cały głos", ", i było mi bardzo ciepło", ", a chmury wyglądały jak owieczki", ", a wszystko było w kolorze tęczy" };

        // dobre sny jako gotowe scenki: wedlug wartosci zwierzaka, jego marzenia, gatunku i przyjaciela ({kto}, {z_kim}, {komu}).
        // Zdania pasuja po "Śniło mi się, że ...", "Mia[łem|łam] sen: ..." i "We śnie ...". Drugi element: ikona w dymku snu.
        static readonly Dictionary<string, string[][]> SnyWartosci = new Dictionary<string, string[][]>
        {
            { "przyjaźń", new[] { S("wszyscy siedzieliśmy razem na jednym kocyku i nikomu nie było zimno", "hug"), S("trzymaliśmy się za łapki i tańczyliśmy w kółeczku", "note"),
                S("każdy przyniósł coś dobrego i dzieliliśmy się wszystkim po równo", "gift"), S("razem zbudowaliśmy most z patyków nad całym ekranem", "stick"),
                S("wszyscy pamiętali moje imię i wołali je radośnie", "heart"), S("szeptaliśmy sobie sekrety pod stołem aż do rana", "dots") } },
            { "wolność", new[] { S("bieg[łem|łam] przez łąkę bez końca i nikt mnie nie zatrzymywał", "star"), S("ekran się otworzył i wyszed[łem|łam] prosto do lasu", "seed"),
                S("pływa[łem|łam] po niebie jak chmurka", "moon"), S("wszystkie okna stały otworem, a wiatr pachniał wakacjami", "star"),
                S("mog[łem|łam] pójść, gdzie tylko chcia[łem|łam], i każda droga była dobra", "goal"), S("skaka[łem|łam] po dachach, a każdy skok był lekki jak piórko", "star") } },
            { "spokój", new[] { S("leża[łem|łam] w ciepłym słońcu i słucha[łem|łam], jak rośnie trawa", "zzz"), S("padał cichy śnieg, a ja patrzy[łem|łam] na niego przez okno domku", "snow"),
                S("woda w balii była ciepła i pachniała rumiankiem", "zzz"), S("cały świat oddychał powoli razem ze mną", "moon"),
                S("ognisko trzaskało cichutko, a ktoś nucił kołysankę", "note"), S("nic nie musia[łem|łam] robić i to było najpiękniejsze", "zzz") } },
            { "zabawa", new[] { S("piłka sama odbijała się do mnie i nigdy nie uciekała", "ball"), S("zjeżdża[łem|łam] po tęczy jak po zjeżdżalni", "star"),
                S("bawiliśmy się w chowanego, a ja zna[łem|łam] wszystkie kryjówki", "goal"), S("bączek kręcił się tak długo, że zaczął grać melodię", "note"),
                S("cały ekran był jednym wielkim placem zabaw", "ball"), S("skaka[łem|łam] po poduszkach kanapy aż pod sam sufit", "star") } },
            { "jedzenie", new[] { S("stół sam się nakrywał, a miseczki same się napełniały", "apple"), S("jabłka rosły na każdym drzewie, nawet na choince", "apple"),
                S("z nieba spadały ciasteczka zamiast śniegu", "snow"), S("znalaz[łem|łam] skrzynię pełną borówek", "seed"),
                S("na każdej chmurce leżało coś pysznego", "apple"), S("jabłko było tak wielkie, że jedliśmy je całą gromadką przez tydzień", "apple") } },
            { "porządek", new[] { S("wszystkie zabawki same wskakiwały do skrzyni i układały się kolorami", "gift"), S("każdy kamyk miał swoje miejsce i wszystkie lśniły", "stone"),
                S("posprząta[łem|łam] cały ekran, a on zaczął błyszczeć", "star"), S("w skrzyni było tyle przegródek, że zmieścił się w niej cały świat", "gift"),
                S("ułoży[łem|łam] patyki w równiutki płotek wokół domku", "stick"), S("kocyki same się składały w kostkę", "dots") } },
            { "odwaga", new[] { S("obroni[łem|łam] wszystkich przed wielką burzą", "star"), S("wspią[łem|łam] się na najwyższe drzewo i pomacha[łem|łam] całemu światu", "goal"),
                S("poszed[łem|łam] sam[|a] w ciemność i znalaz[łem|łam] tam lampkę", "star"), S("przegoni[łem|łam] cień spod stołu jednym tupnięciem", "goal"),
                S("dostał[em|am] medal za odwagę od samego kreta handlarza", "gem"), S("przeprowadzi[łem|łam] maluchy przez rwący strumyk", "heart") } },
            { "dom", new[] { S("domek miał w środku kominek i miękkie poduszki", "heart"), S("w oknie domku paliło się światło i ktoś na mnie czekał", "moon"),
                S("cała rodzina spała w jednym łóżku piętrowym", "zzz"), S("dach domku był z czekolady, ale nikt go nie zjadał", "heart"),
                S("wróci[łem|łam] do domku, a tam pachniało ciepłym mlekiem", "heart"), S("za oknem padał deszcz, a w domku było cieplutko", "zzz") } },
            { "ciekawość świata", new[] { S("znalaz[łem|łam] drzwi za ekranem, a za nimi zupełnie nowy świat", "spiral"), S("odkopa[łem|łam] skarb, który świecił jak gwiazda", "gem"),
                S("kret pokazał mi podziemne miasto pełne korytarzy", "stone"), S("czyta[łem|łam] mapę, na której był narysowany cały świat", "goal"),
                S("ptak zabrał mnie na wycieczkę nad morze", "star"), S("w kropli rosy widzia[łem|łam] maleńki ogród", "seed") } },
            { "sprawiedliwość", new[] { S("każdy dostał tyle samo jabłek i wszyscy byli zadowoleni", "apple"), S("pogodzi[łem|łam] dwóch przyjaciół i znowu się przytulili", "hug"),
                S("ten, kto był smutny, dostał najwięcej uścisków", "hug"), S("wszystkie kłótnie zamieniły się w śmiech", "note"),
                S("oddałem zgubiony kamyk i dostałem za to uśmiech".Replace("oddałem", "odda[łem|łam]").Replace("dostałem", "dosta[łem|łam]"), "stone"), S("każdy mógł powiedzieć, co myśli, i wszyscy słuchali", "dots") } },
        };
        static readonly Dictionary<string, string[][]> SnyMarzen = new Dictionary<string, string[][]>
        {
            { "fajerwerki", new[] { S("niebo rozkwitło kolorowymi fajerwerkami, które w ogóle nie hukały", "star"), S("sam[|a] puszcza[łem|łam] fajerwerki w kształcie serduszek", "heart"), S("spadające gwiazdy lądowały mi prosto w łapki", "star") } },
            { "drzewo", new[] { S("mia[łem|łam] własną jabłonkę, a jabłka były złote", "apple"), S("pod moim drzewem była huśtawka i cień na upały", "seed"), S("moje drzewko urosło w jedną noc aż do księżyca", "seed") } },
            { "ptak", new[] { S("ptaszek usiadł mi na głowie i zaśpiewał dla mnie piosenkę", "note"), S("ptaki nauczyły mnie latać", "star"), S("razem z ptaszkiem budowaliśmy gniazdo z wełny", "heart") } },
            { "domek", new[] { S("zamieszka[łem|łam] w gotowym domku z kominem i okienkiem", "heart"), S("domek miał tyle pokoi, że każdy miał swój", "heart"), S("w moim domku zawsze było ciepło i jasno", "zzz") } },
            { "choinka", new[] { S("choinka świeciła tysiącem lampek i sama śpiewała kolędy", "star"), S("pod choinką czekał prezent z moim imieniem", "gift"), S("ubieraliśmy choinkę wszyscy razem i żadna bombka się nie stłukła", "star") } },
            { "snieg", new[] { S("spadł śnieg i ulepiliśmy największego bałwana na świecie", "snow"), S("płatki śniegu smakowały jak wata cukrowa", "snow"), S("zjeżdża[łem|łam] na saneczkach przez cały ekran", "snow") } },
            { "przyjaciel", new[] { S("mia[łem|łam] prawdziwego przyjaciela, który zawsze na mnie czekał", "heart"), S("ktoś powiedział mi, że jestem jego najlepsz[ym przyjacielem|ą przyjaciółką]", "heart"), S("nie by[łem|łam] już sam[|a], nigdy", "hug") } },
            { "sztuczka", new[] { S("zrobi[łem|łam] najtrudniejszą sztuczkę i wszyscy bili brawo", "star"), S("nauczy[łem|łam] się chodzić na przednich łapkach", "goal"), S("dosta[łem|łam] złoty puchar za najpiękniejszą sztuczkę", "gem") } },
        };
        static readonly Dictionary<string, string[][]> SnyGatunku = new Dictionary<string, string[][]>
        {
            { "bela", new[] { S("pas[łem|łam] się na łące, na której rosły same czterolistne koniczynki", "seed"), S("moja wełna była miękka jak chmurka i wszyscy chcieli się w nią wtulić", "hug"), S("zrobiłam na drutach szalik tak długi, że owinął cały świat".Replace("zrobiłam", "zrobi[łem|łam]"), "heart"), S("liczyłam owieczki, a one liczyły mnie".Replace("liczyłam", "liczy[łem|łam]"), "zzz") } },
            { "mruczek", new[] { S("kłębek włóczki był wielki jak kanapa", "ball"), S("wygrzewa[łem|łam] się na parapecie w nieskończonym słońcu", "zzz"), S("kocimiętka rosła wszędzie, gdzie stąpnę[łem|łam]", "seed"), S("goni[łem|łam] kursor i wreszcie go złapa[łem|łam]", "star") } },
            { "rudka", new[] { S("odkopa[łem|łam] skarb pełen błyszczących kamyków", "gem"), S("tańczy[łem|łam] w krzakach borówek, a one dzwoniły jak dzwoneczki", "note"), S("mój ogon był tak puszysty, że można było na nim spać", "zzz"), S("strzeli[łem|łam] najpiękniejszego gola w historii", "ball") } },
            { "tuptus", new[] { S("znalaz[łem|łam] grzybka, który był wielki jak parasol", "seed"), S("zwinię[ty|ta] w kulkę turla[łem|łam] się po miękkiej trawie", "zzz"), S("w nocy wszystkie gwiazdy świeciły tylko dla mnie", "star"), S("moje kolce zamieniły się w kwiatki", "heart") } },
        };
        static readonly string[][] SnyPrzyjaciela =
        {
            S("{kto} i ja lecieliśmy na jednym latawcu", "star"), S("bawi[łem|łam] się z {z_kim} w berka aż do zachodu słońca", "ball"),
            S("{kto} zrobi<ł|ła> dla mnie koronę z liści", "heart"), S("dzieli[łem|łam] się z {z_kim} ostatnim jabłkiem i byliśmy bardzo szczęśliwi", "apple"),
            S("{kto} trzyma<ł|ła> mnie za łapkę, kiedy przechodziliśmy przez most", "hug"), S("opowiada[łem|łam] {komu} bajkę, a ona się spełniała", "moon"),
        };
        static string[] S(string tekst, string ikona) { return new[] { tekst, ikona }; }

        // dobry sen ze scenki: marzenie, wartosci, gatunek albo przyjaciel; null = nie ma pasujacej scenki
        string[] DobrySen(IPet p, Mind m, List<Episode> pool, out string kto)
        {
            kto = null;
            var opcje = new List<string[]>();
            string[][] l;
            if (m.Dream != "" && SnyMarzen.TryGetValue(m.Dream, out l)) opcje.AddRange(l);
            foreach (var v in m.Values) if (SnyWartosci.TryGetValue(v, out l)) opcje.AddRange(l);
            string sp = Atlas.Species(p);
            if (sp != null && SnyGatunku.TryGetValue(sp, out l)) opcje.AddRange(l);
            var przyj = pool.Select(x => x.Who == m.T.Name ? x.Whom : x.Who).FirstOrDefault(n => !string.IsNullOrEmpty(n) && n != "Ty" && n != m.T.Name);
            if (przyj != null) { kto = przyj; opcje.AddRange(SnyPrzyjaciela); }
            var ostatnie = m.Dreams.Skip(Math.Max(0, m.Dreams.Count - 5)).Select(d => d.Text).ToList();
            string k0 = kto;
            var wolne = opcje.Where(o => !ostatnie.Any(t => t.Contains(Resolve(m, o[0], k0)))).ToList();
            if (wolne.Count == 0) wolne = opcje;
            if (wolne.Count == 0) return null;
            var w = wolne[rnd.Next(wolne.Count)];
            if (!w[0].Contains("{")) kto = null;
            return w;
        }

        // koszmary wedlug strachu; zdania pasuja po "Śniło mi się, że ...", "zły sen, w którym ..." i "We śnie ..."
        static readonly Dictionary<string, string[]> Koszmary = new Dictionary<string, string[]>
        {
            { "huk", new[] {
                "wielki huk gonił mnie po całym ekranie",
                "każdy mój krok grzmiał jak bęben",
                "fajerwerki wybuchały tuż nad moją głową i nie chciały przestać",
                "ktoś trzasnął drzwiami tak mocno, że ekran pękł na pół",
                "burza zamieszkała w mojej skrzyni i grzmiała przy każdym otwarciu",
                "piłka odbijała się z hukiem coraz szybciej i coraz głośniej",
                "wszystkie dzwonki świata zadzwoniły naraz",
                "zatyka[łem|łam] uszy łapkami, a huk i tak był w środku",
                "pękł balonik, potem drugi, a potem wszystkie po kolei",
                "chcia[łem|łam] coś powiedzieć, a zamiast słów wychodził grzmot" } },
            { "wysokość", new[] {
                "spada[łem|łam] z bardzo wysoka",
                "drabinka do łóżka rosła i rosła, a ja nie mog[łem|łam] z niej zejść",
                "sta[łem|łam] na samej górze okna i nie było jak wrócić na dół",
                "ktoś podniósł mnie bardzo wysoko i zapomniał odstawić",
                "podłoga zniknęła, a ja wisia[łem|łam] na jednej łapce",
                "zas[nąłem|nęłam] na górnym piętrze łóżka, a ono wyrosło aż do chmur",
                "wiatr porwał mnie jak listek i niósł nad dachami",
                "wdrapa[łem|łam] się na choinkę, a ona nie miała końca",
                "krawędź ekranu kruszyła się pod moimi łapkami",
                "skaka[łem|łam] z chmurki na chmurkę i jedna się rozpłynęła" } },
            { "samotność", new[] {
                "wszyscy gdzieś zniknęli",
                "woła[łem|łam] przyjaciół, ale odpowiadało tylko echo",
                "ekran był ogromny i zupełnie pusty",
                "wszyscy poszli spać do domku, a drzwi zamknęły się przede mną",
                "szuka[łem|łam] Cię za każdym oknem, ale Ciebie nigdzie nie było",
                "inni bawili się po drugiej stronie szyby i mnie nie słyszeli",
                "obudzi[łem|łam] się, a moje miejsce przy ognisku zajął cień",
                "przyjaciele mnie nie poznawali i mijali mnie bez słowa",
                "kursor odpłynął daleko i już nie wrócił",
                "w skrzyni został tylko mój kamyk, a wszystkiego innego nie było" } },
            { "kąpiel", new[] {
                "balia rosła i rosła",
                "piana urosła aż pod sufit i nie było jak z niej wyjść",
                "gumowa kaczuszka była większa ode mnie i ciągle kwakała",
                "deszcz padał tylko nade mną, gdziekolwiek posz[edłem|łam]",
                "miska z wodą wylała się i zalała cały ekran",
                "moje futerko nie chciało wyschnąć przez cały dzień",
                "bąbelki porwały mnie i unosiły coraz wyżej",
                "zamiast śniegu z nieba padały krople wody",
                "chcia[łem|łam] uciec z balii, a ona miała coraz wyższe brzegi",
                "kałuża była tak głęboka, że nie widzia[łem|łam] dna" } },
            { "ciemność", new[] {
                "zgasły wszystkie lampki",
                "ekran zrobił się czarny i nie mog[łem|łam] znaleźć drogi",
                "noc trwała i trwała, a słońce nie chciało wstać",
                "w domku zgasło światło i coś szeleściło w kącie",
                "moje oczy świeciły w ciemności, ale nic nie widzia[łem|łam]",
                "ognisko zgasło, a dym zasłonił wszystkie gwiazdy",
                "cień pod stołem rósł i podchodził coraz bliżej",
                "księżyc schował się za chmurą i już nie wyszedł",
                "skrzynia była w środku głęboka i ciemna jak studnia",
                "ktoś zdmuchnął świeczkę na stole i zrobiło się zupełnie ciemno" } },
        };

        // inny niz ostatnie trzy sny zwierzaka
        string Koszmar(Mind m, string strach)
        {
            string[] lista;
            if (!Koszmary.TryGetValue(strach, out lista)) lista = Koszmary["ciemność"];
            var ostatnie = m.Dreams.Skip(Math.Max(0, m.Dreams.Count - 3)).Select(d => d.Text).ToList();
            var wolne = lista.Where(k => !ostatnie.Any(o => o.Contains(Resolve(m, k, null)))).ToList();
            if (wolne.Count == 0) wolne = lista.ToList();
            return wolne[rnd.Next(wolne.Count)];
        }

        string snyKto;
        bool DobrySenScenka(IPet p, Mind m, List<Episode> pool)
        {
            string kto; var w = DobrySen(p, m, pool, out kto);
            if (w == null) return false;
            m.LastDream = w[0]; snyKto = kto;
            m.DreamIcons = new[] { w[1], "star" };
            return true;
        }

        void MakeDream(IPet p, Mind m, List<Episode> today)
        {
            snyKto = null;
            m.LastDream = ""; m.DreamBad = false; m.DreamIcons = new string[0];
            var pool = today.OrderByDescending(x => x.Importance).Take(5).ToList();
            if (pool.Count < 2) pool.AddRange(m.Epi.Where(x => PublicEpisode(x) && !x.Misty && x.Type != "wniosek").OrderByDescending(x => Strength(x)).Take(3));
            bool bad = m.Stress > 0.6 || today.Any(x => x.Emotion == EFear && x.EmoStr > 0.6) && rnd.Next(2) == 0;
            if (bad && m.Fears.Count > 0)
            {
                string f = m.Fears[rnd.Next(m.Fears.Count)];
                m.DreamBad = true;
                m.LastDream = Koszmar(m, f);
                m.DreamIcons = new[] { "moon", "!" };
                m.Stress = Math.Min(1, m.Stress + 0.05);
            }
            else if (rnd.Next(100) < 65 && DobrySenScenka(p, m, pool)) { }       // scenka z marzenia, wartosci, gatunku albo z przyjacielem
            else
            {
                DreamNoun a = null, b = null; Episode ea = null, eb = null;
                foreach (var ep in pool.OrderBy(x => rnd.Next()))
                {
                    var n = NounOf(m, ep); if (n == null) continue;
                    if (a == null) { a = n; ea = ep; } else if (n.Nom != a.Nom) { b = n; eb = ep; break; }
                }
                if (a == null || b == null) { if (!DobrySenScenka(p, m, pool)) return; }
                else {
                var v = dreamVerbs[rnd.Next(dreamVerbs.Length)];
                m.LastDream = a.Nom + " " + v[Math.Max(0, a.G - 1)] + " " + b.Acc + dreamTails[rnd.Next(dreamTails.Length)];
                m.DreamIcons = new[] { TypeInfo(ea.Type).Icon, TypeInfo(eb.Type).Icon };
                }
            }
            m.LastDream = Resolve(m, m.LastDream, snyKto);
            m.Dreams.Add(new Note2 { When = SoulNow, Text = (m.DreamBad ? "Zły sen: " + m.LastDream : Cap(m.LastDream)) + "." });
            m.DreamShowAt = Environment.TickCount + 3000;
            Social.Log("dusza: SEN " + m.T.Name + (m.DreamBad ? " (zly)" : "") + ": " + m.LastDream);
        }

        void DreamTick(IPet p, Mind m, int now)
        {
            if (!m.Consolidated || m.DreamIcons.Length == 0 || now - m.DreamShowAt < 0) return;
            m.DreamShowAt = now + 22000 + rnd.Next(10000);
            DreamBubble.Show(p, m.DreamIcons);
        }

        public static string Cap(string s) { return string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1); }

        // ------------------------------------------------- dziennik: kilka zdan o dniu, z wlasnej perspektywy
        void WriteDiary(IPet p, Mind m, List<Episode> today)
        {
            DateTime day = SoulNow.Date;
            if (m.Diary.Any(d => d.When.Date == day) || today.Count < 3) return;
            int st = Stage(m);
            var pick = today.OrderByDescending(x => x.Importance * (0.6 + x.EmoStr)).Take(st <= 2 ? 2 : st == 3 ? 3 : 5).OrderBy(x => x.When).ToList();
            var parts = new List<string>();
            foreach (var ep in pick)
            {
                string fr = PhraseOf(m, ep);
                if (ep.Source == "widz") fr = "widzia[łem|łam], jak " + fr;
                else if (ep.Source.StartsWith("slysz")) fr = "podobno " + fr;
                if (st >= 4 && ep.Emotion == ESad || st >= 4 && ep.Emotion == EAnger) fr += " i było mi z tym źle";
                else if (st >= 3 && ep.Emotion == EPain) fr += ", bardzo bolało";
                else if (st >= 4 && ep.Emotion == EPride) fr += ", jestem z siebie dumn[y|a]";
                string sent = Cap(Resolve(m, fr, null)) + ".";
                if (!parts.Contains(sent)) parts.Add(sent);
            }
            double v = m.T.Happy;
            if (st >= 3 && m.Suffer > 0.5) parts.Add(st >= 4 ? "Było mi dziś bardzo ciężko i nie umiem tego lepiej napisać." : "Było mi ciężko.");
            else if (st >= 3) parts.Add(v > 0.65 ? "To był dobry dzień." : v < 0.35 ? "Jutro będzie lepiej." : "Zwykły dzień.");
            m.Diary.Add(new Note2 { When = SoulNow, Text = string.Join(" ", parts.ToArray()) });
            if (p.Alive && p.Free && !p.Sleeping) p.Play("write");
            Social.Log("dusza: DZIENNIK " + m.T.Name + ": " + m.Diary[m.Diary.Count - 1].Text);
        }

        // ------------------------------------------------- listy: gdy program dzialal, a Ciebie dlugo nie bylo
        // Waznosc bez premii za powtorzenia (czeste kopanie nie wygrywa samym licznikiem) plus premia za rzadkosc,
        // losowanie sposrod 3 najlepszych, inny temat niz poprzedni list, najwyzej 2 listy na jedna nieobecnosc, kazdy o czym innym.
        public static int LetterAwayMin = 45;
        const int LettersPerAway = 2;
        int letterAway = -1, lettersThisAway;
        readonly HashSet<string> letterTypesThisAway = new HashSet<string>();
        static readonly HashSet<string> ZwykleZnaleziska = new HashSet<string> { "patyk", "kamień", "moneta", "nasiono", "wełna", "" };

        static double LetterBase(Episode x) { return x.Importance - 0.03 * x.Repeats; }

        // kandydaci na temat listu, najlepszy pierwszy (po jednym na rodzaj zdarzenia)
        List<KeyValuePair<Episode, double>> LetterCandidates(Mind m, DateTime since, ICollection<string> skip)
        {
            var day = SoulNow.AddHours(-24);
            bool firstFind = m.Auto.Any(a => a.Type == "znalezisko" && a.Extra == "pierwszy raz" && a.When >= since);
            var res = new List<KeyValuePair<Episode, double>>();
            foreach (var x in m.Epi.Concat(m.Work))
            {
                if (!PublicEpisode(x) || x.Misty || x.When < since || x.Who == "Ty") continue;
                if (x.Type == "wniosek" || x.Type == "ty_znikasz" || x.Type == "odejscie" || x.Type == m.LastLetterType || skip.Contains(x.Type)) continue;
                var ti = TypeInfo(x.Type);
                if (ti != null && ti.Has('U')) continue;
                if (x.Type == "znalezisko" && ZwykleZnaleziska.Contains(x.Extra ?? "") && !firstFind) continue;     // patyk czy kamien to nie nowina
                double b = LetterBase(x);
                if (b < 0.45) continue;
                int n = m.Epi.Where(y => y.Type == x.Type && y.When >= day).Sum(y => 1 + y.Repeats);
                double sc = b + 0.15 / Math.Max(1, n);                          // rzadkie zdarzenie liczy sie bardziej niz setne
                int i = res.FindIndex(kv => kv.Key.Type == x.Type);
                if (i < 0) res.Add(new KeyValuePair<Episode, double>(x, sc));
                else if (sc > res[i].Value) res[i] = new KeyValuePair<Episode, double>(x, sc);
            }
            return res.OrderByDescending(kv => kv.Value).ToList();
        }

        Episode PickLetter(List<KeyValuePair<Episode, double>> c)
        {
            var top = c.Take(3).ToList();
            double sum = top.Sum(kv => kv.Value), r = rnd.NextDouble() * sum;
            foreach (var kv in top) { r -= kv.Value; if (r <= 0) return kv.Key; }
            return top[top.Count - 1].Key;
        }

        static string Pick(Random r, params string[] a) { return a[r.Next(a.Length)]; }

        // tesknota za Toba: tym czesciej i mocniej, im dluzej Cie nie bylo i im bardziej zwierzak jest z Toba zwiazany
        string Longing(Mind m, double awayMin)
        {
            double bond = (m.Warmth + m.Trust) / 2;                  // 0..1
            double chance = 0.25 + bond * 0.6 + (awayMin >= 240 ? 0.2 : awayMin >= 90 ? 0.1 : 0);
            if (rnd.NextDouble() >= chance) return null;
            if (bond < 0.35) return Pick(rnd, "Ciekawe, gdzie jesteś.", "Zastanawia[łem|łam] się, kiedy wrócisz.");
            if (awayMin >= 240)
                return bond >= 0.7
                    ? Pick(rnd, "Bardzo długo Cię nie było i bardzo za Tobą tęskni[łem|łam].", "Liczy[łem|łam] godziny do Twojego powrotu.", "Tak długo Cię nie było, że aż zasypia[łem|łam] przy ekranie, czekając na Ciebie.")
                    : Pick(rnd, "Długo Cię nie było. Brakowało mi Ciebie.", "Bez Ciebie było jakoś pusto.");
            if (awayMin >= 90)
                return bond >= 0.7
                    ? Pick(rnd, "Długo Cię nie było. Co chwilę wygląda[łem|łam], czy już wracasz.", "Bez Ciebie dzień strasznie się dłużył.", "Tęskni[łem|łam] za Tobą przez cały ten czas.")
                    : Pick(rnd, "Trochę długo Cię nie było.", "Brakowało mi Ciebie.");
            return bond >= 0.7
                ? Pick(rnd, "Ledwo Cię nie było, a już mi Ciebie brakuje.", "Co chwilę zerka[łem|łam], czy już jesteś.", "Już za Tobą tęsknię.")
                : Pick(rnd, "Trochę mi Ciebie brakowało.", "Zerka[łem|łam] czasem, czy już jesteś.");
        }

        string LetterText(Mind m, int st, Episode ep, List<Episode> more, double awayMin)
        {
            string p = PhraseOf(m, ep);
            string tesk = Longing(m, awayMin);
            if (st <= 2)
            {
                string young = Pick(rnd, "{P}!", "Hej! {P}!", "{P}! Naprawdę!", "{P}! Zobacz!").Replace("{P}", Cap(p));
                if (tesk != null) young += " " + ((m.Warmth + m.Trust) / 2 < 0.35 ? "Wracaj!" : awayMin >= 90 ? Pick(rnd, "Tęsknię! Wracaj!", "Długo Cię nie ma! Tęsknię!") : Pick(rnd, "Tęsknię!", "Wracaj!"));
                return young;
            }
            bool sad = (ep.Emotion == ESad || ep.Emotion == EAnger || ep.Emotion == EPain || ep.Emotion == EFear) && ep.EmoStr > 0.2;
            string body = sad
                ? Pick(rnd, "Kiedy Cię nie było, {p}.", "Nie było Cię, a {p}.", "Muszę Ci coś powiedzieć: {p}.")
                : Pick(rnd, "Kiedy Cię nie było, {p}.", "Muszę Ci coś powiedzieć: {p}.", "Nie uwierzysz, ale {p}.", "Mam nowinę: {p}.", "Pod Twoją nieobecność {p}.");
            body = body.Replace("{p}", p);
            var linki = new List<string> { "A jeszcze {p}.", "Poza tym {p}.", "I jeszcze {p}." };
            foreach (var e in more)
            {
                int i = rnd.Next(linki.Count);
                body += " " + linki[i].Replace("{p}", PhraseOf(m, e));
                linki.RemoveAt(i);
            }
            if (tesk != null) body += " " + tesk;
            bool happy = !sad && m.T.Happy > 0.5;
            if (tesk != null)            // po zdaniu o tesknocie zakonczenie bez powtorki "Tesknie."
                body += " " + (happy ? Pick(rnd, "Opowiem Ci wszystko, kiedy wrócisz.", "Pokażę Ci, jak wrócisz.", "Wracaj szybko!")
                                     : Pick(rnd, "Przytulisz mnie, jak wrócisz?", "Dobrze będzie, jak już wrócisz.", "Chcę Ci o tym opowiedzieć."));
            else body += " " + (happy
                ? Pick(rnd, "Opowiem Ci wszystko, kiedy wrócisz.", "Pokażę Ci, jak wrócisz.", "Wracaj szybko!", "Czekam na Ciebie.", "Szkoda, że Cię przy tym nie było.")
                : Pick(rnd, "Chcę Ci o tym opowiedzieć.", "Przytulisz mnie, jak wrócisz?", "Tęsknię.", "Dobrze będzie, jak już wrócisz."));
            return body;
        }

        // jeden list: temat i tresc dla zwierzaka (null, gdy nie ma o czym pisac)
        Note2 ComposeLetter(Mind m, int st, DateTime since, ICollection<string> skip, double awayMin, out Episode ep)
        {
            ep = null;
            var c = LetterCandidates(m, since, skip);
            if (c.Count == 0) return null;
            ep = PickLetter(c);
            var chosen = ep;
            var more = st >= 4 ? c.Where(kv => kv.Key != chosen && kv.Value >= 0.55).Select(kv => kv.Key).Take(2).ToList()
                     : st == 3 ? c.Where(kv => kv.Key != chosen && kv.Value >= 0.6).Select(kv => kv.Key).Take(1).ToList()
                     : new List<Episode>();
            more = more.OrderBy(x => x.When).ToList();
            return new Note2 { When = DateTime.Now, Text = Resolve(m, LetterText(m, st, ep, more, awayMin), null) + "\r\n\r\n— " + m.T.Name };
        }

        void LetterTick(List<IPet> all, int now)
        {
            if (now - soulAwaySince < LetterAwayMin * 60000 || !worldTimers.Due("letters", now, 30000) || Envelope.Open.Count >= 2) return;
            if (letterAway != soulAwaySince) { letterAway = soulAwaySince; lettersThisAway = 0; letterTypesThisAway.Clear(); }
            if (lettersThisAway >= LettersPerAway) return;
            DateTime since = SoulNow.AddMilliseconds(-(now - soulAwaySince) * SoulSpeed);
            // pisze ten, kto ma najciekawsza nowine; drugi list (jesli bedzie) od kogos innego i o czym innym
            IPet best = null; double bs = 0;
            foreach (var p in all)
            {
                var m = MindOf(p);
                if (Stage(m) < 2 || (DateTime.Now - m.LastLetter).TotalHours < 12) continue;
                var c = LetterCandidates(m, since, letterTypesThisAway);
                if (c.Count > 0 && c[0].Value > bs) { bs = c[0].Value; best = p; }
            }
            if (best == null) return;
            var bm = MindOf(best);
            Episode ep;
            var n = ComposeLetter(bm, Stage(bm), since, letterTypesThisAway, (now - soulAwaySince) / 60000.0, out ep);
            if (n == null) return;
            bm.LastLetter = DateTime.Now; bm.LastLetterType = ep.Type;
            letterTypesThisAway.Add(ep.Type); lettersThisAway++;
            bm.Letters.Add(n);
            var env = new Envelope(n, bm.T.Name, best.CX + best.Facing * best.BodyWidth, ScaleK);
            env.Start();
            Social.Log("dusza: LIST " + bm.T.Name + " (" + ep.Type + "): " + n.Text.Replace("\r\n", " "));
        }

        // test (--listy-test): po krotkim zyciu kazdy zwierzak "pisze" listy na roznych etapach, bez kopert; wynik w logu
        public void TestLetters(List<IPet> all, DateTime since)
        {
            foreach (var p in all)
            {
                var m = MindOf(p);
                string keep = m.LastLetterType;
                var c = LetterCandidates(m, since, new string[0]);
                Social.Log("LISTY-TEST " + m.T.Name + " kandydaci: " + string.Join(", ", c.Select(kv => kv.Key.Type + (kv.Key.Extra != "" ? "/" + kv.Key.Extra : "") + "=" + kv.Value.ToString("0.00") + " (r" + kv.Key.Repeats + ")").ToArray()));
                var all2 = m.Epi.Where(x => x.When >= since).GroupBy(x => x.Type).Select(g => g.Key + "x" + g.Sum(x => 1 + x.Repeats) + " max" + g.Max(x => x.Importance).ToString("0.00"));
                Social.Log("LISTY-TEST " + m.T.Name + " wszystkie wspomnienia: " + string.Join(", ", all2.ToArray()));
                double w0 = m.Warmth, t0 = m.Trust;
                foreach (double bond in new[] { 0.2, 0.5, 0.85 })
                    foreach (int away in new[] { 50, 120, 300 })
                        foreach (int st in new[] { 2, 4 })
                        {
                            m.Warmth = m.Trust = bond;
                            Episode ep;
                            var n = ComposeLetter(m, st, since, new string[0], away, out ep);
                            if (n == null) { Social.Log("LISTY-TEST " + m.T.Name + ": brak tematu"); continue; }
                            m.LastLetterType = ep.Type;
                            Social.Log("LISTY-TEST " + m.T.Name + " wiez " + bond + " nieobecnosc " + away + " min etap " + st + ": " + n.Text.Replace("\r\n", " "));
                        }
                m.Warmth = w0; m.Trust = t0;
                m.LastLetterType = keep;
            }
        }

        void ShowLetters(List<IPet> all)
        {
            foreach (var e in Envelope.Open) { var p = all.Where(q => q.Free).OrderBy(q => Math.Abs(q.CX - e.CX)).FirstOrDefault(); if (p != null) p.FaceTo(Math.Sign(e.CX - p.CX)); }
        }
    }
}
