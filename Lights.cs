// Lampki choinkowe: sznury lampek rozkladane recznie (tryb edycji) i przypinane do okien,
// paska zadan albo dowolnego miejsca ekranu. Przypiete do okna jada razem z nim,
// chowaja sie, gdy okno jest zminimalizowane, i nie przeswituja przez okna lezace wyzej.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Owieczka
{
    // Haczyk sznura: przypiety do okna (pozycja wzgledem jego lewego gornego rogu) albo do ekranu.
    class LightAnchor
    {
        public bool OnWindow;
        public IntPtr H;
        public string Proc = "", Cls = "";
        public int Dx, Dy;            // wzgledem okna albo wspolrzedne ekranu

        // Pozycja na ekranie; z = indeks okna w kolejnosci Z (-1 = ekran). false = okno niewidoczne.
        public bool Resolve(List<Win> wins, out Point p, out int z)
        {
            p = new Point(Dx, Dy); z = -1;
            if (!OnWindow) return true;
            int i = wins.FindIndex(w => w.H == H);
            if (i < 0 && !Native.IsWindow(H))
            {
                // okno zamkniete (albo nowe uruchomienie programu): szukamy okna tego samego programu
                for (int j = 0; j < wins.Count && i < 0; j++)
                {
                    string pr, cl;
                    Lights.Identify(wins[j].H, out pr, out cl);
                    if (pr == Proc && cl == Cls) { i = j; H = wins[j].H; }
                }
            }
            if (i < 0) return false;
            Rectangle r = wins[i].R;
            p = new Point(r.Left + Math.Max(0, Math.Min(r.Width, Dx)), r.Top + Math.Max(0, Math.Min(r.Height, Dy)));
            z = i;
            return true;
        }

        public string Save()
        {
            if (!OnWindow) return "S|" + Dx + "|" + Dy;
            return "W|" + Proc.Replace("|", "") + "|" + Cls.Replace("|", "") + "|" + Dx + "|" + Dy;
        }

        public static LightAnchor Parse(string s)
        {
            var f = s.Split('|');
            try
            {
                if (f[0] == "S" && f.Length >= 3) return new LightAnchor { Dx = int.Parse(f[1]), Dy = int.Parse(f[2]) };
                if (f[0] == "W" && f.Length >= 5)
                    return new LightAnchor { OnWindow = true, H = IntPtr.Zero, Proc = f[1], Cls = f[2], Dx = int.Parse(f[3]), Dy = int.Parse(f[4]) };
            }
            catch { }
            return null;
        }
    }

    // Jeden sznur lampek - osobne przezroczyste okno obejmujace caly sznur.
    class LightString : AlphaForm
    {
        public readonly List<LightAnchor> Anchors = new List<LightAnchor>();
        public int BulbType = Lights.NewBulb, WireType = Lights.NewWire;   // LightStyles.BulbNames / WireNames
        public int DensityIdx = Lights.NewDensity;                          // LightStyles.DensityNames
        Bitmap wireBmp, frame;                                              // warstwa kabla (rysowana tylko po zmianie ksztaltu) i klatka
        string geoSig; int fLeft, fTop;
        public List<PointF> Samples = new List<PointF>();     // przebieg kabla na ekranie (do trafiania myszka)
        public List<Point> AnchorPts = new List<Point>();
        string lastSig;
        Bitmap bmp;

        public LightString() { Text = "lampki"; }

        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= 0x20; return cp; }   // klikniecia przechodza dalej
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }

        struct Bulb { public PointF P; public bool Vis; public int Idx; }

        public void Update(List<Win> wins, int phase, bool force)
        {
            float s = Lights.Scale;
            // 1. haczyki
            var pts = new List<Point>(); var zs = new List<int>();
            bool ok = Anchors.Count >= 1;
            foreach (var a in Anchors)
            {
                Point p; int z;
                if (!a.Resolve(wins, out p, out z)) { ok = false; break; }
                pts.Add(p); zs.Add(z);
            }
            AnchorPts = ok ? pts : new List<Point>();
            if (!ok || pts.Count < 2 || !Lights.Shown)
            {
                Samples = new List<PointF>();
                if (lastSig != "hidden") { DrawEmpty(); lastSig = "hidden"; }
                return;
            }

            // 2. kabel: zwisajace luki miedzy haczykami
            var samp = new List<PointF>(); var owner = new List<int>();
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                PointF a = pts[i], b = pts[i + 1];
                float dx = b.X - a.X, dy = b.Y - a.Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
                if (len < 1) continue;
                float sag = Math.Min(80 * s, 0.16f * len) * Math.Abs(dx) / len + 3 * s;
                var c = new PointF((a.X + b.X) / 2, (a.Y + b.Y) / 2 + 2 * sag);
                int n = Math.Max(8, (int)(len / (6 * s)));
                for (int k = (i == 0 ? 0 : 1); k <= n; k++)
                {
                    float t = (float)k / n, u = 1 - t;
                    samp.Add(new PointF(u * u * a.X + 2 * u * t * c.X + t * t * b.X, u * u * a.Y + 2 * u * t * c.Y + t * t * b.Y));
                    owner.Add(t < 0.5f ? i : i + 1);
                }
            }
            Samples = samp;

            // widocznosc: punkt nalezy do blizszego haczyka; zaslaniaja go okna lezace wyzej niz okno haczyka
            Func<PointF, int, bool> visible = (p, oi) =>
            {
                int z = zs[oi];
                if (z < 0 || !Lights.Occlude) return true;      // domyslnie lampki sa zawsze na wierzchu
                for (int j = 0; j < z; j++) if (wins[j].R.Contains((int)p.X, (int)p.Y)) return false;
                return true;
            };
            var vis = new bool[samp.Count];
            for (int i = 0; i < samp.Count; i++) vis[i] = visible(samp[i], owner[i]);

            // 3. lampki co staly odstep wzdluz kabla
            var bulbs = new List<Bulb>();
            float step = Math.Max(5, LightStyles.Spacing(BulbType) * s / LightStyles.Density[DensityIdx]), acc = step / 2;
            for (int i = 1; i < samp.Count; i++)
            {
                float dx = samp[i].X - samp[i - 1].X, dy = samp[i].Y - samp[i - 1].Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
                while (acc <= d && d > 0)
                {
                    float t = acc / d;
                    var p = new PointF(samp[i - 1].X + dx * t, samp[i - 1].Y + dy * t);
                    bulbs.Add(new Bulb { P = p, Vis = vis[i] && vis[i - 1], Idx = bulbs.Count });
                    acc += step;
                }
                acc -= d;
            }

            // 4. ktore swieca (wzor migania)
            var sig = new StringBuilder();
            foreach (var p in pts) sig.Append(p.X).Append(',').Append(p.Y).Append(';');
            foreach (var v in vis) sig.Append(v ? '1' : '0');
            sig.Append('|');
            sig.Append('|').Append(BulbType).Append('|').Append(WireType).Append('|').Append(DensityIdx).Append('|').Append(s);
            string geo = sig.ToString();                                    // ksztalt sznura (bez migania)
            var lit = new int[bulbs.Count];
            for (int i = 0; i < bulbs.Count; i++)
            {
                lit[i] = (int)Math.Round(Lights.Level(i, bulbs.Count) * 6);    // 7 poziomow jasnosci - mniej przerysowan
                foreach (var pw in Lights.Paws)
                    if (Math.Abs(pw.X - bulbs[i].P.X) < 26 * s && Math.Abs(pw.Y - bulbs[i].P.Y) < 40 * s) { lit[i] = 6; break; }
                sig.Append((char)('0' + lit[i]));
            }
            sig.Append('|').Append(Lights.Theme).Append('|').Append(Lights.Brightness).Append('|').Append(LightStyles.GlowIdx);
            string sg = sig.ToString();
            if (!force && sg == lastSig) return;
            lastSig = sg;

            // 5. warstwa kabla - tylko gdy zmienil sie ksztalt
            if (geo != geoSig || wireBmp == null)
            {
                geoSig = geo;
                float minX = samp.Min(p => p.X), maxX = samp.Max(p => p.X), minY = samp.Min(p => p.Y), maxY = samp.Max(p => p.Y);
                int pad = (int)Math.Ceiling(34 * s);
                fLeft = (int)Math.Floor(minX) - pad; fTop = (int)Math.Floor(minY) - pad;
                int w = Math.Max(1, (int)Math.Ceiling(maxX) - fLeft + pad);
                int h = Math.Max(1, (int)Math.Ceiling(maxY) - fTop + pad + (int)((LightStyles.Below(BulbType) + 20) * s));
                if (wireBmp != null) wireBmp.Dispose();
                wireBmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
                using (var g = Graphics.FromImage(wireBmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    LightStyles.DrawWire(g, WireType, samp.Select(q => new PointF(q.X - fLeft, q.Y - fTop)).ToList(), vis, s);
                }
                if (frame == null || frame.Width != w || frame.Height != h)
                {
                    if (frame != null) frame.Dispose();
                    frame = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
                }
            }

            // 6. klatka = kabel + gotowe naklejki lampek
            using (var g = Graphics.FromImage(frame))
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.DrawImage(wireBmp, new Rectangle(0, 0, wireBmp.Width, wireBmp.Height));
                g.CompositingMode = CompositingMode.SourceOver;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                var pal = Lights.Palette();
                Color sock = LightStyles.SocketColor(WireType);
                foreach (var b in bulbs)
                {
                    if (!b.Vis) continue;
                    var sp = LightStyles.GetSprite(BulbType, pal[b.Idx % pal.Length], lit[b.Idx], s, LightStyles.Variant(BulbType, b.Idx), sock);
                    int x = (int)Math.Round(b.P.X - fLeft) - sp.Ox, y = (int)Math.Round(b.P.Y - fTop) - sp.Oy;
                    g.DrawImage(sp.B, new Rectangle(x, y, sp.B.Width, sp.B.Height));
                }
            }
            Draw(frame, (byte)Math.Round(255 * Lights.Brightness / 100.0), fLeft, fTop);
        }

        void DrawEmpty()
        {
            var nb = new Bitmap(1, 1, PixelFormat.Format32bppArgb);
            Draw(nb, 0, 0, 0);
            if (bmp != null) bmp.Dispose();
            bmp = nb;
            geoSig = null;
        }

        public double DistanceTo(Point p)
        {
            double best = double.MaxValue;
            foreach (var q in Samples) best = Math.Min(best, Math.Sqrt((q.X - p.X) * (q.X - p.X) + (q.Y - p.Y) * (q.Y - p.Y)));
            return best;
        }
    }

    static class Lights
    {
        public static readonly List<LightString> Strings = new List<LightString>();
        public static bool CableWalk = true;                  // zwierzaki moga chodzic po kablu
        public static bool PetsPlay = true;                   // zwierzaki moga przelaczac lampki
        public static readonly List<Point> Paws = new List<Point>();   // lapki na kablu (lampki pod nimi jasnieja)

        // wysokosc kabla w punkcie x (probki kabla sa w kolejnosci wzdluz sznura)
        public static bool CableY(LightString ls, int x, out int y)
        {
            y = 0;
            var sm = ls.Samples;
            for (int i = 1; i < sm.Count; i++)
            {
                float x0 = sm[i - 1].X, x1 = sm[i].X;
                if (x < Math.Min(x0, x1) || x > Math.Max(x0, x1) || Math.Abs(x1 - x0) < 0.01f) continue;
                float t = (x - x0) / (x1 - x0);
                y = (int)Math.Round(sm[i - 1].Y + (sm[i].Y - sm[i - 1].Y) * t) - 1;
                return true;
            }
            return false;
        }
        public static int Pattern = 0;          // program migania (PatternNames)
        public static bool Auto;                // programy zmieniaja sie same co AutoSeconds
        public static bool Occlude;
        public static int NewBulb, NewWire;     // rodzaj lampek i sznura dla nowych sznurow
        public static int NewDensity = 2;       // gestosc lampek dla nowych sznurow
        public static bool MusicOnStart;        // muzyka grala przy poprzednim zamknieciu             // chowac lampki za oknami lezacymi wyzej niz okno haczyka
        public const int AutoSeconds = 20;
        public static int SpeedIdx = 2;         // Speeds[SpeedIdx]
        public static readonly double[] Speeds = { 0.4, 0.6, 1, 1.5, 2.2 };
        public static int Brightness = 100;     // 30..100 %
        public static double Clock;             // czas programu w sekundach (z uwzglednieniem tempa)
        static double autoT;
        public static LightsController Controller;
        public static bool ControllerShown;
        public static Point ControllerPos = new Point(int.MinValue, 0);
        public static int Theme = 0;            // 0 kolorowe, 1 cieple biale, 2 rozowe, 3 lodowe
        public static bool Shown = true;
        public static float Scale = 1;
        public const int Spacing = 22;
        public static readonly string[] PatternNames = { "Migotanie", "Pościg", "Na zmianę", "Stałe", "Fala", "Oddech", "Iskierki", "Kolejno", "Błyski", "W rytm muzyki" };
        public const int MusicPattern = 9;
        static readonly float[] beatPc = new float[12];     // [W rytm muzyki] sila nut C..H w tej chwili
        static float beatDrum, drumPeak = 0.3f;
        static bool beatOn;
        public static readonly string[] ThemeNames = { "Kolorowe", "Ciepłe białe", "Różowe", "Lodowe" };
        static readonly List<string[]> pending = new List<string[]>();
        static Timer timer;
        static int phase;
        static readonly Stopwatch clockSw = Stopwatch.StartNew();
        static List<Win> lastWins; static int lastScan;
        static double lastSec;
        public static LightsEditor Editor;

        public static Color[] Palette()
        {
            switch (Theme)
            {
                case 1: return new[] { Color.FromArgb(255, 214, 140), Color.FromArgb(255, 226, 170) };
                case 2: return new[] { Color.FromArgb(255, 70, 190), Color.FromArgb(255, 150, 215), Color.FromArgb(230, 90, 255) };
                case 3: return new[] { Color.FromArgb(110, 190, 255), Color.FromArgb(210, 240, 255), Color.FromArgb(80, 140, 255) };
            }
            return new[] { Color.FromArgb(235, 45, 45), Color.FromArgb(40, 190, 70), Color.FromArgb(250, 200, 40),
                           Color.FromArgb(45, 110, 245), Color.FromArgb(250, 130, 30), Color.FromArgb(235, 80, 185) };
        }

        static uint Hash(int a, int b)
        {
            uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663);
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            return h;
        }

        // Jasnosc lampki i (z n na sznurze) w biezacym programie: 0 = zgaszona, 1 = pelna.
        public static float Level(int i, int n) { return Level(Pattern, i, n, Clock); }

        public static float Level(int pattern, int i, int n, double c)
        {
            const float off = 0.08f;
            switch (pattern)
            {
                case 0: return (Hash(i, (int)(c / 0.45) + i % 4) & 0xFF) < 185 ? 1 : off;                     // migotanie
                case 1: return (((i - (int)(c / 0.3)) % 3) + 3) % 3 != 0 ? 1 : off;                           // poscig
                case 2: return (i + (int)(c / 0.6)) % 2 == 0 ? 1 : off;                                      // na zmiane
                case 3: return 1;                                                                            // stale
                case 4: return (float)(0.12 + 0.88 * Math.Pow(0.5 + 0.5 * Math.Sin(2 * Math.PI * (c * 0.7 - i / 9.0)), 1.6));   // fala
                case 5: return (float)(0.12 + 0.88 * (0.5 + 0.5 * Math.Sin(2 * Math.PI * c / 3.2)));          // oddech
                case 6: return (Hash(i, (int)(c / 0.18)) % 100) < 9 ? 1 : 0.3f;                              // iskierki
                case 7:                                                                                      // kolejno
                    {
                        int m = Math.Max(1, n), k = (int)(c / 0.09) % (2 * m);
                        return (k < m ? i <= k : i > k - m) ? 1 : off;
                    }
                case 8: { int k = (int)(c / 0.18) % 8; return k == 0 || k == 2 ? 1 : 0.2f; }               // blyski
                case 9:                                                                                      // w rytm muzyki
                    {
                        if (!beatOn) return (float)(0.12 + 0.5 * (0.5 + 0.5 * Math.Sin(2 * Math.PI * c / 3.2)));   // cisza: spokojny oddech
                        // kazda lampka "slucha" jednej nuty (sasiednie roznych - kolejnosc jak w kole kwintowym), perkusja blyska wszystkimi
                        float e = Math.Min(1f, beatPc[(i * 7) % 12]);
                        return Math.Max(off, Math.Min(1f, off + 0.92f * e + 0.6f * beatDrum));
                    }
            }
            return 1;
        }

        public static void DrawBulb(Graphics g, float x, float y, Color c, float level, float s)
        {
            LightStyles.DrawLight(g, 0, x, y, c, level, s, 0, LightStyles.SocketColor(0));
        }

        // Probka sznura danego rodzaju (podglad w sterowniku i menu): pozioma luka w prostokacie r.
        public static void DrawSample(Graphics g, RectangleF r, int bulb, int wire, float s, bool live) { DrawSample(g, r, bulb, wire, s, live, 1); }

        public static void DrawSample(Graphics g, RectangleF r, int bulb, int wire, float s, bool live, float density)
        {
            var pts = new List<PointF>();
            int n = 24;
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n;
                pts.Add(new PointF(r.Left + r.Width * t, r.Top + 4 * s + (float)(Math.Sin(t * Math.PI) * r.Height * 0.22)));
            }
            LightStyles.DrawWire(g, wire, pts, null, s);
            var pal = Palette();
            float sp = Math.Max(5, LightStyles.Spacing(bulb) * s / density);
            int k = 0;
            for (float x = r.Left + sp / 2; x < r.Right - 2; x += sp, k++)
            {
                float t = (x - r.Left) / r.Width;
                float y = r.Top + 4 * s + (float)(Math.Sin(t * Math.PI) * r.Height * 0.22);
                LightStyles.DrawLight(g, bulb, x, y, pal[k % pal.Length], live ? Level(k, 12) : 1, s, k, LightStyles.SocketColor(wire));
            }
        }

        static Color Mix(Color a, Color b, float t)
        {
            return Color.FromArgb(255, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        static readonly Dictionary<IntPtr, string[]> ids = new Dictionary<IntPtr, string[]>();
        public static void Identify(IntPtr h, out string proc, out string cls)
        {
            string[] v;
            if (!ids.TryGetValue(h, out v))
            {
                var sb = new StringBuilder(128);
                Native.GetClassName(h, sb, 128);
                string p = "";
                try { uint pid; Native.GetWindowThreadProcessId(h, out pid); p = Process.GetProcessById((int)pid).ProcessName; } catch { }
                v = new[] { p, sb.ToString() };
                ids[h] = v;
            }
            proc = v[0]; cls = v[1];
        }

        public static void Init(int k)
        {
            Scale = Math.Max(0.67f, k / 3f);
            foreach (var f in pending)
            {
                var s = new LightString();
                for (int i = 1; i < f.Length; i++)
                {
                    if (f[i].StartsWith("T|"))
                    {
                        var t = f[i].Split('|'); int b, w, d;
                        if (t.Length >= 3 && int.TryParse(t[1], out b) && int.TryParse(t[2], out w))
                        {
                            s.BulbType = Math.Max(0, Math.Min(LightStyles.BulbNames.Length - 1, b));
                            s.WireType = Math.Max(0, Math.Min(LightStyles.WireNames.Length - 1, w));
                        }
                        if (t.Length >= 4 && int.TryParse(t[3], out d)) s.DensityIdx = Math.Max(0, Math.Min(LightStyles.Density.Length - 1, d));
                        continue;
                    }
                    var a = LightAnchor.Parse(f[i]); if (a != null) s.Anchors.Add(a);
                }
                if (s.Anchors.Count >= 2) Add(s); else s.Dispose();
            }
            pending.Clear();
            Ensure();
        }

        public static void Add(LightString s)
        {
            Strings.Add(s);
            s.Show();
            Ensure();
            Refresh(true);
            if (Editor == null) PetsAbove();     // w trybie edycji zwierzaki nie zaslaniaja miejsc na haczyki
        }

        public static void Remove(LightString s)
        {
            Strings.Remove(s);
            s.Close();
        }

        public static void Ensure()
        {
            if (timer == null) { timer = new Timer { Interval = 80 }; timer.Tick += (o, e) => Tick(); }
            bool need = Strings.Count > 0 || (Controller != null && !Controller.IsDisposed && Controller.Visible);
            if (need && !timer.Enabled) timer.Start();
            if (!need && timer.Enabled) timer.Stop();
        }

        static void Tick()
        {
            double now = clockSw.Elapsed.TotalSeconds, dt = Math.Min(0.5, now - lastSec);
            lastSec = now;
            phase++;
            Clock += dt * Speeds[SpeedIdx];
            if (Pattern == MusicPattern)
            {
                beatOn = XmasMusic.Energy(beatPc, out beatDrum);
                // perkusja wzgledem najglosniejszych ostatnich uderzen: uderzenie w takt = wyrazny blysk calego sznura
                drumPeak = Math.Max(drumPeak * 0.995f, beatDrum);
                float d = beatDrum / Math.Max(0.15f, drumPeak);
                beatDrum = d * d;
            }
            int want = Pattern == MusicPattern && beatOn ? 40 : 80;            // w rytm muzyki: czesciej, zeby blyski trafialy w takt
            if (timer.Interval != want) timer.Interval = want;
            if (Auto)
            {
                autoT += dt;
                if (autoT >= AutoSeconds) { autoT = 0; Pattern = (Pattern + 1) % PatternNames.Length; }
            }
            if (Strings.Count > 0) Refresh(false);
            if (Controller != null && !Controller.IsDisposed && Controller.Visible) Controller.Tick();
        }

        public static void ResetAuto() { autoT = 0; }

        public static void ShowController(bool on, Action save)
        {
            ControllerShown = on;
            if (on)
            {
                if (Controller == null || Controller.IsDisposed) Controller = new LightsController(save);
                Controller.Show();
            }
            else if (Controller != null && !Controller.IsDisposed) Controller.Hide();
            Ensure();
        }

        public static void Refresh(bool force)
        {
            long t0 = Perf.Start();
            int now = Environment.TickCount;
            if (force || lastWins == null || now - lastScan > 220) { lastWins = WinScan.Scan(); lastScan = now; }   // okna sprawdzamy co ~0,2 s
            var wins = lastWins;
            foreach (var s in Strings.ToList())
            {
                if (s.IsDisposed) continue;
                try { s.Update(wins, phase, force); }
                catch (Exception ex) { Social.Log("lampki: blad " + ex.GetType().Name + ": " + ex.Message + " " + ex.StackTrace.Split('\n').FirstOrDefault()); }
            }
            if (Social.LogPath != null && phase % 40 == 0)
                foreach (var s in Strings)
                    Social.Log("lampki: sznur " + s.Anchors.Count + " haczykow, widoczne " + s.AnchorPts.Count + ", kabel " + s.Samples.Count + " pkt, " +
                        string.Join(" ", s.Anchors.Select(a => a.OnWindow ? ("okno " + a.H + (wins.Any(w => w.H == a.H) ? "+" : "-") + (Native.IsWindow(a.H) ? "" : "x")) : "ekran")));
            Perf.Stop("lampki", t0);
        }

        public static void PetsAbove()
        {
            try { foreach (var p in World.Pets()) { var f = p as Form; if (f != null && !f.IsDisposed) Neon.BringAbove(f.Handle); } }
            catch { }
        }

        public static void SetShown(bool on) { Shown = on; Refresh(true); }

        public static void ApplyToAll()
        {
            foreach (var st in Strings) { st.BulbType = NewBulb; st.WireType = NewWire; st.DensityIdx = NewDensity; }
            Refresh(true);
        }

        // Podmenu z rodzajami (dla jednego sznura albo dla nowych sznurow).
        public static ToolStripMenuItem StyleMenu(string title, string[] names, Func<int> get, Action<int> set)
        {
            var m = new ToolStripMenuItem(title);
            for (int i = 0; i < names.Length; i++)
            {
                int ii = i;
                m.DropDownItems.Add(new ToolStripMenuItem(names[i], null, (o, e) => set(ii)) { Checked = get() == i });
            }
            return m;
        }

        // Arkusz probek wszystkich rodzajow (do sprawdzania grafiki): --lampki-arkusz plik.png
        public static void SaveSheet(string path)
        {
            float s = 1.5f;
            int cw = 330, ch = 90, cols = 3;
            int rowsB = (LightStyles.BulbNames.Length + cols - 1) / cols, rowsW = (LightStyles.WireNames.Length + cols - 1) / cols;
            using (var bmp = new Bitmap(cols * cw + 20, (rowsB + rowsW) * ch + 80, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            using (var f = new Font("Segoe UI", 10, FontStyle.Bold))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.FromArgb(255, 30, 32, 40));
                for (int i = 0; i < LightStyles.BulbNames.Length; i++)
                {
                    float x = 10 + (i % cols) * cw, y = 10 + (i / cols) * ch;
                    g.DrawString((i + 1) + ". " + LightStyles.BulbNames[i], f, Brushes.White, x, y);
                    DrawSample(g, new RectangleF(x + 10, y + 26, cw - 30, 40), i, 0, s, false);
                }
                float oy = 30 + rowsB * ch;
                g.DrawString("Sznury:", f, Brushes.Gold, 10, oy - 22);
                for (int i = 0; i < LightStyles.WireNames.Length; i++)
                {
                    float x = 10 + (i % cols) * cw, y = oy + (i / cols) * ch;
                    g.DrawString((i + 1) + ". " + LightStyles.WireNames[i], f, Brushes.White, x, y);
                    DrawSample(g, new RectangleF(x + 10, y + 26, cw - 30, 40), 0, i, s, false);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        public static void ClearAll()
        {
            foreach (var s in Strings.ToList()) Remove(s);
            Ensure();
        }

        public static void LoadLine(string[] f)
        {
            if (f[0] == "lampki" && f.Length >= 4)
            {
                int v;
                if (int.TryParse(f[1], out v)) Pattern = Math.Max(0, Math.Min(PatternNames.Length - 1, v));
                if (int.TryParse(f[2], out v)) Theme = Math.Max(0, Math.Min(3, v));
                Shown = f[3] == "1";
                if (f.Length >= 10)
                {
                    if (int.TryParse(f[4], out v)) SpeedIdx = Math.Max(0, Math.Min(Speeds.Length - 1, v));
                    if (int.TryParse(f[5], out v)) Brightness = Math.Max(30, Math.Min(100, v));
                    Auto = f[6] == "1";
                    ControllerShown = f[7] == "1";
                    int x, y;
                    if (int.TryParse(f[8], out x) && int.TryParse(f[9], out y)) ControllerPos = new Point(x, y);
                }
                if (f.Length >= 11) Occlude = f[10] == "1";
                int nb2, nw2;
                if (f.Length >= 13 && int.TryParse(f[11], out nb2) && int.TryParse(f[12], out nw2))
                {
                    NewBulb = Math.Max(0, Math.Min(LightStyles.BulbNames.Length - 1, nb2));
                    NewWire = Math.Max(0, Math.Min(LightStyles.WireNames.Length - 1, nw2));
                }
                if (f.Length >= 15 && int.TryParse(f[13], out nb2) && int.TryParse(f[14], out nw2))
                {
                    NewDensity = Math.Max(0, Math.Min(LightStyles.Density.Length - 1, nb2));
                    LightStyles.GlowIdx = Math.Max(0, Math.Min(LightStyles.GlowNames.Length - 1, nw2));
                }
                if (f.Length >= 16) MusicOnStart = f[15] == "1";
            }
            else if (f[0] == "sznur") pending.Add(f);
        }

        public static void SaveLines(List<string> lines)
        {
            if (Controller != null && !Controller.IsDisposed) ControllerPos = Controller.Location;
            lines.Add("lampki\t" + Pattern + "\t" + Theme + "\t" + (Shown ? "1" : "0") + "\t" + SpeedIdx + "\t" + Brightness + "\t" +
                (Auto ? "1" : "0") + "\t" + (ControllerShown ? "1" : "0") + "\t" + ControllerPos.X + "\t" + ControllerPos.Y + "\t" + (Occlude ? "1" : "0") + "\t" + NewBulb + "\t" + NewWire + "\t" + NewDensity + "\t" + LightStyles.GlowIdx + "\t" + (XmasMusic.Playing ? "1" : "0"));
            foreach (var s in Strings)
                if (s.Anchors.Count >= 2) lines.Add("sznur\tT|" + s.BulbType + "|" + s.WireType + "|" + s.DensityIdx + "\t" + string.Join("\t", s.Anchors.Select(a => a.Save())));
        }

        // test: sznur wzdluz gornej krawedzi paska zadan i drugi zwisajacy z okna pod kursorem
        public static void Demo()
        {
            var wa = Screen.PrimaryScreen.WorkingArea;
            int parts = 5, wpart = (wa.Width - 80) / parts;
            int[,] styles = { { 1, 4 }, { 9, 6 }, { 7, 5 }, { 11, 8 }, { 13, 7 } };
            for (int k = 0; k < parts; k++)
            {
                var s = new LightString { BulbType = styles[k, 0], WireType = styles[k, 1] };
                s.Anchors.Add(new LightAnchor { Dx = wa.Left + 40 + k * wpart, Dy = wa.Top + 1 });
                s.Anchors.Add(new LightAnchor { Dx = wa.Left + 40 + (k + 1) * wpart - 10, Dy = wa.Top + 1 });
                Add(s);
            }
            var wins = WinScan.Scan();
            var w = wins.FirstOrDefault(v => v.R.Top > wa.Top + 20 && v.R.Width < wa.Width - 40);
            if (w != null)
            {
                string pr, cl; Identify(w.H, out pr, out cl);
                var t = new LightString { BulbType = 0, WireType = 0 };
                t.Anchors.Add(new LightAnchor { OnWindow = true, H = w.H, Proc = pr, Cls = cl, Dx = 0, Dy = 0 });
                t.Anchors.Add(new LightAnchor { OnWindow = true, H = w.H, Proc = pr, Cls = cl, Dx = w.R.Width / 2, Dy = 0 });
                t.Anchors.Add(new LightAnchor { OnWindow = true, H = w.H, Proc = pr, Cls = cl, Dx = w.R.Width, Dy = 0 });
                Add(t);
            }
        }

        public static void Edit(Action save)
        {
            if (Editor != null && !Editor.IsDisposed) { Editor.Activate(); return; }
            if (!Shown) SetShown(true);
            Editor = new LightsEditor(save);
            Editor.Show();
            Editor.Activate();
            Editor.Redraw();
        }
    }

    // Tryb rozkladania lampek: polprzezroczysta nakladka na caly ekran.
    class LightsEditor : AlphaForm
    {
        readonly Action save;
        LightString cur;                         // sznur w trakcie wieszania
        LightAnchor dragA; LightString dragS;
        Point mouse;
        Rectangle highlight; bool hlLine;
        Bitmap bmp;
        readonly Timer redraw;
        bool dirty;

        public LightsEditor(Action save)
        {
            this.save = save;
            Text = "lampki - edycja";
            KeyPreview = true;
            redraw = new Timer { Interval = 40 };
            redraw.Tick += (s, e) => { if (dirty) Redraw(); };
            redraw.Start();
            var slow = new Timer { Interval = 500 };
            slow.Tick += (s, e) => dirty = true;              // okna moga sie przesuwac
            slow.Start();
            FormClosed += (s, e) => { redraw.Dispose(); slow.Dispose(); };
        }

        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle &= ~0x08000000; return cp; }   // moze dostac klawiature
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }

        // Przyciaganie: krawedz paska zadan, gora ekranu, krawedzie okna pod kursorem.
        LightAnchor Snap(Point p, bool free, out Point at)
        {
            highlight = Rectangle.Empty; hlLine = false;
            at = p;
            int tol = (int)(16 * Lights.Scale);
            var scr = Screen.FromPoint(p);
            if (!free)
            {
                if (Math.Abs(p.Y - scr.WorkingArea.Bottom) <= tol && scr.WorkingArea.Bottom < scr.Bounds.Bottom)
                {
                    at = new Point(p.X, scr.WorkingArea.Bottom);
                    highlight = new Rectangle(scr.Bounds.Left, at.Y, scr.Bounds.Width, 1); hlLine = true;
                    return new LightAnchor { Dx = at.X, Dy = at.Y };
                }
                if (p.Y - scr.Bounds.Top <= tol)
                {
                    at = new Point(p.X, scr.Bounds.Top + 1);
                    highlight = new Rectangle(scr.Bounds.Left, at.Y, scr.Bounds.Width, 1); hlLine = true;
                    return new LightAnchor { Dx = at.X, Dy = at.Y };
                }
                var wins = WinScan.Scan();
                for (int i = 0; i < wins.Count; i++)
                {
                    Rectangle r = wins[i].R, big = Rectangle.Inflate(r, tol, tol);
                    if (!big.Contains(p)) continue;
                    int x = p.X, y = p.Y;
                    if (Math.Abs(y - r.Top) <= tol) y = r.Top;
                    else if (Math.Abs(y - r.Bottom) <= tol) y = r.Bottom;
                    if (Math.Abs(x - r.Left) <= tol) x = r.Left;
                    else if (Math.Abs(x - r.Right) <= tol) x = r.Right;
                    if (!r.Contains(x, y) && x != r.Right && y != r.Bottom) continue;
                    x = Math.Max(r.Left, Math.Min(r.Right, x)); y = Math.Max(r.Top, Math.Min(r.Bottom, y));
                    at = new Point(x, y);
                    highlight = r;
                    string pr, cl; Lights.Identify(wins[i].H, out pr, out cl);
                    return new LightAnchor { OnWindow = true, H = wins[i].H, Proc = pr, Cls = cl, Dx = x - r.Left, Dy = y - r.Top };
                }
            }
            return new LightAnchor { Dx = p.X, Dy = p.Y };
        }

        bool NearAnchor(Point p, out LightString s, out LightAnchor a)
        {
            s = null; a = null;
            double tol = 10 * Lights.Scale;
            foreach (var st in Lights.Strings)
                for (int i = 0; i < st.AnchorPts.Count && i < st.Anchors.Count; i++)
                {
                    var q = st.AnchorPts[i];
                    if (Math.Abs(q.X - p.X) <= tol && Math.Abs(q.Y - p.Y) <= tol) { s = st; a = st.Anchors[i]; return true; }
                }
            return false;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Point p = Cursor.Position;
            bool free = (ModifierKeys & Keys.Shift) != 0;
            if (e.Button == MouseButtons.Left)
            {
                LightString s; LightAnchor a;
                if (cur == null && NearAnchor(p, out s, out a)) { dragS = s; dragA = a; return; }
                Point at;
                var na = Snap(p, free, out at);
                if (cur != null && cur.AnchorPts.Count > 0)
                {
                    var last = cur.AnchorPts[cur.AnchorPts.Count - 1];
                    if (Math.Abs(last.X - at.X) + Math.Abs(last.Y - at.Y) < 6) return;   // podwojne klikniecie
                }
                if (cur == null) { cur = new LightString(); cur.Anchors.Add(na); Lights.Add(cur); }
                else cur.Anchors.Add(na);
                Lights.Refresh(true);
                BringToFront();
            }
            else if (e.Button == MouseButtons.Right)
            {
                if (cur != null) { Finish(); return; }
                LightString s; LightAnchor a;
                if (!NearAnchor(p, out s, out a))
                {
                    var hit = Lights.Strings.OrderBy(x => x.DistanceTo(p)).FirstOrDefault();
                    if (hit != null && hit.DistanceTo(p) <= 14 * Lights.Scale) s = hit;
                }
                if (s != null) StringMenu(s, a, e.Location);
            }
            dirty = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            mouse = Cursor.Position;
            if (dragA != null)
            {
                Point at;
                var na = Snap(mouse, (ModifierKeys & Keys.Shift) != 0, out at);
                int i = dragS.Anchors.IndexOf(dragA);
                if (i >= 0) { dragS.Anchors[i] = na; dragA = na; }
                Lights.Refresh(true);
            }
            dirty = true;
        }

        // kolko myszy nad sznurem: gesciej / rzadziej
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Point p = Cursor.Position;
            var hit = Lights.Strings.OrderBy(x => x.DistanceTo(p)).FirstOrDefault();
            if (hit == null || hit.DistanceTo(p) > 20 * Lights.Scale) return;
            int d = hit.DensityIdx + (e.Delta > 0 ? 1 : -1);
            hit.DensityIdx = Math.Max(0, Math.Min(LightStyles.Density.Length - 1, d));
            Lights.NewDensity = hit.DensityIdx;
            Lights.Refresh(true);
            save();
            dirty = true;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (dragA != null) { dragA = null; dragS = null; save(); }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) { Finish(); Close(); }
            else if (e.KeyCode == Keys.Enter) Finish();
            else if (e.KeyCode == Keys.Back && cur != null)
            {
                cur.Anchors.RemoveAt(cur.Anchors.Count - 1);
                if (cur.Anchors.Count == 0) { Lights.Remove(cur); cur = null; }
                Lights.Refresh(true);
            }
            dirty = true;
        }

        // Menu sznura (prawy klik na kablu albo haczyku): rodzaj lampek, rodzaj sznura, usuwanie.
        void StringMenu(LightString s, LightAnchor a, Point at)
        {
            var m = new ContextMenuStrip();
            Action done = () => { Lights.Refresh(true); save(); dirty = true; };
            m.Items.Add(Lights.StyleMenu("Rodzaj lampek", LightStyles.BulbNames, () => s.BulbType, i => { s.BulbType = i; Lights.NewBulb = i; done(); }));
            m.Items.Add(Lights.StyleMenu("Rodzaj sznura", LightStyles.WireNames, () => s.WireType, i => { s.WireType = i; Lights.NewWire = i; done(); }));
            m.Items.Add(Lights.StyleMenu("Gęstość lampek (albo kółko myszy)", LightStyles.DensityNames, () => s.DensityIdx, i => { s.DensityIdx = i; Lights.NewDensity = i; done(); }));
            m.Items.Add(new ToolStripSeparator());
            if (a != null && s.Anchors.Count > 2)
                m.Items.Add(new ToolStripMenuItem("Usuń ten haczyk", null, (o, e) => { s.Anchors.Remove(a); done(); }));
            m.Items.Add(new ToolStripMenuItem("Usuń cały sznur", null, (o, e) => { Lights.Remove(s); Lights.Ensure(); done(); }));
            m.Show(this, at);
        }

        void Finish()
        {
            if (cur != null && cur.Anchors.Count < 2) Lights.Remove(cur);
            cur = null;
            Lights.Ensure();
            Lights.Refresh(true);
            save();
            dirty = true;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            if (cur != null) Finish();
            Lights.Editor = null;
            Lights.PetsAbove();
        }

        public void Redraw()
        {
            dirty = false;
            Rectangle vs = SystemInformation.VirtualScreen;
            float s = Lights.Scale;
            Point at = mouse;
            if (dragA == null && mouse != Point.Empty) Snap(mouse, (ModifierKeys & Keys.Shift) != 0, out at);
            var nb = new Bitmap(vs.Width, vs.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(nb))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.FromArgb(46, 10, 14, 30));                      // przyciemnienie: widac, ze to tryb edycji
                g.TranslateTransform(-vs.Left, -vs.Top);
                using (var pen = new Pen(Color.FromArgb(230, 255, 80, 200), 2 * s))
                {
                    if (hlLine) g.DrawLine(pen, highlight.Left, highlight.Top, highlight.Right, highlight.Top);
                    else if (!highlight.IsEmpty) g.DrawRectangle(pen, highlight);
                }
                // haczyki wszystkich sznurow
                foreach (var st in Lights.Strings)
                    foreach (var q in st.AnchorPts) Hook(g, q, s, st == cur);
                // podglad kolejnego odcinka
                if (cur != null && cur.AnchorPts.Count > 0)
                {
                    var last = cur.AnchorPts[cur.AnchorPts.Count - 1];
                    using (var pen = new Pen(Color.FromArgb(220, 255, 255, 255), 1.5f * s) { DashStyle = DashStyle.Dash })
                        g.DrawLine(pen, last, at);
                }
                if (mouse != Point.Empty) Hook(g, at, s, true);
                // podpowiedz
                string tip = cur == null
                    ? "Lampki: klikaj, żeby wbijać haczyki nowego sznura (" + LightStyles.BulbNames[Lights.NewBulb] + ", " + LightStyles.WireNames[Lights.NewWire].ToLowerInvariant() + ")  ·  przeciągnij haczyk = przesuń  ·  kółko nad sznurem = gęstość  ·  prawy klik na sznurze = rodzaj / gęstość / usuń  ·  Shift = bez przyciągania  ·  Esc = koniec"
                    : "Klikaj kolejne haczyki  ·  prawy klik albo Enter = zakończ sznur  ·  Backspace = cofnij haczyk  ·  Esc = koniec";
                var scr = Screen.FromPoint(mouse == Point.Empty ? Cursor.Position : mouse).Bounds;
                using (var font = new Font("Segoe UI", 10.5f * s, FontStyle.Bold))
                {
                    var sz = g.MeasureString(tip, font, scr.Width - 80);
                    float x = scr.Left + (scr.Width - sz.Width) / 2, y = scr.Top + 70 * s;
                    using (var br = new SolidBrush(Color.FromArgb(225, 30, 20, 40)))
                        g.FillRectangle(br, x - 14, y - 9, sz.Width + 28, sz.Height + 18);
                    using (var br = new SolidBrush(Color.FromArgb(255, 255, 220, 245)))
                        g.DrawString(tip, font, br, new RectangleF(x, y, sz.Width + 2, sz.Height + 2));
                }
            }
            Draw(nb, 255, vs.Left, vs.Top);
            if (bmp != null) bmp.Dispose();
            bmp = nb;
        }

        static void Hook(Graphics g, Point p, float s, bool active)
        {
            float r = 5 * s;
            using (var br = new SolidBrush(active ? Color.FromArgb(255, 255, 90, 200) : Color.FromArgb(255, 240, 240, 250)))
                g.FillEllipse(br, p.X - r, p.Y - r, 2 * r, 2 * r);
            using (var pen = new Pen(Color.FromArgb(255, 30, 20, 40), 1.5f * s))
                g.DrawEllipse(pen, p.X - r, p.Y - r, 2 * r, 2 * r);
        }
    }
}
