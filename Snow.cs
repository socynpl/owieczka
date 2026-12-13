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
            public int Size;                 // indeks sprite'a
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
        int[][] sprites; int[] spriteSize;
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

        // miekkie biale kropki w kilku rozmiarach (premultiplied ARGB)
        void MakeSprites()
        {
            double[] radii = { 1.1, 1.5, 2.0, 2.6, 3.3, 4.2 };
            sprites = new int[radii.Length][]; spriteSize = new int[radii.Length];
            for (int i = 0; i < radii.Length; i++)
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
                        int col = (int)(al * 0.97);              // lekko niebieskawa biel
                        a[y * n + x] = (al << 24) | (col << 16) | (col << 8) | al;
                    }
                sprites[i] = a; spriteSize[i] = n;
            }
        }

        Flake NewFlake(bool anywhere)
        {
            int s = rnd.Next(100) < 55 ? rnd.Next(3) : 3 + rnd.Next(3);
            return new Flake
            {
                X = rnd.Next(-40, W + 40), Y = anywhere ? rnd.Next(H) : -rnd.Next(10, 80),
                Vy = 0.6 + s * 0.28 + rnd.NextDouble() * 0.5, Phase = rnd.NextDouble() * 6.28, Sway = 0.3 + rnd.NextDouble() * 0.8, Size = s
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
                    f.Y = landY - spriteSize[f.Size] / 2.0 + 1;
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
            int n = spriteSize[f.Size];
            int x0 = (int)f.X - n / 2, y0 = (int)f.Y - n / 2;
            int ax = Math.Max(0, x0), ay = Math.Max(0, y0), bx = Math.Min(W, x0 + n), by = Math.Min(H, y0 + n);
            if (ax >= bx || ay >= by) return;
            var sp = sprites[f.Size];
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
