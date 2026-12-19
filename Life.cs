// "Zycie wewnetrzne" zwierzakow: charakter, humor, zmeczenie, przyjaznie
// oraz reakcje na swiat: kursor, glaskanie, potrzasanie, jablka, nieobecnosc uzytkownika, noc.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Owieczka
{
    // ------------------------------------------------------- charakter
    class Traits
    {
        public string Name;
        public string Id = ""; public int Gender;                         // staly identyfikator i plec (1 on, 2 ona) - dla "Duszy"
        public double Energy, Social, Brave, Playful, Curious, Greedy;   // 0..1, stale
        public double Tired, Happy = 0.6;                                // 0..1, zmienne
        public double Hunger, Bored, Cold, Dirty;                        // potrzeby 0..1 (0 = zaspokojona)
        public double UserBond;                                          // przywiazanie do czlowieka 0..1
        public string Trick = ""; public double TrickSkill;              // wyuczona sztuczka i jak dobrze ja umie
        public string FavSong = ""; public double FavSpot = -1;          // ulubiony utwor i miejsce na ekranie (0..1 szerokosci)
        public int Born = Environment.TickCount;
        public string Adopted = DateTime.Today.ToString("yyyy-MM-dd");   // data adopcji (urodziny co miesiac)
        public int PetsGiven, ApplesEaten;
        public string Kind, Parents = "";
        public bool Baby;
        public int AgeMs, LoadedAt = Environment.TickCount;
        public int Age { get { return AgeMs + (Environment.TickCount - LoadedAt); } }
        // dorastanie wedlug kalendarza: od dnia narodzin (Adopted) mija Life.GrowDays dni, takze gdy program byl zamkniety
        public int DaysToGrow
        {
            get
            {
                DateTime d; if (!DateTime.TryParse(Adopted, out d)) d = DateTime.Today;
                return Math.Max(0, Life.GrowDays - (int)(DateTime.Today - d.Date).TotalDays);
            }
        }
        public bool Grown { get { return Life.Fast ? Age >= Life.GrowMs : DaysToGrow <= 0; } }
        public static void Reserve(string n) { used.Add(n); }

        static readonly string[] names =
        {
            "Kluska", "Pestka", "Bąbel", "Okruszek", "Figa", "Śliwka", "Guzik", "Psotka", "Kropka", "Fasolka",
            "Ziutek", "Bambo", "Puszek", "Iskra", "Mela", "Rodzynek", "Kajtek", "Tosia", "Czesio", "Biszkopt",
            "Gapcio", "Feliks", "Pączek", "Łatka", "Bobik", "Migotka", "Truskawka", "Wafel", "Florek", "Jagódka"
        };
        static readonly HashSet<string> used = new HashSet<string>();

        public static Traits Random(Random r)
        {
            var t = new Traits();
            Func<double> roll = () => Math.Round((r.NextDouble() + r.NextDouble()) / 2, 2);   // czesciej srednie niz skrajne
            t.Energy = roll(); t.Social = roll(); t.Brave = roll();
            t.Playful = roll(); t.Curious = roll(); t.Greedy = roll();
            // jedna cecha wyraznie dominuje, zeby charakter byl widoczny
            switch (r.Next(6))
            {
                case 0: t.Energy = r.Next(2) == 0 ? 0.9 : 0.1; break;
                case 1: t.Social = 0.92; break;
                case 2: t.Brave = r.Next(2) == 0 ? 0.92 : 0.08; break;
                case 3: t.Playful = 0.92; break;
                case 4: t.Curious = 0.92; break;
                case 5: t.Greedy = 0.92; break;
            }
            var free = names.Where(n => !used.Contains(n)).ToList();
            t.Name = free.Count > 0 ? free[r.Next(free.Count)] : names[r.Next(names.Length)] + " " + (used.Count + 1);
            used.Add(t.Name);
            return t;
        }

        public double SpeedMul { get { return 0.75 + Energy * 0.5; } }

        public string Label
        {
            get
            {
                var l = new List<string>();
                if (Energy >= 0.8) l.Add("wiercipięta"); else if (Energy <= 0.2) l.Add("śpioch");
                if (Social >= 0.8) l.Add("towarzyski"); else if (Social <= 0.2) l.Add("samotnik");
                if (Brave >= 0.8) l.Add("odważny"); else if (Brave <= 0.2) l.Add("strachliwy");
                if (Playful >= 0.8) l.Add("psotnik");
                if (Curious >= 0.8) l.Add("ciekawski");
                if (Greedy >= 0.8) l.Add("łakomczuch");
                return l.Count == 0 ? "zrównoważony" : string.Join(", ", l);
            }
        }

        public string Mood
        {
            get
            {
                if (Tired > 0.85) return "padnięty";
                if (Happy > 0.8) return "przeszczęśliwy";
                if (Happy > 0.55) return "zadowolony";
                if (Happy > 0.3) return "taki sobie";
                return "obrażony na świat";
            }
        }

        static string Bar(double v) { int n = (int)Math.Round(v * 10); return new string('█', n) + new string('░', 10 - n); }

        public string Describe()
        {
            int dl = DaysToGrow;
            string fam = !Baby ? "" : Life.Fast ? "Młode (dorośnie za " + Math.Max(1, (Life.GrowMs - Age) / 60000) + " min)\r\n"
                : "Młode (dorośnie " + (dl <= 1 ? "jutro" : "za " + dl + " dni") + ")\r\n";
            if (!string.IsNullOrEmpty(Parents)) fam += "Rodzice: " + Parents + "\r\n";
            if (fam.Length > 0) fam += "\r\n";
            return fam + "Charakter: " + Label + "\r\n\r\n" +
                   "Energia       " + Bar(Energy) + "\r\n" +
                   "Towarzyskość  " + Bar(Social) + "\r\n" +
                   "Odwaga        " + Bar(Brave) + "\r\n" +
                   "Psotność      " + Bar(Playful) + "\r\n" +
                   "Ciekawość     " + Bar(Curious) + "\r\n" +
                   "Łakomstwo     " + Bar(Greedy) + "\r\n\r\n" +
                   "Humor: " + Mood + "  " + Bar(Happy) + "\r\n" +
                   "Zmęczenie     " + Bar(Tired) + "\r\n" +
                   (Life.NeedsOn ? "Głód          " + Bar(Hunger) + "\r\n" +
                                   "Nuda          " + Bar(Bored) + "\r\n" +
                                   "Zimno         " + Bar(Cold) + "\r\n" +
                                   "Brud          " + Bar(Dirty) + "\r\n" : "") +
                   "Przywiązanie do Ciebie  " + Bar(UserBond) + "\r\n" +
                   (Life.TrickName(Trick) != null ? "Sztuczka: " + Life.TrickName(Trick) + "  " + Bar(TrickSkill) + "\r\n" : "") +
                   (string.IsNullOrEmpty(FavSong) ? "" : "Ulubiony utwór: " + FavSong + "\r\n") +
                   (FavSpot >= 0 ? "Ulubione miejsce: " + Life.SpotName(FavSpot) + "\r\n" : "") +
                   "Pogłaskany: " + PetsGiven + " razy,  zjedzone jabłka: " + ApplesEaten;
        }
    }

    // ------------------------------------------------------- jablko
    class Apple : AlphaForm
    {
        public static readonly List<Apple> All = new List<Apple>();
        static readonly string[] art =
        {
            "....G.LL..",
            "....GLLL..",
            "..RRGRRR..",
            ".RRWRRRRR.",
            "RRWRRRRRRR",
            "RRWRRRRRRR",
            "RRRRRRRRRR",
            "RRRRRRRRRD",
            ".RRRRRRRD.",
            "..RRDRRD..",
        };

        public int CX, Y;            // srodek i "stopy" jablka
        public bool Landed;
        public IPet EatenBy;
        public IPet SharedWith; public int SharedUntil;      // dzielenie sie jablkiem z przyjacielem
        public int Bites;            // 0..3
        public int LandedAt;
        public readonly HashSet<IPet> Noticed = new HashSet<IPet>();
        Support sup;
        double vy, fy;
        readonly int k;
        readonly Timer timer;
        int fade = 255;

        public Apple(int cx, int top, int k)
        {
            this.k = k;
            CX = cx; fy = top; Y = top;
            Text = "jabłko";
            timer = new Timer { Interval = 30 };
            timer.Tick += (s, e) => Step();
            All.Add(this);
            FormClosed += (s, e) => { timer.Stop(); All.Remove(this); };
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }

        public void Start() { Show(); Redraw(); timer.Start(); }

        Bitmap Make()
        {
            var b = new Bitmap(10 * k, 10 * k, PixelFormat.Format32bppArgb);
            if (Przedmioty.Has("owoc-jablko"))
            {
                using (var g = Graphics.FromImage(b))
                {
                    float aw = 10 * k * 163f / 188;              // rysunkowe jablko; ugryzienia wycinaja polkola z prawej strony
                    Przedmioty.Draw(g, "owoc-jablko", new RectangleF((10 * k - aw) / 2, 0, aw, 10 * k));
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                    using (var clear = new SolidBrush(Color.Transparent))
                        for (int i = 0; i < Bites && i < 3; i++)
                        {
                            float r = 2.0f * k, bx = 10 * k - 0.4f * k, by = (3.4f + i * 2.5f) * k;     // kolejne kesy od gory
                            g.FillEllipse(clear, bx - r, by - r, r * 2, r * 2);
                        }
                }
                return b;
            }
            using (var g = Graphics.FromImage(b))
                for (int y = 0; y < 10; y++)
                    for (int x = 0; x < 10; x++)
                    {
                        // ugryzienia zjadaja jablko od prawej strony
                        if (Bites > 0 && x >= 10 - Bites * 3 + (y % 3 == 1 ? 1 : 0) && y >= 2) continue;
                        Color c;
                        switch (art[y][x])
                        {
                            case 'R': c = Color.FromArgb(205, 30, 40); break;
                            case 'D': c = Color.FromArgb(140, 18, 28); break;
                            case 'W': c = Color.FromArgb(255, 150, 140); break;
                            case 'G': c = Color.FromArgb(95, 60, 30); break;
                            case 'L': c = Color.FromArgb(70, 160, 60); break;
                            default: continue;
                        }
                        using (var br = new SolidBrush(c)) g.FillRectangle(br, x * k, y * k, k, k);
                    }
            return b;
        }

        Bitmap bmp;
        int bmpBites = -1;

        void Redraw()
        {
            if (bmpBites != Bites) { if (bmp != null) bmp.Dispose(); bmp = Make(); bmpBites = Bites; }
            Draw(bmp, (byte)fade, CX - 5 * k, Y - 10 * k);
        }

        // jedzenie: jablko lezy tuz przed pyszczkiem jedzacego i jest rysowane przed nim
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hgt, uint flags);
        public void ToMouth(IPet e)
        {
            if (IsDisposed || !Landed) return;
            CX = e.CX + e.Facing * (int)(e.BodyWidth * 0.42);
            Redraw();
            SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13);
        }
        public void Bite()
        {
            Bites++;
            if (Bites >= 4) { Close(); return; }
            Redraw();
        }

        void Step()
        {
            if (!Landed)
            {
                int old = Y;
                vy = Math.Min(vy + 0.8 * k / 3.0, 9 * k);
                fy += vy;
                Y = (int)fy;
                var l = Ground2.FindLanding(null, CX, old, Y, true);
                if (l != null) { Y = l.Y; fy = Y; sup = l; Landed = true; LandedAt = Environment.TickCount; vy = 0; }
                else if (Y > SystemInformation.VirtualScreen.Bottom + 50) { Close(); return; }
            }
            else
            {
                int dx, nf;
                if (Ground2.Validate(sup, CX, Y, out dx, out nf)) { CX += dx; Y = nf; }
                else { Landed = false; sup = null; }
                // nikt nie zjadl przez minute - jablko znika
                if (EatenBy == null && Environment.TickCount - LandedAt > 60000) fade -= 8;
                if (fade <= 0) { Close(); return; }
            }
            Redraw();
        }
    }

    // ------------------------------------------------------- koordynator "zycia"
    partial class Life
    {
        readonly Dictionary<IPet, Traits> traits = new Dictionary<IPet, Traits>();
        readonly Dictionary<long, double> affinity = new Dictionary<long, double>();
        readonly Dictionary<IPet, int> reactCd = new Dictionary<IPet, int>();
        readonly Dictionary<IPet, List<int>> clicks = new Dictionary<IPet, List<int>>();
        readonly Dictionary<IPet, Point> lastDragPos = new Dictionary<IPet, Point>();
        readonly Dictionary<IPet, int> dragDir = new Dictionary<IPet, int>();
        readonly Dictionary<IPet, int> shakeCount = new Dictionary<IPet, int>();
        readonly HashSet<IPet> cursorInside = new HashSet<IPet>();
        readonly Dictionary<IPet, KeyValuePair<IPet, int>> following = new Dictionary<IPet, KeyValuePair<IPet, int>>();
        readonly Dictionary<IPet, int> lonely = new Dictionary<IPet, int>();
        readonly Dictionary<IPet, int> nudge = new Dictionary<IPet, int>();
        static readonly Random rnd = new Random();
        Point lastCursor;
        int partyCd, lastTick = Environment.TickCount;
        bool userAway;
        readonly HashSet<IPet> zNudow = new HashSet<IPet>();      // zasnely z nudow pod nieobecnosc czlowieka (tylko je budzi powrot)
        public int ScaleK = 3;
        public static bool DemoApples;
        int nextDemo = Environment.TickCount + 15000;

        [StructLayout(LayoutKind.Sequential)] struct LASTINPUTINFO { public uint cbSize, dwTime; }
        [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUTINFO p);

        static int IdleSeconds()
        {
            var li = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO)) };
            if (!GetLastInputInfo(ref li)) return 0;
            return (int)((uint)Environment.TickCount - li.dwTime) / 1000;
        }

        public static bool Night { get { int h = DateTime.Now.Hour; return h >= 23 || h < 6; } }

        public Traits Of(IPet p)
        {
            Traits t;
            if (!traits.TryGetValue(p, out t))
            {
                t = FromMemory(p);
                bool remembered = t != null;
                if (t == null) { t = Traits.Random(rnd); t.Kind = Kind(p); Psy.Profile(t,rnd); }
                traits[p] = t;
                p.SetSpeed(t.SpeedMul);
                if (t.Baby && Host != null) Host.SetBaby(p, true);
                if (remembered) ApplyPendingBonds();
                Social.Log((remembered ? "wraca z pamieci: " : "nowy charakter: ") + p + " = " + t.Name + " (" + t.Label + ")");
            }
            return t;
        }

        static long Key(IPet a, IPet b)
        {
            long ha = (uint)a.GetHashCode(), hb = (uint)b.GetHashCode();
            return ha < hb ? (ha << 32) | hb : (hb << 32) | ha;
        }

        public double Affinity(IPet a, IPet b) { double v; return affinity.TryGetValue(Key(a, b), out v) ? v : 0; }

        public void Bond(IPet a, IPet b, double d)
        {
            double v = Math.Max(-1, Math.Min(1, Affinity(a, b) + d));
            affinity[Key(a, b)] = v;
        }

        public void Cheer(IPet p, double d) { var t = Of(p); t.Happy = Math.Max(0, Math.Min(1, t.Happy + d)); }

        public string Friends(IPet p, List<IPet> all)
        {
            var l = all.Where(o => o != p && o.Alive)
                       .Select(o => new { o, a = Affinity(p, o) })
                       .Where(x => Math.Abs(x.a) >= 0.15)
                       .OrderByDescending(x => x.a).ToList();
            if (l.Count == 0) return "Jeszcze nikogo dobrze nie zna.";
            var me = Of(p);
            return string.Join("\r\n", l.Select(x => (x.a > 0 ? "♥ " : "✗ ") + Of(x.o).Name + " (" + Kind(x.o) + ")  " +
                (me.Parents.Contains(Of(x.o).Name) ? "rodzic, " : Of(x.o).Parents.Contains(me.Name) ? "dziecko, " : "") +
                (x.a > 0.6 ? "najlepszy przyjaciel" : x.a > 0.3 ? "przyjaciel" : x.a > 0 ? "kolega" : x.a > -0.4 ? "nie przepada" : "wróg")));
        }

        public static string Kind(IPet p) { var s = p.ToString(); int i = s.LastIndexOf('@'); return i > 0 ? s.Substring(0, i) : s; }

        bool Ready(IPet p, int now) { int t; return !reactCd.TryGetValue(p, out t) || now - t >= 0; }
        void Rest(IPet p, int now, int ms) { reactCd[p] = now + ms; }

        // ------------------------------------------------- klikniecie = glaskanie
        public void Clicked(IPet p, List<IPet> all)
        {
            EmoteBubble.OdUzytkownika(p);
            int now = Environment.TickCount;
            if (GrudgeBlocks(p)) return;
            if (SoulRefuses(p)) return;
            List<int> l;
            if (!clicks.TryGetValue(p, out l)) clicks[p] = l = new List<int>();
            l.Add(now);
            l.RemoveAll(t => now - t > 3000);
            var tr = Of(p);
            if (l.Count >= 4)
            {
                EmoteBubble.Show(p, "anger");
                Cheer(p, -0.12);
                Social.Log("za duzo glaskania: " + tr.Name + " sie zlosci");
                l.Clear();
                return;
            }
            tr.PetsGiven++;
            Fun(p, 0.1);
            var gx = p as XmlPet;                                   // drapanie za uchem / merdanie (gdy zwierzak ma takie klatki)
            if (gx != null && !gx.Dragged && !gx.Sleeping)
            {
                string g = gx.Has("scratch_get") && rnd.Next(100) < 55 ? "scratch_get" : gx.Has("tailwag") && rnd.Next(100) < 60 ? "tailwag" : null;
                if (g != null) { Lenie gl; if (lenie.TryGetValue(p, out gl) && gl.Pose != null) { gl.Extra = g; gl.ExtraEnd = now + 2500; } gx.PlayFor(g, 2500); }
            }
            if (PraiseTrick(p, now)) { Cheer(p, 0.1); return; }      // klikniecie tuz po sztuczce = pochwala
            Cheer(p, 0.08);
            EmoteBubble.Show(p, tr.Happy > 0.85 ? "star" : "heart");
            Dzwieki.Voice(Kind(p));
            Social.Log("glaskanie: " + tr.Name);
            // zazdrosc: towarzyski sasiad tez chce
            foreach (var o in all)
            {
                if (o == p || !o.Free || !SameLevel(o, p) || Math.Abs(o.CX - p.CX) > 450) continue;
                if (Of(o).Social > 0.55 && rnd.Next(100) < 40)
                {
                    o.WalkTowards(Math.Sign(p.CX - o.CX));
                    EmoteBubble.Show(o, Of(o).Happy < 0.4 ? "anger" : "?");
                    Social.Log("zazdrosc: " + Of(o).Name + " tez chce glaskania");
                    break;
                }
            }
        }

        static bool SameLevel(IPet a, IPet b) { return Math.Abs(a.Feet - b.Feet) <= 6; }

        // ------------------------------------------------- co tick koordynatora
        public void Tick(List<IPet> all, Func<IPet, bool> busy) { long _t = Perf.Start(); TickCore(all, busy); Perf.Stop("life", _t); }
        public void TickCore(List<IPet> all, Func<IPet, bool> busy)
        {
            int now = Environment.TickCount;
            double dt = Math.Max(0, Math.Min(1000, now - lastTick)) / 1000.0;
            lastTick = now;
            foreach (var p in all) Of(p);
            Cleanup(all);
            K("SenTick", () => SenTick(all, now, busy));
            var busy0 = busy; busy = q => busy0(q) || spac.ContainsKey(q);      // w drodze do spania nic go nie zaczepia

            K("Needs", () => Needs(all, dt, now, busy));
            K("LenistwoTick", () => LenistwoTick(all, now, busy));
            K("Shake", () => Shake(all));
            K("CursorReactions", () => CursorReactions(all, now, busy));
            K("Apples", () => Apples(all, now, busy));
            K("UserPresence", () => UserPresence(all, now, busy));
            K("Follow", () => Follow(all, now, busy));
            K("Party", () => Party(all, now, busy));
            K("Balls", () => Balls(all, now, busy));
            K("Music", () => Music(all, now, busy));
            K("Extras", () => Extras(all, now, busy));
            K("SoulTick", () => SoulTick(all, now, busy));
            K("ApplesBelow", () => ApplesBelow(all, now, busy));
            K("Growing", () => Growing(all));
            K("FamilyTick", () => FamilyTick(all, now, busy));
            K("DomoweTick", () => DomoweTick(all, now, busy));
            K("AutoSave", () => AutoSave(all, now));
            if (DemoApples && now - nextDemo >= 0 && all.Count > 0)
            {
                nextDemo = now + 30000;
                DropApple(all[rnd.Next(all.Count)].CX + rnd.Next(-250, 250));
            }
        }

        // jeden podsystem z bledem nie wylacza pozostalych: wpis do owieczka-blad.txt i dalej
        static void K(string co, Action a) { try { a(); } catch (Exception ex) { Bledy.Zapisz(co, ex); } }

        void Cleanup(List<IPet> all)
        {
            if (traits.Count <= all.Count) return;
            foreach (var p in traits.Keys.ToList())
                if (!p.Alive) { SoulDeparted(p, traits[p]); traits.Remove(p); following.Remove(p); lonely.Remove(p); reactCd.Remove(p); }
        }

        // zmeczenie, sen, humor
        void Needs(List<IPet> all, double dt, int now, Func<IPet, bool> busy)
        {
            foreach (var p in all)
            {
                var t = Of(p);
                if (p.Sleeping)
                {
                    t.Tired = Math.Max(0, t.Tired - dt / 180);     // regeneracja wolniej: sen trwa minuty, nie sekundy
                    t.Happy += (0.6 - t.Happy) * dt / 120;     // sen poprawia humor
                    Dream(p, all, now);
                    continue;
                }
                // pelne zmeczenie po ok. 4-12 minutach czuwania, w nocy dwa razy szybciej
                double rate = (0.3 + (1 - t.Energy) * 0.9) / 400 * TiredMul(p);
                t.Tired = Math.Min(1, t.Tired + dt * rate);
                t.Happy += (MoodTarget(t) + DayBias(t) - t.Happy) * dt / 300;        // humor powoli wraca do poziomu, na jaki pozwalaja potrzeby (i humor dnia)
                if (!p.Free || busy(p) || errands.ContainsKey(p)) continue;      // w drodze do czegos najpierw dochodzi
                if (t.Tired >= 1 && rnd.Next(100) < 8)
                {
                    if (IdzSpac(p, Sen.Zwykly, "zmeczenie")) continue;
                    if (!p.Sleeping && !szukaSnu.Contains(p) && !Prowadzony(p) && MiejsceDoSnuWolne(p)) t.Tired = 0.5;      // zwierzak bez animacji snu - po prostu odpoczal
                }
                else if (t.Tired > ProgSennosci && Cd(p, "sen-wczesny", now, 30000)) IdzSpac(p, Sen.Wczesny, "senny");     // legowisko w zasiegu: idzie wczesniej
            }
        }

        // potrzasanie podczas przeciagania -> zawroty glowy
        void Shake(List<IPet> all)
        {
            foreach (var p in all)
            {
                if (!p.Dragged) { lastDragPos.Remove(p); continue; }
                Point c = new Point(p.CX, p.TopY);
                Point o;
                if (lastDragPos.TryGetValue(p, out o))
                {
                    int dx = c.X - o.X;
                    if (Math.Abs(dx) > 25)
                    {
                        int d = Math.Sign(dx), pd;
                        if (dragDir.TryGetValue(p, out pd) && pd != d)
                        {
                            int n; shakeCount.TryGetValue(p, out n);
                            shakeCount[p] = n + 1;
                            if (n + 1 == 4) EmoteBubble.Show(p, "spiral");
                        }
                        dragDir[p] = d;
                    }
                }
                else { shakeCount[p] = 0; dragDir.Remove(p); }
                lastDragPos[p] = c;
            }
        }

        // wywolywane, gdy przeciagany zwierzak wyladowal
        public void Dropped(IPet p)
        {
            int n;
            if (shakeCount.TryGetValue(p, out n) && n >= 4)
            {
                p.Dizzy();
                EmoteBubble.Show(p, "spiral");
                Cheer(p, -0.1);
                grudgeUntil[p] = Environment.TickCount + 300000;     // uraza na 5 minut
                Social.Log("potrzasniety, kreci mu sie w glowie: " + Of(p).Name);
            }
            shakeCount[p] = 0;
        }

        // ------------------------------------------------- kursor myszy
        void CursorReactions(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            Point c = Cursor.Position;
            int speed = Math.Abs(c.X - lastCursor.X) + Math.Abs(c.Y - lastCursor.Y);
            lastCursor = c;
            if (Control.MouseButtons != MouseButtons.None) return;
            foreach (var p in all)
            {
                int dx = c.X - p.CX;
                bool inside = Math.Abs(dx) < p.BodyWidth * 1.4 && c.Y > p.TopY - p.BodyWidth && c.Y < p.Feet + 10;
                bool was = cursorInside.Contains(p);
                if (inside) cursorInside.Add(p); else cursorInside.Remove(p);
                if (Grudged(p) || cursorTagUntil != 0 || p.Sleeping) continue;          // kursor nie budzi spiacych
                if (!inside || was || !p.Free || busy(p) || !Ready(p, now)) continue;
                // kursor tuz nad zwierzakiem (np. najechanie, zeby kliknac) - bez reakcji, gdy prawie stoi
                var t = Of(p);
                int dir = dx >= 0 ? 1 : -1;
                Rest(p, now, 5000);
                if (t.Brave < 0.3 && speed > 15)
                {
                    p.Startle(-dir); EmoteBubble.Show(p, "!");
                    Social.Log("kursor: " + t.Name + " sie wystraszyl");
                }
                else if (t.Playful > 0.6 && speed > 25 && rnd.Next(100) < 70)
                {
                    p.HopOver(dir, Math.Abs(dx) + p.BodyWidth / 3);
                    EmoteBubble.Show(p, "star");
                    Social.Log("kursor: " + t.Name + " poluje na kursor");
                }
                else if (t.Curious > 0.5)
                {
                    p.FaceTo(dir); p.WalkTowards(dir); EmoteBubble.Show(p, "?");
                    Social.Log("kursor: " + t.Name + " zaciekawiony");
                }
                else if (rnd.Next(100) < 40)
                {
                    p.FaceTo(dir); EmoteBubble.Show(p, t.Happy > 0.6 ? "heart" : "?");
                }
            }
        }

        // ------------------------------------------------- jablka
        public void DropApple(int cx)
        {
            var vs = SystemInformation.VirtualScreen;
            cx = Math.Max(vs.Left + 20, Math.Min(vs.Right - 20, cx));
            lastAppleDay = DateTime.Today; Excite();
            var a = new Apple(cx, Screen.FromPoint(new Point(cx, 0)).Bounds.Top - 10 * ScaleK, ScaleK);
            a.Start();
            Social.Log("jablko spada na x=" + cx);
        }

        void Apples(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            foreach (var a in Apple.All.ToList())
            {
                if (a.IsDisposed || !a.Landed) continue;
                if (a.EatenBy != null)
                {
                    var e = a.EatenBy;
                    if (!e.Alive || e.Dragged || !e.Grounded || Math.Abs(e.Feet - a.Y) > 6 || Math.Abs(e.CX - a.CX) > e.BodyWidth) { a.EatenBy = null; continue; }   // odszedl: przestaje jesc
                    int nd; nudge.TryGetValue(e, out nd);
                    if (now - nd >= 0)
                    {
                        nudge[e] = now + 1100;
                        a.ToMouth(e);
                        a.Bite();
                        e.Eat();
                        Dzwieki.Play("chrupanie", 600);
                        Note(e, "apple");
                        if (!a.IsDisposed && a.Bites == 1 && TryShare(a, e, all, now)) continue;
                        if (a.IsDisposed)
                        {
                            AteApple(e);
                            var t = Of(e);
                            if (!TryStash(e, t.Hunger)) Feed(e, 0.7);      // najedzony lis zakopuje jablko na pozniej
                            Fun(e, 0.1);
                            t.ApplesEaten++;
                            Cheer(e, 0.2);
                            t.Tired = Math.Max(0, t.Tired - 0.15);
                            EmoteBubble.Show(e, "heart");
                            Social.Log("zjadl jablko: " + t.Name);
                        }
                    }
                    continue;
                }
                IPet winner = null;
                foreach (var p in all)
                {
                    if (a.SharedWith != null && p != a.SharedWith && now - a.SharedUntil < 0) continue;
                    if (!p.Grounded || Math.Abs(p.Feet - a.Y) > 6 || p.Dragged) continue;
                    var t = Of(p);
                    int dx = a.CX - p.CX;
                    double range = 500 + t.Greedy * 900;
                    if (Math.Abs(dx) > range) continue;
                    if (p.Sleeping)
                    {
                        if (t.Greedy > 0.7 && Math.Abs(dx) < 500 && !a.Noticed.Contains(p))
                        { a.Noticed.Add(p); if (Obudz(p, "jablko", 1)) { EmoteBubble.Show(p, "!"); Social.Log("lakomczuch budzi sie na jablko: " + t.Name); } }
                        continue;
                    }
                    if (busy(p) || errands.ContainsKey(p) || carry.ContainsKey(p)) continue;          // w drodze gdzie indziej nie zjada mijanego jablka
                    if (Math.Abs(dx) <= Math.Max(8, p.BodyWidth / 4)) { winner = p; break; }
                    if (!a.Noticed.Contains(p)) { a.Noticed.Add(p); EmoteBubble.Show(p, "!"); }
                    int nd; nudge.TryGetValue(p, out nd);
                    if (now - nd < 0) continue;
                    nudge[p] = now + 700;
                    int d = Math.Sign(dx);
                    if (t.Greedy > 0.5) p.RunTowards(d); else p.WalkTowards(d);
                }
                if (winner != null)
                {
                    a.EatenBy = winner;
                    a.ToMouth(winner);
                    winner.Eat();
                    Dzwieki.Play("chrupanie", 600);
                    nudge[winner] = now + 900;
                    EmoteBubble.Show(winner, "star");
                    Social.Log("dopadl jablka: " + Of(winner).Name);
                    foreach (var o in a.Noticed)
                        if (o != winner && o.Alive && !o.Sleeping)
                        {
                            EmoteBubble.Show(o, Of(o).Greedy > 0.6 ? "anger" : "sweat");
                            Cheer(o, -0.05);
                            Bond(o, winner, Of(o).Greedy > 0.6 ? -0.1 : 0);
                            if (Of(o).Greedy > 0.6) Offend(o, winner, 0.35);        // lakomczuch sie obraza o sprzatniete sprzed nosa jablko
                        }
                }
            }
        }

        // ------------------------------------------------- nieobecnosc uzytkownika
        void UserPresence(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            int idle = IdleSeconds();
            if (idle > awayMax) awayMax = idle;
            if (idle > 180)
            {
                if (!userAway) { userAway = true; Social.Log("uzytkownika nie ma - zwierzaki sie nudza"); }
                foreach (var p in all)
                    if (p.Free && !busy(p) && !errands.ContainsKey(p) && rnd.Next(1000) < 6)
                    {
                        IdzSpac(p, Sen.Leniwy, "nuda");
                    }
            }
            else if (userAway && idle < 2)
            {
                userAway = false;
                Social.Log("uzytkownik wrocil - pobudka");
                Point c = Cursor.Position;
                IPet best = null;
                foreach (var p in all)
                {
                    // budzi tylko drzemiacych z nudow; zmeczony spioch (np. w lozku) spi dalej
                    if (p.Sleeping && zNudow.Contains(p) && Obudz(p, "powrot czlowieka", 0)) EmoteBubble.Show(p, "!");
                    else if (p.Free && !p.Sleeping) EmoteBubble.Show(p, "heart");
                    if (!p.Sleeping && (best == null || Of(p).Social > Of(best).Social)) best = p;
                }
                zNudow.Clear();
                // najbardziej towarzyski biegnie sie przywitac
                if (!SoulOn && best != null && Of(best).Social > 0.5 && best.Free && !Prowadzony(best)) { best.RunTowards(Math.Sign(c.X - best.CX)); EmoteBubble.Show(best, "heart"); }
                WelcomeBack(all, awayMax);
                awayMax = 0;
            }
        }

        // ------------------------------------------------- chodzenie za przyjacielem, samotnosc, humor
        public void Think(IPet p, List<IPet> all, int now)
        {
            var t = Of(p);
            // nastroj widac w dymkach
            if (rnd.Next(100) < 10)
            {
                if (t.Happy > 0.8) EmoteBubble.Show(p, "note");
                else if (t.Happy < 0.25) EmoteBubble.Show(p, rnd.Next(2) == 0 ? "anger" : "sweat");
                else if (t.Tired > 0.8) EmoteBubble.Show(p, "zzz");
            }
            IPet nearest = null, friend = null;
            int nd = int.MaxValue;
            double fa = 0.3;
            foreach (var o in all)
            {
                if (o == p || !o.Alive) continue;
                int d = Math.Abs(o.CX - p.CX) + Math.Abs(o.Feet - p.Feet);
                if (d < nd) { nd = d; nearest = o; }
                double a = Affinity(p, o);
                if (a > fa && SameLevel(o, p)) { fa = a; friend = o; }
            }
            // samotnosc: towarzyskie zwierzaki szukaja towarzystwa
            if (nearest != null && nd > 900)
            {
                int n; lonely.TryGetValue(p, out n);
                lonely[p] = ++n;
                if (n >= 3 && t.Social > 0.4 && p.Free)
                {
                    lonely[p] = 0;
                    EmoteBubble.Show(p, "?");
                    p.WalkTowards(Math.Sign(nearest.CX - p.CX));
                    Social.Log("samotny, szuka towarzystwa: " + t.Name);
                }
            }
            else lonely[p] = 0;
            // chodzenie krok w krok za przyjacielem
            if (friend != null && !friend.Sleeping && !following.ContainsKey(p) && p.Free && rnd.Next(100) < (int)(8 + t.Social * 15))
            {
                following[p] = new KeyValuePair<IPet, int>(friend, now + 9000 + rnd.Next(6000));
                Social.Log("idzie za przyjacielem: " + t.Name + " -> " + Of(friend).Name);
            }
            ThinkMore(p, all, now, friend);
        }

        void Follow(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            foreach (var kv in following.ToList())
            {
                IPet p = kv.Key, lead = kv.Value.Key;
                bool rodzic = Of(p).Baby && Of(p).Parents.Contains(Of(lead).Name);          // maluch za rodzicem: drzemka nie zrywa wiezi
                if (now - kv.Value.Value >= 0 || !p.Alive || !lead.Alive || (!rodzic && (p.Sleeping || lead.Sleeping || p.Dragged))) { following.Remove(p); continue; }
                if (p.Sleeping || lead.Sleeping || p.Dragged) continue;
                if (!p.Free || busy(p) || errands.ContainsKey(p) || !SameLevel(p, lead)) continue;
                int nd; nudge.TryGetValue(p, out nd);
                if (now - nd < 0) continue;
                nudge[p] = now + 900;
                int dx = lead.CX - p.CX;
                if (Math.Abs(dx) > p.BodyWidth * 1.3) { if (Math.Abs(dx) > 500) p.RunTowards(Math.Sign(dx)); else p.WalkTowards(Math.Sign(dx)); }
                else p.FaceTo(lead.Facing);
            }
        }

        public bool Following(IPet p) { return following.ContainsKey(p); }

        // ------------------------------------------------- impreza: 3+ zwierzaki w kupce
        void Party(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (now - partyCd < 0 || all.Count < 3) return;
            foreach (var p in all)
            {
                if (!p.Free || p.Sleeping) continue;
                var group = all.Where(o => o.Free && !o.Sleeping && !busy(o) && SameLevel(o, p) && Math.Abs(o.CX - p.CX) < 260).ToList();
                if (group.Count < 3) continue;
                partyCd = now + 90000;
                int mid = (int)group.Average(o => o.CX);
                int i = 0;
                foreach (var o in group)
                {
                    o.FaceTo(Math.Sign(mid - o.CX));
                    o.Greet();
                    EmoteBubble.Show(o, (i++ % 2) == 0 ? "note" : "star");
                    Cheer(o, 0.15);
                    foreach (var o2 in group) if (o2 != o) Bond(o, o2, 0.05);
                }
                Social.Log("impreza! " + string.Join(", ", group.Select(o => Of(o).Name)));
                Excite();
                StartTower(group, now);
                return;
            }
        }
    }
}
