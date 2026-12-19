// Deszcz z parasolkami: krople na calym ekranie rozpryskuja sie na pasku zadan i na parasolkach,
// zwierzaki otwieraja parasolki, na pasku zadan rosna kaluze (po deszczu wysychaja), a zabawowe zwierzaki skacza po kaluzach.
// Grafiki: grafika\pogoda.png (wkompilowana do programu) - parasolka otwarta i zamknieta, kropla, rozprysk, dwie kaluze.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Owieczka
{
    static class Rain
    {
        // atlas pogoda.png: x, y, szer, wys
        static readonly int[,] parts =
        {
            { 0, 0, 160, 140 },     // 0 parasolka otwarta
            { 162, 0, 64, 110 },    // 1 parasolka zamknieta
            { 228, 0, 26, 40 },     // 2 kropla
            { 256, 0, 60, 51 },     // 3 rozprysk
            { 318, 0, 120, 52 },    // 4 kaluza mala
            { 440, 0, 180, 78 },    // 5 kaluza duza
            { 624, 0, 240, 187 },   // 6 parasolka warstwowa: tyl czaszy (wnetrze) z raczka - pod zwierzakiem
            { 866, 0, 240, 187 },   // 7 parasolka warstwowa: przod i wierzch czaszy - nad zwierzakiem
        };
        public const int Open = 0, Closed = 1, Drop = 2, Splash = 3, PuddleS = 4, PuddleL = 5, Back = 6, Front = 7;
        static Bitmap atlas; static bool tried;
        static readonly Dictionary<string, Bitmap> cache = new Dictionary<string, Bitmap>();

        public static Bitmap Part(int i, int w)
        {
            if (!tried)
            {
                tried = true;
                try { using (var st = typeof(Rain).Assembly.GetManifestResourceStream("pogoda.png")) if (st != null) atlas = new Bitmap(st); }
                catch (Exception) { atlas = null; }
            }
            if (atlas == null) return null;
            w = Math.Max(4, w);
            string k = i + "/" + w;
            Bitmap b;
            if (cache.TryGetValue(k, out b)) return b;
            int h = Math.Max(2, (int)Math.Round(parts[i, 3] * (double)w / parts[i, 2]));
            b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(atlas, new Rectangle(0, 0, w, h), new Rectangle(parts[i, 0], parts[i, 1], parts[i, 2], parts[i, 3]), GraphicsUnit.Pixel);
            }
            cache[k] = b;
            return b;
        }

        public static bool On { get { return overlay != null && !overlay.IsDisposed; } }
        public static int Scale = 2;                         // skala zwierzakow (ustawiana przez program)
        static RainOverlay overlay;
        static int endAt;
        static Timer tick;
        static readonly Random rnd = new Random();
        static readonly Dictionary<IPet, Umbrella> umbrellas = new Dictionary<IPet, Umbrella>();
        static readonly Dictionary<IPet, int> umbrellaAt = new Dictionary<IPet, int>();
        static readonly List<Puddle> puddles = new List<Puddle>();
        static readonly Dictionary<IPet, int> hopCd = new Dictionary<IPet, int>();

        // deszcz na tyle sekund (0 = do odwolania)
        public static void Start(int seconds)
        {
            int now = Environment.TickCount;
            endAt = seconds > 0 ? now + seconds * 1000 : 0;
            Scale = Math.Max(1, Social.Instance != null ? Social.Instance.Life.ScaleK : 2);
            if (!On) { overlay = new RainOverlay(); overlay.Show(); Social.Log("zaczyna padac deszcz"); }
            umbrellaAt.Clear();
            foreach (var p in World.Pets()) umbrellaAt[p] = now + 600 + rnd.Next(2600);
            if (tick == null) { tick = new Timer { Interval = 120 }; tick.Tick += (s, e) => Tick(); }
            tick.Start();
        }

        public static void Stop()
        {
            if (!On) return;
            overlay.Close(); overlay = null;
            Social.Log("przestaje padac");
            foreach (var u in umbrellas.Values.ToList()) u.Fold();
            umbrellas.Clear();
            foreach (var pd in puddles) pd.Dry();
        }

        public static void Toggle() { if (On) Stop(); else Start(90); }

        // parasolki do rozpryskow: gorna krawedz czaszy w ekranie
        public static List<Rectangle> Canopies()
        {
            var l = new List<Rectangle>();
            foreach (var u in umbrellas.Values) if (!u.IsDisposed && u.Opened) l.Add(u.Canopy);
            return l;
        }

        static void Tick()
        {
            int now = Environment.TickCount;
            puddles.RemoveAll(p => p.IsDisposed);
            if (!On)
            {
                if (puddles.Count == 0) tick.Stop();
                return;
            }
            if (endAt != 0 && now - endAt >= 0) { Stop(); return; }
            Dzwieki.Hold("deszcz");
            var all = World.Pets().Where(p => p.Alive).ToList();

            // parasolki: kazdy zwierzak po chwili otwiera swoja
            foreach (var p in all)
            {
                Umbrella u;
                if (umbrellas.TryGetValue(p, out u) && !u.IsDisposed) continue;
                if (p is XmlPet && ((XmlPet)p).Veil) continue;                  // schowany (w lozku, w domku) nie otwiera parasolki
                int at;
                if (!umbrellaAt.TryGetValue(p, out at)) { umbrellaAt[p] = now + 800 + rnd.Next(2000); continue; }
                if (now - at < 0) continue;
                umbrellas[p] = new Umbrella(p);
                umbrellas[p].Show();
                Social.Log("otwiera parasolke: " + Social.Instance.Life.Of(p).Name);
            }
            foreach (var p in umbrellas.Keys.Where(p => !p.Alive).ToList()) { umbrellas[p].Close(); umbrellas.Remove(p); }

            // kaluze: rosna w czasie deszczu (najwyzej 4, w miejscach bez innej kaluzy)
            if (puddles.Count < 4 && rnd.Next(1000) < 18)
            {
                var wa = Screen.PrimaryScreen.WorkingArea;
                int x = wa.Left + 80 + rnd.Next(Math.Max(1, wa.Width - 160));
                if (!puddles.Any(pd => Math.Abs(pd.CX - x) < 160)) { var pd = new Puddle(x, wa.Bottom); puddles.Add(pd); pd.Show(); }
            }
            foreach (var pd in puddles) if (rnd.Next(1000) < 6) pd.Grow();

            // zabawowe zwierzaki skacza po kaluzach
            foreach (var p in all)
            {
                if (!p.Free || p.Sleeping || p.Dragged) continue;
                var pd = puddles.FirstOrDefault(q => !q.IsDisposed && Math.Abs(q.CX - p.CX) < q.HalfW && Math.Abs(q.Floor - p.Feet) < 6);
                if (pd == null) continue;
                int cd;
                if (hopCd.TryGetValue(p, out cd) && now - cd < 0) continue;
                hopCd[p] = now + 6000;
                var t = Social.Instance.Life.Of(p);
                if (rnd.NextDouble() > 0.25 + t.Playful * 0.6) continue;
                p.Bop();
                if (overlay != null) overlay.AddSplash(p.CX, pd.Floor - 2, 1.4);
                Dzwieki.Play("plusk", 400);
                EmoteBubble.Show(p, rnd.Next(2) == 0 ? "note" : "star");
                t.Dirty = Math.Min(1, t.Dirty + 0.08);
                Social.Log("skacze po kaluzy: " + t.Name);
            }
        }

        // ---------------------------------------------------------- parasolka nad zwierzakiem
        // Parasolka z dwoch warstw: tyl (wnetrze czaszy i raczka) w oknie pod zwierzakiem, przod (wierzch czaszy) w oknie nad nim.
        // Warstwy maja wspolne plotno; na nim zwierzak stoi z lewym gornym rogiem w (102,135) i ma 132x169 (= ok. 2,05 x piksel komorki 88x101).
        class Umbrella : AlphaForm
        {
            [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, int flags);
            readonly IPet pet;
            readonly Timer timer;
            readonly Layer back;
            int age, foldAge = -1;
            double ty = double.NaN;
            public bool Opened { get { return foldAge < 0 && age > 350; } }
            public Rectangle Canopy = Rectangle.Empty;

            class Layer : AlphaForm
            {
                public Layer() { Text = "parasolka (tyl)"; }
                protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= 0x20; return cp; } }
                protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }
                public void Put(Bitmap b, byte a, int l, int t) { Draw(b, a, l, t); }
            }

            public Umbrella(IPet p)
            {
                pet = p;
                Text = "parasolka";
                back = new Layer();
                timer = new Timer { Interval = 30 };
                timer.Tick += (s, e) => Follow();
                timer.Start();
                FormClosed += (s, e) => { timer.Stop(); if (!back.IsDisposed) back.Close(); };
            }
            protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= 0x20; return cp; } }   // przezroczysta dla myszy
            protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }

            public void Fold() { if (foldAge < 0) foldAge = 0; }

            void Follow()
            {
                age += 30;
                if (foldAge >= 0) { foldAge += 30; if (foldAge > 700) { Close(); return; } }
                if (!pet.Alive) { Close(); return; }
                if (pet is XmlPet && ((XmlPet)pet).Veil && foldAge < 0) foldAge = 0;     // zwierzak sie schowal: parasolka znika
                bool closed = age < 350 || foldAge >= 0;
                byte a = (byte)(foldAge > 400 ? Math.Max(0, 255 - (foldAge - 400) * 255 / 300) : 255);
                if (double.IsNaN(ty)) ty = pet.TopY; else ty += (pet.TopY - ty) * 0.35;
                if (closed)
                {
                    // zlozona: w lapce, z boku, w ktory patrzy
                    int bodyH = Math.Max(20, pet.Feet - pet.TopY);
                    int w = Math.Max(16, (int)(pet.BodyWidth * 0.95) * 64 / 160);
                    Bitmap c = Part(Rain.Closed, w);
                    if (c == null) { Close(); return; }
                    int handX = pet.CX + pet.Facing * pet.BodyWidth / 6, handY = pet.Feet - (int)(bodyH * 0.42);
                    Draw(c, a, handX - c.Width / 2, handY - c.Height);
                    if (back.Visible) back.Hide();
                    Canopy = Rectangle.Empty;
                    return;
                }
                // otwarta: zwierzak pomiedzy warstwami
                double u = pet.BodyWidth / 88.0 / 2.05 * 0.85;            // piksele ekranu na piksel plotna
                int wpx = Math.Max(40, (int)Math.Round(336 * u));
                Bitmap bk = Part(Rain.Back, wpx), fr = Part(Rain.Front, wpx);
                if (bk == null || fr == null) { Close(); return; }
                double k = wpx / 336.0;
                int left = pet.CX - wpx / 2, top = (int)Math.Round(ty - 135 * k);
                if (!back.Visible) { if (PelnyEkran.Ukrywa(new Rectangle(left, top, bk.Width, bk.Height))) return; back.Show(); }
                back.Put(bk, a, left, top);
                Draw(fr, a, left, top);
                if (age % 300 < 30)
                {
                    // kolejnosc okien: przod nad zwierzakiem, tyl tuz pod nim
                    var pf = pet as Form;
                    if (pf != null && !pf.IsDisposed)
                    {
                        SetWindowPos(pf.Handle, Handle, 0, 0, 0, 0, 0x13);       // zwierzak tuz pod przodem
                        SetWindowPos(back.Handle, pf.Handle, 0, 0, 0, 0, 0x13);  // tyl tuz pod zwierzakiem
                    }
                }
                Canopy = new Rectangle(left + fr.Width / 14, top + fr.Height / 20, fr.Width * 12 / 14, Math.Max(4, fr.Height / 2));
            }
        }

        // ---------------------------------------------------------- kaluza na pasku zadan
        class Puddle : AlphaForm
        {
            public readonly int CX, Floor;
            int size = 0, alpha = 0, dryAt; bool drying;      // osobna flaga: TickCount bywa ujemny
            readonly Timer timer;
            public int HalfW { get { var b = Bmp(); return b == null ? 30 : b.Width / 2; } }

            public Puddle(int cx, int floor)
            {
                CX = cx; Floor = floor;
                Text = "kaluza deszczowa";
                timer = new Timer { Interval = 60 };
                timer.Tick += (s, e) => Step();
                timer.Start();
                FormClosed += (s, e) => timer.Stop();
            }
            protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= 0x20; return cp; } }
            protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }

            Bitmap Bmp() { return size == 0 ? Part(Rain.PuddleS, 28 * Rain.Scale) : Part(Rain.PuddleL, 44 * Rain.Scale); }
            public void Grow() { if (size == 0) size = 1; }
            public void Dry() { if (!drying) { drying = true; dryAt = unchecked(Environment.TickCount + 15000 + new Random().Next(20000)); } }

            void Step()
            {
                if (drying && unchecked(Environment.TickCount - dryAt) >= 0) alpha -= 3;
                else if (alpha < 215) alpha += 6;
                if (alpha <= 0 && drying) { Close(); return; }
                var b = Bmp();
                if (b == null) { Close(); return; }
                Draw(b, (byte)Math.Max(0, Math.Min(255, alpha)), CX - b.Width / 2, Floor - b.Height * 3 / 4);      // lezy na pasku zadan
            }
        }
    }

    // ---------------------------------------------------------- krople na calym ekranie
    class RainOverlay : Form
    {
        [StructLayout(LayoutKind.Sequential)] struct PT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct SZ { public int W, H; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte Op, Flags, Alpha, Format; }
        [StructLayout(LayoutKind.Sequential)]
        struct BIH { public int Size, Width, Height; public short Planes, Bits; public int Compression, SizeImage, XPpm, YPpm, ClrUsed, ClrImportant; }
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc, ref BIH bi, int usage, out IntPtr bits, IntPtr sec, int off);
        [DllImport("user32.dll")]
        static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref PT pos, ref SZ size, IntPtr src, ref PT srcPos, int key, ref BLEND blend, int flags);

        class DropP { public double X, Y, Vy; public int Kind; }       // Kind: 0..2 smuzki, 3 duza kropla
        class SplashP { public int X, Y, Age, Life; public double Sc; }

        readonly int W, H, ox, oy;
        readonly int[] buf;
        IntPtr memDC, dib, oldBmp, bits;
        readonly List<DropP> drops = new List<DropP>();
        readonly List<SplashP> splashes = new List<SplashP>();
        readonly List<Rectangle> dirtyOld = new List<Rectangle>(), dirtyNew = new List<Rectangle>();
        readonly Random rnd = new Random();
        readonly Timer timer;
        int[][] spr; int[] sprW, sprH;
        int[][] splashSpr; int[] splashW, splashH;     // rozprysk w 3 rozmiarach
        long lastT;
        double wind;
        const int Count = 230;

        public RainOverlay()
        {
            var b = Screen.PrimaryScreen.Bounds;
            W = b.Width; H = b.Height; ox = b.Left; oy = b.Top;
            buf = new int[W * H];
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Bounds = b;
            Text = "deszcz";
            MakeSprites();
            wind = 0.6 + rnd.NextDouble() * 0.8;
            timer = new Timer { Interval = 33 };
            timer.Tick += (s, e) => Step();
        }

        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x08000000 | 0x8; return cp; }  // LAYERED|TRANSPARENT|TOOLWINDOW|NOACTIVATE|TOPMOST
        }
        protected override bool ShowWithoutActivation { get { return true; } }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            LedgeMap.ExcludeFromCapture(Handle);
            var bi = new BIH { Size = Marshal.SizeOf(typeof(BIH)), Width = W, Height = -H, Planes = 1, Bits = 32 };
            IntPtr screen = GetDC(IntPtr.Zero);
            memDC = CreateCompatibleDC(screen);
            dib = CreateDIBSection(screen, ref bi, 0, out bits, IntPtr.Zero, 0);
            oldBmp = SelectObject(memDC, dib);
            ReleaseDC(IntPtr.Zero, screen);
            timer.Start();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            timer.Stop();
            if (memDC != IntPtr.Zero) { SelectObject(memDC, oldBmp); DeleteDC(memDC); memDC = IntPtr.Zero; }
            if (dib != IntPtr.Zero) { DeleteObject(dib); dib = IntPtr.Zero; }
            base.OnFormClosed(e);
        }

        // obrazek -> premultiplied ARGB
        static int[] ToPremul(Bitmap b, int alphaMul)
        {
            var r = new int[b.Width * b.Height];
            for (int y = 0; y < b.Height; y++)
                for (int x = 0; x < b.Width; x++)
                {
                    var c = b.GetPixel(x, y);
                    int a = c.A * alphaMul / 255;
                    if (a == 0) continue;
                    r[y * b.Width + x] = (a << 24) | ((c.R * a / 255) << 16) | ((c.G * a / 255) << 8) | (c.B * a / 255);
                }
            return r;
        }

        void MakeSprites()
        {
            // smuzki deszczu: jasnoniebieskie, ukosne zgodnie z wiatrem, trzy dlugosci; czwarty - rysunkowa kropla
            int[] lens = { 10, 14, 18 };
            spr = new int[4][]; sprW = new int[4]; sprH = new int[4];
            for (int i = 0; i < 3; i++)
            {
                int L = lens[i], w = 4, h = L;
                var a = new int[w * h];
                for (int y = 0; y < h; y++)
                {
                    double t = y / (double)(h - 1);
                    int al = (int)(70 + 170 * t);
                    double xc = 1.5 - (1 - t) * 1.2;          // lekki skos
                    for (int x = 0; x < w; x++)
                    {
                        double d = Math.Abs(x - xc);
                        double v = Math.Max(0, 1 - d * 0.9);
                        int aa = (int)(al * v);
                        if (aa <= 0) continue;
                        int R = 95 * aa / 255, G = 150 * aa / 255, B = 225 * aa / 255;
                        a[y * w + x] = (aa << 24) | (R << 16) | (G << 8) | B;
                    }
                }
                spr[i] = a; sprW[i] = w; sprH[i] = h;
            }
            var big = Rain.Part(Rain.Drop, 9);
            if (big != null) { spr[3] = ToPremul(big, 230); sprW[3] = big.Width; sprH[3] = big.Height; }
            else { spr[3] = spr[2]; sprW[3] = sprW[2]; sprH[3] = sprH[2]; }
            splashSpr = new int[3][]; splashW = new int[3]; splashH = new int[3];
            int[] sw = { 14, 20, 28 };
            for (int i = 0; i < 3; i++)
            {
                var s = Rain.Part(Rain.Splash, sw[i]);
                if (s == null) { splashSpr[i] = new int[1]; splashW[i] = splashH[i] = 1; continue; }
                splashSpr[i] = ToPremul(s, 210); splashW[i] = s.Width; splashH[i] = s.Height;
            }
        }

        DropP NewDrop(bool anywhere)
        {
            int k = rnd.Next(100) < 6 ? 3 : rnd.Next(3);
            return new DropP { X = rnd.Next(-80, W + 20), Y = anywhere ? rnd.Next(H) : -rnd.Next(10, 120), Vy = 11 + k * 1.6 + rnd.NextDouble() * 3, Kind = k };
        }

        public void AddSplash(int sx, int sy, double sc)
        {
            splashes.Add(new SplashP { X = sx - ox, Y = sy - oy, Age = 0, Life = 260, Sc = sc });
        }

        void Step()
        {
            long t0 = Perf.Start();
            double dt = Perf.PhysDt(ref lastT, 33);
            int floorY = Screen.PrimaryScreen.WorkingArea.Bottom - oy;
            var cans = Rain.Canopies();
            bool first = drops.Count == 0;
            while (drops.Count < Count) drops.Add(NewDrop(first));
            for (int i = 0; i < drops.Count; i++)
            {
                var d = drops[i];
                double oldY = d.Y;
                d.Y += d.Vy * dt; d.X += wind * dt;
                int dx = (int)d.X + ox;
                // parasolka
                bool hit = false;
                foreach (var c in cans)
                    if (dx >= c.Left && dx < c.Right && oldY + oy < c.Top + c.Height / 2 && d.Y + oy >= c.Top + c.Height / 2)
                    {
                        if (rnd.Next(100) < 45) splashes.Add(new SplashP { X = (int)d.X, Y = c.Top + c.Height / 2 - oy, Life = 180, Sc = 0 });
                        hit = true; break;
                    }
                if (hit) { drops[i] = NewDrop(false); continue; }
                if (d.Y >= floorY)
                {
                    if (rnd.Next(100) < 30) splashes.Add(new SplashP { X = (int)d.X, Y = floorY - 1, Life = 200, Sc = 0 });
                    drops[i] = NewDrop(false); continue;
                }
                if (d.X > W + 40) drops[i] = NewDrop(false);
            }
            for (int i = splashes.Count - 1; i >= 0; i--) { splashes[i].Age += (int)(33 * dt); if (splashes[i].Age >= splashes[i].Life) splashes.RemoveAt(i); }
            if (splashes.Count > 400) splashes.RemoveRange(0, splashes.Count - 400);
            Render();
            Perf.Stop("deszcz", t0);
        }

        void Render()
        {
            if (bits == IntPtr.Zero) return;
            foreach (var r in dirtyOld)
                for (int y = r.Top; y < r.Bottom; y++) Array.Clear(buf, y * W + r.Left, r.Width);
            dirtyNew.Clear();
            foreach (var d in drops) Blit(spr[d.Kind], sprW[d.Kind], sprH[d.Kind], (int)d.X - sprW[d.Kind] / 2, (int)d.Y - sprH[d.Kind], 255);
            foreach (var s in splashes)
            {
                int k = s.Sc >= 1.2 ? 2 : (s.Sc > 0 ? 1 : 0);
                int a = 255 - s.Age * 255 / Math.Max(1, s.Life);
                Blit(splashSpr[k], splashW[k], splashH[k], s.X - splashW[k] / 2, s.Y - splashH[k], a);
            }
            foreach (var r in dirtyOld) CopyRect(r);
            foreach (var r in dirtyNew) CopyRect(r);
            dirtyOld.Clear(); dirtyOld.AddRange(dirtyNew);
            IntPtr screen = GetDC(IntPtr.Zero);
            var pos = new PT { X = ox, Y = oy };
            var size = new SZ { W = W, H = H };
            var src = new PT();
            var blend = new BLEND { Op = 0, Flags = 0, Alpha = 255, Format = 1 };
            UpdateLayeredWindow(Handle, screen, ref pos, ref size, memDC, ref src, 0, ref blend, 2);
            ReleaseDC(IntPtr.Zero, screen);
        }

        void Blit(int[] sp, int sw, int sh, int x0, int y0, int alpha)
        {
            if (alpha <= 0) return;
            int ax = Math.Max(0, x0), ay = Math.Max(0, y0), bx = Math.Min(W, x0 + sw), by = Math.Min(H, y0 + sh);
            if (ax >= bx || ay >= by) return;
            for (int y = ay; y < by; y++)
            {
                int row = y * W, srow = (y - y0) * sw - x0;
                for (int x = ax; x < bx; x++)
                {
                    int s = sp[srow + x];
                    if (s == 0) continue;
                    int sa = (s >> 24) & 255, sr = (s >> 16) & 255, sg = (s >> 8) & 255, sb = s & 255;
                    if (alpha < 255) { sa = sa * alpha / 255; sr = sr * alpha / 255; sg = sg * alpha / 255; sb = sb * alpha / 255; }
                    int d = buf[row + x];
                    if (d == 0) { buf[row + x] = (sa << 24) | (sr << 16) | (sg << 8) | sb; continue; }
                    int inv = 255 - sa;
                    int a = sa + ((d >> 24) & 255) * inv / 255;
                    int r = sr + ((d >> 16) & 255) * inv / 255, g = sg + ((d >> 8) & 255) * inv / 255, b = sb + (d & 255) * inv / 255;
                    if (a > 255) a = 255; if (r > a) r = a; if (g > a) g = a; if (b > a) b = a;
                    buf[row + x] = (a << 24) | (r << 16) | (g << 8) | b;
                }
            }
            dirtyNew.Add(Rectangle.FromLTRB(ax, ay, bx, by));
        }

        void CopyRect(Rectangle r)
        {
            for (int y = r.Top; y < r.Bottom; y++)
            {
                int off = y * W + r.Left;
                Marshal.Copy(buf, off, IntPtr.Add(bits, off * 4), r.Width);
            }
        }
    }
}
