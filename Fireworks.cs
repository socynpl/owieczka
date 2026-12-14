// Fajerwerki: rakiety z iskrzacym ogonem, wybuchy kilku rodzajow, blysk wokol wybuchu i dzwieki
// (gwizd startu, huk wybuchu, trzaski) syntezowane w kodzie do plikow WAV w folderze tymczasowym.
// Jedna przezroczysta nakladka na ekran glowny (klikanie przechodzi), zamyka sie po ostatniej iskrze.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Owieczka
{
    static class Fireworks
    {
        public static bool SoundOn = true;
        public static event Action<int, int> Burst;
        static FireworksOverlay inst;

        static FireworksOverlay Get()
        {
            if (inst == null || inst.IsDisposed) { inst = new FireworksOverlay(); inst.Show(); }
            return inst;
        }

        public static void Launch(int x, int groundY) { Get().AddRocket(x, groundY, false); }
        // rakietka odpalona przez zwierzaka: widac lecacy korpus, wybucha nizej niz w pokazie
        public static void LaunchTube(int x, int groundY) { Get().AddRocket(x, groundY, true); }

        public static void Show(int count, int seconds)
        {
            var wa = Screen.PrimaryScreen.WorkingArea;
            var rnd = new Random();
            var times = new List<int>();
            for (int i = 0; i < count; i++) times.Add(i == 0 ? 0 : rnd.Next(Math.Max(1, seconds * 1000)));
            times.Sort();
            int start = Environment.TickCount, idx = 0;
            var t = new Timer { Interval = 50 };
            t.Tick += (s, e) =>
            {
                int el = Environment.TickCount - start;
                while (idx < times.Count && times[idx] <= el)
                {
                    Launch(wa.Left + 80 + rnd.Next(Math.Max(1, wa.Width - 160)), wa.Bottom);
                    idx++;
                }
                if (idx >= times.Count) { t.Stop(); t.Dispose(); }
            };
            t.Start();
        }

        internal static void RaiseBurst(int x, int y) { var b = Burst; if (b != null) try { b(x, y); } catch (Exception) { } }

        // ------------------------------------------------------------ dzwiek
        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        static extern int mciSendString(string cmd, StringBuilder ret, int retLen, IntPtr cb);

        static string fWhoosh, fBoom, fCrackle;
        static int aliasN;
        static readonly List<KeyValuePair<string, int>> playing = new List<KeyValuePair<string, int>>();   // alias, kiedy zamknac
        static Timer closer;

        public static void Play(string kind)
        {
            if (!SoundOn) return;
            try
            {
                EnsureSounds();
                string f = kind == "boom" ? fBoom : kind == "crackle" ? fCrackle : fWhoosh;
                int ms = kind == "boom" ? 1500 : kind == "crackle" ? 1300 : 900;
                if (playing.Count > 14) return;                // za duzo naraz
                string a = "fw" + (++aliasN);
                if (mciSendString("open \"" + f + "\" type waveaudio alias " + a, null, 0, IntPtr.Zero) != 0) return;
                mciSendString("play " + a, null, 0, IntPtr.Zero);
                playing.Add(new KeyValuePair<string, int>(a, Environment.TickCount + ms));
                if (closer == null)
                {
                    closer = new Timer { Interval = 300 };
                    closer.Tick += (s, e) =>
                    {
                        int now = Environment.TickCount;
                        for (int i = playing.Count - 1; i >= 0; i--)
                            if (now - playing[i].Value >= 0) { mciSendString("close " + playing[i].Key, null, 0, IntPtr.Zero); playing.RemoveAt(i); }
                        if (playing.Count == 0) closer.Stop();
                    };
                }
                closer.Start();
            }
            catch (Exception) { }
        }

        static void EnsureSounds()
        {
            if (fWhoosh != null) return;
            string dir = Path.GetTempPath();
            const int sr = 22050;
            var rnd = new Random(7);

            // gwizd startu: rosnacy ton + szum, narastanie i wygaszenie
            int n = (int)(sr * 0.65);
            var w = new double[n];
            double ph = 0, lp = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)n;
                double f = 900 + 1700 * t;
                ph += 2 * Math.PI * f / sr;
                lp += ((rnd.NextDouble() * 2 - 1) - lp) * 0.35;
                double env = Math.Min(1, t * 6) * Math.Pow(1 - t, 1.3);
                w[i] = (0.35 * Math.Sin(ph) + 0.55 * lp) * env;
            }
            fWhoosh = Path.Combine(dir, "owieczka-fw-start.wav"); WriteWav(fWhoosh, w, sr);

            // huk: niski spadajacy ton + szum o szybkim zaniku
            n = (int)(sr * 1.25);
            var b = new double[n];
            ph = 0; lp = 0; double lp2 = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)sr;
                double f = 95 * Math.Exp(-t * 2.2) + 38;
                ph += 2 * Math.PI * f / sr;
                double noise = rnd.NextDouble() * 2 - 1;
                lp += (noise - lp) * 0.08; lp2 += (lp - lp2) * 0.2;
                double attack = Math.Min(1, i / (sr * 0.004));
                b[i] = attack * (0.9 * Math.Sin(ph) * Math.Exp(-t * 3.2) + 1.6 * lp2 * Math.Exp(-t * 4.5) + 0.25 * noise * Math.Exp(-t * 28));
            }
            fBoom = Path.Combine(dir, "owieczka-fw-huk.wav"); WriteWav(fBoom, b, sr);

            // trzaski: losowe krotkie klikniecia, gestnieja i cichna
            n = sr;
            var c = new double[n];
            for (int k = 0; k < 160; k++)
            {
                int at = (int)(Math.Pow(rnd.NextDouble(), 0.8) * (n - 400));
                double amp = (0.4 + rnd.NextDouble() * 0.6) * (1 - at / (double)n);
                int len = 60 + rnd.Next(200);
                for (int i = 0; i < len && at + i < n; i++)
                    c[at + i] += amp * (rnd.NextDouble() * 2 - 1) * Math.Exp(-i / (len * 0.25));
            }
            fCrackle = Path.Combine(dir, "owieczka-fw-trzask.wav"); WriteWav(fCrackle, c, sr);
        }

        static void WriteWav(string path, double[] s, int sr)
        {
            double peak = 1e-6;
            foreach (var v in s) peak = Math.Max(peak, Math.Abs(v));
            double g = 0.5 / peak;                              // szczyt ok. 0,5
            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (var bw = new BinaryWriter(fs))
            {
                int data = s.Length * 2;
                bw.Write(Encoding.ASCII.GetBytes("RIFF")); bw.Write(36 + data); bw.Write(Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(Encoding.ASCII.GetBytes("fmt ")); bw.Write(16); bw.Write((short)1); bw.Write((short)1);
                bw.Write(sr); bw.Write(sr * 2); bw.Write((short)2); bw.Write((short)16);
                bw.Write(Encoding.ASCII.GetBytes("data")); bw.Write(data);
                foreach (var v in s) bw.Write((short)Math.Max(-32767, Math.Min(32767, v * g * 32767)));
            }
        }
    }

    class FireworksOverlay : Form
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

        class Rocket { public double X, Y, Vx, Vy, BurstY; public int Style, Color1, Color2; public bool Tube; }
        class Spark
        {
            public double X, Y, Vx, Vy, Life, MaxLife, Drag, Grav;
            public int Color, Size;
            public bool Twinkle, Trail;      // Trail: zostawia zlote iskierki (wierzba)
        }
        class Flash { public int X, Y; public double Age; }

        const int MaxSparks = 1500;
        static readonly Color[] palette =
        {
            Color.FromArgb(255, 70, 70), Color.FromArgb(255, 170, 40), Color.FromArgb(255, 230, 90), Color.FromArgb(90, 255, 120),
            Color.FromArgb(80, 200, 255), Color.FromArgb(120, 120, 255), Color.FromArgb(220, 100, 255), Color.FromArgb(255, 110, 200),
            Color.FromArgb(255, 255, 255), Color.FromArgb(255, 200, 120)   // 8 = biel (blyskotki), 9 = zloto (wierzba, ogon)
        };
        const int Gold = 9, White = 8;

        readonly int W, H, ox, oy;
        readonly int[] buf;
        IntPtr memDC, dib, oldBmp, bits;
        readonly List<Rocket> rockets = new List<Rocket>();
        readonly List<Spark> sparks = new List<Spark>();
        readonly List<Flash> flashes = new List<Flash>();
        readonly List<Rectangle> dirtyOld = new List<Rectangle>(), dirtyNew = new List<Rectangle>();
        readonly Random rnd = new Random();
        readonly Timer timer;
        int[][,] sprites;      // [kolor][rozmiar] -> sprite (premultiplied), rozmiary 0..3
        int[] spriteN = { 3, 5, 7, 9 };
        int[] glow; int glowN;
        long lastT;
        int idleSince = -1;

        public FireworksOverlay()
        {
            var b = Screen.PrimaryScreen.Bounds;
            W = b.Width; H = b.Height; ox = b.Left; oy = b.Top;
            buf = new int[W * H];
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            // zawsze na wierzchu przez styl okna (WS_EX_TOPMOST), nie przez TopMost - TopMost aktywowal okno i zamykal otwarte menu
            StartPosition = FormStartPosition.Manual;
            Bounds = b;
            Text = "fajerwerki";
            MakeSprites();
            timer = new Timer { Interval = 30 };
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

        static int Pm(int a, Color c)   // premultiplied ARGB
        {
            return (a << 24) | ((c.R * a / 255) << 16) | ((c.G * a / 255) << 8) | (c.B * a / 255);
        }

        void MakeSprites()
        {
            sprites = new int[palette.Length][,];
            for (int ci = 0; ci < palette.Length; ci++)
            {
                var c = palette[ci];
                int maxN = spriteN[spriteN.Length - 1];
                sprites[ci] = new int[spriteN.Length, maxN * maxN];
                for (int si = 0; si < spriteN.Length; si++)
                {
                    int n = spriteN[si];
                    double cc = (n - 1) / 2.0, r = n / 2.0;
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < n; x++)
                        {
                            double d = Math.Sqrt((x - cc) * (x - cc) + (y - cc) * (y - cc)) / r;
                            if (d >= 1) continue;
                            double v = Math.Pow(1 - d, 1.6);
                            // bialawy srodek, kolorowa otoczka
                            double core = Math.Max(0, 1 - d * 2.2);
                            int a = (int)(255 * Math.Min(1, v * 1.3));
                            var mix = Color.FromArgb(Math.Min(255, (int)(c.R + (255 - c.R) * core)),
                                Math.Min(255, (int)(c.G + (255 - c.G) * core)), Math.Min(255, (int)(c.B + (255 - c.B) * core)));
                            sprites[ci][si, y * n + x] = Pm(a, mix);
                        }
                }
            }
            // blysk: duza miekka plama ciepłego swiatla (rysowana z mala alfa)
            glowN = 161;
            glow = new int[glowN * glowN];
            double gc = (glowN - 1) / 2.0;
            for (int y = 0; y < glowN; y++)
                for (int x = 0; x < glowN; x++)
                {
                    double d = Math.Sqrt((x - gc) * (x - gc) + (y - gc) * (y - gc)) / gc;
                    if (d >= 1) continue;
                    double v = Math.Pow(1 - d, 2.2);
                    glow[y * glowN + x] = (int)(v * 255);       // tylko jasnosc 0..255; kolor nadawany przy rysowaniu
                }
        }

        public void AddRocket(int x, int groundY, bool tube)
        {
            int gx = x - ox, gy = groundY - oy;
            double top = tube ? Math.Max(H * 0.1, Math.Min(gy - 260, H * (0.25 + rnd.NextDouble() * 0.25))) : H * (0.12 + rnd.NextDouble() * 0.33);
            double dist = Math.Max(80, gy - top);
            double vy = -Math.Sqrt(2 * 0.16 * dist) * 1.02;     // tyle, by dolecialo mniej wiecej na wysokosc wybuchu
            rockets.Add(new Rocket
            {
                X = gx, Y = gy, Vx = (rnd.NextDouble() - 0.5) * (tube ? 0.8 : 1.6), Vy = vy, BurstY = top,
                Style = rnd.Next(5), Color1 = rnd.Next(8), Color2 = rnd.Next(8), Tube = tube
            });
            Fireworks.Play("whoosh");
            idleSince = -1;
            if (!timer.Enabled && IsHandleCreated) timer.Start();
        }

        void Explode(Rocket r)
        {
            Fireworks.Play("boom");
            flashes.Add(new Flash { X = (int)r.X, Y = (int)r.Y });
            Fireworks.RaiseBurst((int)r.X + ox, (int)r.Y + oy);
            int count = 60 + rnd.Next(81);
            double speed = 3.2 + rnd.NextDouble() * 2.2;
            switch (r.Style)
            {
                case 0:   // piwonia: kula
                    for (int i = 0; i < count; i++)
                    {
                        double a = rnd.NextDouble() * Math.PI * 2, sp = speed * Math.Sqrt(rnd.NextDouble()) * 1.1;
                        AddSpark(r.X, r.Y, Math.Cos(a) * sp, Math.Sin(a) * sp, r.Color1, 900 + rnd.Next(500), 2, false, false);
                    }
                    break;
                case 1:   // pierscien
                    for (int i = 0; i < count; i++)
                    {
                        double a = i * Math.PI * 2 / count, sp = speed * (0.95 + rnd.NextDouble() * 0.1);
                        AddSpark(r.X, r.Y, Math.Cos(a) * sp, Math.Sin(a) * sp * 0.75, i % 2 == 0 ? r.Color1 : r.Color2, 1000 + rnd.Next(300), 2, false, false);
                    }
                    break;
                case 2:   // wierzba: zlote, opadajace, ze smuga
                    for (int i = 0; i < count; i++)
                    {
                        double a = rnd.NextDouble() * Math.PI * 2, sp = speed * 0.8 * Math.Sqrt(rnd.NextDouble());
                        var s = AddSpark(r.X, r.Y, Math.Cos(a) * sp, Math.Sin(a) * sp - 0.5, Gold, 1900 + rnd.Next(800), 2, false, true);
                        if (s != null) { s.Drag = 0.965; s.Grav = 0.05; }
                    }
                    break;
                case 3:   // blyskotki: biale, migoczace, trzaskajace
                    Fireworks.Play("crackle");
                    for (int i = 0; i < count; i++)
                    {
                        double a = rnd.NextDouble() * Math.PI * 2, sp = speed * Math.Sqrt(rnd.NextDouble());
                        AddSpark(r.X, r.Y, Math.Cos(a) * sp, Math.Sin(a) * sp, White, 1000 + rnd.Next(700), 1, true, false);
                    }
                    break;
                default:  // wielokolorowa kula w dwoch warstwach
                    for (int i = 0; i < count; i++)
                    {
                        double a = rnd.NextDouble() * Math.PI * 2;
                        bool outer = i % 2 == 0;
                        double sp = speed * (outer ? 1.0 : 0.55) * (0.9 + rnd.NextDouble() * 0.2);
                        AddSpark(r.X, r.Y, Math.Cos(a) * sp, Math.Sin(a) * sp, rnd.Next(8), 900 + rnd.Next(600), outer ? 2 : 1, rnd.Next(4) == 0, false);
                    }
                    break;
            }
        }

        Spark AddSpark(double x, double y, double vx, double vy, int color, double lifeMs, int size, bool twinkle, bool trail)
        {
            if (sparks.Count >= MaxSparks) return null;
            var s = new Spark { X = x, Y = y, Vx = vx, Vy = vy, Life = lifeMs, MaxLife = lifeMs, Color = color, Size = size, Twinkle = twinkle, Trail = trail, Drag = 0.975, Grav = 0.06 };
            sparks.Add(s);
            return s;
        }

        void Step()
        {
            long t0 = Perf.Start();
            double dt = Perf.PhysDt(ref lastT, 30);
            double ms = dt * 30;

            for (int i = rockets.Count - 1; i >= 0; i--)
            {
                var r = rockets[i];
                r.X += r.Vx * dt; r.Y += r.Vy * dt; r.Vy += 0.16 * dt;
                // iskrzacy ogon
                if (rnd.Next(100) < 85)
                    AddSpark(r.X + rnd.NextDouble() * 2 - 1, r.Y + 3, (rnd.NextDouble() - 0.5) * 0.6, 0.6 + rnd.NextDouble() * 0.8, Gold, 250 + rnd.Next(250), rnd.Next(2), true, false);
                if (r.Y <= r.BurstY || r.Vy >= -0.4) { Explode(r); rockets.RemoveAt(i); }
            }

            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                var s = sparks[i];
                double drag = Math.Pow(s.Drag, dt);
                s.Vx *= drag; s.Vy = s.Vy * drag + s.Grav * dt;
                s.X += s.Vx * dt; s.Y += s.Vy * dt;
                s.Life -= ms;
                if (s.Trail && rnd.Next(100) < 30 && s.Life > 300)
                    AddSpark(s.X, s.Y, 0, 0.2, Gold, 300 + rnd.Next(300), 0, false, false);
                if (s.Life <= 0 || s.Y > H + 20 || s.X < -20 || s.X > W + 20) sparks.RemoveAt(i);
            }

            for (int i = flashes.Count - 1; i >= 0; i--) { flashes[i].Age += ms; if (flashes[i].Age > 260) flashes.RemoveAt(i); }

            Render();
            Perf.Stop("fajerwerki", t0);

            if (rockets.Count == 0 && sparks.Count == 0 && flashes.Count == 0)
            {
                if (idleSince < 0) idleSince = Environment.TickCount;
                else if (Environment.TickCount - idleSince > 1000) Close();
            }
            else idleSince = -1;
        }

        void Render()
        {
            if (bits == IntPtr.Zero) return;
            foreach (var r in dirtyOld)
                for (int y = r.Top; y < r.Bottom; y++) Array.Clear(buf, y * W + r.Left, r.Width);
            dirtyNew.Clear();

            foreach (var f in flashes) DrawFlash(f);
            foreach (var s in sparks)
            {
                double lf = s.Life / s.MaxLife;
                int a = (int)(255 * Math.Min(1, lf * 1.6));
                if (s.Twinkle && rnd.Next(3) == 0) a /= 4;
                int size = s.Size;
                if (lf < 0.3 && size > 0) size--;
                Blit((int)s.X, (int)s.Y, s.Color, size, a);
            }
            foreach (var r in rockets)
            {
                if (r.Tube)
                {
                    // korpus rakietki: czerwona tuba wzdluz kierunku lotu, zloty czubek
                    double sp = Math.Max(0.01, Math.Sqrt(r.Vx * r.Vx + r.Vy * r.Vy)), ux = r.Vx / sp, uy = r.Vy / sp;
                    for (int j = 1; j <= 5; j++) Blit((int)(r.X - ux * j * 2), (int)(r.Y - uy * j * 2), 0, 1, 255);
                    Blit((int)(r.X + ux * 2), (int)(r.Y + uy * 2), Gold, 1, 255);
                }
                else Blit((int)r.X, (int)r.Y, White, 1, 255);
            }

            foreach (var r in dirtyOld) CopyRect(r);
            foreach (var r in dirtyNew) CopyRect(r);
            dirtyOld.Clear(); dirtyOld.AddRange(dirtyNew);

            IntPtr screen = GetDC(IntPtr.Zero);
            var pos = new PT { X = ox, Y = oy };
            var sz = new SZ { W = W, H = H };
            var src = new PT();
            var blend = new BLEND { Op = 0, Flags = 0, Alpha = 255, Format = 1 };
            UpdateLayeredWindow(Handle, screen, ref pos, ref sz, memDC, ref src, 0, ref blend, 2);
            ReleaseDC(IntPtr.Zero, screen);
        }

        // dodaj kolor "addytywnie" (jasnosc sie sumuje, alfa = max)
        void Add(int idx, int s)
        {
            int d = buf[idx];
            if (d == 0) { buf[idx] = s; return; }
            int a = Math.Max((s >> 24) & 255, (d >> 24) & 255);
            int r = Math.Min(a, ((s >> 16) & 255) + ((d >> 16) & 255));
            int g = Math.Min(a, ((s >> 8) & 255) + ((d >> 8) & 255));
            int b = Math.Min(a, (s & 255) + (d & 255));
            buf[idx] = (a << 24) | (r << 16) | (g << 8) | b;
        }

        void Blit(int cx, int cy, int color, int size, int alpha)
        {
            if (alpha <= 4) return;
            int n = spriteN[size];
            int x0 = cx - n / 2, y0 = cy - n / 2;
            int ax = Math.Max(0, x0), ay = Math.Max(0, y0), bx = Math.Min(W, x0 + n), by = Math.Min(H, y0 + n);
            if (ax >= bx || ay >= by) return;
            var sp = sprites[color];
            for (int y = ay; y < by; y++)
                for (int x = ax; x < bx; x++)
                {
                    int s = sp[size, (y - y0) * n + (x - x0)];
                    if (s == 0) continue;
                    if (alpha < 255)
                    {
                        int sa = ((s >> 24) & 255) * alpha / 255, sr = ((s >> 16) & 255) * alpha / 255, sg = ((s >> 8) & 255) * alpha / 255, sb = (s & 255) * alpha / 255;
                        s = (sa << 24) | (sr << 16) | (sg << 8) | sb;
                        if (sa == 0) continue;
                    }
                    Add(y * W + x, s);
                }
            dirtyNew.Add(Rectangle.FromLTRB(ax, ay, bx, by));
        }

        void DrawFlash(Flash f)
        {
            double k = 1 - f.Age / 260.0;
            if (k <= 0) return;
            int maxA = (int)(70 * k * k);               // delikatny blysk
            int radius = 300;
            int step = 2;                                // co drugi piksel probki sprite'a - tanio, a i tak miekko
            int x0 = f.X - radius, y0 = f.Y - radius;
            int ax = Math.Max(0, x0), ay = Math.Max(0, y0), bx = Math.Min(W, x0 + radius * 2), by = Math.Min(H, y0 + radius * 2);
            if (ax >= bx || ay >= by) return;
            double scale = (glowN - 1) / (radius * 2.0);
            for (int y = ay; y < by; y += step)
            {
                int gy = (int)((y - y0) * scale);
                for (int x = ax; x < bx; x += step)
                {
                    int v = glow[gy * glowN + (int)((x - x0) * scale)];
                    if (v == 0) continue;
                    int a = v * maxA / 255;
                    if (a == 0) continue;
                    int px = (a << 24) | (a << 16) | ((a * 235 / 255) << 8) | (a * 200 / 255);   // cieple swiatlo
                    Add(y * W + x, px);
                    if (x + 1 < bx) Add(y * W + x + 1, px);
                    if (y + 1 < by) { Add((y + 1) * W + x, px); if (x + 1 < bx) Add((y + 1) * W + x + 1, px); }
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
