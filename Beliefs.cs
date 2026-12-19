// "Dusza" 3/9: przekonania - model czlowieka, model innych zwierzakow, obraz siebie,
// swiadomosc ekranu, zycie stada (rozmowy, plotka, role), odejscia i powroty.
// Projekt: projekt-dusza.md, rozdzialy 3.6, 3.7, 5, 7, 9.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Owieczka
{
    partial class Life
    {
        static readonly string[] AllValues = { "przyjaźń", "wolność", "spokój", "zabawa", "jedzenie", "porządek", "odwaga", "dom", "ciekawość świata", "sprawiedliwość" };
        static readonly string[] AllFears = { "huk", "wysokość", "samotność", "kąpiel", "ciemność" };
        public static readonly string[] VoiceNames = { "ciepły", "zadziorny", "marzyciel", "żarłok", "nieśmiały", "zrzęda", "urwis", "stróż" };
        public static bool Quitting;

        // ------------------------------------------------- narodziny umyslu
        Mind NewMind(Traits t)
        {
            var m = new Mind { Id = t.Id, T = t, Name = t.Name };
            if (t.Gender == 0) t.Gender = t.Name.Split(' ')[0].EndsWith("a") ? 2 : 1;
            double[] tr = { t.Energy, t.Social, t.Brave, t.Playful, t.Curious, t.Greedy };
            for (int i = 0; i < 6; i++) m.Self[i] = Math.Max(0, Math.Min(1, tr[i] + (rnd.NextDouble() - 0.5) * 0.3));
            // wartosci: trzy z dziesieciu, wazone cechami
            double[] w = { t.Social + 0.1, t.Energy * (1 - t.Social) + 0.2, 1.1 - t.Energy, t.Playful + 0.1, t.Greedy + 0.1, 0.3, t.Brave + 0.1, (1 - t.Brave) * 0.6 + 0.2, t.Curious + 0.1, 0.35 };
            var vals = new List<string>();
            while (vals.Count < 3) { int i = Weighted(w); if (!vals.Contains(AllValues[i])) vals.Add(AllValues[i]); w[i] = 0; }
            m.Values = vals.ToArray();
            double[] fw = { 1.1 - t.Brave, 0.4, t.Social, IsCat(t) ? 1.0 : 0.3, (1 - t.Brave) * 0.5 + 0.1 };
            int nf = t.Brave > 0.85 ? rnd.Next(2) : 1 + rnd.Next(2);
            while (m.Fears.Count < nf) { int i = Weighted(fw); if (!m.Fears.Contains(AllFears[i])) m.Fears.Add(AllFears[i]); fw[i] = 0; }
            // glos: z dwoch dominujacych cech
            double[] vs = { t.Social + (1 - t.Energy), t.Brave + t.Playful, t.Curious + (1 - t.Energy), t.Greedy + t.Playful, (1 - t.Brave) + t.Social, (1 - t.Social) + (1 - t.Playful), t.Playful + t.Energy, t.Brave + t.Social };
            int best = 0; for (int i = 1; i < 8; i++) if (vs[i] > vs[best]) best = i;
            m.Voice = best; m.Variant = rnd.Next(2);
            m.FavWord = VoiceWords[best][rnd.Next(VoiceWords[best].Length)];
            m.Trust = 0.35 + t.UserBond * 0.45;
            m.Warmth = 0.35 + t.UserBond * 0.3;
            PickDream(m);
            DateTime adopted;
            if (!DateTime.TryParse(t.Adopted, out adopted)) adopted = DateTime.Today;
            if ((DateTime.Today - adopted).TotalDays >= 1 || t.PetsGiven + t.ApplesEaten > 10)
            {
                // zwierzak sprzed "Duszy": budzi sie z mglistym wspomnieniem dawnych czasow
                m.Auto.Add(new Episode { Type = "dawne_czasy", Who = t.Name, When = adopted, LastRecall = SoulNow, Importance = 0.7, Source = "dawno",
                    Extra = "jabłek: " + t.ApplesEaten + ", głaskań: " + t.PetsGiven });
                if (t.ApplesEaten > 0) m.Firsts.Add("jablko");
                if (t.PetsGiven > 0) m.Firsts.Add("glaskanie");
                m.Petted = t.PetsGiven;
                m.Style = t.UserBond >= 0.45 ? "ufny" : "zdystansowany";
                foreach (var kv in traits)
                    if (kv.Value != t && Affinity2(t, kv.Value) >= 0.6)
                    {
                        m.Firsts.Add("fr:" + kv.Value.Name);
                        m.Auto.Add(new Episode { Type = "przyjazn", Who = t.Name, Whom = kv.Value.Name, When = adopted, LastRecall = SoulNow, Importance = 0.8, Source = "dawno" });
                    }
            }
            else m.Auto.Add(new Episode { Type = "pierwszy_dzien", Who = t.Name, When = SoulNow, LastRecall = SoulNow, Importance = 0.9, Source = "ja", Emotion = ECurious, EmoStr = 0.6 });
            Social.Log("dusza: nowy umysl " + t.Name + ": glos " + VoiceNames[m.Voice] + ", wartosci " + string.Join("/", m.Values) + ", leki " + string.Join("/", m.Fears.ToArray()) + ", marzenie " + m.Dream);
            return m;
        }

        static int Weighted(double[] w)
        {
            double sum = 0; foreach (var x in w) sum += Math.Max(0, x);
            double r = rnd.NextDouble() * sum;
            for (int i = 0; i < w.Length; i++) { r -= Math.Max(0, w[i]); if (r <= 0 && w[i] > 0) return i; }
            for (int i = 0; i < w.Length; i++) if (w[i] > 0) return i;
            return 0;
        }

        static bool IsCat(Traits t) { return (t.Kind ?? "").Contains("Mruczek"); }
        double Affinity2(Traits a, Traits b)
        {
            IPet pa = null, pb = null;
            foreach (var kv in traits) { if (kv.Value == a) pa = kv.Key; if (kv.Value == b) pb = kv.Key; }
            return pa != null && pb != null ? Affinity(pa, pb) : 0;
        }

        void Opinion(Mind m, string about, string trait, double d)
        {
            if (string.IsNullOrEmpty(about) || about == "Ty" || m.T != null && about == m.T.Name) return;
            Dictionary<string, double> o;
            if (!m.Opin.TryGetValue(about, out o)) m.Opin[about] = o = new Dictionary<string, double>();
            double v; o.TryGetValue(trait, out v); o[trait] = v + d;
        }

        // wlasne czyny zmieniaja to, co zwierzak o sobie mysli (nie prawdziwe cechy)
        void SelfFromDeed(Mind m, string type)
        {
            int i = -1; double d = 0.12;
            switch (type)
            {
                case "szczyt": case "ptak": i = 2; break;
                case "pocieszenie": case "dzielenie": case "przytulenie": i = 1; break;
                case "psota": case "pilka": case "baczek": i = 3; break;
                case "znalezisko": case "sadzenie": case "domek_krok": i = 4; break;
                case "wysokosc": case "zly_sen": i = 2; d = -0.12; break;
            }
            if (i >= 0) m.Self[i] = Math.Max(0, Math.Min(1, m.Self[i] + d));
        }

        // ------------------------------------------------- co zdarzenie zmienia w przekonaniach
        void BeliefPercept(IPet p, Mind m, Percept pc, bool self, bool target, int e, double inten)
        {
            string ty = pc.Type;
            if (target || pc.Info.Has('N'))
            {
                if (ty == "glaskanie" || ty == "drapanie") { if (target) m.Petted++; Trust(m, 0.01); }
                else if (ty == "prosba_ok") { m.Helped++; Trust(m, 0.04); }
                else if (ty == "potrzasanie") { m.Rough++; Trust(m, -0.12); }
                else if (ty == "za_duzo") Trust(m, -0.02);
                else if (ty == "pochwala") Trust(m, 0.02);
                else if (pc.Info.Has('U') && pc.Charge > 0) Trust(m, 0.006);
            }
            if (self && ty == "prosba") m.Asked++;
            if (self && ty == "zaniedbanie") Trust(m, -0.03);
            if (self) { SelfFromDeed(m, ty); if (ty == "pocieszenie") m.Consoled++; if (ty == "psota" || ty == "kradziez") m.Pranks++; }
            if (ty == "postawiono" && pc.Extra != "" && !m.UserWords.Contains(pc.Extra) && m.UserWords.Count < 30) m.UserWords.Add(pc.Extra);
            CheckRefuted(p, m, pc);
        }

        static void Trust(Mind m, double d) { m.Trust = Math.Max(0, Math.Min(1, m.Trust + (d > 0 ? d * (1 - m.Trust * 0.5) : d))); }      // rosnie wolno, spada szybko

        // zdarzenie, ktore dotyczy tylko jednego zwierzaka
        void Personal(IPet p, Mind m, string type, string who, string whom, string extra)
        {
            var info = ptypeBy[type];
            var pc = new Percept { Info = info, Type = type, Who = who ?? "", Whom = whom ?? "", Extra = extra ?? "", Weight = info.Weight, Charge = info.Charge, Loud = false, When = SoulNow, Where = PlaceOf(p) };
            Process(p, m, pc, 1, info.Weight * (1 + Math.Abs(info.Charge)), 1, Environment.TickCount);
        }

        void BeliefTick(IPet p, Mind m, List<IPet> all, int now)
        {
            var t = m.T;
            double[] tr = { t.Energy, t.Social, t.Brave, t.Playful, t.Curious, t.Greedy };
            for (int i = 0; i < 6; i++) m.Self[i] += (tr[i] - m.Self[i]) * 0.000003 * (SoulSpeed > 1 ? 200 : 1);
            if (!m.Timers.Due("belief",now,30000)) return;
            // przelom w relacji: nowa przyjazn
            foreach (var o in all)
            {
                if (o == p || !o.Alive) continue;
                string on = Of(o).Name;
                if (Affinity(p, o) >= 0.6 && m.Firsts.Add("fr:" + on)) Personal(p, m, "przyjazn", t.Name, on, "");
            }
            // styl wiezi ksztaltuje sie w pierwszych tygodniach
            DateTime adopted; if (!DateTime.TryParse(t.Adopted, out adopted)) adopted = DateTime.Today;
            if (m.Style == "" && (SoulNow - adopted).TotalDays >= 14)
            {
                m.Style = m.Rough >= 3 || m.Trust < 0.35 ? "zdystansowany" : m.Fears.Contains("samotność") || t.Social > 0.6 && m.Trust < 0.6 ? "lękowy" : "ufny";
                Social.Log("dusza: styl wiezi " + t.Name + " = " + m.Style);
            }
            else if (m.Style == "zdystansowany" && m.Trust > 0.75) m.Style = "ufny";       // da sie zmienic, ale wolno
            // rocznica
            if (adopted.Month == SoulNow.Month && adopted.Day == SoulNow.Day && SoulNow.Year > adopted.Year && m.Firsts.Add("rocz:" + SoulNow.Year))
            {
                Personal(p, m, "rocznica", t.Name, "", "");
                if (Stage(m) >= 5 && SoulNow.Year - adopted.Year == 1) QueueSay(p, m, "refleksja_rocznica", 0.9, null, null, false);
            }
            m.AloneTicks += all.Any(o => o != p && Math.Abs(o.CX - p.CX) < 600) ? 0 : 1;
            foreach (var kv in following) if (kv.Value.Key == p) m.Led++;
        }

        // ------------------------------------------------- swiadomosc ekranu i model czlowieka
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [StructLayout(LayoutKind.Sequential)] struct RC { public int L, T, R, B; }
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RC r);

        bool soulAway, soulGreeted, fwSoulHooked;
        int soulAwaySince, fwSoulAt, fwSoulSeen, appAt, workSince=Environment.TickCount, roleAt=Environment.TickCount;
        public static bool Fullscreen;
        readonly Clock worldTimers=new Clock(); string appCat = "";
        string nightDay = "";

        int UsualHour()
        {
            var h = arriveHist[SoulNow.DayOfWeek == DayOfWeek.Saturday || SoulNow.DayOfWeek == DayOfWeek.Sunday ? 1 : 0];
            int total = h.Sum(); if (total < 5) return -1;
            int best = 0; for (int i = 1; i < 24; i++) if (h[i] > h[best]) best = i;
            return h[best] * 3 >= total ? best : -1;                    // tylko gdy jest wyrazny zwyczaj
        }

        void RecordArrival()
        {
            var n = DateTime.Now;
            arriveHist[n.DayOfWeek == DayOfWeek.Saturday || n.DayOfWeek == DayOfWeek.Sunday ? 1 : 0][n.Hour]++;
        }

        // "godzinę" -> "godzinie", "dwa dni" -> "dwóch dniach" (do "po {dni_ms}")
        public static string SpanLoc(string acc)
        {
            if (acc == "godzinę") return "godzinie";
            if (acc == "cały dzień") return "całym dniu";
            if (acc == "dzień") return "dniu";
            var p = acc.Split(' ');
            if (p.Length != 2) return acc;
            string[] w = { "dwa", "dwie", "trzy", "cztery", "pięć", "sześć", "siedem", "osiem", "dziewięć", "dziesięć", "jedenaście", "dwanaście" };
            string[] l = { "dwóch", "dwóch", "trzech", "czterech", "pięciu", "sześciu", "siedmiu", "ośmiu", "dziewięciu", "dziesięciu", "jedenastu", "dwunastu" };
            int i = Array.IndexOf(w, p[0]);
            return (i >= 0 ? l[i] : p[0]) + " " + (p[1].StartsWith("godzin") ? "godzinach" : "dniach");
        }

        public static string Span(double minutes)
        {
            if (minutes < 90) return "godzinę";
            int h = (int)Math.Round(minutes / 60);
            if (h < 20) return Num(h, "godzinę", "godziny", "godzin");
            int d = Math.Max(1, (int)Math.Round(minutes / 1440));
            return d == 1 ? "cały dzień" : Num(d, "dzień", "dni", "dni");
        }
        static readonly string[] numWords = { "zero", "jeden", "dwa", "trzy", "cztery", "pięć", "sześć", "siedem", "osiem", "dziewięć", "dziesięć", "jedenaście", "dwanaście" };
        public static string Num(int n, string one, string few, string many)
        {
            string w = n <= 12 ? numWords[n] : n.ToString();
            if (n == 2 && one.EndsWith("ę")) w = "dwie";
            if (n == 1) return one;
            int d = n % 10, dd = n % 100;
            return w + " " + (d >= 2 && d <= 4 && (dd < 12 || dd > 14) ? few : many);
        }

        void SoulWorld(List<IPet> all, int now)
        {
            if (!fwSoulHooked) { fwSoulHooked = true; Fireworks.Burst += (x, y) => fwSoulAt = Environment.TickCount; }
            if (fwSoulAt != 0 && now - fwSoulSeen > 60000 && now - fwSoulAt < 3000) { fwSoulSeen = now; Perceive("fajerwerki", "", "", ""); }

            // powitanie po uruchomieniu programu
            if (!soulGreeted && now - soulStartAt > 4000 && all.Count > 0)
            {
                soulGreeted = true;
                if (!SoulInfoShown) { SoulInfoShown = true; SoulInfo(); }
                double gap = userLastSeen == DateTime.MinValue ? -1 : (DateTime.Now - userLastSeen).TotalMinutes;
                int usual = UsualHour();
                RecordArrival();
                if (gap > 60) Perceive("przerwa", "", "", "");
                Greet(all, gap, usual >= 0 && DateTime.Now.Hour <= usual - 2, now);
            }

            // nieobecnosc przy dzialajacym programie
            int idle = IdleSeconds();
            if (idle > 600 && !soulAway) { soulAway = true; soulAwaySince = now - idle * 1000; }
            else if (soulAway && idle < 5)
            {
                soulAway = false;
                if (SupportMode==2 && Talk>=2) care.AfterBreak(DateTime.Now);
                double mins = (now - soulAwaySince) / 60000.0;
                foreach (var x in minds.Values) x.Worried = false;
                if (mins >= 30) RecordArrival();
                if (mins >= 20) Greet(all, mins, false, now);
                ShowLetters(all);
            }
            if (soulAway && all.Count > 0)
            {
                // zlamane oczekiwanie: zwykle o tej porze juz jestes
                int usual = UsualHour();
                double h = DateTime.Now.Hour + DateTime.Now.Minute / 60.0;
                if (usual >= 0 && h > usual + 1.5 && h < usual + 6)
                {
                    var p = all.Where(q => !q.Sleeping).OrderByDescending(q => MindOf(q).Warmth + MindOf(q).Trust).FirstOrDefault();
                    if (p != null && !MindOf(p).Worried)
                    {
                        var m = MindOf(p); m.Worried = true;
                        m.Emo[EMiss] = Math.Max(m.Emo[EMiss], 0.5);
                        QueueSay(p, m, "czekanie", 0.6, null, null, true);
                        Social.Log("dusza: " + m.T.Name + " czeka - zwykle wracasz okolo " + usual + ":00");
                    }
                }
                LetterTick(all, now);
            }

            // pozna noc: zwierzak odsyla Cie spac (raz na noc)
            int hr = DateTime.Now.Hour;
            string day = DateTime.Now.AddHours(-6).ToString("yyyy-MM-dd");
            if (hr >= 0 && hr < 4 && idle < 60 && nightDay != day && now - soulStartAt > 120000)
            {
                var p = all.Where(q => !q.Sleeping && q.Free).OrderByDescending(q => MindOf(q).Warmth).FirstOrDefault();
                if (p != null) { nightDay = day; QueueSay(p, MindOf(p), "noc_pozno", 0.8, null, null, false); }
            }

            // krawedz ekranu
            var vs = SystemInformation.VirtualScreen;
            foreach (var p in all)
            {
                if (!p.Grounded || p.Sleeping) continue;
                if (p.CX - vs.Left < p.BodyWidth || vs.Right - p.CX < p.BodyWidth)
                {
                    var m = MindOf(p);
                    if (m.Timers.Due("edge",now,60000)) m.EdgeVisits++;
                    if (m.EdgeVisits >= 5 && Reflect(p, m, "refleksja_krawedz")) m.EdgeVisits = 0;
                }
            }
            // kursor przechodzi przez rzeczy, a zwierzak nie; drugi taki sam jak ja
            if (worldTimers.Due("pred",now,20000))
                foreach (var p in all)
                {
                    var m = MindOf(p);
                    if (Stage(m) < 5 || p.Sleeping) continue;
                    var c = Cursor.Position;
                    if (Math.Abs(c.X - p.CX) < 200 && Prop.All.Any(o => !o.IsDisposed && Math.Abs(o.CX - c.X) < o.PixW / 2 && c.Y > o.Bottom - 120 && c.Y < o.Bottom) && rnd.Next(4) == 0) Reflect(p, m, "refleksja_kursor");
                    var twin = all.FirstOrDefault(o => o != p && Kind(o) == Kind(p) && Math.Abs(o.CX - p.CX) < 250 && SameLevel(o, p));
                    if (twin != null && rnd.Next(6) == 0 && (SoulNow - m.LastReflect).TotalDays >= 3)
                    { m.LastReflect = SoulNow; QueueSay(p, m, "refleksja_blizniak", 0.7, "kto", Of(twin).Name, true); }
                }

            // pelny ekran = cisza; rodzaj programu na wierzchu (tylko gdy wlaczone, tylko kategoria)
            if (worldTimers.Due("active-window",now,15000))
            {
                appAt = now;
                try
                {
                    IntPtr fg = GetForegroundWindow();
                    Fullscreen = IsFullNow();
                    string cat = "";
                    if (WatchApps && fg != IntPtr.Zero) cat = WatchScreen(fg, all, now); else ClearPage();       // rodzaj programu, tytul okna i tresc strony (Watch.cs)
                    if (cat != appCat) { appCat = cat; workSince = now; }
                    else if (cat == "praca" && now - workSince > 3 * 3600000 && all.Count > 0)
                    {
                        workSince = now;
                        var p = all.Where(q => !q.Sleeping).OrderByDescending(q => MindOf(q).Warmth).FirstOrDefault();
                        if (p != null) QueueSay(p, MindOf(p), "praca_dlugo", 0.5, null, null, false);
                    }
                }
                catch (Exception) { ClearPage(); appCat=""; workSince=now; }
            }
            if (now - roleAt > 600000) { roleAt = now; Roles(all); }
        }

        // jedno zdanie wyjasnienia przy pierwszym wlaczeniu "Duszy"; potem program do tego nie wraca
        static void SoulInfo()
        {
            var f = new Form { Text = "Owieczka: Dusza", StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false,
                ClientSize = new Size(470, 200), TopMost = true, ShowInTaskbar = false };
            f.Controls.Add(new Label { Dock = DockStyle.Fill, Padding = new Padding(18), Font = new Font("Segoe UI", 10.5f),
                Text = "Zwierzaki dostały „Duszę”: pamiętają, co przeżyły, uczą się mówić i zmieniają się z czasem.\r\n\r\nTo symulacja, która działa tylko na tym komputerze. Nic nie jest wysyłane do sieci.\r\n\r\nWszystko można wyłączyć albo wyciszyć: Ustawienia → Dusza. Kartę każdego zwierzaka otwiera prawy przycisk myszy → Dusza…" });
            f.Show();
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder sb, int max);
        static bool IsShell(IntPtr h)
        {
            var sb = new System.Text.StringBuilder(64); GetClassName(h, sb, 64);
            string c = sb.ToString();
            return c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd";
        }

        static string AppCategory(string exe)
        {
            string[] work = { "winword", "excel", "powerpnt", "outlook", "code", "devenv", "notepad", "idea", "pycharm", "teams", "slack", "acrobat", "onenote", "soffice", "rider" };
            string[] film = { "vlc", "mpc-hc", "mpv", "netflix", "wmplayer", "video.ui", "potplayer" };
            string[] web = { "chrome", "msedge", "firefox", "opera", "brave", "vivaldi" };
            string[] game = { "steam", "epicgames", "minecraft", "javaw", "battle.net", "riotclient" };
            foreach (var w in work) if (exe.Contains(w)) return "praca";
            foreach (var w in film) if (exe.Contains(w)) return "film";
            foreach (var w in web) if (exe.Contains(w)) return "przegladarka";
            foreach (var w in game) if (exe.Contains(w)) return "gra";
            return "inne";
        }

        bool Reflect(IPet p, Mind m, string intent)
        {
            if (Stage(m) < 5 || (SoulNow - m.LastReflect).TotalDays < 3) return false;
            m.LastReflect = SoulNow;
            QueueSay(p, m, intent, 0.7, null, null, true);
            return true;
        }

        // powitanie zalezy od dlugosci rozlaki, zaufania i stylu wiezi; sama rozlaka nigdy nie jest powodem do urazy
        void Greet(List<IPet> all, double gapMin, bool early, int now)
        {
            var order = all.Where(q => q.Alive).OrderByDescending(q => MindOf(q).Warmth + MindOf(q).Trust + Of(q).Social * 0.3).ToList();
            int speakers = 0;
            foreach (var p in order)
            {
                var m = MindOf(p);
                if (p.Sleeping && gapMin > 60) Obudz(p, "powitanie", 0);
                string intent = m.Trust < 0.3 ? "powitanie_nieufne" : early ? "powitanie_wczesnie" : gapMin < 0 || gapMin < 60 ? "powitanie_krotko" : gapMin < 36 * 60 ? "powitanie_dzien" : "powitanie_dlugo";
                if (gapMin >= 60) m.Emo[m.Trust < 0.3 ? ECurious : EJoy] = Math.Max(m.Emo[EJoy], m.Style == "lękowy" ? 0.9 : 0.6);
                if (speakers < (gapMin > 36 * 60 ? 2 : 1))
                {
                    speakers++;
                    QueueSay(p, m, intent, 1.0, "dni", Span(gapMin), false);
                    if (m.Style == "lękowy" && p.Free) p.RunTowards(Math.Sign(Cursor.Position.X - p.CX));
                    else if (m.Style != "zdystansowany" && p.Free) p.WalkTowards(Math.Sign(Cursor.Position.X - p.CX));
                    if (gapMin > 2 * 1440 && Stage(m) >= 5) Later(25000, () => { if (p.Alive) Reflect(p, m, "refleksja_przerwa"); });
                }
                else if (p.Free && !p.Sleeping) { p.FaceTo(Math.Sign(Cursor.Position.X - p.CX)); EmoteBubble.Show(p, m.Trust < 0.3 ? "?" : "heart"); }
            }
            Social.Log("dusza: powitanie po " + (gapMin < 0 ? "pierwszym uruchomieniu" : gapMin.ToString("0", IC) + " min") + (early ? " (wczesniej niz zwykle)" : ""));
        }

        // ------------------------------------------------- odejscia i powroty
        readonly List<KeyValuePair<Traits, string>> departed = new List<KeyValuePair<Traits, string>>();

        // wolane z Cleanup(), gdy zwierzak zostal usuniety (nie przy zamykaniu programu)
        void SoulDeparted(IPet p, Traits t)
        {
            if (!SoulOn || Quitting || !soulStarted) return;
            departed.Add(new KeyValuePair<Traits, string>(t, PetLine(Kind(p), t)));
        }

        void SoulDepartures(List<IPet> all)
        {
            if (departed.Count == 0) return;
            foreach (var d in departed.ToList())
            {
                departed.Remove(d);
                Mind gone;
                if (!minds.TryGetValue(d.Key, out gone)) continue;
                minds.Remove(d.Key);
                gone.ArchLine = d.Value; gone.Name = d.Key.Name; gone.LastSeen = DateTime.Now;
                loadedMinds.Add(gone);
                Social.Log("dusza: " + d.Key.Name + " odchodzi - umysl trafia do archiwum");
                Perceive("odejscie", d.Key.Name, "", "");
                foreach (var p in all)
                {
                    var m = MindOf(p);
                    if (!m.Firsts.Contains("fr:" + d.Key.Name)) continue;
                    m.Emo[EMiss] = 0.9; Cheer(p, -0.15);
                    m.Suffer = Math.Min(1, m.Suffer + 0.45);                       // zaloba po przyjacielu
                    { var gp = p; var gm = m; string gn = d.Key.Name; Later(SoulSpeed > 1 ? 30000 : 15 * 60000, () => { if (gp.Alive && gone.ArchLine!="" && PetByName(gn)==null) QueueSay(gp, gm, "zaloba", 0.8, "kto", gn, false); }); }
                    m.Goals.Add(new Goal { Kind = "szukaj", Target = d.Key.Name + "|" + S(d.Key.FavSpot), Weight = 0.8, Created = SoulNow });
                    QueueSay(p, m, "odejscie_pyta", 0.8, "kto", d.Key.Name, false);
                }
            }
        }

        public List<string> Archived() { return loadedMinds.Where(m => m.ArchLine != "").Select(m => m.Name).ToList(); }

        // przywraca zwierzaka z archiwum z cala pamiecia
        public void Restore(string name)
        {
            var m = loadedMinds.FirstOrDefault(x => x.ArchLine != "" && x.Name == name);
            if (m == null || Host == null) return;
            var f = ("pet\t" + m.ArchLine).Split('\t');
            var t = ParsePet(f);
            if (t == null) return;
            Traits.Reserve(t.Name);
            saved.Insert(0, new Saved { T = t });
            double gap = (DateTime.Now - m.LastSeen).TotalMinutes;
            m.ArchLine = "";
            pending.RemoveAll(x => (x.Intent=="zaloba" || x.Intent=="odejscie_pyta") && x.Slots!=null &&
                x.Slots.ContainsKey("kto") && x.Slots["kto"]==name);
            Host.SpawnKind(t.Kind);
            Later(1500, () =>
            {
                Perceive("powrot", t.Name, "", "");
                IPet me = PetByName(t.Name);
                if (me != null) { var mm = MindOf(me); Personal(me, mm, "przerwa", "", "", ""); QueueSay(me, mm, "powitanie_dlugo", 1, "dni", Span(gap), false); }
                foreach (var p in soulAll) { var o = MindOf(p); if (o.Firsts.Contains("fr:" + t.Name)) QueueSay(p, o, "powrot_wita", 0.9, "kto", t.Name, false); }
            });
            Social.Log("dusza: " + t.Name + " wraca z archiwum");
        }

        // ------------------------------------------------- zycie stada: rozmowy, plotka, role
        class ConvLine { public IPet Peer; public bool IfQuestion; public IPet P; public string Intent; public Dictionary<string, string> Slots; public int At; public Action After; }
        readonly List<ConvLine> conv = new List<ConvLine>();
        int convCd = Environment.TickCount + 60000;

        void HerdTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (Supporting || Quiet() || conv.Count > 0 || now - convCd < 0 || Talk < 2 || Fullscreen || all.Count < 2 || rnd.Next(12) != 0) return;
            foreach (var a in all.OrderBy(x => rnd.Next()))
            {
                if (!a.Free || a.Sleeping || busy(a)) continue;
                var ma = MindOf(a);
                if (Stage(ma) < 3) continue;
                var b=all.Where(o=>o!=a && o.Free && !o.Sleeping && !busy(o) && SameLevel(o,a) && Math.Abs(o.CX-a.CX)<170 && Affinity(a,o)>-0.3)
                    .OrderByDescending(o=>ma.Psy.With(MindOf(o)).Score()+rnd.NextDouble()*0.4).FirstOrDefault();
                if (b == null) continue;
                if (!GlobalSpeechFree(now)) return;
                var mb = MindOf(b);
                Converse(a, ma, b, mb, all, now);
                convCd = now + (Talk >= 3 ? 90000 : 240000) + rnd.Next(60000);
                return;
            }
        }

        static Dictionary<string, string> Sl(params string[] kv)
        {
            var d = new Dictionary<string, string>();
            for (int i = 0; i + 1 < kv.Length; i += 2) if (kv[i + 1] != null) d[kv[i]] = kv[i + 1];
            return d;
        }

        // rozmowa dwoch zwierzakow siedzacych obok siebie (lenistwo): bez warunku "Free", bo siedzacy sa wstrzymani
        bool RozmowaNaSiedzaco(IPet a, IPet b, List<IPet> all, int now)
        {
            if (!SoulOn || Supporting || Quiet() || conv.Count > 0 || Talk < 2 || Fullscreen || !GlobalSpeechFree(now)) return false;
            var ma = MindOf(a); var mb = MindOf(b);
            if (Stage(ma) < 3) { if (Stage(mb) < 3) return false; var x = a; a = b; b = x; var mx = ma; ma = mb; mb = mx; }   // zaczyna ten, kto mowi slowami; drugi odpowiada na swoim poziomie (jak w rozmowach stada)
            Converse(a, ma, b, mb, all, now);
            convCd = now + 60000 + rnd.Next(60000);
            return true;
        }

        void Converse(IPet a, Mind ma, IPet b, Mind mb, List<IPet> all, int now)
        {
            string an = ma.T.Name, bn = mb.T.Name;
            a.FaceTo(Math.Sign(b.CX - a.CX)); b.FaceTo(Math.Sign(a.CX - b.CX));
            int t = now + 300;
            Action<IPet, string, Dictionary<string, string>, Action> line = (p, intent, slots, after) => { conv.Add(new ConvLine { Peer=p==a?b:a, P = p, Intent = intent, Slots = slots, At = t, After = after }); t += 3200; };
            string topic;
            // 1. sprostowanie plotki, ktora po drodze sie zmienila
            var wrong = mb.Epi.FirstOrDefault(x => !x.Misty && x.Source == "slysz:" + an && x.Tag.Contains("~"));
            var mine = ma.Epi.LastOrDefault(x => !x.Misty && (x.Source=="ja" || x.Source=="widz") && x.Type != "wniosek" && x.Importance > 0.35
                         && (SoulNow - x.When).TotalDays < 2 && x.Who != bn && x.Whom != bn && TypeInfo(x.Type) != null && (TypeInfo(x.Type).Charge > 0.2 || x.Who != an && x.Who != "") && x.Type != "prosba" && !mb.Epi.Any(y => Psy.Same(y,x)));
            var together = ma.Epi.LastOrDefault(x => !x.Misty && x.Source == "ja" && (x.Who == bn || x.Whom == bn) && TypeInfo(x.Type) != null && TypeInfo(x.Type).Charge > 0 && (SoulNow - x.When).TotalHours > 1);
            IPet third = all.FirstOrDefault(o => o != a && o != b && Affinity(a, o) < -0.25);
            int roll = rnd.Next(100);
            bool words=Stage(ma)>=3 && Stage(mb)>=3;
            if(words && mb.Psy.TrickBy==ma.Id){
                topic="przyznanie się";
                line(a,"figiel_prawda",null,()=>{mb.Psy.TrickBy=""; mb.Psy.With(ma).Meet(0.3,false);});
                line(b,"odp_figiel_prawda",null,null);
            } else if(words && wrong==null && roll<7 && HasProp("domek") && ma.T.Playful>0.55 && mb.Psy.TrickBy==""){
                topic="figiel";
                line(a,"figiel",null,()=>{mb.Psy.TrickBy=ma.Id; mb.Psy.With(ma).Meet(-0.15,false);});
                line(b,"odp_figiel",null,null);
            } else if(words && wrong==null && roll>=7 && roll<16 && ma.Psy.With(mb).Trust>0.55 && mine!=null){
                topic="sekret";
                line(a,"sekret",Sl("fraza",PhraseOf(ma,mine)),()=>{
                    var secret=Clone(mine); secret.Source="sekret:"+an; secret.Importance*=0.6;
                    mb.Epi.Add(secret);
                });
                line(b,"odp_sekret",null,null);
            } else if (wrong != null)
            {
                topic = "sprostowanie";
                var truth = ma.Epi.LastOrDefault(x => Psy.Same(x,wrong) && (x.Source=="ja" || x.Source=="widz"));
                if (truth != null)
                {
                    line(a, "sprostowanie", Sl("fraza", PhraseOf(ma, truth)), () => { wrong.Where = truth.Where; wrong.Whom = truth.Whom; wrong.Tag = wrong.Tag.Replace("~", ""); });
                    line(b, "odp_tak", null, null);
                }
                else return;
            }
            else if (mine != null && roll < 45)
            {
                topic = "plotka";
                line(a, "plotka", Sl("fraza", PhraseOf(ma, mine)), () =>
                {
                    // wiedza przechodzi dalej z mniejsza pewnoscia; czasem jeden szczegol sie zmienia
                    var c = Clone(mine); c.Source = "slysz:" + an; c.Importance *= 0.6; c.Recalls = 0; c.LastRecall = SoulNow; c.Emotion = -1; c.EmoStr = 0;
                    if (rnd.Next(100) < 25)
                    {
                        string[] places = { "przy ognisku", "przy domku", "na oknie", "po lewej stronie", "po prawej stronie", "przy choince" };
                        c.Where = places[rnd.Next(places.Length)]; c.Tag += ",~";
                    }
                    mb.Epi.Add(c);
                    Social.Log("dusza: PLOTKA " + an + " -> " + bn + ": " + c.Type + (c.Tag.Contains("~") ? " (znieksztalcona)" : ""));
                });
                line(b, "odp_plotka", null, null);
            }
            else if (together != null && roll < 70)
            {
                topic = "wspolne wspomnienie";
                together.Recalls++; together.LastRecall = SoulNow;
                string tf = PhraseOf(ma, together).Replace(NameCase(bn, 4), "Tobą").Replace(NameCase(bn, 3), "Ciebie").Replace(NameCase(bn, 2), "Tobie").Replace(bn, "Ty");
                line(a, "wspomnienie_wspolne", Sl("fraza", tf, "kiedy", WhenText(together.When)), () => Bond(a, b, 0.05));
                line(b, "odp_wspomnienie", null, null);
            }
            else if (third != null && roll < 85)
            {
                topic = "skarga";
                string tn = Of(third).Name;
                bool agree = Affinity(b, third) < 0.2;
                line(a, "skarga_na", Sl("kto", tn), () => { if (agree) { Bond(b, third, -0.02); Opinion(mb, tn, "kłótliwy", 0.5); } });
                line(b, agree ? "odp_tak" : "odp_nie", null, null);
            }
            else if (roll < 93)
            {
                topic = "plan";
                line(a, "plan_wspolny", null, null);
                line(b, "odp_tak", null, () => { following[b] = new KeyValuePair<IPet, int>(a, Environment.TickCount + 20000); });
            }
            else
            {
                topic = "o Tobie";
                line(a, "pytanie_o_ciebie", null, null);
                line(b, mb.Trust >= 0.45 ? "odp_tak" : "odp_nie", null, null);
                conv[conv.Count - 1].IfQuestion = true;          // odpowiada tylko wtedy, gdy naprawde padlo pytanie
            }
            if(conv.Count==0)return;
            var first=conv[0]; var effect=first.After;
            first.After=()=>{ if(effect!=null)effect(); Bond(a,b,0.03); };
            MarkGlobalSpeech(now + conv.Count * 3200);
            Social.Log("dusza: ROZMOWA " + an + " + " + bn + ": " + topic);
        }

        void Roles(List<IPet> all)
        {
            if (all.Count < 3) return;
            foreach (var p in all)
            {
                var m = MindOf(p);
                string role = "";
                double c = m.Consoled * 3, pr = m.Pranks * 2, al = m.AloneTicks / 400.0, ld = m.Led / 300.0;
                double mx = Math.Max(Math.Max(c, pr), Math.Max(al, ld));
                if (mx >= 3) role = mx == c ? "opiekun" : mx == pr ? "psotnik" : mx == al ? "samotnik" : "przywódca";
                if (role != "" && role != m.Role)
                {
                    m.Role = role;
                    Social.Log("dusza: ROLA " + m.T.Name + " = " + role);
                    if (Stage(m) >= 4) QueueSay(p, m, "rola_" + (role == "przywódca" ? "przywodca" : role), 0.5, null, null, false);
                }
                m.AloneTicks = (int)(m.AloneTicks * 0.7); m.Led = (int)(m.Led * 0.7);
            }
        }
    }
}
