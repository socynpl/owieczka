// Neonowe rozowe podswietlenie krawedzi, po ktorych chodza zwierzaki (wlaczane w menu).

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Owieczka
{
    // Jeden swiecacy pasek: przezroczysty dla myszy, nie zabiera fokusu.
    class NeonStrip : AlphaForm
    {
        public const int PadX = 14, Above = 5, Below = 13;   // poswiata na boki, w gore i w dol od krawedzi
        public string Key;
        public IntPtr OwnerH;
        public int L, R, Y;
        public double Life;           // 0..1 - jasnosc (rozjasnianie / wygaszanie)
        public int Mood, builtMood = -1;   // 0 rozowy (zadowolony), 1 zloty (gwiazdka), 2 czerwony (zlosc), 3 niebieski (sen)
        public bool Seen;             // w tym kroku ktos na nim stoi
        Bitmap bmp;
        int bmpW;
        readonly int k;

        public NeonStrip(int k) { this.k = Math.Max(1, k / 2); Text = "neon"; CacheBitmap = true; }

        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= 0x20; return cp; }   // TRANSPARENT: klikniecia przechodza dalej
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }

        // Profil poswiaty w pionie: ostra linia na krawedzi, miekka poswiata glownie w dol.
        static byte[] profA; static Color[] profC;
        static readonly Color[][] moodCols = {
            new[] { Color.FromArgb(255, 225, 245), Color.FromArgb(255, 70, 200), Color.FromArgb(255, 40, 180) },
            new[] { Color.FromArgb(255, 250, 220), Color.FromArgb(255, 200, 40), Color.FromArgb(255, 170, 20) },
            new[] { Color.FromArgb(255, 220, 210), Color.FromArgb(255, 50, 40), Color.FromArgb(230, 20, 20) },
            new[] { Color.FromArgb(220, 235, 255), Color.FromArgb(80, 140, 255), Color.FromArgb(50, 90, 220) } };

        static Color MoodColor(Color c, int mood)
        {
            var m = moodCols[Math.Max(0, Math.Min(3, mood))];
            if (c == moodCols[0][0]) return m[0];
            if (c == moodCols[0][1]) return m[1];
            return m[2];
        }

        static void Profile()
        {
            if (profA != null) return;
            int h = Above + Below;
            profA = new byte[h]; profC = new Color[h];
            for (int i = 0; i < h; i++)
            {
                int d = i - Above;                       // 0 = sama krawedz
                double a; Color c;
                if (d == 0 || d == 1) { a = 1.0; c = Color.FromArgb(255, 225, 245); }          // biale, goraca rdzen
                else if (d == 2 || d == -1) { a = 0.95; c = Color.FromArgb(255, 70, 200); }   // neon
                else
                {
                    double dist = d > 0 ? d - 2 : -d - 1;
                    double spread = d > 0 ? 4.2 : 1.6;
                    a = 0.75 * Math.Exp(-(dist * dist) / (2 * spread * spread));
                    c = Color.FromArgb(255, 40, 180);
                }
                profA[i] = (byte)Math.Round(a * 255);
                profC[i] = c;
            }
        }

        void Build(int w)
        {
            Profile();
            if (bmp != null) bmp.Dispose();
            int W = w + 2 * PadX, H = Above + Below;
            bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb);
            var data = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            var buf = new int[W * H];
            for (int x = 0; x < W; x++)
            {
                // konce paska: zaokraglone wygaszenie
                double ex = 1;
                if (x < PadX) ex = Math.Pow((x + 1) / (double)(PadX + 1), 1.6);
                else if (x >= W - PadX) ex = Math.Pow((W - x) / (double)(PadX + 1), 1.6);
                for (int y = 0; y < H; y++)
                {
                    int d = y - Above;
                    double a = profA[y] / 255.0;
                    // na samym koncu rdzen zanika szybciej niz poswiata
                    if ((d >= -1 && d <= 2) && ex < 1) a *= ex * ex; else a *= ex;
                    var c = MoodColor(profC[y], Mood);
                    if (Mood == 3) a *= 0.55;                // przygaszony podczas snu
                    buf[y * W + x] = ((int)Math.Round(a * 255) << 24) | (c.R << 16) | (c.G << 8) | c.B;
                }
            }
            Marshal.Copy(buf, 0, data.Scan0, buf.Length);
            bmp.UnlockBits(data);
            bmpW = w;
        }

        public void Glow(int tick)
        {
            int w = Math.Max(4, R - L);
            if (bmp == null || w != bmpW || Mood != builtMood) { Build(w); builtMood = Mood; }
            // neon lekko pulsuje i od czasu do czasu "mrugnie"
            double pulse = 0.86 + 0.14 * Math.Sin(tick / 380.0 + L * 0.01);
            if ((tick / 60 + L) % 97 == 0) pulse *= 0.55;
            byte a = (byte)Math.Max(0, Math.Min(255, Math.Round(255 * pulse * Life)));
            a = (byte)(a & 0xF8);        // drobne zmiany jasnosci pomijamy - mniej przerysowan
            Draw(bmp, a, L - PadX, Y - Above);
        }
    }

    static class Neon
    {
        public static bool Enabled;
        static readonly Dictionary<string, NeonStrip> strips = new Dictionary<string, NeonStrip>();
        static Timer timer;
        static int k = 3;

        public static void Init(int scale) { k = scale; }

        // kolor neonu wedlug nastroju zwierzaka
        static int MoodOf(IPet p)
        {
            if (p.Sleeping) return 3;
            KeyValuePair<string, int> e;
            if (EmoteBubble.LastEmote.TryGetValue(p, out e) && Environment.TickCount - e.Value < 2500)
            {
                if (e.Key == "star" || e.Key == "boom" || e.Key == "gift" || e.Key == "cake") return 1;
                if (e.Key == "anger") return 2;
            }
            return 0;
        }

        public static void Set(bool on)
        {
            Enabled = on;
            if (on)
            {
                if (timer == null) { timer = new Timer { Interval = 70 }; timer.Tick += (s, e) => Tick(); }
                timer.Start();
            }
            else
            {
                if (timer != null) timer.Stop();
                foreach (var s in strips.Values.ToList()) s.Close();
                strips.Clear();
            }
        }

        static void Tick() { long _t = Perf.Start(); TickCore(); Perf.Stop("neon", _t); }
        static void TickCore()
        {
            int now = Environment.TickCount;
            foreach (var s in strips.Values) s.Seen = false;
            List<IPet> pets;
            try { pets = World.Pets(); } catch (Exception) { return; }

            foreach (var p in pets)
            {
                var sup = p.Standing;
                if (sup == null || !p.Grounded || sup.Kind == Support.Pet) continue;
                int l, r;
                string key;
                IntPtr owner = sup.Owner;
                if (sup.Kind == Support.Floor)
                {
                    // dol ekranu / pasek zadan: "reflektor" pod zwierzakiem
                    int half = p.BodyWidth * 3 / 2;
                    l = p.CX - half; r = p.CX + half;
                    key = "floor:" + p.GetHashCode();
                }
                else
                {
                    if (!Ground2.Extent(sup, out l, out r)) continue;
                    key = sup.Kind == Support.Element ? "el:" + owner + ":" + sup.RelY + ":" + sup.RelL
                        : sup.Kind == Support.Window ? "win:" + owner
                        : "vis:" + sup.Y + ":" + sup.L;
                }
                if (r - l < 6) continue;
                NeonStrip s;
                if (!strips.TryGetValue(key, out s))
                {
                    s = new NeonStrip(k) { Key = key, OwnerH = owner, Life = 0 };
                    strips[key] = s;
                    s.L = l; s.R = r; s.Y = p.Feet;
                    s.Show();
                }
                s.Seen = true;
                s.L = l; s.R = r; s.Y = p.Feet;
                s.Mood = MoodOf(p);
            }

            foreach (var s in strips.Values.ToList())
            {
                s.Life = s.Seen ? Math.Min(1, s.Life + 0.18) : s.Life - 0.06;   // szybko sie zapala, wolniej gasnie
                if (s.Life <= 0 || s.IsDisposed) { strips.Remove(s.Key); if (!s.IsDisposed) s.Close(); continue; }
                s.Glow(now);
            }
            // zwierzaki zawsze nad neonem
            if (strips.Count > 0 && now % 1000 < 50)
                foreach (var p in pets) { var f = p as Form; if (f != null && !f.IsDisposed) BringAbove(f.Handle); }
        }

        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        public static void BringAbove(IntPtr h) { SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); }   // TOPMOST, NOSIZE|NOMOVE|NOACTIVATE
    }

    // Rzad malych ledow na krawedzi, na ktora zwierzak MOGLBY wejsc (slabsze niz neon pod lapkami).
    class LedStrip : AlphaForm
    {
        public const int Spacing = 9, Up = 4, Down = 6;
        public int L, R, Y;
        public bool Seen;
        Bitmap bmp;
        int bmpW = -1;

        public LedStrip() { Text = "ledy"; CacheBitmap = true; }

        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= 0x20; return cp; }   // klikniecia przechodza dalej
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }

        void Build(int w)
        {
            if (bmp != null) bmp.Dispose();
            int W = w, H = Up + Down;
            bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb);
            var buf = new int[W * H];
            int n = Math.Max(1, w / Spacing);
            double gap = w / (double)n;
            for (int d = 0; d < n; d++)
            {
                double cx = gap * (d + 0.5), cy = Up + 0.5;      // srodek diody tuz pod krawedzia
                for (int y = 0; y < H; y++)
                    for (int x = (int)(cx - 4); x <= (int)(cx + 4); x++)
                    {
                        if (x < 0 || x >= W) continue;
                        double dist = Math.Sqrt((x + 0.5 - cx) * (x + 0.5 - cx) + (y + 0.5 - cy) * (y + 0.5 - cy) * 1.4);
                        double a; int r, g, b;
                        if (dist < 1.0) { a = 1; r = 255; g = 230; b = 248; }              // rozgrzany srodek
                        else if (dist < 1.9) { a = 0.95; r = 255; g = 95; b = 215; }     // dioda
                        else { a = 0.55 * Math.Exp(-(dist - 1.9) * (dist - 1.9) / 2.2); r = 255; g = 60; b = 190; }   // poswiata
                        int idx = y * W + x;
                        int oldA = (buf[idx] >> 24) & 0xFF;
                        int na = (int)Math.Round(a * 255);
                        if (na > oldA) buf[idx] = (na << 24) | (r << 16) | (g << 8) | b;
                    }
            }
            var data = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(buf, 0, data.Scan0, buf.Length);
            bmp.UnlockBits(data);
            bmpW = w;
        }

        int drawnL = int.MinValue, drawnY;

        // przerysowuje tylko, gdy pasek sie przesunal lub zmienil dlugosc (oszczedza procesor)
        public void Glow()
        {
            int w = Math.Max(Spacing, R - L);
            bool rebuilt = w != bmpW;
            if (rebuilt) Build(w);
            if (!rebuilt && drawnL == L && drawnY == Y) return;
            Draw(bmp, 200, L, Y - Up);
            drawnL = L; drawnY = Y;
        }
    }

    static class Leds
    {
        public static bool Enabled;
        static readonly Dictionary<string, LedStrip> strips = new Dictionary<string, LedStrip>();
        static Timer timer;

        public static void Set(bool on)
        {
            Enabled = on;
            if (on)
            {
                if (timer == null) { timer = new Timer { Interval = 600 }; timer.Tick += (s, e) => Tick(); }
                timer.Start();
                Tick();
            }
            else
            {
                if (timer != null) timer.Stop();
                foreach (var s in strips.Values.ToList()) s.Close();
                strips.Clear();
            }
        }

        static void Tick() { long _t = Perf.Start(); TickCore(); Perf.Stop("ledy", _t); }
        static void TickCore()
        {
            List<Tuple<string, int, int, int>> cands;
            try { cands = Ground2.Candidates(); } catch (Exception) { return; }
            if (cands.Count > 150) cands = cands.OrderByDescending(c => c.Item3 - c.Item2).Take(150).ToList();
            foreach (var s in strips.Values) s.Seen = false;
            bool created = false;
            foreach (var c in cands)
            {
                LedStrip s;
                if (!strips.TryGetValue(c.Item1, out s))
                {
                    s = new LedStrip();
                    strips[c.Item1] = s;
                    s.L = c.Item2; s.R = c.Item3; s.Y = c.Item4;
                    s.Show();
                    created = true;
                }
                s.Seen = true;
                s.L = c.Item2; s.R = c.Item3; s.Y = c.Item4;
                s.Glow();
            }
            foreach (var kv in strips.ToList())
                if (!kv.Value.Seen || kv.Value.IsDisposed) { strips.Remove(kv.Key); if (!kv.Value.IsDisposed) kv.Value.Close(); }
            // zwierzaki (i neon pod nimi) zawsze nad ledami
            if (created)
                try { foreach (var p in World.Pets()) { var f = p as Form; if (f != null && !f.IsDisposed) Neon.BringAbove(f.Handle); } }
                catch (Exception) { }
        }
    }
}
