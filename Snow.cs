// Padajacy snieg: przezroczysta nakladka na caly ekran glowny, klikanie przez nia przechodzi.
// Platki osiadaja na pasku zadan i na widocznych gornych krawedziach okien, potem powoli topnieja.
// Oszczednie: jeden staly bufor DIB, co klatke czyscimy i przerysowujemy tylko male prostokaty platkow.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Owieczka
{
    class SnowOverlay : Form
    {
        [StructLayout(LayoutKind.Sequential)] struct PT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct SZ { public int W, H; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte Op, Flags, Alpha, Format; }
        [StructLayout(LayoutKind.Sequential)]
        struct BIH
        {
            public int Size, Width, Height; public short Planes, Bits; public int Compression, SizeImage, XPpm, YPpm, ClrUsed, ClrImportant;
        }
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc, ref BIH bi, int usage, out IntPtr bits, IntPtr sec, int off);
        [DllImport("user32.dll")]
        static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref PT pos, ref SZ size, IntPtr src, ref PT srcPos, int key, ref BLEND blend, int flags);

        class Flake
        {
            public double X, Y, Vy, Phase, Sway;
            public int Size;                 // rozmiar 0..5
            public int Set;                  // zestaw sprite'ow (styl; w stylu mieszanym rozny dla platkow)
            public double Rot, RotV;         // obrot (krok w zestawie) i jego predkosc
            public bool Settled;
            public IntPtr Owner;             // okno, na ktorym lezy (Zero = pasek zadan)
            public int OwnerTop, Life;       // Life: ile klatek jeszcze polezy
        }

        public static readonly string[] LevelNames = { "Wyłączony", "Prószy", "Pada", "Sypie", "Śnieżyca" };
        static readonly int[] counts = { 0, 50, 120, 220, 380 };
        public static int Level;
        static SnowOverlay inst;

        readonly int W, H, ox, oy;
        readonly int[] buf;
        IntPtr memDC, dib, oldBmp, bits;
        readonly List<Flake> flakes = new List<Flake>();
        readonly List<Flake> settled = new List<Flake>();
        readonly List<Rectangle> dirtyOld = new List<Rectangle>(), dirtyNew = new List<Rectangle>();
        readonly Random rnd = new Random();
        readonly Timer timer;
        // zestawy sprite'ow: [zestaw][rozmiar * obroty + obrot], szerokosc kwadratu [zestaw][rozmiar], liczba obrotow [zestaw]
        int[][][] sets; int[][] setSize; int[] setRots;
        public static readonly string[] StyleNames = { "Miękkie kropki", "Gwiazdki", "Kryształki", "Puszyste płatki", "Pikselowe", "Mieszane" };
        public static int Style;
        public static void SetStyle(int st)
        {
            Style = Math.Max(0, Math.Min(StyleNames.Length - 1, st));
            if (inst != null && !inst.IsDisposed) inst.Restyle();
        }
        void Restyle()
        {
            MakeSprites();
            int ns = sets.Length;
            foreach (var f in flakes) f.Set = rnd.Next(ns);
            foreach (var f in settled) f.Set = rnd.Next(ns);
        }
        int SpN(Flake f) { return setSize[f.Set][f.Size]; }
        long lastT;
        double wind, windTarget;
        int frame;
        // widoczne odcinki gornych krawedzi okien (odswiezane co kilka klatek)
        struct Seg { public int L, R, Y; public IntPtr H; }
        List<Seg> segs = new List<Seg>();
        int floorY;

        public static void Set(int level)
        {
            Level = Math.Max(0, Math.Min(LevelNames.Length - 1, level));
            if (Level == 0) { if (inst != null) { inst.Close(); inst = null; } return; }
            if (inst == null || inst.IsDisposed) { inst = new SnowOverlay(); inst.Show(); }
        }

        SnowOverlay()
        {
            var b = Screen.PrimaryScreen.Bounds;
            W = b.Width; H = b.Height; ox = b.Left; oy = b.Top;
            buf = new int[W * H];
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            // zawsze na wierzchu przez styl okna (WS_EX_TOPMOST), nie przez TopMost - TopMost aktywowal okno i zamykal otwarte menu
            StartPosition = FormStartPosition.Manual;
            Bounds = b;
            Text = "śnieg";
            MakeSprites();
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

        // ---- wyglady platkow (premultiplied ARGB, odcienie szarosci lekko w niebieskim)
        void MakeSprites()
        {
            var list = new List<int>();
            if (Style == 5) list.AddRange(new[] { 1, 2, 3 });       // mieszane: gwiazdki, krysztalki i puszyste
            else list.Add(Style);
            sets = new int[list.Count][][]; setSize = new int[list.Count][]; setRots = new int[list.Count];
            for (int i = 0; i < list.Count; i++) BuildSet(i, list[i]);
        }

        static readonly double[] radii = { 1.1, 1.5, 2.0, 2.6, 3.3, 4.2 };

        void BuildSet(int si, int style)
        {
            int rots = style == 1 || style == 2 ? 6 : style == 3 ? 4 : 1;
            sets[si] = new int[radii.Length * rots][]; setSize[si] = new int[radii.Length]; setRots[si] = rots;
            var vr = new Random(1234 + style);
            for (int i = 0; i < radii.Length; i++)
            {
                if (style == 0)
                {
                    double r = radii[i];
                    int n = (int)Math.Ceiling(r * 2 + 2);
                    var a = new int[n * n];
                    double c = (n - 1) / 2.0;
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < n; x++)
                        {
                            double d = Math.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                            double v = Math.Max(0, Math.Min(1, r - d + 0.5));
                            v = v * v * (3 - 2 * v) * 0.92;
                            int al = (int)(v * 255);
                            if (al <= 0) continue;
                            int col = (int)(al * 0.97);
                            a[y * n + x] = (al << 24) | (col << 16) | (col << 8) | al;
                        }
                    sets[si][i] = a; setSize[si][i] = n;
                    continue;
                }
                double R = style == 4 ? 0 : radii[i] * (style == 2 ? 3.0 : style == 1 ? 1.9 : 2.3);
                int N = style == 4 ? PixelSize(i) : (int)Math.Ceiling(R * 2 + 4);
                setSize[si][i] = N;
                for (int k = 0; k < rots; k++)
                {
                    using (var b = new Bitmap(N, N, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                    {
                        using (var g = Graphics.FromImage(b))
                        {
                            g.Clear(Color.Transparent);
                            float c = N / 2f;
                            if (style == 1) DrawStar(g, c, (float)R, k * 10f, false);
                            else if (style == 2) DrawStar(g, c, (float)R, k * 10f, true);
                            else if (style == 3) DrawFluff(g, c, (float)R, vr);
                            else DrawPixel(g, i);
                        }
                        sets[si][i * rots + k] = ToSprite(b);
                    }
                }
            }
        }

        // podglad stylu (katalog, laboratorium): wszystkie rozmiary na ciemnym tle, powiekszone z razy
        public static Bitmap StylePreview(int style, int z)
        {

            var list = style == 5 ? new[] { 1, 2, 3 } : new[] { style };
            int cell = 30, cols = radii.Length;
            var outB = new Bitmap(cols * cell * z, list.Length * cell * z, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(outB))
            {
                g.Clear(Color.FromArgb(255, 24, 30, 48));
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                var vr = new Random(1234 + style);
                for (int row = 0; row < list.Length; row++)
                    for (int i = 0; i < cols; i++)
                    {
                        int st = list[row];
                        double R = st == 4 ? 0 : radii[i] * (st == 2 ? 3.0 : st == 1 ? 1.9 : st == 3 ? 2.3 : 1);
                        int N = st == 4 ? PixelSize(i) : st == 0 ? (int)Math.Ceiling(radii[i] * 2 + 2) : (int)Math.Ceiling(R * 2 + 4);
                        using (var b = new Bitmap(N, N, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                        {
                            using (var gb = Graphics.FromImage(b))
                            {
                                gb.Clear(Color.Transparent); float c = N / 2f;
                                if (st == 0) { gb.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; float r = (float)radii[i]; using (var br = new SolidBrush(Color.FromArgb(235, 248, 248, 255))) gb.FillEllipse(br, c - r, c - r, r * 2, r * 2); }
                                else if (st == 1) DrawStar(gb, c, (float)R, i * 10f, false);
                                else if (st == 2) DrawStar(gb, c, (float)R, i * 10f, true);
                                else if (st == 3) DrawFluff(gb, c, (float)R, vr);
                                else DrawPixel(gb, i);
                            }
                            int x = (i * cell + (cell - N) / 2) * z, y = (row * cell + (cell - N) / 2) * z;
                            g.DrawImage(b, new Rectangle(x, y, N * z, N * z));
                        }
                    }
            }
            return outB;
        }

        static int PixelSize(int i) { return i < 2 ? 3 : i < 4 ? 5 : 7 + (i - 4) * 7; }

        // biel z delikatnym szarym obrysem (widac je tez na jasnym tle)
        static int[] ToSprite(Bitmap b)
        {
            var r = new int[b.Width * b.Height];
            for (int y = 0; y < b.Height; y++)
                for (int x = 0; x < b.Width; x++)
                {
                    var c = b.GetPixel(x, y);
                    if (c.A == 0) continue;
                    int a = c.A, v = c.B * a / 255, rg = (int)(c.R * 0.97) * a / 255;
                    r[y * b.Width + x] = (a << 24) | (rg << 16) | (rg << 8) | v;
                }
            return r;
        }

        // szescioramienna gwiazdka; krysztalek ma wiecej odgalezien i szesciokat w srodku
        static void DrawStar(Graphics g, float c, float R, float angle, bool crystal)
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            float w = crystal ? Math.Max(0.7f, R / 11f) : Math.Max(1.1f, R / 4f);
            using (var halo = new Pen(Color.FromArgb(crystal ? 45 : 90, 120, 140, 170), w + 1.2f))
            using (var pen = new Pen(Color.FromArgb(255, 250, 252, 255), w))
            {
                halo.StartCap = halo.EndCap = pen.StartCap = pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                for (int pass = 0; pass < 2; pass++)
                {
                    var p = pass == 0 ? halo : pen;
                    for (int arm = 0; arm < 6; arm++)
                    {
                        double a = (angle + arm * 60) * Math.PI / 180, ca = Math.Cos(a), sa = Math.Sin(a);
                        g.DrawLine(p, c, c, c + (float)(ca * R), c + (float)(sa * R));
                        double[] at = crystal ? new[] { 0.3, 0.5, 0.68, 0.84 } : new double[0];
                        if (!crystal && pass == 1)
                        {
                            float d = Math.Max(1.2f, w * 0.9f), ex = c + (float)(ca * R), ey = c + (float)(sa * R);
                            using (var br = new SolidBrush(Color.FromArgb(255, 250, 252, 255))) g.FillEllipse(br, ex - d, ey - d, d * 2, d * 2);
                        }
                        foreach (var t in at)
                        {
                            float bx = c + (float)(ca * R * t), by = c + (float)(sa * R * t);
                            double bl = R * ((1.0 - t) * 0.42 + 0.06);
                            for (int sgn = -1; sgn <= 1; sgn += 2)
                            {
                                double b2 = a + sgn * Math.PI / 3;
                                g.DrawLine(p, bx, by, bx + (float)(Math.Cos(b2) * bl), by + (float)(Math.Sin(b2) * bl));
                            }
                        }
                    }
                    if (crystal)
                    {
                        var hex = new PointF[6];
                        for (int i = 0; i < 6; i++) { double a = (angle + 30 + i * 60) * Math.PI / 180; hex[i] = new PointF(c + (float)(Math.Cos(a) * R * 0.2), c + (float)(Math.Sin(a) * R * 0.2)); }
                        g.DrawPolygon(p, hex);
                    }
                }
            }
        }

        // puszysty platek: kilka nachodzacych na siebie miekkich klebkow
        static void DrawFluff(Graphics g, float c, float R, Random vr)
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int n = 5 + vr.Next(4);
            for (int i = 0; i < n; i++)
            {
                double a = vr.NextDouble() * Math.PI * 2, d = (i == 0 ? 0 : 0.35 + vr.NextDouble() * 0.4) * R;
                float r = (float)(R * (i == 0 ? 0.5 : 0.25 + vr.NextDouble() * 0.2));
                float x = c + (float)(Math.Cos(a) * d), y = c + (float)(Math.Sin(a) * d);
                using (var path = new System.Drawing.Drawing2D.GraphicsPath())
                {
                    path.AddEllipse(x - r, y - r, r * 2, r * 2);
                    using (var br = new System.Drawing.Drawing2D.PathGradientBrush(path))
                    {
                        br.CenterColor = Color.FromArgb(250, 255, 255, 255);
                        br.SurroundColors = new[] { Color.FromArgb(40, 215, 228, 248) };
                        br.FocusScales = new PointF(0.45f, 0.45f);
                        g.FillPath(br, path);
                    }
                }
            }
        }

        // pikselowe platki: plusik, krzyzyk, a wieksze jako wzor 7x7 (powiekszany)
        static void DrawPixel(Graphics g, int i)
        {
            string[] pat;
            if (i == 0) pat = new[] { ".#.", "#o#", ".#." };
            else if (i == 1) pat = new[] { "#.#", ".o.", "#.#" };
            else if (i == 2) pat = new[] { "..#..", ".#.#.", "#.o.#", ".#.#.", "..#.." };
            else if (i == 3) pat = new[] { "#.#.#", ".###.", "##o##", ".###.", "#.#.#" };
            else pat = new[] { "#..#..#", ".#.#.#.", "..###..", "###o###", "..###..", ".#.#.#.", "#..#..#" };
            int k = i >= 5 ? 2 : 1;
            using (var w = new SolidBrush(Color.FromArgb(255, 250, 252, 255)))
            using (var o = new SolidBrush(Color.FromArgb(255, 170, 200, 235)))
                for (int y = 0; y < pat.Length; y++)
                    for (int x = 0; x < pat[y].Length; x++)
                        if (pat[y][x] != '.') g.FillRectangle(pat[y][x] == 'o' ? o : w, x * k, y * k, k, k);
        }

        Flake NewFlake(bool anywhere)
        {
            int s = rnd.Next(100) < 55 ? rnd.Next(3) : 3 + rnd.Next(3);
            return new Flake
            {
                X = rnd.Next(-40, W + 40), Y = anywhere ? rnd.Next(H) : -rnd.Next(10, 80),
                Vy = 0.6 + s * 0.28 + rnd.NextDouble() * 0.5, Phase = rnd.NextDouble() * 6.28, Sway = 0.3 + rnd.NextDouble() * 0.8, Size = s,
                Set = rnd.Next(sets.Length), Rot = rnd.Next(6), RotV = (rnd.NextDouble() - 0.5) * 0.12
            };
        }

        void ScanEdges()
        {
            floorY = Screen.PrimaryScreen.WorkingArea.Bottom - oy;
            var list = new List<Seg>();
            if (LedgeMap.UseWindows)
            {
                var wins = WinScan.Scan();
                for (int i = 0; i < wins.Count; i++)
                {
                    var r = wins[i].R;
                    int y = r.Top - oy;
                    if (y <= 2 || y >= floorY) continue;
                    // odcinki krawedzi niezasloniete przez okna wyzej w kolejnosci Z
                    var parts = new List<int[]> { new[] { Math.Max(0, r.Left - ox), Math.Min(W, r.Right - ox) } };
                    for (int j = 0; j < i && parts.Count > 0; j++)
                    {
                        var o = wins[j].R;
                        if (!(o.Top <= r.Top + 2 && o.Bottom > r.Top + 2)) continue;
                        int oL = o.Left - ox, oR = o.Right - ox;
                        var np = new List<int[]>();
                        foreach (var p in parts)
                        {
                            if (oR <= p[0] || oL >= p[1]) { np.Add(p); continue; }
                            if (oL > p[0]) np.Add(new[] { p[0], oL });
                            if (oR < p[1]) np.Add(new[] { oR, p[1] });
                        }
                        parts = np;
                    }
                    foreach (var p in parts) if (p[1] - p[0] > 4) list.Add(new Seg { L = p[0], R = p[1], Y = y, H = wins[i].H });
                }
            }
            segs = list;
            // osiadle platki: czy ich krawedz nadal jest na miejscu?
            foreach (var f in settled)
            {
                if (f.Owner == IntPtr.Zero) { if (Math.Abs(f.OwnerTop - floorY) > 1) f.Settled = false; continue; }
                bool ok = false;
                foreach (var sg in segs) if (sg.H == f.Owner && sg.Y == f.OwnerTop && f.X >= sg.L && f.X < sg.R) { ok = true; break; }
                if (!ok) f.Settled = false;
            }
            settled.RemoveAll(f => { if (!f.Settled && f.Life > 0) { f.Vy = 0.4; flakes.Add(f); return true; } return false; });
        }

        void Step()
        {
            long t0 = Perf.Start();
            double dt = Perf.PhysDt(ref lastT, 33);
            frame++;
            if (frame % 8 == 1) ScanEdges();
            if (frame % 90 == 0) windTarget = (rnd.NextDouble() - 0.4) * (Level >= 4 ? 3.2 : 1.2);
            wind += (windTarget - wind) * 0.02 * dt;

            int want = counts[Level];
            while (flakes.Count < want) flakes.Add(NewFlake(frame < 3));
            if (flakes.Count > want) flakes.RemoveRange(want, flakes.Count - want);

            for (int i = 0; i < flakes.Count; i++)
            {
                var f = flakes[i];
                double oldY = f.Y;
                f.Phase += 0.05 * dt;
                f.Rot += f.RotV * dt;
                f.X += (Math.Sin(f.Phase) * f.Sway + wind * (0.5 + f.Size * 0.15)) * dt;
                f.Y += f.Vy * dt * (Level >= 4 ? 1.5 : 1);
                if (f.Vy < 0.6 + f.Size * 0.28) f.Vy += 0.02 * dt;
                int fx = (int)f.X;
                // ladowanie: pasek zadan albo krawedz okna
                int landY = int.MaxValue; IntPtr owner = IntPtr.Zero;
                if (oldY < floorY && f.Y >= floorY) landY = floorY;
                foreach (var sg in segs)
                    if (oldY < sg.Y && f.Y >= sg.Y && sg.Y < landY && fx >= sg.L && fx < sg.R) { landY = sg.Y; owner = sg.H; }
                if (landY != int.MaxValue && rnd.Next(100) < 85)
                {
                    f.Y = landY - SpN(f) / 2.0 + 1;
                    f.Settled = true; f.Owner = owner; f.OwnerTop = landY;
                    f.Life = 250 + rnd.Next(450);
                    settled.Add(f);
                    flakes[i] = NewFlake(false);
                    continue;
                }
                if (f.Y > H + 10 || f.X < -60 || f.X > W + 60) flakes[i] = NewFlake(false);
            }
            for (int i = settled.Count - 1; i >= 0; i--) if ((settled[i].Life -= (int)Math.Round(dt)) <= 0) settled.RemoveAt(i);
            if (settled.Count > 1500) settled.RemoveRange(0, settled.Count - 1500);

            Render();
            Perf.Stop("snieg", t0);
        }

        void Render()
        {
            if (bits == IntPtr.Zero) return;
            // wyczysc miejsca platkow z poprzedniej klatki
            foreach (var r in dirtyOld)
                for (int y = r.Top; y < r.Bottom; y++) Array.Clear(buf, y * W + r.Left, r.Width);
            dirtyNew.Clear();
            foreach (var f in flakes) Blit(f, 255);
            foreach (var f in settled) Blit(f, f.Life < 60 ? f.Life * 255 / 60 : 255);   // topnieje
            // skopiuj do DIB: stare (wyczyszczone) i nowe prostokaty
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

        void Blit(Flake f, int alpha)
        {
            int n = SpN(f), rots = setRots[f.Set];
            int x0 = (int)f.X - n / 2, y0 = (int)f.Y - n / 2;
            int ax = Math.Max(0, x0), ay = Math.Max(0, y0), bx = Math.Min(W, x0 + n), by = Math.Min(H, y0 + n);
            if (ax >= bx || ay >= by) return;
            int ri = rots <= 1 ? 0 : (((int)Math.Floor(f.Rot)) % rots + rots) % rots;
            var sp = sets[f.Set][f.Size * rots + ri];
            for (int y = ay; y < by; y++)
            {
                int row = y * W, srow = (y - y0) * n - x0;
                for (int x = ax; x < bx; x++)
                {
                    int s = sp[srow + x];
                    if (s == 0) continue;
                    if (alpha < 255)
                    {
                        int sa = ((s >> 24) & 255) * alpha / 255, sc = (s & 255) * alpha / 255;
                        s = (sa << 24) | (sc << 16) | (sc << 8) | sc;
                    }
                    int d = buf[row + x];
                    if (d == 0) { buf[row + x] = s; continue; }
                    int inv = 255 - ((s >> 24) & 255);
                    int a = ((s >> 24) & 255) + ((d >> 24) & 255) * inv / 255;
                    int c = (s & 255) + (d & 255) * inv / 255;
                    if (a > 255) a = 255; if (c > a) c = a;
                    buf[row + x] = (a << 24) | (c << 16) | (c << 8) | c;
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
