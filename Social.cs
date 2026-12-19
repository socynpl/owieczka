// Relacje miedzy zwierzakami: spotkania, berek, wskakiwanie na plecy, przytulanie,
// reakcje na przeciaganie myszka, dymki z emocjami.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace Owieczka
{
    // Wspolne "API" kazdego zwierzaka, z ktorego korzysta koordynator.
    interface IPet
    {
        int CX { get; }
        int Feet { get; }
        int TopY { get; }            // gorna krawedz grzbietu (do wskakiwania na plecy)
        int BodyWidth { get; }
        int Facing { get; }          // +1 w prawo, -1 w lewo
        bool Free { get; }           // stoi na ziemi i mozna mu przerwac zajecie
        bool Grounded { get; }
        bool Alive { get; }
        bool Dragged { get; }
        bool Dropped { get; }        // spada, bo czlowiek wypuscil go z reki
        bool Sleeping { get; }
        bool IsSheep { get; }
        IPet SupportMount { get; }   // na czyich plecach stoi (albo null)
        void FaceTo(int dir);
        void Greet();
        void TurnAround();
        void HopOver(int dir, int distance);
        void Startle(int awayDir);
        void WalkTowards(int dir);
        void RunTowards(int dir);
        void Doze();
        void Cuddle();
        bool JumpOnto(IPet other);
        bool TryInteract(IPet other);   // reakcje zdefiniowane w pliku XML (<interact>)
        void WakeUp();
        void Eat();
        void Dizzy();
        void BreakFree();               // wyrywa sie z reki czlowieka (konczy przeciaganie)
        void SetSpeed(double mul);      // mnoznik predkosci chodzenia (z charakteru)
        void Bop();                     // maly podskok w miejscu (taniec)
        void KickMove();
        bool Play(string name);         // dowolna animacja z pliku (sniff, look, wait, review, stomp, wave, curl...)
        bool LeapTo(int cx, int feetY);  // skok na krawedz powyzej
        Support Standing { get; }       // na czym stoi (do neonowego podswietlenia)                // animacja kopniecia pilki (jesli zwierzak ja ma)
    }

    static class Ledges
    {
        public static readonly Random Rnd = new Random();
    }

    // ------------------------------------------------------- dymki z emocjami
    class EmoteBubble : AlphaForm
    {
        public static IEnumerable<string> Kinds { get { return icons.Keys; } }
        static readonly Dictionary<string, string[]> icons = new Dictionary<string, string[]>
        {
            { "heart", new[] { ".RR.RR.", "RRRRRRR", "RRRRRRR", ".RRRRR.", "..RRR..", "...R..." } },
            { "!",     new[] { "..KK..", "..KK..", "..KK..", "..KK..", "......", "..KK.." } },
            { "?",     new[] { ".KKKK.", "KK..KK", "...KK.", "..KK..", "......", "..KK.." } },
            { "note",  new[] { "..KKKK", "..K..K", "..K..K", "KKK.KK", "KKK.KK", "...KKK" } },
            { "anger", new[] { "R.R..R.R", ".RR..RR.", "........", "........", ".RR..RR.", "R.R..R.R" } },
            { "zzz",   new[] { "BBBB....", "..B.....", ".B..BBB.", "BBBB..B.", "....B...", "....BBB." } },
            { "sweat", new[] { "...B..", "..BB..", ".BBBB.", ".BBBB.", "..BB.." } },
            { "star",  new[] { "...Y...", "..YYY..", "YYYYYYY", ".YYYYY.", ".YY.YY.", "Y.....Y" } },
            { "spiral",new[] { ".PPPPP.", "P.....P", "P.PPP.P", "P.P.P.P", "P.P...P", "P.PPPP." } },
            { "apple", new[] { "...G...", ".RRGRR.", "RRRRRRR", "RRRRRRR", ".RRRRR.", "..R.R.." } },
            { "snow",  new[] { "B..B..B", ".B.B.B.", "..BBB..", "BBBBBBB", "..BBB..", ".B.B.B.", "B..B..B" } },
            { "gift",  new[] { ".Y...Y.", "..Y.Y..", "RRRYRRR", "RRRYRRR", "YYYYYYY", "RRRYRRR", "RRRYRRR" } },
            { "cake",  new[] { "...Y...", "...R...", ".PPPPP.", ".KPKPK.", "RRRRRRR", "YYYYYYY", "RRRRRRR" } },
            { "boom",  new[] { "Y..R..Y", ".Y.R.Y.", "..YYY..", "RRY.YRR", "..YYY..", ".Y.R.Y.", "Y..R..Y" } },
            { "moon",  new[] { "..YYY..", ".YY....", "YY.....", "YY.....", "YY.....", ".YY....", "..YYY.." } },
            { "kiss",  new[] { ".RR.RR.", "RRRRRRR", "KKKKKKK", "RRRRRRR", ".RRRRR." } },
            { "hug",   new[] { "RR.RR.NN.NN", "RRRRR.NNNNN", ".RRR...NNN.", "..R.....N.." } },
            { "blush", new[] { ".K...K.", "K.K.K.K", ".......", "NN...NN", "NN...NN" } },
            { "stink", new[] { ".G..G..G.", "G..G..G..", ".G..G..G.", "..G..G..G", ".G..G..G." } },
            { "pee",   new[] { "...Y..", "..YY..", ".YYYY.", "YYYYYY", "YYYYYY", ".YYYY." } },
            { "poop",  new[] { "....O..", "...O...", "..OOO..", ".OOOOO.", "OOOOOOO" } },
            { "coin",  new[] { ".YYYYY.", "YYOOOYY", "YYOYYYY", "YYOYYYY", "YYOOOYY", ".YYYYY." } },
            { "stick", new[] { "......O", ".....O.", "..O.O..", "...O...", "..O....", ".O.....", "O......" } },
            { "stone", new[] { "..KKK..", ".KKKKK.", "KKKKKKK", "KKKKKKK", ".KKKKK." } },
            { "bone",  new[] { "KK...KK", "KKKKKKK", "KK...KK" } },
            { "seed",  new[] { "...G...", "..GG...", "...G...", "..OOO..", ".OOOOO.", "..OOO.." } },
            { "gem",   new[] { "..BBB..", ".BBBBB.", "BBBBBBB", ".BBBBB.", "..BBB..", "...B..." } },
            { "hungry",new[] { "K.K.K..", "K.K.K..", "KKKKK..", "..K....", "..K..RR", "..K.RRR", "..K..RR" } },
            { "ball",  new[] { "..RRR..", ".RRYRR.", "RRYYYRR", "RYYBYYR", "RRBBBRR", ".RBBBR.", "..RRR.." } },
            { "dots",  new[] { "........", "KK.KK.KK", "KK.KK.KK", "........" } },
            { "goal",  new[] { "KKKKKKK", "K.....K", "K.KKK.K", "K.K.K.K", "K.KKK.K", "K.....K", "KKKKKKK" } },
        };

        static readonly Dictionary<string, Bitmap> cache = new Dictionary<string, Bitmap>();
        public static int K = 3;

        // ---- rysunkowe ikony 48x48 (grafika\ikony-emocji.png wkompilowana do programu, atlas 8 x 4 w tej kolejnosci)
        static readonly string[] artOrder =
        {
            "heart", "!", "?", "note", "anger", "zzz", "sweat", "star",
            "spiral", "apple", "snow", "gift", "cake", "boom", "moon", "kiss",
            "hug", "blush", "stink", "pee", "poop", "coin", "stick", "stone",
            "bone", "seed", "gem", "hungry", "ball", "dots", "goal"
        };
        static Bitmap artAtlas; static bool artTried;
        static readonly Dictionary<string, Bitmap> artCache = new Dictionary<string, Bitmap>();
        // styl ikon w dymkach: 0 rysunkowe 48x48 (ikony-emocji.png), 1 pikselowe 16x16 (ikony-pikselowe.png, ta sama kolejnosc)
        public static readonly string[] IconStyleNames = { "Rysunkowe", "Pikselowe" };
        static int iconStyle;
        public static int IconStyle
        {
            get { return iconStyle; }
            set { int v = Math.Max(0, Math.Min(1, value)); if (v == iconStyle) return; iconStyle = v; artTried = false; artAtlas = null; artCache.Clear(); cache.Clear(); }
        }
        public static Bitmap Art(string kind)
        {
            if (!artTried)
            {
                artTried = true;
                try { using (var st = typeof(EmoteBubble).Assembly.GetManifestResourceStream(iconStyle == 1 ? "ikony-pikselowe.png" : "ikony-emocji.png")) if (st != null) artAtlas = new Bitmap(st); }
                catch (Exception) { artAtlas = null; }
            }
            if (artAtlas == null || kind == null) return null;
            Bitmap b;
            if (artCache.TryGetValue(kind, out b)) return b;
            int i = Array.IndexOf(artOrder, kind);
            if (i < 0) return null;
            int cs = iconStyle == 1 ? 16 : 48;
            b = artAtlas.Clone(new Rectangle((i % 8) * cs, (i / 8) * cs, cs, cs), PixelFormat.Format32bppArgb);
            artCache[kind] = b;
            return b;
        }

        // dymek z rysunkowa ikona: gladki, zaokraglony, z ogonkiem
        static Bitmap MakeArt(Bitmap art)
        {
            int ic = 9 * K, pad = 2 * K, bw = ic + pad * 2, bh = ic + pad * 2, tail = 3 * K;
            var b = new Bitmap(bw + 2, bh + tail + 2, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b))
            using (var path = new System.Drawing.Drawing2D.GraphicsPath())
            using (var pen = new Pen(Color.FromArgb(40, 36, 50), Math.Max(1.5f, K * 0.6f)))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.InterpolationMode = art.Width <= 16 ? System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor : System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                if (art.Width <= 16) g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                float r = 3.2f * K, x0 = 1, y0 = 1, x1 = bw - 1, y1 = bh - 1, cx = bw / 2f;
                path.AddArc(x0, y0, r * 2, r * 2, 180, 90);
                path.AddArc(x1 - r * 2, y0, r * 2, r * 2, 270, 90);
                path.AddArc(x1 - r * 2, y1 - r * 2, r * 2, r * 2, 0, 90);
                path.AddLine(cx + 1.4f * K, y1, cx, y1 + tail);
                path.AddLine(cx, y1 + tail, cx - 1.4f * K, y1);
                path.AddArc(x0, y1 - r * 2, r * 2, r * 2, 90, 90);
                path.CloseFigure();
                g.FillPath(Brushes.White, path);
                g.DrawPath(pen, path);
                g.DrawImage(art, new Rectangle(pad + 1, pad + 1, ic, ic));
            }
            return b;
        }

        static Bitmap Make(string kind)
        {
            Bitmap b;
            if (cache.TryGetValue(kind, out b)) return b;
            var art = Art(kind);
            if (art != null) { b = MakeArt(art); cache[kind] = b; return b; }
            var rows = icons[kind];
            int iw = 0;
            foreach (var r in rows) iw = Math.Max(iw, r.Length);
            int ih = rows.Length, pad = 2;
            int cw = iw + pad * 2, ch = ih + pad * 2;
            b = new Bitmap(cw * K, (ch + 2) * K, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b))
            using (var outline = new SolidBrush(Color.FromArgb(40, 36, 50)))
            {
                g.Clear(Color.Transparent);
                for (int y = 0; y < ch; y++)
                    for (int x = 0; x < cw; x++)
                    {
                        if ((x == 0 || x == cw - 1) && (y == 0 || y == ch - 1)) continue;   // zaokraglone rogi
                        bool edge = x == 0 || y == 0 || x == cw - 1 || y == ch - 1;
                        g.FillRectangle(edge ? (Brush)outline : Brushes.White, x * K, y * K, K, K);
                    }
                int tx = cw / 2;                                   // ogonek dymka
                g.FillRectangle(Brushes.White, tx * K, (ch - 1) * K, K, K);
                g.FillRectangle(outline, (tx - 1) * K, ch * K, K, K);
                g.FillRectangle(outline, (tx + 1) * K, ch * K, K, K);
                g.FillRectangle(Brushes.White, tx * K, ch * K, K, K);
                g.FillRectangle(outline, tx * K, (ch + 1) * K, K, K);
                for (int y = 0; y < ih; y++)
                    for (int x = 0; x < rows[y].Length; x++)
                    {
                        Color c;
                        switch (rows[y][x])
                        {
                            case 'R': c = Color.FromArgb(232, 52, 78); break;
                            case 'K': c = Color.FromArgb(40, 36, 50); break;
                            case 'B': c = Color.FromArgb(70, 120, 225); break;
                            case 'Y': c = Color.FromArgb(245, 190, 30); break;
                            case 'P': c = Color.FromArgb(150, 70, 200); break;
                            case 'G': c = Color.FromArgb(70, 150, 50); break;
                            case 'N': c = Color.FromArgb(255, 120, 170); break;
                            case 'O': c = Color.FromArgb(125, 75, 35); break;
                            default: continue;
                        }
                        using (var br = new SolidBrush(c)) g.FillRectangle(br, (x + pad) * K, (y + pad) * K, K, K);
                    }
            }
            cache[kind] = b;
            return b;
        }

        readonly IPet pet;
        readonly Bitmap bmp;
        readonly Timer timer;
        int age;

        EmoteBubble(IPet pet, string kind)
        {
            this.pet = pet;
            bmp = Make(kind);
            Text = "emotka";
            CacheBitmap = true;
            timer = new Timer { Interval = 30 };
            timer.Tick += (s, e) => Follow();
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }

        void Follow()
        {
            age += 30;
            if (age > 1700 || !pet.Alive) { timer.Stop(); Close(); return; }
            byte a = (byte)(age > 1400 ? 255 * (1700 - age) / 300 : 255);
            Draw(bmp, a, pet.CX - bmp.Width / 2 + 4 * K * pet.Facing, pet.TopY - bmp.Height - 2 * K);
        }

        static readonly Dictionary<IPet, EmoteBubble> active = new Dictionary<IPet, EmoteBubble>();
        public static void Hide(IPet p) { EmoteBubble old; if (p != null && active.TryGetValue(p, out old) && !old.IsDisposed) old.Close(); }
        public static Size IconSize(string kind)
        {
            if (Art(kind) != null) return new Size(8, 8);
            string[] rows; if (!icons.TryGetValue(kind ?? "", out rows)) rows = icons["?"];
            int w = 0; foreach (var r in rows) w = Math.Max(w, r.Length);
            return new Size(w, rows.Length);
        }
        public static void PaintIcon(Graphics g, string kind, int x0, int y0, int k)
        {
            var art = Art(kind);
            if (art != null)
            {
                var im = g.InterpolationMode;
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(art, new Rectangle(x0, y0, 8 * k, 8 * k));
                g.InterpolationMode = im;
                return;
            }
            string[] rows; if (!icons.TryGetValue(kind ?? "", out rows)) rows = icons["?"];
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                {
                    Color c;
                    switch (rows[y][x])
                    {
                        case 'R': c = Color.FromArgb(232, 52, 78); break;
                        case 'K': c = Color.FromArgb(40, 36, 50); break;
                        case 'B': c = Color.FromArgb(70, 120, 225); break;
                        case 'Y': c = Color.FromArgb(245, 190, 30); break;
                        case 'P': c = Color.FromArgb(150, 70, 200); break;
                        case 'G': c = Color.FromArgb(70, 150, 50); break;
                        case 'N': c = Color.FromArgb(255, 120, 170); break;
                        case 'O': c = Color.FromArgb(125, 75, 35); break;
                        default: continue;
                    }
                    using (var br = new SolidBrush(c)) g.FillRectangle(br, x0 + x * k, y0 + y * k, k, k);
                }
        }

        public static readonly Dictionary<IPet, KeyValuePair<string, int>> LastEmote = new Dictionary<IPet, KeyValuePair<string, int>>();

        // limit piktogramow (obserwacja: 15-30 na minute): najwyzej 1 na 8 s u zwierzaka i 1 na 2,5 s na calym ekranie.
        // Bez limitu: potrzeby (glod, pragnienie), prezenty, fajerwerki i reakcje na klikniecie czlowieka.
        static readonly HashSet<string> wazne = new HashSet<string> { "hungry", "sweat", "gift", "cake", "boom", "goal" };
        static readonly Dictionary<IPet, int> ostatniU = new Dictionary<IPet, int>();
        static readonly Dictionary<IPet, int> kliknietyO = new Dictionary<IPet, int>();
        static int ostatniEkran = Environment.TickCount - 10000;
        public static void OdUzytkownika(IPet p) { if (p != null) kliknietyO[p] = Environment.TickCount; }
        public static void Show(IPet p, string kind)
        {
            LastEmote[p] = new KeyValuePair<string, int>(kind, Environment.TickCount);
            if (p == null || !p.Alive || !icons.ContainsKey(kind) || SpeechBubble.Has(p)) return;
            int now = Environment.TickCount, t;
            bool zawsze = wazne.Contains(kind) || kliknietyO.TryGetValue(p, out t) && now - t < 3000;
            if (!zawsze && (now - ostatniEkran < 2500 || ostatniU.TryGetValue(p, out t) && now - t < 8000)) return;
            ostatniU[p] = now; ostatniEkran = now;
            if (ostatniU.Count > 200) { ostatniU.Clear(); kliknietyO.Clear(); }
            Social.Log("dymek: " + kind + " " + p + (zawsze ? " (wazny)" : ""));
            EmoteBubble old;
            if (active.TryGetValue(p, out old) && !old.IsDisposed) old.Close();
            var e = new EmoteBubble(p, kind);
            active[p] = e;
            e.FormClosed += (s, a) => { EmoteBubble cur; if (active.TryGetValue(p, out cur) && cur == e) active.Remove(p); };
            e.Show();
            e.Follow();
            e.timer.Start();
        }
    }

    // ------------------------------------------------------- koordynator
    class Social
    {
        readonly Func<List<IPet>> pets;
        readonly Timer timer;
        readonly Dictionary<long, int> pairCooldown = new Dictionary<long, int>();
        readonly Dictionary<IPet, int> petCooldown = new Dictionary<IPet, int>();
        readonly Dictionary<IPet, int> nextThink = new Dictionary<IPet, int>();
        readonly HashSet<IPet> wasDragged = new HashSet<IPet>();
        static readonly Random rnd = new Random();

        // berek
        IPet chaser, runner;
        int chaseUntil, chaseNudge, chaseSwaps, chaseGrace;

        public static string LogPath;
        public static void Log(string what)
        {
            Owieczka.Life.SoulLog(what);
            Lab.Log(what);
            if (LogPath == null) return;
            try { System.IO.File.AppendAllText(LogPath, DateTime.Now.ToString("HH:mm:ss.f") + "  " + what + "\r\n"); }
            catch (Exception) { }
        }

        public static Social Instance;
        public readonly Life Life = new Life();

        public static void Clicked(IPet p) { if (Instance != null) Instance.Life.Clicked(p, Instance.pets()); }
        public static void Thrown(IPet p, double speed) { if (Instance != null) Instance.Life.Thrown(p, speed); }

        public Social(Func<List<IPet>> pets)
        {
            Instance = this;
            this.pets = pets;
            timer = new Timer { Interval = 150 };
            timer.Tick += (s, e) => Tick();
            timer.Start();
        }

        static long Key(IPet a, IPet b)
        {
            long ha = (uint)a.GetHashCode(), hb = (uint)b.GetHashCode();
            return ha < hb ? (ha << 32) | hb : (hb << 32) | ha;
        }

        bool Ready(IPet p, int now)
        {
            int t;
            return !petCooldown.TryGetValue(p, out t) || now - t >= 0;
        }

        void Rest(IPet p, int now, int ms) { petCooldown[p] = now + ms; }

        static bool SameLevel(IPet a, IPet b) { return Math.Abs(a.Feet - b.Feet) <= 6; }

        bool InChase(IPet p) { return p == chaser || p == runner; }

        void Tick() { long _t = Perf.Start(); TickCore(); Perf.Stop("social", _t); }
        void TickCore()
        {
            int now = Environment.TickCount;
            var all = pets();
            all.RemoveAll(Lab.Holds);           // zwierzaki wstrzymane w laboratorium nie biora udzialu w zyciu

            FallMeter(all, now);
            DropWatch(all);
            DragReactions(all);
            ChaseTick(now);
            Life.Tick(all, p => InChase(p));
            if (all.Count < 2) return;

            // 1) spotkania par stojacych na tym samym poziomie
            for (int i = 0; i < all.Count; i++)
                for (int j = i + 1; j < all.Count; j++)
                {
                    IPet a = all[i], b = all[j];
                    if (InChase(a) || InChase(b) || !SameLevel(a, b)) continue;
                    int dx = b.CX - a.CX;
                    int reach = (int)((a.BodyWidth + b.BodyWidth) / 2 * 0.65);
                    if (Math.Abs(dx) > reach) continue;

                    // senne owieczki zarazaja sie spaniem
                    if (a.Sleeping != b.Sleeping)
                    {
                        IPet awake = a.Sleeping ? b : a;
                        if (awake.Free && !Life.Prowadzony(awake) && Ready(awake, now) && rnd.Next(100) < 3 && Life.Of(awake).Tired > 0.4)
                        {
                            Rest(awake, now, 20000);
                            if (Life.IdzSpac(awake, Life.Sen.Leniwy, "zaraza sennoscia")) Log("zaraza sennoscia: " + awake);      // wspolny wybor miejsca: przyjaciel obok ma punkty
                        }
                        continue;
                    }
                    if (a.Sleeping || b.Sleeping) continue;              // spiacy (np. dwoje na pietrowym lozku) sie nie spotykaja
                    if (!a.Free || !b.Free || !Ready(a, now) || !Ready(b, now) || Life.Following(a) && Life.Following(b)) continue;
                    if (Life.Prowadzony(a) || Life.Prowadzony(b)) continue;                     // idzie do miski, lozka, skrzyni - nie zaczepiamy
                    long key = Key(a, b);
                    int until;
                    if (pairCooldown.TryGetValue(key, out until) && now - until < 0) continue;

                    string what;
                    if (a.TryInteract(b) | b.TryInteract(a)) what = "interact z XML";
                    else what = React(a, b, dx);
                    if (what != null && (what.Contains("przytul") || Life.Fast && what.Contains("witani"))) Life.MaybeBaby(a, b, all);
                    if (what != null)
                    {
                        Log("spotkanie: " + Life.Of(a).Name + "/" + a + " + " + Life.Of(b).Name + "/" + b + " -> " + what + "  (sympatia " + Life.Affinity(a, b).ToString("0.00") + ")");
                        pairCooldown[key] = now + 90000 + rnd.Next(30000);   // ta sama para najwyzej co 1,5-2 min (obserwacja: 10 spotkan w 10 min)
                        Rest(a, now, 6000);
                        Rest(b, now, 6000);
                    }
                }

            // 2) myslenie: odwiedziny albo zabawa w berka
            foreach (var p in all)
            {
                int t;
                if (!nextThink.TryGetValue(p, out t)) { nextThink[p] = now + 3000 + rnd.Next(6000); continue; }
                if (now - t < 0) continue;
                var tr = Life.Of(p);
                nextThink[p] = now + (int)((9000 + rnd.Next(14000)) * (1.4 - tr.Energy * 0.8));   // spokojniej (bylo 5-14 s)
                if (!p.Free || p.Sleeping || !Ready(p, now) || InChase(p) || Life.Prowadzony(p)) continue;
                Life.Think(p, all, now);
                IPet best = null;
                int bestD = int.MaxValue;
                foreach (var o in all)
                {
                    if (o == p || o.Sleeping || !SameLevel(o, p) || !o.Alive) continue;
                    int d = Math.Abs(o.CX - p.CX);
                    int pc; if (pairCooldown.TryGetValue(Key(p, o), out pc) && now - pc < 0) d += 700;   // niedawno sie widzieli: chetniej ktos inny
                    if (d < bestD && d < 900 && d > p.BodyWidth) { bestD = d; best = o; }
                }
                if (best == null) continue;
                int r = rnd.Next(100);
                var tb = Life.Of(best);
                int chase = (int)(4 + (tr.Playful + tb.Playful) * 12 - tb.Tired * 10);
                int visit = chase + (int)(10 + tr.Social * 40 + Life.Affinity(p, best) * 20);
                if (r < chase && chaser == null && best.Free && !best.Sleeping && !Life.Prowadzony(best))
                {
                    chaser = p; runner = best; chaseUntil = now + 12000; chaseSwaps = 0; chaseNudge = 0; chaseGrace = now + 800;
                    EmoteBubble.Show(p, "!"); EmoteBubble.Show(best, "!");
                    Log("berek: " + p + " goni " + best);
                }
                else if (r < visit)
                {
                    p.WalkTowards(Math.Sign(best.CX - p.CX));
                    Log("idzie do kolegi: " + p + " -> " + best);
                }
            }

            if (petCooldown.Count > 300) { petCooldown.Clear(); nextThink.Clear(); pairCooldown.Clear(); }
        }

        // Zwraca opis reakcji albo null. Zalezy od charakterow i od tego, jak sie lubia.
        string React(IPet a, IPet b, int dx)
        {
            int toB = dx >= 0 ? 1 : -1;            // kierunek od a do b
            bool aFacesB = a.Facing == toB, bFacesA = b.Facing == -toB;
            int r = rnd.Next(100);
            int jumpDist = (a.BodyWidth + b.BodyWidth) / 2 + Math.Max(a.BodyWidth, b.BodyWidth) / 2;
            Traits ta = Life.Of(a), tb = Life.Of(b);
            double aff = Life.Affinity(a, b);
            string extra = Life.ReactExtra(a, b, toB, aff, r);       // obwachiwanie nieznajomych, pojedynek tupania
            if (extra != null) return extra;

            // wrogowie: foch, obrazone odwracanie sie
            if (aff < -0.35 && r < 70)
            {
                a.FaceTo(-toB); b.FaceTo(toB);
                EmoteBubble.Show(a, "anger"); EmoteBubble.Show(b, "anger");
                a.WalkTowards(-toB); b.WalkTowards(toB);
                Life.Cheer(a, -0.05); Life.Cheer(b, -0.05);
                return "foch, nie lubia sie";
            }
            // najlepsi przyjaciele: najczesciej sie przytulaja
            if (aff > 0.5 && r < 45)
            {
                a.FaceTo(toB); b.FaceTo(-toB); a.Cuddle(); b.Cuddle();
                EmoteBubble.Show(a, "heart"); EmoteBubble.Show(b, "heart");
                Life.Bond(a, b, 0.05); Life.Cheer(a, 0.1); Life.Cheer(b, 0.1);
                return "przyjaciele sie przytulaja";
            }
            // samotnik nie ma ochoty na towarzystwo
            if ((ta.Social < 0.25 || tb.Social < 0.25) && r < 35)
            {
                IPet loner = ta.Social < tb.Social ? a : b;
                loner.TurnAround(); EmoteBubble.Show(loner, "sweat");
                return "samotnik odchodzi";
            }
            // zmeczony zwierzak tylko ziewa
            if ((ta.Tired > 0.8 || tb.Tired > 0.8) && r < 40)
            {
                IPet sleepy = ta.Tired > tb.Tired ? a : b;
                EmoteBubble.Show(sleepy, "zzz");
                return "zbyt spiacy na zabawe";
            }

            if (aFacesB && bFacesA)
            {
                int greet = (int)(15 + (ta.Social + tb.Social) * 12 + aff * 15);
                int cuddle = greet + (int)(5 + aff * 20 + (ta.Social + tb.Social) * 5);
                int hop = cuddle + (int)(5 + ta.Playful * 15);
                int ride = hop + (int)(4 + ta.Playful * 10 + ta.Brave * 6);
                if (r < greet) { a.FaceTo(toB); b.FaceTo(-toB); a.Greet(); b.Greet(); EmoteBubble.Show(a, "heart"); EmoteBubble.Show(b, "heart"); Life.Bond(a, b, 0.1); return "powitanie"; }
                if (r < cuddle) { a.FaceTo(toB); b.FaceTo(-toB); if (!Life.HugWithArms(a, b)) { a.Cuddle(); b.Cuddle(); } EmoteBubble.Show(a, "heart"); EmoteBubble.Show(b, "heart"); Life.Bond(a, b, 0.15); Life.Cheer(a, 0.08); Life.Cheer(b, 0.08); return "przytulanie"; }
                if (r < hop) { a.HopOver(toB, jumpDist + Math.Abs(dx)); EmoteBubble.Show(a, "note"); Life.Bond(a, b, 0.03); return "przeskok"; }
                if (r < ride && a.JumpOnto(b)) { EmoteBubble.Show(a, "star"); EmoteBubble.Show(b, tb.Brave > 0.5 ? "note" : "sweat"); Life.Bond(a, b, tb.Brave > 0.5 ? 0.06 : -0.04); return "wskakuje na plecy"; }
                if (r < ride) { string inv = Life.Invite(a, b, toB); if (inv != null) return inv; }      // bez wskakiwania: zaproszenie do zabawy
                a.TurnAround(); b.TurnAround();
                EmoteBubble.Show(a, ta.Happy < 0.4 ? "anger" : "sweat");
                Life.Bond(a, b, -0.06);
                if (ta.Happy < 0.4) Life.Offend(a, b, 0.2); else if (tb.Happy < 0.4) Life.Offend(b, a, 0.2);
                return "zderzenie, zawracaja";
            }
            if (aFacesB || bFacesA)
            {
                IPet back = aFacesB ? a : b, front = aFacesB ? b : a;
                Traits tk = Life.Of(back), tf = Life.Of(front);
                int dir = aFacesB ? toB : -toB;   // kierunek ruchu podchodzacego
                int hop = (int)(10 + tk.Playful * 25);
                int ride = hop + (int)(6 + tk.Playful * 12 + tk.Brave * 6);
                int turn = ride + 12;
                int scare = turn + (int)(5 + (1 - tf.Brave) * 30);
                if (r < hop) { back.HopOver(dir, jumpDist + Math.Abs(dx)); EmoteBubble.Show(back, "note"); return "przeskok przez plecy"; }
                if (r < ride && back.JumpOnto(front)) { EmoteBubble.Show(back, "star"); EmoteBubble.Show(front, "?"); Life.Bond(a, b, 0.04); return "wskakuje na plecy"; }
                if (r < ride) { string inv = Life.Invite(back, front, dir); if (inv != null) return inv; }  // bez wskakiwania: zaproszenie do zabawy
                if (r < turn) { back.TurnAround(); EmoteBubble.Show(back, "?"); return "zawraca"; }
                if (r < scare) { front.Startle(dir); EmoteBubble.Show(front, "!"); Life.Bond(a, b, -0.03); Life.Cheer(front, -0.05); Life.Offend(front, back, 0.3); return "wystraszony ucieka"; }
                back.FaceTo(dir); front.FaceTo(-dir); back.Greet(); front.Greet();
                EmoteBubble.Show(back, "heart"); EmoteBubble.Show(front, "heart");
                Life.Bond(a, b, 0.1);
                return "powitanie";
            }
            if (r < 10 + (ta.Curious + tb.Curious) * 10)
            {
                a.FaceTo(toB); b.FaceTo(-toB); a.Greet(); b.Greet();
                EmoteBubble.Show(a, "?"); EmoteBubble.Show(b, "heart");
                Life.Bond(a, b, 0.05);
                return "odwracaja sie i witaja";
            }
            return null;
        }

        // berek na zyczenie (np. po przyjetym zaproszeniu do zabawy)
        public bool StartChase(IPet a, IPet b)
        {
            if (chaser != null || a == b || !a.Free || !b.Free || a.Sleeping || b.Sleeping || !SameLevel(a, b)) return false;
            int now = Environment.TickCount;
            chaser = a; runner = b; chaseUntil = now + 12000; chaseSwaps = 0; chaseNudge = 0; chaseGrace = now + 800;
            EmoteBubble.Show(a, "!"); EmoteBubble.Show(b, "!");
            Log("berek: " + a + " goni " + b);
            return true;
        }

        void ChaseTick(int now)
        {
            if (chaser == null) return;
            bool ok = chaser.Alive && runner.Alive && !chaser.Dragged && !runner.Dragged && now - chaseUntil < 0;
            if (ok && chaser.Grounded && runner.Grounded && !SameLevel(chaser, runner)) ok = false;
            if (!ok)
            {
                Log("berek: koniec");
                if (chaser.Alive) EmoteBubble.Show(chaser, "sweat");
                chaser = runner = null;
                return;
            }
            int dx = runner.CX - chaser.CX;
            int reach = (int)((chaser.BodyWidth + runner.BodyWidth) / 2 * 0.6);
            if (Math.Abs(dx) <= reach && chaser.Grounded && runner.Grounded && now - chaseGrace >= 0)
            {
                EmoteBubble.Show(chaser, "star");
                EmoteBubble.Show(runner, "!");
                if (chaseSwaps < 2 && rnd.Next(100) < 70)
                {
                    var t = chaser; chaser = runner; runner = t;
                    chaseSwaps++;
                    int away = runner.CX >= chaser.CX ? 1 : -1;
                    runner.RunTowards(away);            // nowy uciekajacy od razu biegnie
                    chaser.FaceTo(away);
                    chaseUntil = now + 9000;
                    chaseNudge = now + 1100;            // goniacy chwile odlicza
                    chaseGrace = now + 1500;
                    Log("berek: zlapany, zamiana rol");
                }
                else
                {
                    int d = dx >= 0 ? 1 : -1;
                    chaser.FaceTo(d); runner.FaceTo(-d);
                    chaser.Greet(); runner.Greet();
                    EmoteBubble.Show(chaser, "heart"); EmoteBubble.Show(runner, "heart");
                    Log("berek: koniec zabawy");
                    Life.Bond(chaser, runner, 0.15); Life.Cheer(chaser, 0.1); Life.Cheer(runner, 0.1);
                    Life.Of(chaser).Tired += 0.1; Life.Of(runner).Tired += 0.1;
                    Rest(chaser, now, 4000); Rest(runner, now, 4000);
                    chaser = runner = null;
                }
                return;
            }
            if (now - chaseNudge < 0) return;
            chaseNudge = now + 900;
            int toward = dx >= 0 ? 1 : -1;
            if (chaser.Grounded) chaser.RunTowards(toward);
            if (runner.Grounded) runner.RunTowards(toward);   // uciekajacy biegnie dalej od gonca
        }

        // Zrzucenie z reki z wysokosci boli: im wyzej, tym mocniej. Sam zwierzak z wysokosci schodzi powoli, wiec nie spada.
        readonly Dictionary<IPet, int[]> dropAir = new Dictionary<IPet, int[]>();
        void DropWatch(List<IPet> all)
        {
            foreach (var p in all)
            {
                bool air = p.Alive && !p.Grounded && !p.Dragged;
                int[] st;
                bool was = dropAir.TryGetValue(p, out st);
                if (air)
                {
                    if (!was) dropAir[p] = st = new[] { p.Feet, 0 };
                    st[0] = Math.Min(st[0], p.Feet);
                    if (p.Dropped) st[1] = 1;
                }
                else if (was)
                {
                    dropAir.Remove(p);
                    if (!p.Alive || p.Dragged || st[1] == 0) continue;
                    int drop = p.Feet - st[0], scr = Screen.PrimaryScreen.Bounds.Height;
                    if (drop < scr * 0.28) continue;
                    Log((drop > scr * 0.6 ? "zrzucony z bardzo wysoka: " : "zrzucony: ") + Life.Of(p).Name + " (" + drop + " px)");
                    var q = p; if (!q.Play("hurt")) { q.Dizzy(); EmoteBubble.Show(q, "spiral"); }      // guz, lezki i dzielny usmiech
                }
            }
            var gone = new List<IPet>(); foreach (var d in dropAir.Keys) if (!all.Contains(d)) gone.Add(d);
            foreach (var d in gone) dropAir.Remove(d);
        }

        // Pomiar upadkow (tylko z --log): czas i srednia predkosc spadania o ponad 150 px.
        readonly Dictionary<IPet, int[]> airborne = new Dictionary<IPet, int[]>();
        void FallMeter(List<IPet> all, int now)
        {
            if (LogPath == null) return;
            foreach (var p in all)
            {
                bool air = !p.Grounded && !p.Dragged;
                int[] st;
                bool was = airborne.TryGetValue(p, out st);
                if (air && !was) airborne[p] = new[] { now, p.Feet, p.Feet };
                else if (air && was) st[2] = Math.Min(st[2], p.Feet);           // najwyzszy punkt (skoki)
                else if (!air && was)
                {
                    airborne.Remove(p);
                    int drop = p.Feet - st[2], ms = now - st[0];
                    if (drop > 150 && ms > 0)
                        Log("PADA " + p + ": " + drop + " px w " + ms + " ms, srednio " + (drop * 1000 / ms) + " px/s");
                }
            }
        }

        void DragReactions(List<IPet> all)
        {
            foreach (var p in all)
            {
                if (p.Dragged && !wasDragged.Contains(p))
                {
                    wasDragged.Add(p);
                    foreach (var o in all)
                    {
                        if (o == p || !o.Free || Math.Abs(o.CX - p.CX) > 500) continue;
                        o.FaceTo(Math.Sign(p.CX - o.CX));
                        EmoteBubble.Show(o, rnd.Next(2) == 0 ? "!" : "?");
                    }
                    Log("przeciaganie: " + p);
                }
                else if (!p.Dragged && wasDragged.Contains(p) && p.Grounded)
                {
                    wasDragged.Remove(p);
                    Life.Dropped(p);
                    // wyladowal: sasiedzi podbiegaja albo sie ploszą
                    foreach (var o in all)
                    {
                        if (o == p || !o.Free || !SameLevel(o, p)) continue;
                        int d = o.CX - p.CX;
                        if (Math.Abs(d) < p.BodyWidth) { o.Startle(d >= 0 ? 1 : -1); EmoteBubble.Show(o, "!"); }
                        else if (Math.Abs(d) < 600 && rnd.Next(100) < 40) { o.WalkTowards(-Math.Sign(d)); EmoteBubble.Show(o, "?"); }
                    }
                }
            }
            wasDragged.RemoveWhere(p => !p.Alive);
        }
    }
}
