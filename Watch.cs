// "Dusza" 10: ekran czlowieka (tytul okna i tresc strony), bol i cierpienie, wyrywanie sie z reki.
// Wszystko zostaje na tym komputerze. Do plikow trafia tylko TEMAT (np. "jedzenie") i licznik, nigdy tytul ani tresc.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;

namespace Owieczka
{
    partial class Life
    {
        // ------------------------------------------------- ekran czlowieka
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, System.Text.StringBuilder sb, int max);

        class Topic { public string Key, About; public string[] Words; }      // About: "o czym" (miejscownik)
        static readonly Topic[] topics =
        {
            new Topic { Key = "smutne", About = "smutnych sprawach", Words = new[] { "wojna", "wojny", "śmierć", "zmarł", "nie żyje", "wypadek", "tragedi", "katastrof", "pogrzeb", "żałob", "ofiar", "zginę", "zginą", "war ", "death", "died", "killed" } },
            new Topic { Key = "maszyny", About = "myślących maszynach", Words = new[] { "sztuczna inteligencja", "sztucznej inteligencji", "chatgpt", "claude", "gemini", " ai ", "llm", "openai", "anthropic", "świadomość maszyn", "chatbot" } },
            new Topic { Key = "zwierzeta", About = "zwierzętach", Words = new[] { "kot ", "koty", "kotek", "kotk", "kota ", "kotów", "pies", "psy", "szczeni", "zwierz", "jeż ", "jeże ", "jeży ", "jeżyk", "jeżow", "lis ", "lisy", "owca", "owce", "owiec", "weteryn", "schronisk", "cat ", "cats", "dog ", "dogs", "puppy", "kitten", "hedgehog", "sheep" } },
            new Topic { Key = "jedzenie", About = "jedzeniu", Words = new[] { "przepis na", "przepisy kulinar", "obiad", "kolacj", "śniadani", "ciasto", "ciasta", "pizza", "zupa", "jabłk", "szarlotk", "kuchni", "gotowani", "pieczeni", "restauracj", "recipe", "cooking", "dinner", "pyszne", "deser" } },
            new Topic { Key = "gry", About = "grach", Words = new[] { "steam", "gra ", "gry ", "gier", "gameplay", "minecraft", "terraria", "nintendo", "playstation", "xbox", "walkthrough", "speedrun", "rpg" } },
            new Topic { Key = "muzyka", About = "muzyce", Words = new[] { "spotify", "piosenk", "muzyk", "album", "koncert", "kolęd", "lyrics", "tekst piosenki", "playlist", "soundtrack" } },
            new Topic { Key = "filmy", About = "filmach", Words = new[] { "youtube", "netflix", "film", "serial", "odcinek", "zwiastun", "trailer", "hbo", "disney", "kino", "twitch" } },
            new Topic { Key = "zakupy", About = "zakupach", Words = new[] { "allegro", "amazon", "koszyk", "sklep", "promocj", "cena ", "ceny", "zamówieni", "olx", "wyprzedaż", "prezent ", "prezenty", "prezentu", "prezentów" } },
            new Topic { Key = "programowanie", About = "programowaniu", Words = new[] { "github", "stack overflow", "stackoverflow", "visual studio", "python", "javascript", "c#", ".cs ", "kod ", "kodu", "programowani", "debug", "commit", "pull request", "api " } },
            new Topic { Key = "poczta", About = "listach", Words = new[] { "gmail", "outlook", "poczta", "skrzynka", "inbox", "odebrane", "wiadomość od" } },
            new Topic { Key = "wiadomosci", About = "wiadomościach ze świata", Words = new[] { "wiadomości", "onet", "wp.pl", "interia", "tvn24", "news ", "newsy", "polityk", "wybory", "rząd ", "rządu", "rządow", "sejm", "gazeta" } },
            new Topic { Key = "nauka", About = "nauce", Words = new[] { "wikipedia", "nauk", "kosmos", "fizyk", "histori", "matematyk", "badani", "uniwersyt", "wykład", "kurs ", "lekcj", "słownik", "encykloped" } },
            new Topic { Key = "podroze", About = "podróżach", Words = new[] { "booking", "lot ", "loty", "lotnisk", "hotel", "wakacj", "podróż", "wyciecz", "mapy", "maps", "urlop", "nocleg", "bilet" } },
            new Topic { Key = "sport", About = "sporcie", Words = new[] { "mecz", "liga", "piłka nożna", "siatków", "skoki", "tenis", "bramk", "olimpi", "sport", "formuła 1", "f1 " } },
            new Topic { Key = "pogoda", About = "pogodzie", Words = new[] { "pogoda", "prognoza", "temperatur", "opady", "śnieg", "deszcz", "mróz", "weather" } },
            new Topic { Key = "zdrowie", About = "zdrowiu", Words = new[] { "lekarz", "zdrowi", "objaw", "choroba", "choroby", "przeziębi", "ból głowy", "apteka", "szpital", "dieta", "ćwiczeni" } },
            new Topic { Key = "swieta", About = "świętach", Words = new[] { "święta", "świąt", "choink", "wigili", "mikołaj", "boże narodzenie", "christmas", "sylwest", "nowy rok" } },
        };
        // okna, w ktore zwierzaki nie zagladaja wcale (ani tytul, ani tresc)
        static readonly string[] privateMarks = { "inprivate", "incognito", "prywatn", "private brows", "bank", "logowani", "zaloguj", "login", "sign in", "hasł", "password", "płatno", "payment", "paypal", "payu", "blik", "przelew", "przelewy24", "karta płatnicza", "pesel", "keepass", "bitwarden", "1password", "lastpass" };

        public static readonly Dictionary<string, int> UserTopics = new Dictionary<string, int>();     // temat -> ile razy widziany (zapisywane)
        string scrTopic="", windowKey="";
        bool pageBusy;
        sealed class Observation
        {
            public string Topic;
            public Activity Kind;
            public int At;
        }
        Observation pageResult;
        int scrTopicAt, scrSayAt = Environment.TickCount, pageAt;

        static string TopicAbout(string key) { foreach (var t in topics) if (t.Key == key) return t.About; return key; }

        static bool SensitivePage(string text)
        {
            string low=" "+text.ToLowerInvariant()+" ";
            foreach(var topic in topics)
                if ((topic.Key=="smutne" || topic.Key=="zdrowie") && topic.Words.Any(w=>low.Contains(w))) return true;
            return false;
        }

        static string FindTopic(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string low = " " + text.ToLowerInvariant() + " ";
            string best = ""; int bestN = 0;
            foreach (var t in topics)
            {
                int n = 0;
                foreach (var w in t.Words) { int i = 0; while ((i = low.IndexOf(w, i, StringComparison.Ordinal)) >= 0) { if (w[0] == ' ' || w[0] == '.' || i == 0 || !char.IsLetterOrDigit(low[i - 1])) n++; i += w.Length; if (n > 6) break; } }
                if (n > bestN) { bestN = n; best = t.Key; }
            }
            return best;
        }

        static string CleanTitle(string title)
        {
            // odcina nazwe programu z konca ("... - Google Chrome") i skraca do rozsadnej dlugosci
            string[] tails = { " - google chrome", " – google chrome", " - microsoft​ edge", " - microsoft edge", " — mozilla firefox", " - mozilla firefox", " - opera", " - brave", " - vivaldi", " - youtube", " - notepad", " – notatnik", " - notatnik", " - word", " - excel", " - visual studio code" };
            string t = title.Trim();
            bool cut = true;
            while (cut)
            {
                cut = false;
                foreach (var tail in tails)
                    if (t.ToLowerInvariant().EndsWith(tail)) { t = t.Substring(0, t.Length - tail.Length).Trim(); cut = true; }
            }
            int bar = t.IndexOf(" | "); if (bar > 12) t = t.Substring(0, bar);
            if (t.StartsWith("(")) { int e = t.IndexOf(") "); if (e > 0 && e < 8) t = t.Substring(e + 2); }       // "(3) Tytul"
            if (t.Length > 48) { int sp = t.LastIndexOf(' ', 46); t = t.Substring(0, sp > 20 ? sp : 46).TrimEnd(',', '.', ':', '-', ' ') + "…"; }
            return t;
        }

        // Wyłącznie identyfikator bieżącego okna i jego pełnego tytułu w RAM.
        static string WindowKey(IntPtr hwnd,uint pid,string title)
        {
            using (var h=System.Security.Cryptography.SHA256.Create())
                return hwnd.ToInt64()+"/"+pid+"/"+Convert.ToBase64String(h.ComputeHash(System.Text.Encoding.UTF8.GetBytes(title)));
        }
        static string GetTitle(IntPtr hwnd)
        {
            var s=new System.Text.StringBuilder(4096);
            int length=GetWindowText(hwnd,s,s.Capacity);
            return length<=0 || length>=s.Capacity-1 ? "" : s.ToString();
        }
        static bool StillCurrent(IntPtr hwnd,string key)
        {
            if (hwnd==IntPtr.Zero || hwnd!=GetForegroundWindow()) return false;
            uint pid; GetWindowThreadProcessId(hwnd,out pid);
            return WindowKey(hwnd,pid,GetTitle(hwnd))==key;
        }
        static Observation ClassifyWindow(string exe,string cat,string title,string page)
        {
            string low=title.ToLowerInvariant();
            if (privateMarks.Any(x=>low.Contains(x)) || ContainsAny(page.ToLowerInvariant(),"hasł","password","pesel","kod blik"))
                return new Observation { Topic="", Kind=Activity.Private, At=Environment.TickCount };
            string clean=CleanTitle(title);
            string topic=FindTopic(clean+" "+clean+" "+page);
            var kind=InferActivity(exe,cat,title,page,topic);
            if (kind==Activity.Private || kind==Activity.Meeting || kind==Activity.Sensitive ||
                kind==Activity.Difficult || SensitivePage(title+" "+page)) topic="";
            return new Observation { Topic=topic, Kind=kind, At=Environment.TickCount };
        }
        bool AcceptResult(int epoch,string key)
        {
            return WatchApps && SoulOn && epoch==pageEpoch && key==windowKey && key!="";
        }
        // okno prywatne rozpoznane po nazwie dostepnosci okna albo po przycisku trybu prywatnego na pasku przegladarki
        static readonly string[] privateNames = { "Incognito", "Tryb incognito", "InPrivate", "Przeglądanie InPrivate", "Okno prywatne", "Private", "Private window", "Prywatne", "Gość", "Guest" };
        static bool OknoPrywatne(AutomationElement root)
        {
            string n = (root.Current.Name ?? "").ToLowerInvariant();
            if (privateMarks.Take(4).Any(x => n.Contains(x))) return true;
            var conds = privateNames.Select(x => (Condition)new PropertyCondition(AutomationElement.NameProperty, x)).ToArray();
            return root.FindFirst(TreeScope.Descendants, new OrCondition(conds)) != null;
        }

        void ReadPage(IntPtr hwnd,string key,string title,string exe,string cat)
        {
            int epoch;
            lock(pageLock)
            {
                if (pageBusy) return;
                pageBusy=true; epoch=pageEpoch;
            }
            bool queued=false;
            try
            {
                queued=ThreadPool.QueueUserWorkItem(o=>{
                    Observation result=null;
                    try
                    {
                        lock(pageLock) { if (!AcceptResult(epoch,key)) return; }
                        if (!StillCurrent(hwnd,key)) return;
                        var root=AutomationElement.FromHandle(hwnd);
                        if (OknoPrywatne(root)) return;      // incognito / InPrivate: Chrome nie zawsze dopisuje to do tytulu okna
                        var doc=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Document));
                        object pat;
                        if (doc==null || !doc.TryGetCurrentPattern(TextPattern.Pattern,out pat)) return;
                        lock(pageLock) { if (!AcceptResult(epoch,key)) return; }
                        if (!StillCurrent(hwnd,key)) return;
                        var text=((TextPattern)pat).DocumentRange.GetText(2000) ?? "";
                        if (String.IsNullOrWhiteSpace(text)) return;
                        var sample=ClassifyWindow(exe,cat,title,text);
                        if (StillCurrent(hwnd,key)) result=sample;
                    }
                    catch (Exception) { result=null; }
                    finally
                    {
                        lock(pageLock)
                        {
                            if (AcceptResult(epoch,key)) pageResult=result;
                            pageBusy=false;
                        }
                    }
                });
            }
            finally { if (!queued) lock(pageLock) pageBusy=false; }
        }

        // wolane co 15 s z SoulWorld; zwraca rodzaj programu
        string WatchScreen(IntPtr fg, List<IPet> all, int now)
        {
            uint pid; GetWindowThreadProcessId(fg, out pid);
            if (pid == (uint)System.Diagnostics.Process.GetCurrentProcess().Id) { ClearPage(); return appCat; }
            string exe;
            using (var process=System.Diagnostics.Process.GetProcessById((int)pid))
                exe=process.ProcessName.ToLowerInvariant();
            string cat=AppCategory(exe), title=GetTitle(fg);
            if (String.IsNullOrWhiteSpace(title) || IsShell(fg)) { ClearPage(); return cat; }
            var window=ClassifyWindow(exe,cat,title,"");
            if (window.Kind==Activity.Private || window.Kind==Activity.Meeting || window.Kind==Activity.Sensitive)
            {
                ClearPage(); context.See(window.Kind,DateTime.Now); return cat;
            }
            string key=WindowKey(fg,pid,title);
            if (windowKey!=key)
            {
                ClearDocument();
                lock(pageLock) windowKey=key;
                pageAt=unchecked(now-60000);
            }
            Observation current=window;
            if (cat=="przegladarka")
            {
                if (unchecked(now-pageAt)>45000) { pageAt=now; ReadPage(fg,key,title,exe,cat); }
                lock(pageLock)
                {
                    if (pageResult!=null && unchecked(Environment.TickCount-pageResult.At)>=0 &&
                        unchecked(Environment.TickCount-pageResult.At)<75000) current=pageResult;
                }
            }
            if (!StillCurrent(fg,key)) { ClearPage(); return cat; }
            context.See(current.Kind,DateTime.Now);
            // Bez potwierdzenia treści pozostaje ogólny kontekst pracy, bez komentarza o stronie.
            string topic=cat=="przegladarka" && current==window ? "" : current.Topic;
            if (topic != scrTopic)
            {
                scrTopic = topic; scrTopicAt = now;
                if (topic != "" && topic != "poczta" && topic != "zakupy" && topic != "smutne" && topic != "zdrowie") { int c; UserTopics.TryGetValue(topic, out c); UserTopics[topic] = c + 1; }
            }
            ScreenTalk(all, now, cat);
            return cat;
        }

        void ScreenTalk(List<IPet> all, int now, string cat)
        {
            if (Supporting || Quiet() || Talk == 0 || now - scrSayAt < 0 || all.Count == 0 || IdleSeconds() > 120 || Fullscreen || !GlobalSpeechFree(now)) return;
            if (scrTopic == "") return;
            if (now - scrTopicAt < 20000 && scrTopic != "") return;                         // najpierw niech czlowiek chwile poczyta
            var p = all.Where(q => !q.Sleeping && q.Free && Stage(MindOf(q)) >= 2).OrderByDescending(q => Of(q).Curious + rnd.NextDouble() * 0.6).FirstOrDefault();
            if (p == null) return;
            var m = MindOf(p); var t = m.T;
            string intent; Dictionary<string, string> sl;
            int seen; UserTopics.TryGetValue(scrTopic, out seen);
            if (scrTopic=="smutne" || scrTopic=="zdrowie" || scrTopic=="poczta" || scrTopic=="zakupy") return;
            if (scrTopic == "jedzenie" && (t.Greedy > 0.55 || t.Hunger > 0.5)) { intent = "ekran_jedzenie"; sl = null; }
            else if (scrTopic == "zwierzeta") { intent = "ekran_zwierzeta"; sl = null; }
            else if (scrTopic == "maszyny" && Stage(m) >= 4) { intent = "ekran_maszyny"; sl = null; }
            else if (scrTopic == "filmy" || scrTopic == "muzyka") return;
            else if (scrTopic != "") { intent = "ekran_temat"; sl = Sl("rzecz", TopicAbout(scrTopic)); }
            else return;
            if (!Say(p, m, intent, sl, Night, false)) return;
            if (intent=="ekran_jedzenie") t.Hunger = Math.Min(1, t.Hunger + 0.05);
            if (intent=="ekran_zwierzeta") m.Emo[EJoy] = Math.Max(m.Emo[EJoy], 0.4);
            scrSayAt = now + (Talk >= 3 ? 3 : Talk == 1 ? 25 : 8) * 60000 + rnd.Next(120000);
            if (SoulSpeed > 1) scrSayAt = now + 30000;
            p.FaceTo(Math.Sign(Cursor.Position.X - p.CX) == 0 ? p.Facing : Math.Sign(Cursor.Position.X - p.CX));
            if (!p.Play("gaze")) p.Play("look");
            m.Emo[ECurious] = Math.Max(m.Emo[ECurious], 0.4);
        }

        // ------------------------------------------------- bol i cierpienie
        // spowolnienie chodu od bolu i cierpienia (mnoznik dla Needs)
        public double SoulSlow(IPet p)
        {
            if (!SoulOn || !soulStarted) return 1;
            Traits t; if (!traits.TryGetValue(p, out t)) return 1;
            Mind m; if (!minds.TryGetValue(t, out m)) return 1;
            return Math.Max(0.4, 1 - 0.4 * m.Emo[EPain] - (m.Suffer > 0.5 ? 0.25 * m.Suffer : 0));
        }

        public void TestSuffer(IPet p) { MindOf(p).Suffer = 0.8; }

        void SufferTick(IPet p, Mind m, int now)
        {
            var t = m.T;
            double k = SoulSpeed > 1 ? 20 : 1;
            double up = (m.Emo[ESad] > 0.5 ? 0.0004 : 0) + (m.Emo[EMiss] > 0.5 ? 0.0004 : 0) + (m.Emo[EPain] > 0.3 ? 0.001 : 0)
                      + (t.Hunger > 0.9 || t.Cold > 0.9 ? 0.0006 : 0) + (m.Stress > 0.8 ? 0.0004 : 0);
            double down = 0.00025 + (m.Warmth > 0.6 ? 0.0005 : 0) + (p.Sleeping ? 0.0003 : 0) + (PropWarmNear(p) ? 0.0002 : 0);
            m.Suffer = Math.Max(0, Math.Min(1, m.Suffer + (up - down) * k));
            m.Emo[ESuffer] = m.Suffer > 0.45 ? m.Suffer : m.Emo[ESuffer] * 0.97;
            if (m.Suffer > 0.5)
            {
                m.WasSuffering = true;
                Cheer(p, -0.002);
                if (p.Free && !p.Sleeping && rnd.Next(90) == 0) { if (!p.Play("lie")) p.Play("curl"); EmoteBubble.Show(p, "dots"); }
                if (now - m.SufferSaidAt > (SoulSpeed > 1 ? 40000 : 12 * 60000) && !p.Sleeping)
                {
                    m.SufferSaidAt = now;
                    QueueSay(p, m, "cierpienie", 0.7, null, null, rnd.Next(3) == 0);
                    Social.Log("dusza: CIERPI " + t.Name + " " + m.Suffer.ToString("0.00", IC));
                }
                // przyjaciel przychodzi pocieszyc
                if (rnd.Next(SoulSpeed > 1 ? 8 : 45) == 0 && !p.Sleeping)
                {
                    var f = soulAll.Where(o => o != p && o.Free && !o.Sleeping && SameLevel(o, p) && Affinity(o, p) > 0.3 && Math.Abs(o.CX - p.CX) < 500)
                                   .OrderByDescending(o => Affinity(o, p)).FirstOrDefault();
                    if (f != null)
                    {
                        if (Math.Abs(f.CX - p.CX) > 90) f.WalkTowards(Math.Sign(p.CX - f.CX));
                        else
                        {
                            var mf = MindOf(f);
                            f.FaceTo(Math.Sign(p.CX - f.CX)); if (!f.Play("hug")) f.Cuddle();
                            m.Suffer = Math.Max(0, m.Suffer - 0.18); m.Warmth = Math.Min(1, m.Warmth + 0.12); mf.Consoled++;
                            Bond(f, p, 0.05);
                            Perceive("pocieszenie", mf.T.Name, t.Name, "");
                            QueueSay(f, mf, "pociesza", 0.75, "kto", t.Name, false);
                        }
                    }
                }
            }
            else if (m.WasSuffering && m.Suffer < 0.25)
            {
                m.WasSuffering = false;
                QueueSay(p, m, "ulga", 0.7, null, null, false);
                Social.Log("dusza: ULGA " + t.Name);
            }
        }

        // ------------------------------------------------- wyrywanie sie z reki
        void DragTick(IPet p, Mind m, int now)
        {
            if (!p.Dragged) { m.DragSince = 0; return; }
            if (m.DragSince == 0) { m.DragSince = now; return; }
            if (now - m.DragSince < 1500 || now - m.DragRefuseAt < (SoulSpeed > 1 ? 30000 : 8 * 60000)) return;
            bool upset = m.Emo[EAnger] > 0.35 || m.Emo[EPain] > 0.35 || m.Trust < 0.3 || m.Suffer > 0.6 || m.Fears.Contains("wysokość") && m.Emo[EFear] > 0.4;
            bool busyGoal = m.Cur != null && m.Cur.Weight >= 0.6;
            double chance = upset ? 0.45 : busyGoal ? 0.10 : 0.02;
            if (rnd.NextDouble() > chance) { m.DragRefuseAt = now - (SoulSpeed > 1 ? 25000 : 7 * 60000); return; }      // tym razem pozwala; nastepna proba za chwile
            m.DragRefuseAt = now;
            p.BreakFree();
            Say(p, m, "odmowa_reka", null, false, true);
            Social.Log("dusza: WYRYWA SIE " + m.T.Name + (upset ? " (uraza albo bol)" : busyGoal ? " (ma cos do zrobienia)" : " (kaprys)"));
        }
    }
}
